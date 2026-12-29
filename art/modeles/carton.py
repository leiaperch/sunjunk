"""Plaques de carton découpées, peintes au pinceau et cintrées. Chaque plaque a sa place dans une seule texture."""
import bpy, math, os
import numpy as np
from mathutils import Vector, geometry
from mathutils.bvhtree import BVHTree
SIDE, GAP = 1024, 4
KRAFT, KRAFT_DARK = 'ecc894', 'c99a63'

def rgb(h): return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], float) / 255
def vec(*a): return np.array(a, float)
def unit(v): return v / max(np.linalg.norm(v), 1e-9)
def noise(x, y, seed=0):
    """Bruit de valeur lissé, entre 0 et 1."""
    xi, yi = np.floor(x).astype(int), np.floor(y).astype(int); fx, fy = x - xi, y - yi; fx, fy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
    def h(a, b): n = np.sin(a * 127.1 + b * 311.7 + seed * 74.7) * 43758.5453; return n - np.floor(n)
    return (h(xi, yi) * (1 - fx) + h(xi + 1, yi) * fx) * (1 - fy) + (h(xi, yi + 1) * (1 - fx) + h(xi + 1, yi + 1) * fx) * fy
def edge_distance(P, poly):
    """Distance au bord, positive à l'intérieur du contour."""
    a, b = poly, np.roll(poly, -1, 0); d = np.full(len(P), 1e9); inside = np.zeros(len(P), bool)
    for (ax, ay), (bx, by) in zip(a, b):
        ex, ey = bx - ax, by - ay; t = np.clip(((P[:, 0] - ax) * ex + (P[:, 1] - ay) * ey) / max(ex * ex + ey * ey, 1e-12), 0, 1)
        d = np.minimum(d, np.hypot(P[:, 0] - ax - t * ex, P[:, 1] - ay - t * ey))
        if ay != by: inside ^= ((ay > P[:, 1]) != (by > P[:, 1])) & (P[:, 0] < (bx - ax) * (P[:, 1] - ay) / (by - ay) + ax)
    return np.where(inside, d, -d)
def cut(points, seed, wobble=.004, step=.03):
    """Contour repris à la main : segments redécoupés et légèrement tremblés."""
    rng = np.random.default_rng(seed); out = []
    pts = np.array(points, float)
    for a, b in zip(pts, np.roll(pts, -1, 0)):
        n = max(1, round(np.linalg.norm(b - a) / step))
        for i in range(n): out.append(a + (b - a) * i / n + rng.uniform(-wobble, wobble, 2))
    return np.array(out)

class Costume:
    under, edge, side = KRAFT, KRAFT_DARK, SIDE
    def __init__(self, body, seed=1):
        self.verts, self.faces, self.uvs, self.weights, self.sheets, self.seed = [], [], [], [], [], seed
        self.V = np.array([body.matrix_world @ v.co for v in body.data.vertices]); self.tree = BVHTree.FromPolygons([Vector(v) for v in self.V], [p.vertices[:] for p in body.data.polygons])
        names = {g.index: g.name for g in body.vertex_groups}; self.skin = [{names[g.group]: g.weight for g in v.groups} for v in body.data.vertices]
        self.flats = {}; self.polys = [tuple(p.vertices) for p in body.data.polygons]
    def hit(self, origin, way, reach=2.):
        """Surface la plus éloignée du corps dans une direction : point et normale."""
        o, w = Vector(origin), Vector(unit(np.array(way, float))); best = None; at = o
        for _ in range(12):
            p, n, i, d = self.tree.ray_cast(at, w, reach)
            if p is None: break
            best = (np.array(p), np.array(n)); at = p + w * 1e-3
        return best
    def fit(self, centre, low, high, ease=.012, reference=.2):
        """Plaque portée près du corps : suit le tronc relevé, bras exclus. u est un arc sur le rayon de référence."""
        dom = [max(k, key=k.get) if k else '' for k in self.skin]; ok = [d in ('hips', 'spine', 'chest') or d.startswith('thigh') for d in dom]
        tree = BVHTree.FromPolygons([Vector(v) for v in self.V], [f for f in self.polys if all(ok[i] for i in f)]); zs = np.linspace(low, high, 26); nt = 64; R = np.full((len(zs), nt), np.nan)
        for i, z in enumerate(zs):
            for j in range(nt):
                a = 2 * math.pi * j / nt; w = Vector((math.cos(a), math.sin(a), 0)); at = Vector((centre, 0, z))
                for _ in range(12):
                    q, n, k, d = tree.ray_cast(at, w, .6)
                    if q is None: break
                    R[i, j] = math.hypot(q[0] - centre, q[1]); at = q + w * 1e-3
        row = np.nanmedian(R, 1); row = np.where(np.isnan(row), np.nanmedian(row), row); R = np.where(np.isnan(R), row[:, None], R); R = np.minimum(R, row[:, None] * 1.45)
        for _ in range(3): R = np.maximum(R, (np.roll(R, 1, 1) + np.roll(R, -1, 1)) / 2)
        for _ in range(4): R = (np.roll(R, 1, 1) + 2 * R + np.roll(R, -1, 1)) / 4; e = np.pad(R, ((1, 1), (0, 0)), 'edge'); R = (e[:-2] + 2 * R + e[2:]) / 4
        def radius(a, z):
            y = min(len(zs) - 1.001, max(0, (z - low) / (high - low) * (len(zs) - 1))); x = (a / (2 * math.pi) * nt) % nt; i, j = int(y), int(x) % nt; fy, fx = y - i, x - int(x); k = (j + 1) % nt
            return (R[i, j] * (1 - fx) + R[i, k] * fx) * (1 - fy) + (R[i + 1, j] * (1 - fx) + R[i + 1, k] * fx) * fy
        def at(turn, lift=0.):
            def bend(u, v, h): a = turn + u / reference; d = vec(math.cos(a), math.sin(a), 0); return vec(centre, 0, v) + d * (radius(a, v) + ease + lift + h)
            return bend
        return at
    def near(self, p):
        i = int(np.argmin(((self.V - p) ** 2).sum(1))); return self.skin[i]
    def flat(self, colour):
        """Petite pastille de couleur unie dans la texture."""
        return self.flats.setdefault(colour, len(self.flats))
    def _add(self, P, F, uv, w):
        o = len(self.verts); self.verts += [tuple(p) for p in P]; self.faces += [tuple(o + i for i in f) for f in F]; self.uvs += uv
        self.weights += [w(np.array(p)) if callable(w) else w for p in P]
    def sheet(self, outline, bend, colour, bones, thick=.008, step=.06, margin=.008, stroke=90, second=None, bare=.12, back=True, both=False, print_=None):
        """outline : contour (u, v) en mètres ; bend(u, v, h) : place dans l'espace, h le long de l'épaisseur."""
        outline = np.array(outline, float); n = len(outline); lo, hi = outline.min(0), outline.max(0)
        gx, gy = [np.arange(a + step / 2, b, step) for a, b in zip(lo, hi)]; grid = np.array([(x, y) for x in gx for y in gy]).reshape(-1, 2)
        if len(grid): grid = grid[edge_distance(grid, outline) > step * .4]
        pts = [Vector(p) for p in outline] + [Vector(p) for p in grid]
        out = geometry.delaunay_2d_cdt(pts, [(i, (i + 1) % n) for i in range(n)], [], 1, 1e-6); Q = np.array([tuple(p) for p in out[0]]); F = [tuple(f) for f in out[2]]
        area = lambda f: (Q[f[1]][0] - Q[f[0]][0]) * (Q[f[2]][1] - Q[f[0]][1]) - (Q[f[1]][1] - Q[f[0]][1]) * (Q[f[2]][0] - Q[f[0]][0])
        F = [f if area(f) > 0 else f[::-1] for f in F]; k = len(self.sheets); self.sheets.append(dict(outline=outline, colour=colour, second=second, margin=margin, stroke=stroke, bare=bare, print=print_, seed=self.seed * 31 + k))
        top = [bend(u, v, thick / 2) for u, v in Q]; under = [bend(u, v, -thick / 2) for u, v in Q]
        # Sens des faces : la peinture regarde du côté des h positifs.
        f = F[len(F) // 2]; a, b, c = (np.array(top[i]) for i in f); flip = np.dot(np.cross(b - a, c - a), a - np.array(under[f[0]])) < 0
        if flip: F = [f[::-1] for f in F]
        self._add(top, F, [('s', k, u, v) for u, v in Q], bones)
        if back: self._add(under, [f[::-1] for f in F], [('s', k, u, v) for u, v in Q] if both else [('f', self.flat(self.under), 0, 0)] * len(Q), bones)
        count = {}
        for f in F:
            for a, b in zip(f, f[1:] + f[:1]): count[(a, b)] = 1
        rim = [(a, b) for a, b in count if (b, a) not in count]; P, E, U = [], [], []
        for a, b in rim:
            o = len(P); P += [top[a], under[a], under[b], top[b]]; E.append((o, o + 1, o + 2, o + 3)); U += [('f', self.flat(self.edge), 0, 0)] * 4
        self._add(P, E, U, bones)
    def tube(self, points, radius, colour, bones, sides=7):
        points = [np.array(p, float) for p in points]; P, F = [], []; side = None
        for i, p in enumerate(points):
            d = unit(points[min(i + 1, len(points) - 1)] - points[max(i - 1, 0)]); side = unit(np.cross(d, vec(0, 0, 1) if side is None and abs(d[2]) < .9 else vec(1, 0, 0) if side is None else np.cross(side, d))); up = np.cross(side, d)
            r = radius(i / (len(points) - 1)) if callable(radius) else radius
            P += [p + r * (math.cos(a) * side + math.sin(a) * up) for a in np.linspace(0, 2 * math.pi, sides, endpoint=False)]
        for i in range(len(points) - 1):
            for j in range(sides): a, b = i * sides + j, i * sides + (j + 1) % sides; F.append((a, b, b + sides, a + sides))
        F += [tuple(range(sides))[::-1], tuple(range(len(P) - sides, len(P)))]
        a, b, c = P[0], P[1], P[sides]
        if np.dot(np.cross(b - a, c - a), a - points[0]) < 0: F = [f[::-1] for f in F]
        self._add(P, F, [('f', self.flat(colour), 0, 0)] * len(P), bones)
    def spike(self, at, out, up, size, colour, shade, bones):
        """Triangle de carton plié en deux, collé par la base."""
        side = unit(np.cross(up, out)); up = np.cross(out, side); tip = at + out * size * 1.25; base = [at + side * size * .55 - up * size * .35, at + up * size * .5, at - side * size * .55 - up * size * .35]
        for i in range(3):
            a, b = base[i], base[(i + 1) % 3]; n = np.cross(b - a, tip - a); f = (0, 1, 2) if np.dot(n, (a + b) / 2 - (at + out * size * .3)) > 0 else (0, 2, 1)
            self._add([a, b, tip], [f], [('f', self.flat(colour if i != 1 else shade), 0, 0)] * 3, bones)

    def paint(self, path):
        """Range les plaques dans la texture à la plus grande échelle possible, puis les peint."""
        SIDE = self.side; cell = 12; strip = cell + GAP; density = 1400
        while True:
            size = [np.ceil((s['outline'].max(0) - s['outline'].min(0)) * density).astype(int) + GAP * 2 for s in self.sheets]; order = sorted(range(len(size)), key=lambda i: -size[i][1]); x, y, row, spots, ok = 0, strip, 0, {}, True
            for i in order:
                w, h = size[i]
                if x + w > SIDE: x, y, row = 0, y + row, 0
                if w > SIDE or y + h > SIDE: ok = False; break
                spots[i] = (x, y); x += w; row = max(row, h)
            if ok: break
            density *= .97
        img = np.ones((SIDE, SIDE, 3)) * rgb(KRAFT)
        for c, i in self.flats.items(): img[0:cell, i * strip:i * strip + cell + GAP] = rgb(c)
        for i, s in enumerate(self.sheets):
            (x, y), (w, h) = spots[i], size[i]; lo = s['outline'].min(0); U, V = np.meshgrid((np.arange(w) + .5 - GAP) / density + lo[0], (np.arange(h) + .5 - GAP) / density + lo[1]); P = np.stack([U.ravel(), V.ravel()], 1)
            d = edge_distance(P, s['outline']).reshape(h, w); a = math.radians(s['stroke']); along, across = U * math.cos(a) + V * math.sin(a), -U * math.sin(a) + V * math.cos(a); k = s['seed']
            if s['print']: img[y:y + h, x:x + w] = self.weave(s, U, V, d, density); s['at'] = (x + GAP - lo[0] * density, y + GAP - lo[1] * density); continue
            wave = across + .012 * noise(along * 7, across * 5, k); fine = noise(along * 9, wave * 260, k); wide = noise(along * 5, wave * 42, k + 3)
            main, second = rgb(s['colour']), rgb(s['second'] or s['colour']); tone = np.clip(wide * 1.5 - .25, 0, 1)[..., None]; coat = main * (1 - tone) + (second if s['second'] else np.clip(main * 1.16, 0, 1)) * tone; coat = coat * (.93 + .12 * fine[..., None])
            wood = rgb(KRAFT) * (.97 + .05 * noise(U * 330, V * 4, k))[..., None]
            lack = d - s['margin'] * (.35 + 1.3 * noise(U * 34, V * 34, k + 5)); dry = (noise(along * 4, wave * 120, k + 9) > 1 - s['bare'] * .5) & (noise(along * 6, across * 16, k + 11) > .62)
            m = np.clip(lack * density / 1.4 + .5, 0, 1); m = np.where(dry, m * .25, m)[..., None]; img[y:y + h, x:x + w] = wood * (1 - m) + np.clip(coat, 0, 1) * m
            s['at'] = (x + GAP - lo[0] * density, y + GAP - lo[1] * density)
        flat = lambda i: ((i * strip + cell / 2) / SIDE, cell / 2 / SIDE)
        self.uv = [((self.sheets[q[1]]['at'][0] + q[2] * density) / SIDE, (self.sheets[q[1]]['at'][1] + q[3] * density) / SIDE) if q[0] == 's' else flat(q[1]) for q in self.uvs]
        im = bpy.data.images.new(os.path.basename(path), SIDE, SIDE); px = np.ones((SIDE, SIDE, 4), np.float32); px[..., :3] = img; im.pixels.foreach_set(px.ravel()); im.filepath_raw = path; im.file_format = 'PNG'; im.save(); im.pack()
        print('TEXTURE', len(self.sheets), 'plaques', round(density), 'px/m'); return im

    def build(self, name, rig, path):
        im = self.paint(path); me = bpy.data.meshes.new(name); me.from_pydata(self.verts, [], self.faces); me.polygons.foreach_set('use_smooth', [True] * len(me.polygons)); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
        layer = me.uv_layers.new(name='UVMap')
        for l in me.loops: layer.data[l.index].uv = self.uv[l.vertex_index]
        m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = .9; t = nt.nodes.new('ShaderNodeTexImage'); t.image = im; nt.links.new(t.outputs[0], b.inputs['Base Color']); me.materials.append(m)
        for i, w in enumerate(self.weights):
            total = sum(w.values())
            for bone, x in w.items():
                if x > 1e-3: (o.vertex_groups.get(bone) or o.vertex_groups.new(name=bone)).add([i], x / total, 'REPLACE')
        o.parent = rig; o.modifiers.new('os', 'ARMATURE').object = rig; me.validate(); print('COSTUME', name, len(me.vertices), 'sommets', sum(len(p.vertices) - 2 for p in me.polygons), 'triangles'); return o
