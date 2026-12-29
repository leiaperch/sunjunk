"""Bumper : repères et mouvements. Combinaison d'airbags, aucune arme."""
from gestes_plus import *
SPEED = 5.1
FLOOR, SCALE = -.4905, 1.96 / .982
MARKS = {
    'hips': ((0, 0, -.03), (0, 0, .03)), 'spine': ((0, 0, .03), (0, 0, .13)), 'chest': ((0, 0, .13), (-.005, 0, .29)),
    'neck': ((-.005, 0, .29), (0, 0, .345)), 'head': ((0, 0, .345), (0, 0, .44)), 'hair1': ((0, 0, .44), (0, 0, .465)), 'hair2': ((0, 0, .465), (0, 0, .49)),
    'clav': ((0, .03, .275), (0, .118, .26)), 'upper': ((0, .118, .26), (-.004, .20, .13)), 'fore': ((-.004, .20, .13), (.01, .262, .045)),
    'hand': ((.01, .262, .045), (.016, .282, .0)), 'fing1': ((.016, .282, .0), (.02, .298, -.05)), 'fing2': ((.02, .298, -.05), (.02, .308, -.10)),
    'thigh': ((0, .07, -.05), (.01, .088, -.21)), 'shin': ((.01, .088, -.21), (-.012, .095, -.40)),
    'foot': ((-.012, .095, -.40), (.04, .097, -.465)), 'toe': ((.04, .097, -.465), (.085, .098, -.472)), 'pad': ((0, .118, .26), (0, .16, .30)),
}
def region(c, w):
    """Tête rigide ; les moufles ne plient presque pas."""
    if c[2] > .365: return {'head': 1}
    side = 'L' if c[1] > 0 else 'R'; a = abs(c[1])
    if a > .235 and c[2] < .02: return {f'hand.{side}': .75, f'fing1.{side}': .25}
def dress(body, sk, here): sk.door = (np.eye(3), np.zeros(3)); return {}
def follow(*a): pass
WIDE = dict(wide=.03, out=(12, 16))

def idle(sk, t):
    """Il attend sagement, moufles devant lui, et salue de la tête."""
    w = 2 * math.pi * t / 3; b = math.sin(2 * w); nod = spline([(0, 0), (1.5, 0), (1.75, 16), (2.0, 4), (2.2, 13), (2.6, 0)], t, 3)[0]
    p = {'at': vec(0, .015 * math.sin(w), -.02 - .010 * b), 'hips': (0, 1, 2 * math.sin(w)), 'spine': (0, 1 + b + nod * .2, 0), 'chest': (0, -1.5 * b + nod * .3, -2 * math.sin(w)), 'neck': (0, nod * .3, 0), 'head': (4 * math.sin(w), 2 + nod * .6, 5 * math.sin(w))}
    tap = .02 * math.sin(4 * w); hands(p, free((.33, -.03, -.24 + tap), 10, (-.4, 1, -.5)), free((.33, -.03, -.24 - tap), 10, (-.4, 1, -.5))); p.update(stand(sk, 'L', .02, **WIDE)); return p

RUN = .46
def run(sk, t):
    """Il court en se dandinant, bras écartés par les coussins."""
    ph = t / RUN; w = 2 * math.pi; c, s = math.cos(w * ph), math.sin(w * ph); b = math.cos(2 * w * (ph - .42))
    p = {'at': vec(.02, .02 * s, -.07 + .045 * b), 'hips': (-8 * c, 9, 7 * s), 'spine': (4 * c, 4, -5 * s), 'chest': (8 * c, 4, -6 * s), 'neck': (-3 * c, -6, 2 * s), 'head': (-4 * c, -7 + 2 * b, 3 * s)}
    puff = .03 * math.cos(2 * w * (ph - .6)); hands(p, free((.10 + .20 * c, .24, -.24 + puff), 10, (-.6, .8, -.4)), free((.10 - .20 * c, .24, -.24 + puff), 10, (-.6, .8, -.4)))
    p.update(stride(sk, ph, SPEED, RUN, .26, knee=.95, back=.8, narrow=.02, toe_out=9)); return p

HIT = .74
def hit(sk, t):
    """Grande poussée à deux moufles, ventre en avant. Impact à 0,27 s ; il s'excuse aussitôt d'un signe de tête."""
    K = lambda *k: spline(k, t)
    lean, cl, x, z = K((0, (1, 0, 0, -.03)), (.14, (-9, -13, -.07, -.09)), (.27, (15, 9, .24, -.10)), (.36, (17, 12, .27, -.12)), (.52, (7, 3, .12, -.06)), (HIT, (1, 0, 0, -.03)))
    hx, hy, hz = K((0, (.33, -.03, -.24)), (.14, (.20, .10, -.10)), (.24, (.44, .02, -.05)), (.27, (.49, .02, -.05)), (.38, (.49, .04, -.06)), (.54, (.38, .02, -.18)), (HIT, (.33, -.03, -.24)))
    sorry = K((0, 0), (.44, 0), (.56, 15), (HIT, 0))[0]
    p = {'at': vec(x, 0, z), 'hips': (0, lean * .6, 0), 'spine': (0, lean * .4, 0), 'chest': (0, cl, 0), 'neck': (0, -(lean + cl) * .35 + sorry * .3, 0), 'head': (0, -(lean + cl) * .4 + sorry, 0)}
    hands(p, free((hx, hy, hz), 5, (-.4, 1, -.6)), free((hx, hy, hz), 5, (-.4, 1, -.6))); p.update(lunge(sk, t, HIT, .30, .07, .25, .40)); return p

BURST, SORRY = .36, 1.45
def burst(sk, t):
    """Mille excuses : il se tasse, explose en étoile à 0,36 s, retombe et s'incline."""
    K = lambda *k: spline(k, t); wide = K((0, 0), (.22, -.6), (BURST, 1), (.62, .9), (.80, .1), (SORRY, 0))[0]; low = K((0, 0), (.20, 1), (.30, .5), (BURST, 0), (.72, 0), (.80, .75), (.95, .1), (SORRY, 0))[0]
    u = (t - .27) / .47; z = .62 * 4 * u * (1 - u) if 0 < u < 1 else 0; bow = K((0, 0), (.86, 0), (1.05, 1), (1.22, 1), (SORRY, 0))[0]; o = max(wide, 0); q = max(-wide, 0)
    p = {'at': vec(-.05 * bow, 0, -.03 - .17 * low), 'hips': (0, 1 + 10 * low - 6 * o + 22 * bow, 0), 'spine': (0, 8 * low - 6 * o + 14 * bow, 0), 'chest': (0, 12 * low - 12 * o + 14 * bow, 0), 'neck': (0, 5 * low - 4 * o + 6 * bow, 0), 'head': (0, 8 * low - 12 * o + 8 * bow, 0), 'clav.L': (0, 0, -10 * o), 'clav.R': (0, 0, 10 * o)}
    arm = vec(.33, -.03, -.24) * (1 - o) + vec(.06, .38, .26) * o + vec(-.05, .02, .08) * q + vec(-.15, .04, -.14) * bow; hands(p, free(arm, 6, (-.4, 1, -.5)), free(arm, 6, (-.4, 1, -.5))); p.update(stand(sk, 'L', .02 * (1 - o), wide=.03 + .20 * o, out=(12, 16)))
    return hop(sk, p, z, 0)

CHEER = 1.6
def cheer(sk, t):
    """Deux petits bonds de joie, moufles en l'air, puis une courbette."""
    K = lambda *k: spline(k, t, CHEER); up = K((0, 0), (.14, 1), (.82, 1), (.98, 0))[0]; bow = K((0, 0), (.95, 0), (1.15, 1), (1.36, 1), (1.55, 0))[0]
    z = sum(.18 * 4 * u * (1 - u) for u in ((t - .16) / .30, (t - .52) / .30) if 0 < u < 1); dip = sum(max(0, 1 - abs(t - m) / .10) for m in (.12, .49, .86))
    p = {'at': vec(-.05 * bow, 0, -.03 - .08 * dip), 'hips': (0, 2 + 20 * bow - 3 * up, 0), 'spine': (0, 12 * bow - 4 * up, 0), 'chest': (0, 12 * bow - 6 * up, 0), 'neck': (0, 5 * bow - 3 * up, 0), 'head': (0, 8 * bow - 9 * up, 7 * up * math.sin(17 * t)), 'clav.L': (0, 0, -8 * up), 'clav.R': (0, 0, 8 * up)}
    arm = vec(.33, -.03, -.24) * (1 - up) + vec(.10, .28, .32 + .03 * math.sin(17 * t)) * up + vec(-.15, .04, -.14) * bow; hands(p, free(arm, 8, (-.4, 1, -.5)), free(arm, 8, (-.4, 1, -.5)))
    p.update(stand(sk, 'L', .02, **WIDE)); return hop(sk, p, z)
plus = Extra(None, idle, (np.eye(3), np.zeros(3)))
CLIPS = {'repos': (idle, 3., True), 'course': (run, RUN, True), 'coup': (hit, HIT, False), 'super': (burst, SORRY, False), 'victoire': (cheer, CHEER, True), **plus.clips()}
