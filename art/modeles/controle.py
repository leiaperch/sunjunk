"""Rend chaque GLB sous plusieurs angles, cadré sur sa plus grande dimension.
blender -b --factory-startup --python controle.py -- <sortie> <px> <échantillons> <angles> <glb[@texture]...>
Un angle suivi de t cadre la tête d'un personnage."""
import bpy, sys, math, os
from mathutils import Vector
out, px, spp, angles, *files = sys.argv[sys.argv.index('--') + 1:]
for f in files:
    f, _, tex = f.partition('@')
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=os.path.abspath(f))
    s = bpy.context.scene
    if tex:
        nt = next(o for o in s.objects if o.type == 'MESH').active_material.node_tree
        n = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].links[0].from_node
        while n.type != 'TEX_IMAGE': n = next(i for i in n.inputs if i.links).links[0].from_node
        n.image = bpy.data.images.load(os.path.abspath(tex))
    pts = [o.matrix_world @ Vector(c) for o in s.objects if o.type == 'MESH' for c in o.bound_box]
    lo = Vector([min(p[i] for p in pts) for i in range(3)])
    hi = Vector([max(p[i] for p in pts) for i in range(3)])
    c, size = (lo + hi) / 2, max(hi - lo)
    print('BOITE', os.path.basename(f), [round(v, 3) for v in hi - lo])
    s.render.engine = 'CYCLES'; s.cycles.device = 'CPU'; s.cycles.samples = int(spp); s.cycles.use_denoising = True
    s.render.threads_mode = 'FIXED'; s.render.threads = 3
    s.render.resolution_x = s.render.resolution_y = int(px)
    s.view_settings.view_transform = 'Standard'
    s.world = bpy.data.worlds.new('w'); s.world.use_nodes = True
    bg = s.world.node_tree.nodes['Background']; bg.inputs[0].default_value = (.62, .6, .68, 1); bg.inputs[1].default_value = .75
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); s.collection.objects.link(cam); s.camera = cam
    cam.data.type = 'ORTHO'; cam.data.ortho_scale = size * 1.2
    sun = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); s.collection.objects.link(sun)
    sun.data.energy = 2.6; sun.data.angle = .2; sun.data.color = (1, .94, .84)
    for a in angles.split(','):
        head = a.endswith('t'); r, e = math.radians(float(a.rstrip('t'))), math.radians(10)
        cam.data.ortho_scale = size * (.42 if head else 1.2)
        d = Vector((math.cos(r) * math.cos(e), math.sin(r) * math.cos(e), math.sin(e)))
        cam.location = c + d * 4 * size + Vector((0, 0, .31 * size if head else 0)); cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
        l = Vector((math.cos(r + .7) * .8, math.sin(r + .7) * .8, 1)); sun.rotation_euler = (-l).to_track_quat('-Z', 'Y').to_euler()
        s.render.filepath = f"{os.path.abspath(out)}/{os.path.basename(f)[:-4]}-{a}.png"; bpy.ops.render.render(write_still=True)
