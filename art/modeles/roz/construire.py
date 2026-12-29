"""Assemble Roz : corps allégé, squelette, épaulettes, portière et ses mouvements. Écrit roz.blend.
blender -b --factory-startup --python roz/construire.py"""
import bpy, os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [HERE, os.path.dirname(HERE)]
import corps, roz, clips, articuler
from corps import *
FPS = 30
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.context.scene.render.fps = FPS
body = corps.load(os.path.join(HERE, 'source/roz.glb'), os.path.join(HERE, 'roz-couleur.jpg'), roz.SCALE, roz.FLOOR, roz.TRIS); body.name = 'Roz'
sk = corps.Skeleton(roz.MARKS, roz.SCALE, roz.FLOOR); sk.twist = .5; sk.build()
print('SOMMETS SANS POIDS', corps.bind(body, sk, roz.HAIR_FROM))
extra = roz.dress(body, sk)
d = roz.door(os.path.join(HERE, '../armes/portiere.glb')); d.rotation_mode = 'QUATERNION'
print('TRIANGLES', {o.name: sum(len(p.vertices) - 2 for p in o.data.polygons) for o in [body, d, *extra]})
start = 1; BLEND = 6
for name, (fn, length, loop) in clips.CLIPS.items(): articuler.plan(sk, name, fn, length, loop, FPS)
def pose(name, t):
    fn, length, loop = clips.CLIPS[name]; sk.now = (name, t); D, P = sk.solve(fn(sk, t % length if loop else min(t, length))); return D, P, sk.door
def key(f, posed, ahead=0):
    D, P, (R, O) = posed; sk.key(f, D, P); m = np.eye(4); m[:3, :3] = R; m[:3, 3] = O
    d.location, q, _ = Matrix(m).decompose(); d.rotation_quaternion = -q if d.rotation_quaternion.dot(q) < 0 else q
    d.keyframe_insert('location', frame=f); d.keyframe_insert('rotation_quaternion', frame=f)
    sk.obj['avance'] = float(ahead); sk.obj.keyframe_insert('["avance"]', frame=f)
for name, (fn, length, loop) in clips.CLIPS.items():
    n = round(length * FPS); sk.miss.clear()
    for i in range(n + 1): key(start + i, pose(name, i / FPS), clips.RUN_SPEED * i / FPS if name == 'course' else 0)
    print('CLIP', name, 'images', start, start + n, 'hors de portée (cm)', {k: round(float(v) * 100, 1) for k, v in sk.miss.items() if v > .005})
    bpy.context.scene.timeline_markers.new(name, frame=start); start += n + 10
# Démonstration : les mouvements enchaînés avec un fondu court, comme dans le jeu.
bpy.context.scene.timeline_markers.new('demo', frame=start); ahead = 0; before = None
for name, frames in (('repos', 18), ('course', 64), ('coup', 26), ('coup', 26), ('repos', 20)):
    for i in range(frames):
        now = pose(name, i / FPS); u = min(1, (i + 1) / BLEND) if before else 1; u = u * u * (3 - 2 * u)
        if u < 1: now = corps.mix(pose(before[0], before[1] + i / FPS), now, u)
        v = clips.RUN_SPEED * (u if name == 'course' else (1 - u if before and before[0] == 'course' else 0)); ahead += v / FPS
        key(start, now, ahead); start += 1
    before = (name, frames / FPS)
print('DEMO fin', start - 1)
print('EPAULETTES écart rattrapé (cm)', {k: round(g * 100, 1) for k, g in corps.hug(body, sk, roz.PAD_NORMAL, range(1, start)).items()})
bpy.context.scene.frame_end = start
bpy.ops.file.pack_all(); bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, 'roz.blend')); print('ENREGISTRE')
