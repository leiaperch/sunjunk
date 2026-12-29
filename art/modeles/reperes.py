"""Vues à plat d'un modèle avec sa grille de coordonnées, pour relever les articulations.
blender -b --factory-startup --python reperes.py -- <sortie.png sans suffixe> <glb> <texture ou -> <demi-largeur face> <demi-largeur profil>"""
import bpy, sys, math
from mathutils import Vector
out, glb, tex, hw, hd = sys.argv[sys.argv.index('--') + 1:]; hw, hd = float(hw), float(hd)
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=glb); s = bpy.context.scene
o = next(o for o in s.objects if o.type == 'MESH')
if tex != '-':
    n = next(n for n in o.active_material.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].links[0].from_node
    while n.type != 'TEX_IMAGE': n = next(i for i in n.inputs if i.links).links[0].from_node
    n.image = bpy.data.images.load(tex)
s.render.engine = 'BLENDER_EEVEE'; s.eevee.taa_render_samples = 4; s.view_settings.view_transform = 'Standard'; s.render.threads_mode = 'FIXED'; s.render.threads = 2
s.world = bpy.data.worlds.new('w'); s.world.use_nodes = True; s.world.node_tree.nodes['Background'].inputs[0].default_value = (.8, .8, .85, 1)
c = [v.co for v in o.data.vertices]; mw = o.matrix_world; P = [mw @ v for v in c]
print('BOITE', [(round(min(p[i] for p in P), 3), round(max(p[i] for p in P), 3)) for i in range(3)])
def ink(name, rgb):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; e = nt.nodes.new('ShaderNodeEmission'); e.inputs[0].default_value = (*rgb, 1); nt.links.new(e.outputs[0], nt.nodes['Material Output'].inputs[0]); return m
thin, bold = ink('fin', (.0, .0, .0)), ink('gras', (.8, 0, .1))
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); s.collection.objects.link(cam); s.camera = cam; cam.data.type = 'ORTHO'
for view, half, to in (('face', hw, Vector((-1, 0, 0))), ('profil', hd, Vector((0, 1, 0)))):
    q = to.to_track_quat('-Z', 'Z' if False else 'Y'); cam.rotation_euler = q.to_euler(); right = q @ Vector((1, 0, 0)); front = -to * .8; made = []
    def line(a, b, w, m):
        cu = bpy.data.curves.new('l', 'CURVE'); cu.dimensions = '3D'; sp = cu.splines.new('POLY'); sp.points.add(1); sp.points[0].co = (*a, 1); sp.points[1].co = (*b, 1); cu.bevel_depth = w; cu.materials.append(m)
        ob = bpy.data.objects.new('l', cu); s.collection.objects.link(ob); made.append(ob)
    def label(p, txt):
        cu = bpy.data.curves.new('t', 'FONT'); cu.body = txt; cu.size = .017; cu.materials.append(bold); ob = bpy.data.objects.new('t', cu); ob.location = p; ob.rotation_euler = q.to_euler(); s.collection.objects.link(ob); made.append(ob)
    axis = 1 if view == 'face' else 0; k = right[axis]
    for i in range(-20, 21):
        h = i * .05
        if abs(h) <= .5: line(front - right * half + Vector((0, 0, h)), front + right * half + Vector((0, 0, h)), .0011 if i % 2 == 0 else .0004, thin); label(front - right * half + Vector((0, 0, h + .002)), f'{h:.2f}')
        if abs(h) <= half: line(front + right * h * k + Vector((0, 0, -.5)), front + right * h * k + Vector((0, 0, .5)), .0011 if i % 2 == 0 else .0004, thin); label(front + right * h * k + Vector((0, 0, -.512)), f'{h:.2f}')
    cam.location = -to * 3; H = 1100; s.render.resolution_y = H; s.render.resolution_x = int(H * 2 * half / 1.04); cam.data.ortho_scale = max(1.04, 2 * half)
    s.render.filepath = f'{out}-{view}.png'; bpy.ops.render.render(write_still=True)
    for ob in made: bpy.data.objects.remove(ob)
