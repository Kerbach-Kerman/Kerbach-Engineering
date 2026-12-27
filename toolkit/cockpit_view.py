"""Checks a cockpit's interior against its outside and renders the pilot's view. Usage: python cockpit_view.py PARTSDIR id OUT.jpg [degrees to the left] [degrees up]
It places the interior as KSP does (turned half round the line between the part's Y and -Z) and stops if it then does not sit inside the canopy or if the seat does not face the nose with its head to the roof."""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
from mathutils import Vector as V, Quaternion as Q, Matrix
from io_object_mu.mu import Mu
d, id, out = sys.argv[1:4]; yaw, pitch = (float(a) for a in (sys.argv[4:6]+['0', '0'])[:2]); bpy.ops.wm.read_factory_settings(use_empty=True); S = bpy.context.scene
HANG = Matrix(((-1, 0, 0), (0, 0, -1), (0, -1, 0))).to_4x4()      # KSP's Quaternion(0, .7, -.7, 0) in Blender's axes
def mat(tex, cut):
    m = bpy.data.materials.new(tex); m.use_nodes = True; N, K = m.node_tree.nodes, m.node_tree.links; b = N['Principled BSDF']; i = N.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(f'{d}/{tex}.png'); K.new(i.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .6
    g = N.new('ShaderNodeNewGeometry'); mx = N.new('ShaderNodeMixShader'); tr = N.new('ShaderNodeBsdfTransparent'); o = N['Material Output']
    if cut: mth = N.new('ShaderNodeMath'); mth.operation = 'LESS_THAN'; mth.inputs[1].default_value = .5; K.new(i.outputs[1], mth.inputs[0]); mo = N.new('ShaderNodeMath'); mo.operation = 'MAXIMUM'; K.new(mth.outputs[0], mo.inputs[0]); K.new(g.outputs['Backfacing'], mo.inputs[1]); K.new(mo.outputs[0], mx.inputs[0])
    else: i.image.alpha_mode = 'CHANNEL_PACKED'; K.new(g.outputs['Backfacing'], mx.inputs[0])
    K.new(b.outputs[0], mx.inputs[1]); K.new(tr.outputs[0], mx.inputs[2]); K.new(mx.outputs[0], o.inputs[0]); return m
found = {}
def load(f, base, cut):
    mu = Mu().read(f)
    def walk(m, up):
        t = m.transform; w = up@Matrix.Translation(t.localPosition)@Q(t.localRotation).to_matrix().to_4x4(); found[t.name] = w; mesh = getattr(m, 'shared_mesh', None)
        if mesh and hasattr(m, 'renderer') and not hasattr(m, 'collider'):
            q = mu.materials[m.renderer.materials[0]]; tex = mu.textures[q.textureProperties['_MainTex'].index].name.removesuffix('.png'); b = bpy.data.meshes.new(t.name); b.from_pydata(mesh.verts, [], [x for s in mesh.submeshes for x in s]); u = b.uv_layers.new()
            for l, k in zip(b.loops, u.data): k.uv = mesh.uvs[l.vertex_index][:2]
            b.transform(w); b.materials.append(bpy.data.materials.get(tex) or mat(tex, cut)); o = bpy.data.objects.new(t.name, b); S.collection.objects.link(o); found[t.name+'_mesh'] = o
        for c in m.children: walk(c, w)
    walk(mu.obj, base)
load(f'{d}/cockpit_{id}.mu', Matrix(), False); load(f'{d}/cockpit_iva_{id}.mu', HANG, True)
box = lambda o: [(min(v.co[i] for v in o.data.vertices), max(v.co[i] for v in o.data.vertices)) for i in range(3)]
can, shell, seat, eyes = box(found['Canopy_mesh']), box(found['Shell_mesh']), found['Seat'], found['Eyes']; print('canopy', can, '\nshell ', shell)
assert all(a-.02 <= p <= q <= b+.02 for (a, b), (p, q) in zip(can, shell)) or (can[1][0] <= shell[1][0] and shell[1][1] > can[1][1]), 'the interior does not sit under the canopy'      # the floor lies below the canopy
head, look = seat.to_3x3()@V((0, 0, 1)), seat.to_3x3()@V((0, 1, 0)); print('head to', [round(v, 2) for v in head], 'looks to', [round(v, 2) for v in look]); assert head.y < -.99 and look.z > .99, 'the seat is turned wrongly'
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); S.collection.objects.link(cam); S.camera = cam; cam.data.lens = 14; cam.data.clip_start = .02
f = Matrix.Rotation(math.radians(yaw), 3, V((0, -1, 0)))@V((0, 0, 1)); r = f.cross(V((0, -1, 0))).normalized(); f = Matrix.Rotation(math.radians(pitch), 3, r)@f; u = r.cross(f)
cam.matrix_world = Matrix.Translation(eyes.translation)@Matrix((r, u, -f)).transposed().to_4x4()
l = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); l.data.energy = 3; l.rotation_euler = (math.radians(130), 0, math.radians(30)); S.collection.objects.link(l)
p = bpy.data.objects.new('p', bpy.data.lights.new('p', 'POINT')); p.data.energy = 30; p.location = eyes.translation+V((0, -.05, .1)); S.collection.objects.link(p)
S.world = bpy.data.worlds.new('w'); S.world.use_nodes = True; S.world.node_tree.nodes['Background'].inputs[0].default_value = (.45, .62, .85, 1)
S.render.engine = 'CYCLES'; S.cycles.samples = 32; S.cycles.use_denoising = True; S.render.resolution_x, S.render.resolution_y = 900, 560; S.view_settings.view_transform = 'Standard'; S.render.image_settings.file_format = 'JPEG'; S.render.filepath = out; bpy.ops.render.render(write_still=True)
