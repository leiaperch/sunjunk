"""Repeint une texture corrigée en aplats nets : couleurs regroupées, bords lissés sur la surface, ombres peintes atténuées.
blender -b --factory-startup --python aplats.py -- <nom> <source.glb> <sortie.jpg>
Sans palette pour <nom> dans aplats_palettes.py, affiche les groupes trouvés."""
import bpy, sys, os
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
ARGS = sys.argv[sys.argv.index('--') + 1:]
name, src, dst = ARGS
sys.argv = sys.argv[:sys.argv.index('--') + 1] + ['', '', '']
code = open(os.path.join(HERE, 'couleurs.py'), encoding='utf8').read().split('\nname, src, dst')[0]; exec(code)
import aplats_palettes as P
NEAR = .012
LIGHT = .45

def lin(c): return np.where(c > .04045, ((c + .055) / 1.055) ** 2.4, c / 12.92)
def lab(c):
    m = lin(c) @ np.array([[.4124, .2126, .0193], [.3576, .7152, .1192], [.1805, .0722, .9505]]) / np.array([.9505, 1, 1.089])
    f = np.where(m > .008856, np.cbrt(m), 7.787 * m + 16 / 116); return np.stack([116 * f[..., 1] - 16, 500 * (f[..., 0] - f[..., 1]), 200 * (f[..., 1] - f[..., 2])], -1).astype(np.float32)

def disc(r, step=1): return [(i, j) for i in range(-r, r + 1, step) for j in range(-r, r + 1, step) if i * i + j * j <= r * r]
def gather(p, valid, offsets, add):
    """Appelle add(décalage, voisin sur la même surface) pour chaque voisin."""
    for dy, dx in offsets:
        q = np.roll(p, (dy, dx), (0, 1)); near = valid & np.roll(valid, (dy, dx), (0, 1)) & (np.abs(q - p).sum(-1) < NEAR); add((dy, dx), near)

def groups(points, k, seed=3):
    rng = np.random.default_rng(seed); c = [points[rng.integers(len(points))]]
    for _ in range(k - 1):
        d = np.min([((points - q) ** 2).sum(-1) for q in c], 0); c.append(points[rng.choice(len(points), p=d / d.sum())])
    c = np.array(c)
    for _ in range(25):
        near = np.argmin(((points[:, None] - c) ** 2).sum(-1), 1); c = np.array([points[near == i].mean(0) if (near == i).any() else c[i] for i in range(k)])
    return c

tri, uv, c = load(src); p = positions(tri, uv); valid = p[..., 2] < 5
spec = P.HEROES.get(name); keep = spec['garde'](p) if spec else np.zeros(p.shape[:2], bool)
L = lab(c); feat = L * np.array([LIGHT, 1, 1], np.float32); pick = np.flatnonzero(valid & ~keep)
if not spec:
    rng = np.random.default_rng(1); cent = groups(feat.reshape(-1, 3)[rng.choice(pick, 25000)], 14)
    lbl = np.argmin(((feat.reshape(-1, 3)[pick][:, None] - cent) ** 2).sum(-1), 1); cc, pp = c.reshape(-1, 3)[pick], p.reshape(-1, 3)[pick]
    for i in np.argsort(-np.bincount(lbl, minlength=14)):
        m = lbl == i; print('GROUPE', name, '#%02x%02x%02x' % tuple((np.median(cc[m], 0) * 255).astype(int)), f'{m.mean() * 100:4.1f} %', 'z', np.percentile(pp[m][:, 2], (5, 50, 95)).round(2), '|y|', np.percentile(np.abs(pp[m][:, 1]), (5, 50, 95)).round(2))
    print('BORNES', name, pp.min(0).round(3), pp.max(0).round(3)); sys.exit()

tones = spec['tons']; K = len(tones); hexa = lambda h: np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)], np.float32)
seen = lab(np.array([hexa(t[0]) for t in tones])) * np.array([LIGHT, 1, 1]); paint = np.array([hexa(t[1]) for t in tones], np.float32)
cost = np.stack([((feat - s) ** 2).sum(-1) for s in seen], -1).astype(np.float32)
for i, t in enumerate(tones):
    if len(t) > 2 and t[2]: cost[..., i][~t[2](p)] = 1e6
label = np.argmin(cost, -1).astype(np.int8); del cost
for r in (3, 5, 4):
    votes = np.zeros((K, SIZE, SIZE), np.float32); idx = np.arange(SIZE * SIZE)
    def add(d, near): l = np.roll(label, d, (0, 1)).ravel(); votes.reshape(K, -1)[l, idx] += near.ravel()
    gather(p, valid, disc(r), add); label = np.argmax(votes, 0).astype(np.int8)
names = [t[1] for t in tones]; first = np.array([names.index(n) for n in names], np.int8); label = first[label]
if 'meches' in spec:
    # Pointes de mèches : au-delà du rayon, chaque mèche est un morceau du maillage et prend une seule couleur.
    hair, centre, radius, tips = spec['meches']; hair = names.index(hair); keys, vert = np.unique(tri.reshape(-1, 3).round(5), axis=0, return_inverse=True); vert = vert.reshape(-1, 3)
    out3 = np.linalg.norm(keys - np.array(centre), axis=1) > radius; edges = np.concatenate([vert[:, (0, 1)], vert[:, (1, 2)]]); edges = edges[out3[edges].all(1)]; lock = np.arange(len(keys))
    for _ in range(400):
        low = np.minimum(lock[edges[:, 0]], lock[edges[:, 1]]); before = lock.copy(); np.minimum.at(lock, edges[:, 0], low); np.minimum.at(lock, edges[:, 1], low)
        if (lock == before).all(): break
    ids, size = np.unique(lock[out3], return_counts=True); rank = {i: k for k, i in enumerate(ids[np.argsort(-size)])}
    print('MECHES', name, sorted(size)[::-1][:20])
    per = np.array([rank[lock[v[np.argmax(out3[v])]]] if out3[v].any() else -1 for v in vert], float); which = np.rint(positions(np.repeat(per[:, None, None], 3, 1).repeat(3, 2), uv)[..., 0]).astype(int)
    far = (np.linalg.norm(p - np.array(centre), axis=-1) > radius) & ~((p[..., 0] > .02) & (np.abs(p[..., 1]) < .06) & (p[..., 2] < .27))
    for k, tone in enumerate(tips):
        names.append(tone); paint = np.vstack([paint, hexa(tone)]); label[far & (label == hair) & (which >= 0) & (which % len(tips) == k)] = len(names) - 1
    K = len(names); tones = tones + [(None, t, None, .6) for t in tips]
if 'cheveux' in spec:
    big = np.isin(label, [names.index(n) for n in spec['cheveux']]); big = (soft(soft(big, 11) > .93, 11) > .02) & big; keep &= ~big
flat = np.zeros_like(c); w = np.zeros((SIZE, SIZE), np.float32); light = np.zeros((SIZE, SIZE), np.float32); lw = np.zeros((SIZE, SIZE), np.float32)
def edge(d, near):
    global flat, w; flat += paint[np.roll(label, d, (0, 1))] * near[..., None]; w += near
gather(p, valid, disc(1), edge); flat /= np.maximum(w, 1)[..., None]
def shade(d, near):
    global light, lw; same = near & (np.roll(label, d, (0, 1)) == label); light += np.roll(L[..., 0], d, (0, 1)) * same; lw += same
gather(p, valid, disc(6, 2), shade); light /= np.maximum(lw, 1)
soul = np.array([t[3] if len(t) > 3 else .22 for t in tones], np.float32)[label]
mid = np.array([np.median(light[valid & (label == i)]) if (valid & (label == i)).any() else 50 for i in range(K)], np.float32)[label]
gain = np.clip(1 + (light / np.maximum(mid, 8) - 1) * soul, .72, 1.25)
out = np.clip(flat * gain[..., None], 0, 1)
k = keep.astype(np.float32); k = soft(k, 8) if 'fondu' not in spec else spec['fondu'](p)
out = out * (1 - k[..., None]) + c * k[..., None]
# Débord : la couleur valide voisine remplit les coutures.
fill = valid.copy()
for _ in range(10):
    for d, a in ((1, 0), (-1, 0), (1, 1), (-1, 1)):
        q, f = np.roll(out, d, a), np.roll(fill, d, a); m = f & ~fill; out[m] = q[m]; fill |= m
print('PARTS', name, {t[1]: round(float((label[valid] == i).mean() * 100), 1) for i, t in enumerate(tones)})
im = bpy.data.images.new('t', SIZE, SIZE); im.pixels.foreach_set(np.dstack([out, np.ones((SIZE, SIZE))]).astype(np.float32).ravel())
im.filepath_raw = os.path.abspath(dst); im.file_format = 'JPEG'; bpy.context.scene.render.image_settings.quality = 95; im.save(); print('ECRIT', dst)
