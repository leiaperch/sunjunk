"""Corrige les textures de couleur des modèles générés, texel par texel, selon leur place sur le modèle.
blender -b --factory-startup --python couleurs.py -- <nom> <source.glb> <sortie.jpg>"""
import bpy, sys, os
import numpy as np
SIZE = 2048
LINE = 4

def load(src):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=os.path.abspath(src))
    o = next(o for o in bpy.context.scene.objects if o.type == 'MESH')
    m = o.data; m.calc_loop_triangles()
    co = np.empty(len(m.vertices) * 3); m.vertices.foreach_get('co', co); co = co.reshape(-1, 3)
    mw = np.array(o.matrix_world); co = co @ mw[:3, :3].T + mw[:3, 3]
    uv = np.empty(len(m.loops) * 2); m.uv_layers.active.data.foreach_get('uv', uv); uv = uv.reshape(-1, 2)
    tl = np.empty(len(m.loop_triangles) * 3, int); m.loop_triangles.foreach_get('loops', tl)
    tv = np.empty(len(m.loop_triangles) * 3, int); m.loop_triangles.foreach_get('vertices', tv)
    bsdf = next(n for n in o.active_material.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    img = bsdf.inputs['Base Color'].links[0].from_node
    while img.type != 'TEX_IMAGE': img = next(i for i in img.inputs if i.links).links[0].from_node
    img = img.image
    img.scale(SIZE, SIZE)
    px = np.empty(SIZE * SIZE * 4, np.float32); img.pixels.foreach_get(px)
    return co[tv.reshape(-1, 3)], uv[tl.reshape(-1, 3)] * SIZE, px.reshape(SIZE, SIZE, 4)[..., :3].copy()

def positions(tri, uv):
    """Position 3D de chaque texel, avec deux texels de débord pour les coutures."""
    out = np.full((SIZE, SIZE, 3), np.nan, np.float32)
    for p, t in zip(tri, uv):
        x0, y0 = np.floor(t.min(0) - 2).astype(int).clip(0, SIZE - 1); x1, y1 = np.ceil(t.max(0) + 2).astype(int).clip(0, SIZE - 1)
        (ax, ay), (bx, by), (cx, cy) = t
        det = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy)
        if abs(det) < 1e-9: continue
        X, Y = np.meshgrid(np.arange(x0, x1 + 1) + .5, np.arange(y0, y1 + 1) + .5)
        a = ((by - cy) * (X - cx) + (cx - bx) * (Y - cy)) / det; b = ((cy - ay) * (X - cx) + (ax - cx) * (Y - cy)) / det; c = 1 - a - b
        lo = np.minimum(np.minimum(a, b), c); pad = 2 / max(np.sqrt(abs(det)), 1)
        view = out[y0:y1 + 1, x0:x1 + 1]
        hit = (lo >= 0) | ((lo > -pad) & np.isnan(view[..., 0]))
        view[hit] = (a[..., None] * p[0] + b[..., None] * p[1] + c[..., None] * p[2])[hit]
    return np.nan_to_num(out, nan=9.)

def hsv(c):
    mx, mn = c.max(-1), c.min(-1); d = mx - mn + 1e-6; r, g, b = c[..., 0], c[..., 1], c[..., 2]
    h = np.where(mx == r, ((g - b) / d) % 6, np.where(mx == g, (b - r) / d + 2, (r - g) / d + 4)) * 60
    return h, d / (mx + 1e-6), mx

def rgb(h, s, v):
    k = lambda n: (n + h / 60) % 6
    f = lambda n: v - v * s * np.clip(np.minimum(k(n), 4 - k(n)), 0, 1)
    return np.stack([f(5), f(3), f(1)], -1)

def soft(m, r=2):
    m = m.astype(np.float32)
    for ax in (0, 1):
        m = sum(np.roll(m, i, ax) for i in range(-r, r + 1)) / (2 * r + 1)
    return m

def mix(c, new, m): return c * (1 - m[..., None]) + new * m[..., None]

def lines(c, keep):
    """Fermeture morphologique : efface les traits sombres plus fins que 2 × LINE texels."""
    v = c.max(-1); a = v
    for ax in (0, 1): a = np.max([np.roll(a, i, ax) for i in range(-LINE, LINE + 1)], 0)
    for ax in (0, 1): a = np.min([np.roll(a, i, ax) for i in range(-LINE, LINE + 1)], 0)
    gain = np.clip(a / np.maximum(v, .04), 1, 4)
    return c * (1 + (gain - 1) * (1 - keep) * .85)[..., None]

def smooth(x, a, b): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)

def magpie(c, p):
    h, s, v = hsv(c); x, y, z = p[..., 0], p[..., 1], p[..., 2]
    face = (x > .035) & (np.abs(y) < .062) & (z > .245) & (z < .37)
    c = lines(c, soft(face | (z > .24)))
    hair = soft((v < .42) & (s < .45) & (z > .225) & (z < 5) & ~face)
    d = np.sqrt((x * 1.1) ** 2 + y ** 2 + (z - .345) ** 2); turn = np.degrees(np.arctan2(y, x))
    lum = np.clip(v / .3, .25, 1.6)
    c = mix(c, rgb(np.full_like(v, 236.), .55, .30 * lum), hair)
    tip = smooth(d, .095, .15)
    c = mix(c, rgb(np.full_like(v, 192.), .85, np.clip(.62 * lum + .22, 0, 1)), hair * tip)
    band = lambda a, w: smooth(w - np.abs((turn - a + 180) % 360 - 180), 0, 3)
    streak = np.maximum.reduce([band(32, 10), band(-62, 9), band(140, 10)])
    return mix(c, rgb(np.full_like(v, 47.), .82, np.clip(.68 * lum + .22, 0, 1)), hair * streak)

def drip(c, p):
    h, s, v = hsv(c); x, y, z = p[..., 0], p[..., 1], p[..., 2]
    face = (z > .28)
    c = lines(c, soft(face)); h, s, v = hsv(c)
    dark = (v < .48) & ~((s > .62) & (v > .33))
    lum = np.clip(v / .27, .35, 1.7)
    glove = soft((np.abs(y) > .2) & (z < .16) & (z > -.2) & dark)
    shoe = soft((z < -.375) & dark & (np.abs(y) < .2))
    top = soft((np.abs(y) < .16) & (z > .02) & (z < .3) & dark & (s < .6))
    c = mix(c, rgb(np.full_like(v, 162.), .68, np.clip(.60 * lum + .06, 0, 1)), glove)
    c = mix(c, rgb(np.full_like(v, 46.), .82, np.clip(.68 * lum + .10, 0, 1)), shoe)
    return mix(c, rgb(np.full_like(v, 252.), .56, np.clip(.36 * lum, 0, 1)), top)

def lezard(c, p):
    h, s, v = hsv(c); x, y, z = p[..., 0], p[..., 1], p[..., 2]
    machine = (z > .03) & (x < .21) & (x > -.12) & ((h > 130) | (h < 45) | (s < .3))
    warm = soft(machine & ((h < 45) | (h > 300)) & (s > .12))
    grey = soft(machine & (s <= .2))
    olive = soft(~machine & (h > 38) & (h < 88) & (v < .5) & (s > .2), 4)
    c = mix(c, rgb(np.full_like(v, 330.), .72, np.clip(v * 1.7 + .18, 0, 1)), warm)
    c = mix(c, rgb(np.full_like(v, 262.), .38, np.clip(v * 1.15 + .08, 0, 1)), grey * (1 - warm))
    return mix(c, rgb(np.full_like(v, 128.), .72, np.clip(v * 1.45 + .06, 0, 1)), olive)

def lance(c, p):
    h, s, v = hsv(c)
    c = lines(c, np.zeros_like(v)); h, s, v = hsv(c); x, y, z = p[..., 0], p[..., 1], p[..., 2]
    pouch = soft((np.abs(y) < .085) & (z > .15) & (z < .32) & ~((h > 325) & (s > .3)))
    c = mix(c, rgb(np.full_like(v, 268.), .62, np.clip(v * 1.1 + .22, 0, 1)), pouch)
    bare = soft((s < .24) & (z < 5)) * (1 - pouch)
    return mix(c, rgb(np.full_like(v, 256.), .34, np.clip(v * 1.1 + .06, 0, 1)), bare * .85)

def roz(c, p):
    x, y, z = p[..., 0], p[..., 1], p[..., 2]
    head = soft((z > .2) & (z < 5)); c = lines(c, head)
    h, s, v = hsv(c)
    face = soft((x > .07) & (np.abs(y) < .06) & (z < .36), 6)
    hair = soft((z > .2) & (z < 5) & (v < .45) & (s < .62))
    c = mix(c, rgb(np.full_like(v, 14.), .6, np.clip(v * (1.75 - .5 * face) + .05 * (1 - face), 0, 1)), hair)
    skin = soft((h < 32) & (s > .22) & (s < .62) & (v > .35)) * (1 - hair)
    return mix(c, np.clip(c * np.array([1.08, 1.02, .97]) + .015, 0, 1), skin)

name, src, dst = sys.argv[sys.argv.index('--') + 1:]
tri, uv, c = load(src); p = positions(tri, uv)
print('BORNES', name, tri.reshape(-1, 3).min(0).round(3), tri.reshape(-1, 3).max(0).round(3))
c = np.clip(globals()[name](c, p), 0, 1)
im = bpy.data.images.new('t', SIZE, SIZE); im.pixels.foreach_set(np.dstack([c, np.ones((SIZE, SIZE))]).astype(np.float32).ravel())
im.filepath_raw = os.path.abspath(dst); im.file_format = 'JPEG'; bpy.context.scene.render.image_settings.quality = 93; im.save()
print('ECRIT', dst)
