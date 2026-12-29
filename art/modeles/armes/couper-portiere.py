"""Garde la face avant (+X) de la portière générée et referme son dos à plat.
blender -b --factory-startup --python couper-portiere.py -- <source.glb> <sortie.glb> <x de coupe>"""
import bpy, bmesh, sys, os
src, dst, cut = sys.argv[sys.argv.index('--') + 1:]
cut = float(cut)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=os.path.abspath(src))
o = next(o for o in bpy.context.scene.objects if o.type == 'MESH')
o.data.transform(o.matrix_world); o.parent = None; o.matrix_world.identity()
bm = bmesh.new(); bm.from_mesh(o.data)
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
geom = bm.verts[:] + bm.edges[:] + bm.faces[:]
res = bmesh.ops.bisect_plane(bm, geom=geom, dist=1e-6, plane_co=(cut, 0, 0), plane_no=(1, 0, 0), clear_inner=True)
rim = [e for e in res['geom_cut'] if isinstance(e, bmesh.types.BMEdge) and e.is_boundary]
fill = bmesh.ops.triangle_fill(bm, edges=rim, use_beauty=True, normal=(-1, 0, 0))
caps = [f for f in fill['geom'] if isinstance(f, bmesh.types.BMFace)]
uv = bm.loops.layers.uv.active
low = min((v for f in caps for v in f.verts), key=lambda v: v.co.z)
flat = next(k[uv].uv.copy() for k in low.link_loops if k.face not in caps)
for f in caps:
    f.smooth = False
    for l in f.loops: l[uv].uv = flat
bm.verts.ensure_lookup_table(); seen = set(); parts = []
for v in bm.verts:
    if v in seen: continue
    stack, part = [v], []
    seen.add(v)
    while stack:
        a = stack.pop(); part.append(a)
        for e in a.link_edges:
            b = e.other_vert(a)
            if b not in seen: seen.add(b); stack.append(b)
    parts.append(part)
parts.sort(key=len, reverse=True); print('MORCEAUX', [len(p) for p in parts][:12])
bmesh.ops.delete(bm, geom=[v for p in parts[1:] for v in p], context='VERTS')
print('BORDS OUVERTS', sum(e.is_boundary for e in bm.edges), 'BOUCHONS', len(caps))
bm.to_mesh(o.data); bm.free(); print('TRI', len(o.data.loop_triangles) or len(o.data.polygons), 'DIM', [round(v, 3) for v in o.dimensions])
bpy.ops.export_scene.gltf(filepath=os.path.abspath(dst), export_format='GLB', export_tangents=False)
