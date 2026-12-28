"""Paints the picture shared by the Albatros, DH-4 and Bristol Fighter cowls, kerbach_ww1_cowl.png (alpha = shine) with _NRM, _MASK and _MET, and writes the recolor files of their three engines.
Usage: python ww1_cowl_sheet.py OUTDIR   (GameData/KerbachEngineering/Parts). Places come from ww1_cowl.py; seams, hatches and louvres were measured off the drawings named in ww1_shape.py.
Both sides share one half, so nothing here may have a left and a right."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import ww1_cowl as wc
from turret_sheet import fill, seam, bolt, save, D, K, np
from PIL import Image
LINE = (118, 120, 124); PX = wc.PX
def dot(x, y, r=1.0): b = [(x-r)*K, (y-r)*K, (x+r)*K, (y+r)*K]; D['hi'].ellipse(b, fill=150); D['col'].ellipse(b, fill=(196, 198, 201))
def rivets(q, side=0, gap=9.):
    d = np.r_[0, np.cumsum([np.hypot(b[0]-a[0], b[1]-a[1]) for a, b in zip(q, q[1:])])]
    for t in np.arange(gap/2, d[-1], gap):
        i = min(len(q)-2, int(np.searchsorted(d, t))-1); u = (t-d[i])/max(1e-6, d[i+1]-d[i]); dx, dy = q[i+1][0]-q[i][0], q[i+1][1]-q[i][1]; e = max(1e-6, np.hypot(dx, dy)); dot(q[i][0]+dx*u-dy/e*side, q[i][1]+dy*u+dx/e*side)
class Page:
    """Draws on one cowl: (X of the drawing, up) for the sides, top() by distance from the crown."""
    def __init__(s, c): s.c = c; s.x, s.y, s.w, s.h = c.rect; s.w = round(max(c.down(c.x0+(c.L-c.x0)*i/20)[36] for i in range(21))*PX)+6; fill('rectangle', (s.x-8, s.y-8, s.x+s.w+8, s.y+s.h+8), 'paint', 128)
    def P(s, X, up): x = X+s.c.shift; return s.x+s.c.place(x, up)*PX, s.y+(x-s.c.x0)*PX
    def T(s, X, d): return s.x+d*PX, s.y+(X+s.c.shift-s.c.x0)*PX
    def path(s, pts, at=None, step=.02):
        at = at or s.P; q = []
        for a, b in zip(pts, pts[1:]): m = max(1, round(np.hypot(a[0]-b[0], a[1]-b[1])/step)); q += [at(a[0]+(b[0]-a[0])*i/m, a[1]+(b[1]-a[1])*i/m) for i in range(m)]
        return q+[at(*pts[-1])]
    def line(s, pts, sides=(), at=None): q = s.path(pts, at); seam(*q, c=LINE); [rivets(q, e) for e in sides]
    def ring(s, X, sides=(4, -4)): s.line([(X, -.02), (X, s.w/PX+.02)], sides, s.T)
    def area(s, pts, m='dark', hi=60, at=None, edge=True): q = s.path(pts, at); fill('polygon', q, m, hi); edge and seam(*q, q[0], c=LINE)
    def oval(s, X, up, a, b, m='dark', hi=60, n=24): s.area([(X+a*np.cos(t), up+b*np.sin(t)) for t in np.linspace(0, 2*np.pi, n)], m, hi)
    def louvre(s, X, u0, u1, half=.008): q = s.path([(X-half, u1), (X+half, u1), (X+half, u0), (X-half, u0)]); fill('polygon', q, 'dark', 60); seam(q[-1], q[0], c=(206, 208, 211))
def joint(p, X): p.ring(X, (-6,))

# Albatros D.Va: plywood back to the engine's opening, metal panels in front
p = Page(wc.SHARK); [p.ring(X, (5,)) for X in (.565, .91, 1.35, 1.62)]; p.line([(.735, -.05), (.735, -.40)], (4,)); joint(p, 1.968)
p.line([(.31, 0), (.56, .06), (1.15, .17), (1.60, .22), (1.87, .25), (1.98, .253)], (4, -4)); p.line([(.57, -.21), (1.00, -.30), (1.55, -.37), (1.98, -.39)], (4, -4))
for X, u, r in ((.95, .30, .085), (1.03, -.20, .065), (1.36, -.175, .060)): p.oval(X, u, r, r, 'paint', 146); [bolt(*p.P(X+(r-.013)*np.cos(t), u+(r-.013)*np.sin(t)), 2.0) for t in np.arange(8)*np.pi/4]
p.area([(1.245, -.18), (1.265, -.18), (1.265, 0), (1.245, 0), (1.245, -.18)]); p.area([(1.42, .02), (1.44, .02), (1.44, .16), (1.42, .16), (1.42, .02)])
for i in range(5): p.louvre(.62+.055*i, -.375, -.300)
for X in (.45, .85, 1.25, 1.50, 1.75): bolt(*p.P(X, .10+.10*(X-.45)), 3.2, 'steel')
# DH-4: steel panels round the engine
p = Page(wc.TALL); p.ring(.475, (5,)); p.ring(1.505, (-5,)); p.ring(1.565, (5,)); p.ring(1.82, (4, -4)); joint(p, 2.038)
slot = [(.485+.045*np.cos(t), .625+.075*np.sin(t)) for t in np.linspace(np.pi/2, 3*np.pi/2, 9)]; slot += [(1.755+.045*np.cos(t), .620+.075*np.sin(t)) for t in np.linspace(-np.pi/2, np.pi/2, 9)]; slot = [(max(.482, X), u) for X, u in slot]; p.area(slot+slot[:1])      # long cooling opening over the exhausts
for i in range(7): X = .60+.18*i; q = p.path([(X, .55), (X, .695)]); seam(*q, c=(176, 178, 182))
for i in range(15): p.area([(.545+.077*i, .035), (.545+.077*i, .150), (.561+.077*i, .150), (.561+.077*i, .035), (.545+.077*i, .035)], 'dark', 60, p.T, False)      # louvres on top
p.line([(.475, .505), (1.82, .485)], (4,)); p.line([(.475, .345), (1.82, .335)], (4, -4)); p.line([(.475, -.36), (1.50, -.37)], (4, -4)); p.line([(1.565, -.36), (2.05, -.40)], (4,)); p.line([(1.15, .335), (1.15, -.36)], (4, -4)); p.line([(1.82, .385), (2.05, .385)], (4,))
[bolt(*p.P(X, u), 3.2, 'steel') for X in (.52, .90, 1.10, 1.20, 1.46) for u in (.30, -.32)]; [bolt(*p.P(X, .10), 3.2, 'steel') for X in (.52, 1.10, 1.20, 1.46)]
# Bristol Fighter: aluminium panels, laced and strapped
p = Page(wc.BRISFIT); p.ring(.355, (4,)); p.ring(.46, (5,)); p.ring(1.65, (4, -4)); joint(p, 2.138); p.line([(1.90, .10), (1.90, .66)], (4,)); p.line([(1.90, .10), (1.90, -.44)], (4,))
p.line([(.46, .345), (1.65, .335)], (4,)); p.line([(.46, -.02), (1.65, -.02), (2.15, .145)], (4, -4)); p.line([(.46, -.215), (1.65, -.375), (2.15, -.395)], (4,)); p.line([(1.05, .34), (1.05, -.02)], (4,)); p.line([(1.05, -.02), (1.05, -.29)], (4,))
for i in range(6): X = .69+.146*(i+.5)-.07+.045; p.oval(X, .272, .055, .036)      # the exhausts come out here
for i in range(8): p.louvre(.58+.050*i, -.170, -.085); p.louvre(1.16+.050*i, -.230, -.120)
[bolt(*p.P(X, u), 3.2, 'steel') for X in (.50, .80, 1.01, 1.09, 1.40, 1.61) for u in (.31, .02, -.06)]
for X in (.62, 1.44): q = p.path([(X, -.02), (X, p.w/PX+.02)], p.T); [D['col'].line([(a[0]*K, a[1]*K), (b[0]*K, b[1]*K)], fill=(168, 170, 174), width=5*K) for a, b in zip(q, q[1:])]      # straps

x0, y0, w, h = wc.RECT['end']; fill('rectangle', (x0-8, y0-8, x0+w+8, y0+h+8), 'metal', 140)
for q in range(-3, 4): X = x0+w/2+q*72; seam((X, y0), (X, y0+h)); [bolt(X+8, y0+6+i*17, 1.8, 'iron') for i in range(33)]
for n in wc.SWATCH_M: x, y, w, h = wc.RECT[n]; fill('rectangle', (x-8, y-8, x+w+8, y+h+8), {'steel': 'metal', 'black': 'dark', 'brass': 'metal'}.get(n, n), 128)
x, y, w, h = wc.RECT['brass']; D['col'].rectangle([(x-8)*K, (y-8)*K, (x+w+8)*K, (y+h+8)*K], fill=(190, 158, 92))
save(sys.argv[1], 'kerbach_ww1_cowl', False)

T = f'{sys.argv[1]}/kerbach_ww1_cowl'; G = 'KerbachEngineering/Parts/'; a = np.asarray(Image.open(T+'.png').resize((1024, 1024), Image.BOX), 'f4')/255; mask = np.asarray(Image.open(T+'_MASK.png').convert('RGB'), 'f4')/255; met = np.asarray(Image.open(T+'_MET.png'), 'f4')[..., 0]/255
mean = lambda v: ','.join(f'{float((v*mask[..., i]).sum()/max(1e-6, mask[..., i].sum())):.3f}' for i in range(3))
old = open(f'{sys.argv[1]}/../KerbachEngineering_Recolor.cfg').read(); norms = [l.strip() for l in old.split('\n') if l.strip().startswith('vector = _')][:3]      # the shared sheet's own figures
own = [f'vector = _DiffuseNorm,{mean(a[..., :3]@np.array((.299, .587, .114), "f4"))}', f'vector = _MetalNorm,{mean(met)}', f'vector = _SmoothnessNorm,{mean(a[..., 3])}']
def material(tex, meshes, lines, paint):
    b = ['mode = create', 'shader = '+('TU/Metallic' if paint else 'KSP/Bumped Specular')]+['keyword = TU_RECOLOR']*paint+['mesh = '+m for m in meshes]+(lines if paint else [])+[f'texture = _MainTex,{G}{tex}', f'texture = _BumpMap,{G}{tex}_NRM']+[f'texture = _MetallicGlossMap,{G}{tex}_MET', f'texture = _MaskTex,{G}{tex}_MASK']*paint
    t = '\tMATERIAL\n\t{\n'+''.join(f'\t\t{l}\n' for l in b)
    if not paint: t += '\t\tPROPERTY\n\t\t{\n\t\t\tname = _Shininess\n\t\t\tfloat = 0.35\n\t\t}\n\t\tPROPERTY\n\t\t{\n\t\t\tname = _SpecColor\n\t\t\tcolor = 0.5,0.5,0.5,1.0\n\t\t}\n'
    return t+'\t}\n'
for short, part, title, rest in (('Mercedes', 'kerbach_mercedes_d3a', 'Mercedes D.IIIa, whose Albatros cowl has', ('AltCowl', 'StraightCowl', 'ExtraCowl', 'PlainHub')), ('Liberty', 'kerbach_liberty', 'Liberty L-12, whose DH-4 cowl has', ('AltCowl', 'StraightCowl')), ('Falcon', 'kerbach_falcon', 'Falcon III, whose Bristol Fighter cowl has', ('AltCowl', 'StraightCowl', 'LongPipe'))):
    out = f'''// Recolor support for the {title} a picture of its own: replaces the two looks that KerbachEngineering_Recolor.cfg gives every engine.
// Main = painted panels, Second = bare metal, Detail = dark castings. Needs Textures Unlimited and Module Manager. Written by ww1_cowl_sheet.py.
@PART[{part}]:AFTER[KerbachEngineering]:NEEDS[TexturesUnlimited]
{{
	@MODULE[KSPTextureSwitch]
	{{
		@currentTextureSet = Kerbach_{short}_Default
		@textureSet,0 = Kerbach_{short}_Default
		@textureSet,1 = Kerbach_{short}_Paint
	}}
}}
'''
    for n, name, paint in (('Default', 'Original', 0), ('Paint', 'Recolorable', 1)):
        out += f'KSP_TEXTURE_SET:NEEDS[TexturesUnlimited]\n{{\n\tname = Kerbach_{short}_{n}\n\ttitle = {name}\n\trecolorable = {"true" if paint else "false"}\n'+material('kerbach', ('Core', 'Bare', 'Hub')+rest, norms, paint)+material('kerbach_ww1_cowl', ('Cowl',), own, paint)+('\tCOLORS\n\t{\n\t\tmainColor = kerbach_offwhite\n\t\tsecondColor = kerbach_steel\n\t\tdetailColor = kerbach_casting\n\t}\n' if paint else '')+'}\n'
    open(f'{sys.argv[1]}/../KerbachEngineering_Recolor_{short}.cfg', 'w').write(out)
