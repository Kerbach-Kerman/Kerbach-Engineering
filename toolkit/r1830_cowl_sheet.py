"""Paints the Wildcat cowl of the R-1830, kerbach_r1830_cowl.png (alpha = shine) with _NRM, _MASK and _MET, and writes KerbachEngineering_Recolor_R1830.cfg.
Usage: python r1830_cowl_sheet.py OUTDIR   (GameData/KerbachEngineering/Parts). Places come from r1830_cowl.py; panel lines were measured off Jumpei Temma's F4F-4 side drawing, metres behind the cowl's lip and above the propeller line.
Both sides share one half, so nothing here may have a left and a right."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import r1830_cowl as rc
from turret_sheet import fill, seam, bolt, save, D, K, np
from PIL import Image
LINE = (118, 120, 124)
def pad(n, c, hi=128): x, y, w, h = rc.RECT[n]; fill('rectangle', (x-8, y-8, x+w+8, y+h+8), c, hi); return x, y, w, h
def dot(x, y, r=1.5): b = [(x-r)*K, (y-r)*K, (x+r)*K, (y+r)*K]; D['hi'].ellipse(b, fill=150); D['col'].ellipse(b, fill=(196, 198, 201))
def stud(x, y, r=5.4): b = [(x-r)*K, (y-r)*K, (x+r)*K, (y+r)*K]; D['col'].ellipse(b, fill=(200, 202, 205), outline=(120, 122, 126), width=K); D['hi'].ellipse(b, outline=70, width=2*K); D['col'].line([(x-r*.55)*K, y*K, (x+r*.55)*K, y*K], fill=(96, 98, 102), width=K)
def line_(*q): D['hi'].line([(x*K, y*K) for x, y in q], fill=40, width=5*K, joint='curve'); D['col'].line([(x*K, y*K) for x, y in q], fill=LINE, width=3*K, joint='curve')
def P(x, up):
    x += rc.LIP; return x0+rc.down(x, rc.angle(x, up))*rc.PX, y0+rc.run(x)*rc.PX
def path(pts, step=.02):
    q = []
    for a, b in zip(pts, pts[1:]): m = max(1, round(np.hypot(a[0]-b[0], a[1]-b[1])/step)); q += [P(a[0]+(b[0]-a[0])*i/m, a[1]+(b[1]-a[1])*i/m) for i in range(m)]
    return q+[P(*pts[-1])]
x0, y0, w, h = pad('cowl', 'paint'); Y = lambda x: y0+rc.run(x+rc.LIP)*rc.PX; B, F, G, S, E = (v-rc.LIP for v in (rc.BEAD, rc.FLAP, rc.GAP, rc.STEP, rc.L)); half = lambda x: rc.down(x+rc.LIP, -90)*rc.PX
def row(x, us): [stud(*P(x, u)) for u in us]
line_((x0-8, Y(B)), (x0+w+8, Y(B))); [dot(x0+q, Y(B)-9) for q in np.arange(8, w, 16)]
row(.342, (.675, .637, .585, .53, .42, .345, .255, .16, .055, -.092, -.215, -.297, -.385, -.45, -.48, -.535, -.58, -.632, -.668))      # fasteners of the ring cowl
row(.765, (.712, .665, .58, .485, .455, .345, .21, .07, -.09, -.23, -.38, -.505, -.51, -.637, -.70))
for a, b in (((.321, .437), (F, .473)), ((.321, -.463), (F, -.498))):
    line_(*path([a, b]))
    for x in (.46, .60): u = a[1]+(b[1]-a[1])*(x-a[0])/(b[0]-a[0]); [stud(*P(x, u+d)) for d in (.017, -.017)]
line_((x0-8, Y(F)), (x0+w+8, Y(F)))
ang = lambda x, a: x0+rc.down(x+rc.LIP, a)*rc.PX
for a, b in rc.FLAPS:                                    # the flaps' edges, and their hinge rivets
    for q in (a, b): line_(*[(ang(x, q), Y(x)) for x in np.linspace(F, G, 9)])
    [dot(ang(F+.02, a+(b-a)*t), Y(F+.02)) for t in np.linspace(.06, .94, 9)]; [dot(ang(F+.045, a+(b-a)*t), Y(F+.045)) for t in np.linspace(.06, .94, 9)]
line_(*path([(S, .626), (E, .662)])); line_(*path([(S, .520), (E, .557)])); line_(*path([(S, 0), (E-.05, 0)])); line_(*path([(S, -.672), (E, -.762)]))
row(S+.022, (.707, .643, .605, .50, .42, .285, .15, .016, -.018, -.168, -.318, -.46, -.583, -.665))
for x, u in ((1.17, .655), (1.30, .67), (1.17, .515), (1.30, .528), (1.17, .016), (1.17, -.018), (1.32, .016), (1.32, -.018), (1.14, -.695), (1.24, -.722), (1.345, -.747)): stud(*P(x, u))
q = [P(1.215+.155*np.cos(t)-.02*np.cos(2*t), -.160+.041*np.sin(t)) for t in np.linspace(0, 2*np.pi, 40)]; fill('polygon', q, 'dark', 70); line_(*q)      # slit ahead of the wing's root
[dot(x0+t, Y(E)-10) for t in np.arange(8, w, 16)]
x0, y0, w, h = pad('end', 'metal', 140)                  # ribs pressed into the flat end
for q in range(-4, 5): X = x0+w/2+q*84; seam((X, y0), (X, y0+h)); [bolt(X+9, y0+8+i*22, 2.2, 'iron') for i in range(34)]
for n in rc.SWATCH_M: pad(n, {'steel': 'metal', 'black': 'dark'}.get(n, n))
save(sys.argv[1], 'kerbach_r1830_cowl', False)

T = f'{sys.argv[1]}/kerbach_r1830_cowl'; G = 'KerbachEngineering/Parts/'; a = np.asarray(Image.open(T+'.png').resize((1024, 1024), Image.BOX), 'f4')/255; mask = np.asarray(Image.open(T+'_MASK.png').convert('RGB'), 'f4')/255; met = np.asarray(Image.open(T+'_MET.png'), 'f4')[..., 0]/255
mean = lambda v: ','.join(f'{float((v*mask[..., i]).sum()/max(1e-6, mask[..., i].sum())):.3f}' for i in range(3))
old = open(f'{sys.argv[1]}/../KerbachEngineering_Recolor.cfg').read(); norms = [l.strip() for l in old.split('\n') if l.strip().startswith('vector = _')][:3]      # the shared sheet's own figures
own = [f'vector = _DiffuseNorm,{mean(a[..., :3]@np.array((.299, .587, .114), "f4"))}', f'vector = _MetalNorm,{mean(met)}', f'vector = _SmoothnessNorm,{mean(a[..., 3])}']
def material(tex, meshes, lines, paint):
    b = ['mode = create', 'shader = '+('TU/Metallic' if paint else 'KSP/Bumped Specular')]+['keyword = TU_RECOLOR']*paint+['mesh = '+m for m in meshes]+(lines if paint else [])+[f'texture = _MainTex,{G}{tex}', f'texture = _BumpMap,{G}{tex}_NRM']+[f'texture = _MetallicGlossMap,{G}{tex}_MET', f'texture = _MaskTex,{G}{tex}_MASK']*paint
    t = '\tMATERIAL\n\t{\n'+''.join(f'\t\t{l}\n' for l in b)
    if not paint: t += '\t\tPROPERTY\n\t\t{\n\t\t\tname = _Shininess\n\t\t\tfloat = 0.35\n\t\t}\n\t\tPROPERTY\n\t\t{\n\t\t\tname = _SpecColor\n\t\t\tcolor = 0.5,0.5,0.5,1.0\n\t\t}\n'
    return t+'\t}\n'
out = '''// Recolor support for the R-1830, whose Wildcat cowl has a picture of its own: replaces the two looks that KerbachEngineering_Recolor.cfg gives every engine.
// Main = painted panels, Second = bare metal, Detail = dark castings. Needs Textures Unlimited and Module Manager. Written by r1830_cowl_sheet.py.
@PART[kerbach_r1830]:AFTER[KerbachEngineering]:NEEDS[TexturesUnlimited]
{
	@MODULE[KSPTextureSwitch]
	{
		@currentTextureSet = Kerbach_R1830_Default
		@textureSet,0 = Kerbach_R1830_Default
		@textureSet,1 = Kerbach_R1830_Paint
	}
}
'''
for n, title, paint in (('Default', 'Original', 0), ('Paint', 'Recolorable', 1)):
    out += f'KSP_TEXTURE_SET:NEEDS[TexturesUnlimited]\n{{\n\tname = Kerbach_R1830_{n}\n\ttitle = {title}\n\trecolorable = {"true" if paint else "false"}\n'+material('kerbach', ('Core', 'Bare', 'AltCowl', 'StraightCowl', 'ExtraCowl', 'Hub'), norms, paint)+material('kerbach_r1830_cowl', ('Cowl',), own, paint)+('\tCOLORS\n\t{\n\t\tmainColor = kerbach_offwhite\n\t\tsecondColor = kerbach_steel\n\t\tdetailColor = kerbach_casting\n\t}\n' if paint else '')+'}\n'
open(f'{sys.argv[1]}/../KerbachEngineering_Recolor_R1830.cfg', 'w').write(out)
