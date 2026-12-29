"""Découpe le lézard d'origine : gueule ouvrable, cornes et bout de queue détachables. Unités du modèle source."""
import bpy, bmesh, math
import numpy as np
from mathutils import Matrix, Vector

# Pli de la gueule, hauteur selon la distance vers le museau.
LIP = ((.395, -.036), (.411, -.036), (.418, -.040), (.425, -.047), (.445, -.052), (.465, -.0585), (.480, -.0645), (.50, -.067))
CORNER, CHEEK = .404, .078
# La corne se coupe au milieu de son premier segment : il reste un moignon.
HORN_AXIS, HORN_REACH, HORN_CUT = (.369, .043), .062, .082
SEGMENTS = ((.370, .074, .048), (.371, .119, .053), (.3825, .151, .030), (.402, .157, -.008), (.4265, .145, -.034), (.452, .118, -.045))
TAIL_AT, TAIL_DIR = (-.335, .068, -.058), (-.88, .47, .05)

def lip(x): return float(np.interp(x, [p[0] for p in LIP], [p[1] for p in LIP]))

def slice_(bm, faces, at, normal):
    """Coupe les faces données par un plan et ouvre le maillage le long de la coupe. Rend les arêtes de coupe."""
    geom = set(faces); geom |= {e for f in faces for e in f.edges} | {v for f in faces for v in f.verts}
    cut = bmesh.ops.bisect_plane(bm, geom=list(geom), plane_co=at, plane_no=normal, dist=1e-6)['geom_cut']
    return [e for e in cut if isinstance(e, bmesh.types.BMEdge)]

def loops(edges):
    """Range des arêtes en chaînes de sommets."""
    left = set(edges); out = []
    while left:
        e = left.pop(); chain = list(e.verts)
        for end in (0, 1):
            while True:
                v = chain[-1] if end else chain[0]; n = next((k for k in v.link_edges if k in left), None)
                if n is None: break
                left.discard(n); w = n.other_vert(v); chain.append(w) if end else chain.insert(0, w)
        if chain[0] == chain[-1]: chain.pop()
        out.append(chain)
    return sorted(out, key=len, reverse=True)

def reach(bm, seed, walls):
    seen = {seed}; todo = [seed]
    while todo:
        for e in todo.pop().edges:
            if e in walls: continue
            for f in e.link_faces:
                if f not in seen: seen.add(f); todo.append(f)
    return seen

def cap(bm, chain, mat, push, rings=((.72, .7), (.35, 1.))):
    """Ferme un contour par des anneaux qui avancent de push vers le centre."""
    mid = sum((v.co for v in chain), Vector()) / len(chain); prev = chain; made = []
    for size, deep in rings:
        ring = [bm.verts.new(mid + (v.co - mid) * size + Vector(push) * deep) for v in chain]
        for i in range(len(chain)):
            j = (i + 1) % len(chain); made.append(bm.faces.new((prev[i], prev[j], ring[j], ring[i])))
        prev = ring
    tip = bm.verts.new(mid + Vector(push))
    for i in range(len(chain)): made.append(bm.faces.new((prev[i], prev[(i + 1) % len(chain)], tip)))
    for f in made: f.material_index = mat; f.smooth = True
    return made

def cone(bm, at, up, radius, mat, sides=5):
    up = Vector(up); side = up.orthogonal().normalized(); other = up.normalized().cross(side)
    base = [bm.verts.new(Vector(at) + radius * (side * math.cos(2 * math.pi * i / sides) + other * math.sin(2 * math.pi * i / sides))) for i in range(sides)]
    tip = bm.verts.new(Vector(at) + up); made = [bm.faces.new((base[i], base[(i + 1) % sides], tip)) for i in range(sides)]
    for f in made: f.material_index = mat; f.smooth = True
    return base + [tip]

def separate(bm, faces, name, materials, scene):
    """Sort des faces du maillage dans un nouvel objet."""
    bm.verts.index_update(); other = bm.copy(); bm.faces.index_update(); keep = {f.index for f in faces}
    other.faces.ensure_lookup_table(); bm.faces.ensure_lookup_table()
    bmesh.ops.delete(other, geom=[f for f in other.faces if f.index not in keep], context='FACES')
    bmesh.ops.delete(bm, geom=list(faces), context='FACES')
    return finish(other, name, materials, scene)

def finish(bm, name, materials, scene):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    for m in materials: me.materials.append(m)
    o = bpy.data.objects.new(name, me); scene.collection.objects.link(o); return o

def open_mouth(bm, gum, tooth):
    """Fend la tête le long du pli, ferme palais et mâchoire, pose les dents. Marque les sommets de la mâchoire."""
    jaw = bm.verts.layers.int.new('machoire')
    zone = [f for f in bm.faces if f.calc_center_median().x > CORNER - .012 and abs(f.calc_center_median().y) < CHEEK and f.calc_center_median().z < .0]
    near = {v for f in bm.faces for v in f.verts if v.co.x > .33}
    for v in near: v.co.z -= lip(v.co.x)
    zone = [f for f in zone if max(v.co.x for v in f.verts) > CORNER]
    cut = slice_(bm, zone, (0, 0, 0), (0, 0, 1))
    cut = [e for e in cut if min(v.co.x for v in e.verts) > CORNER - .002]; chain = loops(cut)[0]; line = {e for e in cut if e.verts[0] in chain}
    print('GUEULE contour', len(chain), [tuple(round(c, 3) for c in chain[i].co) for i in (0, len(chain) // 2, -1)])
    for v in bm.verts:
        if v.co.x > .33 and v.is_valid: v.co.z += lip(v.co.x)
    bmesh.ops.split_edges(bm, edges=list(line))
    low, high = [], []
    for e in bm.edges:
        if not e.is_boundary: continue
        c = e.link_faces[0].calc_center_median(); (low if c.z < lip(c.x) else high).append(e)
    print('GUEULE bords', [len(c) for c in loops(low)], [len(c) for c in loops(high)]); lower, upper = loops(low)[0], loops(high)[0]
    for f in bm.faces:
        c = f.calc_center_median()
        if c.x > CORNER - .01 and c.z < lip(c.x) and abs(c.y) < CHEEK + .01:
            for v in f.verts: v[jaw] = 1
    for name, ring, push, up in (('bas', lower, (0, 0, -.013), 1), ('haut', upper, (0, 0, .015), -1)):
        if (ring[0].co.y < 0) != (up > 0): ring.reverse()
        a, b = ring[-1], ring[0]; back = [bm.verts.new(a.co.lerp(b.co, k / 6)) for k in range(1, 6)] if a is not b else []
        faces = cap(bm, ring + back, gum, push, ((.88, .55), (.5, 1.)))
        mid = sum((v.co for v in ring), Vector()) / len(ring); teeth = []; along = [0]
        for i in range(1, len(ring)): along.append(along[-1] + (ring[i].co - ring[i-1].co).length)
        n = 11 if up < 0 else 10
        for k in range(n):
            s = along[-1] * (.10 + .80 * (k + .5 * (up > 0)) / (n - .5)); i = max(1, next((j for j, x in enumerate(along) if x >= s), len(along) - 1)); u = (s - along[i-1]) / max(1e-9, along[i] - along[i-1])
            p = ring[i-1].co.lerp(ring[i].co, u); inward = (mid - p); inward.z = 0; inward.normalize(); big = 1.5 if k in (2, n - 3) else 1
            teeth += cone(bm, p + inward * .0055 + Vector((0, 0, -.002 * up)), (0, 0, up * .0085 * big), .0032 * (1.15 if big > 1 else 1), tooth)
        if up > 0:
            for v in {v for f in faces for v in f.verts if f.is_valid} | set(teeth) | set(ring): v[jaw] = 1

def run(o, scene, materials):
    """materials : peau, chair, dent, moelle. Rend corps, cornes et bout de queue."""
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); out = {}
    charge = bm.loops.layers.uv.new('charge')  # x : rang du segment, y : 1 sur la corne
    for s, k in (('L', 1), ('R', -1)):
        zone = [f for f in bm.faces if HORN_CUT - .03 < f.calc_center_median().y * k < HORN_CUT + .03 and math.hypot(f.calc_center_median().x - HORN_AXIS[0], f.calc_center_median().z - HORN_AXIS[1]) < HORN_REACH]
        cut = set(slice_(bm, zone, (0, HORN_CUT * k, 0), (0, k, 0))); chain = loops(cut)[0]; wall = {e for e in cut if e.verts[0] in chain and e.verts[1] in chain}
        tip = Vector(SEGMENTS[3]) * 1; tip.y *= k; seed = min(bm.faces, key=lambda f: (f.calc_center_median() - tip).length); horn = reach(bm, seed, wall)
        stump = [f for f in bm.faces if f not in horn and .052 < f.calc_center_median().y * k <= HORN_CUT and math.hypot(f.calc_center_median().x - HORN_AXIS[0], f.calc_center_median().z - HORN_AXIS[1]) < .046 and f.calc_center_median().z > .004]
        for f in list(horn) + stump:
            c = f.calc_center_median(); i = min(range(6), key=lambda i: (c - Vector((SEGMENTS[i][0], SEGMENTS[i][1] * k, SEGMENTS[i][2]))).length)
            for l in f.loops: l[charge].uv = ((i + .5) / 6, 1)
        print('CORNE', s, 'faces', len(horn), 'contour', len(chain))
        assert len(horn) < len(bm.faces) / 2, 'la corne tient encore à la tête'
        bmesh.ops.split_edges(bm, edges=list(wall)); horn = reach(bm, seed, set())
        rim = [e for e in bm.edges if e.is_boundary]; inner = [e for e in rim if e.link_faces[0] in horn]; outer = [e for e in rim if e.link_faces[0] not in horn]
        horn |= set(cap(bm, loops(inner)[0], 3, (0, -.004 * k, 0))); cap(bm, loops(outer)[0], 3, (0, .010 * k, .002))
        out[f'Corne.{s}'] = separate(bm, horn, f'Corne.{s}', materials, scene)
    d = Vector(TAIL_DIR).normalized(); at = Vector(TAIL_AT)
    zone = [f for f in bm.faces if (f.calc_center_median() - at).length < .12]
    cut = set(slice_(bm, zone, at, d)); chain = loops(cut)[0]; wall = {e for e in cut if e.verts[0] in chain}
    seed = min(bm.faces, key=lambda f: f.calc_center_median().x); bmesh.ops.split_edges(bm, edges=list(wall)); end = reach(bm, seed, set())
    print('QUEUE faces', len(end), 'contour', len(chain)); assert len(end) < len(bm.faces) / 2, 'la queue tient encore au corps'
    rim = [e for e in bm.edges if e.is_boundary]; inner = [e for e in rim if e.link_faces[0] in end]; outer = [e for e in rim if e.link_faces[0] not in end]
    end |= set(cap(bm, loops(inner)[0], 1, -d * .006)); cap(bm, loops(outer)[0], 1, d * .010)
    out['Queue'] = separate(bm, end, 'Queue', materials, scene)
    open_mouth(bm, 1, 2)
    print('BORDS restants', sum(e.is_boundary for e in bm.edges)); jaw = bm.verts.layers.int['machoire']; bm.verts.index_update()
    marked = [v.index for v in bm.verts if v[jaw]]; out['Corps'] = finish(bm, 'Corps', materials, scene)
    return out, set(marked)
