"""Shows skins on the models as Textures Unlimited colors them (its recolor formula is worked out here). Usage: python skins_preview.py GameData/KerbachEngineering OUT.jpg skin[,skin...] item [item ...]
An item is an engine, a cockpit, or ENGINE+COCKPIT joined, then what to hide of the engine: merlin+spitfire:Bare,AltCowl,StraightCowl    One row per skin, one column per item. 'Paint' is not a skin here."""
import sys, os, re
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
OUT, dest, skins, items = sys.argv[1], sys.argv[2], sys.argv[3].split(','), sys.argv[4:]; sys.argv = [sys.argv[0], OUT]
import bpy, numpy as np
from mathutils import Matrix, Vector as V
from PIL import Image
from io_object_mu.mu import Mu
import part_skins as ps
bpy.ops.wm.read_factory_settings(use_empty=True); S = bpy.context.scene; P = OUT+'/Parts/'; T = os.environ.get('TMPDIR', '/tmp')+f'/_skins{os.getpid()}_'; W, H = 860, 470
means = {tuple(l.split()[:2]): [float(q.split(',')[0]) for q in l.split()[2:]] for l in open(os.path.dirname(os.path.abspath(__file__))+'/part_skins_means.txt')}
def picture(tex, skin):                 # color and shine, metal: what the shader makes of them
    n = P+tex; a = np.asarray(Image.open(n+('_WORN.png' if (tex, skin) in means else '.png')).convert('RGBA'), 'f4')/255
    if (tex, skin) not in means: m = np.zeros(a.shape[:2], 'f4'); rgb, sh = a[..., :3], a[..., 3]*.7
    else:
        q = lambda f, mode: np.asarray(Image.open(f).convert(mode).resize(a.shape[1::-1], Image.BILINEAR), 'f4')/255
        M, E = q(f'{n}_{skin}.png', 'RGB'), q(n+'_MET.png', 'RGBA'); mix = np.clip(1-M.sum(2), 0, 1); lum = a[..., :3]@np.array((.299, .587, .114), 'f4'); cols = ps.SKINS[skin][1]; nd, nm, ns = means[tex, skin]
        f = lambda x, mean, user: np.clip(user*(1+(x-mean*M.sum(2))*(1-mix)), 0, 1)+mix*x
        rgb = np.dstack([f(lum, nd, M@np.array([c[2][i]/255 for c in cols], 'f4')) if 0 else np.clip((M@np.array([c[2][i]/255 for c in cols], 'f4'))*(1+(lum-nd*M.sum(2))*(1-mix)), 0, 1)+mix*a[..., i] for i in range(3)])
        m = f(E[..., 0], nm, M@np.array([c[4]/255 for c in cols], 'f4')); sh = f(E[..., 3], ns, M@np.array([c[3]/255 for c in cols], 'f4'))
    for x, k in ((np.dstack([rgb, sh]), 'c'), (m, 'm')): Image.fromarray((np.clip(x, 0, 1)*255).astype('u1')).save(f'{T}{tex}_{skin}_{k}.png', compress_level=1)
def mat(tex, skin, clear):
    k = tex+'_'+skin; m = bpy.data.materials.get(k)
    if m: return m
    m = bpy.data.materials.new(k); m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links; b = N['Principled BSDF']
    def im(f, raw): i = N.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(os.path.abspath(f)); i.image.alpha_mode = 'CHANNEL_PACKED'; i.image.colorspace_settings.name = 'Non-Color' if raw else 'sRGB'; return i
    if clear: i = im(P+tex+'.png', 0); L.new(i.outputs[0], b.inputs['Base Color']); L.new(i.outputs[1], b.inputs['Alpha']); b.inputs['Roughness'].default_value = .06; return m
    picture(tex, skin); i = im(f'{T}{tex}_{skin}_c.png', 0); L.new(i.outputs[0], b.inputs['Base Color']); s = N.new('ShaderNodeMath'); s.operation = 'SUBTRACT'; s.inputs[0].default_value = .95; L.new(i.outputs[1], s.inputs[1]); L.new(s.outputs[0], b.inputs['Roughness'])
    L.new(im(f'{T}{tex}_{skin}_m.png', 1).outputs[0], b.inputs['Metallic'])
    if os.path.exists(P+tex+'_NRM.png'): n = N.new('ShaderNodeNormalMap'); L.new(im(P+tex+'_NRM.png', 1).outputs[0], n.inputs['Color']); L.new(n.outputs[0], b.inputs['Normal'])
    g = N.new('ShaderNodeNewGeometry'); x = N.new('ShaderNodeMixShader'); L.new(g.outputs['Backfacing'], x.inputs[0]); L.new(b.outputs[0], x.inputs[1]); L.new(N.new('ShaderNodeBsdfTransparent').outputs[0], x.inputs[2]); L.new(x.outputs[0], N['Material Output'].inputs[0]); return m
def load(n, hide):                      # in metres from the joint: x back, y to the right, z up, as in part_skins.places
    t = open(P+n+'.cfg').read(); pit = 'kerbachCockpit_' in t; j = re.search(r'^\s*joint = (.*)', t, re.M) or re.search(r'^\tnode_stack_'+('top' if pit else 'bottom')+' = (.*)', t, re.M); _, jy, jz = [float(q) for q in (j[1] if j else '0,0,0').split('//')[0].split(',')[:3]]; s = -1 if pit else 1
    mu = Mu().read(P+n+'.mu'); clear = {mu.textures[q.textureProperties['_MainTex'].index].name.removesuffix('.png') for q in mu.materials if 'Translucent' in q.shaderName or 'Alpha' in q.shaderName}; out = []
    for name, tex, v, u, tri in ps.meshes(mu):
        if name in hide or name.startswith('Blur') or name == 'CylBlur': continue
        q = np.stack([jy-v[:, 2], -s*v[:, 0], s*v[:, 1]+jz], 1); q = np.stack([v[:, 1], -v[:, 0], v[:, 2]], 1) if n.endswith('_turret') else q; b = bpy.data.meshes.new(name); b.from_pydata(q.tolist(), [], tri.tolist()); uv = b.uv_layers.new(); uv.data.foreach_set('uv', u[tri.ravel()].ravel().astype('f4')); b.shade_smooth()
        b.materials.append(None); o = bpy.data.objects.new(name, b); S.collection.objects.link(o); o['tex'] = tex; o['clear'] = tex in clear; out.append(o)
    return out
S.render.engine = 'CYCLES'; S.cycles.samples = 12; S.cycles.use_denoising = True; S.cycles.max_bounces = 3; S.cycles.transparent_max_bounces = 12; S.render.resolution_x, S.render.resolution_y = W, H; S.view_settings.view_transform = 'Standard'
S.world = bpy.data.worlds.new('w'); S.world.use_nodes = True; N, L = S.world.node_tree.nodes, S.world.node_tree.links; g = N.new('ShaderNodeTexGradient'); m = N.new('ShaderNodeMapping'); tc = N.new('ShaderNodeTexCoord'); r = N.new('ShaderNodeValToRGB')      # sky over ground, for the metal to mirror
m.inputs['Rotation'].default_value = (0, np.pi/2, 0); m.inputs['Location'].default_value = (.5, 0, 0); m.inputs['Scale'].default_value = (.5, .5, .5); L.new(tc.outputs['Generated'], m.inputs[0]); L.new(m.outputs[0], g.inputs[0]); L.new(g.outputs[0], r.inputs[0]); L.new(r.outputs[0], N['Background'].inputs[0])
e = r.color_ramp.elements; e[0].position, e[0].color = 0.40, (.62, .72, .85, 1); e[1].position, e[1].color = .56, (.16, .16, .15, 1)
for p, d, z in ((2.6, (.3, .8, 1.2), .05), (.8, (-1, .6, .2), .6)): l = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); l.data.energy = p; l.data.angle = z; l.rotation_euler = V(d).to_track_quat('Z', 'Y').to_euler(); S.collection.objects.link(l)
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); S.collection.objects.link(cam); S.camera = cam; cam.data.lens = 70; sheet = Image.new('RGB', (W*len(items), H*len(skins)))
for x, it in enumerate(items):
    names, _, hide = it.partition(':'); hide = hide.split(','); obs = []
    for n in names.split('+'): obs += load(n if os.path.exists(P+n+'.cfg') else 'cockpit_'+n, hide)
    A = np.concatenate([np.array([v.co for v in o.data.vertices]) for o in obs if o.name[:6] not in ('Blades',)]); lo, hi = A.min(0), A.max(0); mid = V((lo+hi)/2); size = max((hi-lo)[0], (hi-lo)[2]*1.7, (hi-lo)[1]*1.7)
    pos = mid+V((-.62, 1.0, .42)).normalized()*size*2.25; f = (mid-pos).normalized(); a = f.cross(V((0, 0, 1))).normalized(); cam.matrix_world = Matrix.Translation(pos)@Matrix((a, a.cross(f), -f)).transposed().to_4x4()
    for y, k in enumerate(skins):
        for o in obs: o.data.materials[0] = mat(o['tex'], k, o['clear'])
        S.render.filepath = T+'r.png'; bpy.ops.render.render(write_still=True); sheet.paste(Image.open(T+'r.png').convert('RGB'), (x*W, y*H))
    for o in obs: bpy.data.objects.remove(o)
sheet.save(dest, quality=90); [os.remove(f) for f in __import__('glob').glob(T+'*')]
