"""Shows the weapons' paint choices as Textures Unlimited colors them. Usage: python weapon_preview.py GameData/KerbachEngineering OUT.jpg [part ...]       One row per choice, one column per part."""
import sys, os, re, glob
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
OUT, dest, want = sys.argv[1], sys.argv[2], sys.argv[3:]; sys.argv = sys.argv[:2]
import bpy, numpy as np
from mathutils import Matrix, Vector as V
from PIL import Image, ImageDraw
from io_object_mu.mu import Mu
import part_skins as ps, weapon_skins as ws
want = want or 'kerbachBomb_anm64 kerbachBomb_sc250 kerbachBomb_type99 kerbachBomb_hc4000 kerbachRocket_hvar kerbachRocket_wgr21 kerbachTorpedo_mark13 kerbachTorpedo_type91 kerbachAmmo_50cal'.split(); W, H = 380, 240; T = os.environ.get('TMPDIR', '/tmp')+f'/_w{os.getpid()}_'
bpy.ops.wm.read_factory_settings(use_empty=True); S = bpy.context.scene; S.render.engine = 'CYCLES'; S.cycles.samples = 12; S.cycles.use_denoising = True; S.cycles.max_bounces = 3; S.render.resolution_x, S.render.resolution_y = W, H; S.view_settings.view_transform = 'Standard'
S.world = bpy.data.worlds.new('w'); S.world.use_nodes = True; S.world.node_tree.nodes['Background'].inputs[0].default_value = (.45, .5, .56, 1)
for p, d in ((2.6, (.3, .8, 1.2)), (.8, (-1, .6, .2))): l = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); l.data.energy = p; l.rotation_euler = V(d).to_track_quat('Z', 'Y').to_euler(); S.collection.objects.link(l)
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); S.collection.objects.link(cam); S.camera = cam; cam.data.lens = 70
means = {l.split()[0]: [float(x) for x in l.split()[1:]] for l in open(os.path.dirname(os.path.abspath(__file__))+'/weapon_skins_means.txt')}
colors = {n: ([float(x) for x in c.split(',')], float(s), float(m)) for f in glob.glob(OUT+'/*.cfg') for n, c, s, m in re.findall(r'name = kerbach_(\w+)\s+title = [^\n]*\s+color = ([\d., ]+?)\s+specular = (\d+)\s+metallic = (\d+)', open(f).read())}
def mat(path, skin):
    net = path.endswith('_cut'); k = path[-40:]+str(skin); m = bpy.data.materials.get(k)
    if m: return m
    m = bpy.data.materials.new(k); m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links; b = N['Principled BSDF']; a = np.asarray(Image.open(path+('_'+skin[0]+'.png' if skin and net else '_WORN.png' if skin else '.png')).convert('RGB'), 'f4')/255; metal, shine = 0, .3
    if skin and not net:
        c, s, me = colors[skin[2]]; q = np.asarray(Image.open(path+'_COAT.png').getchannel(0).resize(a.shape[1::-1]), 'f4')[..., None]/255; lum = (a@np.array((.299, .587, .114), 'f4'))[..., None]; a = np.array(c, 'f4')/255*q*(1+(lum-means[path.split('/')[-1]][0]*q)*q)+a*(1-q); metal, shine = me/255, s/255
    if net: a = np.dstack([a, np.asarray(Image.open(path+'.png'), 'f4')[..., 3]/255 > .3])
    f = f'{T}{len(bpy.data.materials)}.png'; Image.fromarray((np.clip(a, 0, 1)*255).astype('u1')).save(f, compress_level=1); i = N.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(f); L.new(i.outputs[0], b.inputs['Base Color']); net and L.new(i.outputs[1], b.inputs['Alpha']); b.inputs['Metallic'].default_value = metal*.8; b.inputs['Roughness'].default_value = .9-.7*shine; return m
rows = [None]+ws.SKINS; sheet = Image.new('RGB', (W*len(want), H*len(rows))); where = {}
for f in glob.glob(OUT+'/*/*.cfg'):
    for p in ps.blocks(open(f).read(), 'PART'):
        n, m = (re.search(r'^\s*'+w+r' = (\S+)', p, re.M) for w in ('name', 'model'))
        if n and m: where[n[1]] = m[1]
for x, n in enumerate(want):
    obs = []
    for name, tex, v, u, tri in ps.meshes(Mu().read(f'{OUT}/../{where[n]}.mu')):
        if name.startswith(('Blur', 'Flash', 'Smoke')): continue
        b = bpy.data.meshes.new(name); b.from_pydata((np.stack([v[:, 1], -v[:, 0], v[:, 2]], 1) if n.startswith(('kerbachAmmo', 'kerbachRadar')) else np.stack([-v[:, 1], v[:, 0], v[:, 2]], 1)).tolist(), [], tri.tolist()); uv = b.uv_layers.new(); uv.data.foreach_set('uv', u[tri.ravel()].ravel().astype('f4')); b.shade_smooth(); b.materials.append(None)
        o = bpy.data.objects.new(name, b); S.collection.objects.link(o); o['tex'] = f'{OUT}/../{os.path.dirname(where[n])}/{tex}'; o['keep'] = name in ws.KEEP; obs.append(o)
    A = np.concatenate([np.array([v.co for v in o.data.vertices]) for o in obs]); lo, hi = A.min(0), A.max(0); mid = V((lo+hi)/2); size = np.linalg.norm(hi-lo)*.95; pos = mid+V((-.62, 1.0, .42)).normalized()*size*(3 if 'Radar' in n else 2.0); f = (mid-pos).normalized(); a = f.cross(V((0, 0, 1))).normalized(); cam.matrix_world = Matrix.Translation(pos)@Matrix((a, a.cross(f), -f)).transposed().to_4x4()
    for y, k in enumerate(rows):
        for o in obs: o.data.materials[0] = mat(o['tex'], None if o['keep'] else k)
        S.render.filepath = T+'r.png'; bpy.ops.render.render(write_still=True); sheet.paste(Image.open(T+'r.png').convert('RGB'), (x*W, y*H)); x or ImageDraw.Draw(sheet).text((8, y*H+6), k[1] if k else 'Original', fill='white', font_size=20)
    for o in obs: bpy.data.objects.remove(o)
sheet.save(dest, quality=88); [os.remove(f) for f in glob.glob(T+'*')]
