"""Le nuage de Mizzle : boules fondues par un champ de distance, tête de mauvaise humeur, collier et médaille.
blender -b --factory-startup --python nuage.py -- <dossier des aperçus>
Écrit jeu/Assets/Models/Nuage/Nuage.fbx, couleurs portées par les sommets."""
import bpy, bmesh, json, math, os, sys
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
from corps import paint, solid, tube, vec, unit
OUT = os.path.join(HERE, '..', '..', 'jeu', 'Assets', 'Models', 'Nuage'); os.makedirs(OUT, exist_ok=True)
MELT, BODY_TRIS, NECK, TAU = .030, 5200, -.105, 2 * math.pi

# Centre et rayon de chaque boule ; x regarde devant, z monte.
BALLS = [((.06, 0, .04), .27), ((-.05, .02, .24), .175), ((-.02, .22, .17), .145), ((-.02, -.20, .19), .13), ((-.06, .33, .02), .145), ((-.06, -.32, .03), .14), ((-.24, .12, .12), .19), ((-.24, -.13, .10), .18),
         ((-.10, .23, -.20), .165), ((-.10, -.22, -.21), .155), ((.05, 0, -.23), .20), ((-.27, 0, -.16), .17), ((.10, .16, -.21), .13), ((.10, -.15, -.21), .125), ((-.18, 0, .27), .14)]
C, R = np.array([c for c, _ in BALLS]), np.array([r for _, r in BALLS])
def field(p):
    """Distance à l'union adoucie des boules."""
    d = np.linalg.norm(p[:, None] - C, axis=2) - R; low = d.min(1, keepdims=True)
    return low[:, 0] - MELT * np.log(np.exp(-(d - low) / MELT).sum(1))
def reach(dirs, start=.8):
    """Distance de l'origine à la surface, en venant du dehors."""
    t = np.full(len(dirs), start)
    for _ in range(60): t -= field(dirs * t[:, None]) * .8
    return t
def spot(y, z, lift=0.):
    """Point de la face avant à la hauteur et à l'écart demandés."""
    x = np.full(1, .7)
    for _ in range(60): x -= field(np.array([[x[0], y, z]])) * .8
    return vec(x[0] + lift, y, z)

def body():
    bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=5, radius=1); me = bpy.data.meshes.new('Nuage'); bm.to_mesh(me); bm.free()
    dirs = np.array([unit(np.array(v.co)) for v in me.vertices]); r = reach(dirs)
    for v, p in zip(me.vertices, dirs * r[:, None]): v.co = p
    o = bpy.data.objects.new('Nuage', me); bpy.context.scene.collection.objects.link(o); bpy.context.view_layer.objects.active = o
    m = o.modifiers.new('d', 'DECIMATE'); m.ratio = BODY_TRIS / len(me.polygons); bpy.ops.object.modifier_apply(modifier='d')
    me = o.data; me.polygons.foreach_set('use_smooth', [True] * len(me.polygons)); return o

LOW, HIGH, FOLD, BLUSH = (np.array(c) for c in ((.33, .27, .72), (.86, .83, 1.0), (.25, .20, .62), (1.0, .62, .74)))
def tint(p):
    """Dessus clair, dessous lavande, plis plus sombres, joues roses."""
    d = np.linalg.norm(p - C, axis=1) - R; a, b = np.sort(d)[:2]; fold = max(0, 1 - (b - a) / .05) * .38
    h = min(1, max(0, (p[2] + .34) / .70)); c = LOW + (HIGH - LOW) * h ** .8; c = c + (FOLD - c) * fold
    for y in (-.155, .155): c = c + (BLUSH - c) * .42 * math.exp(-(((p[1] - y) / .045) ** 2 + ((p[2] - .015) / .035) ** 2)) * (p[0] > .1)
    return c

def pieces():
    dark, brow, lip = paint('oeil', '2a1a4a', 0, .3), paint('sourcil', 'a596e6'), paint('bouche', '4a2f86')
    white, band, ring, gold = paint('eclat', 'ffffff'), paint('collier', 'ff6a1f'), paint('anneau', '8a6fd0'), paint('medaille', 'ffc72b', 0, .35); out = []
    def ball(name, at, size, mat, turn=0.):
        bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=12, v_segments=8, radius=1); s, c = math.sin(turn), math.cos(turn)
        v = [at + vec(q.co.x * size[0], q.co.y * size[1] * c - q.co.z * size[2] * s, q.co.y * size[1] * s + q.co.z * size[2] * c) for q in bm.verts]
        out.append(solid(name, v, [[q.index for q in f.verts] for f in bm.faces], mat)); bm.free()
    for k in (-1, 1):
        ball('Oeil', spot(k * .088, .085, -.002), (.018, .027, .032), dark); ball('Eclat', spot(k * .088 + .010, .097, .015), (.006, .008, .008), white)
        line = [spot(k * y, z, .004) for y, z in ((.030, .092), (.062, .112), (.100, .133), (.138, .146))]; v, f = tube(line, [.012, .026, .027, .010], 10)
        out.append(solid('Sourcil', v, f + [list(range(10))[::-1], list(range(len(v) - 10, len(v)))], brow))
    arc = [spot(.055 * math.sin(a), -.030 + .030 * math.cos(a), .001) for a in np.linspace(-1.45, 1.45, 11)]; v, f = tube(arc, [.004] + [.0095] * 9 + [.004], 8); out.append(solid('Bouche', v, f, lip))
    # Collier : bande plate posée juste au-dessus de la surface, un peu inclinée vers l'avant.
    n, half, thick, around = 56, .026, .016, []
    for a in np.linspace(0, TAU, n, endpoint=False):
        d = vec(math.cos(a), math.sin(a), 0); t = np.array([.7])
        for _ in range(60): t -= field((d * t[0] + vec(0, 0, NECK - .035 * d[0]))[None]) * .8
        around.append(t[0])
    wide = np.array(around); wide = np.max([np.roll(wide, k) - abs(k) * .004 for k in range(-6, 7)], 0); wide = np.mean([np.roll(wide, k) for k in range(-2, 3)], 0) + .004; v, f = [], []
    for i, a in enumerate(np.linspace(0, TAU, n, endpoint=False)):
        d = vec(math.cos(a), math.sin(a), 0); base = vec(0, 0, NECK - .035 * d[0])
        v += [base + d * (wide[i] + dx) + vec(0, 0, dz) for dx, dz in ((-.10, -half), (thick * .7, -half), (thick, -half * .7), (thick, half * .7), (thick * .7, half), (-.10, half))]
    for i in range(n):
        j = (i + 1) % n; f += [(i * 6 + k, j * 6 + k, j * 6 + k + 1, i * 6 + k + 1) for k in range(5)]
    out.append(solid('Collier', v, f, band)); front = vec(wide[0] + thick, 0, NECK - .035)
    loop = [front + vec(.004 + .020 * math.sin(a) * .6, 0, -.030 + .030 * math.cos(a)) for a in np.linspace(0, TAU, 17)]; v, f = tube(loop, .006, 6); out.append(solid('Anneau', v, f, ring))
    v, f = [], []; c = front + vec(.010, 0, -.092)
    for x, r in ((-.009, .036), (-.006, .040), (.006, .040), (.009, .036)): v += [c + vec(x, r * math.cos(a), r * math.sin(a)) for a in np.linspace(0, TAU, 20, endpoint=False)]
    for s in range(3): f += [(s * 20 + k, s * 20 + (k + 1) % 20, (s + 1) * 20 + (k + 1) % 20, (s + 1) * 20 + k) for k in range(20)]
    out.append(solid('Medaille', v, f + [list(range(20))[::-1], list(range(60, 80))], gold)); return out

bpy.ops.wm.read_factory_settings(use_empty=True)
cloud = body(); parts = pieces()
for o in [cloud] + parts:
    layer = o.data.color_attributes.new('uni', 'FLOAT_COLOR', 'CORNER')
    flat = None if o == cloud else tuple(next(n for n in o.data.materials[0].node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value)[:3]
    seen = [tint(np.array(v.co)) for v in o.data.vertices] if o == cloud else None
    for l in o.data.loops: layer.data[l.index].color = (*(flat or seen[l.vertex_index]), 1)
    o.data.materials.clear(); o.data.uv_layers.new(name='UVMap'); o.select_set(True)
bpy.context.view_layer.objects.active = cloud; bpy.ops.object.join(); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode='OBJECT')
cloud.data.calc_loop_triangles(); print('NUAGE triangles', len(cloud.data.loop_triangles), 'taille', [round(x, 2) for x in cloud.dimensions])
mat = bpy.data.materials.new('Nuage'); mat.use_nodes = True; nt = mat.node_tree; at = nt.nodes.new('ShaderNodeVertexColor'); at.layer_name = 'uni'; b = nt.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = .6; nt.links.new(at.outputs['Color'], b.inputs['Base Color']); cloud.data.materials.append(mat)
# Un squelette d'un os garde les mêmes axes que les champions.
arm = bpy.data.armatures.new('Squelette'); rig = bpy.data.objects.new('Squelette', arm); bpy.context.scene.collection.objects.link(rig); bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode='EDIT'); e = arm.edit_bones.new('nuage'); e.head, e.tail = (0, 0, 0), (0, .15, 0); bpy.ops.object.mode_set(mode='OBJECT')
cloud.vertex_groups.new(name='nuage').add(range(len(cloud.data.vertices)), 1, 'REPLACE'); cloud.parent = rig; cloud.modifiers.new('os', 'ARMATURE').object = rig
for o in (cloud, rig): o.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, 'Nuage.fbx'), object_types={'ARMATURE', 'MESH'}, bake_anim=False, use_selection=True, apply_scale_options='FBX_SCALE_UNITS', add_leaf_bones=False, colors_type='LINEAR', mesh_smooth_type='FACE', path_mode='STRIP')
json.dump({'fps': 30, 'clips': []}, open(os.path.join(OUT, 'clips.json'), 'w', encoding='utf8')); print('EXPORT Nuage')

# Aperçu sous trois angles.
s = bpy.context.scene; s.render.engine = 'BLENDER_EEVEE'; s.eevee.taa_render_samples = 16; s.render.resolution_x = s.render.resolution_y = 460; s.view_settings.view_transform = 'Standard'
s.world = bpy.data.worlds.new('ciel'); s.world.use_nodes = True; n = s.world.node_tree.nodes['Background'].inputs; n[0].default_value = (.75, .72, .9, 1); n[1].default_value = .7
sun = bpy.data.objects.new('soleil', bpy.data.lights.new('soleil', 'SUN')); sun.data.energy = 2.4; sun.rotation_euler = (.6, .3, .5); s.collection.objects.link(sun)
eye = bpy.data.objects.new('oeil', bpy.data.cameras.new('oeil')); s.collection.objects.link(eye); s.camera = eye; eye.data.type = 'ORTHO'; eye.data.ortho_scale = 1.15
for i, (az, el) in enumerate(((0, 5), (38, 25), (150, 25), (90, 5))):
    d = vec(math.cos(math.radians(az)) * math.cos(math.radians(el)), math.sin(math.radians(az)) * math.cos(math.radians(el)), math.sin(math.radians(el)))
    eye.location = d * 5; eye.rotation_euler = (-__import__('mathutils').Vector(d)).to_track_quat('-Z', 'Y').to_euler(); s.render.filepath = os.path.join(sys.argv[-1], f'nuage{i}.png'); bpy.ops.render.render(write_still=True)
