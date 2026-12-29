"""Repères, épaulettes et portière de Roz."""
import bpy, bmesh, math
import numpy as np
from mathutils import Matrix, Vector
from corps import *
HEIGHT = 2.1
FLOOR, SCALE = -.4906, HEIGHT / .981
TRIS = 24000
HAIR_FROM = (.30 - FLOOR) * SCALE
MARKS = {
    'hips': ((.045, 0, -.10), (.043, 0, -.03)), 'spine': ((.043, 0, -.03), (.037, 0, .06)), 'chest': ((.037, 0, .06), (.040, 0, .205)),
    'neck': ((.040, 0, .205), (.048, 0, .25)), 'head': ((.048, 0, .25), (.045, 0, .36)),
    'hair1': ((.005, 0, .345), (-.07, .045, .385)), 'hair2': ((-.07, .045, .385), (-.14, .09, .36)),
    'clav': ((.03, .03, .175), (.015, .125, .15)), 'upper': ((.015, .125, .15), (.012, .235, .02)), 'fore': ((.012, .235, .02), (.072, .305, -.092)),
    'hand': ((.072, .305, -.092), (.085, .322, -.135)), 'fing1': ((.085, .322, -.135), (.088, .332, -.162)), 'fing2': ((.088, .332, -.162), (.084, .334, -.188)),
    'thigh': ((.040, .085, -.14), (.045, .112, -.285)), 'shin': ((.045, .112, -.285), (.015, .122, -.42)),
    'foot': ((.015, .122, -.42), (.085, .125, -.472)), 'toe': ((.085, .125, -.472), (.13, .127, -.476)),
    'pad': ((.015, .125, .15), (.015, .19, .20)),
}
PAD_SINK = {'L': .015, 'R': .012}
DOOR_SIZE, DOOR_DEPTH = 1.08, .62
GRIP = vec(-.10, 0, .02)
# Poignée inclinée : le pouce monte vers l'intérieur, poignet droit.
BAR = rot(0, 0, -60)

def surface(body, origin, towards):
    ok, at, no, _ = body.ray_cast(Vector(origin), Vector(unit(towards)))
    if not ok: raise RuntimeError('rayon sans impact')
    return np.array(at), np.array(no)

def mesh(name, verts, faces, mats, idx):
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(v) for v in verts], [], faces)
    for m in mats: me.materials.append(m)
    for p, i in zip(me.polygons, idx): p.material_index = i
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o

def hubcap(r):
    """Enjoliveur : profil de révolution, cinq rayons peints, moyeu bombé. Axe +Z."""
    N = 40; prof = [(1, -.10), (1, .02), (.93, .09), (.84, .06), (.80, .02), (.42, .10), (.36, .17), (.20, .23), (0, .25)]
    v, f, k = [], [], []
    for a, h in prof[:-1]: v += [(r * a * math.cos(2 * math.pi * i / N), r * a * math.sin(2 * math.pi * i / N), r * h) for i in range(N)]
    v.append((0, 0, r * prof[-1][1])); n = len(prof) - 1
    for j in range(n - 1):
        for i in range(N):
            f.append((j * N + i, j * N + (i + 1) % N, (j + 1) * N + (i + 1) % N, (j + 1) * N + i))
            k.append({0: 1, 1: 1, 2: 0, 3: 0}.get(j, (0 if i % 8 < 5 else 2) if j == 4 else 0))
    for i in range(N): f.append(((n - 1) * N + i, (n - 1) * N + (i + 1) % N, len(v) - 1)); k.append(1)
    f.append(tuple(range(N - 1, -1, -1))); k.append(2)
    return mesh('Enjoliveur', v, f, [paint('alu', 'cfcbe6', .75, .28), paint('rose', 'ff4f9a', 0, .4), paint('ombre', '3b2f63')], k)

def panel(w, d):
    """Panneau solaire cassé dans un angle : cadre peint, cellules en léger relief. Normale +Z."""
    v, f, k = [], [], []; T = .035
    def box(x0, x1, y0, y1, z0, z1, m):
        b = len(v); v.extend([(x, y, z) for z in (z0, z1) for x, y in ((x0, y0), (x1, y0), (x1, y1), (x0, y1))])
        f.extend([tuple(b + i for i in q) for q in ((0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7))]); k.extend([m] * 6)
    box(-w/2, w/2, -d/2, d/2, 0, T * .55, 1)
    e = .022
    for a in ((-w/2, w/2, -d/2, -d/2 + e), (-w/2, w/2, d/2 - e, d/2), (-w/2, -w/2 + e, -d/2, d/2), (w/2 - e, w/2, -d/2, d/2)): box(*a, -.006, T, 0)
    nx, ny = 4, 3; cw, cd = (w - 2 * e) / nx, (d - 2 * e) / ny
    for i in range(nx):
        for j in range(ny):
            x, y = -w/2 + e + i * cw, -d/2 + e + j * cd
            box(x + .005, x + cw - .005, y + .005, y + cd - .005, T * .5, T * .72, 3 if (i, j) in ((0, 2), (2, 0)) else 2)
    return mesh('Panneau', v, f, [paint('jaune', 'ffc92e', 0, .4), paint('joint', 'a9d8ff'), paint('cellule', '2a45d8', .1, .22), paint('cellule2', '5b3fe0', .1, .22)], k)

def strap(body, a, b, t, width, name):
    """Ceinture de sécurité jaune plaquée sur la manche, autour du bras."""
    axis = unit(b - a); c = a + (b - a) * t; e1 = unit(np.cross(axis, vec(1, 0, 0))); e2 = np.cross(axis, e1); N = 28; v = []
    for w in (-width / 2, width / 2):
        for lift in (.004, .014):
            for i in range(N):
                r = e1 * math.cos(2 * math.pi * i / N) + e2 * math.sin(2 * math.pi * i / N); p = c + axis * w
                hit, _ = surface(body, p + r * .22, -r); v.append(hit + r * lift)
    f = []
    ring = lambda q, i: q * N + i % N
    for i in range(N):
        for q, s in ((0, 1), (1, 3), (3, 2), (2, 0)): f.append((ring(q, i), ring(q, i + 1), ring(s, i + 1), ring(s, i)))
    return mesh(name, v, f, [paint('jaune', 'ffc92e', 0, .4)], [0] * len(f))

PAD_NORMAL = {'R': vec(.10, -.80, .60), 'L': vec(.10, .80, .60)}

def dress(body, sk):
    """Pose l'enjoliveur à droite, le panneau solaire à gauche, et leurs sangles."""
    out = []
    for s, make, normal, spin in (('R', lambda: hubcap(.165), PAD_NORMAL['R'], 0), ('L', lambda: panel(.36, .30), PAD_NORMAL['L'], 14)):
        joint = sk.head[f'upper.{s}']; at, _ = surface(body, joint + unit(normal) * .3, -normal)
        o = make(); z = unit(normal); x = unit(np.cross(vec(0, 1, 0), z)); R = np.column_stack([x, np.cross(z, x), z]) @ rot(spin)
        m = np.eye(4); m[:3, :3] = R; m[:3, 3] = at - z * PAD_SINK[s]; o.data.transform(Matrix(m))
        g = o.vertex_groups.new(name=f'pad.{s}'); g.add(range(len(o.data.vertices)), 1, 'REPLACE'); out.append(o)
        st = strap(body, sk.head[f'upper.{s}'], sk.tail[f'upper.{s}'], .56, .05, f'Sangle.{s}')
        src = body.data.vertices
        st.vertex_groups.new(name=f'upper.{s}').add(range(len(st.data.vertices)), 1, 'REPLACE')
        out.append(st)
    for o in out:
        o.parent = sk.obj; o.modifiers.new('a', 'ARMATURE').object = sk.obj
    return out

def door(path):
    """Portière à l'échelle, dos à x = 0, avec une poignée orange ajoutée côté Roz."""
    before = set(bpy.context.scene.objects); bpy.ops.import_scene.gltf(filepath=path)
    new = [o for o in bpy.context.scene.objects if o not in before]; o = next(o for o in new if o.type == 'MESH')
    m = o.matrix_world.copy(); o.parent = None; o.matrix_world = Matrix(); o.data.transform(m)
    lo = min(v.co.x for v in o.data.vertices); o.data.transform(Matrix.Diagonal((DOOR_SIZE * DOOR_DEPTH, DOOR_SIZE, DOOR_SIZE, 1)) @ Matrix.Translation((-lo, 0, 0)))
    for e in new:
        if e != o: bpy.data.objects.remove(e)
    path3 = [(0, -.14), (-.06, -.13), (-.10, -.09), (-.10, .09), (-.06, .13), (0, .14)]; N = 8; v, f = [], []
    for i, (x, y) in enumerate(path3):
        p, q = path3[max(i - 1, 0)], path3[min(i + 1, len(path3) - 1)]; d = unit(vec(q[0] - p[0], q[1] - p[1], 0)); n = vec(-d[1], d[0], 0)
        v += [tuple(vec(0, 0, .02) + BAR @ (vec(x, y, 0) + .022 * (n * math.cos(2 * math.pi * k / N) + vec(0, 0, 1) * math.sin(2 * math.pi * k / N)))) for k in range(N)]
        if i: f += [((i - 1) * N + k, (i - 1) * N + (k + 1) % N, i * N + (k + 1) % N, i * N + k) for k in range(N)]
    h = mesh('Poignée', v, f, [paint('orange', 'ff7a1a', 0, .45)], [0] * len(f)); h.parent = o; o.name = 'Portière'
    return o
