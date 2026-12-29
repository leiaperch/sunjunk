"""Carom : repères, lance-pierre à élastique vivant et mouvements."""
from gestes import *
import os
SPEED = 5.4
FLOOR, SCALE = -.4905, 2.05 / .981
FORK = 1.5
PULL = .60
MARKS = {
    'hips': ((0, 0, 0), (0, 0, .06)), 'spine': ((0, 0, .06), (0, 0, .14)), 'chest': ((0, 0, .14), (-.005, 0, .255)),
    'neck': ((-.005, 0, .255), (.01, 0, .30)), 'head': ((.01, 0, .30), (.015, 0, .42)), 'hair1': ((-.02, 0, .43), (-.07, 0, .45)), 'hair2': ((-.07, 0, .45), (-.09, 0, .36)),
    'clav': ((-.01, .025, .24), (-.01, .09, .225)), 'upper': ((-.01, .09, .225), (-.01, .16, .112)), 'fore': ((-.01, .16, .112), (.025, .22, .005)),
    'hand': ((.025, .22, .005), (.035, .235, -.03)), 'fing1': ((.035, .235, -.03), (.04, .245, -.053)), 'fing2': ((.04, .245, -.053), (.045, .255, -.08)),
    'thigh': ((0, .05, -.03), (.006, .098, -.235)), 'shin': ((.006, .098, -.235), (-.02, .115, -.425)),
    'foot': ((-.02, .115, -.425), (.04, .115, -.472)), 'toe': ((.04, .115, -.472), (.09, .113, -.477)), 'pad': ((-.01, .09, .225), (-.01, .15, .27)),
}
def region(c, w):
    """Locks souples derrière l'élastique, sachet de billes accroché à la ceinture."""
    if -.145 < c[1] < -.055 and -.055 < c[2] < .042 and c[0] > .052: return {'hips': .6, 'thigh.R': .4}
    soft = max(ramp(c[2], .42, .48), ramp(-c[0], .03, .07) if c[2] > .30 else 0)
    if soft > 0:
        d = np.linalg.norm(c - vec(-.02, 0, .43)); a, b = ramp(d, .025, .075) * soft, ramp(d, .06, .14); return {'head': 1 - a, 'hair1': a * (1 - b), 'hair2': a * b}
    if c[2] > .315: return {'head': 1}

RING, REST = vec(0, .152, .452), vec(-.028, .066, .262)
def dress(body, sk, here):
    src = os.path.join(here, 'armes/source/lance-pierre.glb'); col = os.path.join(here, 'armes/lance-pierre-couleur.jpg'); m = Matrix.Scale(FORK, 4)
    inside = lambda c: c.z > .185 and abs(c.y) < (.095 if c.z < .3 else .13 if c.z < .43 else .150); pouch = lambda c: abs(c.y) < .078 and c.z < .275
    fork = piece('Lance-pierre', src, m, 4200, lambda c: not inside(c), col); bag = piece('Poche', src, m, 500, lambda c: inside(c) and pouch(c), col); bag.parent = fork
    bag.shape_key_add(name='Basis'); k = bag.shape_key_add(name='tendu')
    for d in k.data: d.co.x -= PULL
    v, f, far = [], [], []
    for s in (1, -1):
        path = [(0, .152, .452), (0, .126, .442), (0, .108, .405), (0, .100, .34), (-.012, .088, .292), (-.028, .064, .260)]; n = len(path); mir = vec(1, s, 1)
        a = [np.array(p) * mir * FORK for p in path]; end = a[-1] - vec(PULL, 0, 0); b = [a[0] + (end - a[0]) * i / (n - 1) for i in range(n)]
        q, g = tube(a, .012 * FORK); r, _ = tube(b, .0075 * FORK); f += [tuple(i + len(v) for i in e) for e in g]; v += q; far += r
    band = solid('Élastique', v, f, paint('gomme', 'e0567c', 0, .5)); band.parent = fork; band.shape_key_add(name='Basis'); k = band.shape_key_add(name='tendu')
    for d, p in zip(k.data, far): d.co = p
    bpy.ops.mesh.primitive_uv_sphere_add(radius=.062, segments=20, ring_count=12); ball = bpy.context.object; ball.name = 'Bille'; ball['suit'] = 1; ball.data.materials.append(paint('bille', '19d8d0', 0, .08)); ball.data.polygons.foreach_set('use_smooth', [True] * len(ball.data.polygons))
    return {'fourche': fork}
SEAT = (REST * vec(1, 0, 1) + vec(-.004, 0, -.022)) * FORK
def follow(sk, f, posed, clip, t, pose):
    """Élastique, poche et bille suivent la tension du geste."""
    D, P, props, val = posed; pull = val.get('tension', 0); R, O = props['fourche']; ball = bpy.data.objects['Bille']; size = 1.; first = clip
    if clip == 'super': clip, t = 'coup', slow(t)
    for n in ('Poche', 'Élastique'):
        k = bpy.data.objects[n].data.shape_keys.key_blocks['tendu']; k.slider_min = -1; k.value = pull; k.keyframe_insert('value', frame=f)
    if clip == 'repos': at = P['hand.R'] + D['hand.R'] @ sk.palm('R') @ vec(0, .075, .10) + vec(0, 0, toss(t)); size = val.get('jeu', 1)
    elif clip == 'coup' and t <= FIRE: at = O + R @ (SEAT + vec(-PULL * pull, 0, 0)); size = ramp(t, .04, .12)
    elif clip == 'coup': R0, O0 = pose(first, BIG_FIRE if first == 'super' else FIRE)[2]['fourche']; at = O0 + R0 @ (SEAT - vec(PULL, 0, 0)) + (t - FIRE) * vec(24, 0, -.6); size = float(t < FIRE + .34)
    else: at, size = O, 0
    ball.location = at; ball.scale = (max(size, 1e-3),) * 3; ball.keyframe_insert('location', frame=f); ball.keyframe_insert('scale', frame=f)

def fork(at, to, side, grip, world=False):
    """side : direction du travers de la fourche (+Y de l'arme)."""
    z = unit(np.array(to, float)); y = np.array(side, float); y = unit(y - z * z.dot(y)); return held('fourche', at, np.column_stack([np.cross(y, z), y, z]), (0, 0, grip), world)
TOSS = 1.
def toss(t):
    """Hauteur de la bille au-dessus de la paume : lancée une fois par seconde."""
    u = (t % TOSS) / TOSS; u = (u - .22) / .56; return .42 * 4 * u * (1 - u) if 0 < u < 1 else 0

def idle(sk, t):
    """Accoudée à son lance-pierre planté dans le sable, elle fait sauter une bille."""
    w = 2 * math.pi * t / 4; b = math.sin(w); u = (t % TOSS) / TOSS; dip = spline([(0, 0), (.14, -.035), (.24, .045), (.5, .01), (.80, -.01), (.88, -.04), (1, 0)], u)[0]
    p = {'at': vec(-.02, .10, -.045 - .006 * b), 'hips': (6, 0, -7), 'spine': (-3, 2 + .6 * b, -4), 'chest': (-6, 1 - .8 * b, -3), 'neck': (-4, 1, 6), 'head': (-8 + 4 * math.sin(w - .7), 5 - 34 * dip, 7),
         'hair1': (2 * math.sin(w - 1), 3 * math.sin(2 * w), 0), 'hair2': (3 * math.sin(w - 1.4), 4 * math.sin(2 * w - .5), 0), 'clav.L': (0, 0, -16)}
    c = fork((.04, .74, .725), (.02, -.07, 1), (.10, 1, 0), 0, True)
    hands(p, lambda sk, D, S, s: (c(sk), flat((.17, .66, 1.40), (0, -.25, -1), (.75, .45, -.55), 28, (-.35, .8, .9), True)(sk, D, S, s))[1],
          flat((.27, .40, 1.13 + dip), (-.05, .1, 1), (.85, .45, .05), 22, (-.6, .6, -.8), True))
    p.update(stand(sk, 'R', .05, 0, (4, 16))); p['foot.R']['at'] += vec(.06, -.02, 0); p['valeurs'] = {'jeu': 1}; return p

RUN = .58
def run(sk, t):
    """Grandes foulées tranquilles, le lance-pierre sous le bras comme une planche."""
    ph = t / RUN; w = 2 * math.pi; c, s = math.cos(w * ph), math.sin(w * ph); b = math.cos(2 * w * (ph - .42))
    p = {'at': vec(.02, 0, -.125 + .050 * b), 'hips': (-9 * c, 7, 4 * s), 'spine': (5 * c, 2, -3 * s), 'chest': (10 * c, 1, -2 * s), 'neck': (-4 * c, -3, 0), 'head': (-5 * c, -4 + 2 * b, 0),
         'hair1': (5 * math.sin(w * (ph - .12)), -16 + 11 * math.cos(2 * w * (ph - .56)), 0), 'hair2': (7 * math.sin(w * (ph - .2)), -10 + 14 * math.cos(2 * w * (ph - .66)), 0)}
    a = fork((.05 - .04 * c, .33, -.33 + .02 * b), (.96, .10, .16 + .03 * b), (0, .55, .85), -.12 * FORK)
    hands(p, on(a, (0, 0, -.12 * FORK), (0, 0, 1), (.15, .1, -1), (-.9, .5, 0), .055, 58), free((.12 + .30 * c, .07 - .05 * c, -.34 + .13 * c), 40, (-.9, .3, -.4)))
    p.update(stride(sk, ph, SPEED, RUN, .27, knee=.9, back=.8)); return p

HIT, FIRE, HOLD = .82, .28, -.13 * FORK
def hit(sk, t):
    """Tire l'élastique jusqu'à la joue et lâche. Départ de la bille à 0,28 s."""
    K = lambda *k: spline(k, t)
    yaw, cy, lean, x, z = K((0, (-8, -8, 3, 0, -.05)), (.13, (-24, -26, 0, -.02, -.07)), (FIRE, (-28, -32, -5, -.05, -.09)), (.36, (-20, -20, 6, .05, -.08)), (.55, (-16, -16, 3, .02, -.06)), (HIT, (-8, -8, 3, 0, -.05)))
    pull = K((0, 0), (.09, 0), (.24, 1), (FIRE, 1.), (.31, -.16), (.35, .10), (.39, -.05), (.44, 0), (HIT, 0))[0]
    at = K((0, (.28, .30, 1.02)), (.12, (.55, .06, 1.12)), (FIRE, (.58, .05, 1.13)), (.34, (.57, .06, 1.22)), (.50, (.52, .12, 1.12)), (HIT, (.28, .30, 1.02)))
    to = K((0, (.70, .15, .60)), (.12, (.05, -.72, 1)), (FIRE, (.02, -.76, 1)), (.34, (-.18, -.70, 1)), (.50, (.16, -.50, 1)), (HIT, (.70, .15, .60)))
    side = K((0, (-.2, .7, .5)), (.12, (0, 1, .75)), (.5, (0, 1, .50)), (HIT, (-.2, .7, .5))); f = fork(at, to, side, HOLD, True)
    h = K((0, (0, 0)), (.16, (0, 8)), (.31, (0, -22)), (.42, (0, 18)), (.58, (0, -6)), (HIT, (0, 0)))
    p = {'at': vec(x, 0, z), 'hips': (yaw, lean * .4, 0), 'spine': (cy * .4, lean * .4, 0), 'chest': (cy * .6, lean, 0), 'neck': (-(yaw + cy) * .42, 0, 3), 'head': (-(yaw + cy) * .5, 1, 5), 'hair1': (h[0], h[1], 0), 'hair2': (h[0], h[1], 0),
         'valeurs': {'tension': pull}}
    def draw(sk, D, S, s):
        """La main droite tient la poche, puis s'ouvre et recule au départ de la bille."""
        R, O = f(sk); rest = sk.palm('R'); pinch = O + R @ (SEAT + vec(-PULL * max(pull, 0) - .03, 0, 0)); F, N = (K(*q) for q in (((0, (1, .25, .05)), (FIRE, (1, .25, .05)), (.36, (.15, -.35, .95)), (.52, (.75, -.05, .45)), (HIT, (1, .25, .05))), ((0, (0, 1, 0)), (FIRE, (0, 1, 0)), (.36, (1, .3, 0)), (.52, (.3, 1, -.2)), (HIT, (0, 1, 0))))); F = unit(F); N = unit(N - F * F.dot(N)); turn = np.column_stack([-np.cross(N, F), N, F]) @ rest.T
        size = np.linalg.norm(sk.tail['hand.R'] - sk.head['hand.R']); side = np.cross(N, F)
        away = K((0, (.12, -.34, 1.10)), (FIRE, (-.10, -.38, 1.58)), (.36, (-.06, -.48, 1.56)), (.52, (.06, -.42, 1.30)), (HIT, (.12, -.34, 1.10)))
        u = ramp(t, .03, .10) if t < FIRE else 1 - ramp(t, FIRE - .001, FIRE + .035); return {'anchor': pinch * u + away * (1 - u), 'off': rest[:, 2] * size * 1.7 * u, 'axes': (F, side), 'range': (80, 25), 'hint': (.25, .2, .5), 'pole': vec(-.8, -.9, .25), 'curl': 55 * u + 14 * (1 - u), 'turn': turn}
    p['hand.L'] = lambda sk, D, S: on(f, (0, 0, HOLD), (0, 0, 1), (1, .35, -.1), (-.2, .9, -.5), .055, 58)(sk, D, S, 'L'); p['hand.R'] = lambda sk, D, S: draw(sk, D, S, 'R')
    p.update(lunge(sk, t, HIT, .20, .02, .15, .50, heel=16, push=.36)); return p
from gestes_plus import *
BOW, BIG, BIG_FIRE = 3.0, 1.10, .46
def slow(t): return np.interp(t, (0, .26, BIG_FIRE, BIG), (0, .23, FIRE, HIT))
def big(sk, t):
    """Quitte ou double : elle tire plus loin, tremble, lâche et recule sous le choc. Départ à 0,46 s."""
    p = hit(sk, slow(t)); d = ramp(t, .10, .30) * (1 - ramp(t, BIG_FIRE, BIG_FIRE + .06)); r = ramp(t, BIG_FIRE, BIG_FIRE + .07) * (1 - ramp(t, .70, BIG)); shake = d * math.sin(t * 95) * .8
    p['at'] = p['at'] + vec(-.05 * d - .08 * r, 0, -.09 * d - .03 * r); return add(p, hips=(0, -4 * d - 6 * r, 0), spine=(0, -3 * d - 6 * r, 0), chest=(shake, -2 * d - 8 * r, 0), head=(0, 6 * d + 9 * r, 0), hair1=(0, -30 * r, 0), hair2=(0, -26 * r, 0))
def bow(sk, t):
    """Révérence, une main sur le lance-pierre : elle savait qu'elle gagnerait."""
    e = spline([(0, 0), (.45, 0), (.95, 1), (1.45, 1), (2.0, 0), (BOW, 0)], t)[0]; p = idle(sk, t * 4 / BOW)
    p['at'] = p['at'] + vec(-.13, .02, -.05) * e; add(p, hips=(0, 16 * e, 0), spine=(0, 13 * e, 0), chest=(8 * e, 13 * e, 0), neck=(0, 3 * e, 0), hair1=(0, -14 * e, 0)); p['head'] = (-6 - 4 * math.sin(2 * math.pi * t / BOW), 2 + 10 * e, 7); p['valeurs'] = {}
    left = p['hand.L']; arm = spline([(0, (.12, .12, -.40)), (.45, (.30, .18, -.05)), (.95, (.20, -.12, -.30)), (1.45, (.20, -.12, -.30)), (1.95, (.16, .42, -.10)), (2.5, (.14, .30, -.24)), (BOW, (.12, .12, -.40))], t)
    p['hand.R'] = lambda sk, D, S: free(arm, 18, (-.6, .7, -.5))(sk, D, S, 'R'); return p
flat_fork = np.column_stack([vec(0, 0, 1), unit(vec(-.45, .9, 0)), np.cross(vec(0, 0, 1), unit(vec(-.45, .9, 0)))])
plus = Extra('fourche', hit, (flat_fork, vec(.15, -.62, .09)))
CLIPS = {'repos': (idle, 4., True), 'course': (run, RUN, True), 'coup': (hit, HIT, False), 'super': (big, BIG, False), 'victoire': (bow, BOW, True), **plus.clips()}
