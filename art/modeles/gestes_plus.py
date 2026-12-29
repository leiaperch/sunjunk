"""Mouvements ajoutés aux quatre champions : coup reçu, chute, assis sonné, victoire, super et poings de Roz."""
from gestes import *
FALL, DIZZY, OUCH = .75, 2.0, .42

def mixed(a, b, u):
    q = Matrix(a[0]).to_quaternion().slerp(Matrix(b[0]).to_quaternion(), u); return np.array(q.to_matrix()), a[1] * (1 - u) + b[1] * u
def track(keys, t):
    """Trajectoire d'arme entre des poses (temps, (rotation, position)), avec départs et arrêts adoucis."""
    if t <= keys[0][0]: return keys[0][1]
    for (t0, a), (t1, b) in zip(keys, keys[1:]):
        if t <= t1: return mixed(a, b, ramp(t, t0, t1))
    return keys[-1][1]
def add(p, **more):
    for n, d in more.items(): n = n.replace('_', '.'); p[n] = tuple(x + y for x, y in zip(p.get(n, (0, 0, 0)), d))
    return p

class Extra:
    """weapon : nom de l'arme ; guard : pose de garde ; ground : arme posée au sol, (rotation, position)."""
    def __init__(self, weapon, guard, ground): self.weapon, self.guard, self.ground, self.start = weapon, guard, ground, None
    def put(self, sk, pose):
        sk.door = pose
        if self.weapon: sk.props[self.weapon] = pose
        return pose
    def first(self, sk):
        """Pose de l'arme au début de la garde, dans le repère du sol."""
        if self.start is None:
            now, sk.now = sk.now, None; sk.solve(self.guard(sk, 0)); self.start = sk.props[self.weapon] if self.weapon else sk.door; sk.now = now
        return self.start
    def carry(self, pose, hand):
        """Place l'arme, puis calcule la main."""
        def f(sk, D, S, s): self.put(sk, pose); return hand(sk, D, S, s)
        return f

    def ouch(self, sk, t):
        """Coup reçu : le buste part en arrière, la tête suit avec un temps de retard."""
        e = spline([(0, 0), (.06, 1), (.15, .8), (.30, -.12), (OUCH, 0)], t)[0]; h = spline([(0, 0), (.04, .5), (.11, 1), (.22, .2), (.32, -.2), (OUCH, 0)], t)[0]
        p = self.guard(sk, 0); p['at'] = p['at'] + vec(-.09, .02, -.05) * abs(e) * np.sign(e)
        return add(p, hips=(8 * e, -5 * e, -3 * e), spine=(3 * e, -7 * e, 0), chest=(8 * e, -10 * e, 4 * e), neck=(-6 * h, 5 * h, 0), head=(-12 * h, 13 * h, 7 * h), hair1=(0, -26 * h, 0), hair2=(0, -20 * h, 0), clav_L=(0, 0, 8 * e), clav_R=(0, 0, -8 * e))

    def sat(self, sk, t, down, land=0.):
        """Assis sur le sable, jambes devant, tête qui tourne. down : 0 debout, 1 assis."""
        hips = sk.head['hips']; tall = sk.head['head'][2] / 1.5; legs = leg(sk); w = 2 * math.pi * t / DIZZY; e = down
        p = {'at': vec(-.22 * tall, 0, .185 * tall - hips[2]) * e + vec(0, 0, -.03) * (1 - e) + vec(0, 0, .05) * land, 'hips': (0, -14 * e, 0), 'spine': (0, 10 * e, 2 * math.sin(w) * e), 'chest': (3 * math.sin(w) * e, 14 * e, 3 * math.cos(w) * e),
             'neck': (0, 4 * e, 0), 'head': (12 * math.sin(w) * e, 6 * e + 7 * math.cos(w) * e, 12 * math.cos(w) * e), 'hair1': (0, 6 * math.sin(w - .7) * e, 0), 'hair2': (0, 8 * math.sin(w - 1.1) * e, 0)}
        for s, k in SIDES.items():
            a = sk.head[f'foot.{s}']; far = vec(hips[0] - .22 * tall + legs * (.74 if s == 'L' else .62), a[1] + k * .07, a[2]); lift = 4 * e * (1 - e) * .10
            p[f'foot.{s}'] = {'at': a * (1 - e) + far * e + vec(0, 0, lift), 'turn': (k * 14 * e, -16 * 4 * e * (1 - e) - 8 * e, 0), 'open': 12 + 10 * e}
        return p
    def fall(self, sk, t):
        """Recule d'un pas, tombe assis, rebondit une fois."""
        down = spline([(0, 0), (.10, .04), (.36, 1), (.60, 1), (FALL, 1)], t)[0]; land = max(0, math.sin(math.pi * (t - .36) / .20)) if .36 < t < .56 else 0
        p = self.sat(sk, 0, min(down, 1), land); up = math.sin(math.pi * ramp(t, .05, .45)); add(p, chest=(0, -14 * up, 0), head=(0, -10 * up, 0))
        a, b = self.first(sk), self.ground; R, O = track([(0, a), (.42, b)], t); pose = (R, O + vec(0, 0, .16) * up)
        arm = K = spline([(0, (.20, .02, -.20)), (.20, (.34, .20, .14)), (.42, (.22, .12, -.26)), (FALL, (.24, .02, -.30))], t)
        return hands(p, self.carry(pose, free(arm, 30)), free(arm, 30))
    def dizzy(self, sk, t):
        p = self.sat(sk, t, 1); return hands(p, self.carry(self.ground, free((.24, .02, -.30), 30)), free((.24, .02, -.30), 30))
    def clips(self): return {'aie': (self.ouch, OUCH, False), 'tombe': (self.fall, FALL, False), 'ko': (self.dizzy, DIZZY, True)}

def hop(sk, p, z, tuck=0.):
    """Décolle les deux pieds avec le corps ; tuck replie les jambes."""
    p['at'] = p['at'] + vec(0, 0, z)
    for s in SIDES: f = p[f'foot.{s}']; f['at'] = f['at'] + vec(-.05 * tuck, 0, z + .16 * tuck); f['turn'] = (f['turn'][0], f['turn'][1] + 34 * min(1, z * 6), 0); f['toe'] = f.get('toe', 0) + 6 * min(1, z * 6)
    return p
