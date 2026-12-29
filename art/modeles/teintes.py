"""Décale les teintes d'un modèle vers sa palette en gardant plis, coutures et dégradés de la texture source.
blender -b --factory-startup --python teintes.py -- <nom> <source.glb> <sortie.jpg>
Palettes : aplats_palettes.py. Chaque texel reçoit un poids par ton, lissé sur la surface sans franchir les bords du dessin."""
import bpy, sys, os
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
name, src, dst = sys.argv[sys.argv.index('--') + 1:][:3]
sys.argv = sys.argv[:sys.argv.index('--') + 1] + ['', '', '']
exec(open(os.path.join(HERE, 'couleurs.py'), encoding='utf8').read().split('\nname, src, dst')[0])
import aplats_palettes as P
NEAR, LIGHT = .02, .5
SIGMA, EDGE = 7., 5.
DETAIL, HUE = .85, .22
FACE, PRIOR, SKIN_LIGHT = .6, 260., -5

M = np.array([[.4124, .2126, .0193], [.3576, .7152, .1192], [.1805, .0722, .9505]]); W = np.array([.9505, 1, 1.089])
def lab(c):
    m = np.where(c > .04045, ((c + .055) / 1.055) ** 2.4, c / 12.92) @ M / W; f = np.where(m > .008856, np.cbrt(m), 7.787 * m + 16 / 116)
    return np.stack([116 * f[..., 1] - 16, 500 * (f[..., 0] - f[..., 1]), 200 * (f[..., 1] - f[..., 2])], -1).astype(np.float32)
def unlab(L):
    y = (L[..., 0] + 16) / 116; f = np.stack([y + L[..., 1] / 500, y, y - L[..., 2] / 200], -1); m = np.where(f > .2069, f ** 3, (f - 16 / 116) / 7.787) * W
    c = np.clip(m @ np.linalg.inv(M), 0, 1); return np.where(c > .0031308, 1.055 * c ** (1 / 2.4) - .055, c * 12.92).astype(np.float32)
hexa = lambda h: np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)], np.float32)
def aim(h): return lab(hexa(h)) + (np.array([SKIN_LIGHT, 0, 0], np.float32) if h == spec.get('peau') else 0)

tri, uv, c = load(src); p = positions(tri, uv); valid = p[..., 2] < 5
spec = P.HEROES[name]; L = lab(c); feat = L * np.array([LIGHT, 1, 1], np.float32)
tones = spec['tons']; names = list(dict.fromkeys(t[1] for t in tones)); cost = np.full((len(names), SIZE, SIZE), 1e5, np.float32)
for t in tones:
    q = ((feat - lab(hexa(t[0])) * np.array([LIGHT, 1, 1], np.float32)) ** 2).sum(-1)
    if t[2]: q = q + 5e3 * (1 - soft(t[2](p), 3))
    if len(t) > 4: q = q + PRIOR * (1 - soft(t[4](p), 4))
    k = names.index(t[1]); cost[k] = np.minimum(cost[k], q)
w = np.exp(-(cost - cost.min(0)) / (2 * SIGMA ** 2)) * valid; w /= np.maximum(w.sum(0), 1e-6)
for step in (1, 2, 4, 8, 3, 1):
    total = w * 1.; weight = valid.astype(np.float32)
    for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1)):
        d = (dy * step, dx * step); ok = valid & np.roll(valid, d, (0, 1)) & (np.abs(np.roll(p, d, (0, 1)) - p).sum(-1) < NEAR)
        s = ok * np.exp(-((np.roll(feat, d, (0, 1)) - feat) ** 2).sum(-1) / (2 * EDGE ** 2)); weight += s
        for k in range(len(names)): total[k] += np.roll(w[k], d, (0, 1)) * s
    w = total / np.maximum(weight, 1e-6)
w = w ** 3; w /= np.maximum(w.sum(0), 1e-9)

out = np.zeros_like(L); refs = []
for k, n in enumerate(names):
    core = valid & (w[k] > .8); ref = np.median(L[core], 0) if core.sum() > 200 else lab(hexa(n)); goal = aim(n); refs.append(ref)
    light = goal[0] + (L[..., 0] - ref[0]) * DETAIL; light = np.where(light > 88, 88 + (light - 88) * .4, light)
    shade = np.clip(light / max(goal[0], 1), .35, 1.12) ** .6
    out += w[k][..., None] * np.dstack([light, goal[1] * shade + (L[..., 1] - ref[1]) * HUE, goal[2] * shade + (L[..., 2] - ref[2]) * HUE])
    print('TON', name, n, f'{core[valid].mean() * 100:.1f} %', 'vu', ref.round())
keep = spec['garde'](p)
if keep.any():
    # Visage : dessin d'origine, simplement ramené vers la teinte de peau du corps.
    k = names.index(spec['peau']); goal, ref = aim(spec['peau']), np.median(L[keep & (L[..., 0] > 45) & (L[..., 2] > 5)], 0)
    flesh = np.exp(-(((L[..., 1:] - ref[1:]) ** 2).sum(-1)) / (2 * 22 ** 2)) * np.clip((L[..., 0] - 15) / 30, 0, 1)
    face = L + (goal - ref) * (flesh * FACE)[..., None]
    for n in spec.get('cheveux', ()): keep &= ~(soft(w[names.index(n)] > .6, 6) > .75)
    m = soft(soft(keep, 5), 5)[..., None]; out = out * (1 - m) + face * m
out = unlab(out); out[~valid] = 0
fill = valid.copy()
for _ in range(12):
    for d, a in ((1, 0), (-1, 0), (1, 1), (-1, 1)):
        q, f = np.roll(out, d, a), np.roll(fill, d, a); m = f & ~fill; out[m] = q[m]; fill |= m
im = bpy.data.images.new('t', SIZE, SIZE); im.pixels.foreach_set(np.dstack([out, np.ones((SIZE, SIZE))]).astype(np.float32).ravel())
im.filepath_raw = os.path.abspath(dst); im.file_format = 'JPEG'; bpy.context.scene.render.image_settings.quality = 95; im.save(); print('ECRIT', dst)
