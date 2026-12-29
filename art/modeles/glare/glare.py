"""Glare : repères, miroir de centrale solaire, pans du manteau et mouvements."""
from gestes_plus import *
SPEED = 5.2
FLOOR, SCALE = -.4905, 1.90 / .983
MARKS = {
    'hips': ((-.01, 0, -.03), (-.01, 0, .03)), 'spine': ((-.01, 0, .03), (-.01, 0, .11)), 'chest': ((-.01, 0, .11), (-.02, 0, .235)),
    'neck': ((-.02, 0, .235), (0, 0, .285)), 'head': ((0, 0, .285), (.005, 0, .42)), 'hair1': ((-.045, 0, .30), (-.065, 0, .235)), 'hair2': ((-.065, 0, .235), (-.075, 0, .165)),
    'clav': ((-.02, .025, .21), (-.012, .125, .19)), 'upper': ((-.012, .125, .19), (-.012, .20, .06)), 'fore': ((-.012, .20, .06), (.03, .28, -.05)),
    'hand': ((.03, .28, -.05), (.05, .30, -.092)), 'fing1': ((.05, .30, -.092), (.065, .31, -.122)), 'fing2': ((.065, .31, -.122), (.08, .32, -.152)),
    'thigh': ((-.01, .05, -.06), (.0, .08, -.24)), 'shin': ((.0, .08, -.24), (-.03, .10, -.42)),
    'foot': ((-.03, .10, -.42), (.02, .113, -.47)), 'toe': ((.02, .113, -.47), (.09, .125, -.478)), 'pad': ((-.012, .125, .19), (-.012, .18, .24)),
    'pan': ((-.05, .045, -.03), (-.10, .075, -.33)),
}
TINTS = []
def prepare(body): TINTS[:] = shades(body, manteau='8b52ea', cheveux='3242b4', peau='c98058', pantalon='ffc92b', haut='1fd0b8', visiere='ff8c1e', blanc='f6f1ff')[::-1]
ARMS = ('upper', 'fore', 'hand', 'fing')
def region(c, w):
    """Cheveux longs sur leurs os, manteau sous la taille partagé entre bassin, cuisses et deux pans ; aucun autre sommet ne suit les pans."""
    tint = TINTS.pop(); x, y, z = c
    if z > .268 or (tint == 'cheveux' and z > .13):
        if tint == 'cheveux' and z < .33 and abs(y) < .14: a = ramp(.335 - z, 0, .15); rest = ramp(.27 - z, 0, .055); return {'head': (1 - a) * (1 - rest), 'hair1': a * .55 * (1 - rest), 'hair2': a * .45 * (1 - rest), 'chest': rest}
        return {'head': 1} if z > .268 else None
    w = {n: v for n, v in w.items() if not n.startswith(('pan', 'hair'))}
    if tint == 'manteau' and z < .10 and abs(y) < .215:
        w = {n: v for n, v in w.items() if not n.startswith(ARMS)} or {'hips': 1}
        if z < -.02:
            u = ramp(-z, .01, .13); s = ramp(y, -.055, .055); f = ramp(x, -.055, .02) * .95
            return {'hips': 1 - u * (1 - .15 * f), 'pan.L': u * s * (1 - f), 'pan.R': u * (1 - s) * (1 - f), 'thigh.L': u * s * f, 'thigh.R': u * (1 - s) * f}
    elif tint == 'pantalon' and abs(y) < .17: w = {n: v for n, v in w.items() if not n.startswith(ARMS)}
    return w or None

LOW, EYE = -.95, .53
def lathe(rows, sides=28):
    """Révolution autour de Z d'un profil (rayon, hauteur)."""
    v = [vec(r * math.cos(2 * math.pi * k / sides), r * math.sin(2 * math.pi * k / sides), z) for r, z in rows for k in range(sides)]; n = len(rows)
    f = [(i * sides + k, i * sides + (k + 1) % sides, (i + 1) * sides + (k + 1) % sides, (i + 1) * sides + k) for i in range(n - 1) for k in range(sides)]
    return v, f + [tuple(range(sides))[::-1], tuple((n - 1) * sides + k for k in range(sides))]
def grip(a, b, r, waves):
    """Manchon à boudins, bords arrondis."""
    n = waves * 6; return [(r * .72, a)] + [(r * (.90 + .10 * abs(math.sin(math.pi * waves * i / n))), a + .006 + (b - a - .012) * i / n) for i in range(n + 1)] + [(r * .72, b)]
def hexagon(scale=1., per=9, soft=.24):
    """Contour (y, z) de l'hexagone aux coins arrondis, plus large en son milieu qu'en haut."""
    c = [np.array(p) * scale for p in ((.115, .215), (.205, .02), (.115, -.215), (-.115, -.215), (-.205, .02), (-.115, .215))]; out = []
    for i, p in enumerate(c):
        a, b = p + (c[i - 1] - p) * soft, p + (c[(i + 1) % 6] - p) * soft
        out += [(1 - u) ** 2 * a + 2 * u * (1 - u) * p + u * u * b for u in np.linspace(0, 1, per)]
    return out
def leaf(name, angle, size, mat):
    """Feuille charnue : largeur en goutte, nervure creusée, pointe recourbée vers l'avant."""
    N, M = 18, 12; v = []; d = vec(0, math.cos(angle), math.sin(angle)); e = vec(0, -math.sin(angle), math.cos(angle))
    base = d * (.215 if abs(d[1]) < .3 else .185) + vec(0, 0, EYE)
    for i in range(N + 1):
        u = i / N; half = size * .30 * math.sin(math.pi * min(1, .10 + .90 * u) ** .80) + .002; bend = .055 * u ** 2.2
        for j in range(2 * M):
            a = 2 * math.pi * j / (2 * M); s = math.cos(a); t = math.sin(a); rib = .010 * math.exp(-(s / .16) ** 2) if t > 0 else 0
            v.append(base + d * (size * (u - .10)) + e * half * s + vec(1, 0, 0) * (bend + (.016 * (1 - .75 * u) * abs(t) ** .7 * (1 if t > 0 else -1)) - rib * (1 - u) + .010 * abs(s) ** 2 * (1 - u)))
    f = [(i * 2 * M + j, i * 2 * M + (j + 1) % (2 * M), (i + 1) * 2 * M + (j + 1) % (2 * M), (i + 1) * 2 * M + j) for i in range(N) for j in range(2 * M)]
    return solid(name, v, f + [tuple(range(2 * M)), tuple(N * 2 * M + j for j in range(2 * M))], mat)
def mirror():
    """Héliostat tenu à la main. Z le long du manche, origine à la prise, face réfléchissante vers +X."""
    import bmesh
    teal, dark = paint('sarcelle', '18b5a6', 0, .4), paint('sarcelle sombre', '0f8f8b', 0, .45); orange, gold = paint('orange cadre', 'ff7a1f', 0, .4), paint('jaune feuille', 'ffcb24', 0, .45); parts = []
    parts.append(solid('Tige', *lathe([(.0, LOW + .02), (.024, LOW + .03), (.024, .24), (.0, .25)][1:3]), dark))
    parts.append(solid('Talon', *lathe([(.026, LOW), (.040, LOW + .008), (.043, LOW + .05), (.037, LOW + .066), (.030, LOW + .07)]), teal))
    parts.append(solid('Manchon bas', *lathe(grip(-.80, -.36, .036, 7)), teal)); parts.append(solid('Manchon', *lathe(grip(-.17, .17, .036, 6)), teal))
    parts.append(solid('Collier', *lathe([(.028, .225), (.046, .232), (.048, .285), (.040, .32), (.030, .33)]), teal))
    loop = [vec(0, .030 + .080 * math.sin(math.pi * u) ** .45, -.135 + .27 * u) for u in np.linspace(0, 1, 33)]; parts.append(solid('Anse', *tube(loop, .015, 12), teal))
    out = hexagon(per=9); K = len(out); sec = [(.034 * math.copysign(abs(math.cos(a)) ** .55, math.cos(a)), .046 * math.copysign(abs(math.sin(a)) ** .55, math.sin(a))) for a in np.linspace(0, 2 * math.pi, 20, endpoint=False)]; v = []
    for p in out:
        r = np.linalg.norm(p); q = p / r
        v += [vec(b, *(p + q * a)) + vec(0, 0, EYE) for a, b in sec]
    n = len(sec); parts.append(solid('Cadre', v, [(i * n + j, i * n + (j + 1) % n, ((i + 1) % K) * n + (j + 1) % n, ((i + 1) % K) * n + j) for i in range(K) for j in range(n)], orange))
    inner = hexagon(.90); parts.append(solid('Dos', [vec(-.022, p[0], p[1] + EYE) for p in inner], [tuple(range(len(inner)))], dark))
    # Glace : deux reflets obliques découpés dans la plaque.
    glass = solid('Glace', [vec(.020, p[0], p[1] + EYE) for p in inner], [tuple(range(len(inner)))], paint('glace', '9fb6d8', 0, .15)); glass.data.materials.append(paint('reflet', 'eef6ff', 0, .1)); glass.data.materials.append(paint('ciel', 'c3d6f0', 0, .1))
    slant = unit(vec(0, .82, .57)); bm = bmesh.new(); bm.from_mesh(glass.data); cuts = (-.115, -.045, .015, .045, .13)
    for k in cuts: bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=vec(0, 0, EYE) + slant * k, plane_no=slant)
    for q in bm.faces: d = (np.array(q.calc_center_median()) - vec(0, 0, EYE)).dot(slant); q.material_index = 1 if -.115 < d < -.045 or .015 < d < .045 else 2 if d > .13 else 0; q.normal_update()
    bm.to_mesh(glass.data); bm.free(); parts.append(glass)
    parts += [leaf('Feuille', math.pi / 2, .235, gold), leaf('Feuille g', math.radians(33), .215, gold), leaf('Feuille d', math.radians(147), .215, gold)]
    for o in parts:
        bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
        if o is not glass: bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode='OBJECT')
        crisp(o, 48)
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in parts]; bpy.context.view_layer.objects.active = parts[0]; bpy.ops.object.join(); parts[0].name = 'Miroir'; return parts[0]
def dress(body, sk, here): melt(body, [sk.head['neck'] + vec(x, y, 0) for x in (-.06, .08) for y in (-.08, .08)], .16, 3); return {'miroir': mirror()}
def follow(*a): pass

FACE = (1, 0, 0)
def pole(at, to, face=FACE, world=True): return held('miroir', at, aim(to, face), world=world)
def right(g, z=0., fingers=(.6, .7, .1), elbow=(-.5, -.8, -.7)): return on(g, (0, 0, z), (0, 0, 1), fingers, elbow, .036, 66)
def left(g, z, fingers=(.6, -.7, .1), elbow=(-.4, .9, -.7)): return on(g, (0, 0, z), (0, 0, 1), fingers, elbow, .026, 70)

def idle(sk, t):
    """Miroir planté comme une hallebarde, main sur la hanche, menton haut : il juge à gauche, puis à droite."""
    w = 2 * math.pi * t / 3.4; b = math.sin(2 * w); look = spline([(0, (13, -7, 4)), (1.2, (13, -7, 4)), (1.6, (-17, -9, -5)), (2.8, (-17, -9, -5)), (3.2, (13, -7, 4))], t, 3.4)
    p = {'at': vec(-.02, .035, -.022 - .005 * b), 'hips': (-8, 0, -4), 'spine': (4, -3 + b, 3), 'chest': (6, -5 - 1.2 * b, 2), 'neck': (look[0] * .35, look[1] * .3, look[2] * .3), 'head': (look[0] * .65, look[1], look[2]), 'hair1': (-look[0] * .3, 6 + b, 0), 'hair2': (-look[0] * .2, 5 + 2 * b, 0)}
    g = pole((.16, -.50, -LOW), (.02, -.05, 1), (1, -.15, 0)); hands(p, hang((.10 + .012 * math.sin(w - .6), .16, -.94)), right(g, .06)); p.update(stand(sk, 'L', .06, .02, (14, 26))); return p

RUN = .46
def run(sk, t):
    """Longues foulées, buste droit, miroir couché sur l'épaule."""
    ph = t / RUN; w = 2 * math.pi; c, s = math.cos(w * ph), math.sin(w * ph); b = math.cos(2 * w * (ph - .42)); d = math.cos(2 * w * (ph - .56))
    p = {'at': vec(.01, 0, -.10 + .042 * b), 'hips': (-8 * c, 6, 3 * s), 'spine': (4 * c, 2, -2 * s), 'chest': (8 * c, 0, -2 * s), 'neck': (-3 * c, 0, 0), 'head': (-3 * c, -2 + 2 * b, 0), 'hair1': (3 * s, 15 + 8 * d, 0), 'hair2': (4 * s, 12 + 9 * math.cos(2 * w * (ph - .62)), 0)}
    g = pole((.27, -.27, .02 + .02 * b), (-.72, -.02, .62), (.62, 0, .72), False); hands(p, free((.10 + .24 * c, .14, -.24 + .12 * c), 28, (-.9, .5, -.4)), right(g, 0, (.4, .8, .3)))
    p.update(stride(sk, ph, SPEED, RUN, .25, x0=.04, knee=1.12, back=.9, toe_out=7)); return p

HIT = .60
def hit(sk, t):
    """Il abaisse le miroir et tient le rayon à deux mains. Rayon tenu de 0,14 à 0,42 s."""
    K = lambda *k: spline(k, t); u = K((0, 0), (.11, 1), (.17, 1.04), (.42, 1), (HIT, 0))[0]; shake = math.sin(t * 70) * .004 * min(1, max(0, u))
    at = vec(.16, -.50, -LOW) * (1 - u) + vec(.40, -.17, .90 + shake) * u; to = vec(.02, -.05, 1) * (1 - u) + vec(.52, .12, .85) * u; face = vec(1, -.15, 0) * (1 - u) + vec(1, 0, -.45) * u
    p = {'at': vec(.05 * u, .035 * (1 - u), -.022 - .075 * u), 'hips': (-8 - 14 * u, 4 * u, -4 * (1 - u)), 'spine': (4 - 10 * u, -3 + 6 * u, 0), 'chest': (6 - 20 * u, -5 + 9 * u, 0), 'neck': (14 * u, -2 - 2 * u, 0), 'head': (4 + 20 * u, -6, 3), 'hair1': (0, 6 + 10 * u + shake * 500, 0), 'hair2': (0, 5 + 8 * u - shake * 500, 0)}
    g = pole(at, to, face); rest = hang((.10, .16, -.94)); hold = left(g, .205); v = ramp(u, .15, .85)
    hands(p, grab(rest, hold, v), right(g, .06 * (1 - u))); p.update(lunge(sk, t, HIT, .22, .02, .14, .44, heel=16, push=.2)); return p
def grab(a, b, u):
    """Main libre qui rejoint une prise : la prise s'applique dès la moitié du trajet, posée sur la trajectoire."""
    return b if u > .5 else a

BEAM = 1.0
def sun(sk, t):
    """Coup de soleil : miroir levé vers le ciel, puis abattu d'un coup. Départ à 0,36 s, tenu jusqu'à 0,8 s."""
    K = lambda *k: spline(k, t)
    at = K((0, (.16, -.50, .95)), (.16, (.20, -.30, 1.36)), (.24, (.22, -.28, 1.40)), (.36, (.44, -.15, .92)), (.80, (.42, -.15, .94)), (BEAM, (.16, -.50, .95))); to = K((0, (.02, -.05, 1)), (.16, (-.12, .06, 1)), (.24, (-.14, .06, 1)), (.36, (.70, .14, .72)), (.80, (.66, .14, .76)), (BEAM, (.02, -.05, 1)))
    face = K((0, (1, -.15, 0)), (.16, (.8, 0, .6)), (.24, (.8, 0, .6)), (.36, (.8, 0, -.7)), (.80, (.8, 0, -.65)), (BEAM, (1, -.15, 0))); lean, z, x = K((0, (-3, -.022, 0)), (.18, (-13, .012, -.05)), (.24, (-14, .015, -.05)), (.36, (13, -.13, .10)), (.80, (10, -.11, .09)), (BEAM, (-3, -.022, 0))); u = K((0, 0), (.14, .6), (.36, 1), (.80, 1), (BEAM, 0))[0]
    p = {'at': vec(x, .035 * (1 - u), z), 'hips': (-8 - 10 * u, lean * .4, -4 * (1 - u)), 'spine': (4 - 8 * u, lean * .5, 0), 'chest': (6 - 18 * u, lean, 0), 'neck': (12 * u, -lean * .3, 0), 'head': (4 + 14 * u, -4 - lean * .5, 0), 'hair1': (0, 6 + K((0, 0), (.24, -8), (.36, 26), (.55, 6), (BEAM, 0))[0], 0), 'hair2': (0, 5 + K((0, 0), (.24, -8), (.40, 28), (.6, 4), (BEAM, 0))[0], 0)}
    g = pole(at, to, face); sweep = K((0, (-.02, .10, -.40)), (.12, (.20, .22, -.10)), (.22, (.16, .16, .34)), (.30, (.34, .0, .14)), (.80, (.30, .02, -.05)), (BEAM, (-.02, .10, -.40)))
    hands(p, grab(free(sweep, 30, (-.45, 1, -.3), (0, -10, 0)), left(g, .205), 1 if .30 < t < .84 else 0), right(g, 0)); p.update(lunge(sk, t, BEAM, .26, .20, .35, .82, heel=20, push=.44)); return p

PREEN = 2.0
def preen(sk, t):
    """Il retourne le miroir vers lui et se recoiffe, un profil après l'autre."""
    w = 2 * math.pi * t / PREEN; c = math.cos(w); b = math.sin(2 * w)
    p = {'at': vec(0, .02 * c, -.03 - .008 * b), 'hips': (-6, 0, 3 * c), 'spine': (-4, 1, -2 * c), 'chest': (-8, 2 + b, -2 * c), 'neck': (-4 + 6 * c, 4, 4 * c), 'head': (-6 + 15 * c, 3, 9 * c), 'hair1': (-6 * c, 4, 0), 'hair2': (-6 * c, 4 + 3 * b, 0)}
    g = pole((.50, -.30, -LOW), (-.03, .03, 1), (-1, .38, .05)); hands(p, free((.10 + .05 * math.sin(w), -.02 + .05 * c, .33 + .03 * b), 28, (.1, 1, -.2)), right(g, .02, (.3, .9, .1))); p.update(stand(sk, 'L', .02, .02, (10, 22))); return p
GROUND = (aim((.88, .47, .03), (0, 0, 1)), vec(-.05, -.62, .06))
plus = Extra('miroir', idle, GROUND)
CLIPS = {'repos': (idle, 3.4, True), 'course': (run, RUN, True), 'coup': (hit, HIT, False), 'super': (sun, BEAM, False), 'victoire': (preen, PREEN, True), **plus.clips()}
