"""Paints the Merlin's cowls and spinner, kerbach_merlin_cowl.png (alpha = shine) with _NRM, _MASK and _MET, and writes KerbachEngineering_Recolor_Merlin.cfg.
Usage: python merlin_sheet.py OUTDIR   (GameData/KerbachEngineering/Parts). Places come from merlin_cowl.py; panel lines were measured off a Mk VIII side drawing.
Both sides share one half, so nothing here may have a left and a right."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import merlin_cowl as mc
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
    ring(mc.X0+.045, (5,)); up = .272
    line([(mc.X0+.045, up-.02), (X(.95), up), (end, up)], (9, -9)); low = [(mc.X0+.045, -.13), (X(2.14), -.50)]; line(low, (9, -9))
    for x in (.76, .88, 1.10, 1.40, 1.70, 1.95, 2.17, 2.40, 2.66): [stud(*P(X(x), up+(0 if x > .9 else -.012)+s*.024)) for s in (1, -1)]
    for t in (.12, .30, .48, .66, .84, .98): a, b = [p+(q-p)*t for p, q in zip(*low)]; [stud(*P(a, b+s*.028)) for s in (1, -1)]
    for u in (.36, .16, .02, -.10, -.22): stud(*P(X(.735), u))
    for x in (1.055, 1.435, 1.80, 2.32): rivets(path([(X(x), .10), (X(x), max(-.44, -.13-.37*(X(x)-mc.X0)/1.43+.05))])); rivets(path([(X(x+.03), .10), (X(x+.03), max(-.44, -.13-.37*(X(x)-mc.X0)/1.43+.05))]))
    for u in (-.075, -.10): rivets(path([(X(1.86), u), (X(2.62), u)]))
    rivets(path([(X(.80), .335), (X(2.62), .335)]))
    for pts in ([(X(1.12), .0), (X(1.33), -.005), (X(1.33), -.075), (X(1.12), -.08), (X(1.12), .0)], [(X(1.55), -.115), (X(1.44), -.115), (X(1.44), -.245), (X(1.55), -.245)]+[(X(1.55+.065*np.sin(t)), -.18-.065*np.cos(t)) for t in np.linspace(0, np.pi, 9)]): line(pts)      # scoop and oil filler door
    q = [P(X(1.12+.21*a), -.005-.07*b) for a, b in ((.08, .15), (.92, .22), (.92, .78), (.08, .85))]; fill('polygon', q, 'dark', 70); stud(*P(X(1.59), -.18), 2.4)
    c = P(X(.80), .19); r = .05*mc.PX; b = [(c[0]-r)*K, (c[1]-r)*K, (c[0]+r)*K, (c[1]+r)*K]; D['hi'].ellipse(b, outline=45, width=3*K); D['col'].ellipse(b, outline=LINE, width=2*K); stud(c[0], c[1]+r*.6, 2.4)      # filler at the front of the top cowl
    return ring, stud, P

ring, _, P = cowl('cowl', lambda x: mc.ring(x) if x < mc.XF else mc.flare(x), mc.L); ring(mc.L-.012, (-6,)); [stud(*P(mc.L-.045, u)) for u in (.44, .33, .20, .05, -.10, -.25, -.40, -.55)]
ring, _, P = cowl('nacelle', lambda x: mc.ring(x) if x < mc.XF else mc.tail(.30)(x), 4.45); [ring(x) for x in (2.75, 3.36, 3.92, 4.42)]
x0, y0, w, h = pad('spinner', 'paint'); y = y0+h-.12*1.02*mc.PX-26
seam((x0-8, y), (x0+w+8, y), c=LINE); rivets([(x0, y), (x0+w, y)], 6, 14); [stud(x0+w*(i+.5)/8, y-9, 2.6) for i in range(8)]
x0, y0, w, h = pad('intake', 'paint'); seam((x0+16, y0-8), (x0+16, y0+h+8), c=LINE); rivets([(x0+16, y0), (x0+16, y0+h)], -6)
x0, y0, w, h = pad('end', 'metal', 140)                  # ribs pressed into the flat end
for q in range(-3, 4): X = x0+w/2+q*72; seam((X, y0), (X, y0+h)); [bolt(X+8, y0+6+i*17, 1.8, 'iron') for i in range(33)]
for n in mc.SWATCH_M: pad(n, {'steel': 'metal', 'black': 'dark'}.get(n, n))
save(sys.argv[1], 'kerbach_merlin_cowl', False)

T = f'{sys.argv[1]}/kerbach_merlin_cowl'; G = 'KerbachEngineering/Parts/'; a = np.asarray(Image.open(T+'.png').resize((1024, 1024), Image.BOX), 'f4')/255; mask = np.asarray(Image.open(T+'_MASK.png').convert('RGB'), 'f4')/255; met = np.asarray(Image.open(T+'_MET.png'), 'f4')[..., 0]/255
mean = lambda v: ','.join(f'{float((v*mask[..., i]).sum()/max(1e-6, mask[..., i].sum())):.3f}' for i in range(3))
old = open(f'{sys.argv[1]}/../KerbachEngineering_Recolor.cfg').read(); norms = [l.strip() for l in old.split('\n') if l.strip().startswith('vector = _')][:3]      # the shared sheet's own figures
own = [f'vector = _DiffuseNorm,{mean(a[..., :3]@np.array((.299, .587, .114), "f4"))}', f'vector = _MetalNorm,{mean(met)}', f'vector = _SmoothnessNorm,{mean(a[..., 3])}']
def material(tex, meshes, lines, paint):
    b = ['mode = create', 'shader = '+('TU/Metallic' if paint else 'KSP/Bumped Specular')]+['keyword = TU_RECOLOR']*paint+['mesh = '+m for m in meshes]+(lines if paint else [])+[f'texture = _MainTex,{G}{tex}', f'texture = _BumpMap,{G}{tex}_NRM']+[f'texture = _MetallicGlossMap,{G}{tex}_MET', f'texture = _MaskTex,{G}{tex}_MASK']*paint
    t = '\tMATERIAL\n\t{\n'+''.join(f'\t\t{l}\n' for l in b)
    if not paint: t += '\t\tPROPERTY\n\t\t{\n\t\t\tname = _Shininess\n\t\t\tfloat = 0.35\n\t\t}\n\t\tPROPERTY\n\t\t{\n\t\t\tname = _SpecColor\n\t\t\tcolor = 0.5,0.5,0.5,1.0\n\t\t}\n'
    return t+'\t}\n'
out = '''// Recolor support for the Merlin, whose cowls and spinner have a picture of their own: replaces the two looks that KerbachEngineering_Recolor.cfg gives every engine.
// Main = painted panels, Second = bare metal, Detail = dark castings. Needs Textures Unlimited and Module Manager. Written by merlin_sheet.py.
@PART[kerbach_merlin]:AFTER[KerbachEngineering]:NEEDS[TexturesUnlimited]
{
	@MODULE[KSPTextureSwitch]
	{
		@currentTextureSet = Kerbach_Merlin_Default
		@textureSet,0 = Kerbach_Merlin_Default
		@textureSet,1 = Kerbach_Merlin_Paint
	}
}
'''
for n, title, paint in (('Default', 'Original', 0), ('Paint', 'Recolorable', 1)):
    out += f'KSP_TEXTURE_SET:NEEDS[TexturesUnlimited]\n{{\n\tname = Kerbach_Merlin_{n}\n\ttitle = {title}\n\trecolorable = {"true" if paint else "false"}\n'+material('kerbach', ('Core', 'Bare', 'Hub'), norms, paint)+material('kerbach_merlin_cowl', ('Cowl', 'AltCowl', 'StraightCowl', 'Spinner'), own, paint)+('\tCOLORS\n\t{\n\t\tmainColor = kerbach_offwhite\n\t\tsecondColor = kerbach_steel\n\t\tdetailColor = kerbach_casting\n\t}\n' if paint else '')+'}\n'
open(f'{sys.argv[1]}/../KerbachEngineering_Recolor_Merlin.cfg', 'w').write(out)
