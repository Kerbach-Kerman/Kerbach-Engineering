"""Paints the Fiat A.74's cowls, kerbach_a74_cowl.png (alpha = shine) with _NRM, _MASK and _MET, and writes KerbachEngineering_Recolor_A74.cfg.
Usage: python a74_cowl_sheet.py OUTDIR   (GameData/KerbachEngineering/Parts). Places come from a74_cowl.py; panel lines were measured off the CR.42 side view on airwar.ru.
Both sides share one half, so nothing here may have a left and a right."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import a74_cowl as mc
from turret_sheet import fill, seam, bolt, save, D, K, np
from PIL import Image
LINE = (118, 120, 124)
def pad(n, c, hi=128): x, y, w, h = mc.RECT[n]; fill('rectangle', (x-8, y-8, x+w+8, y+h+8), c, hi); return x, y, w, h
def dot(x, y, r=1.0): b = [(x-r)*K, (y-r)*K, (x+r)*K, (y+r)*K]; D['hi'].ellipse(b, fill=150); D['col'].ellipse(b, fill=(196, 198, 201))
def stud(x, y, r=3.4): b = [(x-r)*K, (y-r)*K, (x+r)*K, (y+r)*K]; D['col'].ellipse(b, fill=(200, 202, 205), outline=(120, 122, 126), width=K); D['hi'].ellipse(b, outline=70, width=2*K); D['col'].line([(x-r*.55)*K, y*K, (x+r*.55)*K, y*K], fill=(96, 98, 102), width=K)
def rivets(q, side=0, gap=9.):
    d = np.r_[0, np.cumsum([np.hypot(b[0]-a[0], b[1]-a[1]) for a, b in zip(q, q[1:])])]
    for t in np.arange(gap/2, d[-1], gap):
        i = min(len(q)-2, int(np.searchsorted(d, t))-1); u = (t-d[i])/max(1e-6, d[i+1]-d[i]); dx, dy = q[i+1][0]-q[i][0], q[i+1][1]-q[i][1]; e = max(1e-6, np.hypot(dx, dy)); dot(q[i][0]+dx*u-dy/e*side, q[i][1]+dy*u+dx/e*side)

def path(name, pts, step=1.5):
    """Points (x, degrees down from the crown), joined along the skin."""
    x0, y0, w, h = mc.RECT[name]; P = lambda x, a: (x0+.604*np.radians(a)*mc.PX, y0+(x-mc.START[name])*mc.PX); q = []
    for a, b in zip(pts, pts[1:]): m = max(1, round(max(abs(a[1]-b[1])/step, abs(a[0]-b[0])/.05))); q += [P(a[0]+(b[0]-a[0])*i/m, a[1]+(b[1]-a[1])*i/m) for i in range(m)]
    return q+[P(*pts[-1])]
def line(name, pts, sides=()): q = path(name, pts); seam(*q, c=LINE); [rivets(q, s) for s in sides]
def studs(name, pts): [stud(*path(name, [p, p])[0]) for p in pts]

pad('cowl', 'paint'); C = 'cowl'
for x, s in ((.530, (5,)), (.818, (-5,)), (.855, (5,)), (1.283, (-5,)), (1.315, (5,)), (1.505, (-5,))): line(C, [(x, 0), (x, 184)], s)      # nose ring, the two straps, rear edge
line(C, [(.855, 52.5), (1.283, 52.5)], (5, -5)); line(C, [(.855, 128.5), (1.283, 128.5)], (5, -5)); studs(C, [(x, a+d) for x in (.91, 1.02, 1.13, 1.235) for a in (52.5, 128.5) for d in (-2.4, 2.4)])
line(C, [(1.315, 0), (1.505, 0)]); studs(C, [(1.35, a) for a in range(30, 160, 16)])
for a in mc.FLAPS: line(C, [(1.522, 90-a), (1.657, 90-a)])
[rivets(path(C, [(1.545, 90-a-1.5), (1.545, 90-a-17)])) for a in mc.FLAPS[:-1]]
line(C, [(1.522, 0), (1.522, 36.5)]); line(C, [(1.522, 129.5), (1.522, 180)])
line(C, [(1.66, 25), (1.90, 25)], (5,)); line(C, [(1.66, 47.7), (1.90, 47.7)], (5,)); line(C, [(1.66, 136), (1.90, 136)], (5,)); line(C, [(1.885, 0), (1.885, 184)], (-5,))      # the cockpit's own joints run on across the skin behind the flaps
for x in (1.743, 1.80):                                  # cooling slits
    for a, b in ((63.3, 73.6), (87, 96)): q = path(C, [(x-.007, a), (x-.007, b), (x+.007, b), (x+.007, a), (x-.007, a)]); fill('polygon', q, 'dark', 70); seam(*q, c=LINE)
studs(C, [(1.70, a) for a in (20, 43, 53, 80, 104, 131)])
pad('nacelle', 'paint'); N = 'nacelle'
for x in (1.72, 2.36, 3.00, 3.42): line(N, [(x, 0), (x, 184)], (5, -5))
for a in (25, 90, 136): line(N, [(1.66, a), (3.00, a)], (5,))
line(N, [(1.95, 38), (1.95, 74), (2.25, 74), (2.25, 38), (1.95, 38)]); studs(N, [(x, a) for x in (1.97, 2.10, 2.23) for a in (41, 71)])
x0, y0, w, h = pad('end', 'metal', 140)                  # ribs pressed into the flat end
for q in range(-3, 4): X = x0+w/2+q*66; seam((X, y0), (X, y0+h)); [bolt(X+8, y0+6+i*17, 1.8, 'iron') for i in range(29)]
for n in mc.SWATCH_M: pad(n, {'steel': 'metal', 'black': 'dark'}.get(n, n))
save(sys.argv[1], 'kerbach_a74_cowl', False)

T = f'{sys.argv[1]}/kerbach_a74_cowl'; G = 'KerbachEngineering/Parts/'; a = np.asarray(Image.open(T+'.png').resize((1024, 1024), Image.BOX), 'f4')/255; mask = np.asarray(Image.open(T+'_MASK.png').convert('RGB'), 'f4')/255; met = np.asarray(Image.open(T+'_MET.png'), 'f4')[..., 0]/255
mean = lambda v: ','.join(f'{float((v*mask[..., i]).sum()/max(1e-6, mask[..., i].sum())):.3f}' for i in range(3))
old = open(f'{sys.argv[1]}/../KerbachEngineering_Recolor.cfg').read(); norms = [l.strip() for l in old.split('\n') if l.strip().startswith('vector = _')][:3]      # the shared sheet's own figures
own = [f'vector = _DiffuseNorm,{mean(a[..., :3]@np.array((.299, .587, .114), "f4"))}', f'vector = _MetalNorm,{mean(met)}', f'vector = _SmoothnessNorm,{mean(a[..., 3])}']
def material(tex, meshes, lines, paint):
    b = ['mode = create', 'shader = '+('TU/Metallic' if paint else 'KSP/Bumped Specular')]+['keyword = TU_RECOLOR']*paint+['mesh = '+m for m in meshes]+(lines if paint else [])+[f'texture = _MainTex,{G}{tex}', f'texture = _BumpMap,{G}{tex}_NRM']+[f'texture = _MetallicGlossMap,{G}{tex}_MET', f'texture = _MaskTex,{G}{tex}_MASK']*paint
    t = '\tMATERIAL\n\t{\n'+''.join(f'\t\t{l}\n' for l in b)
    if not paint: t += '\t\tPROPERTY\n\t\t{\n\t\t\tname = _Shininess\n\t\t\tfloat = 0.35\n\t\t}\n\t\tPROPERTY\n\t\t{\n\t\t\tname = _SpecColor\n\t\t\tcolor = 0.5,0.5,0.5,1.0\n\t\t}\n'
    return t+'\t}\n'
out = '''// Recolor support for the Fiat A.74, whose cowls have a picture of their own: replaces the two looks that KerbachEngineering_Recolor.cfg gives every engine.
// Main = painted panels, Second = bare metal, Detail = dark castings. Needs Textures Unlimited and Module Manager. Written by a74_cowl_sheet.py.
@PART[kerbach_a74]:AFTER[KerbachEngineering]:NEEDS[TexturesUnlimited]
{
	@MODULE[KSPTextureSwitch]
	{
		@currentTextureSet = Kerbach_A74_Default
		@textureSet,0 = Kerbach_A74_Default
		@textureSet,1 = Kerbach_A74_Paint
	}
}
'''
for n, title, paint in (('Default', 'Original', 0), ('Paint', 'Recolorable', 1)):
    out += f'KSP_TEXTURE_SET:NEEDS[TexturesUnlimited]\n{{\n\tname = Kerbach_A74_{n}\n\ttitle = {title}\n\trecolorable = {"true" if paint else "false"}\n'+material('kerbach', ('Core', 'Bare', 'Hub'), norms, paint)+material('kerbach_a74_cowl', ('Cowl', 'AltCowl', 'StraightCowl'), own, paint)+('\tCOLORS\n\t{\n\t\tmainColor = kerbach_offwhite\n\t\tsecondColor = kerbach_steel\n\t\tdetailColor = kerbach_casting\n\t}\n' if paint else '')+'}\n'
open(f'{sys.argv[1]}/../KerbachEngineering_Recolor_A74.cfg', 'w').write(out)
