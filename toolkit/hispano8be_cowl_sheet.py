"""Paints the Hispano-Suiza 8Be's SPAD cowls, kerbach_hispano8_cowl.png (alpha = shine) with _NRM, _MASK and _MET, and writes KerbachEngineering_Recolor_Hispano8.cfg.
Usage: python hispano8be_cowl_sheet.py OUTDIR   (GameData/KerbachEngineering/Parts). Places come from hispano8be_cowl.py; panel lines, louvres and openings were measured off the same drawing.
Both sides share one half, so nothing here may have a left and a right."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import hispano8be_cowl as mc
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
    x0, y0, w, h = pad(name, 'paint'); P = lambda x, up: (x0+mc.place(sec, x, up)*mc.PX, y0+(x-mc.X0)*mc.PX)
    def top(x, side):                                    # a place on the crown, by its distance from the middle
        Q = sec(x)[12::-1]; d = mc.down(sec(x))[12::-1]
        for (a, _), (b, _), p, q in zip(Q, Q[1:], d, d[1:]):
            if a-1e-6 <= side <= b: return x0+(p+(q-p)*(side-a)/(b-a))*mc.PX, y0+(x-mc.X0)*mc.PX
    def path(pts, step=.02, at=P):
        q = []
        for a, b in zip(pts, pts[1:]): m = max(1, round(np.hypot(a[0]-b[0], a[1]-b[1])/step)); q += [at(a[0]+(b[0]-a[0])*i/m, a[1]+(b[1]-a[1])*i/m) for i in range(m)]
        return q+[at(*pts[-1])]
    def ring(x, sides=(4, -4)): y = y0+(x-mc.X0)*mc.PX; q = [(x0-8, y), (x0+w+8, y)]; seam(*q, c=LINE); [rivets(q, s) for s in sides]
    line = lambda pts, sides=(), at=P: (seam(*path(pts, at=at), c=LINE), [rivets(path(pts, at=at), s) for s in sides])
    def slot(x, u0, u1, lean=.008, half=.0085): q = path([(x-half+lean, u1), (x+half+lean, u1), (x+half-lean, u0), (x-half-lean, u0), (x-half+lean, u1)]); fill('polygon', q, 'dark', 60); seam(*q[:len(q)//2], c=(206, 208, 211))      # louvre
    ring(.274, (4,)); ring(.408, (5,))
    strip = lambda x0_, x1_, d0, d1: fill('polygon', [(x0+d*mc.PX, y0+(x-mc.X0)*mc.PX) for x, d in ((x0_, d0), (x0_, d1), (x1_, d1), (x1_, d0))], 'dark', 60)      # by distance from the crown
    strip(.210, .250, .860, .935); strip(.210, .250, .995, 1.065)      # slots under the radiator
    mesh = path([(.392, .258), (.384, .222), (.400, .180), (.440, .172), (.60, .212), (.80, .262), (.80, .272), (.42, .272), (.392, .258)])       # wire mesh inlet beside each bank
    fill('polygon', mesh, 'iron', 60); seam(*mesh, c=LINE)
    for i in range(24):
        for j in range(8):
            x, u = .400+.0165*i, .181+.0115*j
            if x > .775 or not (.182+(x-.44)*.245 < u < .266): continue
            a, b = P(x, u); D['col'].ellipse([(a-1.6)*K, (b-1.6)*K, (a+1.6)*K, (b+1.6)*K], fill=(16, 17, 18))
    line([(.408, .142), (.84, .228), (1.10, .228)], (4,)); line([(.60, .284), (end, .284)], (5,))
    out = [(1.05, -.045), (.60, -.045), (.53, -.060), (.482, -.105), (.468, -.160), (.500, -.240), (.580, -.310), (.70, -.345), (.85, -.355), (1.05, -.355), (1.05, -.045)]; line(out, (-6,))      # louvred panel on the side
    line([(1.03, -.085), (.60, -.085), (.54, -.115), (.52, -.160), (.55, -.225), (.64, -.285), (.80, -.310), (.98, -.310), (1.02, -.285), (1.035, -.22), (1.03, -.085)])
    for x, a, b in ((.598, -.198, -.118), (.644, -.198, -.118), (.712, -.158, -.094), (.764, -.158, -.094), (.694, -.262, -.188), (.740, -.262, -.188)): slot(x, a, b)
    for i in range(4): slot(.838+.0515*i, -.174, -.098); slot(.818+.0505*i, -.284, -.212)
    line([(.408, -.350), (.60, -.392), (.80, -.412), (end, -.424)], (4,))
    for i in range(5): x = .492+.045*i; d = mc.place(sec, x, -.348-.21*(x-.408)); strip(x, x+.017, d+.045, d+.105); strip(x, x+.017, d+.165, d+.225)      # and under the belly
    for x in (.8425, .9975, 1.1525): q = path([(x+.045*np.cos(t), .055+.050*np.sin(t)) for t in np.linspace(0, 2*np.pi, 20)]); fill('polygon', q, 'dark', 50); seam(*q, c=LINE)      # holes for the exhaust stubs
    q = path([(.580+.060*np.cos(t), .100+.052*np.sin(t)) for t in np.linspace(0, 2*np.pi, 20)]); fill('polygon', q, 'dark', 50); seam(*q, c=LINE)
    gun = path([(.425, .112), (.75, .112), (.75, .168), (.425, .168), (.412, .140), (.425, .112)], at=top); fill('polygon', gun, 'dark', 60); seam(*gun, c=LINE)      # the troughs of the two machine guns
    q = path([(.47, .129), (.75, .129), (.75, .153), (.47, .153), (.47, .129)], at=top); fill('polygon', q, 'iron', 110)
    for i in range(3): q = path([(.665+.040*i, 0), (.679+.040*i, 0), (.679+.040*i, .050), (.665+.040*i, .050), (.665+.040*i, 0)], at=top); fill('polygon', q, 'dark', 60)
    line([(.70, .090), (.70, 0)], (), top); line([(.75, .250), (min(end, 1.54), .250)], (4,), top)
    for a, b in ((-.150, -.195), (-.205, -.240), (-.250, -.290)): q = path([(1.355, a), (1.425, a), (1.425, b), (1.355, b), (1.355, a)]); fill('polygon', q, 'dark', 60)      # little openings behind the strut
    line([(1.20, .284), (1.20, -.420)], (-5, 5)); [stud(*P(1.175, u)) for u in (.20, -.05, -.20, -.34)]; [stud(*P(.432, u)) for u in (.06, -.06, -.20, -.30, -.43)]
    return ring
ring = cowl('cowl', mc.ring, mc.L-.004)      # behind XF for the skin as it lies once it is matched to the cockpit
ring(mc.L-.012, (-6,))
ring = cowl('nacelle', lambda x: mc.ring(x) if x < mc.XF else mc.tail(.05)(x), 2.86); [ring(x) for x in (1.60, 2.10, 2.55, 2.86)]
x0, y0, w, h = pad('bump', 'paint')                      # bulge over a cam cover: along it from left to right, its crest a quarter of the way down
for i in range(6): x = x0+w*(.20+.09*i); q = [(x, y0+h*.12), (x+6, y0+h*.12), (x+6, y0+h*.36), (x, y0+h*.36)]; fill('polygon', q, 'dark', 60); seam(q[1], q[2], c=(206, 208, 211))
x0, y0, w, h = pad('end', 'metal', 140)                  # ribs pressed into the flat end
for q in range(-3, 4): X = x0+w/2+q*72; seam((X, y0), (X, y0+h)); [bolt(X+8, y0+6+i*17, 1.8, 'iron') for i in range(33)]
for n in mc.SWATCH_M: pad(n, {'steel': 'metal', 'black': 'dark'}.get(n, n))
save(sys.argv[1], 'kerbach_hispano8_cowl', False)

T = f'{sys.argv[1]}/kerbach_hispano8_cowl'; G = 'KerbachEngineering/Parts/'; a = np.asarray(Image.open(T+'.png').resize((1024, 1024), Image.BOX), 'f4')/255; mask = np.asarray(Image.open(T+'_MASK.png').convert('RGB'), 'f4')/255; met = np.asarray(Image.open(T+'_MET.png'), 'f4')[..., 0]/255
mean = lambda v: ','.join(f'{float((v*mask[..., i]).sum()/max(1e-6, mask[..., i].sum())):.3f}' for i in range(3))
old = open(f'{sys.argv[1]}/../KerbachEngineering_Recolor.cfg').read(); norms = [l.strip() for l in old.split('\n') if l.strip().startswith('vector = _')][:3]      # the shared sheet's own figures
own = [f'vector = _DiffuseNorm,{mean(a[..., :3]@np.array((.299, .587, .114), "f4"))}', f'vector = _MetalNorm,{mean(met)}', f'vector = _SmoothnessNorm,{mean(a[..., 3])}']
def material(tex, meshes, lines, paint):
    b = ['mode = create', 'shader = '+('TU/Metallic' if paint else 'KSP/Bumped Specular')]+['keyword = TU_RECOLOR']*paint+['mesh = '+m for m in meshes]+(lines if paint else [])+[f'texture = _MainTex,{G}{tex}', f'texture = _BumpMap,{G}{tex}_NRM']+[f'texture = _MetallicGlossMap,{G}{tex}_MET', f'texture = _MaskTex,{G}{tex}_MASK']*paint
    t = '\tMATERIAL\n\t{\n'+''.join(f'\t\t{l}\n' for l in b)
    if not paint: t += '\t\tPROPERTY\n\t\t{\n\t\t\tname = _Shininess\n\t\t\tfloat = 0.35\n\t\t}\n\t\tPROPERTY\n\t\t{\n\t\t\tname = _SpecColor\n\t\t\tcolor = 0.5,0.5,0.5,1.0\n\t\t}\n'
    return t+'\t}\n'
out = '''// Recolor support for the Hispano-Suiza 8Be, whose SPAD cowls have a picture of their own: replaces the two looks that KerbachEngineering_Recolor.cfg gives every engine.
// Main = painted panels, Second = bare metal, Detail = dark castings. Needs Textures Unlimited and Module Manager. Written by hispano8be_cowl_sheet.py.
@PART[kerbach_hispano8be]:AFTER[KerbachEngineering]:NEEDS[TexturesUnlimited]
{
	@MODULE[KSPTextureSwitch]
	{
		@currentTextureSet = Kerbach_Hispano8_Default
		@textureSet,0 = Kerbach_Hispano8_Default
		@textureSet,1 = Kerbach_Hispano8_Paint
	}
}
'''
for n, title, paint in (('Default', 'Original', 0), ('Paint', 'Recolorable', 1)):
    out += f'KSP_TEXTURE_SET:NEEDS[TexturesUnlimited]\n{{\n\tname = Kerbach_Hispano8_{n}\n\ttitle = {title}\n\trecolorable = {"true" if paint else "false"}\n'+material('kerbach', ('Core', 'Bare', 'Hub', 'ExtraCowl', 'LongPipe'), norms, paint)+material('kerbach_hispano8_cowl', ('Cowl', 'AltCowl', 'StraightCowl'), own, paint)+('\tCOLORS\n\t{\n\t\tmainColor = kerbach_offwhite\n\t\tsecondColor = kerbach_steel\n\t\tdetailColor = kerbach_casting\n\t}\n' if paint else '')+'}\n'
open(f'{sys.argv[1]}/../KerbachEngineering_Recolor_Hispano8.cfg', 'w').write(out)
