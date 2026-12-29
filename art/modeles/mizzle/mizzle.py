"""Mizzle : repères, poignée de laisse et mouvements. Le nuage et la laisse sont posés par le jeu."""
from gestes_plus import *
SPEED = 5.4
FLOOR, SCALE = -.4905, 1.62 / .981
MARKS = {
    'hips': ((-.01, 0, -.07), (-.01, 0, -.01)), 'spine': ((-.01, 0, -.01), (-.01, 0, .08)), 'chest': ((-.01, 0, .08), (-.02, 0, .205)),
    'neck': ((-.02, 0, .205), (0, 0, .255)), 'head': ((0, 0, .255), (.005, 0, .37)), 'hair1': ((-.01, 0, .37), (-.02, 0, .43)), 'hair2': ((-.02, 0, .43), (-.03, 0, .49)),
    'clav': ((-.02, .022, .195), (-.015, .10, .18)), 'upper': ((-.015, .10, .18), (-.01, .18, .07)), 'fore': ((-.01, .18, .07), (.04, .25, -.03)),
    'hand': ((.04, .25, -.03), (.055, .268, -.07)), 'fing1': ((.055, .268, -.07), (.06, .28, -.105)), 'fing2': ((.06, .28, -.105), (.06, .29, -.14)),
    'thigh': ((-.01, .062, -.10), (.0, .08, -.25)), 'shin': ((.0, .08, -.25), (-.02, .09, -.41)),
    'foot': ((-.02, .09, -.41), (.02, .10, -.47)), 'toe': ((.02, .10, -.47), (.09, .115, -.476)), 'pad': ((-.015, .10, .18), (-.015, .16, .23)),
}
TINTS = []
def prepare(body): TINTS[:] = shades(body, cire='ffc61a', cheveux='3fe0ac', peau='f2a585', collants='8d55ea', bottes='ff3f93')[::-1]
ARMS = ('upper', 'fore', 'hand', 'fing', 'clav')
def region(c, w):
    """Boucles souples autour du crâne, ciré évasé porté par le bassin, bottes rigides."""
    tint = TINTS.pop(); x, y, z = c; side = 'L' if y > 0 else 'R'
    if tint == 'cheveux' and z > .20: a = ramp(np.linalg.norm(c - vec(0, 0, .345)), .085, .19); return {'head': 1 - a * .9, 'hair1': a * .55, 'hair2': a * .35}
    if z > .245 and tint != 'cire': return {'head': 1}
    if tint == 'bottes':
        if z < -.40: a = ramp(x, .0, .05); return {f'foot.{side}': 1 - a, f'toe.{side}': a}
        a = ramp(z, -.42, -.37); return {f'foot.{side}': 1 - a, f'shin.{side}': a}
    if tint == 'cire' and z < .10:
        # Droite entre l'aisselle et l'intérieur du poignet : dehors la manche, dedans le ciré.
        if abs(y) > .087 + (.12 - z) * .53: return {n: v for n, v in w.items() if n.startswith(ARMS[:3])} or {f'fore.{side}': 1}
        w = {n: v for n, v in w.items() if not n.startswith(ARMS)} or {'spine': 1}
    if tint == 'cire' and z < .03:
        u = ramp(-z, -.03, .10); s = ramp(y, -.09, .09); return {'spine': (1 - u) * .5, 'hips': .5 + .28 * u, 'thigh.L': .22 * u * s, 'thigh.R': .22 * u * (1 - s)}
    if tint != 'cire' and abs(y) < .12 and z < .10: return {n: v for n, v in w.items() if not n.startswith(ARMS)} or None
    return w

def dress(body, sk, here):
    """Poignée en D : barre serrée dans le poing droit, arceau du côté opposé à la paume."""
    unstick(body, sk, (.125 - FLOOR) * SCALE); melt(body, [sk.head[f'upper.{s}'] + vec(0, 0, -.13) for s in SIDES], .15); sk.door = (np.eye(3), np.zeros(3)); R = sk.palm('R'); n = 'hand.R'; size = np.linalg.norm(sk.tail[n] - sk.head[n]); c = sk.head[n] + R[:, 2] * size * 1.05 + R[:, 1] * (.014 + size * .30); A, B = R[:, 0], R[:, 1]
    pts = [c + A * .062 * math.copysign(abs(math.cos(a)) ** .5, math.cos(a)) + B * (.045 + .045 * math.copysign(abs(math.sin(a)) ** .5, math.sin(a))) for a in np.linspace(-math.pi / 2, 1.5 * math.pi, 49)]
    wear(solid('Poignée', *tube(pts, .0145, 10), paint('orange laisse', 'ff7a1f', 0, .4)), sk, hand_R=1)
    v, f = tube([c + B * .078, c + B * .125], .017, 12); wear(solid('Attache', v, f + [tuple(range(12)), tuple(range(12, 24))], paint('jaune laisse', 'ffcb24', 0, .35)), sk, hand_R=1); return {}
def follow(*a): pass

HOLD = ((.12, .10, -.30), 88, (-.7, .5, -.6))
def idle(sk, t):
    """Elle se balance sur ses bottes, laisse en main, et tend la paume pour sentir s'il pleut."""
    w = 2 * math.pi * t / 3.2; b = math.sin(2 * w); u = spline([(0, 0), (.9, 0), (1.3, 1), (2.3, 1), (2.7, 0)], t, 3.2)[0]
    p = {'at': vec(0, .018 * math.sin(w), -.024 - .008 * b), 'hips': (-7, 0, 3 * math.sin(w)), 'spine': (3, -1 + b, -2 * math.sin(w)), 'chest': (4, -2 - 1.4 * b, -2 * math.sin(w)), 'neck': (3 * u, -4 * u, 0), 'head': (9 * u - 5 * (1 - u), -9 * u + 2, 6 * u - 5 * (1 - u)), 'hair1': (0, 2 * b, 2 * math.sin(w - .8)), 'hair2': (0, 3 * math.sin(2 * w - .9), 3 * math.sin(w - 1.2))}
    far = sum(np.linalg.norm(sk.tail[f'{n}.L'] - sk.head[f'{n}.L']) for n in ('upper', 'fore')); rest, palm = vec(.10, .16, -.94) * far, vec(.27, .10, -.06); at = rest * (1 - u) + palm * u
    L = flat(at, (0, 0, 1), (1, .12, .05), 14, (-.7, .5, -.7)) if u > .5 else free(at, 42, (-.9, .4, -.3), (0, -6, 0)); hands(p, L, free((.13, .10 + .01 * b, -.27 + .012 * b), *HOLD[1:])); p.update(stand(sk, 'L', .04, .01, (14, 20))); return p

RUN = .42
def run(sk, t):
    """Petites foulées sautillantes, laisse tendue derrière elle."""
    ph = t / RUN; w = 2 * math.pi; c, s = math.cos(w * ph), math.sin(w * ph); b = math.cos(2 * w * (ph - .42)); d = math.cos(2 * w * (ph - .57))
    p = {'at': vec(.02, 0, -.075 + .05 * b), 'hips': (-10 * c, 9, 5 * s), 'spine': (5 * c, 3, -3 * s), 'chest': (10 * c, 2, -3 * s), 'neck': (-3 * c, -5, 0), 'head': (-4 * c, -6 + 3 * b, 3 * s), 'hair1': (3 * s, -9 + 8 * d, 0), 'hair2': (4 * s, -7 + 10 * math.cos(2 * w * (ph - .64)), 0)}
    hands(p, free((.08 + .24 * c, .10, -.22 + .11 * c), 45, (-.9, .4, -.4)), free((-.10 - .05 * c, .16, -.20 + .03 * b), 88, (-.7, .7, -.3))); p.update(stride(sk, ph, SPEED, RUN, .22, x0=.03, knee=1.15, back=.9, toe_out=9)); return p

HIT = .72
def hit(sk, t):
    """« Va chercher ! » : la laisse passe par-dessus l'épaule et part devant. Impact à 0,27 s."""
    K = lambda *k: spline(k, t)
    yaw, lean, x, z = K((0, (-7, 0, 0, -.024)), (.13, (-26, -9, -.05, .0)), (.27, (20, 15, .16, -.09)), (.40, (16, 13, .15, -.08)), (HIT, (-7, 0, 0, -.024)))
    arm = K((0, (.13, .10, -.27)), (.08, (-.08, .20, .02)), (.14, (-.16, .16, .26)), (.20, (.12, .08, .32)), (.27, (.41, .0, .05)), (.42, (.40, .0, -.02)), (HIT, (.13, .10, -.27))); off = K((0, (-.02, .10, -.33)), (.13, (.26, .14, -.10)), (.27, (-.10, .24, -.18)), (.42, (-.08, .24, -.20)), (HIT, (-.02, .10, -.33)))
    p = {'at': vec(x, 0, z), 'hips': (yaw * .5, lean * .4, 0), 'spine': (yaw * .4, lean * .4, 0), 'chest': (yaw * .7, lean * .7, 0), 'neck': (-yaw * .5, -lean * .3, 0), 'head': (-yaw * .8, -lean * .4, K((0, 0), (.3, -8), (HIT, 0))[0]), 'hair1': (0, K((0, 0), (.13, 10), (.27, -16), (.42, 6), (HIT, 0))[0], 0), 'hair2': (0, K((0, 0), (.13, 9), (.30, -18), (.46, 8), (HIT, 0))[0], 0)}
    hands(p, free(off, 35, (-.7, .5, -.6)), free(arm, 88, (-.6, .8, -.5))); p.update(lunge(sk, t, HIT, .24, .06, .25, .44, heel=26)); return p

STORM = 1.1
def storm(sk, t):
    """Gros grain : laisse levée à deux mains vers le ciel, puis elle tire d'un coup sec. Départ à 0,36 s."""
    K = lambda *k: spline(k, t); lean, z, x = K((0, (0, -.024, 0)), (.10, (8, -.10, 0)), (.24, (-14, .05, -.03)), (.36, (20, -.17, .05)), (.60, (16, -.15, .05)), (.80, (-4, -.01, 0)), (STORM, (0, -.024, 0)))
    arm = K((0, (.13, .10, -.27)), (.12, (.18, .02, -.12)), (.24, (.10, .02, .40)), (.29, (.22, .0, .30)), (.36, (.20, .02, -.30)), (.60, (.18, .03, -.30)), (.80, (.16, .12, -.20)), (STORM, (.13, .10, -.27))); other = K((0, (-.02, .10, -.33)), (.12, (.16, .0, -.14)), (.24, (.08, .02, .38)), (.29, (.20, .0, .28)), (.36, (.18, .03, -.31)), (.60, (.16, .05, -.31)), (.80, (.02, .30, .0)), (STORM, (-.02, .10, -.33)))
    p = {'at': vec(x, 0, z), 'hips': (-7, lean * .5, 0), 'spine': (3, lean * .5, 0), 'chest': (4, lean, 0), 'neck': (0, -lean * .3, 0), 'head': (0, -lean * .4 - K((0, 0), (.24, 10), (.36, 0), (.80, 12), (STORM, 0))[0], 0), 'hair1': (0, K((0, 0), (.24, 12), (.36, -20), (.55, 8), (STORM, 0))[0], 0), 'hair2': (0, K((0, 0), (.24, 10), (.38, -22), (.58, 10), (STORM, 0))[0], 0)}
    hands(p, free(other, 80, (-.5, .8, -.4)), free(arm, 88, (-.5, .8, -.4))); ground = stand(sk, 'L', .03, .05, (16, 20)); up = max(0, z) * .9
    for f in ground.values(): f['at'] = f['at'] + vec(0, 0, up); f['turn'] = (f['turn'][0], 200 * up, 0)
    p.update(ground); return p

SPLASH = 1.0
def splash(sk, t):
    """Elle saute à pieds joints dans une flaque imaginaire, bras ouverts."""
    q = (t / SPLASH * 2) % 1; k = 1 if t < SPLASH / 2 else -1; air = max(0, math.sin(math.pi * (q - .22) / .60)) if .22 < q < .82 else 0; land = max(0, 1 - abs(((q + .10) % 1) - .06) / .16)
    side = spline([(0, .05), (.11, .05), (.40, -.05), (.61, -.05), (.90, .05)], t, SPLASH)[0]; z = .20 * air - .10 * land
    p = {'at': vec(0, side, -.03 + z), 'hips': (4 * k * air, 3 * land, side * 90), 'spine': (0, -2 + 5 * land, -side * 50), 'chest': (0, -6 * air + 5 * land, -side * 60), 'neck': (0, -3, 0), 'head': (0, -8 * air, side * 130), 'hair1': (0, 0, -side * 60), 'hair2': (0, 0, -side * 80)}
    wing = free((.05, .27, -.10 + .26 * air), 20, (-.3, .4, -1)); hands(p, wing, free((.08, .24, -.06 + .24 * air), 88, (-.3, .4, -1))); ground = stand(sk, 'L', .0, .01, (14, 14))
    for f in ground.values(): f['at'] = f['at'] + vec(0, side, .20 * air); f['turn'] = (f['turn'][0], 24 * air, 0)
    p.update(ground); return p
plus = Extra(None, idle, (np.eye(3), np.zeros(3)))
CLIPS = {'repos': (idle, 3.2, True), 'course': (run, RUN, True), 'coup': (hit, HIT, False), 'super': (storm, STORM, False), 'victoire': (splash, SPLASH, True), **plus.clips()}
