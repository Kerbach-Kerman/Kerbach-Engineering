"""Pictures of the bomb series from the exported files. Usage: python preview_bombs.py BOMBSDIR OUT.jpg [row] [ww1|koi]
Without row: every bomb from behind and from the front, each filling its own frame. With row: all of them side by side at the same scale."""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
from mathutils import Vector as V, Quaternion as Q, Matrix as M
from io_object_mu.mu import Mu
from PIL import Image, ImageDraw, ImageFont
if "ww1" in sys.argv: import ww1_bombs
if "koi" in sys.argv: import koi_bombs
from bombs import BOMBS
D, out, row = sys.argv[1], sys.argv[2], 'row' in sys.argv; bpy.ops.wm.read_factory_settings(use_empty=True); S = bpy.context.scene; mats = {}
def material(t):
    if t not in mats:
        m = mats[t] = bpy.data.materials.new(t); m.use_nodes = True; m.use_backface_culling = True; N, K = m.node_tree.nodes, m.node_tree.links; b = N['Principled BSDF']; i = N.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(os.path.abspath(f'{D}/{t}.png')); b.inputs['Roughness'].default_value = .6; K.new(i.outputs[0], b.inputs['Base Color'])
        g, x, t_ = N.new('ShaderNodeNewGeometry'), N.new('ShaderNodeMixShader'), N.new('ShaderNodeBsdfTransparent'); K.new(g.outputs['Backfacing'], x.inputs[0]); K.new(b.outputs[0], x.inputs[1]); K.new(t_.outputs[0], x.inputs[2]); K.new(x.outputs[0], N['Material Output'].inputs[0])      # back faces are invisible, as in KSP
    return mats[t]
def load(n):
    mu = Mu().read(f'{D}/bomb_{n}.mu'); o = next(c for c in mu.obj.children if c.transform.name == 'Bomb'); k = o.shared_mesh; b = bpy.data.meshes.new(n); b.from_pydata(k.verts, [], [x for s in k.submeshes for x in s]); u = b.uv_layers.new()
    for l, w in zip(b.loops, u.data): w.uv = k.uvs[l.vertex_index][:2]
    b.shade_smooth(); b.normals_split_custom_set_from_vertices([V(q) for q in k.normals]); b.materials.append(material(mu.textures[0].name.removesuffix('.png'))); ob = bpy.data.objects.new(n, b); S.collection.objects.link(ob); return ob
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); S.collection.objects.link(cam); S.camera = cam; cam.data.lens = 85
for e, r in ((3.2, (50, 0, 35)), (1.2, (60, 0, -120)), (1.0, (120, 0, 160))): l = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); l.data.energy = e; l.data.angle = .15; l.rotation_euler = [math.radians(a) for a in r]; S.collection.objects.link(l)
S.world = bpy.data.worlds.new('w'); S.world.use_nodes = True; S.world.node_tree.nodes['Background'].inputs[0].default_value = (.30, .34, .40, 1); S.render.engine = 'CYCLES'; S.cycles.samples = 16; S.cycles.use_denoising = True; S.view_settings.view_transform = 'Standard'; S.view_settings.exposure = -.35; S.render.image_settings.file_format = 'JPEG'; S.render.image_settings.quality = 92
def shot(obs, look, path, w, h, pad=1.04):
    S.render.resolution_x, S.render.resolution_y = w, h; cam.data.type = 'ORTHO'; cam.rotation_euler = V(look).to_track_quat('-Z', 'Y').to_euler(); r = cam.rotation_euler.to_matrix().transposed(); P = [r@(o.matrix_world@v.co) for o in obs for v in o.data.vertices]
    lo, hi = ([f(p[i] for p in P) for i in range(3)] for f in (min, max)); cam.data.ortho_scale = pad*max(hi[0]-lo[0], (hi[1]-lo[1])*w/h); cam.location = r.transposed()@V(((lo[0]+hi[0])/2, (lo[1]+hi[1])/2, hi[2]+5)); S.render.filepath = path; bpy.ops.render.render(write_still=True)
font = ImageFont.truetype(os.path.dirname(os.path.abspath(__file__))+'/SairaStencilOne-Regular.ttf', 26); names = list(BOMBS); obs = {n: load(n) for n in names}
if row:
    x = 0
    if 'sc250' in names and os.path.exists(D+'/bomb_anm64.mu'): names.insert(names.index('sc250'), 'anm64'); obs['anm64'] = load('anm64')
    for n in names: o = obs[n]; r = max(abs(v.co.x) for v in o.data.vertices); x += r; o.location = (x, max(v.co.y for v in o.data.vertices)*-1, r); x += r+.22
    bpy.context.view_layer.update(); shot([obs[n] for n in names], (-.25, -.8, -.75), out, 2000, 1000)
else:
    W, H = 640, 360; sheet = Image.new('RGB', (W*4, H*((len(names)+1)//2)))
    for i, n in enumerate(names):
        for o in obs.values(): o.hide_render = o.name != n
        for j, look in enumerate(((-.9, .55, -.5), (-.75, -.75, -.45))): shot([obs[n]], look, '/tmp/shot.jpg', W, H); im = Image.open('/tmp/shot.jpg'); ImageDraw.Draw(im).text((14, 10), BOMBS[n]['short'] if j == 0 else '', 'white', font); sheet.paste(im, (W*(i % 2*2+j), H*(i//2)))
    sheet.save(out, quality=90)
