"""Assemble le lézard : découpe, squelette, poids et mouvements. Écrit lezard/lezard.blend.
blender -b --factory-startup --python lezard/construire.py"""
import bpy, os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [HERE, os.path.dirname(HERE)]
import corps, decoupe
from corps import *
from bete import *
from gestes_lezard import CLIPS
FPS, TRIS = 30, 22000
bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; s.render.fps = FPS
src = corps.load(os.path.join(HERE, 'source/lezard.glb'), os.path.join(HERE, 'lezard-couleur.jpg'), 1, 0, TRIS)
parts, jaw = decoupe.run(src, s, [src.active_material, paint('Chair', 'e0567f'), paint('Dent', 'fff3d0'), paint('Moelle', 'ffb03a')]); bpy.data.objects.remove(src)
sk = Beast(); sk.build(); names = [n for n in sk.order]
for o in parts.values(): o.data.transform(Matrix.Scale(SCALE, 4) @ Matrix.Translation((-MIDDLE, 0, -FLOOR))); o.data.polygons.foreach_set('use_smooth', [True] * len(o.data.polygons)); o.data.update()

MIDS = [np.array(p) for p in TAIL]
def along(c):
    """Rang du point le long de la queue, 0 à sa base."""
    best = (9, 0)
    for i in range(5):
        a, b = MIDS[i], MIDS[i+1]; d = b - a; u = min(1, max(0, (c - a).dot(d) / d.dot(d))); best = min(best, (np.linalg.norm(c - a - d * u), i + u))
    return best[1]
def tail_weights(c, spread=.42):
    x = along(c); w = {}
    for i in range(5):
        v = ramp(x, i - spread, i + spread) - (ramp(x, i + 1 - spread, i + 1 + spread) if i < 4 else 0)
        if v > 0: w[f'queue{i+1}'] = v
    rest = 1 - sum(w.values())
    if rest > .001: w['corps'] = rest
    return w

THICK = {'av': (.052, .046, .040), 'ar': (.055, .045, .038)}
def leg_weights(c):
    """Poids d'une patte selon la distance à ses trois os, et part de la patte face au tronc."""
    leg = 'av' if c[0] > .16 else 'ar'; k = 1 if c[1] > 0 else -1; pts = [np.array(p) * (1, k, 1) for p in LEGS[leg][1]]; w, near = {}, 9
    for n, a, b, r in zip(('haut', 'bas', 'pied'), pts, pts[1:], THICK[leg]):
        d = b - a; u = min(1, max(0, (c - a).dot(d) / d.dot(d))); q = np.linalg.norm(c - a - d * u) / r; near = min(near, q); w[f"{n}.{leg}.{'L' if k > 0 else 'R'}"] = 1 / max(q, .15) ** 5
    t = sum(w.values()); return {n: x / t for n, x in w.items()}, 1 - ramp(near, 1.1, 2.1)

def region(i, c):
    """Poids d'un sommet du corps ; c en unités du modèle source."""
    front = c[0] > .16; legs, near = leg_weights(c)
    lower = ramp(.050 - c[2], 0, .085) if front else ramp(.015 - c[2], 0, .07); part = near * lower * ramp(abs(c[1]), .045, .085)
    if c[2] < -.150: part = max(part, near * ramp(abs(c[1]), .055, .075))
    if c[2] < -.172: part = 1
    trunk = tail_weights(c) if c[0] < .07 else {'corps': 1 - ramp(c[0], .215, .275), 'poitrail': ramp(c[0], .215, .275)}
    if c[0] > .27 and c[2] > -.14:
        k = ramp(c[0], .295, .345); h = ramp(c[0], .345, .385); trunk = {'poitrail': 1 - k, 'cou': k * (1 - h), 'tete': k * h}
        if i in jaw:
            j = ramp(c[0], decoupe.CORNER, decoupe.CORNER + .024); trunk = {n: x * (1 - j) for n, x in trunk.items()}; trunk['machoire'] = j
        else:
            g = math.exp(-(((c[0] - .372) / .030) ** 2 + (c[1] / .055) ** 2 + ((c[2] + .088) / .032) ** 2)) * ramp(-c[2], .045, .07); trunk = {n: x * (1 - g) for n, x in trunk.items()}; trunk['gorge'] = g
    return {**{n: x * (1 - part) for n, x in trunk.items()}, **{n: x * part for n, x in legs.items()}}

for o in parts.values():
    o.parent = sk.obj; o.modifiers.new('Squelette', 'ARMATURE').object = sk.obj
    for n in names:
        if n not in o.vertex_groups: o.vertex_groups.new(name=n)
SMOOTH = 10
def smooth(me, W, held):
    """Adoucit les poids de proche en proche ; held : sommets qui gardent les leurs."""
    e = np.empty(len(me.edges) * 2, int); me.edges.foreach_get('vertices', e); a, b = e[::2], e[1::2]; n = np.bincount(e, minlength=len(W)).reshape(-1, 1)
    for _ in range(SMOOTH):
        near = np.zeros_like(W); np.add.at(near, a, W[b]); np.add.at(near, b, W[a]); new = .4 * W + .6 * near / np.maximum(n, 1); new[held] = W[held]; W = new
    return W

none = 0
for name, o in parts.items():
    inv = {g.name: g for g in o.vertex_groups}; spots = [np.array(v.co) / SCALE + vec(MIDDLE, 0, FLOOR) for v in o.data.vertices]; W = np.zeros((len(spots), len(names)))
    for i, c in enumerate(spots):
        w = region(i, c) if name == 'Corps' else tail_weights(c) if name == 'Queue' else {'tete': 1}
        for n, x in w.items(): W[i, names.index(n)] = x
    if name == 'Corps': W = smooth(o.data, W, np.array([c[0] > .39 or c[0] < -.29 or (0 < c[0] < .23 and c[2] > .045) for c in spots]))
    for g in inv.values(): g.remove(range(len(spots)))
    for i, row in enumerate(W):
        best = [k for k in np.argsort(-row)[:4] if row[k] > 2e-3]; total = sum(row[k] for k in best); none += not best
        for k in best: inv[names[k]].add([i], row[k] / total, 'REPLACE')
print('SOMMETS SANS POIDS', none, 'TRIANGLES', {n: sum(len(p.vertices) - 2 for p in o.data.polygons) for n, o in parts.items()})

start = 1; marks = s.timeline_markers; throat = sk.obj.pose.bones['gorge']
for clip, (fn, length, loop) in CLIPS.items():
    n = round(length * FPS); far = {}
    for i in range(n + 1):
        t = i / FPS if n else 0; p = fn(sk, t % length if loop else min(t, length)); sk.miss = {}; D, P = sk.solve(p); sk.key(start + i, D, P); g = 1 + max(-.1, p.get('gorge', 0)) * .85; throat.scale = (g, g, g); throat.keyframe_insert('scale', frame=start + i)
        for k, v in sk.miss.items():
            if v > .02: far.setdefault(k, []).append((i, round(float(v) * 100)))
    print('CLIP', clip, 'images', start, start + n, 'hors de portée (image, cm)', far); marks.new(clip, frame=start); start += n + 10
s.frame_end = start
bpy.ops.file.pack_all(); bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, 'lezard.blend')); print('ENREGISTRE')
