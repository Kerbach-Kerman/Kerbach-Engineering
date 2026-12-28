"""Paints the P-40E cowls and spinner of the V-1710, kerbach_v1710_cowl.png (alpha = shine) with _NRM, _MASK and _MET, and writes KerbachEngineering_Recolor_V1710.cfg.
Usage: python v1710_cowl_sheet.py OUTDIR   (GameData/KerbachEngineering/Parts). Places come from v1710_cowl.py; panel lines were measured off Jumpei Temma's P-40E side view.
Both sides share one half, so nothing here may have a left and a right."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import v1710_cowl as mc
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


X = lambda px: px/442.6-.131+mc.TIP                      # the numbers below are pixels of the enlarged drawing: 442.6 to a metre, spinner tip at 58, propeller line at 769
U = lambda py: (769-py)/442.6
def tools(P):
    def path(pts, step=.02):
        q = []
        for a, b in zip(pts, pts[1:]): m = max(1, round(np.hypot(a[0]-b[0], a[1]-b[1])/step)); q += [P(a[0]+(b[0]-a[0])*i/m, a[1]+(b[1]-a[1])*i/m) for i in range(m)]
        return q+[P(*pts[-1])]
    D_ = lambda pts: [(X(a), U(b)) for a, b in pts]
    line = lambda pts, sides=(): (seam(*path(D_(pts)), c=LINE), [rivets(path(D_(pts)), s) for s in sides])
    return path, D_, line, lambda a, b, r=3.4: stud(*P(X(a), U(b)), r)
def cowl(name, sec, end):
    x0, y0, w, h = pad(name, 'paint'); P = lambda x, up: (x0+mc.place(sec, x, up)*mc.PX, y0+(x-mc.X0)*mc.PX); path, D_, line, dz = tools(P)
    def ring(x, sides=(4, -4)): y = y0+(x-mc.X0)*mc.PX; q = [(x0-8, y), (x0+w+8, y)]; seam(*q, c=LINE); [rivets(q, s) for s in sides]
    rivets([(x0-8, y0+9), (x0+w+8, y0+9)]); e = (end-mc.TIP+.131)*442.6
    for q, sides in (([(414, 612), (640, 592), (780, 578), (910, 574), (e, 573)], (5,)), ([(414, 707), (560, 697), (720, 692), (e, 692)], (-5,)), ([(414, 784), (700, 787), (e, 787)], (5,)), ([(414, 858), (500, 863), (620, 868), (870, 870), (e, 870)], (-5,))): line(q, sides)
    line([(508, 700), (508, 784)])                       # joint in the exhaust panel
    for a in (667, 782, 897, 1028, 1140, 1262):
        for d in (-5, 5): rivets(path(D_([(a+d, 586), (a+d, 688)]))); rivets(path(D_([(a+d, 797), (a+d, 855)])))
    for a in (1048, 1210): [rivets(path(D_([(a+d, 698), (a+d, 782)]))) for d in (-5, 5)]
    for q in ((467, 613), (547, 603), (641, 593), (732, 588), (823, 586), (914, 581), (1005, 579), (1096, 579), (1178, 579), (1260, 579), (1342, 579), (428, 627), (427, 678), (427, 750), (429, 826), (459, 853), (554, 857), (645, 858), (732, 860), (828, 862), (921, 862), (1014, 862), (1151, 862), (1220, 862), (1289, 862), (1357, 862)): dz(*q)
    q = path(D_([(1022, 714), (1100, 722), (1180, 732), (1193, 740), (1180, 748), (1100, 760), (1022, 767)])); D['hi'].line([(a*K, b*K) for a, b in q], fill=118, width=3*K); D['ao'].line([(a*K, b*K) for a, b in q], fill=225, width=4*K)      # soft edge of the fairing behind the exhausts
    c = P(X(1280), U(706)); fill('ellipse', (c[0]-7, c[1]-11, c[0]+7, c[1]+11), 'dark', 80)      # small drain
    return ring, P, line, dz
ring, P, line, dz = cowl('cowl', lambda x: mc.whole(x) if x < mc.XF else mc.flare(x), mc.L); ring(mc.L-.012, (-6,)); dz(1378, 770); line([(1389, 885), (1290, 912), (1215, 947), (1180, 985), (1195, 1030), (1228, 1110)]); [dz(*q) for q in ((1353, 903), (1303, 915), (1252, 932), (1206, 954), (1181, 992), (1199, 1030))]      # edge of the wing root
ring, P, line, dz = cowl('nacelle', lambda x: mc.whole(x) if x < mc.XF else mc.tail(.26)(x), 4.45); [ring(x) for x in (3.05, 3.76, 4.29)]
x0, y0, w, h = pad('chin', 'paint'); P = lambda x, up: (x0+mc.chinplace(min(x, mc.XH), up)*mc.PC, y0+(x-mc.XC)*mc.PX); path, D_, line, dz = tools(P); yh = y0+(mc.XH-mc.XC)*mc.PX
line([(499, 868), (499, 1140)], (-4,)); line([(499, 1096), (600, 1128), (700, 1148), (820, 1157), (920, 1158), (1095, 1151)], (5,)); seam((x0-8, yh), (x0+w+8, yh), c=LINE); rivets([(x0, yh-9), (x0+w, yh-9)])
for a, b in ((565, 1055), (620, 1190), (730, 1065), (820, 1030), (920, 1210), (998, 1090)): [rivets(path(D_([(a+d, 880), (a+d, b)]))) for d in (-5, 5)]
for q in ((1084, 1178), (1084, 1206)): dz(*q)
x0, y0, w, h = pad('spinner', 'paint'); y = y0+h-.29*mc.PX*1.06
seam((x0-8, y), (x0+w+8, y), c=LINE); rivets([(x0, y), (x0+w, y)], 6, 12); rivets([(x0, y0+h-46), (x0+w, y0+h-46)], 0, 12)
x0, y0, w, h = pad('scoop', 'paint'); y = y0+14; seam((x0-8, y), (x0+w+8, y), c=LINE); rivets([(x0, y+7), (x0+w, y+7)]); [rivets([(x0+a, y0+20), (x0+a, y0+h)]) for a in (12, w-12)]
x0, y0, w, h = pad('end', 'metal', 140)                  # ribs pressed into the flat end
for q in range(-3, 4): a = x0+w/2+q*58; seam((a, y0), (a, y0+h)); [bolt(a+8, y0+6+i*17, 1.8, 'iron') for i in range(26)]
for n in mc.SWATCH_M: pad(n, {'steel': 'metal', 'black': 'dark'}.get(n, n))
save(sys.argv[1], 'kerbach_v1710_cowl', False)

T = f'{sys.argv[1]}/kerbach_v1710_cowl'; G = 'KerbachEngineering/Parts/'; a = np.asarray(Image.open(T+'.png').resize((1024, 1024), Image.BOX), 'f4')/255; mask = np.asarray(Image.open(T+'_MASK.png').convert('RGB'), 'f4')/255; met = np.asarray(Image.open(T+'_MET.png'), 'f4')[..., 0]/255
mean = lambda v: ','.join(f'{float((v*mask[..., i]).sum()/max(1e-6, mask[..., i].sum())):.3f}' for i in range(3))
old = open(f'{sys.argv[1]}/../KerbachEngineering_Recolor.cfg').read(); norms = [l.strip() for l in old.split('\n') if l.strip().startswith('vector = _')][:3]      # the shared sheet's own figures
own = [f'vector = _DiffuseNorm,{mean(a[..., :3]@np.array((.299, .587, .114), "f4"))}', f'vector = _MetalNorm,{mean(met)}', f'vector = _SmoothnessNorm,{mean(a[..., 3])}']
def material(tex, meshes, lines, paint):
    b = ['mode = create', 'shader = '+('TU/Metallic' if paint else 'KSP/Bumped Specular')]+['keyword = TU_RECOLOR']*paint+['mesh = '+m for m in meshes]+(lines if paint else [])+[f'texture = _MainTex,{G}{tex}', f'texture = _BumpMap,{G}{tex}_NRM']+[f'texture = _MetallicGlossMap,{G}{tex}_MET', f'texture = _MaskTex,{G}{tex}_MASK']*paint
    t = '\tMATERIAL\n\t{\n'+''.join(f'\t\t{l}\n' for l in b)
    if not paint: t += '\t\tPROPERTY\n\t\t{\n\t\t\tname = _Shininess\n\t\t\tfloat = 0.35\n\t\t}\n\t\tPROPERTY\n\t\t{\n\t\t\tname = _SpecColor\n\t\t\tcolor = 0.5,0.5,0.5,1.0\n\t\t}\n'
    return t+'\t}\n'
out = '''// Recolor support for the V-1710, whose cowls and spinner have a picture of their own: replaces the two looks that KerbachEngineering_Recolor.cfg gives every engine.
// Main = painted panels, Second = bare metal, Detail = dark castings. Needs Textures Unlimited and Module Manager. Written by v1710_cowl_sheet.py.
@PART[kerbach_v1710]:AFTER[KerbachEngineering]:NEEDS[TexturesUnlimited]
{
	@MODULE[KSPTextureSwitch]
	{
		@currentTextureSet = Kerbach_V1710_Default
		@textureSet,0 = Kerbach_V1710_Default
		@textureSet,1 = Kerbach_V1710_Paint
	}
}
'''
for n, title, paint in (('Default', 'Original', 0), ('Paint', 'Recolorable', 1)):
    out += f'KSP_TEXTURE_SET:NEEDS[TexturesUnlimited]\n{{\n\tname = Kerbach_V1710_{n}\n\ttitle = {title}\n\trecolorable = {"true" if paint else "false"}\n'+material('kerbach', ('Core', 'Bare', 'Hub', 'Keel'), norms, paint)+material('kerbach_v1710_cowl', ('Cowl', 'AltCowl', 'StraightCowl', 'Spinner'), own, paint)+('\tCOLORS\n\t{\n\t\tmainColor = kerbach_offwhite\n\t\tsecondColor = kerbach_steel\n\t\tdetailColor = kerbach_casting\n\t}\n' if paint else '')+'}\n'
open(f'{sys.argv[1]}/../KerbachEngineering_Recolor_V1710.cfg', 'w').write(out)
