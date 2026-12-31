"""Paints the skins of the parts with a picture of their own (engine cowls, cockpits) over that picture, and offers them in the game: bare aluminum, olive drab,
dark earth and green, mottled grey, lozenge fabric, the same set as the procedural parts have (skin_paint.py). Only what the recolor mask calls paint changes;
metal, wood, glass, propellers, engines and interiors keep their look.
Usage: python part_skins.py GameData/KerbachEngineering [sheet ...]      (needs bpy, scipy, io_object_mu; no sheet named = all, 'none' = only the .cfg)

A NEW PART joins by itself: give it a recolor file with a KSPTextureSwitch and a recolorable set whose name ends in _Paint, as every engine and cockpit has, then run this script.
Every picture named as _MainTex beside a _MaskTex in KerbachEngineering_Recolor*.cfg is found (guns, tank guns, gear and procedural parts are left out: SKIP).

For each picture NAME this writes NAME_WORN.png (the picture with its paint greyed, faded and dirtied: it carries all light and dark, the colors come from the game)
and NAME_<skin>.png (mask: which of the three colors goes where). Normal and metal maps are the picture's own. All skins can be recolored.
Patterns are laid out in space, not on the picture: every mesh is looked up, each point is placed relative to the joint between engine and cockpit, and one block of noise is
cut by all of them. So nothing is stretched, and a camouflage runs on from a cowl to the cockpit made for it. The shared picture kerbach.png wraps round many
cowls at once and can't do that: its pattern is laid out on the picture and repeats in both directions."""
import sys, os, re, glob, zlib
from multiprocessing import get_context
import numpy as np
from PIL import Image
from scipy import ndimage as nd
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import paint_shader, designer_skins
OUT = sys.argv[1] if len(sys.argv) > 1 else '.'; SKIP = ('Guns', 'Gear', 'Shapes', 'Tank'); NORM = .78        # mean brightness of the paint in _WORN
c = lambda *v: np.array(v, 'f4')/255

# skin: title, main, second and detail color as (name, title, color, shine, metal), all by eye. The names and values that
# shape_sheet.py also has must stay the same as there; a preset that another recolor file defines isn't written again. Never rename a skin: saved craft store it.
OLIVE, EARTH, GREEN = ('olive', 'Olive drab', (92, 88, 66), 40, 0), ('dark_earth', 'Dark earth', (126, 106, 80), 40, 0), ('dark_green', 'Dark green', (76, 84, 66), 40, 0)
PALE, GREY, VIOLET = ('rlm76', 'Light blue-grey', (150, 161, 163), 40, 0), ('rlm74', 'Dark grey-green', (88, 95, 90), 40, 0), ('rlm75', 'Grey-violet', (112, 114, 114), 40, 0)
ALU = [('aluminum', 'Kerbach Aluminum', (170, 172, 174), 168, 235), ('alu_dark', 'Aluminum, darker', (157, 160, 164), 152, 235), ('alu_light', 'Aluminum, lighter', (182, 184, 187), 180, 235)]
LOZ = [('loz_plum', 'Lozenge plum', (84, 70, 82), 25, 0), ('loz_ochre', 'Lozenge ochre', (140, 122, 88), 25, 0), ('loz_blue', 'Lozenge blue', (88, 104, 112), 25, 0)]
SKINS = dict(Bare=('Bare aluminum', ALU), Olive=('Olive drab', [OLIVE, GREEN, EARTH]), Disruptive=('Dark earth and dark green', [EARTH, GREEN, OLIVE]),
             Mottle=('Mottled grey', [PALE, GREY, VIOLET]), Lozenge=('Lozenge fabric', LOZ))
step = lambda a, at, soft: (lambda t: t*t*(3-2*t))(np.clip((a-at)/soft+.5, 0, 1))
norm = lambda n: (n-n.mean())/n.std()


# ---- noise in space: along the aircraft (rearwards from the joint), sideways (both sides alike) and up, in metres
LOW, HIGH = np.array((-4.5, 0, -2.2)), np.array((5.5, 1.8, 2.2)); VOLUME = {}
def space(P, size, seed):               # noise with blots of about this many metres at the points P, mean 0, deviation 1
    key = (size, seed)
    if key not in VOLUME:
        d = max(size*.55, .016); n = np.ceil((HIGH-LOW)/d).astype(int)+1
        VOLUME[key] = d, norm(nd.gaussian_filter(np.random.default_rng(seed).standard_normal(n).astype('f4'), size/d, mode='reflect'))
    d, v = VOLUME[key]; return nd.map_coordinates(v, ((P-LOW)/d).T, order=2, mode='nearest').astype('f4')


# turrets: recolor file, its set, name of their skins, parts, pictures that keep their look (guns)
TURRETS = [('Guns', 'Kerbach_Gun', 'Kerbach_Turret', 'kerbach_defiant_turret|kerbach_hdl151_turret|kerbach_mv3_turret|kerbach_g4m_turret|kerbach_delta_turret|kerbach_bristol_turret|kerbach_pe8_turret|kerbach_edl131_turret|kerbach_twin50_turret|kerbachDesign_ww1_turret|kerbachDesign_interwar_turret|kerbachDesign_ww2early_turret|kerbachDesign_ww2late_turret|kerbachDesign_postwar_turret|kerbachDesign_ww1_remote_turret|kerbachDesign_interwar_remote_turret|kerbachDesign_ww2early_remote_turret|kerbachDesign_ww2late_remote_turret|kerbachDesign_postwar_remote_turret|kerbachDesign_ww1_loader_turret|kerbachDesign_interwar_loader_turret|kerbachDesign_ww2early_loader_turret|kerbachDesign_ww2late_loader_turret|kerbachDesign_postwar_loader_turret', ('kerbach_guns',)),
           ('Guns4', 'Kerbach_Gun4', 'Kerbach_RemoteTurret', 'kerbach_b36_turret', ())]
# places used several times round a part (x, y, width, height in pixels of a 2048 or 4096 wide picture): the pattern there closes on itself, so no seam shows
ROUND = dict(kerbach_domes=(4096, (12, 1892, 1800, 140)), kerbach_turrets=(2048, (12, 384, 900, 90)))


def flat(shape, sy, sx, seed):          # noise on the picture, repeating both ways, blots of sy by sx pixels
    r = np.random.default_rng(seed); return norm(nd.gaussian_filter(r.standard_normal(shape).astype('f4'), (sy, sx), mode='wrap'))


# ---- what is where on a picture
def meshes(mu):
    from mathutils import Matrix, Quaternion as Q
    def walk(m, up):
        t = m.transform; w = up@Matrix.Translation(t.localPosition)@Q(t.localRotation).to_matrix().to_4x4(); me = getattr(m, 'shared_mesh', None)
        if me and hasattr(m, 'renderer') and not hasattr(m, 'collider'):
            tex = mu.textures[mu.materials[m.renderer.materials[0]].textureProperties['_MainTex'].index].name.replace('.png', '').split('/')[-1]
            W = np.array(w); yield t.name, tex, np.array(me.verts)@W[:3, :3].T+W[:3, 3], np.array([q[:2] for q in me.uvs]), np.array([x for s in me.submeshes for x in s])
        for k in m.children: yield from walk(k, w)
    return walk(mu.obj, Matrix())


def places(sheet, S, W=None):
    """Where each point of the picture lies on its part, S pixels high and W wide: (S, W, 3) in metres from the joint, NaN where nothing is."""
    W = W or S
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    import bpy
    from io_object_mu.mu import Mu
    at = np.full((S, W, 3), np.nan, 'f4')
    for f in sorted(glob.glob(OUT+'/Parts/*.cfg')):
        t = open(f).read(); mu = f[:-4]+'.mu'
        if not os.path.exists(mu) or sheet.encode() not in open(mu, 'rb').read(): continue
        if 'guns' in sheet and not any(re.search(r'^\s*name = ('+q[3]+r')\s', t, re.M) for q in TURRETS): continue      # guns that share a turret's picture get no skins
        pit = 'kerbachCockpit_' in t; j = re.search(r'^\s*joint = (.*)', t, re.M) or re.search(r'^\tnode_stack_'+('top' if pit else 'bottom')+' = (.*)', t, re.M)
        nose = not j                                                                    # a cockpit with a closed nose has no joint in front: count from its middle
        if nose: j = re.search(r'^\tnode_stack_bottom = (.*)', t, re.M)
        _, jy, jz = [float(q) for q in j[1].split('//')[0].split(',')[:3]]
        if nose: jy = 0
        for name, tex, v, u, tri in meshes(Mu().read(mu)):
            if tex != sheet or name == 'Canopy': continue                               # frames of a canopy share one swatch
            p = np.stack([jy-v[:, 2], np.abs(v[:, 0]), (jz-v[:, 1]) if pit else (v[:, 1]+jz)], 1); q = np.stack([u[:, 0]*W, (1-u[:, 1])*S], 1)-.5
            for a in tri:
                A, V = q[a], p[a]; x0, y0 = np.maximum(np.floor(A.min(0)), 0).astype(int); x1, y1 = np.minimum(np.ceil(A.max(0)), (W-1, S-1)).astype(int)
                e, g = A[1]-A[0], A[2]-A[0]; det = e[0]*g[1]-e[1]*g[0]
                if abs(det) < 1e-6 or x1 < x0 or y1 < y0: continue
                X, Y = np.meshgrid(np.arange(x0, x1+1), np.arange(y0, y1+1)); X_, Y_ = X-A[0, 0], Y-A[0, 1]; b = (X_*g[1]-Y_*g[0])/det; d = (e[0]*Y_-e[1]*X_)/det
                ok = (b > -.02) & (d > -.02) & (b+d < 1.02); at[Y[ok], X[ok]] = V[0]+b[ok][:, None]*(V[1]-V[0])+d[ok][:, None]*(V[2]-V[0])
    if sheet in ROUND:
        w, box = ROUND[sheet]; x, y, w_, h_ = [round(v*W/w) for v in box]; a = np.arange(x-3, x+w_+3)-x; a = 2*np.pi*a/w_; r = 1.15/2/np.pi      # a quarter of the way round is about 1.15 m
        ring = lambda z: np.stack([r*np.cos(a), .4+r*np.sin(a), np.full_like(a, z)], 1); half = lambda z: abs((space(ring(z), .26, 35) > 0).mean()-.5)
        z0 = min(np.arange(-1.5, 1.5, .1), key=half)                                # where both colors of the camouflage come up
        for j in range(-3, h_+3): at[y+j, x-3:x+w_+3] = ring(z0+.17*j/h_)
    return at


def lozenges(S, w):                     # uneven six-sided patches w pixels wide, five colors (0..4), no two alike touching
    n = round(S/w/5)*5; ny = round(S/w/10)*10; yy, xx = np.mgrid[0:S, 0:S].astype('f4')*(1/w); k = 2*np.pi*w/S
    X = xx*n*w/S+.26*np.sin(k*yy*ny/2+1); Y = yy*ny*w/S+.2*np.sin(k*xx*(n//4)); best = np.full((S, S), 1e9, 'f4'); which = np.zeros((S, S), int)
    for dj in (-1, 0, 1, 2):
        j = np.floor(Y).astype(int)+dj; off = .5*(j % 2)
        for di in (0, 1): i = np.floor(X-off).astype(int)+di; d = (X-i-off)**2+(Y-j)**2; near = d < best; best[near] = d[near]; which[near] = ((i % n)+2*(j % ny))[near]
    return which % 5


def paint(sheet, tex, mask, met):
    """Paints one picture. Returns, for each skin, the paint's mean brightness, metal and shine."""
    a = np.asarray(Image.open(tex+'.png').convert('RGBA'), 'f4')/255; H, B = a.shape[:2]; M = np.asarray(Image.open(mask+'.png').convert('RGB'), 'f4')/255; S, C = M.shape[:2]; red = M[..., 0]
    big = np.asarray(Image.fromarray((red*255).astype('u1')).resize((B, H), Image.BILINEAR), 'f4')/255; lum = a[..., :3]@np.array((.299, .587, .114), 'f4'); mean = (lum*big).sum()/big.sum()
    seed = zlib.crc32(sheet.encode()); shared = sheet == 'kerbach'; k = lum/mean; dark = nd.gaussian_filter(np.clip((1-k)*2.2-.18, 0, 1)*(big > .5), .8); r = np.random.default_rng(seed)
    # every sheet of metal between the seams gets a slightly different tone
    lab, n = nd.label((k > .86) & (big > .9)); size = np.bincount(lab.ravel(), minlength=n+1); tone = r.normal(size=n+1).astype('f4'); tone[size < 900] = 0; tone[0] = 0
    lab = lab*(size[lab] >= 900); near = nd.distance_transform_edt(lab == 0, return_distances=False, return_indices=True); lab = lab[near[0], near[1]]; T = tone[lab]
    light = 1+.045*flat((H, B), 90, 90, seed+1)+.025*flat((H, B), 20, 20, seed+2)+.012*flat((H, B), 1, 1, seed+3)+.035*T+.09*step(flat((H, B), 110, 40, seed+4), .5, 2.4)
    # dirt gathers at the seams and is blown back, which is down the picture
    kern = np.exp(-np.arange(400)/55.); src = dark*np.clip(.6+.7*flat((H, B), 5, 12, seed+5), 0, 2); trail = np.fft.irfft(np.fft.rfft(src, H+400, axis=0)*np.fft.rfft(kern/kern.sum(), H+400)[:, None], H+400, axis=0)[:H]
    grime = np.clip(trail*7, 0, 1)*.20+np.clip(nd.gaussian_filter(dark, 8)*2.5, 0, 1)*.14
    v = np.clip(NORM+(1+(k-1)*1.15)*light*(1-grime)-1, 0, 1); rgb = a[..., :3]*(1-big[..., None])+(v*big)[..., None]
    Image.fromarray((np.clip(np.dstack([rgb, a[..., 3]]), 0, 1)*255+.5).astype('u1')).save(tex+'_WORN.png')
    v = np.asarray(Image.fromarray((v*255).astype('u1')).resize((C, S), Image.BOX), 'f4')/255
    # which color goes where
    L = lab[::H//S, ::B//C]; near = r.integers(0, 3, n+1)[L]
    Z = dict(Bare=[near == i for i in range(3)], Olive=[np.ones((S, C)), np.zeros((S, C)), np.zeros((S, C))])
    if shared:
        h = S//4; F = lambda s, seed: np.tile(flat((h, S), s*S/3.7*1.0, s*S/3.7, seed), (4, 1)); px = S/3.7      # the band goes round about 3.7 m and is about 1.1 m long
    else:
        at = places(sheet, S, C); miss = np.isnan(at[..., 0]); i = nd.distance_transform_edt(miss, return_distances=False, return_indices=True); at = at[i[0], i[1]]; far = nd.distance_transform_edt(miss) > 14
        F = lambda s, seed: np.where(far, -1, space(at.reshape(-1, 3), s, seed).reshape(S, C)); gx = np.linalg.norm(np.diff(at, axis=1), axis=2); gx = gx[(red[:, 1:] > .5) & ~far[:, 1:] & (gx > 1e-4) & (gx < .02)]; px = 1/np.median(gx); print(sheet, 'pixels a metre', round(px*H/S))
    w = step(F(.26, 35)+.12*F(.07, 12), .05, .10); Z['Disruptive'] = [1-w, w, 0*w]
    thick = .45*F(.40, 13); g = np.clip(step(F(.036, 14)+.4*F(.018, 15)+thick, 1.1, 1.6), 0, .88); o = np.clip(step(F(.05, 16)+.35*F(.02, 17)+thick, .85, 1.7), 0, .85); Z['Mottle'] = [(1-g)*(1-o), g, (1-g)*o]
    q = lozenges(max(S, C), .2*px)[:S, :C].copy()
    if sheet in ROUND:                          # patches as large as elsewhere on the part
        n, box = ROUND[sheet]; x, y, w_, h_ = [round(v*C/n) for v in box]; J, I = np.mgrid[-3:h_+3, -3:w_+3]; q[y-3:y+h_+3, x-3:x+w_+3] = lozenges(max(S, C), .2*px)[(J*.17/h_*px).astype(int)+40, (I*1.15/w_*px).astype(int)+40]
    mix = np.array([(1, 0, 0), (0, 1, 0), (0, 0, 1), (.5, 0, .5), (0, .5, .5)])[q]; Z['Lozenge'] = [mix[..., i] for i in range(3)]      # two of the five are mixtures
    metal = np.asarray(Image.open(met+'.png').resize((C, S)), 'f4')/255; res = {}
    for s, z in Z.items():
        z = np.dstack(z).astype('f4')*red[..., None]; Image.fromarray((z*255+.5).astype('u1')).save(f'{tex}_{s}.png')
        res[s] = [','.join([f'{(x*red).sum()/red.sum():.3f}']*3) for x in (v, metal[..., 0], metal[..., 3])]
    return res


def blocks(t, word):                    # every WORD { ... } of a .cfg, with its header
    for m in re.finditer(r'^\s*'+word+r'[^\n{]*\n?\s*\{', t, re.M):
        d, i = 1, m.end()
        while d: d += (t[i] == '{')-(t[i] == '}'); i += 1
        yield t[m.start():i].strip('\n')


def main():
    cfg = ''.join(designer_skins.strip(open(f).read())+'\n' for f in sorted(glob.glob(OUT+'/KerbachEngineering_Recolor*.cfg')) if not any(s in f for s in SKIP)); root = OUT+'/../'
    for file, old, new, who, keep in TURRETS:                                       # their sets are the guns' own; here they become a set of their own in which the guns stay as they are
        b = {k: q for q in blocks(open(f'{OUT}/KerbachEngineering_Recolor_{file}.cfg').read(), 'KSP_TEXTURE_SET') for k in ('Default', 'Paint') if f'name = {old}_{k}\n' in q}; q = b['Paint'].replace(old+'_Paint', new+'_Paint')
        pic = lambda m: re.search(r'_MainTex,(\S+)', m)[1].split('/')[-1]; plain = {pic(m): m for m in blocks(b['Default'], 'MATERIAL')}
        for m in blocks(q, 'MATERIAL'):
            if pic(m) in keep: q = q.replace(m, plain[pic(m)])
        cfg += f'@PART[{who}]\n{{\n\ttextureSet = {new}_Paint\n}}\n{q}\n'
    sets = [b for b in blocks(cfg, 'KSP_TEXTURE_SET') if re.search(r'name = \w+_Paint\s', b)]
    pics = {}
    for b in sets:
        for m in blocks(b, 'MATERIAL'):
            if '_MaskTex' not in m: continue
            g = lambda p: re.search(p+r',(\S+)', m)[1]; pics[g('_MainTex')] = g('_MaskTex'), g('_MetallicGlossMap')
    want = sys.argv[2:]; store = OUT+'/../../toolkit/part_skins_means.txt'; means = {}
    if os.path.exists(store): means = {tuple(l.split()[:2]): l.split()[2:] for l in open(store)}
    name = lambda tex: tex.split('/')[-1]; todo = [(name(tex), root+tex, root+mask, root+met) for tex, (mask, met) in pics.items() if not want or name(tex) in want or (name(tex), 'Bare') not in means]
    with get_context('spawn').Pool(min(4, os.cpu_count() or 1), maxtasksperchild=1) as pool:
        for (n, *_), res in zip(todo, pool.starmap(paint, todo, chunksize=1)): means.update({(n, s): v for s, v in res.items()})
    open(store, 'w').write(''.join(f'{n} {s} {" ".join(v)}\n' for (n, s), v in sorted(means.items())))
    given = ''.join(open(f).read() for f in glob.glob(OUT+'/KerbachEngineering_Recolor*.cfg')); N = ':NEEDS[TexturesUnlimited]'; t = '// Skins of the engine cowls, cockpits and turrets: bare aluminum, olive drab and camouflages, all recolorable. Needs Textures Unlimited and Module Manager; ignored without them.\n// Written by part_skins.py, which also says how a new part joins.\n'
    for p in blocks(cfg, '@PART'):
        m = re.search(r'(\w+)_Paint\s', p); who = re.search(r'@PART\[([^\]]*)\]', p)[1]
        if not m: continue
        has = ':HAS[@MODULE[KSPTextureSwitch]:HAS[#currentTextureSet[Kerbach_Default]]]' if '*' in who else ''      # engines with a picture of their own have been given other sets by now
        t += f'@PART[{who}]{has}:FOR[KerbachEngineeringSkins]{N}\n{{\n\t@MODULE[KSPTextureSwitch]\n\t{{\n'+''.join(f'\t\ttextureSet = {m[1]}_{s}\n' for s in SKINS)+'\t}\n}\n'
    for b in sets:
        for s, (title, cols) in SKINS.items():
            q = re.sub(r'(name = \w+)_Paint', rf'\1_{s}', b, count=1); q = re.sub(r'title = .*', 'title = '+title, q, count=1); q = re.sub(r'KSP_TEXTURE_SET\S*', 'KSP_TEXTURE_SET'+N, q, count=1)
            for m in blocks(b, 'MATERIAL'):
                if '_MaskTex' not in m: continue
                tex = re.search(r'_MainTex,(\S+)', m)[1]; d = means[tex.split('/')[-1], s]; k = re.sub(r'(_MainTex,\S+)', r'\1_WORN', m); k = re.sub(r'_MaskTex,\S+', f'_MaskTex,{tex}_{s}', k)
                for w, v in zip(('_DiffuseNorm', '_MetalNorm', '_SmoothnessNorm'), d): k = re.sub(w+r',\S+', f'{w},{v}', k)
                q = q.replace(m, k if s == 'Bare' else paint_shader.like_ksp(k))       # paint must take the light as on the procedural parts, only bare metal mirrors
            for w, col in zip(('mainColor', 'secondColor', 'detailColor'), cols): q = re.sub(w+r' = \S+', f'{w} = kerbach_{col[0]}', q)
            t += q+'\n'
    for n, title, rgb, shine, metal in {x[0]: x for _, cols in SKINS.values() for x in cols}.values():
        if re.search(rf'KSP_COLOR_PRESET[^{{]*\{{\s*name = kerbach_{n}\s', given): continue
        t += f'KSP_COLOR_PRESET{N}\n{{\n\tname = kerbach_{n}\n\ttitle = {title}\n\tcolor = {rgb[0]},{rgb[1]},{rgb[2]}\n\tspecular = {shine}\n\tmetallic = {metal}\n}}\n'
    open(OUT+'/KerbachEngineering_Skins.cfg', 'w').write(designer_skins.add(t, open(OUT+'/KerbachEngineering_Recolor_Shapes.cfg').read()))


if __name__ == '__main__': main()
