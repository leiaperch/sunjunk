"""Hauteur minimale de chaque arme au-dessus du sol, par mouvement. blender -b <champion.blend> --python armes-au-sol.py -- <objet>..."""
import bpy, sys, numpy as np
s = bpy.context.scene; mk = sorted((m.frame, m.name) for m in s.timeline_markers)
for n in sys.argv[sys.argv.index('--') + 1:]:
    o = bpy.data.objects[n]; v = np.array([(*x.co, 1) for x in o.data.vertices])[::7]
    for (a, name), (b, _) in zip(mk, mk[1:]):
        low = []
        for f in range(a, b - 9): s.frame_set(f); low.append(((v @ np.array(o.matrix_world).T)[:, 2].min(), f - a))
        print('ARME', n, name, 'plus bas (cm)', round(min(low)[0] * 100, 1), 'image', min(low)[1])
