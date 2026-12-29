"""Exporte un personnage pour Unity : un squelette (armes et accessoires compris), un maillage par texture, une seule animation continue.
blender -b <nom>/<nom>.blend --factory-startup --python exporter.py -- <nom>
Écrit jeu/Assets/Models/<Nom>/ : <Nom>.fbx, textures .jpg, clips.json (nom, première et dernière image, boucle)."""
import bpy, json, os, sys
import numpy as np
from mathutils import Matrix, Vector
HERE = os.path.dirname(os.path.abspath(__file__)); name = sys.argv[sys.argv.index('--') + 1]; Name = name.capitalize()
OUT = os.path.join(HERE, '..', '..', 'jeu', 'Assets', 'Models', Name); os.makedirs(OUT, exist_ok=True)
SIZE = {'corps': 2048 if name == 'lezard' else 1024, 'arme': 1024, 'tenue': 512, 'linge': 512}
PARTS = {'corps': 'Corps', 'arme': 'Arme', 'tenue': 'Tenue', 'linge': 'Linge', 'parure': 'Parure'}
LOOPS = {'repos', 'course', 'victoire', 'ko', 'repos_poings', 'course_poings', 'bronze', 'marche', 'charge', 'sonne'}
PULL, FIRED = .60, {'coup': None, 'super': None}
s = bpy.context.scene; rig = bpy.data.objects['Squelette']
for o in [o for o in bpy.data.objects if o.name.startswith('Goutte')]: bpy.data.objects.remove(o)
marks = sorted(s.timeline_markers, key=lambda m: m.frame); cut = next((i for i, m in enumerate(marks) if m.name == 'demo'), len(marks)); last = (marks[cut].frame if cut < len(marks) else s.frame_end + 10) - 10
clips = [{'name': m.name, 'first': m.frame, 'last': (marks[i + 1].frame if i + 1 < len(marks) else s.frame_end + 10) - 10, 'loop': m.name in LOOPS} for i, m in enumerate(marks[:cut])]
trim = ()
if name != 'lezard':
    # Le costume suit le squelette ; la parure disparaît quand il est porté.
    sys.path.insert(0, HERE); import spectacle, linge
    s.frame_set(1)
    if name in spectacle.MAKERS: spectacle.wear(name); linge.wear(name); trim = spectacle.HIDDEN.get(name, ())
meshes = [o for o in s.objects if o.type == 'MESH']; tube = bpy.data.objects.get('Tuyau-os'); ball = bpy.data.objects.get('Bille')
prop = next((o for o in meshes if not o.parent and o != ball and not any(m.type == 'ARMATURE' for m in o.modifiers)), None)

def find_image(mat):
    link = next(n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].links
    return link[0].from_node.image if link else None
def find_relief(mat):
    link = next(n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Normal'].links; link = link and link[0].from_node.inputs['Color'].links
    return link[0].from_node.image if link else None
def solid(mat): return tuple(next(n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value)[:3]
def family(o):
    """Texture du maillage ; un maillage uni suit celle de son support."""
    if name == 'lezard': return 'corps'
    if o.name == 'Spectacle': return 'tenue'
    if o.name == 'Lessive': return 'linge'
    if o in (ball, prop) or (prop and o.parent == prop) or o.name in ('Tuyau', 'Bonbonne'): return 'arme'
    return 'corps'

# Matrices des os ajoutés, image par image.
extra = {}
if prop: extra['arme'] = lambda: prop.matrix_world.copy()
if ball: extra['bille'] = lambda: ball.matrix_world.copy()
pouch = bpy.data.objects.get('Poche')
if pouch: extra['poche'] = lambda: prop.matrix_world @ Matrix.Translation((-PULL * pouch.data.shape_keys.key_blocks['tendu'].value, 0, 0))
if tube:
    for b in tube.data.bones: extra[b.name] = lambda n=b.name: tube.matrix_world @ tube.pose.bones[n].matrix
baked = {n: [] for n in extra}; hidden = [o for o in meshes if any(m.type == 'ARMATURE' for m in o.modifiers)]
for o in hidden: o.hide_viewport = True
if extra:
    for f in range(1, last + 1):
        s.frame_set(f)
        for n, get in extra.items(): baked[n].append(get())
if ball:
    for c in clips:
        if c['name'] in FIRED:
            row = baked['bille'][c['first'] - 1:c['last']]; ahead = [(prop_m.inverted() @ m.translation).x for prop_m, m in zip(baked['arme'][c['first'] - 1:c['last']], row)]
            gone = next((i for i, x in enumerate(ahead) if i and x > ahead[i - 1] + .4), len(row))
            for i in range(gone, len(row)): row[i] = baked['arme'][c['first'] - 1 + i] @ Matrix.Diagonal((1e-3, 1e-3, 1e-3, 1)); baked['bille'][c['first'] - 1 + i] = row[i]
            c['fire'] = gone / 30
for o in hidden: o.hide_viewport = False
s.frame_set(1)

rest = {n: (tube.data.bones[n].matrix_local.copy() if tube and n in tube.data.bones else Matrix()) for n in extra}; length = {n: (tube.data.bones[n].length if tube and n in tube.data.bones else .15) for n in extra}
bpy.context.view_layer.objects.active = rig; bpy.ops.object.mode_set(mode='EDIT')
for n in extra:
    b = rig.data.edit_bones.new(n); b.head = (0, 0, 0); b.tail = (0, length[n], 0); b.matrix = rest[n]; b.length = length[n]; b.use_deform = True
bpy.ops.object.mode_set(mode='OBJECT')
for n, row in baked.items():
    pb = rig.pose.bones[n]; pb.rotation_mode = 'QUATERNION'; inv = rest[n].inverted(); before = None
    for f, m in enumerate(row, 1):
        loc, q, sc = (inv @ m).decompose()
        if before and before.dot(q) < 0: q.negate()
        before = q.copy(); pb.location, pb.rotation_quaternion, pb.scale = loc, q, sc
        for path in ('location', 'rotation_quaternion', 'scale'): pb.keyframe_insert(path, frame=f)

# Vert à 0 : combinaison de Bumper, que le jeu gonfle avec ses coups encaissés.
puffy = set()
if name == 'bumper':
    import corps
    puffy = {i for i, tone in enumerate(corps.shades(bpy.data.objects[Name], jaune='ffcb2b', bleu='4fc3f7', reste='f6f1ff', peau='f3b18e', cheveux='c79cf0')) if tone in ('jaune', 'bleu')}; print('GONFLE', len(puffy), 'sommets')
groups = {}; families = {o.name: family(o) for o in meshes}
insides = {o.name: prop.matrix_world.inverted() @ o.matrix_world for o in meshes if prop and prop in (o, o.parent)}
for o in meshes:
    inside = insides.get(o.name); only = 'bille' if o == ball else 'arme' if inside is not None else None
    if only:
        pulled = None
        if o.data.shape_keys:
            keys = o.data.shape_keys.key_blocks; pulled = [min(1, max(0, -(b.co.x - a.co.x) / PULL)) for a, b in zip(keys['Basis'].data, keys['tendu'].data)]; o.shape_key_clear()
        o.animation_data_clear(); o.parent = None; o.data.transform(inside or Matrix()); o.matrix_world = Matrix(); o.vertex_groups.clear()
        if pulled:
            print('POCHE', o.name, 'poids', round(min(pulled), 2), round(max(pulled), 2))
            a, b = o.vertex_groups.new(name='arme'), o.vertex_groups.new(name='poche')
            for i, w in enumerate(pulled): a.add([i], 1 - w, 'REPLACE'); b.add([i], w, 'REPLACE')
        else: o.vertex_groups.new(name=only).add(range(len(o.data.vertices)), 1, 'REPLACE')
    else:
        world = o.matrix_world.copy(); o.parent = None; o.data.transform(world); o.matrix_world = Matrix(); o.modifiers.clear()
    # Rouge à 0 : visage et cheveux, que les tenues peuvent laisser intacts.
    crown = {g.index for g in o.vertex_groups if g.name == 'head' or g.name.startswith('hair')}; held = [sum(g.weight for g in v.groups if g.group in crown) > .5 for v in o.data.vertices]
    colour = o.data.color_attributes.new('uni', 'FLOAT_COLOR', 'CORNER'); paint = [None if find_image(m) else solid(m) for m in o.data.materials]
    for p in o.data.polygons:
        c = paint[p.material_index]; own = 0 if name != 'lezard' and all(held[i] for i in p.vertices) else 1
        for l in p.loop_indices: colour.data[l].color = (*c, 1) if c else (own, 0 if o.name == Name and o.data.loops[l].vertex_index in puffy else 1, 1, 0)
    if not o.data.uv_layers: o.data.uv_layers.new(name='UVMap')
    o.data.uv_layers[0].name = 'UVMap'; fam = families[o.name]; image = next((find_image(m) for m in o.data.materials if find_image(m)), None)
    groups.setdefault(o.name if name == 'lezard' else 'parure' if o.name in trim else fam, []).append((o, image, fam))

saved = {}
for part, items in sorted(groups.items(), key=lambda g: g[0] == 'parure'):
    fam, image = items[0][2], next((i for _, i, _ in items if i), None)
    if fam not in saved:
        big = image.copy() if image else bpy.data.images.new('blanc', 4, 4)
        if image: big.scale(SIZE[fam], SIZE[fam])
        s.render.image_settings.file_format = 'JPEG'; s.render.image_settings.quality = 95
        s.view_settings.view_transform = 'Standard'; big.save_render(os.path.join(OUT, f'{Name}-{fam}.jpg'), scene=s)
        # Relief d'origine du corps, déclaré sRGB pour que ses valeurs s'écrivent telles quelles.
        relief = next((find_relief(m) for o, _, _ in items for m in o.data.materials if m and find_relief(m)), None) if fam == 'corps' and name != 'lezard' else None
        if relief:
            bumps = relief.copy(); bumps.scale(1024, 1024); bumps.colorspace_settings.name = 'sRGB'; bumps.save_render(os.path.join(OUT, f'{Name}-relief.jpg'), scene=s)
        print('RELIEF', bool(relief)); mat = bpy.data.materials.new(f'{Name}-{fam}'); saved[fam] = mat
    objects = [o for o, *_ in items]
    for o in objects:
        o.data.materials.clear(); o.data.materials.append(saved[fam])
        for p in o.data.polygons: p.material_index = 0
    bpy.ops.object.select_all(action='DESELECT'); main = max(objects, key=lambda o: len(o.data.vertices))
    for o in objects: o.select_set(True)
    bpy.context.view_layer.objects.active = main
    if len(objects) > 1: bpy.ops.object.join()
    main.name = main.data.name = part if name == 'lezard' else PARTS[part]; main.parent = rig; m = main.modifiers.new('os', 'ARMATURE'); m.object = rig
    print('MAILLAGE', main.name, len(main.data.polygons), 'faces, groupes', len(main.vertex_groups))

for m in list(s.timeline_markers): s.timeline_markers.remove(m)
if tube: bpy.data.objects.remove(tube)
s.frame_start, s.frame_end = 1, last; bpy.ops.object.select_all(action='DESELECT')
keep = [rig] + [o for o in s.objects if o.type == 'MESH' and o.parent == rig]
for o in keep: o.select_set(True)
common = dict(use_selection=True, apply_scale_options='FBX_SCALE_UNITS', add_leaf_bones=False, colors_type='LINEAR', mesh_smooth_type='FACE', path_mode='STRIP')
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, f'{Name}.fbx'), object_types={'ARMATURE', 'MESH'}, bake_anim=True, bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False, bake_anim_simplify_factor=0., bake_anim_force_startend_keying=True, use_armature_deform_only=False, **common)
json.dump({'fps': 30, 'clips': clips}, open(os.path.join(OUT, 'clips.json'), 'w', encoding='utf8'), indent=1)
print('AMPLITUDE', {n: [round(max(m.translation[k] for m in r) - min(m.translation[k] for m in r), 2) for k in range(3)] for n, r in baked.items() if not n.startswith('t')})
print('EXPORT', Name, 'images', last, 'clips', len(clips), {c['name']: round(c['fire'], 3) for c in clips if 'fire' in c})
