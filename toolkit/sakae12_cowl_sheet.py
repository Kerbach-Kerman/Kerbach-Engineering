"""Paints the Sakae 12's cowls and spinner, kerbach_sakae12_cowl.png (alpha = shine) with _NRM, _MASK and _MET, and writes KerbachEngineering_Recolor_Sakae12.cfg.
Usage: python sakae12_cowl_sheet.py OUTDIR   (GameData/KerbachEngineering/Parts). Places come from sakae12_cowl.py; panel lines were measured off the A6M2 Model 21 three-view.
Both sides share one half, so nothing here may have a left and a right."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import sakae12_cowl as mc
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
    x0, y0, w, h = pad(name, 'paint'); pass
    P = lambda x, up: (x0+mc.place(sec, x, up)*mc.PX, y0+(x-mc.X0)*mc.PX)
    def path(pts, step=.02):
        q = []
        for a, b in zip(pts, pts[1:]): m = max(1, round(np.hypot(a[0]-b[0], a[1]-b[1])/step)); q += [P(a[0]+(b[0]-a[0])*i/m, a[1]+(b[1]-a[1])*i/m) for i in range(m)]
        return q+[P(*pts[-1])]
    def ring(x, sides=(4, -4), line=True):               # right round the engine
        y = y0+(x-mc.X0)*mc.PX; q = [(x0-8, y), (x0+w+8, y)]; line and seam(*q, c=LINE); [rivets(q, s) for s in sides]
    line = lambda pts, sides=(): (seam(*path(pts), c=LINE), [rivets(path(pts), s) for s in sides])
    pair = lambda x, u, d=.024: [stud(*P(x, u+s*d)) for s in (1, -1)]
    d = mc.D; S = lambda x, u, r=3.0: stud(*P(x, u), r)
    ring(d(.737), (4, -4)); [stud(x0+w*(i+.5)/15, y0+(d(.757)-mc.X0)*mc.PX, 2.8) for i in range(15)]; ring(mc.FLAP-.004, (-5,))
    for a in (.32, .06, -.23, -.40): line([(mc.FLAP, a), (mc.FEND-.004, a)])                                           # between the flaps
    for u in (.19, -.08, -.32): line([(mc.FLAP+.02, u), (mc.FLAP+.07, u)])
    line([(d(.60), .14), (mc.FLAP, .14)], (5, -5)); line([(d(.60), -.14), (mc.FLAP, -.14)], (5, -5)); [rivets(path([(d(x), .44), (d(x), -.44)])) for x in (.90, 1.15)]
    line([(d(1.53), .06), (end, .06)], (5,)); line([(d(1.53), -.205), (end, -.205)], (5,)); line([(d(1.53), .52), (end, .55)], (5, -5)); rivets(path([(d(1.70), .50), (d(1.70), -.44)])); S(d(1.735), -.515)
    for x in (1.56, 1.68, 1.80): [S(d(x), u) for u in (.03, -.175, .515)]
    return ring, stud, P

ring, stud, P = cowl('cowl', lambda x: mc.nose(x) if x < mc.FEND else mc.body(x) if x < mc.XF else mc.flare(x), mc.L); ring(mc.L-.012, (-6,)); [stud(*P(mc.L-.045, u)) for u in (.45, .30, .15, -.05, -.30, -.45)]
ring, _, P = cowl('nacelle', lambda x: mc.nose(x) if x < mc.FEND else mc.body(x) if x < mc.XF else mc.tail(.27)(x), 3.55); [ring(x) for x in (2.10, 2.50, 2.95, 3.40)]
x0, y0, w, h = pad('spinner', 'paint'); y = y0+.40*mc.PX
seam((x0-8, y), (x0+w+8, y), c=LINE); rivets([(x0, y), (x0+w, y)], -5, 14); [stud(x0+w*(i+.5)/8, y-16, 2.6) for i in range(8)]
x0, y0, w, h = pad('chin', 'paint'); q = h/1.354      # intake and oil cooler housing: belly at the left edge
for u in (.171, .725): seam((x0-8, y0+u*q), (x0+w+8, y0+u*q), c=LINE); rivets([(x0, y0+(u+.02)*q), (x0+w, y0+(u+.02)*q)], 0, 8)
for u in (.45, 1.02, 1.18): rivets([(x0, y0+u*q), (x0+w, y0+u*q)], 0, 8)
x0, y0, w, h = pad('matrix', 'iron', 90)                 # honeycomb of the cooler
for i in range(-1, 34):
    for j in range(-1, 16): cx, cy = x0+(i+.5*(j % 2))*9.4, y0+j*8.2; D['col'].ellipse([(cx-3.3)*K, (cy-3.3)*K, (cx+3.3)*K, (cy+3.3)*K], fill=(16, 17, 18)); D['hi'].ellipse([(cx-3.3)*K, (cy-3.3)*K, (cx+3.3)*K, (cy+3.3)*K], fill=40)
x0, y0, w, h = pad('end', 'metal', 140)                  # ribs pressed into the flat end
for q in range(-3, 4): X = x0+w/2+q*72; seam((X, y0), (X, y0+h)); [bolt(X+8, y0+6+i*17, 1.8, 'iron') for i in range(33)]
for n in mc.SWATCH_M: pad(n, {'steel': 'metal', 'black': 'dark'}.get(n, n))
save(sys.argv[1], 'kerbach_sakae12_cowl', False)

T = f'{sys.argv[1]}/kerbach_sakae12_cowl'; G = 'KerbachEngineering/Parts/'; a = np.asarray(Image.open(T+'.png').resize((1024, 1024), Image.BOX), 'f4')/255; mask = np.asarray(Image.open(T+'_MASK.png').convert('RGB'), 'f4')/255; met = np.asarray(Image.open(T+'_MET.png'), 'f4')[..., 0]/255
mean = lambda v: ','.join(f'{float((v*mask[..., i]).sum()/max(1e-6, mask[..., i].sum())):.3f}' for i in range(3))
old = open(f'{sys.argv[1]}/../KerbachEngineering_Recolor.cfg').read(); norms = [l.strip() for l in old.split('\n') if l.strip().startswith('vector = _')][:3]      # the shared sheet's own figures
own = [f'vector = _DiffuseNorm,{mean(a[..., :3]@np.array((.299, .587, .114), "f4"))}', f'vector = _MetalNorm,{mean(met)}', f'vector = _SmoothnessNorm,{mean(a[..., 3])}']
def material(tex, meshes, lines, paint):
    b = ['mode = create', 'shader = '+('TU/Metallic' if paint else 'KSP/Bumped Specular')]+['keyword = TU_RECOLOR']*paint+['mesh = '+m for m in meshes]+(lines if paint else [])+[f'texture = _MainTex,{G}{tex}', f'texture = _BumpMap,{G}{tex}_NRM']+[f'texture = _MetallicGlossMap,{G}{tex}_MET', f'texture = _MaskTex,{G}{tex}_MASK']*paint
    t = '\tMATERIAL\n\t{\n'+''.join(f'\t\t{l}\n' for l in b)
    if not paint: t += '\t\tPROPERTY\n\t\t{\n\t\t\tname = _Shininess\n\t\t\tfloat = 0.35\n\t\t}\n\t\tPROPERTY\n\t\t{\n\t\t\tname = _SpecColor\n\t\t\tcolor = 0.5,0.5,0.5,1.0\n\t\t}\n'
    return t+'\t}\n'
out = '''// Recolor support for the Sakae 12, whose cowls and spinner have a picture of their own: replaces the two looks that KerbachEngineering_Recolor.cfg gives every engine.
// Main = painted panels, Second = bare metal, Detail = dark castings. Needs Textures Unlimited and Module Manager. Written by sakae12_cowl_sheet.py.
@PART[kerbach_sakae12]:AFTER[KerbachEngineering]:NEEDS[TexturesUnlimited]
{
	@MODULE[KSPTextureSwitch]
	{
		@currentTextureSet = Kerbach_Sakae12_Default
		@textureSet,0 = Kerbach_Sakae12_Default
		@textureSet,1 = Kerbach_Sakae12_Paint
	}
}
'''
for n, title, paint in (('Default', 'Original', 0), ('Paint', 'Recolorable', 1)):
    out += f'KSP_TEXTURE_SET:NEEDS[TexturesUnlimited]\n{{\n\tname = Kerbach_Sakae12_{n}\n\ttitle = {title}\n\trecolorable = {"true" if paint else "false"}\n'+material('kerbach', ('Core', 'Bare', 'Hub'), norms, paint)+material('kerbach_sakae12_cowl', ('Cowl', 'AltCowl', 'StraightCowl', 'Spinner'), own, paint)+('\tCOLORS\n\t{\n\t\tmainColor = kerbach_offwhite\n\t\tsecondColor = kerbach_steel\n\t\tdetailColor = kerbach_casting\n\t}\n' if paint else '')+'}\n'
open(f'{sys.argv[1]}/../KerbachEngineering_Recolor_Sakae12.cfg', 'w').write(out)
