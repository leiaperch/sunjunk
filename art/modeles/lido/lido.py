"""Lido : repères, aileron porté dans le dos et mouvements, dont la nage sous le sable."""
from gestes_plus import *
SPEED = 5.4
FLOOR, SCALE = -.4905, 1.86 / .982
MARKS = {
    'hips': ((-.01, 0, -.04), (-.01, 0, .02)), 'spine': ((-.01, 0, .02), (-.01, 0, .11)), 'chest': ((-.01, 0, .11), (-.02, 0, .285)),
    'neck': ((-.02, 0, .285), (0, 0, .335)), 'head': ((0, 0, .335), (.005, 0, .44)), 'hair1': ((0, 0, .44), (0, 0, .465)), 'hair2': ((0, 0, .465), (0, 0, .49)),
    'clav': ((-.02, .03, .265), (-.028, .132, .25)), 'upper': ((-.028, .132, .25), (-.028, .215, .125)), 'fore': ((-.028, .215, .125), (.0, .29, .0)),
    'hand': ((.0, .29, .0), (.012, .312, -.045)), 'fing1': ((.012, .312, -.045), (.016, .328, -.085)), 'fing2': ((.016, .328, -.085), (.016, .342, -.125)),
    'thigh': ((-.01, .062, -.06), (.0, .088, -.24)), 'shin': ((.0, .088, -.24), (-.065, .10, -.42)),
    'foot': ((-.065, .10, -.42), (-.015, .13, -.47)), 'toe': ((-.015, .13, -.47), (.09, .19, -.48)), 'pad': ((-.028, .132, .25), (-.028, .18, .30)),
}
def region(c, w):
    if c[2] > .365 or (c[2] > .335 and c[0] > .0): return {'head': 1}
    if c[2] < -.44: return {f"{n}.{'L' if c[1] > 0 else 'R'}": x for n, x in zip(('foot', 'toe'), (1 - ramp(c[0], -.05, .0), ramp(c[0], -.05, .0)))}

def fin(body, sk):
    """Aileron de planche : corde qui recule vers la pointe, section en goutte, bande corail. Posé debout le long du dos."""
    s = SCALE; top, low, tall, thick = (.255 - FLOOR) * s, (.075 - FLOOR) * s, .31, .021; chord = top - low
    hits = [body.ray_cast(Vector((-1.2, 0, z)), Vector((1, 0, 0))) for z in np.linspace(low, top, 9)]; back = min(h[1].x for h in hits if h[0]) + .012
    N, M = 22, 26; v, band, f = [], [], []
    for i in range(N + 1):
        h = i / N; lead = .98 * h ** 1.55; trail = 1.0 + .10 * h - .17 * math.sin(math.pi * min(1, h * 1.02)) ** 1.2; trail = max(trail, lead + .012); t = thick * (1 - h ** 3) ** .5 + .002
        for j in range(2 * M):
            u = j / M if j <= M else 2 - j / M; side = 1 if j <= M else -1; prof = 2.6 * math.sqrt(max(u, 0)) * (1 - u) + .12 * (1 - u)
            v.append((back - tall * h, side * t * prof * .95, top - chord * (lead + (trail - lead) * u)))
    ring = 2 * M
    for i in range(N):
        for j in range(ring):
            f.append((i * ring + j, i * ring + (j + 1) % ring, (i + 1) * ring + (j + 1) % ring, (i + 1) * ring + j)); u = (j + .5) / M; u = u if u < 1 else 2 - u; band.append(.30 < u < .43 and i > 0)
    f.append(tuple(N * ring + k for k in range(ring))); band.append(False)
    o = solid('Aileron', v, f, paint('bleu planche', '2458d6', 0, .3)); o.data.materials.append(paint('corail planche', 'ff6a5e', 0, .35))
    for q, on in zip(o.data.polygons, band): q.material_index = int(on)
    # Socle bombé collé au maillot.
    pv, pf = [], []; A, B = 16, 40
    for i in range(A + 1):
        r = math.sin(i / A * math.pi / 2); d = math.cos(i / A * math.pi / 2)
        for j in range(B):
            a = 2 * math.pi * j / B; sq = lambda x: math.copysign(abs(x) ** .55, x); pv.append((back + .022 - .030 * d, .046 * r * sq(math.cos(a)), (top + low) / 2 + (chord / 2 + .035) * r * sq(math.sin(a))))
    pf = [(i * B + j, i * B + (j + 1) % B, (i + 1) * B + (j + 1) % B, (i + 1) * B + j) for i in range(A) for j in range(B)]
    base = solid('Socle', pv, pf, paint('bleu socle', '1b3fae', 0, .35))
    stud, faces = [], []; at = vec(back - tall * .70, 0, top - chord * 1.0 + .012)
    for side in (1, -1):
        k0 = len(stud)
        for i in range(7):
            r = math.sin(i / 6 * math.pi / 2) * .024; d = math.cos(i / 6 * math.pi / 2) * .016
            stud += [at + vec(r * math.cos(2 * math.pi * j / 18), side * (.008 + d), r * math.sin(2 * math.pi * j / 18)) for j in range(18)]
        faces += [(k0 + i * 18 + j, k0 + i * 18 + (j + 1) % 18, k0 + (i + 1) * 18 + (j + 1) % 18, k0 + (i + 1) * 18 + j) for i in range(6) for j in range(18)]
    dot = solid('Bouton', stud, faces, paint('jaune planche', 'ffd02e', 0, .3))
    for q in (o, base, dot):
        bpy.context.view_layer.objects.active = q; bpy.ops.object.select_all(action='DESELECT'); q.select_set(True); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.remove_doubles(threshold=1e-4); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode='OBJECT'); wear(q, sk, chest=1)
    return back - tall
def dress(body, sk, here): sk.door = (np.eye(3), np.zeros(3)); sk.tip = fin(body, sk); return {}
def follow(*a): pass

def idle(sk, t):
    """Poings sur les hanches, torse bombé ; il s'échauffe la nuque."""
    w = 2 * math.pi * t / 3; b = math.sin(2 * w); roll = spline([(0, (0, 0)), (.9, (0, 0)), (1.2, (4, 13)), (1.5, (9, 0)), (1.8, (4, -13)), (2.2, (0, 0))], t, 3)
    p = {'at': vec(0, .012 * math.sin(w), -.02 - .007 * b), 'hips': (-6, -2, 1.5 * math.sin(w)), 'spine': (3, -2 + b, 0), 'chest': (4, -4 - 1.6 * b, -1.5 * math.sin(w)), 'neck': (0, roll[0] * .5, roll[1] * .4), 'head': (3, roll[0] - 1, roll[1])}
    arm = free((.045, .108, -.37 + .003 * b), 82, (-.6, 1, -.05), (0, 0, 0)); hands(p, arm, arm); p.update(stand(sk, 'L', .05, .05, (16, 24))); return p

RUN = .42
def run(sk, t):
    """Course genoux hauts : les palmes claquent derrière."""
    ph = t / RUN; w = 2 * math.pi; c, s = math.cos(w * ph), math.sin(w * ph); b = math.cos(2 * w * (ph - .42))
    p = {'at': vec(.03, 0, -.085 + .045 * b), 'hips': (-11 * c, 13, 5 * s), 'spine': (5 * c, 5, -3 * s), 'chest': (12 * c, 3, -3 * s), 'neck': (-3 * c, -8, 0), 'head': (-4 * c, -11 + 2 * b, 0)}
    swing = lambda k: free((.08 + .29 * k, .10, -.27 + .13 * k), 25, (-.9, .35, -.5)); hands(p, swing(-c), swing(c)); p.update(stride(sk, ph, SPEED, RUN, .24, knee=1.25, back=.85, narrow=.03, toe_out=12)); return p

HIT = .74
def hit(sk, t):
    """Claque de nage papillon : les deux bras passent au-dessus de la tête et s'abattent. Impact à 0,27 s."""
    K = lambda *k: spline(k, t)
    lean, cl, x, z = K((0, (-2, -4, 0, -.03)), (.14, (-10, -20, -.05, .0)), (.27, (24, 20, .24, -.15)), (.36, (27, 24, .27, -.18)), (.54, (12, 8, .13, -.08)), (HIT, (-2, -4, 0, -.03)))
    arm = K((0, (.045, .108, -.37)), (.09, (-.10, .26, -.10)), (.16, (.02, .20, .42)), (.22, (.34, .14, .34)), (.27, (.48, .10, -.04)), (.36, (.30, .22, -.34)), (.50, (-.02, .24, -.42)), (HIT, (.045, .108, -.37)))
    p = {'at': vec(x, 0, z), 'hips': (0, lean * .5, 0), 'spine': (0, lean * .4, 0), 'chest': (0, cl, 0), 'neck': (0, -(lean + cl) * .3, 0), 'head': (0, -(lean + cl) * .42, 0)}
    curl = 82 - 72 * ramp(t, 0, .12) * (1 - ramp(t, .56, HIT)); m = free(arm, curl, (-.4, 1, -.1)); hands(p, m, m); p.update(lunge(sk, t, HIT, .32, .07, .25, .42)); return p

UNDER, OUT, SWIM = .42, 2.2, 3.05
def dive(sk, t):
    """Plongeon : saut tête la première, nage sous le sable où seul l'aileron dépasse, puis il jaillit à 2,2 s."""
    K = lambda *k: spline(k, t); rest = sk.head['hips'][2]; deep = .21 + sk.tip
    lay, z = K((0, (0, 0)), (.10, (8, -.16)), (.24, (48, .30)), (.34, (112, .02)), (UNDER, (104, deep - rest - .10)), (.56, (90, deep - rest)), (1.98, (90, deep - rest)), (2.10, (30, -1.35)), (OUT, (0, -.55)), (2.42, (-6, .85)), (2.66, (2, .16)), (2.76, (8, -.17)), (SWIM, (0, -.03)))
    under = ramp(t, .16, .34) * (1 - ramp(t, 2.0, 2.16)); w = 2 * math.pi * t / .5; kick = .10 * math.sin(w) * under; sway = 7 * math.sin(w / 2) * under; up = K((0, 0), (OUT - .1, 0), (OUT, 1), (2.46, 1), (2.72, 0), (SWIM, 0))[0]; wind = K((0, 0), (.10, 1), (.2, 0), (SWIM, 0))[0]
    x = K((0, 0), (.24, .18), (UNDER, .20), (.8, 0), (SWIM, 0))[0]; H = sk.head['hips'] + vec(x, 0, z); D = rot(sway, lay, 0)
    p = {'at': vec(x, 0, z), 'hips': (sway, lay, 0), 'spine': (-sway * .6, 8 * wind, 0), 'chest': (-sway * .6, 14 * wind - 8 * up, 0), 'neck': (0, -10 * under, 0), 'head': (0, -16 * under - 8 * up, 0)}
    arm = vec(.045, .108, -.37) + (vec(.06, -.10, .50) - vec(.045, .108, -.37)) * max(under, 0) + (vec(.05, .26, .44) - vec(.045, .108, -.37)) * up * (1 - under) + vec(-.30, .10, .06) * wind; m = free(arm, 82 - 70 * max(under, up, wind), (-.4, 1, -.1)); hands(p, m, m)
    ground = stand(sk, 'L', .05 * (1 - under), .05, (16, 24)); air = max(ramp(t, .10, .18) * (1 - ramp(t, 2.66, 2.74)), 0)
    for s, k in SIDES.items():
        f = ground[f'foot.{s}']; rel = f['at'] - sk.head['hips']; fly = H + D @ (rel * vec(1, .8, .97) + vec(k * kick, 0, 0)); f['at'] = f['at'] * (1 - air) + fly * air; f['turn'] = (f['turn'][0] * (1 - under), (lay + 32 * under) * air, 0); f['toe'] = 14 * math.sin(w - 1) * k * under
    p.update(ground); return p

CHEER = 1.6
def cheer(sk, t):
    """Il gonfle les biceps d'un côté, de l'autre."""
    w = 2 * math.pi * t / CHEER; c = math.cos(w); b = math.sin(2 * w)
    p = {'at': vec(0, .04 * c, -.05 - .02 * b), 'hips': (10 * c, -2, 4 * c), 'spine': (4 * c, -3, -3 * c), 'chest': (8 * c, -8, -5 * c), 'neck': (4 * c, 0, 0), 'head': (14 * c, -4, 6 * c), 'clav.L': (0, 0, -8), 'clav.R': (0, 0, 8)}
    flex = lambda k: free((.10 + .03 * k, .25 - .05 * k, .20 + .07 * k), 88, (-.15, 1, -.12)); hands(p, flex(c), flex(-c)); p.update(stand(sk, 'L', .02, .08, (20, 20))); return p
plus = Extra(None, idle, (np.eye(3), np.zeros(3)))
CLIPS = {'repos': (idle, 3., True), 'course': (run, RUN, True), 'coup': (hit, HIT, False), 'super': (dive, SWIM, False), 'victoire': (cheer, CHEER, True), **plus.clips()}
