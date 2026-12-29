"""Mouvements de Roz : repos, course, coup de portière. Chaque fonction rend la pose à l'instant t."""
import math
from corps import *
from roz import GRIP, BAR
from gestes import on, hang
RUN_SPEED, RUN_TIME = 4.9, 16 / 30
STANCE = .29
HIT_TIME = 27 / 30
IDLE_TIME = 2.4
ANKLE = None

def ankle(sk, s): return sk.head[f'foot.{s}']
def door_hand(place):
    """place : portière dans le repère du torse, depuis l'épaule gauche -> (position du dos, orientation)."""
    at, turn = place
    def f(sk, D, S):
        R = D @ rot(*turn); O = S + D @ np.array(at, float); sk.door = (R, O)
        return on(lambda sk: sk.door, GRIP, BAR @ vec(0, -1, 0), (1, 0, .1), (-.6, .7, -.7), .022, 78)(sk, D, S, 'L')
    return f
def free_hand(at, curl=70, pole=(-.8, -.5, -.3)):
    def f(sk, D, S): return {'at': S + D @ np.array(at, float), 'pole': D @ np.array(pole, float), 'curl': curl}
    return f

def run(sk, t):
    ph = t / RUN_TIME; w = 2 * math.pi; reach = RUN_SPEED * RUN_TIME * STANCE / 2
    p = {'at': vec(.03, 0, -.075 + .05 * math.cos(2 * w * (ph - .42))), 'hips': (-11 * math.cos(w * ph), 13, 5 * math.sin(w * (ph - .02))),
         'spine': (7 * math.cos(w * ph), 4, -4 * math.sin(w * ph)), 'chest': (15 * math.cos(w * ph), 3, -2 * math.sin(w * ph)),
         'neck': (-5 * math.cos(w * ph), -6, 0), 'head': (-6 * math.cos(w * ph), -8 + 2.5 * math.cos(2 * w * (ph - .5)), 0),
         'hair1': (8 * math.sin(w * (ph - .12)), 16 * math.cos(2 * w * (ph - .55)) - 6, 0), 'hair2': (10 * math.sin(w * (ph - .2)), 20 * math.cos(2 * w * (ph - .64)) - 4, 0),
         'clav.R': (-6 * math.cos(w * ph), 0, 4), 'clav.L': (0, 0, -3 * math.cos(2 * w * ph))}
    for s, k in SIDES.items():
        q = (ph + (0 if s == 'L' else .5)) % 1; base = ankle(sk, s); x0 = .05
        if q < STANCE:
            u = q / STANCE; x = x0 + reach * (1 - 2 * u); lift = max(0, (u - .55) / .45)
            pitch = -10 * max(0, 1 - u / .2) + 38 * lift ** 1.5; z = .10 * lift ** 1.6; toe = -38 * lift ** 1.5
        else:
            u = (q - STANCE) / (1 - STANCE)
            x = x0 + spline([(0, -reach), (.18, -reach - .10), (.55, .05), (.85, reach + .08), (1, reach)], u)[0]
            z = spline([(0, .10), (.28, .30), (.55, .235), (.82, .12), (1, 0)], u)[0]
            pitch = spline([(0, 38), (.25, 72), (.55, 38), (.85, -14), (1, -10)], u)[0]; toe = spline([(0, -38), (.2, 6), (1, 0)], u)[0]
        p[f'foot.{s}'] = {'at': vec(x, base[1] - k * .07, base[2] + z), 'turn': (k * 5, pitch, 0), 'toe': toe, 'open': 10}
    c = math.cos(w * (ph - .03)); b = math.cos(2 * w * (ph - .55))
    p['hand.R'] = free_hand((.13 + .33 * c, -.13 + .06 * c, -.25 + .13 * c), pole=(-.9, -.35, -.55))
    p['hand.L'] = door_hand(((.44 - .02 * c, .15, -.27 + .03 * b), (24 + 3 * c, -16, 4 * math.sin(w * ph))))
    return p

def idle(sk, t):
    w = 2 * math.pi * t / IDLE_TIME; b = math.sin(w)
    p = {'at': vec(-.01, -.02 + .012 * math.sin(w), -.045 - .012 * b), 'hips': (-12, 2, 2 * math.sin(w)), 'spine': (4, 2 + 1.2 * b, 0), 'chest': (4, -3 - 1.8 * b, -1.5 * math.sin(w)),
         'neck': (3, 2, 0), 'head': (3 + 3 * math.sin(w - .6), 2 + 1.5 * b, 4), 'hair1': (3 * math.sin(w - .8), 3 * math.sin(w - 1), 0), 'hair2': (5 * math.sin(w - 1.3), 5 * math.sin(w - 1.6), 0),
         'clav.L': (0, 0, -1.5 * b), 'clav.R': (0, 0, 1.5 * b),
         'hand.R': lambda sk, D, S: hang((.12 + .012 * b, .20, -.92), 50)(sk, D, S, 'R'), 'hand.L': door_hand(((.38, .19, -.31 + .010 * b), (30, -8, 3)))}
    for s, k in SIDES.items():
        a = ankle(sk, s); p[f'foot.{s}'] = {'at': vec(a[0] + (.12 if s == 'L' else -.10), a[1] + k * .02, a[2]), 'turn': (k * (6 if s == 'L' else 26), 0, 0), 'open': 18}
    return p

def hit(sk, t):
    """Revers de portière : appui arrière, pas du pied gauche, impact à 0,27 s, retour en garde."""
    K = lambda *keys: spline(keys, t)
    yaw, lean, side, x, z = K((0, (0, 6, 0, .0, -.06)), (.17, (26, -5, -5, -.12, -.12)), (.27, (-24, 15, 4, .20, -.15)), (.37, (-34, 18, 7, .27, -.17)), (.60, (-20, 9, 3, .15, -.10)), (.9, (0, 6, 0, 0, -.06)))
    cy, cl = K((0, (4, 2)), (.19, (42, -6)), (.28, (-22, 8)), (.38, (-44, 12)), (.62, (-20, 6)), (.9, (4, 2)))
    door = K((0, (.42, .16, -.28, 26, -10, 0)), (.18, (.16, .40, -.10, 82, -6, -16)), (.27, (.50, .02, -.24, 14, -6, 6)), (.37, (.44, -.16, -.18, -14, -8, 14)), (.62, (.42, .04, -.24, 8, -10, 5)), (.9, (.42, .16, -.28, 26, -10, 0)))
    arm = K((0, (.16, -.24, -.42)), (.18, (.36, .02, -.22)), (.28, (-.16, -.40, -.18)), (.38, (-.30, -.42, -.10)), (.62, (-.02, -.34, -.34)), (.9, (.16, -.24, -.42)))
    hair = K((0, (0, 0)), (.2, (-26, 6)), (.32, (44, -8)), (.44, (34, 14)), (.62, (-14, -6)), (.78, (6, 3)), (.9, (0, 0)))
    p = {'at': vec(x, 0, z), 'hips': (yaw, lean * .5, side), 'spine': (cy * .4, lean * .3, 0), 'chest': (cy * .6, cl, 0),
         'neck': (-(yaw + cy) * .35, -cl * .4, 0), 'head': (-(yaw + cy) * .40, -cl * .5, 0), 'hair1': (hair[0], hair[1], 0), 'hair2': (hair[0] * 1.2, hair[1] * 1.4, 0),
         'hand.L': door_hand((door[:3], door[3:])), 'hand.R': free_hand(arm, 78)}
    L, R = ankle(sk, 'L'), ankle(sk, 'R')
    lx, lz, lp = K((0, (0, 0, 0)), (.04, (0, .03, 10)), (.10, (-.02, .10, 14)), (.19, (.20, .16, -14)), (.265, (.46, 0, -4)), (.29, (.46, 0, 0)), (.60, (.46, 0, 0)), (.75, (.22, .08, 12)), (.9, (0, 0, 0)))
    rh = K((0, 0), (.22, 0), (.36, 30), (.55, 24), (.72, 0), (.9, 0))[0]
    p['foot.L'] = {'at': vec(L[0] + .06 + lx, L[1], L[2] + lz), 'turn': (2, lp, 0), 'open': 10}
    p['foot.R'] = {'at': vec(R[0] - .16 + .07 * math.sin(math.radians(rh)), R[1] - .02, R[2] + .16 * math.sin(math.radians(rh))), 'turn': (-24, rh, 0), 'toe': -rh, 'open': 20}
    return p
from gestes_plus import Extra, hop, track, add, mixed
BRAKE, BANG, PUNCH = .80, 2.4, .42
def brake(sk, t):
    """Frein à main : la portière monte, puis se plante dans le sable. Impact à 0,28 s."""
    K = lambda *k: spline(k, t); a = plus.first(sk); up = (rot(4, -22, 0), vec(.42, .20, 1.36)); down = (rot(0, 5, 0), vec(.56, .12, .47)); pose = track([(0, a), (.16, up), (.28, down)], t)
    lean, x, z = K((0, (6, 0, -.06)), (.16, (-12, -.04, .02)), (.28, (26, .12, -.26)), (.44, (24, .12, -.24)), (BRAKE, (16, .08, -.18)))
    p = {'at': vec(x, 0, z), 'hips': (0, lean * .5, 0), 'spine': (0, lean * .4, 0), 'chest': (0, lean * .4, 0), 'neck': (0, -lean * .3, 0), 'head': (0, -lean * .5, 0), 'hair1': (0, K((0, 0), (.2, 24), (.34, -34), (.5, 12), (BRAKE, 0))[0], 0), 'hair2': (0, K((0, 0), (.24, 30), (.38, -30), (.54, 14), (BRAKE, 0))[0], 0)}
    lift = K((0, (.14, -.10, -.40)), (.14, (.34, .10, .16)), (.27, (.46, .04, -.18)), (.5, (.42, -.02, -.20)), (BRAKE, (.28, -.02, -.20)))
    p['hand.R'] = free_hand(lift, 66)
    def left(sk, D, S): sk.door = pose; return on(lambda sk: sk.door, GRIP, BAR @ vec(0, -1, 0), (1, 0, .1), (-.6, .7, -.7), .022, 78)(sk, D, S, 'L')
    p['hand.L'] = left
    for s, k in SIDES.items(): f = ankle(sk, s); p[f'foot.{s}'] = {'at': vec(f[0] + (.10 if s == 'L' else -.06), f[1] + k * .05, f[2]), 'turn': (k * 16, 0, 0), 'open': 26}
    return hop(sk, p, .14 * math.sin(math.pi * ramp(t, .08, .28)))
def bang(sk, t):
    """Elle tambourine sur sa portière, puis lève le poing."""
    K = lambda *k: spline(k, t); arm = K((0, (.16, -.10, -.30)), (.16, (.06, -.16, -.16)), (.28, (.30, .10, -.16)), (.44, (.08, -.14, -.14)), (.56, (.31, .11, -.16)), (.78, (.04, -.20, -.10)), (1.02, (.10, -.10, .52)), (1.2, (.10, -.10, .42)), (1.4, (.10, -.10, .54)), (1.75, (.10, -.12, .46)), (BANG, (.16, -.10, -.30)))
    hitting = K((0, 0), (.16, -.4), (.28, 1), (.42, -.3), (.56, 1), (.8, -.4), (1.02, 0), (BANG, 0))[0]; roar = K((0, 0), (.75, 0), (1.02, 1), (1.7, 1), (2.1, 0), (BANG, 0))[0]; z = .15 * math.sin(math.pi * min(1, max(0, (t - .92) / .30)))
    p = idle(sk, 0); p['at'] = p['at'] + vec(0, 0, -.03 * hitting); add(p, chest=(8 * hitting - 10 * roar, 4 * hitting - 9 * roar, 0), spine=(3 * hitting, -4 * roar, 0), head=(4 * roar, 5 * hitting - 14 * roar, 0), hair1=(0, 10 * hitting - 12 * roar, 0), clav_R=(0, 0, 14 * roar))
    p['hand.R'] = free_hand(arm, 88, (-.5, -1, -.3)); p['hand.L'] = door_hand(((.38 + .03 * hitting, .15, -.24 + .04 * roar), (22, -8, 3))); return hop(sk, p, z)
PARKED = (rot(0, 5, 0), vec(.72, .08, .47))
def no_door(p, L, R):
    def left(sk, D, S): sk.door = PARKED; m = vec(1, -1, 1); return free_hand(L, 88, (-.8, .5, -.4))(sk, D, S)
    p['hand.L'] = left; p['hand.R'] = free_hand(R, 88, (-.8, -.5, -.4)); return p
def box_idle(sk, t):
    w = 2 * math.pi * t / .8; b = math.sin(w); p = idle(sk, 0); p['at'] = vec(0, .02 * math.sin(w), -.08 + .018 * b); p['chest'] = (-6, 8, 0); p['head'] = (8, -4, 3); p['hair1'] = (0, 6 * math.sin(w - .9), 0)
    return no_door(p, (.34, -.06, -.02 + .015 * b), (.24, .08, -.06 - .015 * b))
def box_run(sk, t):
    p = run(sk, t); c = math.cos(2 * math.pi * (t / RUN_TIME - .03)); return no_door(p, (.13 - .33 * c, .13 + .06 * c, -.25 - .13 * c), (.13 + .33 * c, -.13 + .06 * c, -.25 + .13 * c))
def punch(sk, t):
    """Gauche-droite d'un seul élan, le droit touche à 0,14 s."""
    K = lambda *k: spline(k, t); yaw, lean, x = K((0, (-6, 6, 0)), (.05, (-22, 4, .02)), (.14, (30, 16, .13)), (.22, (30, 14, .13)), (PUNCH, (-6, 6, 0))); R = K((0, (.24, .08, -.06)), (.05, (.10, -.06, -.10)), (.14, (.60, .20, .02)), (.21, (.58, .20, .02)), (PUNCH, (.24, .08, -.06))); L = K((0, (.34, -.06, -.02)), (.05, (.52, -.12, .0)), (.14, (.12, .06, -.08)), (PUNCH, (.34, -.06, -.02)))
    p = idle(sk, 0); p['at'] = vec(x, 0, -.12); p['hips'] = (yaw * .6, lean * .4, 0); p['spine'] = (yaw * .3, lean * .3, 0); p['chest'] = (yaw * .6, lean * .4, 0); p['head'] = (-yaw * .9, -4, 0); p['foot.L']['at'] = p['foot.L']['at'] + vec(x * .7, 0, .04 * math.sin(math.pi * min(1, t / .14)) if t < .14 else 0); return no_door(p, L, R)
plus = Extra(None, hit, (rot(28, -90, 0), vec(.30, .78, .0)))
CLIPS = {'repos': (idle, IDLE_TIME, True), 'course': (run, RUN_TIME, True), 'coup': (hit, HIT_TIME, False), 'super': (brake, BRAKE, False), 'victoire': (bang, BANG, True), **plus.clips(), 'repos_poings': (box_idle, .8, True), 'course_poings': (box_run, RUN_TIME, True), 'coup_poings': (punch, PUNCH, False)}
