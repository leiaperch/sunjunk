"""Point le plus bas de chaque mouvement, en cm. blender -b --factory-startup lezard/lezard.blend --python lezard/sol.py"""
import bpy, numpy as np
s = bpy.context.scene; marks = sorted(s.timeline_markers, key=lambda m: m.frame); objs = [o for o in s.objects if o.type == 'MESH']
for m, n in zip(marks, [k.frame - 10 for k in marks[1:]] + [s.frame_end - 10]):
    low = []
    for f in range(m.frame, n + 1, 3):
        s.frame_set(f); dg = bpy.context.evaluated_depsgraph_get(); best = (9, '')
        for o in objs:
            me = o.evaluated_get(dg).data; a = np.empty(len(me.vertices) * 3, 'f'); me.vertices.foreach_get('co', a); a = a.reshape(-1, 3); k = a[:, 2].argmin(); best = min(best, (float(a[k, 2]), f'{o.name} x{a[k,0]:.1f} y{a[k,1]:.1f}'))
        low.append((round(best[0] * 100), f - m.frame, best[1]))
    print('SOL', m.name, 'plus bas', min(low), 'plus haut', max(low)[:2])
