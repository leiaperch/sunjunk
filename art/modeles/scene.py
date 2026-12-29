"""Filme un champion animé dans un bout de désert.
blender -b <champion.blend> --python scene.py -- <sortie> <largeur> <hauteur> <échantillons> <plan>:<début>-<fin>[/pas]...
Plans : trois, jeu, face, cote, dos. Le personnage avance vraiment pendant la course."""
import bpy, sys, math, os, time
import numpy as np
from mathutils import Vector
out, W, H, spp, *shots = sys.argv[sys.argv.index('--') + 1:]
os.makedirs(out, exist_ok=True)
s = bpy.context.scene; rig = bpy.data.objects['Squelette']; marks = {m.name: m.frame for m in s.timeline_markers}
def lin(h): return [((c / 255 + .055) / 1.055) ** 2.4 for c in bytes.fromhex(h)]
s.render.engine = 'BLENDER_EEVEE'; s.eevee.taa_render_samples = int(spp); s.render.resolution_x, s.render.resolution_y = int(W), int(H)
s.view_settings.view_transform = 'Standard'; s.render.threads_mode = 'FIXED'; s.render.threads = int(os.environ.get('FILS', 3))
s.world = bpy.data.worlds.new('w'); s.world.use_nodes = True; bg = s.world.node_tree.nodes['Background']; bg.inputs[0].default_value = (*lin('c9b4ff'), 1); bg.inputs[1].default_value = .8
sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); s.collection.objects.link(sun); sun.data.energy = 3.2; sun.data.color = (1, .93, .80); sun.data.angle = .05
sun.rotation_euler = Vector((-.55, .35, -1)).to_track_quat('-Z', 'Y').to_euler()
g = 90; xs = np.linspace(-30, 50, 321); ys = np.linspace(-20, 20, 121)
bpy.ops.mesh.primitive_plane_add(size=1); bpy.data.objects.remove(bpy.context.object)
v = [(x, y, .012 * math.sin(x * 7 + 1.4 * math.sin(y * .9)) - .012 + .0009 * max(0, abs(y) - 6) ** 3) for x in xs for y in ys]
f = [(i * 121 + j, (i + 1) * 121 + j, (i + 1) * 121 + j + 1, i * 121 + j + 1) for i in range(320) for j in range(120)]
me = bpy.data.meshes.new('sol'); me.from_pydata(v, [], f); me.polygons.foreach_set('use_smooth', [True] * len(f)); sol = bpy.data.objects.new('sol', me); s.collection.objects.link(sol)
m = bpy.data.materials.new('sable'); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = 1
wave = nt.nodes.new('ShaderNodeTexWave'); wave.inputs['Scale'].default_value = .16; wave.inputs['Distortion'].default_value = 3; geo = nt.nodes.new('ShaderNodeNewGeometry')
ramp = nt.nodes.new('ShaderNodeValToRGB'); ramp.color_ramp.elements[0].color = (*lin('ff9fb0'), 1); ramp.color_ramp.elements[1].color = (*lin('ffc79a'), 1)
nt.links.new(geo.outputs['Position'], wave.inputs['Vector']); nt.links.new(wave.outputs['Color'], ramp.inputs[0]); nt.links.new(ramp.outputs[0], b.inputs['Base Color']); me.materials.append(m)
rng = np.random.default_rng(4)
for i in range(46):
    x, y = rng.uniform(-8, 26), rng.choice([-1, 1]) * rng.uniform(1.6, 7); r = rng.uniform(.06, .22)
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=r, location=(x, y, r * .3)); o = bpy.context.object; o.scale = (1.2, .9, .6)
    k = bpy.data.materials.new('r'); k.use_nodes = True; k.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (*lin(['a76be0', '35c7c0', 'ff7f9c'][i % 3]), 1); o.data.materials.append(k)
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); s.collection.objects.link(cam); s.camera = cam
root = bpy.data.objects.new('racine', None); s.collection.objects.link(root)
for o in [o for o in bpy.data.objects if o.parent is None and (o == rig or o.name == 'Portière' or o.get('suit'))]: o.parent = root
VIEW = {'trois': (38, 9, 4.4, 38, 1.05), 'face': (4, 8, 4.4, 38, 1.05), 'cote': (-90, 7, 4.4, 38, 1.05), 'gauche': (75, 8, 4.4, 38, 1.05), 'dos': (165, 14, 4.4, 38, 1.05), 'jeu': (155, 50, 11, 26, .8), 'action': (-32, 10, 5.0, 38, 1.0), 'prise': (190, 20, 2.0, 34, 1.15), 'main': (-60, 5, 1.7, 34, 1.0), 'epaule': (150, 25, 2.4, 34, 1.5)}
t0 = time.time(); n = 0
for shot in shots:
    name, span = shot.split(':'); span, _, step = span.partition('/'); a, z = map(int, span.split('-'))
    az, el, dist, fov, hgt = VIEW[name]; az, el = math.radians(az), math.radians(el); cam.data.angle = math.radians(fov)
    d = Vector((math.cos(az) * math.cos(el), math.sin(az) * math.cos(el), math.sin(el)))
    for fr in range(a, z + 1, int(step or 1)):
        s.frame_set(fr); root.location.x = rig['avance']
        t = Vector((root.location.x, 0, hgt)); cam.location = t + d * dist; cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
        s.render.filepath = f'{out}/{name}-{fr:04d}.png'; bpy.ops.render.render(write_still=True); n += 1
print('IMAGES', n, 'secondes', round(time.time() - t0, 1))
