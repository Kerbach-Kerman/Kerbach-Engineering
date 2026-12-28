"""Paints the DB 605's cowls and spinner, kerbach_db605_cowl.png (alpha = shine) with _NRM, _MASK and _MET, and writes KerbachEngineering_Recolor_DB605.cfg.
Usage: python db605_cowl_sheet.py OUTDIR   (GameData/KerbachEngineering/Parts). Places come from db605_cowl.py; panel lines were measured off a Bf 109 G-6 side drawing.
Both sides share one half, so nothing here may have a left and a right."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import db605_cowl as mc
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

def cowl(name, sec, end, stations):
    x0, y0, w, h = pad(name, 'paint'); X = lambda x: x+mc.TIP                          # the drawing's distances start at the spinner's tip
    P = lambda x, up: (x0+mc.place(sec, x, up, stations)*mc.PX, y0+(x-mc.X0)*mc.PX); Q = lambda x, d: (x0+d*mc.PX, y0+(x-mc.X0)*mc.PX)      # Q: by distance from the crown
    def path(pts, step=.02, f=P):
        q = []
        for a, b in zip(pts, pts[1:]): m = max(1, round(np.hypot(a[0]-b[0], a[1]-b[1])/step)); q += [f(X(a[0]+(b[0]-a[0])*i/m), a[1]+(b[1]-a[1])*i/m) for i in range(m)]
        return q+[f(X(pts[-1][0]), pts[-1][1])]
    line = lambda pts, sides=(), f=P: (seam(*path(pts, f=f), c=LINE), [rivets(path(pts, f=f), s) for s in sides])
    def ring(x, sides=(4, -4)): y = y0+(x-mc.X0)*mc.PX; q = [(x0-8, y), (x0+w+8, y)]; seam(*q, c=LINE); [rivets(q, s) for s in sides]
    ring(X(.813), (6, -6)); u = -.026; line([(.813, u), (end, u)], (-8,)); line([(.813, -.200), (2.127, -.200)], (8,)); line([(.554, -.076), (.813, -.082)], (6,)); line([(2.127, u-.03), (2.127, -.56)], (5, -5))
    line([(1.68, .40), (1.68, u)], (5,)); line([(1.306, -.20), (1.306, -.52)], (5,)); line([(2.127, -.19), (2.566, -.115)], (5,))
    rows = [path([(.90, .405), (1.962, .475)])]; seam(*rows[0], c=LINE); line([(.90, .112), (1.962, .112)], f=Q); line([(.90, .405), (.90, .435)]); line([(1.962, .475), (1.962, .55)])                 # panel round the gun groove
    for d in (.055, .085): rivets(path([(.83, d), (2.54, d)], f=Q))
    y0_, y1_ = (Q(X(v), 0)[1] for v in (1.02, 2.51)); fill('rectangle', (x0-8, y0_, x0+4, y1_), 'metal', 150); [seam((x0-8, v), (x0+4, v), c=LINE) for v in np.arange(y0_, y1_, 18)]                       # hinge of the two upper panels
    for a, b in (((.86, .235), (2.24, .30)), ((.86, .215), (2.24, .28)), ((.86, .015), (1.93, .02))): rivets(path([a, b]))
    for x in (.592, .72, .845, 1.446, 1.466, 1.92, 1.955): rivets(path([(x, .36 if x > .8 else .30), (x, u+.03 if x > .8 else -.05)]))
    for x in (.592, .72): rivets(path([(x, -.10), (x, -.37)]))
    for x in (.87, .905, 1.42, 1.46, 1.70, 1.75, 2.04, 2.08): rivets(path([(x, -.225), (x, -.43)]))
    for a in (-.34, -.365): rivets(path([(.905, a), (1.39, a-.01)]))
    for a, b, p, q in ((.636, .664, -.082, -.185), (.920, .947, .078, -.018), (.873, .901, -.206, -.29), (2.042, 2.070, -.206, -.29), (1.918, 1.946, .022, -.020), (2.443, 2.471, .062, -.018)):       # latches
        r = [P(X(a), p), P(X(b), p), P(X(b), q), P(X(a), q)]; fill('polygon', r, 'metal', 165); seam(*r, r[0], c=LINE)
    for x in (2.35, 2.40): r = path([(x, .055), (x+.018, .035), (x+.018, .010), (x, -.010)]); fill('polygon', r, 'dark', 80)
    for x in (2.435, 2.468): r = [P(X(x+a), b) for a, b in ((0, -.045), (.012, -.045), (.012, -.075), (0, -.075))]; fill('polygon', r, 'dark', 80)
    return ring, P
ring, P = cowl('cowl', lambda x: mc.ring(x) if x < mc.XF else mc.flare(x), 2.566, mc.FRONT+mc.BACK_X[1:]); ring(mc.L-.017, (-6,))
TAIL = mc.tail(.24); ring, P = cowl('nacelle', lambda x: mc.ring(x) if x < mc.XF else TAIL(x), 3.30, mc.FRONT+mc.TAIL_X[1:]); [ring(x) for x in (2.60, 3.17, 3.62, 4.05)]
x0, y0, w, h = pad('spinner', 'paint')                   # joints of the nose cap and the back plate
d = [0]; [d.append(d[-1]+np.hypot(b[0]-a[0], b[1]-a[1])) for a, b in zip(mc.SPIN, mc.SPIN[1:])]
for x, side in ((.172, 6), (.51, -6)): y = y0+float(np.interp(x+mc.TIP, [q[0] for q in mc.SPIN], d))*mc.PX; seam((x0-8, y), (x0+w+8, y), c=LINE); rivets([(x0, y), (x0+w, y)], side, 14)
x0, y0, w, h = pad('end', 'metal', 140)                  # ribs pressed into the flat end
for q in range(-3, 4): X = x0+w/2+q*72; seam((X, y0), (X, y0+h)); [bolt(X+8, y0+6+i*17, 1.8, 'iron') for i in range(33)]
for n in mc.SWATCH_M: pad(n, {'steel': 'metal', 'black': 'dark'}.get(n, n))
save(sys.argv[1], 'kerbach_db605_cowl', False)

T = f'{sys.argv[1]}/kerbach_db605_cowl'; G = 'KerbachEngineering/Parts/'; a = np.asarray(Image.open(T+'.png').resize((1024, 1024), Image.BOX), 'f4')/255; mask = np.asarray(Image.open(T+'_MASK.png').convert('RGB'), 'f4')/255; met = np.asarray(Image.open(T+'_MET.png'), 'f4')[..., 0]/255
mean = lambda v: ','.join(f'{float((v*mask[..., i]).sum()/max(1e-6, mask[..., i].sum())):.3f}' for i in range(3))
old = open(f'{sys.argv[1]}/../KerbachEngineering_Recolor.cfg').read(); norms = [l.strip() for l in old.split('\n') if l.strip().startswith('vector = _')][:3]      # the shared sheet's own figures
own = [f'vector = _DiffuseNorm,{mean(a[..., :3]@np.array((.299, .587, .114), "f4"))}', f'vector = _MetalNorm,{mean(met)}', f'vector = _SmoothnessNorm,{mean(a[..., 3])}']
def material(tex, meshes, lines, paint):
    b = ['mode = create', 'shader = '+('TU/Metallic' if paint else 'KSP/Bumped Specular')]+['keyword = TU_RECOLOR']*paint+['mesh = '+m for m in meshes]+(lines if paint else [])+[f'texture = _MainTex,{G}{tex}', f'texture = _BumpMap,{G}{tex}_NRM']+[f'texture = _MetallicGlossMap,{G}{tex}_MET', f'texture = _MaskTex,{G}{tex}_MASK']*paint
    t = '\tMATERIAL\n\t{\n'+''.join(f'\t\t{l}\n' for l in b)
    if not paint: t += '\t\tPROPERTY\n\t\t{\n\t\t\tname = _Shininess\n\t\t\tfloat = 0.35\n\t\t}\n\t\tPROPERTY\n\t\t{\n\t\t\tname = _SpecColor\n\t\t\tcolor = 0.5,0.5,0.5,1.0\n\t\t}\n'
    return t+'\t}\n'
out = '''// Recolor support for the DB 605, whose cowls and spinner have a picture of their own: replaces the two looks that KerbachEngineering_Recolor.cfg gives every engine.
// Main = painted panels, Second = bare metal, Detail = dark castings. Needs Textures Unlimited and Module Manager. Written by db605_cowl_sheet.py.
@PART[kerbach_db605]:AFTER[KerbachEngineering]:NEEDS[TexturesUnlimited]
{
	@MODULE[KSPTextureSwitch]
	{
		@currentTextureSet = Kerbach_DB605_Default
		@textureSet,0 = Kerbach_DB605_Default
		@textureSet,1 = Kerbach_DB605_Paint
	}
}
'''
for n, title, paint in (('Default', 'Original', 0), ('Paint', 'Recolorable', 1)):
    out += f'KSP_TEXTURE_SET:NEEDS[TexturesUnlimited]\n{{\n\tname = Kerbach_DB605_{n}\n\ttitle = {title}\n\trecolorable = {"true" if paint else "false"}\n'+material('kerbach', ('Core', 'Bare', 'Hub'), norms, paint)+material('kerbach_db605_cowl', ('Cowl', 'AltCowl', 'StraightCowl', 'Spinner'), own, paint)+('\tCOLORS\n\t{\n\t\tmainColor = kerbach_offwhite\n\t\tsecondColor = kerbach_steel\n\t\tdetailColor = kerbach_casting\n\t}\n' if paint else '')+'}\n'
open(f'{sys.argv[1]}/../KerbachEngineering_Recolor_DB605.cfg', 'w').write(out)
