"""Pose l'image de référence sur la face avant de la portière, dos et tranches en couleur unie.
blender -b --factory-startup --python peindre-portiere.py -- <portiere.glb> <image.png> <sortie.glb>"""
import bpy, sys, os
import numpy as np
src, ref, dst = map(os.path.abspath, sys.argv[sys.argv.index('--') + 1:])
SIZE, BACK = 1024, (.16, .10, .42)
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=src)
o = next(o for o in bpy.context.scene.objects if o.type == 'MESH'); o.data.transform(o.matrix_world); o.parent = None; o.matrix_world.identity()
im = bpy.data.images.load(ref); W, H = im.size; a = np.empty(W * H * 4, np.float32); im.pixels.foreach_get(a); a = a.reshape(H, W, 4)[..., :3]
# Contour de l'objet : saturé ou nettement plus sombre que le fond gris.
back = np.median(a[:, :8].reshape(-1, 3), 0); solid = (a.max(-1) - a.min(-1) > .16) | (np.abs(a - back).max(-1) > .33)
rows = np.flatnonzero(solid.mean(1) > .02); cols = np.flatnonzero(solid.mean(0) > .02); y0, y1, x0, x1 = rows[0], rows[-1], cols[0], cols[-1]
print('CADRE', (W, H), (x0, x1, y0, y1))
gx = np.linspace(x0, x1, SIZE).round().astype(int); gy = np.linspace(y0, y1, SIZE).round().astype(int); t, inside = a[gy][:, gx].copy(), solid[gy][:, gx]
# Couleurs plus franches, autour de la luminance.
grey = t.mean(-1, keepdims=True); t = np.clip((grey + (t - grey) * 1.3) * 1.08, 0, 1)
for _ in range(40):
    for d, ax in ((1, 0), (-1, 0), (1, 1), (-1, 1)):
        q, f = np.roll(t, d, ax), np.roll(inside, d, ax); m = f & ~inside; t[m] = q[m]; inside |= m
hole = np.argwhere(~inside); mid = np.array([SIZE * .74, SIZE * .5]); spot = hole[np.argmin(((hole - mid) ** 2).sum(-1))]; t[~inside] = BACK
P = np.array([v.co for v in o.data.vertices]); lo, hi = P.min(0), P.max(0); uv = o.data.uv_layers.active.data
print('BORNES', lo.round(3), hi.round(3))
for p in o.data.polygons:
    inset = .94 if abs(p.normal.x) < .45 else .996  # une tranche évite les pixels du contour
    for l in p.loop_indices:
        c = P[o.data.loops[l].vertex_index]
        uv[l].uv = ((spot[1] + .5) / SIZE, (spot[0] + .5) / SIZE) if p.normal.x < -.35 else tuple(((c[k] - lo[k]) / (hi[k] - lo[k]) - .5) * inset + .5 for k in (1, 2))
out = bpy.data.images.new('portiere-peinte', SIZE, SIZE); out.pixels.foreach_set(np.dstack([t, np.ones((SIZE, SIZE))]).astype(np.float32).ravel()); out.pack()
mat = bpy.data.materials.new('portiere'); mat.use_nodes = True; nt = mat.node_tree; b = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'); n = nt.nodes.new('ShaderNodeTexImage'); n.image = out; nt.links.new(n.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .6
o.data.materials.clear(); o.data.materials.append(mat)
bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.ops.export_scene.gltf(filepath=dst, use_selection=True)
out.filepath_raw = dst.replace('.glb', '.png'); out.file_format = 'PNG'; out.save(); print('ECRIT', dst)
