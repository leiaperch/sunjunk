"""Gros plans d'articulations. -- <sortie> <os>:<azimut>:<élévation>:<distance>:<image>... ; l'image 0 est la pose de repos."""
import bpy, sys, math
from mathutils import Vector
out, *shots = sys.argv[sys.argv.index('--') + 1:]; s = bpy.context.scene; rig = bpy.data.objects['Squelette']
s.render.engine = 'BLENDER_EEVEE'; s.eevee.taa_render_samples = 8; s.render.resolution_x = s.render.resolution_y = 360; s.view_settings.view_transform = 'Standard'; s.render.threads_mode = 'FIXED'; s.render.threads = 3
s.world = bpy.data.worlds.new('w'); s.world.use_nodes = True; s.world.node_tree.nodes['Background'].inputs[0].default_value = (.75, .75, .8, 1)
sun = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); sun.data.energy = 2.5; sun.rotation_euler = (.5, .3, 0); s.collection.objects.link(sun)
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); s.collection.objects.link(cam); s.camera = cam; cam.data.angle = math.radians(35); cam.data.clip_start = .01
for i, q in enumerate(shots):
    bone, az, el, dist, f = q.split(':'); az, el, dist, f = math.radians(float(az)), math.radians(float(el)), float(dist), int(f)
    rig.data.pose_position = 'POSE' if f else 'REST'; s.frame_set(f or 1); t = rig.pose.bones[bone].tail if f else rig.data.bones[bone].tail_local
    d = Vector((math.cos(az) * math.cos(el), math.sin(az) * math.cos(el), math.sin(el))); cam.location = t + d * dist; cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    s.render.filepath = f'{out}-{i:02d}.png'; bpy.ops.render.render(write_still=True)
