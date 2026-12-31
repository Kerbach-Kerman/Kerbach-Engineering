"""Pictures of fuselages with windows, blisters and turret spots, with guns and turrets of the mod on their attachment points.
Usage: python fitting_preview.py GameData/KerbachEngineering OUT.jpg SAMPLE.json[:gun,gun...] ...   (samples from plugin/shapes/tests/FittingTests.cs FOLDER; guns are names in Parts, one for each attachment point; needs bpy)
The samples of RingTests.cs FOLDER work too: turrets anywhere on a part, with their own fairings.
SKIN in the environment picks another kerbach_skin_<name>.png, VIEW = yaw,pitch,scale; AT = right,up moves the camera for a close view."""
import sys, json, os, math, re
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, yj93_mufile as mu
from mathutils import Matrix, Vector as V, Quaternion
game, out, files = sys.argv[1], sys.argv[2], sys.argv[3:]
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
uni = lambda p: V((-p[0], -p[2], p[1])); made = {}
def mat(image, glass=False, rough=.5, scale=1):
    if image in made: return made[image]
    m = made[image] = bpy.data.materials.new('m'); m.use_nodes = True; n = m.node_tree.nodes; b = n['Principled BSDF']; k = m.node_tree.links
    t = n.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.abspath(image)); t.image.alpha_mode = 'CHANNEL_PACKED'; k.new(t.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .08 if glass else rough
    if scale != 1: u, q = n.new('ShaderNodeUVMap'), n.new('ShaderNodeMapping'); q.inputs['Scale'].default_value = (scale, scale, 1); k.new(u.outputs[0], q.inputs[0]); k.new(q.outputs[0], t.inputs[0])
    if 'cockpit_glass' in image: k.new(t.outputs[1], b.inputs['Alpha']); return m
    if glass: b.inputs['Alpha'].default_value = .2; return m
    x, g, c, o = n.new('ShaderNodeMixShader'), n.new('ShaderNodeNewGeometry'), n.new('ShaderNodeBsdfTransparent'), n['Material Output']      # KSP draws only the front of a face
    k.new(g.outputs['Backfacing'], x.inputs[0]); k.new(b.outputs[0], x.inputs[1]); k.new(c.outputs[0], x.inputs[2]); k.new(x.outputs[0], o.inputs['Surface']); return m
def add(m, matrix, material):
    if not m['tris']: return
    me = bpy.data.meshes.new('m'); me.from_pydata([uni(v) for v in m['verts']], [], [(a, c, b) for a, b, c in m['tris']])
    uv = me.uv_layers.new(); uv.data.foreach_set('uv', [q for a, b, c in m['tris'] for i in (a, c, b) for q in m['uv'][i]])
    me.normals_split_custom_set_from_vertices([uni(v) for v in m['normals']]); me.materials.append(material)
    o = bpy.data.objects.new('m', me); sc.collection.objects.link(o); o.matrix_world = matrix
flip = Matrix(((-1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))                    # uni() as a matrix
def gun(name, base, matrix):
    f = mu.read(f'{game}/Parts/{name}.mu'); up = matrix.to_3x3().col[1].z; place = {}      # up: -1 on top of the part, 1 under it
    inside = re.search(r'name = kerbachTurret_(\w+)', open(f'{game}/Parts/{name}.cfg').read()); inside = inside and open(f'{game}/Spaces/turret_iva_{inside[1]}.cfg').read(); line = lambda k: (lambda m: m and m[1].split(','))(inside and re.search(rf'{k} = (.+)', inside)); more = line('kerbachCrewTop')
    def walk(n, w):
        x, y, z, q = n['rot']; w = w@Matrix.LocRotScale(V(n['pos']), Quaternion((q, x, y, z)), V(n['scale'])); m = n.get('mesh')
        if n['name'] == 'TurretDome2': return
        if up < 0 and n['name'] == 'GunnerSeat': w = w@Matrix.Rotation(math.pi, 4, 'Z')
        if up < 0 and n['name'] == 'GunnerChair' and more: w = w@Matrix.Translation((0, float(more[0]), float(more[1])))
        place[n['name']] = w
        if m and m.get('tris'):
            tex = f['textures'][f['materials'][n['materials'][0]]['props']['_MainTex'][1][0]][0] if n.get('materials') else None
            path = next((f'{game}/Parts/{tex}{e}' for e in ('', '.png', '.dds') if tex and os.path.isfile(f'{game}/Parts/{tex}{e}')), None)
            add(m, base@flip@w@flip.inverted(), mat(path) if path else None)
        for c in n.get('children', []): walk(c, w)
    walk(f['root'], matrix); who = line('kerbachCrewAt'); low = up > .3 and line('kerbachCrewBelow'); figure = os.environ.get('KERBACH_KERBAL_BELOW' if low else 'KERBACH_KERBAL')      # the gunner, as KerbachCrew.dll seats him; the .npz files as in turret_view.py
    if not who or not figure: return
    x, u, a = map(float, low[:3] if low else who[1:]); w = place[who[0]]
    if more and up < 0: u += float(more[0]); a += float(more[1])
    w = w@Matrix.Translation((-x, u, a)); w = w@Matrix.Rotation(math.pi, 4, 'Z')@Matrix.Rotation(math.radians(float(low[3])), 4, 'X') if low else w
    import numpy as np; z = np.load(figure, allow_pickle=True)
    for n in map(str, z['names']):
        me = bpy.data.meshes.new(n); me.from_pydata([uni((p[0], p[2], p[1])) for p in z[n+'_v'].tolist()], [], z[n+'_t'].tolist()); c = bpy.data.materials.new(n); c.use_nodes = True; c.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (*z[n+'_c'].tolist(), 1); me.materials.append(c); me.shade_smooth(); o = bpy.data.objects.new(n, me); sc.collection.objects.link(o); o.matrix_world = base@flip@w@flip.inverted()
yaw, pitch, scale = map(float, os.environ.get('VIEW', '35,18,7').split(',')); skin = os.environ.get('SKIN')
for n, f in enumerate(files):
    f, _, guns = f.partition(':'); d = json.load(open(f)); y, p = math.radians(yaw), math.radians(pitch)
    base = Matrix.Translation((0, 0, -n*3.3))@Matrix.Rotation(p, 4, 'X')@Matrix.Rotation(y, 4, 'Z')@Matrix.Rotation(math.pi/2, 4, 'Y')@Matrix.Rotation(math.pi/2, 4, 'Z')
    S = game+'/Shapes/'; paint = mat(S+(f'kerbach_skin_{skin}.png' if skin else 'kerbach_skin.png'), scale=.25 if skin in ('olive', 'mottle', 'bare', 'disruptive') else 1)
    d['Ends']['verts'] = [[a+.0015*b for a, b in zip(v, q)] for v, q in zip(d['Ends']['verts'], d['Ends']['normals'])]
    seen = set(); key = lambda t: frozenset(tuple(round(q, 5) for q in d['Glass']['verts'][i]) for i in t)      # each pane once, though the game has it from both sides
    d['Glass']['tris'] = [t for t in d['Glass']['tris'] if not (key(t) in seen or seen.add(key(t)))]
    for name, m in (('Skin', paint), ('Ends', paint), ('Inner', mat(S+'kerbach_inside.png')), ('Glass', mat(S+'kerbach_glass.png', True))): add(d[name], base, m)
    for m in d.get('extra', []): add(m, base, mat(f"{game}/{m['image']}"))      # fairings of turrets (RingTests.cs)
    for g, m in zip(filter(None, guns.split(',')), d['mounts']):
        at, way = V(m[:3]), V(m[3:]); fore = V((0, 0, -1) if abs(way.y) > .9 else (0, 1, 0)); fore = (fore-way*fore.dot(way)).normalized(); side = way.cross(fore)
        # the gun's up is the attachment point's way, its front the part's, or on an end the part's top
        gun(g, base, Matrix.Translation(at)@Matrix((side, way, fore)).transposed().to_4x4())
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam
high = 3.3*len(files)+.5 if scale > 4 else .75*scale; cam.data.type = 'ORTHO'; cam.data.ortho_scale = max(scale, high); mid = -(len(files)-1)*1.65+.25; ax, az = map(float, os.environ.get('AT', '0,0').split(',')); cam.location = (ax, -30, mid+az); cam.rotation_euler = (math.radians(90), 0, 0)
for rot, e in (((50, 0, -30), 2.3), ((110, 0, 30), 1.2)):
    l = bpy.data.objects.new('l', bpy.data.lights.new('l', 'SUN')); l.data.energy = e; l.rotation_euler = [math.radians(x) for x in rot]; sc.collection.objects.link(l)
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.45, .5, .56, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .7
sc.render.engine = 'CYCLES'; sc.cycles.samples = int(os.environ.get('SAMPLES', 24)); sc.cycles.use_denoising = False; sc.cycles.transparent_max_bounces = 24; sc.render.resolution_x = 1500; sc.render.resolution_y = int(1500*high/scale)
sc.view_settings.view_transform = 'Standard'; sc.render.image_settings.file_format = 'JPEG'; sc.render.image_settings.quality = 88; sc.render.filepath = os.path.abspath(out); bpy.ops.render.render(write_still=True)
