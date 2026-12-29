"""Filme la démo du lézard dans le décor de scene.py. Variable IMAGES=<début>-<fin>.
blender -b --factory-startup lezard/lezard.blend --python scene.py --python lezard/film.py -- <sortie> <largeur> <hauteur> <échantillons>"""
import bpy, math, os, sys
from mathutils import Vector
SEQ = [('sort', 1, 0), ('repos', 1, 0), ('marche', 2, 3.3), ('charge_prep', 1, 0), ('charge', 2, 17), ('assomme', 1, 0), ('sonne', 1, 0), ('balaye_prep', 1, 0), ('balaye', 1, 0), ('crache_prep', 1, 0), ('crache', 1, 0), ('aie', 1, 0), ('meurt', 1, 0)]
s = bpy.context.scene; marks = sorted(s.timeline_markers, key=lambda m: m.frame); end = {m.name: (marks[i+1].frame if i + 1 < len(marks) else s.frame_end) - 10 for i, m in enumerate(marks)}; start = {m.name: m.frame for m in marks}
plan, x = [], 0
for name, loops, speed in SEQ:
    n = end[name] - start[name]
    for _ in range(loops):
        for i in range(n): plan.append((start[name] + i, x, name)); x += speed / 30
plan += [(end['meurt'], x, 'fin')] * 12
rig, cam, root = (bpy.data.objects[n] for n in ('Squelette', 'cam', 'racine')); rig.parent = root
for o in list(s.objects):
    if o.name.startswith('Icosphere') and abs(o.location.y) < 3: bpy.data.objects.remove(o)
cam.data.angle = math.radians(36); d = Vector((math.cos(math.radians(-48)) * math.cos(.33), math.sin(math.radians(-48)) * math.cos(.33), math.sin(.33)))
a, z = (int(k) for k in os.environ.get('IMAGES', '0-9999').split('-')); follow = 0
print('TOTAL', len(plan))
for k, (f, x, name) in enumerate(plan):
    follow += (x - follow) * .22
    if not a <= k <= z: continue
    s.frame_set(f); root.location.x = x; t = Vector((follow - .2, 0, 1.35)); cam.location = t + d * 14.5; cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    s.render.filepath = f'{sys.argv[sys.argv.index("--") + 1]}/{k:04d}.png'; bpy.ops.render.render(write_still=True)
