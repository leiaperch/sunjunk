"""Contrôle anatomique : flexion et torsion de chaque articulation, par mouvement.
blender -b <champion.blend> --python articulations.py"""
import bpy, math, numpy as np
from mathutils import Matrix, Quaternion, Vector
s = bpy.context.scene; rig = bpy.data.objects['Squelette']; mk = sorted((m.frame, m.name) for m in s.timeline_markers)
deg = math.degrees
def delta(n):
    """Rotation de l'os depuis sa pose de repos, dans le repère du modèle."""
    pb = rig.pose.bones[n]; return pb.matrix.to_3x3().normalized() @ pb.bone.matrix_local.to_3x3().normalized().inverted()
def rel(a, b): return (delta(a).inverted() @ delta(b)).to_quaternion()
def twist(q, axis):
    a = 2 * math.atan2(Vector((q.x, q.y, q.z)).dot(axis), q.w); return deg((a + math.pi) % (2 * math.pi) - math.pi)
def axis(n): b = rig.data.bones[n]; return (b.tail_local - b.head_local).normalized()
def span(l): return f'{min(l):.0f}..{max(l):.0f}'
for (a, name), (b, _) in zip(mk, mk[1:]):
    R = {}
    for f in range(a, b - 9):
        s.frame_set(f)
        for k, side in ((1, 'L'), (-1, 'R')):
            d = lambda n: (delta(n) @ axis(n)).normalized(); add = lambda n, v: R.setdefault(f'{n}.{side}', []).append(v)
            U, F, H = d(f'upper.{side}'), d(f'fore.{side}'), d(f'hand.{side}')
            add('coude', deg(U.angle(F))); add('poignet plié', deg(F.angle(H)))
            add('avant-bras tordu', twist(rel(f'upper.{side}', f'fore.{side}'), axis(f'fore.{side}')))
            add('main tordue', twist(rel(f'upper.{side}', f'hand.{side}'), axis(f'fore.{side}')))
            add('bras tordu', twist(rel(f'clav.{side}', f'upper.{side}'), axis(f'upper.{side}')))
            T, K = d(f'thigh.{side}'), d(f'shin.{side}'); front = delta('hips') @ Vector((1, 0, 0)); bend = (K - T).dot(front)
            add('genou', math.copysign(deg(T.angle(K)), -bend)); add('cuisse tordue', twist(rel('hips', f'thigh.{side}'), axis(f'thigh.{side}'))); add('cheville tordue', twist(rel(f'shin.{side}', f'foot.{side}'), axis(f'shin.{side}')))
    print('ANGLES', name, ' | '.join(f'{k} {span(v)}' for k, v in sorted(R.items())))
