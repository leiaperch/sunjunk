"""Drip : repères, bonbonne, tuyau, pistolet à peinture et mouvements."""
from gestes import *
import os
SPEED = 5.4
FLOOR, SCALE = -.4905, 1.85 / .981
GUN, TANK = .92, 1.02
MARKS = {
    'hips': ((-.01, 0, -.06), (-.01, 0, 0)), 'spine': ((-.01, 0, 0), (-.01, 0, .09)), 'chest': ((-.01, 0, .09), (-.02, 0, .225)),
    'neck': ((-.02, 0, .225), (0, 0, .275)), 'head': ((0, 0, .275), (.005, 0, .39)), 'hair1': ((.02, 0, .40), (.03, 0, .45)), 'hair2': ((.03, 0, .45), (.04, 0, .49)),
    'clav': ((-.02, .025, .21), (-.02, .108, .195)), 'upper': ((-.02, .108, .195), (-.015, .188, .082)), 'fore': ((-.015, .188, .082), (.012, .256, -.03)),
    'hand': ((.012, .256, -.03), (.03, .282, -.085)), 'fing1': ((.03, .282, -.085), (.03, .297, -.12)), 'fing2': ((.03, .297, -.12), (.025, .302, -.158)),
    'thigh': ((-.01, .055, -.10), (-.002, .10, -.265)), 'shin': ((-.002, .10, -.265), (-.028, .098, -.425)),
    'foot': ((-.028, .098, -.425), (.025, .112, -.47)), 'toe': ((.025, .112, -.47), (.065, .122, -.476)), 'pad': ((-.02, .108, .195), (-.02, .17, .24)),
}
def region(c, w):
    """La crête plie à peine, la tête reste rigide."""
    if c[2] > .39: a = ramp(c[2], .40, .49); return {'head': 1 - a, 'hair1': a * .6, 'hair2': a * .4}
    if c[2] > .29: return {'head': 1}

GRIP, NOZZLE, INLET = vec(0, .415, -.165), vec(0, .055, .01), vec(0, .45, -.285)
turn_gun = lambda q: np.array(rot(90) @ (q - GRIP)) * GUN
TANK_AT = vec(-.33, 0, .09); LINKS = 14; COLOURS = ('2fdc9a', 'ff3d6e', 'ffd02e', '3f8bff')
def bandolier(body, sk):
    """Sangle jaune en travers du torse, de l'épaule gauche à la hanche droite, plaquée sur le corps."""
    s = sk.scale; mid = (vec(-.01, .06, .225) + vec(-.01, -.075, .02)) / 2; c = (mid - vec(0, 0, sk.floor)) * s; along = unit(vec(0, .135, .205)); normal = np.cross(along, vec(1, 0, 0)); v = []; N = 96; W = .026; reach = np.empty((N, 2)); rays = []
    for i in range(N):
        a = 2 * math.pi * i / N; r = vec(1, 0, 0) * math.cos(a) + along * math.sin(a); rays.append(r)
        for j, w in enumerate((-W, W)):
            o = c + normal * w; ok, at, _, _ = body.ray_cast(Vector(o), Vector(r)); reach[i, j] = min(np.linalg.norm(np.array(at) - o), .36) if ok else .3
    # Bande tendue : le plus loin des rayons voisins, puis adouci, pour ne pas suivre les plis du vêtement.
    reach = np.max([np.roll(reach, k, 0) for k in range(-2, 3)], 0)
    for _ in range(6): reach = (np.roll(reach, 1, 0) + 2 * reach + np.roll(reach, -1, 0)) / 4
    for i, r in enumerate(rays):
        for j, w in enumerate((-W, W)):
            o = c + normal * w; v += [o + r * (reach[i, j] - .006), o + r * (reach[i, j] + .016)]
    ring = lambda i, k: (i % N) * 4 + k; f = [(ring(i, a), ring(i + 1, a), ring(i + 1, b), ring(i, b)) for i in range(N) for a, b in ((0, 1), (1, 3), (3, 2), (2, 0))]
    o = solid('Sangle', v, f, paint('jaune', 'ffc92e', 0, .45)); o.data.polygons.foreach_set('use_smooth', [True] * len(f))
    e = o.modifiers.new('arêtes', 'EDGE_SPLIT'); e.split_angle = math.radians(50); bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier='arêtes')
    src = body.data.vertices; names = {g.index: g.name for g in body.vertex_groups}
    from mathutils.kdtree import KDTree
    kd = KDTree(len(src)); [kd.insert(x.co, x.index) for x in src]; kd.balance()
    for x in o.data.vertices:
        w = {}
        for _, i, d in kd.find_n(x.co, 4):
            for g in src[i].groups:
                n = names[g.group]
                if n in ('hips', 'spine', 'chest', 'clav.L', 'neck'): w[n] = w.get(n, 0) + g.weight / (d + .01)
        w = w or {'chest': 1}; tot = sum(w.values())
        for n, y in w.items(): (o.vertex_groups.get(n) or o.vertex_groups.new(name=n)).add([x.index], y / tot, 'REPLACE')
    o.parent = sk.obj; o.modifiers.new('a', 'ARMATURE').object = sk.obj; return o

def dress(body, sk, here):
    src = os.path.join(here, 'armes/source/peinture.glb'); col = os.path.join(here, 'armes/peinture-couleur.jpg')
    lean = math.atan2(-.185, -.17); m = Matrix.Scale(TANK, 4) @ Matrix.Rotation(-lean, 4, 'Z') @ Matrix.Translation((-.045, .268, 0)); far = unit(vec(-.17, -.185, 0))
    tank = piece('Bonbonne', src, m, 3400, lambda c: c.y < -.05 and (np.array(c) - vec(.045, -.268, 0)).dot(far) < .158, col)
    tank.data.transform(Matrix.Translation(Vector(TANK_AT * vec(1, 1, 0) + vec(0, 0, (TANK_AT[2] - FLOOR) * SCALE)))); tank.vertex_groups.new(name='chest').add(range(len(tank.data.vertices)), 1, 'REPLACE'); tank.parent = sk.obj; tank.modifiers.new('a', 'ARMATURE').object = sk.obj
    out = np.array(m @ Vector((.10, -.23, .225))) + TANK_AT * vec(1, 1, 0) + vec(0, 0, (TANK_AT[2] - FLOOR) * SCALE); sk.valve = out - sk.head['chest']
    bandolier(body, sk)
    gun = piece('Pistolet', src, Matrix.Scale(GUN, 4) @ Matrix.Rotation(math.pi / 2, 4, 'Z') @ Matrix.Translation(Vector(-GRIP)), 3000, lambda c: c.y > -.05, col)
    sk.hose = hose(); drops(); return {'pistolet': gun}

HOSE = 1.30
def hose():
    """Tuyau à maillons de longueur fixe, porté par sa propre chaîne d'os."""
    arm = bpy.data.armatures.new('Tuyau-os'); o = bpy.data.objects.new('Tuyau-os', arm); o['suit'] = 1; bpy.context.scene.collection.objects.link(o); bpy.context.view_layer.objects.active = o; bpy.ops.object.mode_set(mode='EDIT'); d = HOSE / LINKS
    for i in range(LINKS): b = arm.edit_bones.new(f't{i}'); b.head, b.tail = (0, 0, i * d), (0, 0, (i + 1) * d)
    bpy.ops.object.mode_set(mode='OBJECT'); n = LINKS * 2; v, f = tube([(0, 0, HOSE * i / n) for i in range(n + 1)], .017, 8); m = solid('Tuyau', v, f, paint('tuyau', 'ff5a86', 0, .4))
    for x in m.data.vertices:
        u = min(max(x.co.z / d - .5, 0), LINKS - 1); i = int(u); a = u - i
        for j, w in ((i, 1 - a), (i + 1, a)):
            if w > 0 and j < LINKS: (m.vertex_groups.get(f't{j}') or m.vertex_groups.new(name=f't{j}')).add([x.index], w, 'REPLACE')
    m.parent = o; m.modifiers.new('a', 'ARMATURE').object = o; return o

def route(A, a, B, b):
    """Points à pas constant d'une courbe de A à B, dont le ventre s'ajuste pour garder la longueur du tuyau."""
    u = np.linspace(0, 1, 81)[:, None]
    def curve(h): P, Q = A + a * h, B + b * h; return (1 - u) ** 3 * A + 3 * u * (1 - u) ** 2 * P + 3 * u ** 2 * (1 - u) * Q + u ** 3 * B
    lo, hi = .05, 2.5
    for _ in range(24):
        h = (lo + hi) / 2; L = np.linalg.norm(np.diff(curve(h), axis=0), axis=1).sum(); lo, hi = (h, hi) if L < HOSE else (lo, h)
    c = curve(h); s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(c, axis=0), axis=1))]; g = np.linspace(0, s[-1], LINKS + 1); return np.column_stack([np.interp(g, s, c[:, i]) for i in range(3)])

HIT, SPRAY, STOP, DROPS = .70, .12, .42, 72
def drops():
    for i in range(DROPS):
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=3, radius=1); o = bpy.context.object; o.name = f'Goutte.{i}'; o['suit'] = 1; o['effet'] = 1; o.data.polygons.foreach_set('use_smooth', [True] * len(o.data.polygons)); o.data.materials.append(paint(f'goutte{i % 4}', COLOURS[0 if i % 5 else 1 + i // 5 % 3], 0, .3))
SHOTS = {}
def follow(sk, f, posed, clip, t, pose):
    """Tuyau entre la bonbonne et le pistolet, et gouttes de peinture pendant le jet."""
    D, P, props, _ = posed; R, O = props['pistolet']; A = P['chest'] + D['chest'] @ sk.valve; B = O + R @ turn_gun(INLET)
    pts = route(A, D['chest'] @ vec(-.10, -.75, -.25), B, unit(R @ vec(-.35, 0, -1)) * .75 + vec(-.1, -.15, 0)); ref = vec(1, 0, 0)
    for i in range(LINKS):
        d = unit(pts[i + 1] - pts[i]); ref = unit(ref - d * d.dot(ref)); m = np.eye(4); m[:3, :3] = np.column_stack([ref, np.cross(d, ref), d]); m[:3, 3] = pts[i]
        pb = sk.hose.pose.bones[f't{i}']; rest = np.array(pb.bone.matrix_local); base = np.eye(4); base[:3, 3] = rest[:3, 3]; loc, q, _ = Matrix(np.linalg.inv(rest) @ m @ np.linalg.inv(base) @ rest).decompose()
        pb.rotation_mode = 'QUATERNION'; pb.location, pb.rotation_quaternion = loc, q; pb.keyframe_insert('location', frame=f); pb.keyframe_insert('rotation_quaternion', frame=f)
    if not SHOTS:
        rng = np.random.default_rng(3)
        for i in range(DROPS):
            b = SPRAY + (STOP - SPRAY) * i / DROPS; r, o = pose('coup', b)[2]['pistolet']; SHOTS[i] = (b, o + r @ turn_gun(NOZZLE), r @ (rng.normal(0, 1, 3) * (0, .9, .7) + vec(rng.uniform(9, 13), 0, 0)), rng.uniform(.016, .042), rng.uniform(1.8, 4.2))
    for i, (b, o, v, size, splat) in SHOTS.items():
        g = bpy.data.objects[f'Goutte.{i}']; age = t - b; s = (1e-3,) * 3; at = o
        if clip == 'coup' and age > 0:
            fall = (v[2] + math.sqrt(v[2] ** 2 + 18 * o[2])) / 9; q = min(age, fall); at = o + v * q + vec(0, 0, -4.5 * q * q)
            grow = min(1, .4 + age * 5); out = 1 - ramp(t, HIT - .12, HIT); s = (size * grow * 1.4, size * grow, size * grow) if age < fall else (size * splat * out,) * 2 + (.012 * out + 1e-4,)
        g.location, g.scale = at, s; g.keyframe_insert('location', frame=f); g.keyframe_insert('scale', frame=f)

def gun(at, to, up=(0, 0, 1), world=False):
    x = unit(np.array(to, float)); z = np.array(up, float); z = unit(z - x * x.dot(z)); return held('pistolet', at, np.column_stack([x, np.cross(z, x), z]), world=world)
def trigger(g, fingers, elbow): return on(g, (0, 0, 0), (-.12, 0, 1), fingers, elbow, .028, 62)

def idle(sk, t):
    """Il attend, vexé : main sur la hanche, pied qui tape, tête qui juge."""
    w = 2 * math.pi * t / 3.2; b = math.sin(w * 2); tap = max(0, math.sin(2 * math.pi * t / .4)) if t % 3.2 < 1.6 else 0
    tilt = spline([(0, (10, -9)), (1.1, (10, -9)), (1.4, (-14, 10)), (2.6, (-14, 10)), (3., (10, -9))], t, 3.2)
    p = {'at': vec(-.02, -.05, -.030 - .006 * b), 'hips': (10, 0, 6), 'spine': (-4, -2 + b, -4), 'chest': (-5, -5 - 1.2 * b, -4), 'neck': (tilt[0] * .3, 3, tilt[1] * .3), 'head': (tilt[0] * .7, 5, tilt[1] * .7), 'hair1': (0, 1.5 * b, 0), 'hair2': (0, 2 * b, 0), 'clav.L': (0, 0, -3)}
    g = gun((.22, -.31, .02 + .008 * b), (.62, -.38, .70), (-.7, 0, .6))
    hands(p, flat((-.03, .06, -.34), (-.1, -1, -.25), (.75, -.25, -.65), 38, (-.5, 1, -.1)), trigger(g, (.7, -.2, .5), (-.5, -.8, -.8)))
    p.update(stand(sk, 'L', .06, .02, (14, 24))); p['foot.L']['turn'] = (14, -17 * tap, 0); p['foot.L']['at'] = p['foot.L']['at'] + vec(-.012 * tap, 0, .015 * tap); return p

RUN = .47
def run(sk, t):
    """Genoux hauts et buste droit : il fait tout pour ne pas marcher dans sa peinture."""
    ph = t / RUN; w = 2 * math.pi; c, s = math.cos(w * ph), math.sin(w * ph); b = math.cos(2 * w * (ph - .42))
    p = {'at': vec(.0, 0, -.115 + .046 * b), 'hips': (-8 * c, 3, 4 * s), 'spine': (4 * c, 0, -3 * s), 'chest': (8 * c, -2, -2 * s), 'neck': (-3 * c, 3, 0), 'head': (-3 * c, 7 + 3 * b, 0), 'hair1': (0, 5 * math.cos(2 * w * (ph - .55)) - 4, 0), 'hair2': (0, 6 * math.cos(2 * w * (ph - .62)) - 4, 0)}
    g = gun((.27 - .03 * c, -.27, -.04 + .03 * b), (.80, -.30, .42), (-.42, 0, .85))
    hands(p, free((.10 + .20 * c, .20, -.20 + .15 * c), 35, (-.8, .8, -.2)), trigger(g, (.7, -.1, .5), (-.5, -.8, -.8)))
    p.update(stride(sk, ph, SPEED, RUN, .25, x0=.05, knee=1.38, back=.80, toe_out=8, fore=.20)); return p

def hit(sk, t):
    """Grand geste de peintre, de droite à gauche. Jet de 0,12 à 0,42 s."""
    K = lambda *k: spline(k, t)
    yaw, cy, lean, side, x, z = K((0, (-6, -6, 0, 0, 0, -.03)), (.11, (-22, -26, -6, 5, -.03, -.04)), (.27, (2, 0, 5, 0, .09, -.09)), (.42, (20, 26, 3, -5, .12, -.08)), (.52, (16, 20, -5, -5, .07, -.05)), (HIT, (-6, -6, 0, 0, 0, -.03)))
    a, lift, up = K((0, (-18, .02, .75)), (.11, (-44, .10, .10)), (.27, (0, .03, -.10)), (.42, (42, .12, .12)), (.52, (36, .34, .9)), (HIT, (-18, .02, .75))); r = math.radians(a); far = K((0, .36), (.12, .47), (.42, .47), (.54, .40), (HIT, .36))[0]
    g = held('pistolet', (far * math.cos(r) + x, -.06 + far * math.sin(r) - .06 * math.cos(r), 1.17 + lift + z), aim_x((math.cos(r), math.sin(r), up)), world=True)
    out = K((0, (.10, .20, -.34)), (.13, (.24, .12, -.16)), (.30, (.12, .38, -.12)), (.44, (-.02, .42, -.14)), (.55, (.02, .32, -.26)), (HIT, (.10, .20, -.34)))
    p = {'at': vec(x, 0, z), 'hips': (yaw, lean * .5, side), 'spine': (cy * .4, lean * .3, side * .5), 'chest': (cy * .6, lean, 0), 'neck': (-(yaw + cy) * .3 + a * .15, 2, 0), 'head': (-(yaw + cy) * .4 + a * .25, 3, -side), 'hair1': (0, K((0, 0), (.14, 6), (.3, -8), (.45, 4), (HIT, 0))[0], 0)}
    hands(p, free(out, 20, (-.7, .4, -.7)), trigger(g, (.95, .1, .1), (-.3, -.9, -.6)))
    p.update(lunge(sk, t, HIT, .24, .04, .20, .46, heel=22, push=.32)); return p
def aim_x(to): x = unit(np.array(to, float)); z = vec(0, 0, 1); z = unit(z - x * x.dot(z)); return np.column_stack([x, np.cross(z, x), z])
from gestes_plus import *
DANCE, PAINT = 1.6, 1.0
def dance(sk, t):
    """Il signe le ciel d'un jet de peinture en balançant les hanches."""
    w = 2 * math.pi * t / DANCE; c, s = math.cos(w), math.sin(w); b = abs(s)
    p = {'at': vec(0, .045 * c, -.05 + .035 * b), 'hips': (6 * c, 2, -9 * c), 'spine': (-3 * c, -3, 6 * c), 'chest': (-6 * c, -7, 6 * c), 'neck': (0, -5, 0), 'head': (8 * c, -14, -7 * c), 'hair1': (0, 5 * math.sin(2 * w), 0), 'clav.R': (0, 0, 6)}
    g = gun((.20, -.27 + .05 * c, .20 + .04 * b), (.45, .10 + .32 * c, 1), (-1, 0, .45)); p.update(stand(sk, 'L', .03, .05, (16, 16)))
    for f, k in (('foot.L', 1), ('foot.R', -1)): u = max(0, k * s) ** 2; p[f]['turn'] = (p[f]['turn'][0], 26 * u, 0); p[f]['toe'] = -26 * u; p[f]['at'] = p[f]['at'] + vec(.015, 0, .06) * u
    return hands(p, free((.06, .34, .02 + .10 * s), 15, (-.5, .3, -1)), trigger(g, (.7, -.2, .5), (-.4, -1, -.6)))
def paint_all(sk, t):
    """Chef-d'oeuvre : un grand tour de bras au-dessus de la tête, puis le jet vers le sol. Départ à 0,34 s."""
    K = lambda *k: spline(k, t)
    yaw, cy, lean, x, z = K((0, (-6, -6, 0, 0, -.03)), (.20, (-24, -26, -12, -.06, .02)), (.36, (8, 10, 14, .14, -.13)), (.62, (12, 14, 12, .15, -.12)), (PAINT, (-6, -6, 0, 0, -.03)))
    at = K((0, (.33, -.20, 1.12)), (.13, (.12, -.52, 1.45)), (.23, (.18, -.28, 1.62)), (.36, (.50, -.12, 1.08)), (.62, (.50, -.06, 1.06)), (PAINT, (.33, -.20, 1.12))); to = K((0, (.9, -.3, .4)), (.13, (-.2, -.7, .8)), (.23, (.3, .1, 1)), (.36, (1, 0, -.42)), (.62, (1, .14, -.40)), (PAINT, (.9, -.3, .4)))
    g = held('pistolet', at, aim_x(to) if abs(unit(np.array(to))[2]) < .97 else aim_x((.24, .1, 1)), world=True); out = K((0, (.10, .20, -.34)), (.2, (.20, .30, .10)), (.38, (-.12, .42, -.06)), (.62, (-.10, .42, -.08)), (PAINT, (.10, .20, -.34)))
    p = {'at': vec(x, 0, z), 'hips': (yaw, lean * .5, 0), 'spine': (cy * .4, lean * .3, 0), 'chest': (cy * .6, lean, 0), 'neck': (-(yaw + cy) * .35, -lean * .3, 0), 'head': (-(yaw + cy) * .4, -lean * .3, 0), 'hair1': (0, K((0, 0), (.2, 10), (.38, -12), (.55, 5), (PAINT, 0))[0], 0)}
    hands(p, free(out, 20, (-.7, .4, -.7)), trigger(g, (.95, .1, .1), (-.3, -.9, -.6))); p.update(lunge(sk, t, PAINT, .30, .10, .33, .66, heel=26, push=.46)); return p
plus = Extra('pistolet', hit, (np.column_stack([unit(vec(.9, .45, 0)), vec(0, 0, 1), np.cross(unit(vec(.9, .45, 0)), vec(0, 0, 1))]), vec(.18, -.46, .07)))
CLIPS = {'repos': (idle, 3.2, True), 'course': (run, RUN, True), 'coup': (hit, HIT, False), 'super': (paint_all, PAINT, False), 'victoire': (dance, DANCE, True), **plus.clips()}
