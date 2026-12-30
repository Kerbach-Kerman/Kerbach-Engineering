"""Paint choices for bombs, rockets, torpedoes, guided weapons, radars and ammo boxes: olive drab, dark green, light blue-grey, desert tan, white and bare aluminum, all recolorable.
Usage: python weapon_skins.py GameData/KerbachEngineering [picture ...]      (needs bpy, scipy, io_object_mu)

A NEW WEAPON joins by itself: every part whose name starts as in KINDS is found, with the picture its model uses. Run this again when a part or a picture is added or changes.
For each picture NAME this writes NAME_WORN.png (the coat of paint in neutral grey, everything else as it was), NAME_COAT.png (mask: red = coat) and NAME_MET.png (metal, shine),
and for all of them ../KerbachEngineering_Skins_Weapons.cfg. Stripes, stencils, bolts, black noses, red practice heads, wood and propellers keep their own colors: the coat is
found on the picture as the large areas of one color that are not yellow, red, brown or black.
Pictures made of strips that repeat along a beam (radars) have no pieces to go by: there every strip is coat except the colors in BARE and black. A see-through picture NAME_cut (lattice) can't
be recolored by Textures Unlimited, so it gets one ready colored picture per choice, NAME_cut_Olive.png and so on, and keeps that color when the player changes the paint by hand."""
import sys, os, re, glob
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage as nd
from scipy.sparse import coo_matrix, csgraph
KINDS = 'kerbachBomb_', 'kerbachRocket_', 'kerbachTorpedo_', 'kerbachAmmo_', 'kerbachMissile_', 'kerbachRadar_', 'kerbachSight_'; KEEP = ('Prop1', 'Prop2', 'Dish'); NORM = .75; BARE = (132, 134, 134), (128, 104, 74)      # steel, wood
# set, title, color preset; never rename a set, saved craft store it. TAN is the only preset defined here
SKINS = [('Olive', 'Olive drab', 'olive'), ('Green', 'Dark green', 'dark_green'), ('Grey', 'Light blue-grey', 'rlm76'), ('Tan', 'Desert tan', 'desert_tan'), ('White', 'White', 'offwhite'), ('Bare', 'Bare aluminum', 'aluminum')]
TAN = (164, 142, 104)


def islands(uvs, W, H):
    """The pieces of the unwrapped models on the picture, each with its own number: a coat never runs on from one piece to the next."""
    im = Image.new('I', (W, H)); d = ImageDraw.Draw(im); n = 0
    for uv, tri in uvs:
        _, at = np.unique(np.round(uv*4096).astype(int), axis=0, return_inverse=True); at = at.ravel()[tri]; k = csgraph.connected_components(coo_matrix((np.ones(2*len(at)), (np.r_[at[:, 0], at[:, 1]], np.r_[at[:, 1], at[:, 2]])), shape=(at.max()+1,)*2), directed=False)[1]
        for t, j in zip(tri, at[:, 0]): d.polygon([(float(x)*W, (1-float(y))*H) for x, y in uv[t]], fill=int(n+1+k[j]))
        n += k.max()+1
    return np.asarray(im)


def coat(path, uvs, colors=None):
    """Finds and greys the coat of one picture. Returns the coat's mean brightness, metal and shine for Textures Unlimited. With colors (set: rgb) it writes the picture in these instead."""
    im = Image.open(path+'.png'); a = np.asarray(im.convert('RGBA'), 'f4')/255; H, W = a.shape[:2]; f = max(1, H//512); alpha = im.mode == 'RGBA'
    mid = np.asarray(im.convert('RGB').resize((W//f, H//f), Image.BOX).filter(ImageFilter.MedianFilter(9)), 'f4')/255                      # large areas, without lettering and seams
    edge = np.zeros(mid.shape[:2], bool); edge[:, 1:] |= np.abs(np.diff(mid, axis=1)).max(2) > .035; edge[1:] |= np.abs(np.diff(mid, axis=0)).max(2) > .035
    strips = max(uv.max() for uv, _ in uvs) > 1.01; isl = np.ones(mid.shape[:2], int) if strips else islands(uvs, *mid.shape[1::-1]); edge |= isl == 0; edge[:, 1:] |= isl[:, 1:] != isl[:, :-1]; edge[1:] |= isl[1:] != isl[:-1]
    if strips: row = np.median(mid, 1); plain = np.all([np.abs(row-np.array(c)/255).max(1) > .045 for c in BARE], 0) & (row.max(1) > .22); edge[~plain] = True      # a strip has one color all along
    lab, n = nd.label(~edge); size = np.bincount(lab.ravel(), minlength=n+1); base = np.stack([nd.mean(mid[..., i], lab, np.arange(n+1)) for i in range(3)], 1); base[0] = 0
    lum = base@(.299, .587, .114); top, low = base.max(1), base.min(1); R, G = base[:, 0], base[:, 1]
    ok = (size > .0012*lab.size)  & ~((lum < .22) & (top-low < .035)); ok[0] = False
    whole = np.bincount(isl.ravel()); at = nd.maximum(isl, lab, np.arange(n+1)).astype(int); black = np.bincount(isl.ravel(), (mid.max(2) < .24).ravel()); share = size/np.maximum(whole[at], 1)
    ok &= ~((R > G*1.03) & ((top-low)/np.maximum(top, .01) > .45)) | ((share > .45) & (size > .008*lab.size) & (G > .6*R))        # yellow, red and brown are markings, brass and wood, unless a whole body is yellow
    ok &= (share > .3) | ((top-low)/np.maximum(top, .01) < .40); dark = .7 if path.endswith('kerbach_sams') else .35; ok &= black[at] < dark*whole[at]       # (a test missile is half black quarters) not: a band of strong color on something bigger; fuze vanes and nozzles, which are bare metal on black
    for j in np.flatnonzero(~ok & (share > .5) & (size > 30) & (black[at] < dark*whole[at])): ok[j] = j > 0 and np.abs(base[ok]-base[j]).max(1).min() < .05       # struts and lugs in the color of a coat
    if strips: ok = size > 150; ok[0] = False
    lab = np.where(ok[lab], lab, 0); own = lab > 0; w = nd.gaussian_filter(own.astype('f4'), 6)
    ref = nd.labeled_comprehension(mid@np.array((.299, .587, .114), 'f4'), lab, np.arange(n+1), lambda x: np.percentile(x, 70), float, 1.)      # brightness: against the whole area; hue and lettering: against what is near, so soot stays part of the coat
    far, at = nd.distance_transform_edt(~own, return_indices=True); at = tuple(at); lab = np.where(far < (3 if strips else 14), lab[at], 0)
    big = lambda x: np.asarray(Image.fromarray(x.astype('f4')).resize((W, H), Image.BILINEAR)); L = np.asarray(Image.fromarray(lab.astype('i4')).resize((W, H), Image.NEAREST))
    B = np.dstack([big((nd.gaussian_filter(mid[..., i]*own, 6)/np.maximum(w, 1e-3))[at]) for i in range(3)]); l = a[..., :3]@np.array((.299, .587, .114), 'f4'); k = l/np.maximum(B@np.array((.299, .587, .114), 'f4'), .02)
    med = np.stack([nd.median(mid[..., i], lab, np.arange(n+1)) for i in range(3)], 1); med[0] = 1; med /= np.maximum(med@(.299, .587, .114), .02)[:, None]
    hue = np.abs(a[..., :3]-med[L]*l[..., None]).max(2)/np.maximum(l, .08); tone = l/np.maximum(ref[L], .02)
    m = (L > 0)*np.clip((.17-hue)/.06, 0, 1)*np.clip((k-.40)/.12, 0, 1)*np.clip((1.38-k)/.10, 0, 1); m = nd.gaussian_filter(m.astype('f4'), .6)
    grey = np.clip(NORM*tone, 0, 1); rgb = a[..., :3]*(1-m[..., None])+(grey*m)[..., None]; mean = lambda x: float((x*m).sum()/m.sum()); shine = a[..., 3] if alpha else np.full((H, W), .15, 'f4')
    save = lambda x, n, s=1: Image.fromarray((np.clip(x, 0, 1)*255+.5).astype('u1')).resize((W//s, H//s), Image.BOX).save(path+n)
    for n, c in (colors or {}).items(): save(np.dstack([a[..., :3]*(1-m[..., None])+(m*(1+grey-mean(grey)))[..., None]*np.array(c, 'f4')/255, a[..., 3]]), f'_{n}.png')
    if colors: return
    save(np.dstack([rgb, shine]) if alpha else rgb, '_WORN.png'); save(np.dstack([m, 0*m, 0*m]), '_COAT.png', 2); save(np.dstack([0*m, 0*m+1, 0*m, shine]), '_MET.png', 4)
    print(os.path.basename(path), f'coat {m.mean()*100:.0f} % of the picture'); return mean(grey), 0., mean(shine)


def main():
    out = sys.argv[1]; want = sys.argv[2:]; from io_object_mu.mu import Mu; import part_skins as ps; pics = {}; store = os.path.dirname(os.path.abspath(__file__))+'/weapon_skins_means.txt'
    means = {l.split()[0]: [float(x) for x in l.split()[1:]] for l in open(store)} if os.path.exists(store) else {}
    text = ''.join(open(f).read() for f in glob.glob(out+'/KerbachEngineering_*.cfg')); rgb = lambda c: TAN if c == 'desert_tan' else [float(x) for x in re.search(rf'name = kerbach_{c}\s+title = [^\n]*\s+color = ([\d., ]+)', text)[1].split(',')]
    for f in sorted(glob.glob(out+'/*/*.cfg')):
        for p in ps.blocks(open(f).read(), 'PART'):
            name, model = (re.search(r'^\s*'+w+r' = (\S+)', p, re.M) for w in ('name', 'model'))
            if not name or not model or not name[1].startswith(KINDS): continue
            mu = Mu().read(f'{out}/../{model[1]}.mu'); mats = {mu.textures[m.textureProperties['_MainTex'].index].name.replace('.png', ''): m for m in mu.materials}
            for mesh, tex, _, uv, tri in ps.meshes(mu):
                q = pics.setdefault(os.path.dirname(model[1])+'/'+tex, dict(parts=[], meshes=[], uvs=[], mat=mats[tex]))
                if name[1] not in q['parts']: q['parts'].append(name[1])
                q['uvs'].append((uv, tri))
                if mesh not in KEEP and mesh not in q['meshes']: q['meshes'].append(mesh)
    # colors in a PROPERTY need a decimal point: Textures Unlimited reads 1,1,1,1 as 1 of 255, which is black
    N = ':NEEDS[TexturesUnlimited]'; t = '// Paint choices for bombs, rockets, torpedoes, guided weapons, radars and ammo boxes. Needs Textures Unlimited and Module Manager; ignored without them. Written by weapon_skins.py.\n'
    for tex, q in pics.items():
        key = tex.split('/')[-1]; net = pics.get(tex+'_cut')
        if key.endswith('_cut'): continue
        if not want or key in want or key not in means: means[key] = [round(x, 4) for x in coat(f'{out}/../{tex}', q['uvs'])]
        if net and (not want or key+'_cut' in want or not os.path.exists(f'{out}/../{tex}_cut_{SKINS[0][0]}.png')): coat(f'{out}/../{tex}_cut', net['uvs'], {n: rgb(c) for n, _, c in SKINS})
        cut = lambda n: '' if not net else f'\tMATERIAL\n\t{{\n\t\tmode = create\n\t\tshader = {net["mat"].shaderName}\n'+''.join(f'\t\tmesh = {x}\n' for x in net['meshes'])+f'\t\ttexture = _MainTex,{tex}_cut{n}\n\t\tPROPERTY\n\t\t{{\n\t\t\tname = _Cutoff\n\t\t\tfloat = 0.3\n\t\t}}\n\t}}\n'
        S = 'Kerbach_'+''.join(w.capitalize() for w in key.split('_')[1:]); m = q['mat']; meshes = ''.join(f'\t\tmesh = {x}\n' for x in q['meshes']); bump = f'\t\ttexture = _BumpMap,{tex}_NRM\n' if '_BumpMap' in m.textureProperties else ''
        t += f'@PART[{"|".join(q["parts"])}]:FOR[KerbachEngineering]{N}\n{{\n\tMODULE\n\t{{\n\t\tname = KSPTextureSwitch\n\t\tsectionName = Appearance\n\t\tcurrentTextureSet = {S}_Default\n'+''.join(f'\t\ttextureSet = {S}_{x}\n' for x in ['Default']+[s[0] for s in SKINS])+'\t}\n\t%MODULE[SSTURecolorGUI]\n\t{\n\t\t%name = SSTURecolorGUI\n\t}\n}\n'
        props = ''.join(f'\t\tPROPERTY\n\t\t{{\n\t\t\tname = {n}\n\t\t\tfloat = {v:.3g}\n\t\t}}\n' for n, v in [*m.floatProperties2.items(), *m.floatProperties3.items()])+''.join(f'\t\tPROPERTY\n\t\t{{\n\t\t\tname = {n}\n\t\t\tcolor = {",".join(f"{x:.2f}" for x in v)}\n\t\t}}\n' for n, v in m.colorProperties.items() if n in ('_Color', '_SpecColor'))
        t += f'KSP_TEXTURE_SET{N}\n{{\n\tname = {S}_Default\n\ttitle = Original\n\trecolorable = false\n\tMATERIAL\n\t{{\n\t\tmode = create\n\t\tshader = {m.shaderName}\n{meshes}\t\ttexture = _MainTex,{tex}\n{bump}{props}\t}}\n{cut("")}}}\n'
        for s, title, color in SKINS:
            t += f'KSP_TEXTURE_SET{N}\n{{\n\tname = {S}_{s}\n\ttitle = {title}\n\trecolorable = true\n\tMATERIAL\n\t{{\n\t\tmode = create\n\t\tshader = TU/Metallic\n\t\tkeyword = TU_RECOLOR\n{meshes}'+''.join(f'\t\tvector = {w},{v:.3f},{v:.3f},{v:.3f}\n' for w, v in zip(('_DiffuseNorm', '_MetalNorm', '_SmoothnessNorm'), means[key]))
            t += f'\t\ttexture = _MainTex,{tex}_WORN\n{bump}\t\ttexture = _MetallicGlossMap,{tex}_MET\n\t\ttexture = _MaskTex,{tex}_COAT\n\t}}\n{cut("_"+s)}\tCOLORS\n\t{{\n\t\tmainColor = kerbach_{color}\n\t\tsecondColor = kerbach_steel\n\t\tdetailColor = kerbach_casting\n\t}}\n}}\n'
    t += f'KSP_COLOR_PRESET{N}\n{{\n\tname = kerbach_desert_tan\n\ttitle = Desert tan\n\tcolor = {TAN[0]},{TAN[1]},{TAN[2]}\n\tspecular = 40\n\tmetallic = 0\n}}\n'
    open(out+'/KerbachEngineering_Skins_Weapons.cfg', 'w').write(t); open(store, 'w').write(''.join(f'{k} {" ".join(f"{x:.4f}" for x in v)}\n' for k, v in sorted(means.items())))


if __name__ == '__main__': main()
