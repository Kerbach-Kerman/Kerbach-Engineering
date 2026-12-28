"""Paints the cockpits' pictures, kerbach_cockpits<n>.png (alpha = shine) with _NRM, _MASK and _MET, and writes KerbachEngineering_Recolor_Cockpits.cfg.
Usage: python cockpit_sheet.py OUTDIR [n | office | recolor]   (OUTDIR is GameData/KerbachEngineering/Parts; without n it paints every picture, the inside's shared picture kerbach_office.png with kerbach_cockpit_glass.png, then the recolor file)
What goes where comes from the COCKPITS table in cockpits.py; brushes come from turret_sheet.py. Each picture is painted in a run of its own.
Both sides of a cockpit share one half, so nothing painted here may have a left and a right (no lettering)."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import cockpits as ck

def paint(n):
    from turret_sheet import fill, seam, bolt, worn, save, D, K, np
    for id in ck.PARTS:
        k = ck.COCKPITS[id]; m, r = ck.rects(id); s = ck.scale(k)
        if m != n: continue
        x0, y0, w, h = r['skin']; fill('rectangle', (x0-7, y0-7, x0+w+7, y0+h+7), 'paint'); P = lambda x, up: (x0+ck.place(k, x, up)*s, y0+x*s)
        def path(pts, step=.02):
            q = []
            for a, b in zip(pts, pts[1:]): m_ = max(1, round(np.hypot(a[0]-b[0], a[1]-b[1])/step)); q += [P(a[0]+(b[0]-a[0])*i/m_, a[1]+(b[1]-a[1])*i/m_) for i in range(m_)]
            return q+[P(*pts[-1])]
        def rivets(q, side=0, gap=8.5, r_=1.0):
            d = np.r_[0, np.cumsum([np.hypot(b[0]-a[0], b[1]-a[1]) for a, b in zip(q, q[1:])])]
            for t in np.arange(gap/2, d[-1], gap):
                i = min(len(q)-2, int(np.searchsorted(d, t))-1); u = (t-d[i])/max(1e-6, d[i+1]-d[i]); dx, dy = (q[i+1][0]-q[i][0]), (q[i+1][1]-q[i][1]); e = max(1e-6, np.hypot(dx, dy)); rivet(q[i][0]+dx*u-dy/e*side, q[i][1]+dy*u+dx/e*side, r_)
        def rivet(x, y, r_=1.0): D['hi'].ellipse([(x-r_)*K, (y-r_)*K, (x+r_)*K, (y+r_)*K], fill=150); D['col'].ellipse([(x-r_)*K, (y-r_)*K, (x+r_)*K, (y+r_)*K], fill=(196, 198, 201))
        def tone(pts, c): fill('polygon', [q for a, b in zip(pts, pts[1:]+pts[:1]) for q in path([a, b])], c)
        for c, pts in k_tones(k): tone(pts, c)
        for q in k.rivets: rivets(path(q))
        for pts, sides in k.lines:
            q = path(pts); seam(*q, c=(118, 120, 124)); [rivets(q, d) for d in ((), (4,), (4, -4))[sides]]
        def stud(x, y, r_=4.2): D['col'].ellipse([(x-r_)*K, (y-r_)*K, (x+r_)*K, (y+r_)*K], fill=(200, 202, 205), outline=(120, 122, 126), width=K); D['hi'].ellipse([(x-r_)*K, (y-r_)*K, (x+r_)*K, (y+r_)*K], outline=70, width=2*K); D['col'].line([(x-r_*.55)*K, y*K, (x+r_*.55)*K, y*K], fill=(96, 98, 102), width=K)
        for q in k.studs: stud(*P(*q), 3.0)
        for q in k.bits:                                                                                 # gun ports and small windows painted on
            if q[0] == 'dark': tone(list(q[1]), 'dark'); seam(*path([*q[1], q[1][0]]), c=(118, 120, 124))
            if q[0] == 'topport': ring = lambda f: [(x, ck.upat(k, x, q[2]+q[4]*f*np.sin(t))) for t in np.linspace(0, 2*np.pi, 28, False) for x in [q[1]+q[3]*f*np.cos(t)]]; tone(ring(1), 'metal'); tone(ring(.72), 'dark')
            if q[0] == 'port': ring = lambda f: [(q[1]+q[3]*f*np.cos(t), q[2]+q[4]*f*np.sin(t)) for t in np.linspace(0, 2*np.pi, 28, False)]; tone(ring(1), 'metal'); tone(ring(.72), 'dark')
        for q in k.caps: x, y = P(*q); fill('ellipse', (x-17, y-17, x+17, y+17), 'metal', 165); fill('ellipse', (x-10, y-10, x+10, y+10), 'red', 190); [bolt(x+13.5*np.cos(t), y+13.5*np.sin(t), 1.6, 'iron') for t in np.linspace(0, 2*np.pi, 8, False)]
        for e_, dark in (('end', 1), ('back', 0)):                                                       # bulkheads: ribs pressed into sheet metal
            x0, y0, w, h = r[e_]; fill('rectangle', (x0-4, y0-4, x0+w+4, y0+h+4), 'metal', 140); cx, cy = x0+w/2, y0+h/2
            for q in range(-3, 4): seam((cx+q*34, y0), (cx+q*34, y0+h)); [bolt(cx+q*34+5, y0+4+i*9, 1.3, 'iron') for i in range(29)]
            fill('ellipse', (cx-16, cy-16, cx+16, cy+16), 'iron', 175)
        if any(q[0] == 'scoop' for q in k.bits):                                                          # radiator housing: one half, belly at the top edge; and the radiator's face
            x0, y0, w, h = r['scoop']; fill('rectangle', (x0-5, y0-5, x0+w+5, y0+h+5), 'paint'); [seam((x0+w*u, y0-5), (x0+w*u, y0+h+5), c=(118, 120, 124)) for u in (.12, .56, .80)]; [rivets([(x0+w*u, y0), (x0+w*u, y0+h)], 0, 7, .8) for u in (.10, .14, .54, .58, .82)]
            x0, y0, w, h = r['grille']; fill('rectangle', (x0-5, y0-5, x0+w+5, y0+h+5), 'iron', 90)
            for i in range(44):
                for j in range(10): cx, cy = x0+(i+.5*(j % 2))*6, y0+3+j*5.3; D['col'].ellipse([(cx-2.1)*K, (cy-2.1)*K, (cx+2.1)*K, (cy+2.1)*K], fill=(14, 15, 16))
        for t, m_ in (('plain', 'paint'), ('dark', 'dark'), ('metal', 'metal')): x0, y0, w, h = r[t]; fill('rectangle', (x0-6, y0-6, x0+w+6, y0+h+6), m_)
    save(sys.argv[1], f'kerbach_cockpits{n}', False)
def k_tones(k): return ()                                # room for painted areas; the skin stays plain, so that a new color covers all of it

def office(out):
    """The inside's picture, shared by every cockpit: dials, then plain materials. And the glass."""
    from turret_sheet import fill, seam, bolt, save, D, K, np, IM, SHINE
    from PIL import Image, ImageDraw, ImageFont
    F = lambda s: ImageFont.truetype(os.path.dirname(os.path.abspath(__file__))+'/Michroma-Regular.ttf', int(s*K)); W = 239
    IVORY, BLACK = (226, 224, 206), (20, 21, 23); SHINE.update(black=25)
    def cell(n): u, v = ck.office(n, 0, 0); return u*ck.SIZE_O, (1-v)*ck.SIZE_O
    def rec(x, y, w, h, c, hi=128, r=0): fill('rounded_rectangle' if r else 'rectangle', (x, y, x+w, y+h), c, hi, r)
    marks = dict(airspeed=('MPH', '0 1 2 3 4 5'.split(), .72), altimeter=('FEET', '0 1 2 3 4 5 6 7 8 9'.split(), 1), climb=('CLIMB', '0 1 2 3 4'.split(), .5), rpm=('RPM', '0 10 20 30 40 50'.split(), .75), boost=('BOOST', '-4 0 4 8 12 16'.split(), .75), oilpress=('OIL', '0 50 100 150'.split(), .7), temp=('TEMP', '0 40 80 120'.split(), .7), fuel=('GALS', '0 10 20 30 37'.split(), .7), clock=('', '12 1 2 3 4 5 6 7 8 9 10 11'.split(), 1), oxygen=('O2', '0 1/4 1/2 3/4 1'.split(), .7), volts=('VOLTS', '0 10 20'.split(), .5))
    needle_at = dict(airspeed=.02, altimeter=.08, climb=0, rpm=.03, boost=.18, oilpress=.55, temp=.45, fuel=.85, clock=.83, oxygen=.9, volts=.6)
    for i, n in enumerate(ck.DIALS):
        x, y = cell(n); rec(x-8, y-8, W+16, W+16, (16, 17, 18)); cx, cy, r = x+W/2, y+W/2, W/2; L = lambda pts, c, w: D['col'].line([(a*K, b*K) for a, b in pts], fill=c, width=int(w*K)); T = lambda a, b, s, z, c=IVORY: D['col'].text((a*K, b*K), s, font=F(z), fill=c, anchor='mm')
        if n in marks:
            name, nums, sweep = marks[n]; start = -np.pi/2 if sweep == 1 else np.pi/2+np.pi*(1-sweep); count = len(nums) if sweep == 1 else len(nums)-1
            if n == 'climb': start = np.pi
            A = lambda f: start+2*np.pi*sweep*f; five = 5
            for j in range(count*five+(sweep < 1)): a = A(j/(count*five)); big = j % five == 0; L([(cx+r*(.74 if big else .82)*np.cos(a), cy+r*(.74 if big else .82)*np.sin(a)), (cx+r*.90*np.cos(a), cy+r*.90*np.sin(a))], IVORY, 4 if big else 2)
            if n == 'climb':
                for j in range(1, 21): a = np.pi-np.pi*j/20; L([(cx+r*.80*np.cos(a), cy+r*.80*np.sin(a)), (cx+r*.90*np.cos(a), cy+r*.90*np.sin(a))], IVORY, 2)
            for j, q in enumerate(nums): a = A(j/count); T(cx+r*.58*np.cos(a), cy+r*.58*np.sin(a), q, 17 if len(nums) < 12 else 14)
            T(cx, cy+r*.30, name, 11); a = A(needle_at[n]); c, s = np.cos(a), np.sin(a); f = lambda l, w: (cx+r*l*c-r*w*s, cy+r*l*s+r*w*c)
            D['col'].polygon([(p*K, q*K) for p, q in (f(.80, 0), f(.45, .045), f(-.18, .03), f(-.18, -.03), f(.45, -.045))], fill=(240, 238, 222))
            if n in ('altimeter', 'clock'): a = start+1.1; L([(cx, cy), (cx+r*.45*np.cos(a), cy+r*.45*np.sin(a))], (240, 238, 222), 8)
            D['col'].ellipse([(cx-13)*K, (cy-13)*K, (cx+13)*K, (cy+13)*K], fill=(60, 62, 64))
        elif n == 'horizon':
            D['col'].pieslice([(cx-r*.86)*K, (cy-r*.86)*K, (cx+r*.86)*K, (cy+r*.86)*K], 0, 360, fill=(24, 25, 27)); L([(cx-r*.78, cy), (cx+r*.78, cy)], IVORY, 5); L([(cx-r*.38, cy+4), (cx-r*.12, cy+4), (cx, cy+16), (cx+r*.12, cy+4), (cx+r*.38, cy+4)], (230, 190, 90), 6)
            for a in (-90, -60, -30, -120, -150): c, s = np.cos(np.radians(a)), np.sin(np.radians(a)); L([(cx+r*.76*c, cy+r*.76*s), (cx+r*.88*c, cy+r*.88*s)], IVORY, 4)
        elif n == 'compass':
            rec(cx-r*.72, cy-r*.28, r*1.44, r*.56, (30, 31, 33)); [L([(cx-r*.66+q*r*.11, cy+r*.08), (cx-r*.66+q*r*.11, cy+r*(.26 if q % 3 else .20))], IVORY, 3) for q in range(13)]; [T(cx+q*r*.45, cy-r*.08, s, 19) for q, s in ((-1, '33'), (0, 'N'), (1, '3'))]; L([(cx, cy-r*.36), (cx, cy+r*.32)], (200, 60, 45), 4); T(cx, cy+r*.55, 'DIRECTION', 11)
        elif n == 'turn':
            for u, q in ((-.45, 1), (.45, -1)): [L([(cx+a_*r*.80, cy+u*r*1.5*(1-abs(a_)*.25)), (cx+a_*r*.70, cy+u*r*1.2*(1-abs(a_)*.25))], IVORY, 4) for a_ in (-.8, -.4, 0, .4, .8)]
            D['col'].polygon([(p*K, q*K) for p, q in ((cx, cy-r*.62), (cx-9, cy), (cx+9, cy))], fill=(240, 238, 222)); D['col'].polygon([(p*K, q*K) for p, q in ((cx, cy+r*.62), (cx-9, cy), (cx+9, cy))], fill=(240, 238, 222)); T(cx-r*.55, cy, 'L', 16); T(cx+r*.55, cy, 'R', 16)
        elif n == 'switches':
            rec(x, y, W, W, (30, 31, 33), 140)
            for j in range(4): a = x+W*(.14+.24*j); D['col'].ellipse([(a-17)*K, (cy-17)*K, (a+17)*K, (cy+17)*K], fill=(120, 122, 124)); D['hi'].ellipse([(a-17)*K, (cy-17)*K, (a+17)*K, (cy+17)*K], fill=200); D['col'].line([(a*K, cy*K), (a*K, (cy-24)*K)], fill=(215, 216, 218), width=9*K); T(a, cy+42, ('IGN', 'PUMP', 'LAMP', 'NAV')[j], 9)
        else:
            rec(x+4, y+30, W-8, W-60, (222, 216, 190)); [L([(x+24, y+58+22*j), (x+W-24-(j*37 % 60), y+58+22*j)], (90, 86, 74), 3) for j in range(6)]
    base = dict(crackle=(35, 36, 38), dark=(38, 39, 41), leather=(74, 49, 33), steel=(140, 142, 144), black=(27, 28, 30), red=(150, 38, 30), yellow=(206, 160, 40), belt=(150, 134, 100), green=(122, 141, 114), zinc=(118, 128, 62), grey=(74, 80, 86), blue=(108, 128, 140), wood=(140, 98, 58), canvas=(186, 172, 134), brass=(168, 138, 74), white=(222, 223, 225))
    for n, c in base.items():
        x, y = cell(n); rec(x-8, y-8, W+16, W+16, c)
        for q in (D['gl'],): q.rectangle([(x-8)*K, (y-8)*K, (x+W+8)*K, (y+W+8)*K], fill=dict(steel=120, brass=130, red=90, black=70, leather=45).get(n, 25))
        lit = lambda f: tuple(min(255, int(v*f)) for v in c)
        if n in ('green', 'zinc', 'grey', 'blue'):                                                      # walls: hoops and stringers with rivets
            for a in (.0, .33, .66, .985): X = x+W*a; rec(X-7, y-8, 14, W+16, lit(1.10), 200); [bolt_(D, K, X, y+8+q*14, lit) for q in range(17)]; D['ao'].rectangle([(X+7)*K, (y-8)*K, (X+12)*K, (y+W+8)*K], fill=170)
            for a in (.30, .62): Y = y+W*a; rec(x-8, Y-5, W+16, 10, lit(1.07), 180); D['ao'].rectangle([(x-8)*K, (Y+5)*K, (x+W+8)*K, (Y+10)*K], fill=170)
        if n == 'leather': [seam((x-8, y+W*q/4), (x+W+8, y+W*q/4), c=lit(.6)) for q in (1, 2, 3)]
        if n == 'belt': [seam((x+W*q, y-8), (x+W*q, y+W+8), c=lit(.7)) for q in (.12, .88)]
        if n == 'wood': g = np.random.default_rng(2); [D['col'].line([(x-8)*K, (y+W*q)*K, (x+W+8)*K, (y+W*q+g.uniform(-9, 9))*K], fill=lit(g.uniform(.78, 1.12)), width=int(g.integers(1, 5))*K) for q in g.random(60)]
    if True:
        a = np.random.default_rng(4).integers(105, 152, (320, 320)).astype('u1'); x, y = cell('crackle'); IM['hi'].paste(Image.fromarray(a).resize(((W+16)*K, (W+16)*K), Image.NEAREST), (int((x-8)*K), int((y-8)*K)))      # wrinkle finish
    save(out, 'kerbach_office', False); [os.remove(f'{out}/kerbach_office{q}.png') for q in ('_MASK', '_MET')]
    g = np.zeros((64, 64, 4), 'u1'); g[..., :3] = (196, 212, 218); g[..., 3] = 46; Image.fromarray(g, 'RGBA').save(out+'/kerbach_cockpit_glass.png')
def bolt_(D, K, x, y, lit): D['col'].ellipse([(x-2)*K, (y-2)*K, (x+2)*K, (y+2)*K], fill=lit(.82)); D['hi'].ellipse([(x-2)*K, (y-2)*K, (x+2)*K, (y+2)*K], fill=235)

SET = '''KSP_TEXTURE_SET:NEEDS[TexturesUnlimited]
{{
	name = Kerbach_Cockpit{n}_{name}
	title = {title}
	recolorable = {rec}
	MATERIAL
	{{
		mode = create
		shader = {shader}
		mesh = Skin
		mesh = Canopy
{body}	}}
{colors}}}
'''
def recolor(out):
    """Main = painted skin and canopy frames, Second = bare metal; the glass keeps its color. Needs Textures Unlimited and Module Manager."""
    import numpy as np
    from PIL import Image
    t = '// Recolor support for the cockpits, whose pictures are their own. Needs Textures Unlimited and Module Manager; ignored without them.\n// Main = painted skin and canopy frames, Second = bare metal. The colors to pick from are in KerbachEngineering_Recolor.cfg. Written by cockpit_sheet.py.\n'
    for n in sorted({ck.tile(id)[0] for id in ck.PARTS}):
        T = f'{out}/kerbach_cockpits{n}'; P = f'KerbachEngineering/Parts/kerbach_cockpits{n}'; a = np.asarray(Image.open(T+'.png').resize((1024, 1024), Image.BOX), 'f4')/255; mask = np.asarray(Image.open(T+'_MASK.png').convert('RGB'), 'f4')/255; met = np.asarray(Image.open(T+'_MET.png'), 'f4')[..., 0]/255
        mean = lambda v: ','.join(f'{float((v*mask[..., i]).sum()/max(1e-6, mask[..., i].sum())):.3f}' for i in range(3)); tex = f'\t\ttexture = _MainTex,{P}\n\t\ttexture = _BumpMap,{P}_NRM\n'
        names = '|'.join('kerbachCockpit_'+id for id in ck.PARTS if ck.tile(id)[0] == n)
        t += f'@PART[{names}]:FOR[KerbachEngineering]:NEEDS[TexturesUnlimited]\n{{\n\tMODULE\n\t{{\n\t\tname = KSPTextureSwitch\n\t\tsectionName = Appearance\n\t\tcurrentTextureSet = Kerbach_Cockpit{n}_Default\n\t\ttextureSet = Kerbach_Cockpit{n}_Default\n\t\ttextureSet = Kerbach_Cockpit{n}_Paint\n\t}}\n\t%MODULE[SSTURecolorGUI]\n\t{{\n\t\t%name = SSTURecolorGUI\n\t}}\n}}\n'
        t += SET.format(n=n, name='Default', title='Original', rec='false', shader='KSP/Bumped Specular', colors='', body=tex+'\t\tPROPERTY\n\t\t{\n\t\t\tname = _Shininess\n\t\t\tfloat = 0.35\n\t\t}\n\t\tPROPERTY\n\t\t{\n\t\t\tname = _SpecColor\n\t\t\tcolor = 0.5,0.5,0.5,1.0\n\t\t}\n')
        t += SET.format(n=n, name='Paint', title='Recolorable', rec='true', shader='TU/Metallic', colors='\tCOLORS\n\t{\n\t\tmainColor = kerbach_offwhite\n\t\tsecondColor = kerbach_steel\n\t\tdetailColor = kerbach_casting\n\t}\n',
            body=f'\t\tkeyword = TU_RECOLOR\n\t\tvector = _DiffuseNorm,{mean(a[..., :3]@np.array((.299, .587, .114), "f4"))}\n\t\tvector = _MetalNorm,{mean(met)}\n\t\tvector = _SmoothnessNorm,{mean(a[..., 3])}\n'+tex+f'\t\ttexture = _MetallicGlossMap,{P}_MET\n\t\ttexture = _MaskTex,{P}_MASK\n')
    open(out+'/../KerbachEngineering_Recolor_Cockpits.cfg', 'w').write(t)

if __name__ == '__main__':
    import subprocess
    if len(sys.argv) > 2: dict(recolor=recolor, office=office).get(sys.argv[2], lambda _: paint(int(sys.argv[2])))(sys.argv[1])
    else: [subprocess.run([sys.executable, __file__, sys.argv[1], str(q)], check=True) for q in [*sorted({ck.tile(id)[0] for id in ck.PARTS}), 'office', 'recolor']]
