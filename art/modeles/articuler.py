"""Place coudes et mains dans les limites du corps humain, sur toute la durée d'un mouvement.
Chaque main garde sa prise ; restent libres l'angle du coude et deux petites rotations de la main."""
from corps import *
# Amplitudes en degrés : confort, puis limite. Zéro = pose de repos, pouce vers l'avant et coude vers l'arrière.
LIMITS = {'torsion': (40, 78), 'flexion': (28, 58), 'deviation': (12, 28), 'epaule': (45, 90)}
STEP, SOFT = 20, 1.6
# Main libre : degrés de poignet par mètre et seconde, plafond, retard en images.
DRAG, DRAG_TOP, DRAG_LATE = 11, 30, 1.5

def dot(a, b): return (a * b).sum(-1)
def units(v): return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-9)
def frames(d, pole):
    x = units(d); z = units(pole - x * dot(pole, x)[..., None]); return np.stack([x, np.cross(z, x), z], -1)
def spin(axis, a):
    """Rotations d'angles a (degrés) autour d'un axe fixe."""
    a = np.radians(np.asarray(a, float)); x, y, z = unit(axis); K = np.array([[0, -z, y], [z, 0, -x], [-y, x, 0]])
    return np.eye(3) + np.sin(a)[..., None, None] * K + (1 - np.cos(a))[..., None, None] * (K @ K)
def twist(R, axis):
    """Torsion en degrés d'une rotation autour d'un axe."""
    w = 1 + np.trace(R, axis1=-2, axis2=-1); v = np.stack([R[..., 2, 1] - R[..., 1, 2], R[..., 0, 2] - R[..., 2, 0], R[..., 1, 0] - R[..., 0, 1]], -1)
    a = 2 * np.arctan2(dot(v, axis), w); return np.degrees((a + math.pi) % (2 * math.pi) - math.pi)

def arm(sk, s, hand, chest, S, free):
    """Bras complet pour des réglages (coude, main 1, main 2) en degrés, vectorisé sur free[..., 3]."""
    A, B, C = (sk.head[f'{n}.{s}'] for n in ('upper', 'fore', 'hand')); la, lb = np.linalg.norm(B - A), np.linalg.norm(C - B); back = vec(-1, 0, 0)
    if 'anchor' in hand:
        T = spin(hand['axes'][0], free[..., 1]) @ spin(hand['axes'][1], free[..., 2]) @ hand['turn']; W = hand['anchor'] - T @ hand['off']
    else: T, W = None, np.broadcast_to(hand['at'], free.shape[:-1] + (3,))
    to = W - S; d = np.linalg.norm(to, axis=-1); far = (la + lb) * .995; miss = np.maximum(0, d - far); d = np.clip(d, abs(la - lb) + .02, far); u = units(to)
    v0 = units(hand['pole'] - u * dot(np.broadcast_to(hand['pole'], u.shape), u)[..., None]); a = np.radians(free[..., 0])[..., None]; v = np.cos(a) * v0 + np.sin(a) * np.cross(u, v0)
    x = (la**2 - lb**2 + d**2) / (2 * d); E = S + u * x[..., None] + v * np.sqrt(np.maximum(0, la**2 - x**2))[..., None]; W = S + u * d[..., None]
    U = frames(E - S, v) @ frame(B - A, back).T; F = frames(W - E, v) @ frame(C - B, back).T
    H = T if T is not None else F @ rot(*hand.get('local', (0, 0, 0)))
    return U, F, H, E, W, miss

def angles(sk, s, chest, U, F, H):
    k = SIDES[s]; rel = np.swapaxes(F, -1, -2) @ H; axis = unit(sk.head[f'hand.{s}'] - sk.head[f'fore.{s}']); t = twist(rel, axis)
    swing = rel @ np.swapaxes(spin(axis, t), -1, -2); rest = sk.palm(s); f = swing @ rest[:, 2]
    return {'torsion': k * t, 'flexion': np.degrees(np.arctan2(f @ rest[:, 1], f @ rest[:, 2])), 'deviation': np.degrees(np.arcsin(np.clip(f @ rest[:, 0], -1, 1))),
            'epaule': k * twist(chest.T @ U, unit(sk.head[f'fore.{s}'] - sk.head[f'upper.{s}']))}

def cost(sk, s, hand, chest, S, free):
    U, F, H, E, W, miss = arm(sk, s, hand, chest, S, free); total = (miss / .01) ** 2
    for n, a in angles(sk, s, chest, U, F, H).items():
        if n != 'epaule' and 'anchor' not in hand: continue
        easy, top = LIMITS[n]; a = np.abs(a); total = total + (np.maximum(0, a - easy) / (top - easy)) ** 2 + 9 * (np.maximum(0, a - top) / 10) ** 2
    # Le coude pend sous l'épaule et reste à côté du torse, sauf si la main monte.
    e, h = (E - S) @ chest, (W - S) @ chest; k = SIDES[s]; top = np.maximum(h[..., 2], 0) * .8 - .02
    total = total + 2 * (np.maximum(0, e[..., 2] - top) / .06) ** 2 + 2 * (np.maximum(0, .015 - k * e[..., 1]) / .04) ** 2
    w = hand.get('hint', (.25, .15, .5)); return total + sum(w[i] * (free[..., i] / 60) ** 2 for i in range(3))

def path(costs, states, loop):
    """Suite de réglages la moins coûteuse, sans à-coup ; refermée sur elle-même si le mouvement boucle."""
    n = len(costs); jump = lambda a, b: (((a[:, None] - b[None] + 180) % 360 - 180) ** 2).sum(-1) / 14 ** 2
    seq = list(range(n)) + (list(range(n)) if loop else []); best = costs[0].copy(); trace = []
    for a, b in zip(seq, seq[1:]):
        m = best[:, None] + jump(states[a], states[b]) * .5; trace.append(m.argmin(0)); best = m.min(0) + costs[b]
    i = best.argmin(); out = [i]
    for t in reversed(trace): i = t[i]; out.append(i)
    out = out[::-1]
    if loop: out = out[n // 2:n // 2 + n]; out = [out[(j - n // 2) % n] for j in range(n)]
    return np.array([states[j][i] for j, i in enumerate(out)])

def smooth(x, loop):
    """Lissage gaussien des angles déroulés."""
    x = np.degrees(np.unwrap(np.radians(x), axis=0)); r = 4; g = np.exp(-.5 * (np.arange(-r, r + 1) / SOFT) ** 2); g /= g.sum(); n = len(x)
    if loop: turn = np.round((x[-1] - x[0]) / 360) * 360; pad = np.concatenate([x[-r:] - turn, x, x[:r] + turn])
    else: pad = np.concatenate([np.repeat(x[:1], r, 0), x, np.repeat(x[-1:], r, 0)])
    return np.stack([np.convolve(pad[:, i], g, 'valid') for i in range(x.shape[1])], 1)

def plan(sk, name, fn, length, loop, fps):
    """Prépare les bras d'un mouvement ; sk.solve lit ensuite sk.arms[(mouvement, côté)]."""
    n = round(length * fps) + (0 if loop else 1); shots = {s: [] for s in SIDES}; sk.arms = getattr(sk, 'arms', {}); sk.now = None
    for i in range(n):
        sk.props = {}; sk.seen = {}; sk.solve(fn(sk, i / fps))
        for s in SIDES: shots[s].append(sk.seen[s])
    for s, sh in shots.items():
        held = 'anchor' in sh[0][0]; g = np.arange(-180, 180, STEP); r = sh[0][0].get('range', (180, 20)) if held else (0, 0)
        one = np.arange(-180, 180, STEP) if r[0] >= 180 else np.linspace(-r[0], r[0], 7) if held else np.zeros(1); two = np.linspace(-r[1], r[1], 3) if held else np.zeros(1)
        grid = np.stack(np.meshgrid(g, one, two, indexing='ij'), -1).reshape(-1, 3)
        way = path([cost(sk, s, *q, grid) for q in sh], [grid] * n, loop)
        for size in (8, 3):
            near = np.stack(np.meshgrid(*[np.arange(-2, 3) * size * (held or i == 0) for i in range(3)], indexing='ij'), -1).reshape(-1, 3); states = [w + near for w in way]
            if held: states = [np.column_stack([q[:, 0], np.clip(q[:, 1], -r[0], r[0]) if r[0] < 180 else q[:, 1], np.clip(q[:, 2], -r[1], r[1])]) for q in states]
            way = path([cost(sk, s, *q, x) for q, x in zip(sh, states)], states, loop)
        way = smooth(way, loop); sk.arms[name, s] = (way, loop, fps)
        if all('at' in q[0] for q in sh): sk.wrist = getattr(sk, 'wrist', {}); sk.wrist[name, s] = (wrists(sk, s, sh, way, loop, fps), loop, fps)
        got = [angles(sk, s, q[1], *arm(sk, s, *q, w)[:3]) for q, w in zip(sh, way)]
        print('BRAS', name, s, {a: f'{min(q[a] for q in got):.0f}..{max(q[a] for q in got):.0f}' for a in LIMITS if held or a == 'epaule'}, 'saut max', round(float(np.abs(np.diff(way, axis=0)).max()), 1) if n > 1 else 0)

def wrists(sk, s, shots, way, loop, fps):
    """Angles du poignet d'une main libre, en retard sur l'avant-bras comme une masse au bout d'un ressort."""
    rest = sk.palm(s); n = len(way); F, W = [], []
    for q, w in zip(shots, way): _, f, _, _, at, _ = arm(sk, s, *q, w); F.append(f); W.append(q[1].T @ (at - q[2]))
    W = np.array(W); step = (np.roll(W, -1, 0) - np.roll(W, 1, 0)) if loop else np.gradient(W, axis=0) * 2; v = step * fps / 2
    local = np.array([rest.T @ f.T @ (q[1] @ x) for f, q, x in zip(F, shots, v)]); a = np.stack([-local[:, 1], -local[:, 0]], 1) * DRAG
    a = DRAG_TOP * np.tanh(a / DRAG_TOP); x = np.arange(n) - DRAG_LATE; x = x % n if loop else np.clip(x, 0, n - 1); at = np.arange(n + 1)
    a = np.concatenate([a, a[:1] if loop else a[-1:]]); return smooth(np.stack([np.interp(x, at, a[:, i]) for i in range(2)], 1), loop)

def drag(sk, s):
    """Rotation de traîne du poignet à l'instant courant, dans le repère de la main au repos."""
    a = read(sk, s, getattr(sk, 'wrist', {}))
    if a is None: return np.eye(3)
    rest = sk.palm(s); k = SIDES[s]; return spin(rest[:, 0], -k * a[0]) @ spin(rest[:, 1], k * a[1])

def read(sk, s, table):
    if not getattr(sk, 'now', None) or (sk.now[0], s) not in table: return None
    way, loop, fps = table[sk.now[0], s]; x = sk.now[1] * fps; n = len(way)
    if loop: x %= n; i = int(x); a, b = way[i], way[(i + 1) % n]; b = a + (b - a + 180) % 360 - 180
    else: x = min(max(x, 0), n - 1); i = min(int(x), n - 2); a, b = way[i], way[i + 1]
    return a + (b - a) * (x - i)

def chosen(sk, s):
    """Réglages du bras à l'instant courant."""
    way = read(sk, s, sk.arms) if hasattr(sk, 'arms') else None; return np.zeros(3) if way is None else way
