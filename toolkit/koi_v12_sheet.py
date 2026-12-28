"""Paints the pictures of the early V12s (koi_v12.py): kerbach_<id>.png (engine and blade) and kerbach_<id>_cowl.png (cowls and spinner, alpha = shine) with _NRM, _MASK and _MET, and writes KerbachEngineering_Recolor_<ID>.cfg.
Usage: python koi_v12_sheet.py OUTDIR id   (GameData/KerbachEngineering/Parts). What is painted where is data in koi_v12_cowl.py (SPECS). Both sides of the cowl share one half, so nothing may have a left and a right."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import koi_v12_cowl as mc, v12_sheet
from turret_sheet import fill, seam, bolt, save, D, K, np
from PIL import Image, ImageDraw, ImageFont
LINE = (118, 120, 124); out, id = sys.argv[1:3]; c = mc.Cowl(id); G = c.spec; PX = c.PX
# engine enamel, castings, lettering, blade front and back, tip, number of blades, stencil on the blade
FINISH = dict(am38=((25, 26, 28), (128, 141, 144), (196, 199, 198), (30, 31, 33), (30, 31, 33), (196, 160, 50), 3, 'PROPELLER DWG NO 38|DIA 3.4 M'),
 am42=((25, 26, 28), (128, 141, 144), (196, 199, 198), (30, 31, 33), (30, 31, 33), (196, 160, 50), 3, 'PROPELLER DWG NO 42|DIA 3.6 M'),
 merlin3=((26, 27, 29), (150, 152, 155), (176, 44, 34), (32, 33, 34), (32, 33, 34), (214, 170, 48), 3, 'PROPELLER DWG NO 3|DIA 10 FT 9 IN'),
 jumo211=((32, 33, 35), (126, 131, 134), (190, 192, 194), (52, 60, 52), (52, 60, 52), (52, 60, 52), 3, 'PROPELLER DWG NO 211|DIA 3.4 M'),
 jumo213=((32, 33, 35), (126, 131, 134), (190, 192, 194), (52, 60, 52), (52, 60, 52), (52, 60, 52), 3, 'PROPELLER DWG NO 213|DIA 3.5 M'),
 bmw6=((30, 31, 33), (152, 154, 156), (196, 199, 198), (150, 152, 154), (40, 41, 43), (150, 152, 154), 2, 'PROPELLER DWG NO 6|DIA 3.1 M'),
 kestrel=((26, 27, 29), (150, 152, 155), (176, 44, 34), (104, 70, 40), (104, 70, 40), (150, 118, 62), 2, 'PROPELLER DWG NO 640|DIA 10 FT 9 IN'))[id]
en, me, ink, bf, bb, tip, nb, words = FINISH
v12_sheet.paint(out, 'kerbach_'+id, enamel=en, metal=me, ink=ink, blade=(bf, bb), tip=tip, blades=nb, stencil=False, seed=100+len(id)+nb)
f = f'{out}/kerbach_{id}.png'; im = Image.open(f); al = im.getchannel('A'); im = im.convert('RGB'); d = ImageDraw.Draw(im); font = ImageFont.truetype(v12_sheet.here+'/SairaStencilOne-Regular.ttf', 9)
for y, q in ((512, bf), (576, bb)):
    if id == 'kestrel':                                  # laminated wood: long grain, brass sheath on the leading edge at the tip
        rng = np.random.default_rng(6)
        for i in range(0, 64, 2): t = int(rng.integers(-16, 17)); d.line((512, y+i, 1023, y+i+int(rng.integers(-2, 3))), fill=tuple(max(0, v+t) for v in q), width=2)
        d.polygon([(860, y), (1023, y), (1023, y+26), (960, y+14)], fill=(150, 124, 70)); [d.ellipse((x, y+4, x+2, y+6), fill=(90, 72, 40)) for x in range(872, 1020, 9)]
    c_ = (206, 200, 170) if sum(q) < 330 else (50, 52, 54)
    for i, t in enumerate(('KERBACH ENGINEERING', *words.split('|'))): d.text((664, y+16+i*11), t, font=font, fill=c_)
im.putalpha(al); im.save(f)

def pad(n, m, hi=128): x, y, w, h = c.RECT[n]; fill('rectangle', (x-8, y-8, x+w+8, y+h+8), m, hi); return x, y, w, h
def dot(x, y, r=1.0): b = [(x-r)*K, (y-r)*K, (x+r)*K, (y+r)*K]; D['hi'].ellipse(b, fill=150); D['col'].ellipse(b, fill=(194, 196, 199))
def stud(x, y, r=3.4): b = [(x-r)*K, (y-r)*K, (x+r)*K, (y+r)*K]; D['col'].ellipse(b, fill=(200, 202, 205), outline=(120, 122, 126), width=K); D['hi'].ellipse(b, outline=70, width=2*K); D['col'].line([(x-r*.55)*K, y*K, (x+r*.55)*K, y*K], fill=(96, 98, 102), width=K)
def rivets(q, side=0, gap=9.):
    d = np.r_[0, np.cumsum([np.hypot(b[0]-a[0], b[1]-a[1]) for a, b in zip(q, q[1:])])]
    for t in np.arange(gap/2, d[-1], gap): i = min(len(q)-2, max(0, int(np.searchsorted(d, t))-1)); u = (t-d[i])/max(1e-6, d[i+1]-d[i]); dx, dy = q[i+1][0]-q[i][0], q[i+1][1]-q[i][1]; e = max(1e-6, np.hypot(dx, dy)); dot(q[i][0]+dx*u-dy/e*side, q[i][1]+dy*u+dx/e*side)
def cowl(name, sec, end):
    x0, y0, w, h = pad(name, 'paint'); P = lambda x, u: (x0+mc.place(sec(x), u)*PX, y0+c.along(name, x)*PX)
    def path(pts, step=.025):
        q = []
        for a, b in zip(pts, pts[1:]): m = max(1, round(np.hypot(a[0]-b[0], a[1]-b[1])/step)); q += [P(a[0]+(b[0]-a[0])*i/m, a[1]+(b[1]-a[1])*i/m) for i in range(m)]
        return q+[P(*pts[-1])]
    def ring(x, sides=(5, -5)): y = y0+c.along(name, x)*PX; q = [(x0-8, y), (x0+w+8, y)]; seam(*q, c=LINE); [rivets(q, s) for s in sides]
    oval = lambda x, u, a, b, n=2.: [P(x+a*np.sign(np.cos(t))*abs(np.cos(t))**(2/n), u+b*np.sign(np.sin(t))*abs(np.sin(t))**(2/n)) for t in np.linspace(0, 2*np.pi, 28)]
    for x in G['rings']: ring(x)
    for pts, sides in G['joints']:
        if name == 'nacelle' and max(p[0] for p in pts) > c.XF: continue
        q = path(pts); seam(*q, c=LINE); [rivets(q, s) for s in sides]
    for x, a, b in G['rows']:
        if name == 'cowl' or x < c.XF: rivets(path([(x, a), (x, b)]))
    for x, u, a, b in G['hatches']:
        if name == 'cowl' or x < c.XF: q = oval(x, u, a, b, 5); seam(*q, c=LINE); [stud(*P(x+s*a*.72, u+t*b*.6), 2.4) for s in (1, -1) for t in ((1, -1) if b > .04 else (0,))]
    for x, u in G['studs']:
        if name == 'cowl' or x < c.XF: stud(*P(x, u))
    for x, u, a, b in G['holes']: q = oval(x, u, a, b); fill('polygon', q, 'dark', 70); seam(*q, c=LINE)
    if G['slot']:                                        # heat shield round the exhausts
        a, b, lo, hi = G['slot']; m = .028; q = path([(a-m, lo-m), (a-m, hi+m), (b+m, hi+m), (b+m, lo-m), (a-m, lo-m)]); seam(*q, c=LINE); rivets(q, 5, 12)
    return ring
ring = cowl('cowl', c.ring, c.L); ring(c.L-.012, (-6,)); ring = cowl('nacelle', c.nac[.27], c.TAIL); [ring(c.XF+(c.TAIL-c.XF)*t, (-5, 5)) for t in (.13, .40, .63, .985)]
x0, y0, w, h = pad('spinner', 'paint')
for t in (.62, .94): y = y0+h*t; seam((x0-8, y), (x0+w+8, y), c=LINE); rivets([(x0, y), (x0+w, y)], -5, 14)
[stud(x0+w*(i+.5)/8, y0+h*.94-16, 2.6) for i in range(8)]
for n in ('top', 'chin'):                                # housings: doubling at the mouth, rivets at the frames, a joint down the middle
    x0, y0, w, h = pad(n, 'paint'); seam((x0-8, y0+.06*PX), (x0+w+8, y0+.06*PX), c=LINE); [rivets([(x0, y0+u*PX), (x0+w, y0+u*PX)], 0, 8) for u in (.035, .24, .27, .52, .55, .85) if u*PX < h-6]
    if n == 'chin':
        for s in (-.25, .25): rivets([(x0+w/2+s*PX, y0+.07*PX), (x0+w/2+s*PX, y0+h)], 0, 9)
        seam((x0-8, y0+.70*PX), (x0+w+8, y0+.70*PX), c=LINE)
x0, y0, w, h = pad('matrix', 'iron', 90)                 # honeycomb of the radiators
for i in range(-1, 34):
    for j in range(-1, 20): cx, cy = x0+(i+.5*(j % 2))*9.4, y0+j*8.2; D['col'].ellipse([(cx-3.3)*K, (cy-3.3)*K, (cx+3.3)*K, (cy+3.3)*K], fill=(16, 17, 18)); D['hi'].ellipse([(cx-3.3)*K, (cy-3.3)*K, (cx+3.3)*K, (cy+3.3)*K], fill=40)
x0, y0, w, h = pad('end', 'metal', 140)                  # ribs pressed into the flat end
for q in range(-3, 4): X = x0+w/2+q*72; seam((X, y0), (X, y0+h)); [bolt(X+8, y0+6+i*17, 1.8, 'iron') for i in range(33)]
for n in mc.SWATCH_M: pad(n, {'steel': 'metal', 'black': 'dark'}.get(n, n))
save(out, f'kerbach_{id}_cowl', False)

T = f'{out}/kerbach_{id}_cowl'; G_ = 'KerbachEngineering/Parts/'; a = np.asarray(Image.open(T+'.png').resize((1024, 1024), Image.BOX), 'f4')/255; mask = np.asarray(Image.open(T+'_MASK.png').convert('RGB').resize((1024, 1024), Image.BOX), 'f4')/255; met = np.asarray(Image.open(T+'_MET.png').resize((1024, 1024), Image.BOX), 'f4')[..., 0]/255
mean = lambda v: ','.join(f'{float((v*mask[..., i]).sum()/max(1e-6, mask[..., i].sum())):.3f}' for i in range(3))
old = open(f'{out}/../KerbachEngineering_Recolor.cfg').read(); norms = [l.strip() for l in old.split('\n') if l.strip().startswith('vector = _')][:3]      # the shared sheet's own figures
own = [f'vector = _DiffuseNorm,{mean(a[..., :3]@np.array((.299, .587, .114), "f4"))}', f'vector = _MetalNorm,{mean(met)}', f'vector = _SmoothnessNorm,{mean(a[..., 3])}']
def material(tex, meshes, lines, paint):
    b = ['mode = create', 'shader = '+('TU/Metallic' if paint else 'KSP/Bumped Specular')]+['keyword = TU_RECOLOR']*paint+['mesh = '+m for m in meshes]+(lines if paint else [])+[f'texture = _MainTex,{G_}{tex}', f'texture = _BumpMap,{G_}{tex}_NRM']+[f'texture = _MetallicGlossMap,{G_}{tex}_MET', f'texture = _MaskTex,{G_}{tex}_MASK']*paint
    t = '\tMATERIAL\n\t{\n'+''.join(f'\t\t{l}\n' for l in b)
    if not paint: t += '\t\tPROPERTY\n\t\t{\n\t\t\tname = _Shininess\n\t\t\tfloat = 0.35\n\t\t}\n\t\tPROPERTY\n\t\t{\n\t\t\tname = _SpecColor\n\t\t\tcolor = 0.5,0.5,0.5,1.0\n\t\t}\n'
    return t+'\t}\n'
U = id.upper(); txt = f'''// Recolor support for the {U}, whose cowls and spinner have a picture of their own: replaces the two looks that KerbachEngineering_Recolor.cfg gives every engine.
// Main = painted panels, Second = bare metal, Detail = dark castings. Needs Textures Unlimited and Module Manager. Written by koi_v12_sheet.py.
@PART[kerbach_{id}]:AFTER[KerbachEngineering]:NEEDS[TexturesUnlimited]
{{
	@MODULE[KSPTextureSwitch]
	{{
		@currentTextureSet = Kerbach_{U}_Default
		@textureSet,0 = Kerbach_{U}_Default
		@textureSet,1 = Kerbach_{U}_Paint
	}}
}}
'''
for n, title, paint in (('Default', 'Original', 0), ('Paint', 'Recolorable', 1)):
    txt += f'KSP_TEXTURE_SET:NEEDS[TexturesUnlimited]\n{{\n\tname = Kerbach_{U}_{n}\n\ttitle = {title}\n\trecolorable = {"true" if paint else "false"}\n'+material('kerbach', ('Core', 'Bare', 'Hub'), norms, paint)+material(f'kerbach_{id}_cowl', ('Cowl', 'AltCowl', 'StraightCowl', 'Spinner'), own, paint)+('\tCOLORS\n\t{\n\t\tmainColor = kerbach_offwhite\n\t\tsecondColor = kerbach_steel\n\t\tdetailColor = kerbach_casting\n\t}\n' if paint else '')+'}\n'
open(f'{out}/../KerbachEngineering_Recolor_{U}.cfg', 'w').write(txt)
