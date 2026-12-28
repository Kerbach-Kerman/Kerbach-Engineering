"""Paints the Oberursel UR.II's cowls, kerbach_oberursel_cowl.png (alpha = shine) with _NRM, _MASK and _MET, and writes KerbachEngineering_Recolor_Oberursel.cfg.
Usage: python oberursel_cowl_sheet.py OUTDIR   (GameData/KerbachEngineering/Parts). Places come from oberursel_cowl.py; panel lines were measured off the Dr.I side view on airwar.ru.
Both sides share one half, so nothing here may have a left and a right."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import oberursel_cowl as mc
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
    x0, y0, w, h = mc.RECT[name]; P = lambda x, a: (x0+mc.RB*np.radians(a)*mc.PX, y0+(x-mc.START[name])*mc.PX); q = []
    for a, b in zip(pts, pts[1:]): m = max(1, round(max(abs(a[1]-b[1])/step, abs(a[0]-b[0])/.05))); q += [P(a[0]+(b[0]-a[0])*i/m, a[1]+(b[1]-a[1])*i/m) for i in range(m)]
    return q+[P(*pts[-1])]
def line(name, pts, sides=()): q = path(name, pts); seam(*q, c=LINE); [rivets(q, s) for s in sides]
def studs(name, pts): [stud(*path(name, [p, p])[0]) for p in pts]

pad('cowl', 'paint'); C = 'cowl'; XE = mc.XE
line(C, [(.505, 0), (.505, 122)], (-5, 5))                                                       # where the beaten front meets the ring behind it
line(C, [(.505, 0), (XE-.04, 0)], (5,))
line(C, [(XE+.012, 0), (XE+.012, 184)], (5,)); line(C, [(XE, 42.7), (1.02, 42.7)], (5, -5))             # the deck's lower edge, along the upper longeron
line(C, [(XE, 46.5), (1.02, 52.5)], (5,)); line(C, [(XE, 129), (1.02, 124.5)], (-5,))                       # the three-cornered side panel: its edges run on across the cockpit
q = path(C, [(.86, 27), (.905, 27)]); x, y = (q[0][0]+q[-1][0])/2, (q[0][1]+q[-1][1])/2; fill('ellipse', (x-13, y-22, x+13, y+22), 'paint', 128); seam(*[(x+13*np.cos(t), y+22*np.sin(t)) for t in np.linspace(0, 2*np.pi, 25)], c=LINE); studs(C, [(.8825, 27)])      # door over the filler
studs(C, [(x, a) for x in (.73, .86, .985) for a in (57, 121)])
x0, y0, w, h = pad('face', 'paint'); arc = lambda r, a0, a1: [(x0+r*np.cos(np.radians(a))*mc.PX, y0+(.5-r*np.sin(np.radians(a)))*mc.PX) for a in np.linspace(a0, a1, 60)]
q = arc(.125, -30, 90); rivets(q, 0, 10.)
e = [(x0+(.240*np.cos(np.radians(43))+.090*np.cos(t))*mc.PX, y0+(.5-.240*np.sin(np.radians(43))-.090*np.sin(t))*mc.PX) for t in np.linspace(0, 2*np.pi, 40)]; rivets(e, 0, 12.)
pad('nacelle', 'paint'); N = 'nacelle'
for x in (XE+.012, 1.02, 1.60, 2.07, 2.40): line(N, [(x, 0), (x, 184)], (5, -5))
for a in (43, 90, 130): line(N, [(XE, a), (2.07, a)], (5,))
x0, y0, w, h = pad('end', 'metal', 140)                  # ribs pressed into the flat end
for q in range(-3, 4): X = x0+w/2+q*78; seam((X, y0), (X, y0+h)); [bolt(X+8, y0+6+i*19, 1.8, 'iron') for i in range(31)]
for n in mc.SWATCH_M: pad(n, {'steel': 'metal', 'black': 'dark'}.get(n, n))
save(sys.argv[1], 'kerbach_oberursel_cowl', False)

T = f'{sys.argv[1]}/kerbach_oberursel_cowl'; G = 'KerbachEngineering/Parts/'; a = np.asarray(Image.open(T+'.png').resize((1024, 1024), Image.BOX), 'f4')/255; mask = np.asarray(Image.open(T+'_MASK.png').convert('RGB'), 'f4')/255; met = np.asarray(Image.open(T+'_MET.png'), 'f4')[..., 0]/255
mean = lambda v: ','.join(f'{float((v*mask[..., i]).sum()/max(1e-6, mask[..., i].sum())):.3f}' for i in range(3))
old = open(f'{sys.argv[1]}/../KerbachEngineering_Recolor.cfg').read(); norms = [l.strip() for l in old.split('\n') if l.strip().startswith('vector = _')][:3]      # the shared sheet's own figures
own = [f'vector = _DiffuseNorm,{mean(a[..., :3]@np.array((.299, .587, .114), "f4"))}', f'vector = _MetalNorm,{mean(met)}', f'vector = _SmoothnessNorm,{mean(a[..., 3])}']
def material(tex, meshes, lines, paint):
    b = ['mode = create', 'shader = '+('TU/Metallic' if paint else 'KSP/Bumped Specular')]+['keyword = TU_RECOLOR']*paint+['mesh = '+m for m in meshes]+(lines if paint else [])+[f'texture = _MainTex,{G}{tex}', f'texture = _BumpMap,{G}{tex}_NRM']+[f'texture = _MetallicGlossMap,{G}{tex}_MET', f'texture = _MaskTex,{G}{tex}_MASK']*paint
    t = '\tMATERIAL\n\t{\n'+''.join(f'\t\t{l}\n' for l in b)
    if not paint: t += '\t\tPROPERTY\n\t\t{\n\t\t\tname = _Shininess\n\t\t\tfloat = 0.35\n\t\t}\n\t\tPROPERTY\n\t\t{\n\t\t\tname = _SpecColor\n\t\t\tcolor = 0.5,0.5,0.5,1.0\n\t\t}\n'
    return t+'\t}\n'
out = '''// Recolor support for the Oberursel UR.II, whose cowls have a picture of their own: replaces the two looks that KerbachEngineering_Recolor.cfg gives every engine.
// Main = painted panels, Second = bare metal, Detail = dark castings. Needs Textures Unlimited and Module Manager. Written by oberursel_cowl_sheet.py.
@PART[kerbach_oberursel]:AFTER[KerbachEngineering]:NEEDS[TexturesUnlimited]
{
	@MODULE[KSPTextureSwitch]
	{
		@currentTextureSet = Kerbach_Oberursel_Default
		@textureSet,0 = Kerbach_Oberursel_Default
		@textureSet,1 = Kerbach_Oberursel_Paint
	}
}
'''
for n, title, paint in (('Default', 'Original', 0), ('Paint', 'Recolorable', 1)):
    out += f'KSP_TEXTURE_SET:NEEDS[TexturesUnlimited]\n{{\n\tname = Kerbach_Oberursel_{n}\n\ttitle = {title}\n\trecolorable = {"true" if paint else "false"}\n'+material('kerbach', ('Core', 'Bare', 'Hub'), norms, paint)+material('kerbach_oberursel_cowl', ('Cowl', 'AltCowl', 'StraightCowl'), own, paint)+('\tCOLORS\n\t{\n\t\tmainColor = kerbach_offwhite\n\t\tsecondColor = kerbach_steel\n\t\tdetailColor = kerbach_casting\n\t}\n' if paint else '')+'}\n'
open(f'{sys.argv[1]}/../KerbachEngineering_Recolor_Oberursel.cfg', 'w').write(out)
