"""Squelette, poids et solveur de pose communs aux champions. Mètres, avant = +X, gauche = +Y, haut = +Z."""
import bpy, math
import numpy as np
from mathutils import Matrix, Quaternion, Vector

SIDES = {'L': 1, 'R': -1}
# Part du balancement du bras suivie par les épaulettes.
PAD_FOLLOW = .4
# Triangles d'un champion, sans ses armes.
TRIS = 24000
CHAIN = [('hips', None), ('spine', 'hips'), ('chest', 'spine'), ('neck', 'chest'), ('head', 'neck'), ('hair1', 'head'), ('hair2', 'hair1')]
LIMB = [('clav', 'chest'), ('upper', 'clav'), ('fore', 'upper'), ('hand', 'fore'), ('fing1', 'hand'), ('fing2', 'fing1'),
        ('thigh', 'hips'), ('shin', 'thigh'), ('foot', 'shin'), ('toe', 'foot'), ('pad', 'clav')]

# Os de pli : ils suivent la moitié de la flexion et gardent le volume du coude et du genou.
FOLDS = {'coude': ('upper', 'fore'), 'genou': ('thigh', 'shin')}
# Accompagnement de la clavicule, en degrés : main levée, main portée vers l'avant.
SHRUG, REACH = 15, 13
# Demi-longueur du pli, en rayons du membre.
FOLD_REACH = 1.1
# Jointures des doigts, en fractions de la distance poignet-bout des doigts.
KNUCKLES = (.56, .79)
# Pouce fermé : direction dans le repère de la paume (côté pouce, creux de la paume, doigts).
THUMB = (.42, .80, .42)

def vec(*a): return np.array(a, float)
def unit(v): return v / max(np.linalg.norm(v), 1e-9)

def rot(yaw=0, pitch=0, roll=0):
    """Degrés. yaw tourne vers la gauche, pitch penche vers l'avant, roll penche vers la droite."""
    y, p, r = map(math.radians, (yaw, pitch, roll))
    rz = np.array([[math.cos(y), -math.sin(y), 0], [math.sin(y), math.cos(y), 0], [0, 0, 1]])
    ry = np.array([[math.cos(p), 0, math.sin(p)], [0, 1, 0], [-math.sin(p), 0, math.cos(p)]])
    rx = np.array([[1, 0, 0], [0, math.cos(r), -math.sin(r)], [0, math.sin(r), math.cos(r)]])
    return rz @ ry @ rx

def midway(a, b): return np.array(Matrix(a).to_quaternion().slerp(Matrix(b).to_quaternion(), .5).to_matrix())

def frame(d, pole):
    x = unit(d); z = unit(pole - x * pole.dot(x)); return np.column_stack([x, np.cross(z, x), z])

def spline(keys, t, period=None):
    """Courbe cubique passant par les clés (t, valeur ou vecteur) ; périodique si period est donné."""
    ks = [(k, np.atleast_1d(np.array(v, float))) for k, v in keys]
    if period:
        t %= period; ks = [(k - period, v) for k, v in ks[-2:]] + ks + [(k + period, v) for k, v in ks[:2]]
    if t <= ks[0][0]: return ks[0][1]
    if t >= ks[-1][0]: return ks[-1][1]
    i = max(j for j in range(len(ks) - 1) if ks[j][0] <= t)
    def slope(j):
        if j == 0 or j == len(ks) - 1: return np.zeros_like(ks[j][1])
        a, b = (ks[j][1] - ks[j-1][1]) / (ks[j][0] - ks[j-1][0]), (ks[j+1][1] - ks[j][1]) / (ks[j+1][0] - ks[j][0])
        return np.where(a * b > 0, 2 * a * b / np.where(a + b == 0, 1, a + b), 0)
    h = ks[i+1][0] - ks[i][0]; u = (t - ks[i][0]) / h
    return ((2*u**3 - 3*u**2 + 1) * ks[i][1] + (u**3 - 2*u**2 + u) * h * slope(i)
            + (3*u**2 - 2*u**3) * ks[i+1][1] + (u**3 - u**2) * h * slope(i+1))

class Skeleton:
    """Os au repos : tête et queue en mètres. marks donne le côté gauche, le droit est son miroir."""
    def __init__(self, marks, scale, floor):
        conv = lambda p: (np.array(p, float) - vec(0, 0, floor)) * scale
        self.scale, self.floor = scale, floor
        self.head, self.tail, self.parent, self.order = {}, {}, {}, []
        for name, par in CHAIN: self.add(name, par, *map(conv, marks[name]))
        for s, k in SIDES.items():
            for name, par in LIMB:
                a, b = marks[name]; m = vec(1, k, 1)
                self.add(f'{name}.{s}', par if par in ('chest', 'hips') else f'{par}.{s}', conv(a) * m, conv(b) * m)
            root, end = self.head[f'hand.{s}'], self.tail[f'fing2.{s}']; a, b = (root + (end - root) * x for x in KNUCKLES)
            self.head[f'fing1.{s}'], self.tail[f'fing1.{s}'], self.head[f'fing2.{s}'] = a, b, b
            for fold, (a, b) in FOLDS.items(): at = self.head[f'{b}.{s}']; self.add(f'{fold}.{s}', f'{a}.{s}', at, at + (self.tail[f'{b}.{s}'] - at) * .3)
            # Le pouce prend sa place sur le maillage, dans grasp.
            self.add(f'pouce.{s}', f'hand.{s}', root + (end - root) * .3, root + (end - root) * .5 + vec(.02, 0, 0))
            # Pan de manteau, seulement pour un champion qui en porte un.
            if 'pan' in marks: self.add(f'pan.{s}', 'hips', *(conv(q) * vec(1, k, 1) for q in marks['pan']))
    def add(self, name, par, a, b):
        self.head[name], self.tail[name], self.parent[name] = a, b, par; self.order.append(name)

    def build(self):
        arm = bpy.data.armatures.new('Squelette'); o = bpy.data.objects.new('Squelette', arm)
        bpy.context.scene.collection.objects.link(o); bpy.context.view_layer.objects.active = o
        bpy.ops.object.mode_set(mode='EDIT')
        for n in self.order:
            b = arm.edit_bones.new(n); b.head, b.tail = self.head[n], self.tail[n]
            if self.parent[n]: b.parent = arm.edit_bones[self.parent[n]]
            b.use_deform = not n.startswith(('pad', 'pouce', *FOLDS))
        bpy.ops.object.mode_set(mode='OBJECT')
        self.rest = {b.name: np.array(b.matrix_local)[:3, :3] for b in arm.bones}
        self.obj = o; return o

    def solve(self, p):
        """p : réglages de pose (voir clips). Rend, pour chaque os, sa rotation depuis le repos et sa position."""
        D, P = {}, {}
        def child(n, r=np.eye(3)):
            q = self.parent[n]; D[n] = D[q] @ r; P[n] = P[q] + D[q] @ (self.head[n] - self.head[q])
        D['hips'] = rot(*p['hips']); P['hips'] = self.head['hips'] + p['at']
        for n in ('spine', 'chest', 'neck', 'head', 'hair1', 'hair2'): child(n, rot(*p.get(n, (0, 0, 0))))
        self.chest = (D['chest'], P['chest'])
        for s, k in SIDES.items():
            own = p.get(f'clav.{s}', (0, 0, 0)); child(f'clav.{s}', rot(*own)); child(f'upper.{s}')
            hand = p[f'hand.{s}'](self, D['chest'], P[f'upper.{s}'])
            yaw, roll = self.shrug(hand, D['chest'], P[f'upper.{s}'], s); child(f'clav.{s}', rot(own[0] - k * yaw, own[1], own[2] + k * roll)); child(f'upper.{s}')
            hand = p[f'hand.{s}'](self, D['chest'], P[f'upper.{s}'])
            import articuler
            spot = (hand, D['chest'], P[f'upper.{s}']); self.seen[s] = spot
            D[f'upper.{s}'], D[f'fore.{s}'], D[f'hand.{s}'], P[f'fore.{s}'], P[f'hand.{s}'], miss = articuler.arm(self, s, *spot, articuler.chosen(self, s))
            self.miss[f'hand.{s}'] = max(self.miss.get(f'hand.{s}', 0), float(miss))
            if 'at' in hand: D[f'hand.{s}'] = D[f'hand.{s}'] @ articuler.drag(self, s)
            if self.twist: self.untwist(D, s)
            for n, share in (('fing1', 1.), ('fing2', 1.25)): child(f'{n}.{s}', rot(0, 0, -k * hand.get('curl', 25) * share))
            child(f'pouce.{s}', self.thumb(s, ramp(hand.get('curl', 25), 30, 80)))
            c = D[f'clav.{s}']; arm = c.T @ unit(P[f'fore.{s}'] - P[f'upper.{s}']); was = unit(self.head[f'fore.{s}'] - self.head[f'upper.{s}'])
            swing = Quaternion().slerp(Vector(was).rotation_difference(Vector(arm)), PAD_FOLLOW)
            child(f'pad.{s}', np.array(swing.to_matrix()))
            foot = p[f'foot.{s}']; child(f'thigh.{s}')
            turn = rot(*foot['turn']); self.limb(D, P, 'thigh', 'shin', 'foot', s, foot['at'], D['hips'] @ rot(k * foot.get('open', 12)) @ vec(1, 0, 0), vec(1, 0, 0))
            D[f'foot.{s}'] = turn; child(f'toe.{s}', rot(0, foot.get('toe', 0), 0))
            for fold, (a, b) in FOLDS.items(): child(f'{fold}.{s}'); D[f'{fold}.{s}'] = midway(D[f'{a}.{s}'], D[f'{b}.{s}'])
            if f'pan.{s}' in self.head: child(f'pan.{s}', rot(*p.get(f'pan.{s}', (0, self.clear(D, P, s), 0))))
        return D, P

    def shrug(self, hand, chest, S, s):
        """Avancée et élévation de l'épaule qui accompagnent la main, en degrés."""
        to = chest.T @ (hand.get('at', hand.get('anchor')) - S); far = sum(np.linalg.norm(self.tail[f'{n}.{s}'] - self.head[f'{n}.{s}']) for n in ('upper', 'fore'))
        return REACH * (ramp(to[0] / far, .35, 1.) - .5 * ramp(-to[0] / far, .05, .7)), SHRUG * ramp(to[2] / far, -.45, .75)

    def thumb(self, s, shut):
        rest = self.palm(s); u = unit(self.tail[f'pouce.{s}'] - self.head[f'pouce.{s}']); turn = Vector(u).rotation_difference(Vector(rest @ unit(vec(*THUMB))))
        return np.array(Quaternion().slerp(turn, shut).to_matrix())

    def limb(self, D, P, a, b, c, s, target, pole, rest_pole):
        a, b, c = f'{a}.{s}', f'{b}.{s}', f'{c}.{s}'
        A, B, C = self.head[a], self.head[b], self.head[c]
        la, lb = np.linalg.norm(B - A), np.linalg.norm(C - B)
        to = target - P[a]; d = np.linalg.norm(to); far = (la + lb) * .995
        self.miss[c] = max(self.miss.get(c, 0), d - far); d = min(max(d, abs(la - lb) + .02), far); u = unit(to)
        x = (la**2 - lb**2 + d**2) / (2 * d); v = unit(pole - u * pole.dot(u))
        P[b] = P[a] + u * x + v * math.sqrt(max(0, la**2 - x**2)); P[c] = P[a] + u * d
        D[a] = frame(P[b] - P[a], v) @ frame(B - A, rest_pole).T
        D[b] = frame(P[c] - P[b], v) @ frame(C - B, rest_pole).T
    def clear(self, D, P, s):
        """Angle du pan de manteau, en degrés : il passe toujours derrière le genou, le mollet et le talon."""
        n = f'pan.{s}'; rest = self.tail[n] - self.head[n]; base = math.atan2(-rest[0], -rest[2]); best = 0; root = P['hips'] + D['hips'] @ (self.head[n] - self.head['hips'])
        for q in (P[f'shin.{s}'], (P[f'shin.{s}'] + P[f'foot.{s}']) / 2, P[f'foot.{s}']):
            v = D['hips'].T @ (q - root); far = math.hypot(v[0], v[2])
            if v[2] < 0: best = max(best, math.degrees(math.atan2(-v[0], -v[2]) - base) + math.degrees(math.asin(min(1, .085 / max(far, .1)))))
        return min(best, 74) * .9 + 3
    miss = {}
    seen = {}
    twist = 0

    def untwist(self, D, s):
        """Répartit sur l'avant-bras une part de la torsion du poignet, pour ne pas pincer la manche."""
        axis = Vector(unit(self.tail[f'fore.{s}'] - self.head[f'fore.{s}'])); q = Matrix(D[f'fore.{s}'].T @ D[f'hand.{s}']).to_quaternion()
        a = 2 * math.atan2(Vector((q.x, q.y, q.z)).dot(axis), q.w); a = (a + math.pi) % (2 * math.pi) - math.pi
        D[f'fore.{s}'] = D[f'fore.{s}'] @ np.array(Quaternion(axis, a * self.twist).to_matrix())

    def palm(self, s):
        """Main au repos : axes pouce, paume, doigts en colonnes."""
        k = SIDES[s]; f = unit(self.tail[f'fing2.{s}'] - self.head[f'hand.{s}']); x = unit(vec(1, 0, 0) - f * f[0]); return np.column_stack([x, k * np.cross(f, x), f])

    def key(self, f, D, P):
        M = {}
        for n in self.order:
            m = np.eye(4); m[:3, :3] = D[n] @ self.rest[n]; m[:3, 3] = P[n]; M[n] = m
            r = np.eye(4); r[:3, :3] = self.rest[n]; r[:3, 3] = self.head[n]
            q = self.parent[n]
            if q:
                rq = np.eye(4); rq[:3, :3] = self.rest[q]; rq[:3, 3] = self.head[q]
                base = M[q] @ np.linalg.inv(rq) @ r
            else: base = r
            loc, qua, _ = Matrix(np.linalg.inv(base) @ m).decompose()
            pb = self.obj.pose.bones[n]; pb.rotation_mode = 'QUATERNION'
            if n in self.last and self.last[n].dot(qua) < 0: qua = -qua
            self.last[n] = qua
            pb.location, pb.rotation_quaternion = loc, qua
            pb.keyframe_insert('location', frame=f); pb.keyframe_insert('rotation_quaternion', frame=f)
        return M
    last = {}

def load(glb, colour, scale, floor, tris):
    """Importe le modèle en mètres, pieds à zéro, pose sa texture corrigée et l'allège en gardant le visage."""
    bpy.ops.import_scene.gltf(filepath=glb)
    o = next(o for o in bpy.context.scene.objects if o.type == 'MESH')
    m = o.matrix_world.copy(); o.parent = None; o.matrix_world = Matrix()
    o.data.transform(Matrix.Scale(scale, 4) @ Matrix.Translation((0, 0, -floor)) @ m)
    for e in [e for e in bpy.context.scene.objects if e != o]: bpy.data.objects.remove(e)
    if colour:
        nt = o.active_material.node_tree; n = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].links[0].from_node
        while n.type != 'TEX_IMAGE': n = next(i for i in n.inputs if i.links).links[0].from_node
        n.image = bpy.data.images.load(colour)
    bpy.context.view_layer.objects.active = o; o.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.remove_doubles(threshold=1e-4); bpy.ops.object.mode_set(mode='OBJECT')
    if tris:
        fine = surface(o); top = max(v.co.z for v in o.data.vertices); g = o.vertex_groups.new(name='garde')
        for v in o.data.vertices: g.add([v.index], .35 if v.co.z > .72 * top and v.co.x > .02 else .6 if v.co.z > .72 * top else 1., 'REPLACE')
        d = o.modifiers.new('d', 'DECIMATE'); d.ratio = tris / sum(len(p.vertices) - 2 for p in o.data.polygons)
        d.vertex_group = 'garde'; d.vertex_group_factor = 1; d.use_collapse_triangulate = True
        bpy.ops.object.modifier_apply(modifier='d'); o.vertex_groups.clear(); smooth(o, *fine)
    return o

def surface(o):
    """Arbre de recherche et normales lissées du modèle non allégé."""
    from mathutils.bvhtree import BVHTree
    m = o.data; m.calc_loop_triangles(); tris = [tuple(t.vertices) for t in m.loop_triangles]; points = [v.co.copy() for v in m.vertices]
    return BVHTree.FromPolygons(points, tris), tris, points, [v.normal.copy() for v in m.vertices]

def smooth(o, tree, tris, points, normals):
    """Reprend sur le modèle allégé les normales du modèle d'origine, sans traverser les parties minces."""
    from mathutils.interpolate import poly_3d_calc
    m = o.data; m.polygons.foreach_set('use_smooth', [True] * len(m.polygons)); own = [n.vector.copy() for n in m.corner_normals]; out = [None] * len(own)
    for p in m.polygons:
        for l in p.loop_indices:
            at = m.vertices[m.loops[l].vertex_index].co; at = at + (p.center - at) * .02
            hit = tree.find_nearest(at); near = [hit] if hit[1] is not None and hit[1].dot(p.normal) > .2 else [h for h in tree.find_nearest_range(at, .03) if h[1].dot(p.normal) > .2]
            if not near: out[l] = own[l]; continue
            spot, _, i, _ = min(near, key=lambda h: h[3]); a = tris[i]; w = poly_3d_calc([points[k] for k in a], spot); n = sum((normals[k] * x for k, x in zip(a, w)), Vector())
            out[l] = n.normalized() if n.length > .1 and n.dot(p.normal) > 0 else own[l]
    m.normals_split_custom_set(out)

def bind(o, sk, hair_from):
    """Poids automatiques, puis cheveux isolés du corps et quatre os au plus par sommet."""
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); sk.obj.select_set(True); bpy.context.view_layer.objects.active = sk.obj
    bpy.ops.object.parent_set(type='ARMATURE_AUTO')
    names = {g.index: g.name for g in o.vertex_groups}; empty = 0
    for v in o.data.vertices:
        w = {names[g.group]: g.weight for g in v.groups}
        if v.co.z < hair_from: w = {n: x for n, x in w.items() if not n.startswith('hair')} or w
        w = dict(sorted(w.items(), key=lambda i: -i[1])[:4]); t = sum(w.values())
        if t < 1e-4:
            empty += 1; n = min((n for n in sk.order if not n.startswith(('pad', 'pouce', *FOLDS))), key=lambda n: np.linalg.norm(np.array(v.co) - (sk.head[n] + sk.tail[n]) / 2)); w, t = {n: 1}, 1
        for g in list(v.groups): o.vertex_groups[g.group].remove([v.index])
        for n, x in w.items(): o.vertex_groups[n].add([v.index], x / t, 'REPLACE')
    soften(o, sk); return empty

def fingers(o, sk, s):
    """Doigts du maillage : pour chacun, bout, distance de la commissure et sommets. Distances suivies sur la surface depuis le poignet."""
    import heapq
    co = np.array([v.co for v in o.data.vertices]); root = sk.head[f'hand.{s}']; f = sk.palm(s)[:, 2]; long = np.linalg.norm(sk.tail[f'fing2.{s}'] - root)
    first = {}; same = [first.setdefault(tuple(np.round(p * 2e3).astype(int)), i) for i, p in enumerate(co)]; inside = ((co - root) @ f > -.05 * long) & (np.linalg.norm(co - root, axis=1) < 1.5 * long); near = {}
    for e in o.data.edges:
        i, j = same[e.vertices[0]], same[e.vertices[1]]
        if i != j and inside[i] and inside[j]: near.setdefault(i, set()).add(j); near.setdefault(j, set()).add(i)
    todo = [(float(np.linalg.norm(co[i] - root)), i) for i in near if np.linalg.norm(co[i] - root) < .3 * long]; heapq.heapify(todo); far = {}
    while todo:
        x, i = heapq.heappop(todo)
        if i in far: continue
        far[i] = x
        for j in near[i]:
            if j not in far: heapq.heappush(todo, (x + float(np.linalg.norm(co[i] - co[j])), j))
    owner, group, top, found = {}, {}, {}, []
    for i in sorted(far, key=lambda i: -far[i]):
        owner[i] = mine = i; group[i] = [i]; top[i] = i
        for j in near[i]:
            if j not in owner or owner[j] == mine: continue
            other = owner[j]; big, small = (mine, other) if far[top[mine]] >= far[top[other]] else (other, mine)
            if far[top[small]] - far[i] > .1 * long: found.append((top[small], far[i], list(group[small])))
            for q in group[small]: owner[q] = big
            group[big] += group.pop(small); top.pop(small); mine = big
    copies = {}
    for i, j in enumerate(same): copies.setdefault(j, []).append(i)
    return co, far, [(co[tip], web, {q: far[i] for i in members for q in copies[i]}) for tip, web, members in found], long

def grasp(o, sk):
    """Doigts pliés d'un bloc à chaque jointure, pouce sur son propre os."""
    names = {g.index: g.name for g in o.vertex_groups}; parts = ('hand', 'fing1', 'fing2')
    for s in SIDES:
        root = sk.head[f'hand.{s}']; side, _, f = sk.palm(s).T; co, far, found, long = fingers(o, sk, s)
        thumbs = [q for q in found if (q[0] - root) @ side > .25 * long and (q[0] - root) @ f > .2 * long]; thumb = min(thumbs, key=lambda q: (q[0] - root) @ f, default=None); share = {}
        if thumb:
            tip, web, members = thumb; end = max(members.values()); share = {i: ramp(x, web - .02 * long, web + .3 * (end - web)) for i, x in members.items()}
            base = np.mean([co[i] for i, x in members.items() if x < web + .25 * (end - web)], axis=0); sk.head[f'pouce.{s}'], sk.tail[f'pouce.{s}'] = base - unit(tip - base) * .12 * long, tip
            bpy.context.view_layer.objects.active = sk.obj; bpy.ops.object.mode_set(mode='EDIT'); b = sk.obj.data.edit_bones[f'pouce.{s}']; b.head, b.tail = sk.head[f'pouce.{s}'], tip; bpy.ops.object.mode_set(mode='OBJECT')
            sk.rest[f'pouce.{s}'] = np.array(sk.obj.data.bones[f'pouce.{s}'].matrix_local)[:3, :3]; sk.obj.data.bones[f'pouce.{s}'].use_deform = True
        group = {n: o.vertex_groups.get(f'{n}.{s}') or o.vertex_groups.new(name=f'{n}.{s}') for n in (*parts, 'pouce')}
        for v in o.data.vertices:
            total = sum(g.weight for g in v.groups if names.get(g.group) in [f'{n}.{s}' for n in parts])
            if total < 1e-3: continue
            along = (co[v.index] - root) @ f / long; own = v.index in share; t = share.get(v.index, 0); a, b = (0, 0) if own else (ramp(along, k - .09, k + .07) for k in KNUCKLES)
            for n, w in (('hand', (1 - a) * (1 - t)), ('fing1', a - a * b), ('fing2', a * b), ('pouce', t)):
                if w > 1e-3: group[n].add([v.index], w * total, 'REPLACE')
                else: group[n].remove([v.index])
        print('MAIN', s, 'pouce cm', thumb and ((thumb[0] - root) * 100).round(1).tolist(), 'sommets', len(share), 'doigts', len(found) + 1)

def soften(o, sk):
    """Répartit coudes et genoux entre les deux os du membre et l'os de pli, selon la distance au plan du pli."""
    grasp(o, sk); names = {g.index: g.name for g in o.vertex_groups}; points = np.array([v.co for v in o.data.vertices]); weights = [{names[g.group]: g.weight for g in v.groups} for v in o.data.vertices]
    for s in SIDES:
        for fold, (a, b) in FOLDS.items():
            a, b, n = f'{a}.{s}', f'{b}.{s}', f'{fold}.{s}'; J = sk.head[b]; axis = unit(unit(sk.tail[a] - sk.head[a]) + unit(sk.tail[b] - J))
            both = np.array([w.get(a, 0) + w.get(b, 0) for w in weights]); x = (points - J) @ axis; away = np.linalg.norm(points - J - x[:, None] * axis, axis=1)
            ring = (both > .8) & (np.abs(x) < .03); size = float(np.median(away[ring])) if ring.any() else .05; reach = size * FOLD_REACH; g = o.vertex_groups.get(n) or o.vertex_groups.new(name=n)
            for i in np.nonzero(both > 1e-3)[0]:
                u = float(np.clip(x[i] / reach, -1, 1)); mid = 1 - abs(u); mid = mid * mid * (3 - 2 * mid); i = int(i)
                for name, w in ((a, (1 - mid) * (u < 0)), (n, mid), (b, (1 - mid) * (u >= 0))):
                    group = o.vertex_groups.get(name) or o.vertex_groups.new(name=name)
                    if w > 1e-3: group.add([i], w * both[i], 'REPLACE')
                    else: group.remove([i])
            sk.obj.data.bones[n].use_deform = True; print('PLI', n, 'rayon cm', round(size * 100, 1), 'sommets', int(ring.sum()))

def mix(a, b, u):
    """Fond deux poses résolues : rotations par slerp, positions en ligne droite."""
    turn = lambda x, y: np.array(Matrix(x).to_quaternion().slerp(Matrix(y).to_quaternion(), u).to_matrix())
    return {n: turn(a[0][n], b[0][n]) for n in a[0]}, {n: a[1][n] * (1 - u) + b[1][n] * u for n in a[1]}, (turn(a[2][0], b[2][0]), a[2][1] * (1 - u) + b[2][1] * u)

def hug(body, sk, normals, frames):
    """Recale les épaulettes sur la manche déformée, image par image."""
    from mathutils.bvhtree import BVHTree
    s = bpy.context.scene; dg = bpy.context.evaluated_depsgraph_get(); worst = {k: 0 for k in normals}
    heads = {g.index for g in body.vertex_groups if g.name in ('neck', 'head', 'hair1', 'hair2')}
    cloth = [tuple(p.vertices) for p in body.data.polygons if not any(g.group in heads and g.weight > .2 for v in p.vertices for g in body.data.vertices[v].groups)]
    reach = {}
    for k in normals: sk.obj.data.bones[f'pad.{k}'].use_deform = True
    sk.obj.data.pose_position = 'REST'; bpy.context.view_layer.update()
    for k, n in normals.items():
        j = Vector(sk.head[f'upper.{k}']); d = Vector(unit(n)); hit = body.ray_cast(j + d * .3, -d); reach[k] = (hit[1] - j).length
    sk.obj.data.pose_position = 'POSE'
    for f in frames:
        s.frame_set(f); dg = bpy.context.evaluated_depsgraph_get(); posed = body.evaluated_get(dg).to_mesh(); tree = BVHTree.FromPolygons([v.co.copy() for v in posed.vertices], cloth)
        for k, n in normals.items():
            pb = sk.obj.pose.bones[f'pad.{k}']; d = (pb.matrix.to_3x3() @ pb.bone.matrix_local.to_3x3().inverted() @ Vector(unit(n))).normalized(); j = pb.head.copy()
            at = tree.ray_cast(j + d * .3, -d, .3)[0]
            if at is None: continue
            gap = (at - j).length - reach[k]; worst[k] = max(worst[k], abs(gap))
            base = pb.parent.matrix @ pb.parent.bone.matrix_local.inverted() @ pb.bone.matrix_local
            pb.location = pb.location + base.to_3x3().inverted() @ (d * gap); pb.keyframe_insert('location', frame=f)
    return worst

def paint(name, rgb, metal=0, rough=.55):
    m = bpy.data.materials.get(name)
    if m: return m
    m = bpy.data.materials.new(name); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']
    lin = [((c / 255 + .055) / 1.055) ** 2.4 if c > 10 else c / 3294 for c in bytes.fromhex(rgb)]
    b.inputs['Base Color'].default_value = (*lin, 1); b.inputs['Metallic'].default_value = metal; b.inputs['Roughness'].default_value = rough
    return m

def fit(o, sk, region):
    """Poids automatiques corrigés par region(co, poids) ; region rend les poids imposés ou None. co est en unités du modèle source."""
    for n in ('hair1', 'hair2'): sk.obj.data.bones[n].use_deform = False
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); sk.obj.select_set(True); bpy.context.view_layer.objects.active = sk.obj
    bpy.ops.object.parent_set(type='ARMATURE_AUTO'); empty = 0
    for n in ('hair1', 'hair2'):
        sk.obj.data.bones[n].use_deform = True
        if n not in o.vertex_groups: o.vertex_groups.new(name=n)
    names = {g.index: g.name for g in o.vertex_groups}
    for v in o.data.vertices:
        sk.at = v.index; w = {names[g.group]: g.weight for g in v.groups}; w = region(np.array(v.co) / sk.scale + vec(0, 0, sk.floor), w) or w
        w = dict(sorted(((n, x) for n, x in w.items() if x > 1e-3), key=lambda i: -i[1])[:4]); t = sum(w.values())
        if t < 1e-4:
            empty += 1; n = min((n for n in sk.order if not n.startswith(('pad', 'hair', 'pouce', *FOLDS))), key=lambda n: np.linalg.norm(np.array(v.co) - (sk.head[n] + sk.tail[n]) / 2)); w, t = {n: 1}, 1
        for g in list(v.groups): o.vertex_groups[g.group].remove([v.index])
        for n, x in w.items(): o.vertex_groups[n].add([v.index], x / t, 'REPLACE')
    soften(o, sk); return empty

def unstick(o, sk, top):
    """Découpe la manche soudée au vêtement sous la hauteur top, puis referme chaque bord. Les faces retirées relient un sommet du bras à un sommet du tronc."""
    import bmesh
    bm = bmesh.new(); bm.from_mesh(o.data); bm.verts.ensure_lookup_table(); layer = bm.verts.layers.deform.verify(); uv = bm.loops.layers.uv.active; names = {g.index: g.name for g in o.vertex_groups}
    trunk = [sum(w for g, w in v[layer].items() if not names[g].startswith(('upper', 'fore', 'hand', 'fing', 'pouce', 'coude', 'clav'))) > .5 for v in bm.verts]
    old = {e for e in bm.edges if e.is_boundary}; stuck = [f for f in bm.faces if len({trunk[v.index] for v in f.verts}) > 1 and max(v.co.z for v in f.verts) < top]
    bmesh.ops.delete(bm, geom=stuck, context='FACES_ONLY'); bmesh.ops.delete(bm, geom=[e for e in bm.edges if e.is_wire], context='EDGES'); old = {e for e in old if e.is_valid}; edges = [e for e in bm.edges if e.is_boundary and e not in old]; made = 0
    def close(chain):
        alone = bm.faces.get(chain)
        if alone: bm.faces.remove(alone); return 0
        near = next(e for e in chain[0].link_edges if e.other_vert(chain[0]) == chain[1]).link_loops[0]; face = bm.faces.new(chain[::-1] if near.vert == chain[0] else chain)
        face.smooth = True; face.material_index = near.face.material_index; tint = near[uv].uv.copy()
        for l in face.loops: l[uv].uv = tint
        return len(bmesh.ops.triangulate(bm, faces=[face], ngon_method='BEAUTY')['faces'])
    for kind in (True, False):
        left = {e for e in edges if all(trunk[v.index] == kind for v in e.verts)}; rings = []
        while left:
            ends = {}
            for e in left:
                for v in e.verts: ends[v] = ends.get(v, 0) + 1
            path = [next((v for v, n in ends.items() if n % 2), next(iter(ends)))]
            while (n := next((e for e in path[-1].link_edges if e in left), None)):
                left.discard(n); v = n.other_vert(path[-1])
                if v in path: i = path.index(v); rings.append(path[i:]); del path[i + 1:]
                else: path.append(v)
            rings.append(path)
        made += sum(close(r) for r in rings if len(r) > 2)
    left = {e for e in bm.edges if e.is_boundary and e not in old}; ring = []
    while left:
        e = left.pop(); ring = [e.verts[0], e.verts[1]]
        while (n := next((x for x in ring[-1].link_edges if x in left), None)): left.discard(n); ring.append(n.other_vert(ring[-1]))
        if ring.pop() != ring[0] or len(set(ring)) < len(ring): continue
        turn = next((i for i in range(len(ring)) if trunk[ring[i].index] != trunk[ring[i - 1].index]), None)
        if turn is None: made += close(ring); continue
        ring = ring[turn:] + ring[:turn]; runs = [[ring[0]]]
        for v in ring[1:]:
            if trunk[v.index] == trunk[runs[-1][-1].index]: runs[-1].append(v)
            else: runs.append([v])
        made += sum(close(r) for r in runs if len(r) > 2)
    for f in bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary and e not in old], sides=0)['faces']:
        f.smooth = True; made += 1; side = next(l for l in f.edges[0].link_loops if l.face != f); f.material_index = side.face.material_index; tint = side[uv].uv.copy()
        for l in f.loops: l[uv].uv = tint
    bm.verts.index_update()
    print('RECOUSU', sum(1 for e in bm.edges if max(v.co.z for v in e.verts) < top and len({sum(w for g, w in v[layer].items() if not names[g].startswith(('upper', 'fore', 'hand', 'fing', 'pouce', 'coude', 'clav'))) > .5 for v in e.verts}) > 1))
    loose = [v for v in bm.verts if not v.link_faces]; bmesh.ops.delete(bm, geom=loose, context='VERTS'); print('DECOUPE', len(stuck), 'faces retirées', made, 'faces posées', 'bords ouverts', sum(e.is_boundary for e in bm.edges) - len([e for e in old if e.is_valid]))
    bm.to_mesh(o.data); bm.free(); o.data.update()

def melt(o, spots, reach, turns=6, but=()):
    """Moyenne les poids avec ceux des sommets voisins autour des points donnés, en s'estompant jusqu'à reach. Les sommets de but gardent les leurs."""
    m = o.data; n = len(m.vertices); W = np.zeros((n, len(o.vertex_groups))); P = np.array([v.co for v in m.vertices]); E = np.array([e.vertices[:] for e in m.edges])
    for v in m.vertices:
        for g in v.groups: W[v.index, g.group] = g.weight
    pull = np.max([np.clip(1 - np.linalg.norm(P - np.array(s), axis=1) / reach, 0, 1) for s in spots], axis=0) ** .5; pull[list(but)] = 0; count = np.maximum(np.bincount(E.ravel(), minlength=n), 1)[:, None]
    for _ in range(turns):
        near = np.zeros_like(W); np.add.at(near, E[:, 0], W[E[:, 1]]); np.add.at(near, E[:, 1], W[E[:, 0]]); W += (near / count - W) * pull[:, None] * .6
    for i in np.nonzero(pull > 0)[0]:
        i = int(i); keep = np.argsort(-W[i])[:4]; total = W[i][keep].sum()
        for g in o.vertex_groups: g.remove([i])
        for g in keep:
            if W[i][g] > 1e-3: o.vertex_groups[int(g)].add([i], float(W[i][g] / total), 'REPLACE')

def shades(o, **names):
    """Pour chaque sommet, le nom de la couleur la plus proche dans la texture, sans tenir compte de l'ombre."""
    n = next(n for n in o.active_material.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].links[0].from_node
    while n.type != 'TEX_IMAGE': n = next(i for i in n.inputs if i.links).links[0].from_node
    W, H = n.image.size; px = np.empty(W * H * 4, np.float32); n.image.pixels.foreach_get(px); px = px.reshape(H, W, 4)[..., :3]
    m = o.data; L = len(m.loops); uv = np.empty(L * 2, np.float32); m.uv_layers[0].data.foreach_get('uv', uv); uv = uv.reshape(-1, 2) % 1; at = np.empty(L, np.int32); m.loops.foreach_get('vertex_index', at)
    seen = px[np.minimum((uv[:, 1] * H).astype(int), H - 1), np.minimum((uv[:, 0] * W).astype(int), W - 1)]; total = np.zeros((len(m.vertices), 3)); np.add.at(total, at, seen)
    norm = lambda a: a / np.maximum(np.linalg.norm(a, axis=-1, keepdims=True), 1e-6); keys = list(names); ref = norm(np.array([[int(names[k][i:i + 2], 16) for i in (0, 2, 4)] for k in keys], float))
    return [keys[i] for i in (norm(total) @ ref.T).argmax(1)]

def crisp(o, angle=40):
    """Garde les arêtes franches d'une forme modelée."""
    bpy.context.view_layer.objects.active = o; e = o.modifiers.new('e', 'EDGE_SPLIT'); e.split_angle = math.radians(angle); bpy.ops.object.modifier_apply(modifier='e'); return o

def wear(o, sk, **weights):
    """Attache une pièce rigide aux os donnés."""
    for n, w in weights.items(): o.vertex_groups.new(name=n.replace('_', '.')).add(range(len(o.data.vertices)), w, 'REPLACE')
    o.parent = sk.obj; o.modifiers.new('a', 'ARMATURE').object = sk.obj; return o

def ramp(x, a, b): u = min(1, max(0, (x - a) / (b - a))); return u * u * (3 - 2 * u)

def piece(name, path, matrix, tris, keep=None, colour=None):
    """Charge une arme, garde les faces dont le centre (unités du modèle source) satisfait keep, l'allège et la place par matrix."""
    import bmesh
    before = set(bpy.context.scene.objects); bpy.ops.import_scene.gltf(filepath=path); new = [o for o in bpy.context.scene.objects if o not in before]
    o = next(o for o in new if o.type == 'MESH'); m = o.matrix_world.copy(); o.parent = None; o.matrix_world = Matrix(); o.data.transform(m)
    for e in new:
        if e != o: bpy.data.objects.remove(e)
    if colour:
        n = next(n for n in o.active_material.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].links[0].from_node
        while n.type != 'TEX_IMAGE': n = next(i for i in n.inputs if i.links).links[0].from_node
        n.image = bpy.data.images.load(colour, check_existing=True)
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
    if keep: bmesh.ops.delete(bm, geom=[f for f in bm.faces if not keep(f.calc_center_median())], context='FACES')
    bm.to_mesh(o.data); bm.free(); now = sum(len(p.vertices) - 2 for p in o.data.polygons); o.name = name
    if now > tris:
        bpy.context.view_layer.objects.active = o; d = o.modifiers.new('d', 'DECIMATE'); d.ratio = tris / now; d.use_collapse_triangulate = True; bpy.ops.object.modifier_apply(modifier='d')
    o.data.transform(matrix); return o

def solid(name, verts, faces, mat):
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(v) for v in verts], [], faces); me.materials.append(mat); me.polygons.foreach_set('use_smooth', [True] * len(faces)); me.update()
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o

def tube(points, radius, sides=8):
    """Sommets et faces d'un tube le long d'une ligne brisée."""
    pts = [np.array(p, float) for p in points]; v, f = [], []; ref = vec(1, 0, 0)
    for i, p in enumerate(pts):
        d = unit(pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]); ref = unit(ref - d * d.dot(ref)) if abs(d.dot(ref)) < .98 else unit(np.cross(d, vec(0, 1, 0))); e = np.cross(d, ref)
        r = radius[i] if np.ndim(radius) else radius; v += [p + r * (ref * math.cos(2 * math.pi * k / sides) + e * math.sin(2 * math.pi * k / sides)) for k in range(sides)]
        if i: f += [((i - 1) * sides + k, (i - 1) * sides + (k + 1) % sides, i * sides + (k + 1) % sides, i * sides + k) for k in range(sides)]
    return v, f
