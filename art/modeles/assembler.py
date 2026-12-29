"""Assemble un champion : corps allégé, squelette, armes et mouvements. Écrit <nom>/<nom>.blend.
blender -b --factory-startup --python assembler.py -- <nom>"""
import bpy, os, sys, importlib
HERE = os.path.dirname(os.path.abspath(__file__)); name = sys.argv[sys.argv.index('--') + 1]; HOME = os.path.join(HERE, name); sys.path[:0] = [HOME, HERE]
import corps
from corps import *
import articuler
FPS, BLEND = 30, 6
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.context.scene.render.fps = FPS
hero = importlib.import_module(name)
colour = os.path.join(HOME, f'{name}-couleur.jpg')
body = corps.load(os.path.join(HOME, f'source/{name}.glb'), colour if os.path.exists(colour) else None, hero.SCALE, hero.FLOOR, corps.TRIS); body.name = name.capitalize()
sk = corps.Skeleton(hero.MARKS, hero.SCALE, hero.FLOOR); sk.twist = .5; sk.props = {}; sk.build()
if hasattr(hero, 'prepare'): hero.prepare(body)
print('SOMMETS SANS POIDS', corps.fit(body, sk, hero.region))
things = hero.dress(body, sk, HERE); extra = [o for o in bpy.context.scene.objects if o.type == 'MESH']
print('TRIANGLES', {o.name: sum(len(p.vertices) - 2 for p in o.data.polygons) for o in extra if not o.get('effet')})
for o in things.values(): o['suit'] = 1; o.rotation_mode = 'QUATERNION'

def pose(clip, t):
    """Rotations, positions, armes et valeurs animées d'un mouvement à l'instant t."""
    fn, length, loop = hero.CLIPS[clip]; sk.props = {}; sk.now = (clip, t); p = fn(sk, t % length if loop else min(t, length)); D, P = sk.solve(p); return D, P, dict(sk.props), p.get('valeurs', {})
for clip, (fn, length, loop) in hero.CLIPS.items(): articuler.plan(sk, clip, fn, length, loop, FPS)
def blend(a, b, u):
    turn = lambda x, y: np.array(Matrix(x).to_quaternion().slerp(Matrix(y).to_quaternion(), u).to_matrix())
    return ({n: turn(a[0][n], b[0][n]) for n in a[0]}, {n: a[1][n] * (1 - u) + b[1][n] * u for n in a[1]},
            {n: (turn(a[2][n][0], b[2][n][0]), a[2][n][1] * (1 - u) + b[2][n][1] * u) for n in a[2]}, {n: a[3].get(n, 0) * (1 - u) + b[3].get(n, 0) * u for n in {*a[3], *b[3]}})
def key(f, posed, clip, t, ahead=0):
    D, P, props, values = posed; sk.key(f, D, P)
    for n, (R, O) in props.items():
        o = things[n]; m = np.eye(4); m[:3, :3] = R; m[:3, 3] = O; o.location, q, _ = Matrix(m).decompose()
        o.rotation_quaternion = -q if o.rotation_quaternion.dot(q) < 0 else q; o.keyframe_insert('location', frame=f); o.keyframe_insert('rotation_quaternion', frame=f)
    hero.follow(sk, f, posed, clip, t, pose); sk.obj['avance'] = float(ahead); sk.obj.keyframe_insert('["avance"]', frame=f)
start = 1; marks = bpy.context.scene.timeline_markers
for clip, (fn, length, loop) in hero.CLIPS.items():
    n = round(length * FPS); far = {}
    for i in range(n + 1):
        sk.miss.clear(); key(start + i, pose(clip, i / FPS), clip, i / FPS, hero.SPEED * i / FPS if clip == 'course' else 0)
        for k, v in sk.miss.items():
            if v > .008: far.setdefault(k, []).append((i, round(float(v) * 100, 1)))
    print('CLIP', clip, 'images', start, start + n, 'hors de portée (image, cm)', far)
    marks.new(clip, frame=start); start += n + 10
marks.new('demo', frame=start); first = start; ahead = 0; before = None; hit = round(hero.CLIPS['coup'][1] * FPS)
for clip, frames in (('repos', 36), ('course', 60), ('coup', hit), ('coup', hit), ('repos', 26)):
    for i in range(frames):
        now = pose(clip, i / FPS); span = 4 if clip == 'coup' else BLEND; u = min(1, (i + 1) / span) if before else 1; u = u * u * (3 - 2 * u)
        if u < 1: now = blend(pose(before[0], before[1] + i / FPS), now, u)
        v = hero.SPEED * (u if clip == 'course' else (1 - u if before and before[0] == 'course' else 0)); ahead += v / FPS
        key(start, now, clip, i / FPS, ahead); start += 1
    before = (clip, frames / FPS)
print('DEMO images', first, start - 1); bpy.context.scene.frame_end = start
bpy.ops.file.pack_all(); bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HOME, f'{name}.blend')); print('ENREGISTRE')
