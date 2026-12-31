"""Finds parts that would show black, white or unpainted in KSP. Usage: python check_textures.py GameData/KerbachEngineering [part names ...]   (needs io_object_mu)
For every part: the pictures its models name exist and open; every texture set it offers (Textures Unlimited) is defined once, starts with one that exists, uses a known shader, existing pictures and
colors, no black color (also 1,1,1,1, which is read as bytes), covers meshes the model has, and no two sets paint the same mesh differently. Prints one line per fault; exit code 1 if any."""
import sys, os, re, glob, fnmatch, collections
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from PIL import Image
from io_object_mu.mu import Mu
G, only = sys.argv[1], sys.argv[2:]; R = G+'/..'; bad = collections.defaultdict(set); SHADERS = 'KSP/Diffuse', 'KSP/Specular', 'KSP/Bumped', 'KSP/Bumped Specular', 'KSP/Alpha/Cutoff', 'KSP/Alpha/Translucent', 'KSP/Alpha/Translucent Specular', 'KSP/Emissive/Diffuse', 'KSP/Emissive/Specular', 'KSP/Emissive/Bumped Specular', 'KSP/Unlit', 'KSP/Particles/Additive', 'KSP/Particles/Alpha Blended', 'KSP/Scenery/Diffuse', 'TU/Metallic', 'TU/Legacy', 'TU/Specular', 'TU/Transparent/Metallic', 'TU/Transparent/Specular'
seen = {}


def picture(p):
    """'' if the picture opens and is not all black, else what is wrong."""
    if p not in seen:
        f = [f'{R}/{p}.{e}' for e in ('png', 'dds', 'tga', 'mbm') if os.path.exists(f'{R}/{p}.{e}')]; seen[p] = '' if f else 'no picture '+p
        if f and f[0].endswith('.png'):
            try: im = Image.open(f[0]); im.load(); im.convert('RGB').resize((64, 64)).getextrema() == ((0, 0),)*3 and seen.__setitem__(p, 'black picture '+p)
            except Exception as e: seen[p] = f'broken picture {p}: {e}'
    return seen[p]


def tree(text):
    """KSP config text as nested (name, values, children)."""
    root = cur = ('', [], []); up = []; last = ''
    for l in re.sub(r'([{}])', r'\n\1\n', re.sub(r'//.*', '', text)).split('\n'):
        l = l.strip()
        if l == '{': n = (last, [], []); cur[2].append(n); up.append(cur); cur = n
        elif l == '}': cur = up.pop()
        elif '=' in l and not l.startswith('@PART'): k, v = l.split('=', 1); cur[1].append((k.strip(), v.strip()))
        elif l: last = l
    return root


get = lambda n, k: [v for a, v in n[1] if a == k]
def color(v):
    f = [float(x) for x in v.split(',')]; f = [x/255 for x in f] if '.' not in v else f
    return max(f[:3])


def model(path):
    mu = Mu().read(path+'.mu'); mesh, d = {}, os.path.dirname(path); used = set()
    def go(o):
        r = getattr(o, 'renderer', None) or getattr(o, 'skinned_mesh_renderer', None)
        if r: mesh[o.transform.name] = list(r.materials); used.update(r.materials)
        for c in o.children: go(c)
    go(mu.obj); return mu, mesh, used, d


sets, presets, patches, parts = {}, set(), [], []
for f in sorted(glob.glob(G+'/**/*.cfg', recursive=True)):
    if '@thumbs' in f: continue
    for n in tree(open(f, encoding='utf-8-sig').read())[2]:
        kind = n[0].split(':')[0]; short = os.path.basename(f)
        if kind == 'KSP_TEXTURE_SET': name = get(n, 'name')[0]; name in sets and bad[short].add('set twice: '+name); sets[name] = n, short
        elif kind == 'KSP_COLOR_PRESET': presets.add(get(n, 'name')[0])
        elif kind.startswith('@PART['): patches.append((n[0], n))
        elif kind == 'PART': parts.append((get(n, 'name')[0], n, os.path.dirname(f)))
for name, (n, short) in sets.items():
    for m in [c for c in n[2] if c[0] == 'MATERIAL']:
        sh = get(m, 'shader'); sh and sh[0] in SHADERS or bad[short].add(f'{name}: shader {sh}'); get(m, 'mesh') or bad[short].add(name+': no mesh')
        for t in get(m, 'texture'): e = picture(t.split(',')[1].strip()); e and bad[short].add(f'{name}: {e}')
        any(t.startswith('_MainTex') for t in get(m, 'texture')) or bad[short].add(name+': no main picture')
        for p in [c for c in m[2] if c[0] == 'PROPERTY']:
            for v in get(p, 'color'):
                if 'Emissive' not in get(p, 'name')[0] and color(v) < .02: bad[short].add(f'{name}: {get(p, "name")[0]} is black ({v})')
        if sh and sh[0].startswith('TU/'):
            for v in get(m, 'vector'):
                x = [float(q) for q in v.split(',')[1:]]
                if v.startswith('_DiffuseNorm') and max(x) > 1: bad[short].add(f'{name}: norm {v}')
    for c in [c for c in n[2] if c[0] == 'COLORS']:
        for k, v in c[1]:
            if v not in presets and not re.match(r'[\d.,# ]+$', v): bad[short].add(f'{name}: unknown color {v}')


def patched(name, n):
    """The part as Module Manager leaves it, for the few kinds of patches this mod uses."""
    n = (n[0], list(n[1]), [(a, list(b), c) for a, b, c in n[2]]); stage = lambda h: (0, 0) if ':BEFORE' in h else (('Skins' in h)*2+1, ':AFTER' in h)
    mod = lambda x: [c for c in n[2] if c[0] == 'MODULE' and x in get(c, 'name')]
    for h, q in sorted(patches, key=lambda p: stage(p[0])):
        who, rest = re.match(r'@PART\[(.*?)\](.*)', h).groups(); need = re.search(r':HAS\[(.*)\](?=:|$)', re.sub(r':(FOR|AFTER|BEFORE|NEEDS)\[[^\]]*\]', '', rest))
        if not any(fnmatch.fnmatchcase(name, x) for x in re.split(r'[|,]', who)): continue
        if need:
            w = need[1]; ok = all(mod(x) for x in re.findall(r'@MODULE\[(\w+)\]', w)) and not any(mod(x) for x in re.findall(r'!MODULE\[(\w+)\]', w)) and not any(fnmatch.fnmatchcase(name, x) for x in re.findall(r'~name\[(.*?)\]', w))
            ok = ok and all(any(get(c, 'currentTextureSet') == [x] for c in mod('KSPTextureSwitch')) for x in re.findall(r'#currentTextureSet\[(.*?)\]', w))
            if not ok: continue
        for c in q[2]:
            if c[0] == 'MODULE': n[2].append(('MODULE', list(c[1]), c[2]))
            elif c[0].startswith('@MODULE['):
                for m in mod(c[0][8:].split(']')[0]):
                    for k, v in c[1]:
                        key, _, at = k.lstrip('@%').partition(','); here = [i for i, (a, _) in enumerate(m[1]) if a == key]
                        if k[0] == '@': m[1][here[int(at or 0)]] = (key, v)
                        elif k[0] == '%' and here: m[1][here[0]] = (key, v)
                        else: m[1].append((key, v))
    return n


count = 0
for name, n, d in parts:
    if only and name not in only: continue
    count += 1; paths = [f'{R}/{get(c, "model")[0]}' for c in n[2] if c[0] == 'MODEL' and get(c, 'model')]+[f'{d}/{v.removesuffix(".mu")}' for v in get(n, 'mesh')]
    paths or bad[name].add('no model'); meshes = {}
    for p in paths:
        if not os.path.exists(p+'.mu'): bad[name].add('no model '+p); continue
        mu, ms, used, md = model(p); meshes |= ms
        for i in used:
            for k, t in mu.materials[i].textureProperties.items():
                if t.index < 0 or t.index >= len(mu.textures): (k == '_MainTex') and bad[name].add(f'{os.path.basename(p)}: material {mu.materials[i].name} has no picture'); continue
                e = picture(os.path.relpath(md, R)+'/'+os.path.splitext(mu.textures[t.index].name)[0]); e and bad[name].add(e)
            for k, v in mu.materials[i].colorProperties.items(): k == '_Color' and max(v[:3]) < .02 and bad[name].add(f'{os.path.basename(p)}: material color is black')
    sw = [c for c in patched(name, n)[2] if c[0] == 'MODULE' and 'KSPTextureSwitch' in get(c, 'name')]
    len(sw) > 1 and bad[name].add('two texture choices on one part')
    for c in sw:
        now = get(c, 'currentTextureSet'); offered = get(c, 'textureSet')
        for s in offered+now:
            if s not in sets: bad[name].add('unknown set '+s); continue
            have = [m for q in sets[s][0][2] if q[0] == 'MATERIAL' for m in get(q, 'mesh')]
            if not set(have) & set(meshes): bad[name].add(f'set {s} names no mesh of this part')
        now and now[0] in offered or bad[name].add('starts with a set that is not offered')
        if now and now[0] in sets:
            first = {m: q for q in sets[now[0]][0][2] if q[0] == 'MATERIAL' for m in get(q, 'mesh')}
            for s in offered:                                                       # a mesh the paint changes must be one the original look puts back
                if s in sets:
                    for q in sets[s][0][2]:
                        for m in get(q, 'mesh') if q[0] == 'MATERIAL' else []:
                            if m in meshes and m not in first: bad[name].add(f'{s} paints {m}, {now[0]} does not put it back')
            for m, q in first.items():                                               # the original look must be the model's own picture
                if name.startswith('kerbachDesign') and 'Skin' in m: continue                    # painted by the plugin and designer_skins.py with a picture from Shapes/
                if m in meshes and paths:
                    want = {os.path.splitext(mu.textures[mu.materials[i].textureProperties['_MainTex'].index].name)[0] for i in meshes[m] if '_MainTex' in mu.materials[i].textureProperties} if len(paths) == 1 else set()
                    got = {t.split(',')[1].strip().split('/')[-1] for t in get(q, 'texture') if t.startswith('_MainTex')}
                    if want and not got <= want: bad[name].add(f'{now[0]} puts {got} on {m}, the model has {want}')
print(f'{count} parts, {len(sets)} texture sets, {len(seen)} pictures;', 'FAULTS' if bad else 'all in order')
for k, v in sorted(bad.items()): print(k, *sorted(v), sep='\n    ')
sys.exit(bool(bad))
