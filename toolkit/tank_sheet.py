"""Paints the picture of the tank and anti-tank guns, kerbach_tankguns.png (1024 px), with its _NRM, _MASK, _MET, and writes KerbachEngineering_Recolor_Tank.cfg. Usage: python tank_sheet.py OUTDIR
Plain metal is painted for the guns' picture first and copied. Run it after big_sheet.py: the recolor file is made from the big cannons'."""
import gun_sheet as gs, tank_guns as tk, re
from gun_sheet import *
R4 = tk.RECT4
COLOR.update(barrel=(66, 68, 71)); SHINE.update(barrel=62); METAL.update(barrel=90); REGION.update(barrel=(0, 0, 255))       # gun barrels: dark castings, follow the Detail color
def base(n, mat): x, y, w, h = R4[n]; fill('rectangle', (x-5, y-5, x+w+5, y+h+5), mat); return x, y, w, h
def raised(x0, y0, x1, y1, mat, h=165, w=2): shade((x0-1, y0-1, x1+3, y1+5), 135); shade((x0, y0, x1, y1), 255); fill('rectangle', (x0, y0, x1, y1), mat, h); worn(rect(x0, y0, x1, y1), mat, w)
def seam(x0, y0, x1, y1, c=(120, 122, 126)): D['hi'].line([x0*K, y0*K, x1*K, y1*K], fill=45, width=2*K); D['col'].line([x0*K, y0*K, x1*K, y1*K], fill=c, width=2*K)
def paint4():
    gs.paint(); cuts = {n: {k: im.crop([(v-5)*K if i < 2 else (v+5)*K for i, v in enumerate((x, y, x+w, y+h))]) for k, im in IM.items()} for n in tk.COPIED for x, y, w, h in [RECT[n]]}
    for k, c in dict(col=(90, 90, 92), hi=128, gl=60, ao=255, met=0, mask=(0, 0, 0)).items(): D[k].rectangle((0, 0, S, S), fill=c)
    for n, q in cuts.items():
        for k, im in q.items(): IM[k].paste(im, ((R4[n][0]-5)*K, (R4[n][1]-5)*K))
    x, y, w, h = base('barrel', 'barrel')                # unrolled barrel, muzzle to the left
    for i in range(0, w, 22): v = int(rng.integers(121, 136)); D['hi'].rectangle([(x+i)*K, (y-5)*K, (x+i+10)*K, (y+h+5)*K], fill=v)
    x, y, w, h = base('brake', 'barrel')                 # muzzle brake: two windows on each side (v = 0 and .5)
    for v in (0, .5, 1):
        for a, b in ((.17, .43), (.55, .80)):
            q = (x+w*a, max(y-5, y+h*(v-.125)), x+w*b, min(y+h+5, y+h*(v+.125))); D['hi'].rounded_rectangle([(q[0]-3)*K, (q[1]-3)*K, (q[2]+3)*K, (q[3]+3)*K], 9*K, fill=180); fill('rounded_rectangle', q, 'hole', 40, 7)
    for u in (.10, .49, .88): fill('rectangle', (x+w*u, y-5, x+w*u+5, y+h+5), 'barrel', 175)
    x, y, w, h = base('cylinder', 'barrel')              # recoil cylinder, bore evacuator: bands and bolts
    for u in (.03, .90): fill('rectangle', (x+w*u, y-5, x+w*u+14, y+h+5), 'iron', 185); [bolt(x+w*u+7, y+h*(i+.5)/6, 3, 'steel') for i in range(6)]
    x, y, w, h = base('breech', 'cast'); worn(rect(x+2, y+2, x+w-2, y+h-2), 'cast', 3)      # breech ring from the side: hoop, block, lever, bolts
    raised(x+10, y+10, x+52, y+h-10, 'iron'); [bolt(x+31, y+h*(i+.5)/5, 6, 'steel') for i in range(5)]; raised(x+150, y+22, x+246, y+h-22, 'steel', 175, 3); seam(x+198, y+24, x+198, y+h-24, (96, 98, 100)); fill('ellipse', (x+176, y+76, x+220, y+120), 'iron', 190); worn_ = bolt(x+198, y+98, 9, 'steel')
    raised(x+70, y+34, x+134, y+60, 'iron'); [bolt(x+80+i*22, y+47, 4) for i in range(3)]; raised(x+70, y+h-60, x+134, y+h-34, 'iron'); [bolt(x+80+i*22, y+h-47, 4) for i in range(3)]; [bolt(x+w-24, y+v, 7) for v in (24, h/2, h-24)]
    x, y, w, h = base('breechtop', 'cast'); worn(rect(x+2, y+2, x+w-2, y+h-2), 'cast', 3); raised(x+150, y+18, x+246, y+h-18, 'steel', 175, 3); [bolt(x+a, y+b, 6) for a in (24, 60, 110, 270) for b in (22, h-22)]; raised(x+66, y+58, x+130, y+h-58, 'iron')
    x, y, w, h = base('breechback', 'cast'); worn(rect(x+2, y+2, x+w-2, y+h-2), 'cast', 3); raised(x+30, y+12, x+w-30, y+h-12, 'steel', 170, 3); shade((x+38, y+58, x+w-38, y+142), 170, 'ellipse'); fill('ellipse', (x+42, y+62, x+w-42, y+138), 'iron', 100); bolt(x+w/2, y+100, 9, 'steel'); [bolt(x+a, y+b, 5) for a in (15, w-15) for b in (18, h/2, h-18)]
    x, y, w, h = base('cradle', 'cast'); worn(rect(x+2, y+2, x+w-2, y+h-2), 'cast', 2); raised(x+6, y+6, x+w-6, y+20, 'iron'); raised(x+6, y+h-20, x+w-6, y+h-6, 'iron'); [bolt(x+20+i*(w-40)/12, y+v, 4, 'steel') for i in range(13) for v in (13, h-13)]
    for i in range(4): a = x+34+i*92; D['hi'].rounded_rectangle([(a-2)*K, 0+(y+32)*K, (a+74)*K, (y+h-32)*K], 10*K, fill=80); D['col'].rounded_rectangle([(a-2)*K, (y+32)*K, (a+74)*K, (y+h-32)*K], 10*K, outline=(74, 77, 80), width=2*K)
    x, y, w, h = base('cheek', 'paint')                  # the mount's side: pressed ribs, bolts along the foot, trunnion cap
    fill('ellipse', (x+w/2-44, y+4, x+w/2+44, y+92), 'steel', 175); [bolt(x+w/2+34*np.cos(t), y+48+34*np.sin(t), 5) for t in np.arange(6)*np.pi/3]
    raised(x-5, y+h-26, x+w+5, y+h+5, 'steel'); [bolt(x+14+i*(w-28)/6, y+h-12, 6) for i in range(7)]
    q = [(x+62, y+112), (x+w-62, y+112), (x+w-36, y+h-48), (x+36, y+h-48)]; D['hi'].polygon([(a*K, b*K) for a, b in q], fill=70); D['col'].line([(a*K, b*K) for a, b in q+q[:1]], fill=(128, 130, 134), width=3*K); text(x+w/2, y+h-78, 'KERBACH', 22, (64, 66, 70))
    x, y, w, h = base('shield', 'paint')                 # riveted plate: rim, seams, lookout flap, stencil
    for u in (.06, .94): [bolt(x+w*u, y+12+i*(h-24)/19, 3.4, 'steel') for i in range(20)]
    for v in (.03, .97): [bolt(x+22+i*(w-44)/15, y+h*v, 3.4, 'steel') for i in range(16)]
    seam(x, y+h*.55, x+w, y+h*.55); [bolt(x+16+i*(w-32)/15, y+h*.55+q, 3, 'paint') for i in range(16) for q in (-9, 9)]
    for a in (x+w*.12, x+w*.88-56):                       # the same on both sides, so front and back agree
        b = y+h*.15; raised(a, b, a+56, b+34, 'paint', 175, 3); fill('rounded_rectangle', (a+10, b+13, a+46, b+20), 'hole', 50, 3); [bolt(a+q, b-4, 4, 'steel') for q in (12, 44)]
    text(x+w*.79, y+h*.68, 'KE', 30, (52, 72, 112)); text(x+w*.22, y+h*.86, 'MIND THE RECOIL', 9, (140, 46, 38))
# set, title, color preset; never rename a set, saved craft store it. Olive, dark green and desert tan are defined in the other recolor files
PAINTS = [('Olive', 'Olive drab', 'olive'), ('Green', 'Dark green', 'dark_green'), ('Grey', 'Field grey', 'field_grey'), ('Tan', 'Desert tan', 'desert_tan'), ('Camo', 'Three-color camouflage', 'dark_yellow')]
OWN_COLORS = [('field_grey', 'Field grey', '94,100,102'), ('dark_yellow', 'Dark yellow', '164,146,102')]
def recolor(out):
    src = open(out+'/../KerbachEngineering_Recolor_Guns2.cfg').read(); t = src.replace('@PART[kerbach_big_*]', '@PART[kerbachTank_*]').replace('Kerbach_Gun2_', 'Kerbach_Tank_').replace('kerbach_guns2', 'kerbach_tankguns').replace('Written by gun_sheet.py', 'Written by tank_sheet.py').replace('the guns, which have a picture', 'the tank and anti-tank guns, which have a picture').replace('\t\tmesh = Cowl\n', '\t\tmesh = Cowl\n\t\tmesh = Shield\n\t\tmesh = Mantlet\n')
    assert t.count('Mantlet') == 2 and 'guns2' not in t and 'Gun2' not in t
    m = np.asarray(Image.open(out+'/kerbach_tankguns_MASK.png').convert('RGB'), 'f4')/255; col = np.asarray(Image.open(out+'/kerbach_tankguns.png').resize(m.shape[1::-1], Image.BOX), 'f4')/255; met = np.asarray(Image.open(out+'/kerbach_tankguns_MET.png'), 'f4')/255
    for k, a in (('_DiffuseNorm', col[..., :3]@np.array((.299, .587, .114), 'f4')), ('_MetalNorm', met[..., 0]), ('_SmoothnessNorm', col[..., 3])): t, c = re.subn(rf'(vector = {k},).*', lambda q: q[1]+','.join(f'{float((a*m[..., i]).sum()/m[..., i].sum()):.3f}' for i in range(3)), t); assert c == 1
    # the shields have a second picture, and every gun a choice of paints
    t = t.replace('\t\tmesh = Shield\n\t\tmesh = Mantlet\n', ''); own = re.findall(r'\tMATERIAL\n\t\{\n.*?\n\t\}\n', t, re.S); assert len(own) == 2; new = [m.replace('\t\tmesh = Core\n\t\tmesh = Bare\n\t\tmesh = Cowl\n', '\t\tmesh = Shield\n\t\tmesh = Mantlet\n').replace('kerbach_tankguns', 'kerbach_tankshields') for m in own]; assert all('Cowl' not in m for m in new)
    load = lambda n, f='f4': np.asarray(Image.open(f'{out}/kerbach_tankshields{n}.png').resize((1024, 1024), Image.BOX), f)/255; m, col, met = load('_MASK'), load(''), load('_MET')
    for k, a in (('_DiffuseNorm', col[..., :3]@np.array((.299, .587, .114), 'f4')), ('_MetalNorm', met[..., 0]), ('_SmoothnessNorm', col[..., 3])): new[1] = re.sub(rf'(vector = {k},).*', lambda q: q[1]+','.join(f'{float((a*m[..., i]).sum()/m[..., i].sum()) if m[..., i].sum() else .5:.3f}' for i in range(3)), new[1])
    for a, b in zip(own, new): t = t.replace(a, a+b)
    block = t[t.index('KSP_TEXTURE_SET', t.index('Kerbach_Tank_Paint\n\ttitle')-90):].rstrip()+'\n'; assert block.count('KSP_TEXTURE_SET') == 1
    for n, title, c in PAINTS:
        q = block.replace('Kerbach_Tank_Paint', 'Kerbach_Tank_'+n).replace('title = Recolorable', 'title = '+title).replace('mainColor = kerbach_offwhite', 'mainColor = kerbach_'+c); assert q.count(c) == 1
        if n == 'Camo': q = q.replace(new[1], new[0].replace('_MainTex,KerbachEngineering/Parts/kerbach_tankshields', '_MainTex,KerbachEngineering/Parts/kerbach_tankshields_CAMO')); assert '_CAMO' in q
        t = t.rstrip()+'\n'+q
    t = t.replace('textureSet = Kerbach_Tank_Paint\n', 'textureSet = Kerbach_Tank_Paint\n'+''.join(f'\t\ttextureSet = Kerbach_Tank_{n}\n' for n, _, _ in PAINTS), 1)
    for n, title, c in OWN_COLORS: t += f'KSP_COLOR_PRESET:NEEDS[TexturesUnlimited]\n{{\n\tname = kerbach_{n}\n\ttitle = {title}\n\tcolor = {c}\n\tspecular = 40\n\tmetallic = 0\n}}\n'
    assert t.count('{') == t.count('}'); open(out+'/../KerbachEngineering_Recolor_Tank.cfg', 'w').write(t)
def save4(out):
    """gun_sheet.save() on a 1024 px corner: paint at the usual scale, then cut."""
    import tempfile, shutil
    with tempfile.TemporaryDirectory() as d:
        save(d, 'kerbach_tankguns', False)
        for s in ('', '_NRM', '_MASK', '_MET'): im = Image.open(f'{d}/kerbach_tankguns{s}.png'); q = tk.SIZE_4*im.width//SIZE; im.crop((0, 0, q, q)).save(f'{out}/kerbach_tankguns{s}.png')
if __name__ == '__main__':
    import subprocess; paint4(); save4(sys.argv[1]); subprocess.run([sys.executable, os.path.dirname(os.path.abspath(__file__))+'/tank_shields.py', sys.argv[1]], check=True); recolor(sys.argv[1])
