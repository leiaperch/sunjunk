"""Mouvements du lézard. Chaque fonction rend la pose à l'instant t ; durées calées sur les réglages du jeu."""
import math
import numpy as np
from corps import spline
from bete import FEET, LEGS

TAU = 2 * math.pi
WALK_SPEED, DASH_SPEED = 3.3, 17.
REST = ((0, 6), (0, 2), (0, -2), (0, -6), (0, -8))

def K(*keys): return keys
def at(keys, t, period=None): v = spline(keys, t, period); return float(v[0]) if len(v) == 1 else v
def wave(t, period, shift=0): return math.sin(TAU * (t / period - shift))
def tail(swing, t, period, lift=0, lag=.11): return [(REST[i][0] + swing * (.5 + .28 * i) * wave(t, period, lag * i), REST[i][1] + lift * (1 if i < 2 else -.4)) for i in range(5)]
def curl(yaw, lift=(0, 0, 0, 0, 0)): return [(REST[i][0] + yaw * (.7, 1, 1.1, 1.1, 1)[i], REST[i][1] + lift[i]) for i in range(5)]
def low(depth): return {'pos': (0, 0, -depth)}

def bronze(sk, t):
    """Vautré au soleil, ventre au sable, la tête qui dodeline."""
    b = wave(t, 4); nod = at(K((0, 0), (1.6, 2), (2.3, 9), (2.7, -4), (3.2, 0)), t, 4)
    return {'pos': (0, 0, -.60 + .035 * b), 'corps': (0, .5 * b, 0), 'cou': (6, -8 - b, 0), 'tete': (8, -6 + nod, 4), 'gorge': .05 * b,
            'queue': [(3 * wave(t, 4, .1 * i) + 5, (8, 3, -3, -8, -6)[i]) for i in range(5)], 'pieds': {'av.L': (.45, .45, 0, 0, 18), 'av.R': (.25, -.45, 0, 0, -18), 'ar.L': (.35, .5, 0, 0, 25), 'ar.R': (.2, -.5, 0, 0, -25)}}

def repos(sk, t):
    b = wave(t, 2.4); s = wave(t, 2.4, .25)
    return {'pos': (0, .05 * s, -.12 + .045 * b), 'corps': (0, .6 * b, 1.1 * s), 'cou': (3 * s, 4 - 1.5 * b, 0), 'tete': (4 * wave(t, 2.4, .35), 1.5 * b, 0), 'gorge': .06 * b, 'gueule': 2 + 2 * b, 'queue': tail(9, t, 2.4)}

STRIDE, STANCE = .92, .62
PHASE = {'ar.L': 0, 'av.L': .25, 'ar.R': .5, 'av.R': .75}
def marche(sk, t):
    """Pas lourd à quatre temps. Le pied posé recule exactement à la vitesse de marche."""
    T = STRIDE; reach = WALK_SPEED * T * STANCE; feet = {}
    for f in FEET:
        u = (t / T + PHASE[f]) % 1
        if u < STANCE: feet[f] = (reach * (.5 - u / STANCE), 0, 0, 0, 0)
        else:
            v = (u - STANCE) / (1 - STANCE); e = v * v * (3 - 2 * v); feet[f] = (reach * (e - .5), 0, .62 * math.sin(math.pi * v) ** .9, 34 * math.sin(math.pi * v) * (1 - v) * 1.6, 0)
    s = wave(t, T, .08); b = wave(t, T / 2, .02)
    return {'pos': (0, .13 * s, -.34 + .07 * b), 'corps': (3.2 * wave(t, T, .3), .9 * b, 3.6 * s), 'poitrail': (-3 * wave(t, T, .3), 0, -1.5 * s), 'cou': (-3 * wave(t, T, .3), 6 - 2 * b, 0), 'tete': (-2.5 * wave(t, T, .35), 1 + 2.5 * wave(t, T / 2, .15), -2 * s), 'gueule': 3 + 2 * b, 'queue': tail(12, t, T), 'pieds': feet}

GALLOP = .42
def charge(sk, t):
    """Galop ramassé, tête en bélier."""
    T = GALLOP; feet = {}; push = {'ar.L': 0, 'ar.R': .07, 'av.L': .46, 'av.R': .54}
    for f in FEET:
        u = (t / T + push[f]) % 1; hold = .30; reach = 1.55
        if u < hold: feet[f] = (reach * (.5 - u / hold), 0, 0, 0, 0)
        else: v = (u - hold) / (1 - hold); e = v * v * (3 - 2 * v); feet[f] = (reach * (e - .5), 0, .80 * math.sin(math.pi * v), 42 * math.sin(math.pi * v) * (1 - v), 0)
    b = wave(t, T, .05)
    return {'pos': (0, 0, -.16 + .16 * b), 'corps': (0, 4.5 * wave(t, T, .28), 0), 'cou': (0, 14 - 3 * b, 0), 'tete': (0, 14 + 3 * wave(t, T, .3), 0), 'queue': [(4 * wave(t, T, .1 * i), (0, -2, -1, 0, 2)[i] - 4 * wave(t, T, .28 + .08 * i)) for i in range(5)], 'pieds': feet}

CHARGE_PREP = 1.
def charge_prep(sk, t):
    """Baisse la tête et gratte deux fois le sable avant de partir."""
    scrape = at(K((0, (0, 0, 0)), (.14, (.45, .45, 0)), (.26, (.30, 0, 0)), (.40, (-.55, 0, 0)), (.52, (.40, .45, 0)), (.64, (.30, 0, 0)), (.78, (-.55, 0, 0)), (.92, (0, .12, 0)), (1, (0, 0, 0))), t)
    back = at(K((0, 0), (.25, .3), (.75, .55), (1, .75)), t); dip = at(K((0, 0), (.3, .12), (.8, .26), (1, .30)), t); down = at(K((0, 0), (.35, .7), (1, 1)), t)
    return {'pos': (-back, 0, -.12 - dip), 'corps': (0, 3 * down, 2.2 * down * math.sin(t * 9)), 'cou': (0, 4 + 12 * down, 0), 'tete': (0, 13 * down, 3 * math.sin(t * 9) * down), 'gueule': 3 + 5 * down,
            'queue': [(5 * math.sin(t * 7 - i * .7), REST[i][1] - 5 * down) for i in range(5)], 'pieds': {'av.R': (scrape[0], 0, scrape[1], 30 * min(1, scrape[1] * 2), 0)}}

SWEEP_PREP, SWEEP = .8, 2.
def balaye_prep(sk, t):
    """S'enroule sur son flanc et lève la massue."""
    u = at(K((0, 0), (.2, .25), (.55, .92), (.8, 1)), t); shake = .8 * math.sin(t * 34) * max(0, (t - .5) / .3)
    return {'pos': (0, .22 * u, -.12 - .16 * u), 'corps': (-13 * u, 0, 5 * u), 'poitrail': (-6 * u, 0, 0), 'cou': (-13 * u, 4, 0), 'tete': (-15 * u, 2 * u, -6 * u), 'gueule': 2 + 9 * u, 'queue': curl((17 + shake) * u, tuple(k * u for k in (-6, -6, -6, -4, 8)))}

def balaye(sk, t):
    """La massue traverse tout l'arrière, s'écrase au sol, y reste, puis se relève."""
    y = at(K((0, 17), (.10, 2), (.20, -19), (.30, -22), (.45, -20), (1.55, -19), (1.80, -8), (2, 0)), t); body = at(K((0, -13), (.10, 2), (.22, 15), (.4, 12), (1.5, 10), (2, 0)), t); down = at(K((0, 0), (.10, .5), (.24, 1), (1.55, 1), (1.8, .2), (2, 0)), t); hit = at(K((.2, 0), (.26, 1), (.36, -.35), (.5, .1), (.65, 0)), t); pant = down * math.sin(t * 8)
    tug = down * 1.6 * math.sin(t * 21) * at(K((1.1, 0), (1.25, 1), (1.45, 1), (1.6, 0)), t)
    return {'pos': (0, .22 - .40 * at(K((0, 0), (.25, 1), (1.5, 1), (2, .55)), t), -.28 + .06 * hit + .16 * at(K((1.5, 0), (2, 1)), t)), 'corps': (body, -1.5 * down, 5 - 10 * at(K((0, 0), (.22, 1), (1.4, .8), (2, .5)), t)), 'poitrail': (.4 * body, 0, 0), 'cou': (.9 * body, 4 + 5 * down, 0), 'tete': (body, 4 * down + 2 * pant, .4 * body), 'gueule': 3 + 8 * down + 5 * max(0, pant), 'gorge': .08 * pant,
            'queue': [(q[0], q[1] + down * (7, 4, 1, -3, -7)[i] + hit * (2, 2, 1, -2, -3)[i]) for i, q in enumerate(curl(y + tug))]}

SPIT_PREP, SPIT = 1., .9
def crache_prep(sk, t):
    """La gorge se remplit par à-coups, la tête recule."""
    u = at(K((0, 0), (.35, .55), (.8, 1), (1, 1)), t); fill = at(K((0, 0), (.22, .35), (.32, .28), (.52, .68), (.62, .6), (.82, 1), (1, 1.05)), t); gulp = .5 * math.sin(t * 20) * u
    return {'pos': (-.35 * u, 0, -.12 + .10 * u), 'corps': (0, -5 * u, 0), 'poitrail': (0, -4 * u, 0), 'cou': (0, 4 - 20 * u + gulp, 0), 'tete': (0, 13 * u, gulp), 'gueule': 1, 'gorge': fill, 'queue': [(0, REST[i][1] + (5, 3, 0, -3, -5)[i] * u) for i in range(5)]}

def crache(sk, t):
    u = at(K((0, 1), (.09, -.9), (.22, -1), (.5, -.35), (.9, 0)), t); jaw = at(K((0, 1), (.06, 27), (.24, 25), (.42, 10), (.9, 2)), t); fill = at(K((0, 1.05), (.12, .1), (.25, -.05), (.5, 0)), t); shake = 7 * math.sin(t * 24) * max(0, 1 - t / .4)
    return {'pos': (-.35 * u if u > 0 else -.45 * u, 0, -.12 + .10 * max(0, u) + .08 * u * (u < 0)), 'corps': (0, -5 * max(0, u) + 2.5 * max(0, -u), 0), 'poitrail': (0, -4 * max(0, u) + 2 * max(0, -u), 0), 'cou': (.4 * shake, 4 - 20 * max(0, u) + 9 * max(0, -u), 0), 'tete': (shake, 13 * max(0, u) - 13 * max(0, -u), 0), 'gueule': jaw, 'gorge': fill, 'queue': [(0, REST[i][1] + (5, 3, 0, -3, -5)[i] * max(0, u) - 5 * max(0, -u) * (i < 3)) for i in range(5)]}

ROAR = 1.6
def rugit(sk, t):
    """Se redresse sur les pattes avant et rugit."""
    u = at(K((0, 0), (.28, -.6), (.55, 1), (1.15, 1), (1.6, 0)), t); up, dip = max(0, u), max(0, -u); jaw = at(K((0, 2), (.35, 2), (.55, 30), (1.12, 28), (1.35, 6), (1.6, 2)), t); shake = up * math.sin(t * 42)
    return {'pos': (.1 * up - .25 * dip, 0, -.12 - .35 * dip + .20 * up), 'corps': (0, -5 * up + 3 * dip, 0), 'poitrail': (0, -5 * up, 0), 'cou': (0, 4 - 17 * up + 14 * dip, 0), 'tete': (1.6 * shake, -9 * up + 10 * dip, 1.4 * shake), 'gueule': jaw + .8 * shake, 'gorge': .35 * up + .08 * shake, 'queue': [(3 * shake * (i > 2), REST[i][1] - 5 * up * (i < 3) + 4 * dip) for i in range(5)]}

STUN = 1.8
def sonne(sk, t):
    """Assommé : la tête tourne, les pattes flageolent."""
    a = TAU * t / STUN; s, c = math.sin(a), math.cos(a)
    return {'pos': (.10 * c, .16 * s, -.62 + .05 * math.sin(2 * a)), 'corps': (2 * s, 3 + 1.5 * c, 4 * s), 'poitrail': (0, 4, -2 * s), 'cou': (11 * s, 9 + 4 * c, 0), 'tete': (12 * math.sin(a - .5), 4 + 8 * math.cos(a - .5), 13 * math.sin(a - .3)), 'gueule': 14 + 4 * c, 'gorge': .05 * s, 'queue': [(4 * math.sin(a - .5 * i), (11, 5, -2, -8, -7)[i]) for i in range(5)],
            'pieds': {'av.L': (.15, .32, 0, 0, 14), 'av.R': (-.05, -.32, 0, 0, -14), 'ar.L': (.05, .3, 0, 0, 14), 'ar.R': (.15, -.3, 0, 0, -14)}}

SLAM = .6
def assomme(sk, t):
    """Choc de face, puis il s'affaisse dans la pose de l'étourdi."""
    end = sonne(sk, 0); u = at(K((0, 0), (.08, 0), (.36, 1.12), (.6, 1)), t); hit = at(K((0, 0), (.06, 1), (.22, .25), (.4, 0)), t); start = repos(sk, 0)
    mix = lambda a, b: tuple(x + (y - x) * u for x, y in zip(a, b)); p = {n: mix(start.get(n, (0, 0, 0)), end.get(n, (0, 0, 0))) for n in ('pos', 'corps', 'poitrail', 'cou', 'tete')}
    p['pos'] = (p['pos'][0] - .75 * hit, p['pos'][1], p['pos'][2] + .12 * hit); p['corps'] = (p['corps'][0], p['corps'][1] - 9 * hit, p['corps'][2]); p['cou'] = (p['cou'][0], p['cou'][1] - 24 * hit, p['cou'][2]); p['tete'] = (p['tete'][0], p['tete'][1] - 12 * hit, p['tete'][2])
    p['gueule'] = 14 * u + 14 * hit; p['queue'] = [mix(start['queue'][i], end['queue'][i]) for i in range(5)]; p['queue'] = [(y, q - 5 * hit) for y, q in p['queue']]; w = min(1, u); lift = .25 * math.sin(math.pi * w)
    p['pieds'] = {f: (v[0] * w, v[1] * w, lift * (f[-1] == 'L'), 0, v[4] * w) for f, v in end['pieds'].items()}; return p

DIG, DEEP = .9, 4.9
def creuse(sk, t):
    """Pique du museau et disparaît sous le sable."""
    d = at(K((0, 0), (.16, -.05), (.40, .22), (.9, 1)), t); nose = at(K((0, 0), (.16, -9), (.45, 27), (.9, 12)), t); paw = 1 if t < .9 else 0; scr = math.sin(t * 30) * paw
    return {'pos': (.9 * d, 0, -.12 - DEEP * d), 'corps': (2 * scr, nose, 3 * scr), 'cou': (0, 4 + .6 * nose, 0), 'tete': (3 * scr, .3 * nose, 0), 'queue': [(8 * math.sin(t * 16 - i), REST[i][1] - .35 * max(0, nose)) for i in range(5)],
            'pieds': {'av.L': (.5 * scr + .5 * d, 0, .3 * max(0, scr) - DEEP * d, 25 * d, 0), 'av.R': (-.5 * scr + .5 * d, 0, .3 * max(0, -scr) - DEEP * d, 25 * d, 0), 'ar.L': (.9 * d, 0, -DEEP * d + .55 * math.sin(math.pi * min(1, max(0, d))), 0, 0), 'ar.R': (.9 * d, 0, -DEEP * d + .55 * math.sin(math.pi * min(1, max(0, d))), 0, 0)}}

RISE = 1.6
def sort(sk, t):
    """Jaillit du sable, retombe de tout son poids, puis rugit."""
    z = at(K((0, -DEEP), (.34, .55), (.44, .85), (.60, 0), (.68, -.22), (.86, .05), (1.6, 0)), t); nose = at(K((0, -36), (.34, -26), (.46, -10), (.60, 7), (.74, 2), (1, -5), (1.35, -4), (1.6, 0)), t); land = at(K((.56, 0), (.66, 1), (.86, -.15), (1.05, 0)), t); jaw = at(K((0, 12), (.34, 26), (.6, 6), (.84, 5), (1, 30), (1.34, 27), (1.6, 2)), t); roar = at(K((.84, 0), (1, 1), (1.34, 1), (1.6, 0)), t); shake = roar * math.sin(t * 42)
    feet = {f: (at(K((0, -.4), (.4, .35 if f[:2] == 'av' else -.45), (.6, 0)), t), 0, at(K((0, -DEEP), (.34, .35), (.44, .9 if f[:2] == 'av' else .7), (.60, 0)), t) , at(K((.2, 45), (.45, 30), (.6, 0)), t), 0) for f in FEET}
    return {'pos': (at(K((0, -.9), (.6, 0)), t), 0, -.12 + z - .42 * land), 'corps': (0, nose + 2 * land, 0), 'poitrail': (0, -4 * roar, 0), 'cou': (0, 4 + 12 * land - 14 * roar, 0), 'tete': (1.6 * shake, 8 * land - 9 * roar, 1.4 * shake), 'gueule': jaw + shake, 'gorge': .3 * roar, 'queue': [(3 * shake * (i > 2), REST[i][1] + at(K((0, 9), (.4, 9), (.62, -9), (.8, 3), (1, 0)), t) * (1 if i < 3 else .5)) for i in range(5)], 'pieds': feet}

FLINCH = .55
def aie(sk, t):
    """Une partie vient de casser : il se cabre et secoue la tête."""
    u = at(K((0, 0), (.09, 1), (.25, .5), (.55, 0)), t); s = math.sin(t * 30) * u
    return {'pos': (-.35 * u, 0, -.12 + .12 * u), 'corps': (3 * s, -4 * u, 4 * s), 'cou': (6 * s, 4 - 15 * u, 0), 'tete': (12 * s, -8 * u, 9 * s), 'gueule': 2 + 22 * u, 'queue': [(8 * s, REST[i][1] - 6 * u * (i < 3)) for i in range(5)]}

DEATH = 3.2
def meurt(sk, t):
    """Titube, plie les pattes avant, s'écrase sur le flanc ; la queue retombe en dernier."""
    r = at(K((0, 0), (.25, -.5), (.6, .4), (.95, 0)), t); knee = at(K((.55, 0), (1.05, 1), (1.18, .92), (1.35, 1)), t); fall = at(K((1.0, 0), (1.75, 1), (1.88, .94), (2.05, 1)), t); jaw = at(K((0, 2), (.2, 26), (.7, 12), (1.05, 20), (1.7, 9), (2.1, 14), (3.2, 12)), t); drop = at(K((1.5, 0), (1.95, 1), (2.08, .8), (2.25, 1)), t); last = at(K((2.3, 0), (2.5, 1), (2.8, 0)), t); up = at(K((0, 0), (.22, 1), (.6, 0)), t)
    return {'pos': (.12 * r - .15 * up + .45 * knee, .3 * r - .55 * fall, -.12 - .42 * knee - .02 * fall + .10 * up), 'corps': (5 * r - 6 * fall, 11 * knee - 10 * fall - 4 * up, 7 * r + 21 * fall), 'poitrail': (0, 3 * knee, 5 * fall), 'cou': (8 * r - 12 * fall, 4 - 16 * up + 1 * knee + 0 * fall - 3 * last, 4 * fall), 'tete': (6 * r - 10 * fall, -9 * up + 2 * fall - 4 * last, 6 * fall), 'gueule': jaw, 'gorge': .12 * last,
            'queue': [(6 * r - 9 * fall, (REST[i][1] - 7 * up * (i < 3) - 7 * knee * (i < 3)) * (1 - drop) - drop * (7, 5, 2, -2, -6)[i]) for i in range(5)],
            'pieds': {'av.L': (-.55 * knee + .25 * fall, .30 * fall, .55 * fall, 38 * knee - 30 * fall, 0), 'av.R': (-.45 * knee + .3 * fall, -.35 * fall, 0, 38 * knee - 38 * fall, -10 * fall), 'ar.L': (.35 * fall, .5 * fall, .45 * fall, 0, 0), 'ar.R': (.35 * fall, -.35 * fall, 0, 0, -12 * fall)}}

# nom : (fonction, durée, boucle)
CLIPS = {'bronze': (bronze, 4, True), 'repos': (repos, 2.4, True), 'marche': (marche, STRIDE, True), 'charge': (charge, GALLOP, True), 'sonne': (sonne, STUN, True), 'rugit': (rugit, ROAR, False), 'charge_prep': (charge_prep, CHARGE_PREP, False), 'balaye_prep': (balaye_prep, SWEEP_PREP, False),
         'balaye': (balaye, SWEEP, False), 'crache_prep': (crache_prep, SPIT_PREP, False), 'crache': (crache, SPIT, False), 'assomme': (assomme, SLAM, False), 'creuse': (creuse, DIG, False), 'sort': (sort, RISE, False), 'aie': (aie, FLINCH, False), 'meurt': (meurt, DEATH, False)}
