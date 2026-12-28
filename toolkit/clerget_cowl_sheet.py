"""Paints the Clerget 9B's cowls, kerbach_clerget_cowl.png (alpha = shine) with _NRM, _MASK and _MET, and writes KerbachEngineering_Recolor_Clerget.cfg.
Usage: python clerget_cowl_sheet.py OUTDIR   (GameData/KerbachEngineering/Parts). Places come from clerget_cowl.py; panel lines were measured off the Camel's side view on airwar.ru.
Both sides share one half, so nothing here may have a left and a right."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import clerget_cowl as mc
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
    x0, y0, w, h = mc.RECT[name]; P = lambda x, a: (x0+.535*np.radians(a)*mc.PX, y0+(x-mc.START.get(name, 0))*mc.PX); q = []
    for a, b in zip(pts, pts[1:]): m = max(1, round(max(abs(a[1]-b[1])/step, abs(a[0]-b[0])/.05))); q += [P(a[0]+(b[0]-a[0])*i/m, a[1]+(b[1]-a[1])*i/m) for i in range(m)]
    return q+[P(*pts[-1])]
def line(name, pts, sides=()): q = path(name, pts); seam(*q, c=LINE); [rivets(q, s) for s in sides]
def studs(name, pts): [stud(*path(name, [p, p])[0]) for p in pts]

pad('nose', 'paint'); pad('cowl', 'paint'); pad('nacelle', 'paint')
ln = lambda name, pts, sides=(): line(name, pts, sides)
def nose(x): return mc.arc(x)                            # the cowl's rows count along its skin
N = 'nose'
for x, s in ((.352, (5,)), (.537, (-5,))): ln(N, [(nose(x), 0), (nose(x), 184)], s)      # where the spun lip meets the barrel; rear edge
ln(N, [(nose(.352), 62), (nose(.537), 62)], (5, -5))
WIDTH = lambda x: np.interp(x, (.5575, 1.10), (.530, .449)); SIDE = lambda x, up: .352+(WIDTH(x)-.352)*max(0, 1-(up/.40)**2)
def deg(x, up):                                          # a place in the side view -> degrees down from the crown, on the skin once it is bent to the cockpit
    y = SIDE(x, up) if up < .3875 else np.interp(up, (.3875, .44, .495, .55, .596, .63), (.35, .322, .29, .255, .223, .10)); return 90-np.degrees(np.arctan2(up, y))
for C in ('cowl', 'nacelle'):
    S_ = lambda pts, sides=(): ln(C, [(x, deg(x, u)) for x, u in pts], sides)
    S_([(.60, .3875), (.75, .3875), (.93, .3875), (1.10, .3875)], (5,)); S_([(.64, .3875), (.64, .20), (.64, 0), (.64, -.20), (.64, -.37)], (5,)); ln(C, [(.64, 0), (.64, 45)], (5,))
    o = [(.5875, .105), (.60, .18), (.6625, .2725), (.7375, .2925), (.85, .255), (.94, .185), (.985, .06), (.985, -.09), (.9125, -.20), (.7875, -.1825), (.6875, -.095), (.625, .005), (.5875, .105)]; q = o
    for _ in range(2): q = [q[0]]+[tuple(a*(1-t)+b*t for a, b in zip(u, v)) for u, v in zip(q, q[1:]) for t in (.25, .75)]+[q[-1]]
    S_(q, (5,))                                          # the big panel on the side
    S_([(.7575, .135), (.8175, .135), (.8175, .065), (.7575, .065), (.7575, .135)])                                # inspection flap
    S_([(.8125, .5925), (.9625, .5925), (.9625, .4175), (.8125, .4175), (.8125, .5925)], (4,))                     # where the guns throw their cartridges out
    S_([(.60, -.345), (.85, -.345), (1.10, -.352)], (5,)); S_([(1.088, -.38), (1.088, -.10), (1.088, .10), (1.088, .3875)], (-5,))
    studs(C, [(x, deg(x, u)) for x, u in ((.665, .335), (.80, .335), (.94, .335), (1.05, .335), (.665, -.30), (.80, -.30), (.94, -.30), (1.05, -.30))])
N = 'nacelle'
for x in (1.68, 2.17, 2.42): line(N, [(x, 0), (x, 184)], (5, -5))
for a in (25, 90, 136): line(N, [(1.10, a), (2.17, a)], (5,))
x0, y0, w, h = pad('end', 'metal', 140)                  # ribs pressed into the flat end
for q in range(-3, 4): X = x0+w/2+q*66; seam((X, y0), (X, y0+h)); [bolt(X+8, y0+6+i*17, 1.8, 'iron') for i in range(29)]
for n in mc.SWATCH_M: pad(n, {'steel': 'metal', 'black': 'dark'}.get(n, n))
save(sys.argv[1], 'kerbach_clerget_cowl', False)

T = f'{sys.argv[1]}/kerbach_clerget_cowl'; G = 'KerbachEngineering/Parts/'; a = np.asarray(Image.open(T+'.png').resize((1024, 1024), Image.BOX), 'f4')/255; mask = np.asarray(Image.open(T+'_MASK.png').convert('RGB'), 'f4')/255; met = np.asarray(Image.open(T+'_MET.png'), 'f4')[..., 0]/255
mean = lambda v: ','.join(f'{float((v*mask[..., i]).sum()/max(1e-6, mask[..., i].sum())):.3f}' for i in range(3))
old = open(f'{sys.argv[1]}/../KerbachEngineering_Recolor.cfg').read(); norms = [l.strip() for l in old.split('\n') if l.strip().startswith('vector = _')][:3]      # the shared sheet's own figures
own = [f'vector = _DiffuseNorm,{mean(a[..., :3]@np.array((.299, .587, .114), "f4"))}', f'vector = _MetalNorm,{mean(met)}', f'vector = _SmoothnessNorm,{mean(a[..., 3])}']
def material(tex, meshes, lines, paint):
    b = ['mode = create', 'shader = '+('TU/Metallic' if paint else 'KSP/Bumped Specular')]+['keyword = TU_RECOLOR']*paint+['mesh = '+m for m in meshes]+(lines if paint else [])+[f'texture = _MainTex,{G}{tex}', f'texture = _BumpMap,{G}{tex}_NRM']+[f'texture = _MetallicGlossMap,{G}{tex}_MET', f'texture = _MaskTex,{G}{tex}_MASK']*paint
    t = '\tMATERIAL\n\t{\n'+''.join(f'\t\t{l}\n' for l in b)
    if not paint: t += '\t\tPROPERTY\n\t\t{\n\t\t\tname = _Shininess\n\t\t\tfloat = 0.35\n\t\t}\n\t\tPROPERTY\n\t\t{\n\t\t\tname = _SpecColor\n\t\t\tcolor = 0.5,0.5,0.5,1.0\n\t\t}\n'
    return t+'\t}\n'
out = '''// Recolor support for the Clerget 9B, whose cowls have a picture of their own: replaces the two looks that KerbachEngineering_Recolor.cfg gives every engine.
// Main = painted panels, Second = bare metal, Detail = dark castings. Needs Textures Unlimited and Module Manager. Written by clerget_cowl_sheet.py.
@PART[kerbach_clerget9b]:AFTER[KerbachEngineering]:NEEDS[TexturesUnlimited]
{
	@MODULE[KSPTextureSwitch]
	{
		@currentTextureSet = Kerbach_Clerget_Default
		@textureSet,0 = Kerbach_Clerget_Default
		@textureSet,1 = Kerbach_Clerget_Paint
	}
}
'''
for n, title, paint in (('Default', 'Original', 0), ('Paint', 'Recolorable', 1)):
    out += f'KSP_TEXTURE_SET:NEEDS[TexturesUnlimited]\n{{\n\tname = Kerbach_Clerget_{n}\n\ttitle = {title}\n\trecolorable = {"true" if paint else "false"}\n'+material('kerbach', ('Core', 'Bare', 'Hub'), norms, paint)+material('kerbach_clerget_cowl', ('Cowl', 'AltCowl', 'StraightCowl'), own, paint)+('\tCOLORS\n\t{\n\t\tmainColor = kerbach_offwhite\n\t\tsecondColor = kerbach_steel\n\t\tdetailColor = kerbach_casting\n\t}\n' if paint else '')+'}\n'
open(f'{sys.argv[1]}/../KerbachEngineering_Recolor_Clerget.cfg', 'w').write(out)
