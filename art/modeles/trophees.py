"""Morceaux du lézard fixés sur l'arme d'un champion. Deux maillages par champion, enfants de l'arme : Cornes et Queue.
Un morceau est ramené à une forme canonique : base à l'origine, pointe en +Z, longueur 1."""
import bpy, os
import numpy as np
from mathutils import Matrix, Vector
HERE = os.path.dirname(os.path.abspath(__file__)); SOURCE = os.path.join(HERE, 'lezard', 'lezard.blend')
FACES = 420
# Par champion et par objet : morceau, base dans le repère de l'arme, direction, longueur, rotation sur soi en degrés, grosseur.
PLACES = {
    'roz': {'Cornes': [('Corne.L', (.12, .40, .34), (.55, .75, .55), .58, 0, .62), ('Corne.R', (.12, -.40, .34), (.55, -.75, .55), .58, 0, .62)],
            'Queue': [('Queue', (.17, 0, -.42), (.12, 0, 1), .98, 0, .92)]},
    'magpie': {'Cornes': [('Corne.L', (.14, .14, .52), (.7, .7, .5), .36, 0, .62), ('Corne.R', (-.14, .14, .52), (-.7, .7, .5), .36, 0, .62),
                          ('Corne.L', (-.14, -.14, .52), (-.7, -.7, .5), .36, 0, .62), ('Corne.R', (.14, -.14, .52), (.7, -.7, .5), .36, 0, .62)],
               'Queue': [('Queue', (0, 0, .58), (0, 0, 1), .56, 0, 1.05)]},
    'carom': {'Cornes': [('Corne.L', (0, .30, .66), (.05, .35, 1), .42, 0, .55), ('Corne.R', (0, -.30, .66), (.05, -.35, 1), .42, 0, .55)],
              'Queue': [('Queue', (0, 0, -.52), (0, 0, -1), .42, 0, 1.05)]},
    'drip': {'Cornes': [('Corne.L', (.10, .06, .14), (.75, .75, .3), .28, 0, .6), ('Corne.R', (.10, -.02, .14), (.75, -.75, .3), .28, 0, .6)],
             'Queue': [('Queue', (.24, .035, .02), (1, 0, .1), .34, 0, 1.05)]},
}


def canonical(o):
    """Aligne l'axe principal sur Z, base en bas, longueur 1. La base est le bout coupé : le plus proche du corps du lézard."""
    v = np.array([o.matrix_world @ p.co for p in o.data.vertices]); near = np.array((-3.3, .4, 1.1) if o.name.startswith('Queue') else (2.2, .75 if '.L' in o.name else -.75, 1.6))
    order = np.argsort(np.linalg.norm(v - near, axis=1)); base = v[order[:len(v) // 12]].mean(0); far = v[np.argsort(-np.linalg.norm(v - base, axis=1))[:len(v) // 40 + 1]].mean(0)
    axis = Vector(far - base); turn = axis.to_track_quat('Z', 'Y').to_matrix().to_4x4()
    o.data.transform(Matrix.Scale(1 / axis.length, 4) @ turn.inverted() @ Matrix.Translation(-Vector(base)) @ o.matrix_world)
    o.parent = None; o.matrix_world = Matrix(); o.modifiers.clear(); o.vertex_groups.clear(); o.animation_data_clear()


def load():
    with bpy.data.libraries.load(SOURCE) as (src, dst): dst.objects = ['Corne.L', 'Corne.R', 'Queue']
    pieces = {}
    for key, o in zip(('Corne.L', 'Corne.R', 'Queue'), dst.objects):
        bpy.context.scene.collection.objects.link(o); bpy.context.view_layer.update()
        o.name = key; canonical(o); pieces[key] = o
    return pieces


def equip(name, prop):
    """Crée les deux trophées, enfants de l'arme. Renvoie {'Cornes': objet, 'Queue': objet}."""
    pieces, made = load(), {}
    for part, places in PLACES[name].items():
        copies = []
        for key, base, way, length, roll, fat in places:
            c = pieces[key].copy(); c.data = pieces[key].data.copy(); bpy.context.scene.collection.objects.link(c)
            c.data.transform(Matrix.Translation(base) @ Vector(way).to_track_quat('Z', 'Y').to_matrix().to_4x4() @ Matrix.Rotation(np.radians(roll), 4, 'Z') @ Matrix.Diagonal((length * fat, length * fat, length, 1)))
            d = c.modifiers.new('d', 'DECIMATE'); d.ratio = min(1, FACES / len(c.data.polygons)); copies.append(c)
        bpy.ops.object.select_all(action='DESELECT')
        for c in copies: c.select_set(True)
        bpy.context.view_layer.objects.active = copies[0]; bpy.ops.object.convert(target='MESH')
        if len(copies) > 1: bpy.ops.object.join()
        o = bpy.context.view_layer.objects.active; o.name = o.data.name = part; o.parent = prop; o.matrix_parent_inverse = Matrix(); made[part] = o
    for o in pieces.values(): bpy.data.objects.remove(o)
    return made
