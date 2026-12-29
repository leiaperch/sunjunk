"""Mesure l'appui des pieds : hauteur minimale de chaque semelle et glissement pendant le contact.
blender -b <champion.blend> --python pieds.py -- <Nom> <vitesse> <images repos> <images course> <images coup>"""
import bpy, sys, numpy as np
hero, speed, idle, run, hit = sys.argv[sys.argv.index('--') + 1:]; speed = float(speed); idle, run, hit = int(idle), int(run), int(hit)
s = bpy.context.scene; mk = {m.name: m.frame for m in s.timeline_markers}; body = bpy.data.objects[hero]
ids = {side: [v.index for v in body.data.vertices if sum(g.weight for g in v.groups if body.vertex_groups[g.group].name in (f'foot.{side}', f'toe.{side}')) > .9] for side in 'LR'}
def read(f, run):
    s.frame_set(f); e = body.evaluated_get(bpy.context.evaluated_depsgraph_get()); me = e.to_mesh(); r = {}
    for k, i in ids.items():
        p = np.array([me.vertices[j].co for j in i]); p[:, 0] += speed * (f - mk['course']) / 30 if run else 0; r[k] = p
    e.to_mesh_clear(); return r
for name, a, b in (('repos', mk['repos'], mk['repos'] + idle), ('course', mk['course'], mk['course'] + run), ('coup', mk['coup'], mk['coup'] + hit)):
    prev = None; low, slide = [], []
    for f in range(a, b + 1):
        now = read(f, name == 'course'); low.append([now[k][:, 2].min() * 100 for k in 'LR'])
        if prev:
            for k in 'LR':
                on = (now[k][:, 2] < .012) & (prev[k][:, 2] < .012)
                if on.sum() > 3: slide.append((round(float(np.median(np.linalg.norm((now[k] - prev[k])[on][:, :2], axis=1))) * 100, 1), f, k))
        prev = now
    print('PIEDS', name, 'point bas (cm) min', np.min(low, 0).round(1), 'max', np.max(low, 0).round(1), 'pires glissements par image', sorted(slide)[-4:], 'appuis', len(slide))
