"""Efface les yeux peints des champions : le jeu dessine les siens par-dessus (Shaders/Paint.shader, Scripts/Game/Face.cs).
usage : visages.py <relevés de FaceBoard> <textures d'origine> <dossier Models>. Coordonnées : pixels de la planche de FaceBoard (0,4 mm)."""
import sys, os, numpy as np, cv2
EYES = {'Roz': ((365, 615), (612, 615)), 'Magpie': ((370, 603), (610, 603)), 'Carom': ((388, 560), (612, 552)), 'Drip': ((385, 513), (610, 510)),
        'Bumper': ((382, 487), (608, 486)), 'Lido': ((385, 425), (602, 423)), 'Glare': ((388, 492), (615, 487)), 'Mizzle': ((390, 530), (607, 528))}
WIDE = {'Roz': (66, 40), 'Magpie': (92, 44), 'Carom': (88, 38), 'Drip': (62, 34), 'Bumper': (62, 34), 'Lido': (60, 32), 'Glare': (62, 34), 'Mizzle': (72, 48)}
PX = .0004
def face(p): return -(p[0] - 500) * PX, .12 + (500 - p[1]) * PX

def atlas(tri, uv, size, near):
    """Position du visage portée par chaque point de texture, pour les triangles retenus."""
    pos = np.full((size, size, 3), np.nan, np.float32)
    for t in np.nonzero(near)[0]:
        a = np.stack([uv[t][:, 0] * size - .5, (1 - uv[t][:, 1]) * size - .5], 1); lo = np.floor(a.min(0)).astype(int) - 1; hi = np.ceil(a.max(0)).astype(int) + 2
        x, y = np.meshgrid(np.arange(max(lo[0], 0), min(hi[0], size)), np.arange(max(lo[1], 0), min(hi[1], size)))
        m = np.array([a[1] - a[0], a[2] - a[0]]).T; det = np.linalg.det(m)
        if abs(det) < 1e-9 or x.size == 0: continue
        w = np.linalg.inv(m) @ np.stack([x.ravel() - a[0, 0], y.ravel() - a[0, 1]]); k = np.stack([1 - w.sum(0), w[0], w[1]], 1); edge = 1.5 / max(1, np.sqrt(abs(det)))
        ok = (k > -edge).all(1); pos[y.ravel()[ok], x.ravel()[ok]] = k[ok] @ tri[t]
    return pos

def clean(name, dump, source, out):
    d = np.loadtxt(f'{dump}/{name}.txt', dtype=np.float32).reshape(-1, 3, 5); uv, tri = d[:, :, :2], d[:, :, 2:]; mid = tri.mean(1)
    skin = cv2.imread(f'{source}/{name}-corps.jpg').astype(np.float32); bump = cv2.imread(f'{source}/{name}-relief.jpg').astype(np.float32)
    said = []
    for side, eye in enumerate(EYES[name]):
        out_way = -1 if side == 0 else 1; a, b = WIDE[name]; cx, cy = face((eye[0] + out_way * a * .12, eye[1])); ex, ey = face(eye)
        close = np.hypot(mid[:, 0] - ex, mid[:, 1] - ey) < .009; z = mid[close, 2]; front = z[z > z.max() - .03]; depth = float(np.median(front)); said.append((round(ex, 4), round(ey, 4), round(depth, 4), int(close.sum())))
        rho = np.hypot((tri[:, :, 0] - cx) / (a * PX), (tri[:, :, 1] - cy) / (b * PX)).min(1); near = (rho < 1.8) & (abs(mid[:, 2] - depth) < .045)
        for image, flat in ((skin, None), (bump, np.array([255, 128, 128], np.float32))):
            pos = atlas(tri, uv, image.shape[0], near); have = ~np.isnan(pos[..., 0]); x, y = (pos[..., 0] - cx) / (a * PX), (pos[..., 1] - cy) / (b * PX); r = np.where(have, np.hypot(x, y), 9)
            k = np.clip((1.12 - r) / .2, 0, 1)[..., None]; k = k * k * (3 - 2 * k); inside = r < 1.12
            if flat is not None: image[:] = image * (1 - k) + flat * k; continue
            ring = (r > 1.02) & (r < 1.45) & (y < .55); c = image[ring]; base = lambda u, v: np.stack([np.ones_like(u), u, v, u * v, u * u, v * v][:5], 1); A = base(x[ring], y[ring]); w = np.ones(len(c))
            for _ in range(8):
                q = np.linalg.lstsq(A * w[:, None], c * w[:, None], rcond=None)[0]; miss = (A @ q - c).max(1); w = np.exp(-np.clip(miss, 0, None) ** 2 / 260)
            fill = np.clip(base(np.clip(x[inside], -1.1, 1.1), np.clip(y[inside], -1.1, .6)) @ q, 0, 255); kk = k[inside]; image[inside] = image[inside] * (1 - kk) + fill * kk
    cv2.imwrite(f'{out}/{name}/{name}-corps.jpg', skin.clip(0, 255).astype(np.uint8), [1, 95]); cv2.imwrite(f'{out}/{name}/{name}-relief.jpg', bump.clip(0, 255).astype(np.uint8), [1, 92])
    print(name, said, flush=True)

if __name__ == '__main__':
    dump, source, out = sys.argv[1:4]; clean(sys.argv[4], dump, source, out)
