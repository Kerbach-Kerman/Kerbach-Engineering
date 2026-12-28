"""Renders what is inside a .mu file (back faces hidden, like KSP). Usage: python preview.py FILE.mu TEXDIR OUT.png
Guns: add the word gun, then the looks as lists of hidden objects, or yaw,pitch in degrees for a turret:
python preview.py anm2.mu TEXDIR x.jpg gun Cowl Bare   /   python preview.py anm2_turret.mu TEXDIR x.jpg gun 0,0 40,30
Cockpits (roof up): python preview.py cockpit_spitfire.mu TEXDIR x.jpg cockpit none"""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
from mathutils import Vector as V, Quaternion as Q
from io_object_mu.mu import Mu
from PIL import Image
f, tex, out = sys.argv[1:4]; gun = sys.argv[5:] if sys.argv[4:5] in (['gun'], ['cockpit']) else None; mu = Mu().read(f); bpy.ops.wm.read_factory_settings(use_empty=True)
S = bpy.context.scene; mat = bpy.data.materials.new('m'); mat.use_nodes = True; nt = mat.node_tree; N, K = nt.nodes, nt.links; N.clear()
def node(t, **k): n = N.new('ShaderNode'+t); [setattr(n, a, b) for a, b in k.items()]; return n
ti = lambda n, cs: node('TexImage', image=bpy.data.images.load(os.path.abspath(tex)+'/'+n)) if cs is None else ti2(n, cs)
def ti2(n, cs): t = ti(n, None); t.image.colorspace_settings.name = cs; return t
T_ = next(t.name.removesuffix('.png') for t in mu.textures if t.type == 0 and t.name.removesuffix('.png') not in ('kerbach_flash', 'kerbach_smoke')); d = ti(T_+'.png', None); d.image.alpha_mode = 'CHANNEL_PACKED'; nr = ti(T_+'_NRM.png', 'Non-Color'); nm = node('NormalMap')
p = node('BsdfPrincipled'); mr = node('MapRange'); mr.inputs[3].default_value = .75; mr.inputs[4].default_value = .3
K.new(d.outputs[0], p.inputs['Base Color']); K.new(d.outputs[1], mr.inputs[0]); K.new(mr.outputs[0], p.inputs['Roughness']); K.new(nr.outputs[0], nm.inputs['Color']); K.new(nm.outputs[0], p.inputs['Normal'])
me = node('Math', operation='MULTIPLY'); me.inputs[1].default_value = .5; K.new(d.outputs[1], me.inputs[0]); K.new(me.outputs[0], p.inputs['Metallic'])
g = node('NewGeometry'); mx = node('MixShader'); tr = node('BsdfTransparent'); o = node('OutputMaterial')
K.new(g.outputs['Backfacing'], mx.inputs[0]); K.new(p.outputs[0], mx.inputs[1]); K.new(tr.outputs[0], mx.inputs[2]); K.new(mx.outputs[0], o.inputs[0])
def extra(t):       # plain material for meshes with a picture of their own (kerbach_radial.png, kerbach_turrets.png)
    m = bpy.data.materials.new(t); m.use_nodes = True; m.use_backface_culling = True; b = m.node_tree.nodes['Principled BSDF']; i = m.node_tree.nodes.new('ShaderNodeTexImage')
    i.image = bpy.data.images.load(os.path.abspath(tex)+'/'+t+'.png'); i.image.alpha_mode = 'CHANNEL_PACKED'; m.node_tree.links.new(i.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .5; return m, i, b
EXTRA = {}
def material(r):
    q = mu.materials[r.materials[0]]; t = mu.textures[q.textureProperties['_MainTex'].index].name.removesuffix('.png')
    if t == T_: return mat
    if q.name not in EXTRA:
        m, i, b = extra(t); EXTRA[q.name] = m
        if 'Alpha' in q.shaderName: m.node_tree.links.new(i.outputs[1], b.inputs['Alpha'])
    return EXTRA[q.name]
from mathutils import Matrix, Euler
objs = {}; links = []
def walk(m, depth=0, up=None):
    t = m.transform; q = Q(t.localRotation); links.append((t.name, up, Matrix.Translation(t.localPosition)@q.to_matrix().to_4x4())); me_ = len(links)-1; mesh = getattr(m, 'shared_mesh', None)
    print(' '*depth+t.name, [round(x, 3) for x in t.localPosition], 'unity-forward(blender axes)', [round(x, 2) for x in q@V((0, 1, 0))], 'collider' if hasattr(m, 'collider') else '', len(mesh.verts) if mesh else '')
    if mesh and hasattr(m, 'renderer') and not hasattr(m, 'collider'):
        b = bpy.data.meshes.new(t.name); b.from_pydata(mesh.verts, [], [x for s in mesh.submeshes for x in s]); u = b.uv_layers.new()
        for l, k in zip(b.loops, u.data): k.uv = mesh.uvs[l.vertex_index][:2]
        b.shade_smooth(); b.normals_split_custom_set_from_vertices([V(n) for n in mesh.normals]); b.materials.append(material(m.renderer))
        ob = bpy.data.objects.new(t.name, b); S.collection.objects.link(ob); objs[t.name] = ob; ob['link'] = me_
        z = [V(v) for v in mesh.verts]; print('   size', [round(max(v[i] for v in z)-min(v[i] for v in z), 3) for i in range(3)])
    for c in m.children: walk(c, depth+1, me_)
walk(mu.obj); print([(m.name, m.shaderName) for m in mu.materials], [(t.name, t.type) for t in mu.textures])
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); S.collection.objects.link(cam); S.camera = cam; cam.data.lens = 78
def parent(ob): up = links[ob['link']][1]; return links[up][0] if up is not None else None
def fit(hide):      # frame each look by itself, whatever its size
    z = [v.co for n, o in objs.items() if n not in hide and parent(o) not in hide for v in o.data.vertices]; mid = V([(max(v[i] for v in z)+min(v[i] for v in z))/2 for i in range(3)])
    return mid, max((v-mid).length for v in z)/(1.15 if 'Blur' in objs else 1.4)
for e, r in ((3.2, (50, 0, 35)), (1.2, (60, 0, -120)), (1.0, (120, 0, 160))):
    l = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); l.data.energy = e; l.data.angle = .15; l.rotation_euler = [math.radians(a) for a in r]; S.collection.objects.link(l)
S.world = bpy.data.worlds.new('w'); S.world.use_nodes = True; S.world.node_tree.nodes['Background'].inputs[0].default_value = (.30, .34, .40, 1)
S.render.engine = 'CYCLES'; S.cycles.samples = 24; S.cycles.use_denoising = True; S.render.resolution_x, S.render.resolution_y = 900, 560; S.view_settings.view_transform = 'Standard'; S.view_settings.exposure = -.35
def pose(yaw=0, pitch=0):       # place every object where its parents put it; guns are turned to face the camera like an engine
    world = []
    for n, up, m in links:
        turn = {'yawTransform': Euler((0, 0, -math.radians(yaw))), 'pitchTransform': Euler((math.radians(pitch), 0, 0))}.get(n, Euler((0, 0, 0)))
        world.append((world[up] if up is not None else (Matrix.Rotation(math.pi, 4, 'Z') if 'cockpit' in sys.argv[4:5] else Matrix.Rotation(-math.pi/2, 4, 'X') if gun is not None else Matrix()))@m@turn.to_matrix().to_4x4())
    for ob in objs.values(): ob.data.transform(world[ob['link']]@Matrix(ob.get('was', Matrix())).inverted()); ob['was'] = [list(r) for r in world[ob['link']]]
pose()
SPIN = 'spin' in sys.argv[4:]      # show the propeller's blurred disc in place of its blades
PROP = tuple(n for n in objs if n.startswith('Blades' if SPIN else 'Blur'))+(('Cylinders', 'CylParts') if SPIN else ('CylBlur',))*('CylBlur' in objs)      # a rotary's cylinders blur too
LOOKS = [('Cowl', 'Keel', 'AltCowl', 'Radiator'), ('Bare', 'AltCowl')]+[('Bare', 'Cowl', 'Keel')]*('AltCowl' in objs)
if 'StraightCowl' in objs: LOOKS = [k+('StraightCowl',) for k in LOOKS]+[('Bare', 'Cowl', 'AltCowl')]
if 'ExtraCowl' in objs: LOOKS = [k+('ExtraCowl', 'SideRadiator') for k in LOOKS]+[('Bare', 'Cowl', 'AltCowl', 'StraightCowl', 'Radiator')]
if any(l[0] == 'RingCowl' for l in links): LOOKS = [k+('RingCowl',) for k in LOOKS]+[('Bare', 'Cowl', 'AltCowl', 'StraightCowl', 'Radiator')]      # the Sabre's ring radiator
if 'Stubs' in objs: LOOKS = [k+('Keel',) for k in LOOKS]+[('Bare', 'Cowl', 'AltCowl', 'StraightCowl', 'Stubs')]      # V-1710: the P-38's nacelle is called Keel and hides the exhaust stubs
if mu.obj.transform.name == 'liberty_pusher': LOOKS = [('Bare',), ('Bare', 'AltCowl'), ('Cowl', 'AltCowl')]      # struts, radiator, bare
LOOKS = [k+PROP for k in LOOKS]      # what to hide for each look
if gun is not None: LOOKS = gun
sheet = Image.new('RGB', (1800, 560*max(2, len(LOOKS)))); T = V((0, 0, 0))
from mathutils import Matrix
for y, hide in enumerate(LOOKS):
    if gun is not None:
        if hide[0] in '-0123456789': pose(*map(float, hide.split(','))); hide = ()
        else: hide = (hide,)
    T, K_ = fit(hide)
    for x, pos in enumerate((T+V((-4.5, 3.1, 6.1))*K_, T+V((5.2, 3.75, -5.2))*K_)):         # world: Y is up in the picture
        for n, ob in objs.items(): ob.hide_render = n in hide or parent(ob) in hide      # a hidden object takes its children along
        d = (T-pos).normalized(); r = d.cross(V((0, 1, 0))).normalized(); u = r.cross(d); cam.matrix_world = Matrix.Translation(pos)@Matrix((r, u, -d)).transposed().to_4x4()
        S.render.filepath = f'/tmp/_p{os.getpid()}_{y}{x}.png'; bpy.ops.render.render(write_still=True); sheet.paste(Image.open(S.render.filepath).convert('RGB'), (x*900, y*560))
sheet.save(out)
