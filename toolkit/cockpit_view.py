"""Checks a cockpit's view from the seat against its outside and renders both. Usage: python cockpit_view.py PARTSDIR id OUTPREFIX view [view ...]
Put engine:NAME:Y:Z:HIDE+HIDE first to see an engine on the front (the y and z of its lower node from its .cfg, and the looks to hide).
aft:NAME:Y:UP:HIDE+HIDE does the same for an engine behind the cockpit (the y of its upper node, and the height of the cockpit's rear attach point in the cockpit's own measures).
dials:FOLDER lays the working dials over the painted ones. seat:turn,tilt,seat number,lens (1 = the pilot).
Views: front, rear, side (true side view, to lay over a drawing; side:x,width for another middle and width in metres), top, wide:x0,x1 (a true side view from x0 to x1, for a cockpit with its engine), photo:x,side,up,tx,ts,tu,lens (camera and target in the part's metres), seat:left,up (degrees, from the pilot's eyes; a third number = another seat, as 3), seat2:left,up (the second seat's; a gunner looks aft).
It places the interior as KSP does (turned half round the line between the part's Y and -Z) and stops if the furniture then is not where the outside shows it, or if the seat does not face the nose with its head to the roof."""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
from mathutils import Vector as V, Quaternion as Q, Matrix
from io_object_mu.mu import Mu
d, id, out = sys.argv[1:4]; bpy.ops.wm.read_factory_settings(use_empty=True); S = bpy.context.scene
HANG = Matrix(((-1, 0, 0), (0, 0, -1), (0, -1, 0))).to_4x4()      # KSP's Quaternion(0, .7, -.7, 0) in Blender's axes
def mat(tex, clear):
    m = bpy.data.materials.new(tex); m.use_nodes = True; N, K = m.node_tree.nodes, m.node_tree.links; b = N['Principled BSDF']; i = N.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(f'{d}/{tex}.png'); i.image.alpha_mode = 'CHANNEL_PACKED'; K.new(i.outputs[0], b.inputs['Base Color'])
    g = N.new('ShaderNodeNewGeometry'); mx = N.new('ShaderNodeMixShader'); tr = N.new('ShaderNodeBsdfTransparent'); o = N['Material Output']
    if clear: b.inputs['Roughness'].default_value = .06; K.new(i.outputs[1], b.inputs['Alpha'])
    else:
        r = N.new('ShaderNodeMapRange'); r.inputs[3].default_value = .75; r.inputs[4].default_value = .3; K.new(i.outputs[1], r.inputs[0]); K.new(r.outputs[0], b.inputs['Roughness'])
        if os.path.exists(f'{d}/{tex}_NRM.png'): n = N.new('ShaderNodeTexImage'); n.image = bpy.data.images.load(f'{d}/{tex}_NRM.png'); n.image.colorspace_settings.name = 'Non-Color'; nm = N.new('ShaderNodeNormalMap'); K.new(n.outputs[0], nm.inputs['Color']); K.new(nm.outputs[0], b.inputs['Normal'])
    K.new(g.outputs['Backfacing'], mx.inputs[0]); K.new(b.outputs[0], mx.inputs[1]); K.new(tr.outputs[0], mx.inputs[2]); K.new(mx.outputs[0], o.inputs[0]); return m
found = {}; groups = {'out': [], 'in': []}
def load(f, base, key, hide=()):
    mu = Mu().read(f)
    def walk(m, up):
        if m.transform.name in hide: return
        t = m.transform; w = up@Matrix.Translation(t.localPosition)@Q(t.localRotation).to_matrix().to_4x4(); found[key+t.name] = w; mesh = getattr(m, 'shared_mesh', None)
        if mesh and hasattr(m, 'renderer') and not hasattr(m, 'collider'):
            q = mu.materials[m.renderer.materials[0]]; tex = mu.textures[q.textureProperties['_MainTex'].index].name.removesuffix('.png'); b = bpy.data.meshes.new(t.name); b.from_pydata(mesh.verts, [], [x for s in mesh.submeshes for x in s]); u = b.uv_layers.new()
            for l, k in zip(b.loops, u.data): k.uv = mesh.uvs[l.vertex_index][:2]
            b.shade_smooth(); b.normals_split_custom_set_from_vertices([V(n) for n in mesh.normals]); b.transform(w); b.materials.append(bpy.data.materials.get(tex) or mat(tex, 'Translucent' in q.shaderName)); o = bpy.data.objects.new(key+t.name, b); S.collection.objects.link(o); found[key+t.name+'_mesh'] = o; groups[key].append(o)
        for c in m.children: walk(c, w)
    walk(mu.obj, base)
load(f'{d}/cockpit_{id}.mu', Matrix(), 'out'); load(f'{d}/cockpit_iva_{id}.mu', HANG, 'in')
views = sys.argv[4:]
box = lambda o: [f(v.co[i] for v in o.data.vertices) for i in range(3) for f in (min, max)]
for n in ('Office', 'Canopy'): a, b = box(found['out'+n+'_mesh']), box(found['in'+n+'_mesh']); assert max(abs(p-q) for p, q in zip(a, b)) < .002, ('the interior is not where the outside shows it', n, a, b)
seat, eyes = found['inSeat'], found['inEyes']; head, look = seat.to_3x3()@V((0, 0, 1)), seat.to_3x3()@V((0, 1, 0)); assert head.y < -.99 and look.z > .99, 'the seat is turned wrongly'; print('interior and seat are in place')
for k in ('2', '3', '4'):
    if 'inSeat'+k in found: q = found['inSeat'+k].to_3x3(); assert (q@V((0, 0, 1))).y < -.99 and abs((q@V((0, 1, 0))).z) > .99, ('a seat is turned wrongly', k)      # a co-pilot looks ahead, a gunner or navigator aft
sk = box(found['outSkin_mesh']); L = -2*sk[4]      # the rear end; a glazed nose reaches further forward than its skin
if views[0].startswith('engine:'):
    _, n, back, z, hide = views.pop(0).split(':'); load(f'{d}/{n}.mu', Matrix.Translation((0, -float(z), L/2-float(back)))@Matrix.Rotation(math.pi, 4, 'Z'), 'out', hide.split('+'))
if views[0].startswith('aft:'):
    _, n, front, up, hide = views.pop(0).split(':'); load(f'{d}/{n}.mu', Matrix.Translation((0, -float(up), -L/2-float(front)))@Matrix.Rotation(math.pi, 4, 'Z'), 'out', hide.split('+'))
if views[0].startswith('spot:'):                        # a turret on its attach point: spot:defiant_turret:x:up:meshes to hide
    _, n, x_, up, hide = views.pop(0).split(':'); load(f'{d}/{n}.mu', Matrix.Translation((0, -float(up), L/2-float(x_)))@Matrix(((-1, 0, 0), (0, 0, -1), (0, -1, 0))).to_4x4(), 'out', hide.split('+'))
if views[0].startswith('dials:'):                       # working dials as the plugin builds them (plugin/dials/build.sh writes them): dials:folder
    F = views.pop(0)[6:]; V_, U_, T_, tex = [], [], [], None
    for l in open(f'{F}/kerbachCockpit_{id}.txt'):
        q = l.split()
        if q[0] == 'v': x, y, z, a_, b_ = map(float, q[1:]); V_.append((x, z, y)); U_.append((a_, b_))      # Unity's y and z change places
        elif q[0] == 't': i, j, k = map(int, q[1:]); T_.append((i, k, j))
        else: tex = q[0].split('/', 1)[1]
    dm = bpy.data.materials.new('dials'); dm.use_nodes = True; ti = dm.node_tree.nodes.new('ShaderNodeTexImage'); ti.image = bpy.data.images.load(os.path.abspath(f'{d}/../{tex}.png')); bs = dm.node_tree.nodes['Principled BSDF']; bs.inputs['Roughness'].default_value = .7; dm.node_tree.links.new(ti.outputs[0], bs.inputs['Base Color'])
    for key in ('out', 'in'):
        b = bpy.data.meshes.new('dials'); b.from_pydata(V_, [], T_); w = b.uv_layers.new()
        for l, k in zip(b.loops, w.data): k.uv = U_[l.vertex_index]
        b.transform(found[key+'Office']); b.materials.append(dm); o = bpy.data.objects.new(key+'dials', b); S.collection.objects.link(o); groups[key].append(o)
while views[0].startswith('node:'):                      # a gun straight on an attach point of the .cfg, as KSP puts it: node:mg15_ball:front; may be given several times
    import re; _, n, node = views.pop(0).split(':'); k = [float(q) for q in re.search(rf'node_stack_{node} = (.+)', open(f'{d}/cockpit_{id}.cfg').read())[1].split(',')]
    load(f'{d}/{n}.mu', Matrix.Translation((k[0], k[2], k[1]))@V((0, 0, 1)).rotation_difference(V((k[3], k[5], k[4])).normalized()).to_matrix().to_4x4(), 'out', ['TurretDome2'])
at = lambda x, y, z: V((y, -z, L/2-x))
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); S.collection.objects.link(cam); S.camera = cam; cam.data.clip_start = .02
def aim(p, t, up=V((0, -1, 0))): f = (t-p).normalized(); r = f.cross(up).normalized(); cam.matrix_world = Matrix.Translation(p)@Matrix((r, r.cross(f), -f)).transposed().to_4x4()
def sun(e, v, soft=.1): l = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); l.data.energy = e; l.data.angle = soft; l.rotation_euler = V(v).normalized().to_track_quat('Z', 'Y').to_euler(); S.collection.objects.link(l)
sun(3.0, (-.7, -1.2, .5)); sun(.8, (1, -.4, -.6), .5)
p = bpy.data.objects.new('p', bpy.data.lights.new('p', 'POINT')); p.data.energy = 6; p.data.shadow_soft_size = .1; p.location = eyes.translation+V((0, -.02, .2)); S.collection.objects.link(p)
S.world = bpy.data.worlds.new('w'); S.world.use_nodes = True; bg = S.world.node_tree.nodes['Background'].inputs[0]; S.render.engine = 'CYCLES'; S.cycles.samples = 14; S.cycles.use_denoising = True; S.cycles.transparent_max_bounces = 16; S.view_settings.view_transform = 'Standard'; S.render.image_settings.file_format = 'JPEG'; S.render.image_settings.quality = 92; S.render.resolution_x, S.render.resolution_y = 900, 640
for i, v in enumerate(views):
    n, _, a = v.partition(':'); a = [float(q) for q in a.split(',')] if a else []; inside = n in ('seat', 'seat2'); cam.data.type = 'ORTHO' if n in ('side', 'top') else 'PERSP'; bg.default_value = (.42, .56, .74, 1) if inside else (.30, .34, .40, 1); p.hide_render = not inside
    for o in groups['out']: o.hide_render = inside
    for o in groups['in']: o.hide_render = not inside
    if n == 'front': cam.data.lens = 50; aim(at(-1.9, -2.9, 1.75), at(L*.5, 0, .12))
    elif n == 'rear': cam.data.lens = 50; aim(at(L+2.0, -2.7, 1.75), at(L*.5, 0, .12))
    elif n == 'side': m, w = a or (L/2, L*1.12); cam.data.ortho_scale = w; aim(at(m, -5, .1), at(m, 0, .1))
    elif n == 'top': cam.data.ortho_scale = L*1.12; aim(at(L/2, 0, 5), at(L/2, 0, 0), V((1, 0, 0)))
    elif n == 'wide': cam.data.type = 'ORTHO'; cam.data.ortho_scale = a[1]-a[0]; S.render.resolution_x, S.render.resolution_y = 1800, 600; m = (a[0]+a[1])/2; aim(at(m, -5, .1), at(m, 0, .1))
    elif n == 'photo': cam.data.lens = a[6]; aim(at(*a[:3]), at(*a[3:6]))
    else:
        cam.data.lens = a[3] if len(a) > 3 else 18; k = str(int(a[2])) if len(a) > 2 and a[2] > 1 else '2' if n == 'seat2' else ''; eyes = found['inEyes'+k]; aft = found['inSeat'+k].to_3x3()@V((0, 1, 0)); y, t = map(math.radians, a[:2] or (0, 0)); y += math.pi*(aft.z < 0); p.location = eyes.translation+V((0, -.02, .2 if aft.z > 0 else -.2)); f = Matrix.Rotation(y, 3, V((0, -1, 0)))@V((0, 0, 1)); r = f.cross(V((0, -1, 0))).normalized(); aim(eyes.translation, eyes.translation+Matrix.Rotation(t, 3, r)@f)
    S.render.filepath = f'{out}{i}.jpg'; bpy.ops.render.render(write_still=True)
