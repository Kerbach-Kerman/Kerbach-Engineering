"""Paints the ASh-82FN's cowls and spinner, kerbach_ash82_cowl.png (alpha = shine) with _NRM, _MASK and _MET, and writes KerbachEngineering_Recolor_ASH82.cfg.
Usage: python ash82_cowl_sheet.py OUTDIR   (GameData/KerbachEngineering/Parts). Places come from ash82_cowl.py; panel lines were measured off H. Leonard's La-5FN side and top views.
Both sides share one half, so nothing here may have a left and a right."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import ash82_cowl as mc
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


def path(P, pts, step=.02):
    q = []
    for a, b in zip(pts, pts[1:]): m = max(1, round(np.hypot(a[0]-b[0], a[1]-b[1])/step)); q += [P(a[0]+(b[0]-a[0])*i/m, a[1]+(b[1]-a[1])*i/m) for i in range(m)]
    return q+[P(*pts[-1])]
def draw(P, pts, sides=()): q = path(P, pts); seam(*q, c=LINE); [rivets(q, s) for s in sides]

# ---- the round cowl: nose ring, two bands, side panels between their hinges
x0, y0, w, h = pad('cowl', 'paint'); Y = lambda x: y0+mc.along(x)*mc.PX
P = lambda x, up: (x0+w*(90-np.degrees(np.arcsin(max(-1, min(1, up/mc.nose(x))))))/180, Y(x)); S = lambda x, s: (x0+w*np.degrees(np.arcsin(min(1, s/mc.nose(x))))/180, Y(x))
for x, s in ((.985, (-5,)), (1.035, (5,)), (1.700, (-5,)), (1.728, ())): seam((x0-8, Y(x)), (x0+w+8, Y(x)), c=LINE); [rivets([(x0, Y(x)), (x0+w, Y(x))], q) for q in s]
draw(P, [(.56, .115), (.70, .150), (.85, .175), (.985, .185)]); draw(P, [(1.035, .080), (1.700, .080)], (6, -6))                 # joints on the nose ring and between the side panels
draw(P, [(1.035, -.547), (1.700, -.547)], (6,))
for x in (1.13, 1.32, 1.55): stud(*P(x, -.500)); stud(*P(x, .125)); stud(*P(x, .035))
q = [S(x, .155+.065*min(1, (x-.60)/.35)) for x in np.linspace(.60, 1.76, 24)]; seam(*q, c=LINE); [stud(a+7, b, 2.6) for a, b in [S(x, .205) for x in np.linspace(.98, 1.70, 8)]]       # flange of the air intake
fill('rounded_rectangle', (*[v-d for v, d in zip(P(1.665, .055), (6, 14))], *[v+d for v, d in zip(P(1.665, .055), (6, 14))]), 'iron', 180, 4)                                   # latch
bottom = x0+w; seam((bottom, Y(.56)), (bottom, Y(1.70)), c=LINE)

# ---- the fuselage behind it, and the same on the nacelles
def body(name, sec, end):
    x0, y0, w, h = pad(name, 'paint'); P = lambda x, up: (x0+mc.place(sec, x, up)*mc.PX, y0+(x-mc.X1)*mc.PX)
    T = [(1.835, .372), (2.060, .366), (2.060, -.212), (1.835, -.225)]; fill('polygon', path(P, T+T[:1]), 'metal', 150); draw(P, T+T[:1]); rivets(path(P, T[1:3]), -5, 14); [rivets(path(P, t), 5, 14) for t in (T[:2], T[2:])]       # heat plate behind the exhausts
    draw(P, [(1.835, .435), (end, .432)], (6,)); [stud(*P(x, u)) for x in (1.86, 1.98, 2.09, 2.28) for u in (.462, .405)]
    draw(P, [(2.060, -.200), (end if end < 2.4 else 2.40, -.200)], (6,)) ; [stud(*P(2.085, u)) for u in (.215, .010)]
    draw(P, [(1.83, -.36), (1.90, -.285), (1.975, -.243), (end if end < 2.4 else 2.40, -.216)])                                  # where the wing's fillet begins
    seam((x0, y0+.19*mc.PX), (x0, y0+(end-mc.X1)*mc.PX), c=LINE); rivets([(x0, y0+.19*mc.PX), (x0, y0+(end-mc.X1)*mc.PX)], -5)      # hinge along the top
    return x0, y0, w, P
x0, y0, w, P = body('body', lambda x: mc.ring(x) if x < mc.XF else mc.flare(x), mc.L); y = y0+(mc.L-mc.X1-.012)*mc.PX; seam((x0-8, y), (x0+w+8, y), c=LINE); rivets([(x0, y), (x0+w, y)], -6)
x0, y0, w, P = body('nacelle', lambda x: mc.ring(x) if x < mc.XF else mc.tail(.29)(x), 4.10)
for x in (2.40, 2.90, 3.45, 4.02): y = y0+(x-mc.X1)*mc.PX; seam((x0-8, y), (x0+w+8, y), c=LINE); [rivets([(x0, y), (x0+w, y)], s) for s in (4, -4)]

x0, y0, w, h = pad('intake', 'paint')                    # the air intake: joint at the cowl's front band, rivets along both feet
y = y0+(1.035-.545)*mc.PX; seam((x0-8, y), (x0+w+8, y), c=LINE); [rivets([(x0+q, y0+20), (x0+q, y0+h)], 0, 10) for q in (9, w-9)]
x0, y0, w, h = pad('spinner', 'paint'); y = y0+(mc.run(mc.SPIN)[-1]-.075)*mc.PX
seam((x0-8, y), (x0+w+8, y), c=LINE); rivets([(x0, y), (x0+w, y)], -5, 11); [stud(x0+w*(i+.5)/6, y+14, 2.6) for i in range(6)]
x0, y0, w, h = pad('cooler', 'paint'); m = h/.55         # the oil cooler's housing
for u in (.045, .40): seam((x0-8, y0+u*m), (x0+w+8, y0+u*m), c=LINE)
[rivets([(x0, y0+u*m), (x0+w, y0+u*m)], 0, 8) for u in (.030, .385, .415, .53)]; [seam((x0+w*u, y0+.045*m), (x0+w*u, y0+h), c=LINE) for u in (.22, .78)]
x0, y0, w, h = pad('matrix', 'iron', 90)                 # honeycomb of the cooler
for i in range(-1, 34):
    for j in range(-1, 16): cx, cy = x0+(i+.5*(j % 2))*9.4, y0+j*8.2; D['col'].ellipse([(cx-3.3)*K, (cy-3.3)*K, (cx+3.3)*K, (cy+3.3)*K], fill=(16, 17, 18)); D['hi'].ellipse([(cx-3.3)*K, (cy-3.3)*K, (cx+3.3)*K, (cy+3.3)*K], fill=40)
x0, y0, w, h = pad('end', 'metal', 140)                  # ribs pressed into the flat end
for q in range(-3, 4): X = x0+w/2+q*72; seam((X, y0), (X, y0+h)); [bolt(X+8, y0+6+i*17, 1.8, 'iron') for i in range(33)]
for n in mc.SWATCH_M: pad(n, {'steel': 'metal', 'black': 'dark'}.get(n, n))
save(sys.argv[1], 'kerbach_ash82_cowl', False)

T = f'{sys.argv[1]}/kerbach_ash82_cowl'; G = 'KerbachEngineering/Parts/'; a = np.asarray(Image.open(T+'.png').resize((1024, 1024), Image.BOX), 'f4')/255; mask = np.asarray(Image.open(T+'_MASK.png').convert('RGB'), 'f4')/255; met = np.asarray(Image.open(T+'_MET.png'), 'f4')[..., 0]/255
mean = lambda v: ','.join(f'{float((v*mask[..., i]).sum()/max(1e-6, mask[..., i].sum())):.3f}' for i in range(3))
old = open(f'{sys.argv[1]}/../KerbachEngineering_Recolor.cfg').read(); norms = [l.strip() for l in old.split('\n') if l.strip().startswith('vector = _')][:3]      # the shared sheet's own figures
own = [f'vector = _DiffuseNorm,{mean(a[..., :3]@np.array((.299, .587, .114), "f4"))}', f'vector = _MetalNorm,{mean(met)}', f'vector = _SmoothnessNorm,{mean(a[..., 3])}']
def material(tex, meshes, lines, paint):
    b = ['mode = create', 'shader = '+('TU/Metallic' if paint else 'KSP/Bumped Specular')]+['keyword = TU_RECOLOR']*paint+['mesh = '+m for m in meshes]+(lines if paint else [])+[f'texture = _MainTex,{G}{tex}', f'texture = _BumpMap,{G}{tex}_NRM']+[f'texture = _MetallicGlossMap,{G}{tex}_MET', f'texture = _MaskTex,{G}{tex}_MASK']*paint
    t = '\tMATERIAL\n\t{\n'+''.join(f'\t\t{l}\n' for l in b)
    if not paint: t += '\t\tPROPERTY\n\t\t{\n\t\t\tname = _Shininess\n\t\t\tfloat = 0.35\n\t\t}\n\t\tPROPERTY\n\t\t{\n\t\t\tname = _SpecColor\n\t\t\tcolor = 0.5,0.5,0.5,1.0\n\t\t}\n'
    return t+'\t}\n'
out = '''// Recolor support for the ASh-82FN, whose cowls and spinner have a picture of their own: replaces the two looks that KerbachEngineering_Recolor.cfg gives every engine.
// Main = painted panels, Second = bare metal, Detail = dark castings. Needs Textures Unlimited and Module Manager. Written by ash82_cowl_sheet.py.
@PART[kerbach_ash82]:AFTER[KerbachEngineering]:NEEDS[TexturesUnlimited]
{
	@MODULE[KSPTextureSwitch]
	{
		@currentTextureSet = Kerbach_ASH82_Default
		@textureSet,0 = Kerbach_ASH82_Default
		@textureSet,1 = Kerbach_ASH82_Paint
	}
}
'''
for n, title, paint in (('Default', 'Original', 0), ('Paint', 'Recolorable', 1)):
    out += f'KSP_TEXTURE_SET:NEEDS[TexturesUnlimited]\n{{\n\tname = Kerbach_ASH82_{n}\n\ttitle = {title}\n\trecolorable = {"true" if paint else "false"}\n'+material('kerbach', ('Core', 'Bare', 'Hub'), norms, paint)+material('kerbach_ash82_cowl', ('Cowl', 'AltCowl', 'StraightCowl', 'Spinner'), own, paint)+('\tCOLORS\n\t{\n\t\tmainColor = kerbach_offwhite\n\t\tsecondColor = kerbach_steel\n\t\tdetailColor = kerbach_casting\n\t}\n' if paint else '')+'}\n'
open(f'{sys.argv[1]}/../KerbachEngineering_Recolor_ASH82.cfg', 'w').write(out)
