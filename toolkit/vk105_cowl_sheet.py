"""Paints the VK-105's cowls and spinner, kerbach_vk105_cowl.png (alpha = shine) with _NRM, _MASK and _MET, and writes KerbachEngineering_Recolor_VK105.cfg.
Usage: python vk105_cowl_sheet.py OUTDIR   (GameData/KerbachEngineering/Parts). Places come from vk105_cowl.py; panel lines were measured off V. Kondratyev's Yak-9 side drawing.
Both sides share one half, so nothing here may have a left and a right."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import vk105_cowl as mc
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

def cowl(name, sec, end):
    x0, y0, w, h = pad(name, 'paint'); X = lambda x: x+mc.TIP                          # the drawing's distances start at the spinner's tip
    P = lambda x, up: (x0+mc.place(sec, x, up)*mc.PX, y0+(x-mc.X0)*mc.PX)
    def path(pts, step=.02):
        q = []
        for a, b in zip(pts, pts[1:]): m = max(1, round(np.hypot(a[0]-b[0], a[1]-b[1])/step)); q += [P(a[0]+(b[0]-a[0])*i/m, a[1]+(b[1]-a[1])*i/m) for i in range(m)]
        return q+[P(*pts[-1])]
    def ring(x, sides=(4, -4), line=True):               # right round the engine
        y = y0+(x-mc.X0)*mc.PX; q = [(x0-8, y), (x0+w+8, y)]; line and seam(*q, c=LINE); [rivets(q, s) for s in sides]
    line = lambda pts, sides=(): (seam(*path(pts), c=LINE), [rivets(path(pts), s) for s in sides])
    pair = lambda x, u, d=.024: [stud(*P(x, u+s*d)) for s in (1, -1)]
    ring(mc.X0+.018, (5,)); up = [(.558, .140), (.75, .158), (.95, .167), (1.40, .173), (2.00, .180), (2.60, .184)]; up = [q for q in up if q[0] < end-.05]+[(end, .184)]
    line(up, (9,)); at = lambda pts, x: next(a[1]+(b[1]-a[1])*(x-a[0])/(b[0]-a[0]) for a, b in zip(pts, pts[1:]) if x <= b[0])
    for x in (.605, .76, .92, 1.09, 1.25, 1.39, 1.56, 1.74, 1.95, 2.14, 2.31, 2.48): pair(x, at(up, x))
    low = [(.558, -.210), (.70, -.300), (.85, -.355), (1.00, -.395), (1.20, -.440), (1.40, -.470), (1.74, -.490)]; line(low, ())
    for x in (.605, .82, 1.055, 1.27, 1.49, 1.70): pair(x, at(low, x), .026)
    for u in (.235, .07, -.05, -.155): stud(*P(.575, u))
    line([(1.325, .47), (1.325, .172)]); [(stud(*P(1.325-.032, u)), stud(*P(1.325+.032, u))) for u in (.385, .28)]      # joint between the two top panels
    line([(1.41, .030), (1.41, -.470)], (-7,)); line([(2.145, .180), (2.145, -.160)], (-7, 7))
    root = [(1.74, -.700), (1.74, -.490), (1.80, -.415), (1.90, -.335), (2.05, -.257), (2.20, -.215), (2.45, -.192)]; line(root)               # where the wing's fillet begins
    for x, u in ((1.765, -.445), (1.87, -.355), (1.96, -.300), (2.165, -.225), (2.27, -.207)): pair(x, u, .022)
    line([(end, -.160), (1.90, -.160)]+[(1.90-.02*np.sin(t), -.180+.02*np.cos(t)) for t in np.linspace(0, np.pi, 7)]+[(1.90, -.200), (end, -.200)])             # strip along the wing's root
    def oval(x, u, a, b, slant=0): return [P(x+a*np.cos(t)+slant*b*np.sin(t), u+b*np.sin(t)) for t in np.linspace(0, 2*np.pi, 24)]
    for q in (oval(2.45, -.005, .018, .105), oval(.69, -.190, .048, .024, -.8)): fill('polygon', q, 'dark', 70); seam(*q, c=LINE)      # cooling slit behind the exhausts, and the hole beside the nose
    for u in (.34, .25): rivets(path([(1.78, u), (1.78, u-.08)])); rivets(path([(1.83, u), (1.83, u-.08)]))
    for x in (2.38, 2.42): rivets(path([(x, .44), (x, .20)]))
    return ring, stud, P

ring, stud, P = cowl('cowl', lambda x: mc.ring(x) if x < mc.XF else mc.flare(x), mc.L); ring(mc.L-.012, (-6,)); [stud(*P(mc.L-.045, u)) for u in (.33, .08, -.07, -.30, -.45, -.60)]
ring, _, P = cowl('nacelle', lambda x: mc.ring(x) if x < mc.XF else mc.tail(.27)(x), 4.10); [ring(x) for x in (2.60, 3.04, 3.54, 4.08)]
x0, y0, w, h = pad('spinner', 'paint'); y = y0+.555*mc.PX
seam((x0-8, y), (x0+w+8, y), c=LINE); rivets([(x0, y), (x0+w, y)], -5, 14); [stud(x0+w*(i+.5)/8, y-16, 2.6) for i in range(8)]
x0, y0, w, h = pad('cooler', 'paint'); m = h/.80; y = y0+.55*m      # the oil cooler's housing: the doubling at its mouth, rows of rivets at its frames, the outlet flap
seam((x0-8, y0+.055*m), (x0+w+8, y0+.055*m), c=LINE); [rivets([(x0, y0+u*m), (x0+w, y0+u*m)], 0, 8) for u in (.035, .17, .20, .40, .43)]
for a, b in (((x0+w*.24, y), (x0+w*.76, y)), ((x0+w*.24, y), (x0+w*.24, y0+h)), ((x0+w*.76, y), (x0+w*.76, y0+h))): seam(a, b, c=LINE)
rivets([(x0+w*.24, y), (x0+w*.76, y)], 6, 8)
x0, y0, w, h = pad('matrix', 'iron', 90)                 # honeycomb of the cooler
for i in range(-1, 34):
    for j in range(-1, 16): cx, cy = x0+(i+.5*(j % 2))*9.4, y0+j*8.2; D['col'].ellipse([(cx-3.3)*K, (cy-3.3)*K, (cx+3.3)*K, (cy+3.3)*K], fill=(16, 17, 18)); D['hi'].ellipse([(cx-3.3)*K, (cy-3.3)*K, (cx+3.3)*K, (cy+3.3)*K], fill=40)
x0, y0, w, h = pad('end', 'metal', 140)                  # ribs pressed into the flat end
for q in range(-3, 4): X = x0+w/2+q*72; seam((X, y0), (X, y0+h)); [bolt(X+8, y0+6+i*17, 1.8, 'iron') for i in range(33)]
for n in mc.SWATCH_M: pad(n, {'steel': 'metal', 'black': 'dark'}.get(n, n))
save(sys.argv[1], 'kerbach_vk105_cowl', False)

T = f'{sys.argv[1]}/kerbach_vk105_cowl'; G = 'KerbachEngineering/Parts/'; a = np.asarray(Image.open(T+'.png').resize((1024, 1024), Image.BOX), 'f4')/255; mask = np.asarray(Image.open(T+'_MASK.png').convert('RGB'), 'f4')/255; met = np.asarray(Image.open(T+'_MET.png'), 'f4')[..., 0]/255
mean = lambda v: ','.join(f'{float((v*mask[..., i]).sum()/max(1e-6, mask[..., i].sum())):.3f}' for i in range(3))
old = open(f'{sys.argv[1]}/../KerbachEngineering_Recolor.cfg').read(); norms = [l.strip() for l in old.split('\n') if l.strip().startswith('vector = _')][:3]      # the shared sheet's own figures
own = [f'vector = _DiffuseNorm,{mean(a[..., :3]@np.array((.299, .587, .114), "f4"))}', f'vector = _MetalNorm,{mean(met)}', f'vector = _SmoothnessNorm,{mean(a[..., 3])}']
def material(tex, meshes, lines, paint):
    b = ['mode = create', 'shader = '+('TU/Metallic' if paint else 'KSP/Bumped Specular')]+['keyword = TU_RECOLOR']*paint+['mesh = '+m for m in meshes]+(lines if paint else [])+[f'texture = _MainTex,{G}{tex}', f'texture = _BumpMap,{G}{tex}_NRM']+[f'texture = _MetallicGlossMap,{G}{tex}_MET', f'texture = _MaskTex,{G}{tex}_MASK']*paint
    t = '\tMATERIAL\n\t{\n'+''.join(f'\t\t{l}\n' for l in b)
    if not paint: t += '\t\tPROPERTY\n\t\t{\n\t\t\tname = _Shininess\n\t\t\tfloat = 0.35\n\t\t}\n\t\tPROPERTY\n\t\t{\n\t\t\tname = _SpecColor\n\t\t\tcolor = 0.5,0.5,0.5,1.0\n\t\t}\n'
    return t+'\t}\n'
out = '''// Recolor support for the VK-105, whose cowls and spinner have a picture of their own: replaces the two looks that KerbachEngineering_Recolor.cfg gives every engine.
// Main = painted panels, Second = bare metal, Detail = dark castings. Needs Textures Unlimited and Module Manager. Written by vk105_cowl_sheet.py.
@PART[kerbach_vk105]:AFTER[KerbachEngineering]:NEEDS[TexturesUnlimited]
{
	@MODULE[KSPTextureSwitch]
	{
		@currentTextureSet = Kerbach_VK105_Default
		@textureSet,0 = Kerbach_VK105_Default
		@textureSet,1 = Kerbach_VK105_Paint
	}
}
'''
for n, title, paint in (('Default', 'Original', 0), ('Paint', 'Recolorable', 1)):
    out += f'KSP_TEXTURE_SET:NEEDS[TexturesUnlimited]\n{{\n\tname = Kerbach_VK105_{n}\n\ttitle = {title}\n\trecolorable = {"true" if paint else "false"}\n'+material('kerbach', ('Core', 'Bare', 'Hub'), norms, paint)+material('kerbach_vk105_cowl', ('Cowl', 'AltCowl', 'StraightCowl', 'Spinner'), own, paint)+('\tCOLORS\n\t{\n\t\tmainColor = kerbach_offwhite\n\t\tsecondColor = kerbach_steel\n\t\tdetailColor = kerbach_casting\n\t}\n' if paint else '')+'}\n'
open(f'{sys.argv[1]}/../KerbachEngineering_Recolor_VK105.cfg', 'w').write(out)
