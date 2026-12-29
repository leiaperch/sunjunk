"""Magpie : repères, perche à aimant et mouvements."""
from gestes import *
import os
SPEED = 5.3
FLOOR, SCALE = -.4905, 1.6 / .981
POLE = 1.42
MARKS = {
    'hips': ((.015, 0, -.02), (.015, 0, .04)), 'spine': ((.015, 0, .04), (.012, 0, .12)), 'chest': ((.012, 0, .12), (.005, 0, .235)),
    'neck': ((.005, 0, .235), (.015, 0, .28)), 'head': ((.015, 0, .28), (.02, 0, .38)), 'hair1': ((0, 0, .36), (-.05, 0, .42)), 'hair2': ((-.05, 0, .42), (-.09, 0, .36)),
    'clav': ((0, .02, .215), (0, .078, .205)), 'upper': ((0, .078, .205), (-.005, .158, .112)), 'fore': ((-.005, .158, .112), (.025, .235, .01)),
    'hand': ((.025, .235, .01), (.033, .252, -.018)), 'fing1': ((.033, .252, -.018), (.036, .264, -.035)), 'fing2': ((.036, .264, -.035), (.038, .275, -.055)),
    'thigh': ((.012, .045, -.04), (.018, .075, -.235)), 'shin': ((.018, .075, -.235), (-.004, .088, -.415)),
    'foot': ((-.004, .088, -.415), (.05, .09, -.47)), 'toe': ((.05, .09, -.47), (.095, .09, -.476)), 'pad': ((0, .078, .205), (0, .13, .25)),
}
TINTS, LOCKS = [], []
def prepare(body): TINTS[:] = shades(body, meches='27bfe6', cheveux='332c80', veste='2c5fd6', jaune='ffcc22', peau='f0a585')[::-1]; LOCKS.clear()
def region(c, w):
    """Cheveux : souples au bout, rigides au crâne. Les mèches qui touchent le col se repèrent à leur couleur."""
    tint = TINTS.pop(); lock = (tint == 'meches' and c[2] > .15) or (tint == 'cheveux' and c[2] > .2 and c[0] < -.04); LOCKS.append(lock)
    if lock or c[2] > .30 or (c[2] > .248 and (c[0] < -.05 or abs(c[1]) > .078)):
        a = ramp(np.linalg.norm(c - vec(.015, 0, .35)), .075, .19); return {'head': 1 - a, 'hair1': a * .7, 'hair2': a * .3}

def dress(body, sk, here):
    melt(body, [sk.head['neck'] + vec(-.06, 0, .06)], .13, 3, [i for i, lock in enumerate(LOCKS) if lock])
    src = os.path.join(here, 'armes/source/aimant.glb'); col = os.path.join(here, 'armes/aimant-couleur.jpg'); m = Matrix.Scale(POLE, 4)
    pole = piece('Perche', src, m, 2200, lambda c: c.z < .193, col); ball = piece('Ferraille', src, m, 5200, lambda c: c.z >= .193, col)
    v, f = tube([(0, 0, .185), (0, 0, .196)], .078, 24); v = [p * POLE for p in v]; f.append(tuple(range(24, 48))); cap = solid('Plateau', v, f, paint('rouge', 'e2403a', 0, .5)); cap.parent = pole; ball.parent = pole
    return {'perche': pole}
def follow(*a): pass

BUTT, NEAR = -.31 * POLE, -.06 * POLE
# Prise au bout de la perche, main glissée pendant la frappe.
END = -.44 * POLE
def pole(at, to, up=(1, 0, 0), grip=BUTT, world=False): return held('perche', at, aim(to, up), (0, 0, grip), world)
def fist(weapon, z, fingers, elbow, slide=0): return on(weapon, (0, 0, z), (0, 0, 1), fingers, elbow, .017, 80)

def idle(sk, t):
    """La perche sur l'épaule, petits coups de tête vifs, comme un oiseau."""
    w = 2 * math.pi * t / 3; b = math.sin(2 * w)
    look = spline([(0, (0, 0)), (.55, (0, 0)), (.68, (26, -9)), (1.25, (26, -9)), (1.38, (-20, 8)), (1.5, (-22, 10)), (2.2, (-22, 10)), (2.34, (0, 0))], t, 3)
    p = {'at': vec(-.01, .03 + .006 * math.sin(w), -.030 - .008 * b), 'hips': (-10, 1, -5), 'spine': (4, 1 + b, 4), 'chest': (5, -2 - 1.4 * b, 5), 'neck': (look[0] * .3, 2, look[1] * .3), 'head': (look[0] * .7 + 4, 2, look[1] * .8 + 3),
         'hair1': (-.10 * look[0], 2 * math.sin(2 * w - .8), -.25 * look[1]), 'hair2': (0, 3 * math.sin(2 * w - 1.3), 0), 'clav.R': (0, 0, -3)}
    c = pole((.21, -.19, .00 + .004 * b), (-.66, -.36, .50))
    hands(p, hang((.10 + .012 * math.sin(w - .6), .16, -.94)), fist(c, BUTT, (.4, .5, 1), (-.2, -.9, -.7)))
    p.update(stand(sk, 'L', .05, .02, (10, 30))); return p

RUN = .43
def run(sk, t):
    """Petites foulées rapides, la boule rebondit derrière l'épaule."""
    ph = t / RUN; w = 2 * math.pi; c, s = math.cos(w * ph), math.sin(w * ph); b = math.cos(2 * w * (ph - .42))
    p = {'at': vec(.03, 0, -.085 + .042 * b), 'hips': (-10 * c, 15, 5 * s), 'spine': (5 * c, 5, -4 * s), 'chest': (9 * c - 8, 5, -2 * s), 'neck': (-3 * c + 4, -9, 0), 'head': (-4 * c + 4, -12 + 2 * b, 0),
         'hair1': (4 * math.sin(w * (ph - .1)), -14 + 9 * math.cos(2 * w * (ph - .58)), 0), 'hair2': (5 * s, -8 + 10 * math.cos(2 * w * (ph - .66)), 0), 'clav.R': (14, 0, 0)}
    hop = math.cos(2 * w * (ph - .60)); carry = pole((.20 + .012 * c, -.19, -.03 + .010 * b), (-.84, -.36 + .04 * s, .34 + .09 * hop))
    hands(p, free((.10 + .24 * c, .06, -.22 + .11 * c), 65, (-.9, .3, -.5)), fist(carry, BUTT, (.4, .5, 1), (-.2, -.9, -.7)))
    p.update(stride(sk, ph, SPEED, RUN, .26, knee=1.1, back=1.05)); return p

HIT = .74
def hit(sk, t):
    """Lancer de marteau : la boule passe derrière la tête et s'écrase devant. Impact à 0,27 s."""
    K = lambda *k: spline(k, t)
    yaw, lean, side, x, z = K((0, (-6, 6, 0, 0, -.03)), (.15, (-34, -10, 4, -.08, .00)), (.27, (8, 24, 0, .22, -.13)), (.36, (22, 27, -3, .26, -.15)), (.54, (8, 14, 0, .13, -.08)), (HIT, (-6, 6, 0, 0, -.03)))
    cy, cl = K((0, (-6, 2)), (.16, (-38, -14)), (.27, (4, 18)), (.36, (22, 22)), (.54, (6, 10)), (HIT, (-6, 2)))
    at = K((0, (.20, -.12, -.06)), (.15, (.25, -.06, .10)), (.20, (.31, -.03, .15)), (.235, (.34, -.06, .06)), (.27, (.30, -.09, -.08)), (.36, (.30, -.10, -.10)), (.46, (.27, -.16, .0)), (.60, (.22, -.17, .02)), (HIT, (.20, -.12, -.06)))
    to = K((0, (-.5, -.55, .45)), (.15, (-.45, -.42, .80)), (.205, (.12, -.14, 1)), (.27, (.96, .08, .25)), (.34, (.95, .12, .24)), (.48, (.82, .00, .55)), (.60, (-.10, -.10, .90)), (HIT, (-.5, -.55, .45)))
    h = K((0, (0, 0)), (.17, (-10, 24)), (.29, (6, -30)), (.40, (4, 26)), (.55, (-3, -8)), (HIT, (0, 0)))
    p = {'at': vec(x, 0, z), 'hips': (yaw, lean * .5, side), 'spine': (cy * .4, lean * .3, 0), 'chest': (cy * .6, cl, 0), 'neck': (-(yaw + cy) * .35, -cl * .35, 0), 'head': (-(yaw + cy) * .4, -cl * .45, 0),
         'hair1': (h[0], h[1], 0), 'hair2': (h[0], h[1] * .8, 0)}
    low, top, mid = K((0, (BUTT, NEAR, NEAR - .12 * POLE)), (.17, (BUTT, NEAR - .02, NEAR - .12 * POLE)), (.27, (END, END + .16, END + .08)), (.36, (END, END + .16, END + .08)), (.50, (BUTT, NEAR, NEAR - .12 * POLE)), (HIT, (BUTT, NEAR, NEAR - .12 * POLE))); c = pole(at, to, (0, 1, 0), mid)
    hands(p, fist(c, low, (.7, -.2, .5), (-.3, .9, -.5)), fist(c, top, (.7, .3, .5), (-.3, -.9, -.5)))
    p.update(lunge(sk, t, HIT, .30, .07, .25, .42)); return p
from gestes_plus import *
CHEER, SMASH, SLAM = .96, .95, .36
def cheer(sk, t):
    """Elle brandit sa ferraille et sautille d'un pied sur l'autre."""
    w = 2 * math.pi * t / CHEER; z = .17 * max(0, math.sin(2 * w)) ; c = math.cos(w); d = max(0, -math.sin(2 * w))
    p = {'at': vec(0, .02 * c, -.05 - .06 * d), 'hips': (8 * c, 2, 5 * c), 'spine': (-3 * c, -3, -4 * c), 'chest': (-5 * c, -7, -4 * c), 'neck': (0, -5, 0), 'head': (-5 * c, -11, 8 * c), 'hair1': (0, -10 * math.sin(2 * w - .8), 0), 'hair2': (0, -12 * math.sin(2 * w - 1.2), 0), 'clav.R': (0, 0, 10)}
    b = pole((.24, -.24, .05 + .05 * math.sin(2 * w)), (-.12 + .06 * c, -.10 - .12 * c, 1), (1, 0, 0), BUTT + .10); p.update(stand(sk, 'L', .02, .04, (12, 12)))
    return hop(sk, hands(p, free((.16, .16, .20 + .10 * math.sin(2 * w)), 80, (-.3, 1, -.4)), fist(b, BUTT + .10, (1, .35, .2), (-.5, -.8, -.9))), z)
def smash(sk, t):
    """Grand débarras : elle saute et abat toute la ferraille. Impact à 0,36 s."""
    q = t * .27 / SLAM if t < SLAM else .27 + (t - SLAM) * (HIT - .27) / (SMASH - SLAM); p = hit(sk, q)
    u = (t - .08) / (SLAM - .08); z = .62 * 4 * u * (1 - u) if 0 < u < 1 else 0; k = math.sin(math.pi * min(max(u, 0), 1)); dip = max(0, 1 - abs(t - SLAM - .05) / .14) + .7 * max(0, 1 - abs(t - .06) / .06)
    p['at'] = p['at'] + vec(.04 * ramp(t, .08, SLAM) * (1 - ramp(t, .6, SMASH)), 0, -.09 * dip); add(p, chest=(0, 5 * dip - 3 * k, 0), hips=(0, 3 * dip, 0)); return hop(sk, p, z, k)
plus = Extra('perche', hit, (aim((.92, -.38, .02), (0, 0, 1)), vec(.10, -.42, .12)))
CLIPS = {'repos': (idle, 3., True), 'course': (run, RUN, True), 'coup': (hit, HIT, False), 'super': (smash, SMASH, False), 'victoire': (cheer, CHEER, True), **plus.clips()}
