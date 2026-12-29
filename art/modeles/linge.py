"""Collection « Jour de lessive » : nappe, chaussettes, rideau de douche et serviettes, encore sur leur corde à linge.
blender -b <nom>/<nom>.blend --python linge.py [--python scene.py] -- …   Le nom vient du fichier ouvert."""
import bpy, math, os, sys
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import spectacle
from carton import *
from spectacle import TAU, smooth, trunk, plane, leaf
# Couleurs du corps remplacées sous la tenue, mêmes paires que Skins.cs.
DYES = {
    'roz': (('e6831f', 'ffd23a'), ('2aa197', '2f6fe0'), ('eabc2d', '2f6fe0'), ('e65189', 'ff5a4f')),
    'magpie': (('2a4eb4', 'ffd84a'), ('282b6f', '7a49d8'), ('e1ba38', 'ff7ab8'), ('1dbfd7', '1dbfd7')),
    'carom': (('433995', 'ff7fb0'), ('e15692', 'ffd23a'), ('5f305a', 'e8558f'), ('514285', 'fff0d8')),
    'drip': (('df313c', '2f8fe8'), ('35cfa4', 'ffd23a'), ('e5ce2e', 'ff7a3a'), ('4940b2', '35cfa4')),
}
HIDDEN = spectacle.HIDDEN
ROPE, PEGS = 'f7f1e6', ('ff4fa0', 'ffd21f', '19c2b4', 'ff7a2e')

def gingham(size, a, b):
    """Vichy : le croisement de deux bandes donne la couleur pleine."""
    a, b = rgb(a), rgb(b); return lambda u, v: a + (b - a) * (((np.floor(u / size) % 2) + (np.floor(v / size) % 2)) / 2)[..., None]
def stripes(size, *colours):
    table = np.array([rgb(c) for c in colours]); return lambda u, v: table[(np.floor(v / size) % len(table)).astype(int)]
def dots(gap, r, a, b):
    a, b = rgb(a), rgb(b)
    def f(u, v):
        row = np.floor(v / gap); x = (u / gap + .5 * (row % 2)) % 1 - .5; y = (v / gap) % 1 - .5; return np.where((np.hypot(x, y) * gap < r)[..., None], b, a)
    return f
def ducks(gap, ground, body, beak):
    """Canards de bain en quinconce."""
    ground, body, beak, eye = rgb(ground), rgb(body), rgb(beak), rgb('2b2350')
    def f(u, v):
        row = np.floor(v / gap); x = ((u / gap + .5 * (row % 2)) % 1 - .5) * np.where(row % 2, -1, 1); y = (v / gap) % 1 - .5; out = np.broadcast_to(ground, u.shape + (3,)).copy()
        out[(x - .27) ** 2 / .010 + (y - .12) ** 2 / .0022 < 1] = beak; out[(x + .04) ** 2 / .060 + (y + .10) ** 2 / .026 < 1] = body; out[(x - .10) ** 2 + (y - .13) ** 2 < .021] = body
        out[(x + .24) ** 2 / .010 + (y - .00) ** 2 / .008 < 1] = body; out[(x - .13) ** 2 + (y - .16) ** 2 < .0011] = eye; return out
    return f

class Linen(Costume):
    under, edge, side = 'efe3d2', 'fff6e6', 512
    def weave(self, s, U, V, d, density):
        """Imprimé lissé, ourlet cousu et plis peints."""
        o = .25 / density; coat = sum(s['print'](U + a * o, V + b * o) for a in (-1, 1) for b in (-1, 1)) / 4; k = s['seed']
        fold = 1 + .10 * (noise(U * 16, V * 2.5, k) - .5) + .05 * (noise(U * 60, V * 60, k + 2) - .5); hem = np.clip((s['margin'] - d) * density + .5, 0, 1)[..., None]
        return np.clip(coat * fold[..., None] * (1 - hem) + rgb(s['second'] or self.edge) * hem, 0, 1)

def hang(at, centre, low, flare, wave, waves, turn=0., lift=0., ref=.2):
    """Tissu qui suit le corps jusqu'à low, puis tombe en s'évasant avec des plis."""
    base = at(turn, lift)
    def bend(u, v, h):
        p = base(u, max(v, low), h); out = unit(vec(p[0] - centre, p[1], 0)); drop = max(0., low - v); p = p + out * (flare * drop + wave * min(1, drop / .12) * math.sin(waves * u / ref)); p[2] = v; return p
    return bend
def skirt(top, low, share=.55):
    """Poids d'un tissu qui pend : le bassin en haut, une part de chaque cuisse vers l'ourlet."""
    def w(p): k = share * (1 - smooth(p[2], low, top)); left = smooth(p[1], -.10, .10); return {'hips': 1 - k, 'thigh.L': k * left, 'thigh.R': k * (1 - left)}
    return w
def peg(c, p, out, up, colour, bones, size=1.):
    side = unit(np.cross(up, out))
    for s in (-1, 1): c.tube([p + up * .030 * size + side * s * .012 * size + out * .004, p + up * .004 * size + side * s * .006 * size + out * .008, p - up * .040 * size + side * s * .009 * size + out * .006], lambda x: (.0085 - .002 * x) * size, colour, bones, 4)
def rope(c, at, z, ref, bones, colour=ROPE, r=.0085, lift=.012, wobble=.006):
    c.tube([at(0, lift)(ref * TAU * i / 30, z + wobble * math.sin(i * TAU * 3 / 30), 0) for i in range(31)], r, colour, bones, 6)
def band(c, mid, forward, reach=1.25, span=(-12, 192), n=25, lift=.006):
    """Bandeau d'une oreille à l'autre, posé sur les cheveux."""
    a = [math.radians(x) for x in np.linspace(*span, n)]; ways = [unit(vec(forward, math.cos(t), math.sin(t))) for t in a]; r = np.array([np.linalg.norm(h[0] - mid) if (h := c.hit(mid, w)) else np.nan for w in ways])
    r = np.where(np.isnan(r), np.nanmedian(r), r); r = np.minimum(r, np.median(r) * reach); r = np.convolve(np.pad(r, 3, 'edge'), np.ones(7) / 7, 'valid') + lift; return [mid + w * x for w, x in zip(ways, r)]
def strip(points, mid, half):
    """Ruban qui suit une ligne ; u court de -half à half le long de la ligne."""
    P = np.array(points)
    def bend(u, v, h):
        x = min(len(P) - 1.001, max(0, (u / half + 1) / 2 * (len(P) - 1))); i = int(x); p = P[i] + (P[i + 1] - P[i]) * (x - i); d = unit(P[i + 1] - P[i]); n = unit(p - mid); n = unit(n - d * np.dot(n, d)); side = np.cross(n, d); side = side if side[0] > 0 else -side; return p + side * v + n * (h - 3.5 * v * v)
    return bend
def sock(length, w):
    """Chaussette à plat : jambe, talon et pied ; v négatif vers la pointe."""
    f = length * .34; return [(-w, 0), (-w, -(length - f)), (-w * 1.05, -length + w * .7), (-w * .4, -length), (f * .9, -length + w * .1), (f * 1.15, -length + w * .9), (f * .95, -length + w * 1.9), (w * 1.05, -length + w * 2.2), (w, 0)]

def roz(c):
    """Nappe à carreaux nouée en robe, quatre coins qui pendent, foulard à deux pointes."""
    ref = .285; at = c.fit(.05, .74, 1.41, .010, ref); w = trunk(.80, 1.02, 1.28); low = .86; half = ref * TAU / 2; hem = []
    for i in range(33):
        u = -half + 2 * half * i / 32; hem.append((u, .800 - .115 * abs(math.sin(2 * u / ref)) ** 1.6))
    neck = [(half - 2 * half * i / 32, 1.375 - .03 * max(0, math.cos((half - 2 * half * i / 32) / ref))) for i in range(33)]
    under = skirt(.92, .68, .45); bones = lambda p: w(p) if p[2] > .92 else under(p)
    c.sheet(hem + neck, hang(at, .05, low, .34, .014, 9, ref=ref), 'ffffff', bones, second='ff4a45', step=.05, margin=.008, thick=.008, print_=gingham(.052, 'fff6ea', 'f0383a'))
    rope(c, at, 1.055, ref, w, lift=.016)
    for i, t in enumerate((-.95, -.42, .40, .92, 2.3, 3.1, 3.9)):
        p, q = at(0, .016)(t * ref, 1.055, 0), at(0, .06)(t * ref, 1.055, 0); peg(c, p, unit(q - p), vec(0, 0, 1), PEGS[i % 4], w, 1.15)
    head = {'head': 1.}; mid = vec(.09, 0, 1.68); line = band(c, mid, .42, 1.12); size = sum(np.linalg.norm(b - a) for a, b in zip(line, line[1:])) / 2; ink = dots(.036, .0085, '2f6fe0', 'fff6ea')
    c.sheet([(-size, -.030), (size, -.030), (size, .030), (-size, .030)], strip(line, mid, size), '2f6fe0', head, step=.03, margin=.004, thick=.008, print_=ink)
    top = line[len(line) // 2 - 3]; n = unit(top - mid); d = unit(line[len(line) // 2 - 2] - line[len(line) // 2 - 4]); c.tube([top - d * .026 + n * .010, top + n * .020, top + d * .026 + n * .010], lambda x: .016 + .010 * math.sin(math.pi * x), '2f6fe0', head, 8)
    for s in (-1, 1): way = unit(d * s * .80 + n * .72); c.sheet(leaf(.150, .080, 8, .8, .35), plane(top + n * .012, np.cross(way, vec(1, 0, .2)), way, 1.2 * s, 1.5), '2f6fe0', head, step=.035, margin=.004, thick=.008, both=True, print_=ink)

def magpie(c):
    """Chaussettes orphelines : une jupe pendue à la corde, une écharpe nouée, deux oreilles tombantes."""
    ref = .125; at = c.fit(.02, .70, 1.18, .010, ref); w = trunk(.78, .93, 1.08); z = .905; hips = skirt(.90, .60, .50)
    inks = (stripes(.022, 'ff4fa0', 'fff6ea'), dots(.030, .008, '19c2b4', 'fff6ea'), stripes(.030, 'ffd21f', 'ff7a2e'), stripes(.016, '7a49d8', '5fe0ff'), dots(.034, .010, 'ff5a4f', 'ffd21f'), stripes(.026, '2f6fe0', 'b8f04a', 'fff6ea'))
    ends = ('ffd21f', 'ff4fa0', '19c2b4', 'ff7a2e', '2f6fe0', 'ff4fa0'); rope(c, at, z, ref, w, lift=.016)
    for i in range(11):
        t = (i + .5) * TAU / 11; L = (.245, .200, .270, .215)[i % 4]; sway = 1 if i % 2 else -1
        shape = [(x * sway, z + .012 + y) for x, y in sock(L, .036)]; shape = shape if sway > 0 else shape[::-1]
        c.sheet(shape, hang(at, .02, .84, .30, .004, 3, t, .014 + .006 * (i % 2), ref), 'ffffff', hips, second=ends[i % 6], step=.034, margin=.005, thick=.013, both=True, print_=inks[i % 6])
        p, q = at(t, .026)(0, z + .006, 0), at(t, .07)(0, z + .006, 0); peg(c, p, unit(q - p), vec(0, 0, 1), PEGS[(i + 1) % 4], w, .8)
    neck = {'chest': .6, 'neck': .4}; heart = vec(.012, 0, 1.205); ring = [heart + vec(.075 * math.cos(t), .080 * math.sin(t), .010 - .022 * math.cos(t)) for t in np.linspace(0, TAU, 25)]
    for i in range(12): c.tube(ring[i * 2:i * 2 + 3], .024, ('ff4fa0', 'fff6ea')[i % 2], neck, 8)
    knot = ring[0] + vec(.012, .012, -.004); c.tube([knot + vec(0, -.016, .006), knot, knot + vec(0, .016, -.006)], lambda x: .020 + .010 * math.sin(math.pi * x), 'ff4fa0', neck, 8)
    for s, L in ((-1, .20), (1, .15)): shape = [(x * s, y) for x, y in sock(L, .030)]; shape = shape if s > 0 else shape[::-1]; way = vec(.42, s * .20, 1); c.sheet(shape, plane(knot + vec(.010, s * .012, -.008), (0, 1, 0), (-.20, -s * .22, 1), .0, 0), 'ffffff', neck, second='ffd21f', step=.034, margin=.005, thick=.014, both=True, print_=inks[0])
    head = {'head': 1.}; mid = vec(.045, 0, 1.36); line = band(c, mid, .10); c.tube(line, .013, 'ffd21f', head, 7)
    for s, k in ((-1, 3), (1, 1)):
        root = line[len(line) // 2 - s * 4]; n = unit(root - mid); way = unit(vec(0, s, 0)); L = .34
        def bend(u, v, h, root=root, s=s):
            """Monte, bascule sur le côté, puis pend."""
            R0, turn_ = .058, math.pi * .90; x = -v; a = min(turn_, x / R0); rest = max(0., x - R0 * turn_); out, up = R0 * (1 - math.cos(a)) + rest * math.sin(turn_), R0 * math.sin(a) + rest * math.cos(turn_)
            return root + vec(u * (1 + .25 * min(1, x / .20)), s * (.010 + out), up) + vec(0, -s * math.cos(a), math.sin(a)) * (h + 6. * u * u)
        shape = [(x, y) for x, y in sock(L, .040)]; c.sheet(shape, bend, 'ffffff', head, second=('ff4fa0', 'ffd21f')[k == 3], step=.030, margin=.006, thick=.020, both=True, print_=inks[k])
        p = root + n * .012; peg(c, p, vec(1, 0, .1), n, PEGS[1 - (s > 0)], head, .9)

def carom(c):
    """Rideau de douche en cape et en paréo, anneaux au col, un canard de bain dans les cheveux."""
    ref = .19; at = c.fit(-.005, .98, 1.565, .012, ref); w = trunk(1.02, 1.22, 1.42); low = 1.10; ink = ducks(.105, '49cfe6', 'ffd83a', 'ff7a2e')
    top = 1.535; wide = 1.18; side = [(-.50 - .50 * smooth(1.562 - z, .0, .07) - .24 * smooth(1.49 - z, 0, .35), z) for z in (1.562, 1.54, 1.515, 1.49, *np.linspace(1.43, .60, 11))]; turn = lambda x: x * ref * 1.05
    left = [(turn(x), z) for x, z in side]; right = [(-u, z) for u, z in left[::-1]]; hem = [(left[-1][0] + (right[0][0] - left[-1][0]) * i / 16, .60 + .012 * math.sin(i * 1.9)) for i in range(1, 16)]
    fall = lambda p: w(p) if p[2] > 1.0 else {'hips': 1.}
    c.sheet(left + hem + right, hang(at, -.005, low, .20, .026, 8, math.pi, .012, ref), 'ffffff', fall, second='fff6ea', step=.05, margin=.010, thick=.007, both=True, print_=ink)
    # Paréo : une hanche couverte jusqu'au genou, l'autre dégagée.
    belt = 1.055; around = c.fit(-.005, .80, 1.12, .024, ref); a, b = -1.75 * ref, 1.45 * ref; drop = lambda x: .80 - .20 * smooth(x, b * .8, a * .8) + .010 * math.sin(x * 34)
    lap = [(a + (b - a) * i / 24, drop(a + (b - a) * i / 24)) for i in range(25)]; hips = skirt(1.05, .84, .92)
    c.sheet(lap + [(b, belt + .016), (a, belt + .016)], hang(around, -.005, .96, .30, .016, 9, 0., .010, ref), 'ffffff', hips, second='fff6ea', step=.05, margin=.010, thick=.008, both=True, print_=ink)
    rope(c, around, belt, ref, w, lift=.024, r=.010)
    for i, t in enumerate((-.75, -.1, .6)): p, q = around(t, .032)(0, belt, 0), around(t, .08)(0, belt, 0); peg(c, p, unit(q - p), vec(0, 0, 1), PEGS[i], w)
    chest = {'chest': .8, 'neck': .2}; heart = vec(-.012, 0, 1.575); bar = [heart + vec(.092 * math.cos(t), .100 * math.sin(t), -.018 * math.cos(t)) for t in np.linspace(0, TAU, 27)]; c.tube(bar, .0095, 'ff4fa0', chest, 7)
    for i in range(7):
        t = math.pi + (i - 3) * .42; p = heart + vec(.100 * math.cos(t), .108 * math.sin(t), -.018 * math.cos(t)); d = vec(math.cos(t), math.sin(t), 0); c.tube([p + d * .024 * math.cos(a) + vec(0, 0, 1) * (.026 * math.sin(a) - .010) for a in np.linspace(0, TAU, 13)], .0055, PEGS[i % 4], chest, 5)
    head = {'head': 1.}; hit = c.hit(vec(.06, 0, 1.80), (.55, .20, .75)); p = hit[0] if hit else vec(.12, .02, 1.92); p = p + vec(.0, .0, .010)
    c.tube([p + vec(-.066, 0, .046), p + vec(-.050, 0, .030), p + vec(-.018, 0, .022), p + vec(.020, 0, .022), p + vec(.050, 0, .026)], lambda x: .006 + .036 * math.sin(math.pi * min(1, x * 1.02) ** .75), 'ffd83a', head, 10)
    q = p + vec(.024, 0, .070); c.tube([q + vec(0, 0, z) for z in (-.030, -.020, 0, .020, .029)], lambda x: max(.006, .030 * math.sqrt(max(0, 1 - (2 * x - 1) ** 2))), 'ffd83a', head, 10); c.tube([q + vec(.024, 0, -.004), q + vec(.038, 0, -.004), q + vec(.050, 0, -.002)], lambda x: .013 - .006 * x, 'ff7a2e', head, 6)
    for s in (-1, 1): c.tube([q + vec(.020, s * .017, .008), q + vec(.025, s * .021, .008)], .005, '2b2350', head, 6)

def drip(c):
    """Serviettes de bain : un pagne à rayures, une autour du cou, et les gants de vaisselle à la ceinture."""
    ref = .165; at = c.fit(-.005, .72, 1.30, .009, ref); w = trunk(.82, 1.0, 1.2); z = .945; half = ref * TAU / 2 + .03; hips = skirt(.86, .56, .60); ink = stripes(.042, 'ff5f9e', 'fff6ea', 'ff5f9e', 'ffd23a')
    c.sheet([(-half, .585)] + [(-half + 2 * half * i / 24, .600 + .015 * (2 * i / 24 - 1) + .008 * math.sin(i * 2.1)) for i in range(1, 24)] + [(half, .615), (half, z + .018), (-half, z + .018)], lambda u, v, h, f=hang(at, -.005, .84, .26, .016, 9, .55, .008, ref): f(u, v, h + .010 * (u > half - .06)), 'ffffff', hips, second='fff6ea', step=.05, margin=.008, thick=.010, both=True, print_=ink)
    rope(c, at, z, ref, w, lift=.024, r=.010)
    for i, t in enumerate((.42, .86)): p, q = at(t, .032)(0, z, 0), at(t, .08)(0, z, 0); peg(c, p, unit(q - p), vec(0, 0, 1), PEGS[i], w)
    for s, t in ((-1, -.62), (1, 1.55)):
        o = at(t, .036)(0, z - .012, 0); out = unit(at(t, .08)(0, z - .012, 0) - o); r = unit(np.cross(vec(0, 0, 1), out)); down = unit(vec(0, 0, -1) + out * .22); c.tube([o + down * .000, o + down * .045, o + down * .080, o + down * .105], lambda x: .024 + .008 * x, 'ffd21f', hips, 8)
        for j in range(4): a = (j - 1.5) * .20; f = unit(down * math.cos(a) + r * math.sin(a)); b = o + down * .098 + r * (j - 1.5) * .015; c.tube([b, b + f * .034, b + f * (.058 + .008 * (j in (1, 2)))], lambda x: .0095 - .003 * x, 'ffd21f', hips, 6)
        b = o + down * .062 + r * .024 * s; c.tube([b, b + unit(r * s + down * .7) * .030, b + unit(r * s * .7 + down) * .052], lambda x: .010 - .003 * x, 'ffd21f', hips, 6)
    neck = {'chest': .85, 'neck': .15}; heart = vec(-.025, 0, 1.385); c.tube([heart + vec(.100 * math.cos(t), .108 * math.sin(t), -.030 * math.cos(t)) for t in np.linspace(math.radians(28), math.radians(332), 23)], lambda x: .024 + .006 * math.sin(math.pi * x), '35cfa4', neck, 8)
    towel = stripes(.036, '35cfa4', '35cfa4', '35cfa4', 'fff6ea')
    for s, low in ((-1, 1.03), (1, 1.08)):
        c.sheet([(s * .075 - .044, low), (s * .075 + .044, low), (s * .062 + .036, 1.350), (s * .062 - .036, 1.350)], at(0, .020), 'ffffff', w, second='fff6ea', step=.04, margin=.006, thick=.014, print_=towel)

MAKERS = {'roz': roz, 'magpie': magpie, 'carom': carom, 'drip': drip}
def wear(name):
    """Ajoute la tenue à la scène ouverte, dans la pose de liaison."""
    rig = bpy.data.objects['Squelette']; before = rig.data.pose_position; rig.data.pose_position = 'REST'; bpy.context.view_layer.update(); body = bpy.data.objects[name.capitalize()]
    c = Linen(body, sorted(MAKERS).index(name) + 11); MAKERS[name](c); os.makedirs(os.path.join(HERE, 'lessive'), exist_ok=True); o = c.build('Lessive', rig, os.path.join(HERE, 'lessive', f'{name}-linge.png')); rig.data.pose_position = before; bpy.context.view_layer.update(); return o

if __name__ == '__main__':
    name = os.path.splitext(os.path.basename(bpy.data.filepath))[0]; wear(name); spectacle.DYES = DYES; spectacle.dye(name)
    for n in HIDDEN.get(name, ()): bpy.data.objects.remove(bpy.data.objects[n])
