"""Shows a cockpit's paint next to a procedural skin as KSP lights them, before and after paint_shader.py, and designed engines in camouflage. KSP adds light up in gamma colors, so everything here
is kept raw. The body behind the cockpit is its own rear outline drawn straight back, in the picture of the procedural parts. An estimate of KSP's hangar, not a picture from the game.
Usage: python light_preview.py cockpit b26 metallic|specular Disruptive OUT.png          python light_preview.py engines DUMP.json - Disruptive OUT.png     (DUMP.json: plugin/engines/tests/DesignDump.cs)"""
import sys, os, json, re
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE+'/showcase')
import kit, bpy, numpy as np
from kit import V, Matrix
from PIL import Image
import part_skins
what, item, shader, skin, dest = sys.argv[1:6]
W, H = (1000, 640) if what == 'cockpit' else (1000, 430)


def albedo(tex, specular):                # what the recolor part of either shader makes of a skin
    n = f'{kit.PARTS}/{tex}'; out = f'{kit.TMP}/{tex}_{specular}.png'
    if os.path.exists(out): return out
    a = np.asarray(Image.open(n+'_WORN.png').convert('RGBA'), 'f4')/255; M = np.asarray(Image.open(f'{n}_{skin}.png').convert('RGB').resize(a.shape[1::-1], Image.BILINEAR), 'f4')/255
    lum = a[..., :3]@np.array((.22, .707, .071), 'f4'); s = M.sum(2); norm = kit.MEANS[tex, skin][0]*s; user = M@np.array([c[2] for c in part_skins.SKINS[skin][1]], 'f4')/255; mix = np.clip(1-s, 0, 1)
    detail = (lum+1-kit.MEANS[tex, skin][0]-s)*(1-mix)/np.maximum(s, 1e-3) if specular else (lum-norm)*(1-mix); rgb = np.clip(user*(1+detail[..., None]), 0, 1)+mix[..., None]*a[..., :3]
    Image.fromarray((np.clip(np.dstack([rgb, a[..., 3]]), 0, 1)*255+.5).astype('u1')).save(out, compress_level=1); return out


def cloth(skin):                       # the same for the painted objects of designed engines, which wear the procedural parts' pictures
    n = kit.SHAPES+'/kerbach_skin_'
    if skin == 'Default': return n+'worn.png'
    out = f'{kit.TMP}/cloth_{skin}.png'; base = 'linen' if skin == 'Lozenge' else 'bare' if skin == 'Bare' else 'worn'
    a = np.asarray(Image.open(n+base+'.png').convert('RGBA'), 'f4')/255; M = np.asarray(Image.open(f'{n}{skin.lower()}_MASK.png').convert('RGB').resize(a.shape[1::-1], Image.BILINEAR), 'f4')/255
    lum = a[..., :3]@np.array((.22, .707, .071), 'f4'); cols = [c[2] for c in part_skins.SKINS[skin][1]]; rgb = np.clip(M@np.array(cols, 'f4')/255*(1+lum-lum.mean())[..., None], 0, 1)
    Image.fromarray((np.dstack([rgb, a[..., 3]])*255+.5).astype('u1')).save(out, compress_level=1); return out


def lit(name, color, normal, metallic=False, scale=1, clear=False):
    m = bpy.data.materials.new(name); m.use_nodes = True; T = m.node_tree; N, L = T.nodes, T.links; c = kit.image(T, color, True); d = N.new('ShaderNodeBsdfDiffuse'); last = d; pics = [c]
    k = N.new('ShaderNodeVectorMath'); k.operation = 'SCALE'; k.inputs['Scale'].default_value = .779 if metallic else 1; L.new(c.outputs[0], k.inputs[0]); L.new(k.outputs[0], d.inputs[0])
    g = N.new('ShaderNodeBsdfGlossy'); g.inputs['Roughness'].default_value = .84 if metallic else .45; v = .221 if metallic else .03; g.inputs['Color'].default_value = (v, v, v, 1)      # Unity's constants for gamma colors
    if normal: i = kit.image(T, normal, True); pics.append(i); b = N.new('ShaderNodeNormalMap'); L.new(i.outputs[0], b.inputs['Color']); L.new(b.outputs[0], d.inputs['Normal'])
    if scale != 1:
        t, p = N.new('ShaderNodeTexCoord'), N.new('ShaderNodeMapping'); p.inputs['Scale'].default_value = (scale, scale, 1); L.new(t.outputs['UV'], p.inputs[0]); [L.new(p.outputs[0], i.inputs[0]) for i in pics]
    add = N.new('ShaderNodeAddShader'); L.new(d.outputs[0], add.inputs[0]); L.new(g.outputs[0], add.inputs[1]); out = add.outputs[0]
    if clear: x = N.new('ShaderNodeMixShader'); L.new(c.outputs[1], x.inputs[0]); L.new(N.new('ShaderNodeBsdfTransparent').outputs[0], x.inputs[1]); L.new(out, x.inputs[2]); out = x.outputs[0]
    e, x = N.new('ShaderNodeNewGeometry'), N.new('ShaderNodeMixShader'); L.new(e.outputs['Backfacing'], x.inputs[0]); L.new(out, x.inputs[1]); L.new(N.new('ShaderNodeBsdfTransparent').outputs[0], x.inputs[2]); L.new(x.outputs[0], N['Material Output'].inputs[0]); return m


def setup():
    kit.start(W, H, int(os.environ.get('SAMPLES', 32))); S = kit.S; S.view_settings.view_transform = 'Raw'; S.render.film_transparent = False; S.cycles.max_bounces = 1; S.cycles.diffuse_bounces = 0
    bg = S.world.node_tree.nodes['Background']; [S.world.node_tree.links.remove(l) for l in list(bg.inputs[0].links)]; bg.inputs[0].default_value = (.55, .56, .58, 1); bg.inputs[1].default_value = .85
    kit.sun((-.5, -.6, .9), 2.0); kit.sun((.4, .5, .6), .4)
def shoot(out): kit.S.render.filepath = os.path.abspath(out); bpy.ops.render.render(write_still=True)


setup(); P = kit.PARTS
if what == 'cockpit':
    made = {}; old = kit.painted
    def painted(name, color, normal=None, metal=None, clear=None, **k):
        if name in made: return made[name]
        tex = os.path.basename(color).removesuffix('.png'); tex = re.sub('_'+skin+'_c$', '', tex); isSkin = (tex, skin) in kit.MEANS
        made[name] = old(name, color, clear=clear) if clear == 'cut' else lit(name, albedo(tex, shader == 'specular') if isSkin else color, None if clear else normal, isSkin and shader == 'metallic', clear=bool(clear)); return made[name]
    kit.painted = painted; objs = kit.part('Parts/cockpit_'+item, kit.COCKPIT, skin=skin, hide=('Interior',))
    body = next(o for o in objs if o.name == 'Skin'); q = np.array([body.matrix_world@v.co for v in body.data.vertices]); back = q[:, 0].max(); r = q[q[:, 0] > back-.02]; mid = np.array((0, 0, (r[:, 2].max()+r[:, 2].min())/2))
    a = np.arctan2(r[:, 2]-mid[2], r[:, 1]); R = np.hypot(r[:, 2]-mid[2], r[:, 1]); n = 96; bins = np.linspace(-np.pi, np.pi, n+1)[:-1]; o = np.argsort(a); edge = [R[np.argsort(abs((a-b+np.pi) % (2*np.pi)-np.pi))[:6]].max() for b in bins]
    v, nn, uv, t = [], [], [], []; g = np.linspace(0, 3.2, 9); round_ = np.concatenate([[0], np.cumsum([np.hypot(edge[i]*np.cos(bins[i])-edge[(i+1) % n]*np.cos(bins[(i+1) % n]), edge[i]*np.sin(bins[i])-edge[(i+1) % n]*np.sin(bins[(i+1) % n])) for i in range(n)])])
    for x in g:
        for i in range(n+1): b = bins[i % n]; v.append((back+x, edge[i % n]*np.cos(b), mid[2]+edge[i % n]*np.sin(b))); nn.append((0, np.cos(b), np.sin(b))); uv.append((round_[i], -x+.9))
    for j in range(len(g)-1):
        for i in range(n): p = j*(n+1)+i; t += [(p, p+1, p+n+2), (p, p+n+2, p+n+1)]
    f = kit.SHAPES+'/kerbach_skin_'; tube = kit.mesh('Tube', v, nn, uv, t, lit('tube', f+skin.lower()+'.png', f+'bare_NRM.png', scale=.25)); tube.data.flip_normals() if (tube.data.polygons[0].normal@V(nn[0])) < 0 else 0
    kit.camera(None, (-.75, -1, .38), 70); shoot(dest)
else:
    # TOGETHER=1: all engines in one picture, at one scale and side by side; else a picture for each
    D = json.load(open(item)); pics = []; jobs = [D] if 'TOGETHER' in os.environ else [[e] for e in D]; W = int(os.environ.get('WIDTH', W)); H = int(os.environ.get('HEIGHT', H))
    way = dict(front=(-1, -.95, .38), rear=(1, -.95, .38), side=(-.15, -1, .15))[os.environ.get('VIEW', 'front')]
    for job in jobs:
        setup(); objs = []; at = 0; last = 0
        M = {'skin': lit('skin', P+'/kerbach.png' if skin == 'Default' else albedo('kerbach', True), P+'/kerbach_NRM.png'), 'cloth': lit('cloth', cloth(skin), kit.SHAPES+'/kerbach_skin_bare_NRM.png', skin == 'Bare', .25), 'radial': lit('radial', P+'/kerbach_radial.png', None)}
        for k, e in enumerate(job):
            q = np.concatenate([[kit.ksp(a) for a in m['v']] for n, m in e['meshes'].items() if m['v'] and not n.startswith('Bl')]); long_ = np.ptp(q[:, 0]); at += (last+long_)/2+.35 if k else 0; last = long_; mid = (q[:, 0].max()+q[:, 0].min())/2
            for n, m in e['meshes'].items():
                if not m['v'] or n.startswith('Blur') or n.startswith('Bl') and 'TOGETHER' in os.environ: continue
                o = kit.mesh(n, [kit.ksp(a) for a in m['v']], [kit.ksp(a) for a in m['n']], m['uv'], [(a, c, b) for a, b, c in m['t']], M['cloth' if 'Skin' in n else 'radial' if n in ('Cylinders', 'Blades', 'Blades2') else 'skin']); o.location = (at-mid, 0, 0); objs.append(o)
        kit.camera(None, way, 70, [o for o in objs if not o.name.startswith('Bl')]); f = f'{kit.TMP}/{len(pics)}.png'; shoot(f); pics.append(Image.open(f).convert('RGB'))
    w, h = pics[0].size; s = Image.new('RGB', (w*len(pics), h)); [s.paste(p, (w*i, 0)) for i, p in enumerate(pics)]; s.save(dest)
