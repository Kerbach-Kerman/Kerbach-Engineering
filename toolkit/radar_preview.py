"""Pictures of the radars from the exported files, back faces hidden as in KSP. Usage: python radar_preview.py RADARSDIR OUT.jpg id[:view][:hide=Object][:turn=Object,degrees,axis] ... [cols=4] [size=640x560]
view = front, back, side (nose radars: left side, nose to the right) or a direction x,y,z in KSP's axes that the camera looks along. A 1.8 m figure stands beside every ground radar.
Also takes the parts of sams.py from ../Missiles: a stand is shown with its missile on it, unless hide=rocket_1."""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
from mathutils import Vector as V, Quaternion as Q, Matrix as M
from io_object_mu.mu import Mu
from PIL import Image, ImageDraw, ImageFont
from radars import RADARS
from sams import SAMS
D, out = sys.argv[1:3]; opt = dict(a.split('=') for a in sys.argv[3:] if a[:5] in ('cols=', 'size=')); shots = [a for a in sys.argv[3:] if a[:5] not in ('cols=', 'size=')]; cols = int(opt.get('cols', 4)); W, H = map(int, opt.get('size', '640x560').split('x'))
bpy.ops.wm.read_factory_settings(use_empty=True); S = bpy.context.scene; mats = {}
def material(t, cut, D=D):
    if t not in mats:
        m = mats[t] = bpy.data.materials.new(t); m.use_nodes = True; N, K = m.node_tree.nodes, m.node_tree.links; b = N['Principled BSDF']; i = N.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(os.path.abspath(f'{D}/{t}.png')); b.inputs['Roughness'].default_value = .65; K.new(i.outputs[0], b.inputs['Base Color'])
        g, x, t_ = N.new('ShaderNodeNewGeometry'), N.new('ShaderNodeMixShader'), N.new('ShaderNodeBsdfTransparent'); f = g.outputs['Backfacing']
        if cut: q = N.new('ShaderNodeMath'); q.operation = 'LESS_THAN'; q.inputs[1].default_value = .3; K.new(i.outputs[1], q.inputs[0]); w = N.new('ShaderNodeMath'); w.operation = 'MAXIMUM'; K.new(q.outputs[0], w.inputs[0]); K.new(f, w.inputs[1]); f = w.outputs[0]
        K.new(f, x.inputs[0]); K.new(b.outputs[0], x.inputs[1]); K.new(t_.outputs[0], x.inputs[2]); K.new(x.outputs[0], N['Material Output'].inputs[0])
    return mats[t]
def load(n, hide, turn, at=M()):
    here = D if n in RADARS else D+'/../Missiles'; mu = Mu().read(f"{here}/{'radar_' if n in RADARS else ''}{n}.mu"); obs = []
    def walk(m, up):
        t = m.transform; w = up@M.Translation(t.localPosition)@Q(t.localRotation).to_matrix().to_4x4()
        for name, a, axis in turn:
            if t.name == name: w = w@M.Rotation(math.radians(float(a)), 4, axis.upper())
        if t.name in hide: return
        if t.name == 'rocket_1': obs.extend(load(n.removesuffix('_stand'), hide, [], w))
        k = getattr(m, 'shared_mesh', None)
        if k and hasattr(m, 'renderer') and not hasattr(m, 'collider'):
            q = mu.materials[m.renderer.materials[0]]; b = bpy.data.meshes.new(t.name); b.from_pydata(k.verts, [], [x for s in k.submeshes for x in s]); u = b.uv_layers.new()
            for l, z in zip(b.loops, u.data): z.uv = k.uvs[l.vertex_index][:2]
            b.shade_smooth(); b.normals_split_custom_set_from_vertices([V(v) for v in k.normals]); b.materials.append(material(mu.textures[q.textureProperties['_MainTex'].index].name.removesuffix('.png'), 'Cutoff' in q.shaderName, here)); o = bpy.data.objects.new(t.name, b); o.matrix_world = w; S.collection.objects.link(o); obs.append(o)
        for c in m.children: walk(c, w)
    walk(mu.obj, at); return obs
def figure(x):
    m = bpy.data.materials.new('man'); m.use_nodes = True; m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.7, .25, .08, 1); r = []
    for z, d, h in ((.75, .42, 1.5), (1.65, .26, .3)): bpy.ops.mesh.primitive_cylinder_add(radius=d/2, depth=h, location=(x, 0, z)); o = bpy.context.object; o.data.materials.append(m); r.append(o)
    return r
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); S.collection.objects.link(cam); S.camera = cam
for e, r in ((3.4, (50, 0, 35)), (1.4, (60, 0, -120)), (.8, (120, 0, 160))): l = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); l.data.energy = e; l.data.angle = .1; l.rotation_euler = [math.radians(a) for a in r]; S.collection.objects.link(l)
S.world = bpy.data.worlds.new('w'); S.world.use_nodes = True; S.world.node_tree.nodes['Background'].inputs[0].default_value = (.42, .52, .64, 1); S.render.engine = 'CYCLES'; S.cycles.samples = 12; S.cycles.transparent_max_bounces = 40; S.cycles.use_denoising = True; S.view_settings.view_transform = 'Standard'; S.view_settings.exposure = -.3; S.render.image_settings.file_format = 'JPEG'; S.render.image_settings.quality = 93; S.render.resolution_x, S.render.resolution_y = W, H
font = ImageFont.truetype(os.path.dirname(os.path.abspath(__file__))+'/SairaStencilOne-Regular.ttf', 24); sheet = Image.new('RGB', (W*cols, H*math.ceil(len(shots)/cols)))
for i, a in enumerate(shots):
    n, *more = a.split(':'); ground = RADARS[n]['kind'] == 'ground' if n in RADARS else n.endswith('_stand'); view = next((m for m in more if '=' not in m), 'front'); hide = [h for m in more if m.startswith('hide=') for h in m[5:].split(',')]; turn = [m[5:].split(',') for m in more if m.startswith('turn=')]
    obs = load(n, hide, turn); obs += figure(max((o.matrix_world@v.co).x for o in obs for v in o.data.vertices)*.75+.8) if ground else []; bpy.context.view_layer.update()
    look = (dict(front=(-.55, -.12, -.8), back=(.6, -.2, .8), side=(-1, 0, 0)) if ground else dict(front=(-.55, -.7, .45), back=(-.6, .6, .4), side=(-1, 0, 0))).get(view) or tuple(map(float, view.split(',')))
    d = V((look[0], look[2], look[1])).normalized(); up = V((0, 0, 1)) if ground else V((0, -1, 0)); z = -d; x = up.cross(z).normalized(); R = M((x, z.cross(x), z)).transposed(); P = [R.transposed()@(o.matrix_world@v.co) for o in obs for v in o.data.vertices]
    lo, hi = ([f(p[k] for p in P) for k in range(3)] for f in (min, max)); cam.data.type, cam.data.sensor_fit = 'ORTHO', 'HORIZONTAL'; cam.data.ortho_scale = 1.08*max(hi[0]-lo[0], (hi[1]-lo[1])*W/H); cam.data.clip_end = 500; cam.matrix_world = M.Translation(R@V(((lo[0]+hi[0])/2, (lo[1]+hi[1])/2, hi[2]+5)))@R.to_4x4(); S.render.filepath = '/tmp/radar_shot.jpg'; bpy.ops.render.render(write_still=True)
    im = Image.open('/tmp/radar_shot.jpg'); ImageDraw.Draw(im).text((12, 8), (RADARS[n]['short'] or RADARS[n]['title']) if n in RADARS else SAMS[n]['short'] if n in SAMS else SAMS[n.removesuffix('_stand')]['stand'], 'white', font); sheet.paste(im, (W*(i % cols), H*(i//cols)))
    for o in obs: bpy.data.objects.remove(o)
sheet.save(out, quality=90)
