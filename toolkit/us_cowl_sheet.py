"""Paints the cowls of the P-51D (on the Merlin) and the SBD Dauntless (on the R-1820): kerbach_<look>_cowl.png (alpha = shine) with _NRM, _MASK and _MET, and makes them recolorable.
Usage: python us_cowl_sheet.py OUTDIR mustang|dauntless   (GameData/KerbachEngineering/Parts). mustang adds its material to KerbachEngineering_Recolor_Merlin.cfg (run merlin_sheet.py first if that is painted again), dauntless writes KerbachEngineering_Recolor_R1820.cfg.
What is painted where is data in us_cowls.py (SPECS). Both sides share one half, so nothing may have a left and a right."""
import sys, os, re
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import us_cowls as uc
from turret_sheet import fill, seam, bolt, save, D, K, np
from PIL import Image
LINE = (118, 120, 124); out, id = sys.argv[1:3]; c = uc.Cowl(id) if id == 'mustang' else uc.Radial(); G = c.spec; PX = c.PX
def pad(n, m, hi=128): x, y, w, h = c.RECT[n]; fill('rectangle', (x-8, y-8, x+w+8, y+h+8), m, hi); return x, y, w, h
def dot(x, y, r=1.0): b = [(x-r)*K, (y-r)*K, (x+r)*K, (y+r)*K]; D['hi'].ellipse(b, fill=150); D['col'].ellipse(b, fill=(194, 196, 199))
def stud(x, y, r=3.4): b = [(x-r)*K, (y-r)*K, (x+r)*K, (y+r)*K]; D['col'].ellipse(b, fill=(200, 202, 205), outline=(120, 122, 126), width=K); D['hi'].ellipse(b, outline=70, width=2*K); D['col'].line([(x-r*.55)*K, y*K, (x+r*.55)*K, y*K], fill=(96, 98, 102), width=K)
def rivets(q, side=0, gap=9.):
    d = np.r_[0, np.cumsum([np.hypot(b[0]-a[0], b[1]-a[1]) for a, b in zip(q, q[1:])])]
    for t in np.arange(gap/2, d[-1], gap): i = min(len(q)-2, max(0, int(np.searchsorted(d, t))-1)); u = (t-d[i])/max(1e-6, d[i+1]-d[i]); dx, dy = q[i+1][0]-q[i][0], q[i+1][1]-q[i][1]; e = max(1e-6, np.hypot(dx, dy)); dot(q[i][0]+dx*u-dy/e*side, q[i][1]+dy*u+dx/e*side)
# ---- the skin made of sections
x0, y0, w, h = pad('cowl', 'paint'); P = lambda x, u: (x0+uc.place(c.ring(x), u)*PX, y0+c.along('cowl', x)*PX)
def path(pts, step=.025):
    q = []
    for a, b in zip(pts, pts[1:]): m = max(1, round(np.hypot(a[0]-b[0], a[1]-b[1])/step)); q += [P(a[0]+(b[0]-a[0])*i/m, a[1]+(b[1]-a[1])*i/m) for i in range(m)]
    return q+[P(*pts[-1])]
def ring(x, sides=(5, -5)): y = y0+c.along('cowl', x)*PX; q = [(x0-8, y), (x0+w+8, y)]; seam(*q, c=LINE); [rivets(q, s) for s in sides]
oval = lambda x, u, a, b, n=2.: [P(x+a*np.sign(np.cos(t))*abs(np.cos(t))**(2/n), u+b*np.sign(np.sin(t))*abs(np.sin(t))**(2/n)) for t in np.linspace(0, 2*np.pi, 28)]
for x in G['rings']: ring(x)
for pts, sides in G['joints']: q = path(pts); seam(*q, c=LINE); [rivets(q, s) for s in sides]
for x, a, b in G['rows']: rivets(path([(x, a), (x, b)]))
for x, u, a, b in G['hatches']: q = oval(x, u, a, b, 5); seam(*q, c=LINE); [stud(*P(x+s*a*.84, u+t*b*.76), 2.4) for s in (1, -1) for t in ((1, -1) if b > .04 else (0,))]
for x, u in G['studs']: stud(*P(x, u))
for x, u, a, b in G['holes']: q = oval(x, u, a, b); fill('polygon', q, 'dark', 70)
if G['slot']: a, b, lo, hi = G['slot']; m = .028; q = path([(a-m, lo-m), (a-m, hi+m), (b+m, hi+m), (b+m, lo-m), (a-m, lo-m)]); seam(*q, c=LINE); rivets(q, 5, 12)      # heat shield round the exhausts
ring(c.L-.012, (-6,))
if id == 'mustang':
    x0, y0, w, h = pad('spinner', 'paint'); d = uc.lengths_(c.body.spin)
    for x in (.455, .665): y = y0+uc.linear([(p[0], e) for p, e in zip(c.body.spin, d)], x)*PX; seam((x0-8, y), (x0+w+8, y), c=LINE); rivets([(x0, y), (x0+w, y)], -5, 14)
else:                                                    # the round nose: two panel joints round it, side panels that open, flaps
    x0, y0, w, h = pad('nose', 'paint'); N = lambda x, a: (x0+a/180*c.HALF*PX, y0+uc.value([(q[0], e) for q, e in zip(uc.NOSE, c.D)]+[(-.60, c.D[-1]+.12)], x)[0]*PX); up = lambda u: float(np.degrees(np.arccos(u/.75)))      # degrees from the crown, of a height
    def round_(x, a0=0, a1=180, sides=()): q = [N(x, a0), N(x, a1)]; seam(*q, c=LINE); [rivets(q, s) for s in sides]
    round_(-1.44, sides=(5,)); round_(-1.10, sides=(5, -5)); round_(-.735, sides=(-5,)); [rivets([N(x, 0), N(x, 180)]) for x in (-1.02, -.86)]; round_(-.965, up(.60), up(.36))
    for a in (up(.36), up(-.27), up(-.70)): q = [N(-1.44 if a < 90 else -1.38, a), N(-.72, a)]; seam(*q, c=LINE); [rivets(q, s) for s in (6, -6)]; [stud(*N(x, a+s*2)) for x in (-1.06, -.93, -.78) for s in (1, -1)]
    x, a = -.955, 90+37; q = [(N(x+.105*np.cos(t), a)[0]+.095*PX*np.sin(t), N(x+.105*np.cos(t), a)[1]) for t in np.linspace(0, 2*np.pi, 28)]; fill('polygon', q, 'dark', 70); seam(*q, c=LINE)      # where the exhaust comes out
    for k in range(13): a = 15*k; q = [N(-.72, a), N(-.60, a)]; seam(*q, c=LINE)
    for k in range(12): [stud(*N(-.70, 15*k+t), 2) for t in (3, 12)]
x0, y0, w, h = pad('chin', 'paint'); seam((x0-8, y0+.05*PX), (x0+w+8, y0+.05*PX), c=LINE); [rivets([(x0, y0+u*PX), (x0+w, y0+u*PX)], 0, 8) for u in (.030, .24, .27, .52) if u*PX < h-6]
x0, y0, w, h = pad('matrix', 'iron', 90)                 # honeycomb of the radiators
for i in range(-1, 34):
    for j in range(-1, 20): cx, cy = x0+(i+.5*(j % 2))*9.4, y0+j*8.2; D['col'].ellipse([(cx-3.3)*K, (cy-3.3)*K, (cx+3.3)*K, (cy+3.3)*K], fill=(16, 17, 18)); D['hi'].ellipse([(cx-3.3)*K, (cy-3.3)*K, (cx+3.3)*K, (cy+3.3)*K], fill=40)
x0, y0, w, h = pad('end', 'metal', 140)                  # ribs pressed into the flat end
for q in range(-3, 4): X = x0+w/2+q*72; seam((X, y0), (X, y0+h)); [bolt(X+8, y0+6+i*17, 1.8, 'iron') for i in range(33)]
for n in uc.SWATCH_M: pad(n, {'steel': 'metal', 'black': 'dark'}.get(n, n))
tex = f'kerbach_{id}_cowl'; save(out, tex, False)

T = f'{out}/{tex}'; G_ = 'KerbachEngineering/Parts/'; small = lambda f, m=None: np.asarray((Image.open(f).convert(m) if m else Image.open(f)).resize((1024, 1024), Image.BOX), 'f4')/255; a, mask, met = small(T+'.png'), small(T+'_MASK.png', 'RGB'), small(T+'_MET.png')[..., 0]
mean = lambda v: ','.join(f'{float((v*mask[..., i]).sum()/max(1e-6, mask[..., i].sum())):.3f}' for i in range(3))
norms = [l.strip() for l in open(f'{out}/../KerbachEngineering_Recolor.cfg') if l.strip().startswith('vector = _')][:3]      # the shared sheet's own figures
own = [f'vector = _DiffuseNorm,{mean(a[..., :3]@np.array((.299, .587, .114), "f4"))}', f'vector = _MetalNorm,{mean(met)}', f'vector = _SmoothnessNorm,{mean(a[..., 3])}']
def material(tex, meshes, lines, paint):
    b = ['mode = create', 'shader = '+('TU/Metallic' if paint else 'KSP/Bumped Specular')]+['keyword = TU_RECOLOR']*paint+['mesh = '+m for m in meshes]+(lines if paint else [])+[f'texture = _MainTex,{G_}{tex}', f'texture = _BumpMap,{G_}{tex}_NRM']+[f'texture = _MetallicGlossMap,{G_}{tex}_MET', f'texture = _MaskTex,{G_}{tex}_MASK']*paint
    t = '\tMATERIAL\n\t{\n'+''.join(f'\t\t{l}\n' for l in b)
    if not paint: t += '\t\tPROPERTY\n\t\t{\n\t\t\tname = _Shininess\n\t\t\tfloat = 0.35\n\t\t}\n\t\tPROPERTY\n\t\t{\n\t\t\tname = _SpecColor\n\t\t\tcolor = 0.5,0.5,0.5,1.0\n\t\t}\n'
    return t+'\t}\n'
if id == 'mustang':
    f = f'{out}/../KerbachEngineering_Recolor_Merlin.cfg'; t = open(f).read(); t = re.sub(r'\tMATERIAL\n\t\{\n(?:(?!\n\t\}).)*?mesh = ExtraCowl\n.*?\n\t\}\n', '', t, flags=re.S)      # takes an earlier one out
    for n, paint in (('Default', 0), ('Paint', 1)):
        i = t.index(f'\tname = Kerbach_Merlin_{n}\n'); j = t.index('\tCOLORS\n', i) if paint else t.index('\n}\n', i)+1; t = t[:j]+material(tex, ('ExtraCowl', 'SpinnerUS'), own, paint)+t[j:]
    open(f, 'w').write(t)
else:
    t = '''// Recolor support for the R-1820, whose Dauntless cowl has a picture of its own: replaces the two looks that KerbachEngineering_Recolor.cfg gives every engine.
// Main = painted panels, Second = bare metal, Detail = dark castings. Needs Textures Unlimited and Module Manager. Written by us_cowl_sheet.py.
@PART[kerbach_r1820]:AFTER[KerbachEngineering]:NEEDS[TexturesUnlimited]
{
	@MODULE[KSPTextureSwitch]
	{
		@currentTextureSet = Kerbach_R1820_Default
		@textureSet,0 = Kerbach_R1820_Default
		@textureSet,1 = Kerbach_R1820_Paint
	}
}
'''
    for n, title, paint in (('Default', 'Original', 0), ('Paint', 'Recolorable', 1)):
        t += f'KSP_TEXTURE_SET:NEEDS[TexturesUnlimited]\n{{\n\tname = Kerbach_R1820_{n}\n\ttitle = {title}\n\trecolorable = {"true" if paint else "false"}\n'+material('kerbach', ('Core', 'Bare', 'Cowl', 'AltCowl', 'StraightCowl', 'Hub'), norms, paint)+material(tex, ('ExtraCowl',), own, paint)+('\tCOLORS\n\t{\n\t\tmainColor = kerbach_offwhite\n\t\tsecondColor = kerbach_steel\n\t\tdetailColor = kerbach_casting\n\t}\n' if paint else '')+'}\n'
    open(f'{out}/../KerbachEngineering_Recolor_R1820.cfg', 'w').write(t)
