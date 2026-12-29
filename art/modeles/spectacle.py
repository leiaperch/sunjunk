"""Collection « Spectacle de l'école » : cactus, homard, lune et tournesol en carton, posés sur les champions existants.
blender -b <nom>/<nom>.blend --python spectacle.py [--python scene.py] -- …   Le nom vient du fichier ouvert."""
import bpy, math, os, sys
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
from carton import *
TAU = 2 * math.pi
# Couleurs du corps remplacées sous le costume, mêmes paires que Skins.cs.
DYES = {
    'roz': (('e6831f', '1f7d45'), ('2aa197', '239a52'), ('eabc2d', '1f7d45'), ('e65189', 'ffcf1f')),
    'magpie': (('2a4eb4', 'ff6a5e'), ('282b6f', 'ff5a55'), ('e1ba38', 'd32f3a'), ('1dbfd7', '17b3a6')),
    'carom': (('433995', '2440a8'), ('e15692', '2440a8'), ('5f305a', '1b2f85'), ('514285', '8a5cf0')),
    'drip': (('df313c', 'ff7a1f'), ('35cfa4', '35cfa4'), ('e5ce2e', 'ffd21f'), ('4940b2', '3aa7ff')),
}
HIDDEN = {'roz': ('Enjoliveur', 'Panneau', 'Sangle.L', 'Sangle.R')}
def smooth(x, a, b): u = min(1, max(0, (x - a) / (b - a))); return u * u * (3 - 2 * u)
def trunk(low, mid, high):
    """Poids du tronc selon la hauteur : bassin, taille, buste."""
    def w(p): a, b = smooth(p[2], low, mid), smooth(p[2], mid, high); return {'hips': 1 - a, 'spine': a * (1 - b), 'chest': a * b}
    return w
def shell(centre, a, b):
    """Cintre une plaque autour du corps ; a et b : demi-largeurs avant et côté selon la hauteur."""
    def at(turn, lift=0.):
        def bend(u, v, h):
            ra, rb = a(v), b(v); t = turn + u / ((ra + rb) / 2); n = unit(vec(math.cos(t) / ra, math.sin(t) / rb, 0)); return vec(centre(v) + ra * math.cos(t), rb * math.sin(t), v) + n * (h + lift)
        return bend
    return at
def star(r, k=.45): return [(r * (1 if i % 2 == 0 else k) * math.sin(i * TAU / 10), r * (1 if i % 2 == 0 else k) * math.cos(i * TAU / 10)) for i in range(10)]
def leaf(length, width, n=9, tip=1.25, base=.0):
    """Pétale ou feuille, pointe vers les v positifs."""
    side = [(width / 2 * max(base, math.sin(math.pi * (i / n) ** (1 / tip)) ** .8), length * i / n) for i in range(n + 1)]
    return side + [(-x, y) for x, y in side[-2:0:-1]]
def plane(origin, right, up, curl=0., cup=0.):
    """Plaque libre : curl la relève vers la pointe, cup la creuse en travers."""
    right, up = unit(np.array(right, float)), unit(np.array(up, float)); out = np.cross(right, up)
    return lambda u, v, h: np.array(origin, float) + right * u + up * v + out * (h + curl * v * v + cup * u * u)

def roz(c):
    """Cactus : un tonneau de douze lattes, des épines pliées et une fleur trop grande."""
    R = np.random.default_rng(5); low, high, n = .80, 1.40, 12
    k = lambda z: math.sin(math.pi * min(1, max(0, (z - low + .10) / (high - low + .18)))) ** .7
    at = c.fit(.05, low - .05, high + .03, .010); w = trunk(.80, 1.02, 1.28)
    for i in range(n):
        t = (i + .5) * TAU / n; front = math.cos(t); top = high - .05 * (front < -.2) + R.uniform(-.018, .012); bottom = low + R.uniform(-.015, .02); half = .0535
        line = cut([(-half * .86, bottom), (half * .86, bottom + R.uniform(-.012, .012)), (half, (low + high) / 2), (half * .84, top), (-half * .84, top + R.uniform(-.015, .015)), (-half, (low + high) / 2)], i + 10, .005, .07)
        bend = at(t, .004 if i % 2 else -.002); c.sheet(line, bend, '2fa04e', w, second=('45bd5f', '278a45')[i % 2], step=.055, margin=.0045, thick=.006)
        for j in range(4):
            z = bottom + .07 + j * .135 + (.06 if i % 2 else 0)
            if z > top - .04: continue
            u = R.uniform(-.02, .02); p, q = bend(u, z, .005), bend(u, z, .05); c.spike(p, unit(q - p), vec(0, 0, 1), .030 + R.uniform(-.004, .006), 'fff1c9', 'ffd98a', w)
    head = {'head': 1.}; middle = vec(.10, 0, 1.72); way = unit(vec(.55, .62, .62)); p, _ = c.hit(middle, way); core = p + way * .015; side = unit(np.cross(vec(0, 0, 1), way)); up = np.cross(way, side)
    for i in range(6):
        t = i * TAU / 6 + .2; d = math.cos(t) * side + math.sin(t) * up; c.sheet(cut(leaf(.115, .093, 7, .62, .22), 60 + i, .003, .03), plane(core + way * .004 * (i % 2), np.cross(d, way), d, 3.4, 2.), 'ff4fa0', head, second='ff86c0', step=.04, margin=.004, stroke=90, thick=.006)
    for i in range(5):
        t = i * TAU / 5; d = math.cos(t) * side + math.sin(t) * up; c.tube([core, core + way * .035 + d * .012, core + way * .062 + d * .03], lambda x: .0045 + .005 * (x > .9), 'ffd21f', head, 5)

def magpie(c):
    """Homard : quatre plaques devant, quatre derrière, une queue raide et des antennes en cure-pipe."""
    at = c.fit(.02, .66, 1.20, .010); w = trunk(.78, .93, 1.08); tops = (1.165, 1.075, .985, .895)
    for face, turn in enumerate((0, math.pi)):
        for i, top in enumerate(tops):
            half, h = .300, .118; line = [(-half, top)] + [(half * math.cos(math.pi * (1 + s / 10)), top - .045 - (h - .045) * math.sin(math.pi * s / 10) ** .75) for s in range(11)] + [(half, top)]
            if i == 0: line = [(-half * .62, top + .012), (-half, top - .03)] + line[1:-1] + [(half, top - .03), (half * .62, top + .012)]
            def scale(u, v, h, top=top, turn=turn): return at(turn, .001 + .018 * max(0, top - v) / .118)(u, v, h)
            c.sheet(cut(line, 20 + i + face * 7, .003, .05), scale, ('f0413a', 'e5352f')[i % 2], w, second='ff6a52', step=.05, stroke=8, margin=.0045, thick=.006)
    for y in (-.082, .082):
        for x0, x1 in ((.165, .02), (-.115, .02)):
            crest = c.hit(vec(.0, y, 1.0), vec(0, 0, 1)); z = min(1.225, crest[0][2] + .012) if crest else 1.2; a, b, top = vec(x0, y, 1.10), vec(x0 * .82, y, 1.185), vec(x1, y * .95, z)
            def bend(u, v, h, a=a, b=b, top=top): s = v / .16; p = a * (1 - s) ** 2 + 2 * b * s * (1 - s) + top * s * s; d = unit(2 * (b - a) * (1 - s) + 2 * (top - b) * s); o = unit(np.cross(vec(0, 1, 0), d)); o = o if np.dot(o, p - vec(.02, y, 1.0)) > 0 else -o; return p + vec(0, u, 0) + o * h
            c.sheet(cut([(-.026, 0), (.026, 0), (.024, .165), (-.024, .165)], 40, .002, .04), bend, 'f0413a', {'chest': 1.}, second='ff6a52', step=.04, margin=.005)
    hips = {'hips': 1.}; p, d = vec(-.150, 0, .80), 0
    for i in range(5):
        slope = math.radians(66 - 13 * i); way = vec(-math.cos(slope), 0, -math.sin(slope)); up = vec(-math.sin(slope), 0, math.cos(slope)); half, L = .086 - .010 * i, .076
        def bend(u, v, h, p=p, way=way, up=up, half=half): t = u / half * 1.15; return p + way * v + vec(0, half * math.sin(t) * .95, 0) + up * (half * .75 * (math.cos(t) - .55) + h)
        c.sheet(cut([(-half, 0), (half, 0), (half * .96, L * .75), (half * .5, L * 1.25), (-half * .5, L * 1.25), (-half * .96, L * .75)], 50 + i, .003, .04), bend, ('e5352f', 'f0413a')[i % 2], hips, second='ff6a52', step=.045, stroke=8, margin=.007); p = p + way * L - up * .004
    for i, t in enumerate((-58, -29, 0, 29, 58)):
        t = math.radians(t); d = way * math.cos(t) + vec(0, 1, 0) * math.sin(t); c.sheet(cut(leaf(.135, .075, 7, .6, .3), 70 + i, .003, .03), plane(p + up * (.012 - .004 * abs(i - 2)), np.cross(up, d) * -1, d, .9), 'f0413a', hips, second='ff6a52', step=.045, margin=.007)
    head = {'head': 1.}; mid = vec(.045, 0, 1.36); band = []
    for a in np.linspace(math.radians(-8), math.radians(188), 23):
        hit = c.hit(mid, (0.10, math.cos(a), math.sin(a))); band.append(hit[0] if hit else mid + .2 * vec(0, math.cos(a), math.sin(a)))
    r = np.array([np.linalg.norm(b - mid) for b in band]); r = np.convolve(np.pad(r, 3, 'edge'), np.ones(7) / 7, 'valid') + .004; band = [mid + unit(b - mid) * x for b, x in zip(band, r)]
    c.tube(band, .011, 'e5352f', head, 6)
    for s in (-1, 1):
        root = band[11 - s * 3]; c.tube([root - vec(0, 0, .02), root + vec(.01, s * .02, .09), root + vec(.03, s * .035, .115), root + vec(.02, s * .075, .215), root + vec(.05, s * .10, .235), root + vec(.07, s * .175, .275)], .0085, 'f0413a', head, 6)
        e = root + vec(.07, s * .175, .275); c.tube([e - vec(.002, s * .012, .004), e + vec(.012, s * .045, .018)], .017, 'ffd23a', head, 8)

def carom(c):
    """Lune : un grand croissant dressé dans le dos, des étoiles collées partout et une couronne en papier."""
    big, small, shift = .37, .310, .142; tilt = math.radians(38); outer = [(big * math.cos(t), big * math.sin(t)) for t in np.linspace(math.radians(-152), math.radians(152), 40)]
    x = (big ** 2 - small ** 2 + shift ** 2) / (2 * -shift) * -1; edge = [(math.cos(t) * big, math.sin(t) * big) for t in np.linspace(0, TAU, 73)[:-1]]
    keep = [p for p in edge if math.hypot(p[0] + shift, p[1]) > small]; keep.sort(key=lambda p: math.atan2(p[1], p[0])); a = math.atan2(keep[-1][1], keep[-1][0] + shift); inner = [(-shift + small * math.cos(t), small * math.sin(t)) for t in np.linspace(a, -a, 30)]
    turn = lambda p: (p[0] * math.cos(tilt) + p[1] * math.sin(tilt), -p[0] * math.sin(tilt) + p[1] * math.cos(tilt)); line = [turn(p) for p in keep + inner[1:-1]]
    chest = {'chest': 1.}; c.sheet(cut(line, 3, .003, .05), plane(vec(-.185, -.015, 1.40), (0, 1, 0), (-.10, 0, 1), 0, -.12), 'ffd93b', chest, second='ffef8a', step=.075, margin=.010, stroke=32, thick=.016, both=True)
    c.tube([vec(-.07, .115, 1.10), vec(-.162, .115, 1.10)], .028, 'ff9ac4', chest, 8)
    R = np.random.default_rng(12); spots = [((.4, 0, 0), (0, .06, 1.42), .048), ((.4, 0, 0), (0, -.07, 1.33), .040), ((.4, 0, 0), (0, .05, 1.23), .034), ((.4, 0, 0), (0, -.045, 1.13), .042)]
    legs = [(s, z, a) for s in (-1, 1) for z, a in ((.88, .2), (.74, -.9), (.62, .7), (.46, 0), (.33, 1.2), (.80, 2.6), (.52, 2.9))]
    def glue(p, n, r, spin):
        right = unit(np.cross(vec(0, 0, 1), n)); up = np.cross(n, right); right, up = right * math.cos(spin) + up * math.sin(spin), -right * math.sin(spin) + up * math.cos(spin); w = c.near(p); silver = R.random() < .6
        def bend(u, v, h):
            q = p + right * u + up * v; hit = c.tree.ray_cast(Vector(q + n * .08), Vector(-n), .16)[0]; q = np.array(hit) if hit is not None and np.linalg.norm(np.array(hit) - q) < r else q
            return q + n * (h + .006)
        c.sheet(star(r), bend, 'dfe6ff' if silver else 'ffe25a', w, second='ffffff' if silver else 'fff3a8', step=.02, margin=.0015, thick=.005, stroke=20, bare=0, back=False)
    for way, mid, r in spots:
        hit = c.hit(mid, way); hit and glue(hit[0], hit[1], r, R.uniform(-.4, .4))
    V, dom = c.V, np.array([max(k, key=k.get) if k else '' for k in c.skin])
    for bone, zs in (('thigh', (.90, .72)), ('shin', (.52, .34)), ('upper', (1.40, 1.32)), ('fore', (1.20, 1.08))):
        for s in 'LR':
            ring = V[dom == f'{bone}.{s}']
            if not len(ring): continue
            lo, hi = ring[:, 2].min(), ring[:, 2].max()
            for j, f in enumerate((.72, .30)):
                z = lo + (hi - lo) * f; row = ring[abs(ring[:, 2] - z) < .03]
                if not len(row): continue
                a = (.35 if j else -.2) * (1 if s == 'L' else -1) + (math.pi if (j + (s == 'L')) % 2 and bone in ('thigh', 'shin') else 0); hit = c.hit(row.mean(0), (math.cos(a), math.sin(a), 0), .2)
                if hit: glue(hit[0], hit[1], .036 if bone in ('thigh', 'shin') else .026, R.uniform(-.5, .5))
    head = {'head': 1.}; n = 7; ra, rb = .146, .130; around = math.pi * (ra + rb); line = [(-around / 2, 0), (around / 2, 0)] + [(around / 2 - around * (i + .5) / (2 * n), .080 if i % 2 == 0 else .036) for i in range(2 * n)]
    def crown(u, v, h): t = u / ((ra + rb) / 2); f = 1 + v * .9; p = vec((ra * f + h) * math.cos(t), (rb * f + h) * math.sin(t), v); s, k = math.sin(.20), math.cos(.20); return vec(.018, 0, 1.845) + vec(p[0] * k - p[2] * s, p[1], p[0] * s + p[2] * k)
    c.sheet(line, crown, 'ffd93b', head, second='fff0a0', step=.05, margin=.004, stroke=80, thick=.006, both=True)
    for i in range(3):
        t = (i - 1) * .75; p, q = crown(t * .15, .045, .004), crown(t * .15, .045, .05); d = unit(q - p); right = unit(np.cross(vec(0, 0, 1), d)); c.sheet(star(.026), plane(p + d * .004, right, np.cross(d, right)), ('ff7ab8', '7fe0ff', 'ff7ab8')[i], head, step=.03, margin=0, bare=0, thick=.005, back=False)

def drip(c):
    """Tournesol : une collerette de pétales, une tunique en feuilles découpées."""
    at = c.fit(-.005, .70, 1.30, .009); w = trunk(.82, 1.0, 1.2)
    for i in range(8):
        t = (i + .5) * TAU / 8; top = 1.265 - .045 * abs(math.sin(t)); low = .765 + (.03 if i % 2 else 0); half = .080
        line = cut([(-half, top), (-half, .95), (-half * 1.06, low + .07), (-half * .55, low + .05), (0, low), (half * .55, low + .05), (half * 1.06, low + .07), (half, .95), (half, top)], 30 + i, .004, .06)
        c.sheet(line, at(t, .004 if i % 2 else -.002), '35a84c', w, second=('6cc94a', '2b9148')[i % 2], step=.075, margin=.005, stroke=78, thick=.006)
    for s in (-1, 1):
        p = at(0, .02)(s * .02, .93, 0); d = unit(vec(.30, s * .80, .52)); right = unit(np.cross(d, vec(1, 0, .25))); c.sheet(cut(leaf(.15, .09, 9, .8), 80 + s, .003, .03), plane(p, right * (1 if np.cross(right, d)[0] > 0 else -1), d, .5, 1.2), '55bf4a', w, second='8edb55', step=.05, margin=.006, stroke=60, thick=.007, both=True)
    chest = {'chest': .85, 'neck': .15}; heart = vec(-.025, 0, 1.375)
    for row, (n, inner, L, wide, lift, drop) in enumerate(((11, .088, .165, .098, -.004, -.78), (11, .080, .125, .084, .016, -.46))):
        for i in range(n):
            t = (i + .5 * row) * TAU / n; d = unit(vec(math.cos(t), math.sin(t), drop * (.62 + .38 * abs(math.cos(t))) - .16 * math.cos(t))); right = unit(np.cross(d, vec(0, 0, 1))); c.sheet(cut(leaf(L, wide, 8, .75, .28), 90 + i + row * 20, .003, .03), plane(heart + vec(inner * math.cos(t), inner * math.sin(t) * 1.05, lift + .004 * (i % 2)), right, d, (-2.6, -1.5)[row] * (.25 + .75 * abs(math.cos(t))), 1.6), ('ffc21a', 'ffd536')[row], chest, second=('ff9f1a', 'ffe873')[row], step=.05, margin=.0035, thick=.007, both=True)
    ring = [heart + vec(.098 * math.cos(t), .102 * math.sin(t), .030) for t in np.linspace(0, TAU, 25)]; c.tube(ring, .017, 'ff8a1f', chest, 6)

MAKERS = {'roz': roz, 'magpie': magpie, 'carom': carom, 'drip': drip}
def wear(name):
    """Ajoute le costume à la scène ouverte, dans la pose de liaison."""
    rig = bpy.data.objects['Squelette']; before = rig.data.pose_position; rig.data.pose_position = 'REST'; bpy.context.view_layer.update(); body = bpy.data.objects[name.capitalize()]
    c = Costume(body, sorted(MAKERS).index(name) + 1); MAKERS[name](c); o = c.build('Spectacle', rig, os.path.join(HERE, 'spectacle', f'{name}-carton.png')); rig.data.pose_position = before; bpy.context.view_layer.update(); return o
def dye(name):
    """Même remplacement de teintes que le shader du jeu, pour l'aperçu."""
    lin = lambda c: np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4); back = lambda c: np.where(c <= .0031308, c * 12.92, 1.055 * np.clip(c, 0, None) ** (1 / 2.4) - .055)
    mat = bpy.data.objects[name.capitalize()].data.materials[0]; im = next(n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].links[0].from_node.image
    px = np.empty(len(im.pixels), np.float32); im.pixels.foreach_get(px); px = px.reshape(-1, 4); raw = lin(px[:, :3]); out = raw.copy(); a = raw.max(1) + .001
    for f, t in DYES[name]:
        f, t = lin(rgb(f)), lin(rgb(t)); b = f.max() + .001; x = np.clip((np.linalg.norm(raw / a[:, None] - f / b, axis=1) - .13) / .09, 0, 1); near = 1 - x * x * (3 - 2 * x); y = np.clip((a - .02) / .04, 0, 1); k = (near * y * y * (3 - 2 * y))[:, None]; out = out * (1 - k) + t * np.clip(a / b, .35, 1.3)[:, None] * k
    # Le visage et les cheveux gardent leurs couleurs.
    o = bpy.data.objects[name.capitalize()]; head = {g.index for g in o.vertex_groups if g.name == 'head' or g.name.startswith('hair')}; held = [sum(g.weight for g in v.groups if g.group in head) > .5 for v in o.data.vertices]
    w, h = im.size; keep = np.zeros((h, w), bool); uv = o.data.uv_layers.active.data
    for p in o.data.polygons:
        if not all(held[i] for i in p.vertices): continue
        t = np.array([uv[i].uv for i in p.loop_indices]) * (w, h); lo, hi = np.floor(t.min(0)).astype(int) - 1, np.ceil(t.max(0)).astype(int) + 2; keep[max(lo[1], 0):hi[1], max(lo[0], 0):hi[0]] = True
    out = np.where(keep.reshape(-1, 1), raw, out); px[:, :3] = back(out); im.pixels.foreach_set(px.ravel()); im.update()

if __name__ == '__main__':
    name = os.path.splitext(os.path.basename(bpy.data.filepath))[0]; wear(name); dye(name)
    for n in HIDDEN.get(name, ()): bpy.data.objects.remove(bpy.data.objects[n])
