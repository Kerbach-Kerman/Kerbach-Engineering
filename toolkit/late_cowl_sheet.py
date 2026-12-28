"""Paints the cowls and spinner of a late big radial, kerbach_<engine>_cowl.png (alpha = shine) with _NRM, _MASK and _MET, and writes KerbachEngineering_Recolor_<ENGINE>.cfg.
Usage: python late_cowl_sheet.py ENGINE OUTDIR   (centaurus, hercules, r3350; GameData/KerbachEngineering/Parts). Places and panel lines come from late_cowl.py.
Both sides share one half, so nothing here may have a left and a right."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
E, OUT = sys.argv[1:3]
import late_cowl as lc
from turret_sheet import fill, seam, bolt, save, D, K, np
from PIL import Image
from gun_sheet import COLOR, SHINE, METAL, REGION
COLOR.update(bronze=(128, 104, 84)); SHINE.update(bronze=100); METAL.update(bronze=170); REGION.update(bronze=(0, 255, 0))
k = lc.Late(E); LINE = (118, 120, 124); TITLE = dict(centaurus='Bristol Centaurus', hercules='Bristol Hercules', r3350='R-3350 Turbo Compound')
def pad(n, c, hi=128): x, y, w, h = k.RECT[n]; fill('rectangle', (x-8, y-8, x+w+8, y+h+8), c, hi); return x, y, w, h
def dot(x, y, r=1.0): b = [(x-r)*K, (y-r)*K, (x+r)*K, (y+r)*K]; D['hi'].ellipse(b, fill=150); D['col'].ellipse(b, fill=(196, 198, 201))
def stud(x, y, r=3.4): b = [(x-r)*K, (y-r)*K, (x+r)*K, (y+r)*K]; D['col'].ellipse(b, fill=(200, 202, 205), outline=(120, 122, 126), width=K); D['hi'].ellipse(b, outline=70, width=2*K); D['col'].line([(x-r*.55)*K, y*K, (x+r*.55)*K, y*K], fill=(96, 98, 102), width=K)
def rivets(q, side=0, gap=9.):
    d = np.r_[0, np.cumsum([np.hypot(b[0]-a[0], b[1]-a[1]) for a, b in zip(q, q[1:])])]
    for t in np.arange(gap/2, d[-1], gap):
        i = min(len(q)-2, int(np.searchsorted(d, t))-1); u = (t-d[i])/max(1e-6, d[i+1]-d[i]); dx, dy = q[i+1][0]-q[i][0], q[i+1][1]-q[i][1]; e = max(1e-6, np.hypot(dx, dy)); dot(q[i][0]+dx*u-dy/e*side, q[i][1]+dy*u+dx/e*side)


def path(P, pts, step=.02):
    q = []
    for a, b in zip(pts, pts[1:]): m = max(1, round(np.hypot(a[0]-b[0], a[1]-b[1])/step)); q += [P(a[0]+(b[0]-a[0])*i/m, a[1]+(b[1]-a[1])*i/m) for i in range(m)]
    return q+[P(*pts[-1])]
def draw(P, pts, sides=()): q = path(P, pts); seam(*q, c=LINE); [rivets(q, s) for s in sides]


# ---- the round cowl
x0, y0, w, h = pad('cowl', 'paint'); Y = lambda x: y0+k.along(x)*lc.PX
P = lambda x, up: (x0+w*(90-np.degrees(np.arcsin(max(-1, min(1, up/k.nose(x))))))/180, Y(x)); S = lambda x, s: (x0+w*np.degrees(np.arcsin(min(1, s/k.nose(x))))/180, Y(x))
for x, s in k.RINGS: seam((x0-8, Y(x)), (x0+w+8, Y(x)), c=LINE); [rivets([(x0, Y(x)), (x0+w, Y(x))], q) for q in s]
for pts, s in k.JOINS: draw(P, pts, s)
for p in k.STUDS: stud(*P(*p))
if k.TOP: a, b, half = k.TOP; q = [S(x, half) for x in np.linspace(a, b, 20)]; seam(*q, c=LINE); [rivets(q, s) for s in (5, -5)]
if getattr(k, 'METALLIP', 0): fill('rectangle', (x0-8, y0-8, x0+w+8, Y(k.METALLIP)), 'bronze', 150); seam((x0-8, Y(k.METALLIP)), (x0+w+8, Y(k.METALLIP)), c=(70, 66, 62))      # the exhaust collector is the cowl's leading edge
if getattr(k, 'FLAPS', 0):                               # gaps between the cooling flaps, and their hinges
    a, b, _ = k.FLAPS; fill('rectangle', (x0-8, Y(a)-1.5, x0+w+8, Y(a)+1.5), 'dark')
    for i in range(1, 13): X = x0+w*i/12.; fill('rectangle', (X-1.6, Y(a), X+1.6, Y(b)+8), 'dark'); [bolt(X+o, Y(a)+10, 2.2, 'iron') for o in (-9, 9)]
bottom = x0+w; seam((bottom, Y(k.NOSE[3][0])), (bottom, Y(k.X1)), c=LINE)

# ---- the body behind it, and the same on the nacelles
def body(name, sec, end):
    x0, y0, w, h = pad(name, 'paint'); P = lambda x, up: (x0+k.place(sec, x, up)*lc.PX, y0+(x-k.X0)*lc.PX)
    if k.PLATE: T = k.PLATE; fill('polygon', path(P, T+T[:1]), 'metal', 150); draw(P, T+T[:1]); rivets(path(P, T[1:3]), -5, 14)     # heat plate behind the exhausts
    for pts, s in k.BLINES: draw(P, [p for p in pts if p[0] <= end+1e-6], s)
    for p in k.BSTUDS: stud(*P(*p))
    return x0, y0, w
x0, y0, w = body('body', k.ring, k.L); y = y0+(k.L-k.X0-.012)*lc.PX; seam((x0-8, y), (x0+w+8, y), c=LINE); rivets([(x0, y), (x0+w, y)], -6)
x0, y0, w = body('nacelle', lambda x: k.ring(x) if x < k.XF else k.tail(.29)(x), k.TAIL-.2)
for x in k.NRINGS: y = y0+(x-k.X0)*lc.PX; seam((x0-8, y), (x0+w+8, y), c=LINE); [rivets([(x0, y), (x0+w, y)], s) for s in (4, -4)]
for q in (.33, .62): rivets([(x0+w*q, y0+(k.L-k.X0)*lc.PX), (x0+w*q, y0+(k.TAIL-.3-k.X0)*lc.PX)], 0)

x0, y0, w, h = pad('spinner', 'metal' if getattr(k, 'METALSPIN', 0) else 'paint'); D_ = lc.run(k.SPIN)
for x in k.SPINLINES: y = y0+lc.table([(p[0], d) for p, d in zip(k.SPIN, D_)], x)[0]*lc.PX; seam((x0-8, y), (x0+w+8, y), c=LINE); rivets([(x0, y), (x0+w, y)], -5, 11)
x0, y0, w, h = pad('scoop', 'paint'); [rivets([(x0+q, y0+20), (x0+q, y0+h)], 0, 10) for q in (9, w-9)]
x0, y0, w, h = pad('end', 'metal', 140)                  # ribs pressed into the flat end
for q in range(-3, 4): X = x0+w/2+q*70; seam((X, y0), (X, y0+h)); [bolt(X+8, y0+6+i*17, 1.8, 'iron') for i in range(29)]
for n in lc.SWATCH_M: pad(n, {'steel': 'metal', 'black': 'dark'}.get(n, n))
save(OUT, f'kerbach_{E}_cowl', False)

T = f'{OUT}/kerbach_{E}_cowl'; G = 'KerbachEngineering/Parts/'; a = np.asarray(Image.open(T+'.png').resize((1024, 1024), Image.BOX), 'f4')/255; mask = np.asarray(Image.open(T+'_MASK.png').convert('RGB'), 'f4')/255; met = np.asarray(Image.open(T+'_MET.png'), 'f4')[..., 0]/255
mean = lambda v: ','.join(f'{float((v*mask[..., i]).sum()/max(1e-6, mask[..., i].sum())):.3f}' for i in range(3))
old = open(f'{OUT}/../KerbachEngineering_Recolor.cfg').read(); norms = [l.strip() for l in old.split('\n') if l.strip().startswith('vector = _')][:3]      # the shared sheet's own figures
own = [f'vector = _DiffuseNorm,{mean(a[..., :3]@np.array((.299, .587, .114), "f4"))}', f'vector = _MetalNorm,{mean(met)}', f'vector = _SmoothnessNorm,{mean(a[..., 3])}']
def material(tex, meshes, lines, paint):
    b = ['mode = create', 'shader = '+('TU/Metallic' if paint else 'KSP/Bumped Specular')]+['keyword = TU_RECOLOR']*paint+['mesh = '+m for m in meshes]+(lines if paint else [])+[f'texture = _MainTex,{G}{tex}', f'texture = _BumpMap,{G}{tex}_NRM']+[f'texture = _MetallicGlossMap,{G}{tex}_MET', f'texture = _MaskTex,{G}{tex}_MASK']*paint
    t = '\tMATERIAL\n\t{\n'+''.join(f'\t\t{l}\n' for l in b)
    if not paint: t += '\t\tPROPERTY\n\t\t{\n\t\t\tname = _Shininess\n\t\t\tfloat = 0.35\n\t\t}\n\t\tPROPERTY\n\t\t{\n\t\t\tname = _SpecColor\n\t\t\tcolor = 0.5,0.5,0.5,1.0\n\t\t}\n'
    return t+'\t}\n'
out = '''// Recolor support for the TITLE, whose cowls and spinner have a picture of their own: replaces the two looks that KerbachEngineering_Recolor.cfg gives every engine.
// Main = painted panels, Second = bare metal, Detail = dark castings. Needs Textures Unlimited and Module Manager. Written by late_cowl_sheet.py.
@PART[kerbach_ENGINE]:AFTER[KerbachEngineering]:NEEDS[TexturesUnlimited]
{
	@MODULE[KSPTextureSwitch]
	{
		@currentTextureSet = Kerbach_UPPER_Default
		@textureSet,0 = Kerbach_UPPER_Default
		@textureSet,1 = Kerbach_UPPER_Paint
	}
}
'''.replace('TITLE', TITLE[E]).replace('ENGINE', E).replace('UPPER', E.upper())
for n, title, paint in (('Default', 'Original', 0), ('Paint', 'Recolorable', 1)):
    out += f'KSP_TEXTURE_SET:NEEDS[TexturesUnlimited]\n{{\n\tname = Kerbach_{E.upper()}_{n}\n\ttitle = {title}\n\trecolorable = {"true" if paint else "false"}\n'+material('kerbach', ('Core', 'Bare', 'Hub'), norms, paint)+material(f'kerbach_{E}_cowl', ('Cowl', 'AltCowl', 'StraightCowl', 'Spinner'), own, paint)+('\tCOLORS\n\t{\n\t\tmainColor = kerbach_offwhite\n\t\tsecondColor = kerbach_steel\n\t\tdetailColor = kerbach_casting\n\t}\n' if paint else '')+'}\n'
open(f'{OUT}/../KerbachEngineering_Recolor_{E.upper()}.cfg', 'w').write(out)
