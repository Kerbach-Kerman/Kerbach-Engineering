"""Paints the one picture all guns share: kerbach_guns.png (alpha = shine) and kerbach_guns_NRM.png, plus kerbach_guns_MASK.png, kerbach_guns_MET.png
and ../KerbachEngineering_Recolor_Guns.cfg for Textures Unlimited. Usage: python gun_sheet.py OUTDIR
Receivers paint themselves: each gun's body function from ww2_guns.py is run with a Painter, which draws the side and top views in place of building them."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from gun_bands import SIZE, RECT, VIEW, SKIN, FINE
import ww2_guns as guns
GUNS4 = ['kerbach_'+n for n in 'mg17 shkas vickers_s aden m39 nr30 mg15_turret mg15_ball shkas_turret b36_turret'.split()]      # parts on the fourth picture (guns4.py): plain names, so the recolor files list them
K = 2; S = SIZE*K; rng = np.random.default_rng(7)       # painted at double size
COLOR = dict(steel=(149, 150, 151), iron=(104, 106, 108), black=(41, 41, 43), cast=(104, 107, 110), dark=(34, 34, 37), paint=(222, 223, 225), brass=(168, 142, 84), red=(140, 46, 38), hole=(13, 13, 14), copper=(150, 96, 62), olive=(84, 86, 56))      # olive = the ammunition boxes' color; not recolorable
SHINE = dict(steel=110, iron=100, black=50, cast=56, dark=66, paint=50, brass=120, red=60, hole=0, copper=110, olive=50); METAL = dict(steel=190, iron=150, cast=90, brass=200, copper=200)
REGION = dict(paint=(255, 0, 0), steel=(0, 255, 0), cast=(0, 0, 255))
def noise(b): a = np.asarray(Image.fromarray((rng.random((b, b))*255).astype('u1')).resize((S, S), Image.BICUBIC), 'f4')/255-.5; return a/a.std()*.2
new = lambda m, c: Image.new(m, (S, S), c)
IM = dict(col=new('RGB', (90, 90, 92)), hi=new('L', 128), gl=new('L', 60), ao=new('L', 255), met=new('L', 0), mask=new('RGB', 0)); D = {k: ImageDraw.Draw(i) for k, i in IM.items()}

def fill(kind, box, mat, h=128, r=0):
    """Fills a shape on every layer; kind = rectangle, ellipse, polygon or rounded_rectangle, box in pixels of the finished picture."""
    b = [(x*K, y*K) for x, y in box] if kind == 'polygon' else [v*K for v in box]; k = dict(radius=r*K) if r else {}
    for n, c in (('col', mat if isinstance(mat, tuple) else COLOR[mat]), ('hi', h), ('gl', SHINE.get(mat, 60)), ('met', METAL.get(mat, 0)), ('mask', REGION.get(mat, (0, 0, 0)))): getattr(D[n], kind)(b, fill=c, **k)
def shade(box, v, kind='rectangle'): getattr(D['ao'], kind)([(x*K, y*K) for x, y in box] if kind == 'polygon' else [q*K for q in box], fill=v)
def worn(pts, mat, w=3):
    """Lighter line just inside an outline: stands in for a bevel."""
    c = COLOR[mat]; lit = tuple(min(255, int(q*1.22)+20) for q in c); D['col'].line([(x*K, y*K) for x, y in pts+pts[:2]], fill=lit, width=w*K, joint='curve'); D['hi'].line([(x*K, y*K) for x, y in pts+pts[:2]], fill=104, width=w*K, joint='curve')
def rect(x0, y0, x1, y1): return [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]
def bolt(x, y, r=4.5, mat='iron'):
    shade((x-r-1, y-r, x+r+2, y+r+3), 120, 'ellipse'); shade((x-r, y-r, x+r, y+r), 255, 'ellipse'); fill('ellipse', (x-r, y-r, x+r, y+r), mat, 205); D['col'].arc([(x-r)*K, (y-r)*K, (x+r)*K, (y+r)*K], 180, 320, fill=tuple(int(q*1.4) for q in COLOR[mat]), width=K)

class Painter:
    """Answers the calls of a body function with paint: side view on one island, top view on the other."""
    def __init__(s, gun): s.k = 1000*FINE.get(gun, 1); s.v = VIEW[gun]; s.S, s.T = RECT[gun+'_side'], RECT[gun+'_top']; [fill('rectangle', (r[0]-5, r[1]-5, r[0]+r[2]+5, r[1]+r[3]+5), 'cast' if gun == 'vya23' else 'black') for r in (s.S, s.T)]
    def __getattr__(s, n): return lambda *a, **k: None   # round parts have their own strips
    def side(s, x, y): return s.S[0]+(x-s.v[0])*s.k, s.S[1]+(s.v[3]-y)*s.k
    def top(s, x, q): return s.T[0]+(x-s.v[0])*s.k, s.T[1]+(q+s.v[4])*s.k
    def raised(s, box, mat, h=150, w=2, sh=120):
        (x0, y0), (x1, y1) = box; shade((x0-2, y0-1, x1+3, y1+6), sh); shade((x0, y0, x1, y1), 255); fill('rectangle', (x0, y0, x1, y1), mat, h); worn(rect(x0, y0, x1, y1), mat, w)
    def slab(s, mat, pts, w, side=0, own=False, skip='', w2=None, **k):
        if own: return
        if 'l' not in skip:
            P = [s.side(*p) for p in pts]; cx, cy = (sum(p[i] for p in P)/len(P) for i in (0, 1)); shade([(x+(3 if x > cx else -3), y+(6 if y > cy else -1)) for x, y in P], 130, 'polygon'); shade(P, 255, 'polygon'); fill('polygon', P, mat, 145); worn(P, mat)
        if 't' in skip: return
        lo, hi = min(y for _, y in pts), max(y for _, y in pts); a, b = min(x for x, _ in pts), max(x for x, _ in pts); half = lambda y: w if w2 is None else w+(w2-w)*(y-lo)/(hi-lo)
        up = [x for x, y in pts if y > hi-.004]; s.raised((s.top(a, side-half(lo)), s.top(b, side+half(lo))), mat, 135)
        if w2 is not None or b-a-(max(up)-min(up)) > .006: s.raised((s.top(min(up), side-half(hi)), s.top(max(up), side+half(hi))), mat, 165, 3, 210)      # sloping sides lead up to a flat top
    def blk(s, mat, x0, x1, y0, y1, w, side=0, **k): s.slab(mat, rect(x0, y0, x1, y1), w, side, **k)
    def rail(s, mat, x0, x1, y0, y1): a, b = s.side(x0, y1), s.side(x1, y0); s.raised((a, b), mat, 175)
    def hole(s, x0, x1, y0, y1):
        a, b = s.side(x0, y1), s.side(x1, y0); D['hi'].rectangle([(a[0]-2)*K, (a[1]-2)*K, (b[0]+2)*K, (b[1]+2)*K], fill=165); fill('rounded_rectangle', (*a, *b), 'hole', 60, 2); D['col'].line([a[0]*K, b[1]*K, b[0]*K, b[1]*K], fill=(86, 88, 90), width=2*K)
    def rivets(s, xs, y, r=.0045, sw='iron'): [bolt(*s.side(x, y), r*s.k, sw) for x in xs]
    def toprivets(s, xs, q, r=.0032): [bolt(*s.top(x, i*q), r*s.k) for x in xs for i in (1, -1)]
    def plate(s, mat, x0, x1, w): s.raised((s.top(x0, -w), s.top(x1, w)), mat, 190)
    def rib(s, mat, x0, x1, q0, q1): a, b = s.top(x0, q0), s.top(x1, q1); fill('rectangle', (a[0], b[1]+1, b[0], b[1]+13), 'hole', 90) if q1 < .055 else None; s.raised((a, b), mat, 185)

def text(cx, cy, words, size, c):
    f = ImageFont.truetype(os.path.dirname(os.path.abspath(__file__))+'/SairaStencilOne-Regular.ttf', size*K); D['col'].text((cx*K, cy*K), words, font=f, fill=c, anchor='mm')

def paint():
    for g, look in guns.DRAW.items(): look.body(Painter(g))
    # cooling jackets, unrolled: name, radius, first slot, length, step, half width
    for n, x_, first, long, step, half in (('jacket303', .0185, .058, .065, .11, .0046), ('jacket50', .0455, .078, .018, .046, .0085)):
        x0, y0, w, h = RECT[n]; fill('rectangle', (x0-5, y0-5, x0+w+5, y0+h+5), 'cast')
        for k in range(6):
            y = y0+h*(k+.5)/6; x = first-x_+step/2*(k % 2); q = half*1000*(h/6/(18.6 if n == 'jacket303' else 26.5))
            while x+long < w/1000-.004:
                b = (x0+x*1000, y-q, x0+(x+long)*1000, y+q); D['hi'].rounded_rectangle([(b[0]-2)*K, (b[1]-2)*K, (b[2]+2)*K, (b[3]+2)*K], 5*K, fill=160); fill('rounded_rectangle', b, 'hole', 50, 4.5); D['col'].arc([b[0]*K, b[1]*K, b[2]*K, b[3]*K], 60, 120, fill=(90, 92, 95), width=K); x += step
        fill('rectangle', (x0-5, y0-5, x0+18, y0+h+5), 'cast', 165); shade((x0+18, y0-5, x0+23, y0+h+5), 140)
    # the same for the guns painted smaller: name, radius, first hole and end (m), long and wide (m), step, rows, stagger
    for n, r, first, last, long, wide, step, rows, stag in (('jacket131', .0175, .012, .176, .009, .009, .0185, 8, 1), ('jacket131b', .032, .010, .078, .011, .013, .022, 8, 1), ('jacket103', .021, .025, .430, .020, .009, .040, 6, 1), ('jacketbreda', .0245, .020, .432, .013, .013, .0275, 8, 1), ('jacket99', .0365, .030, .345, .011, .040, .026, 4, 0)):
        x0, y0, w, h = RECT[n]; kx, ky = 1000 if '131' in n else 640, h/(2*np.pi*r); fill('rectangle', (x0-5, y0-5, x0+w+5, y0+h+5), 'black' if n in ('jacket99', 'jacket131', 'jacket131b') else 'cast')
        for i in range(rows):
            y = y0+h*(i+.5)/rows; x = first+step/2*(i % 2)*stag
            while x+long < last: b = (x0+x*kx, y-wide*ky/2, x0+(x+long)*kx, y+wide*ky/2); D['hi'].rounded_rectangle([(b[0]-1.5)*K, (b[1]-1.5)*K, (b[2]+1.5)*K, (b[3]+1.5)*K], 4*K, fill=165); fill('rounded_rectangle', b, 'hole', 50, min(b[2]-b[0], b[3]-b[1])*.45); x += step
    x0, y0, w, h = RECT['cage']; fill('rectangle', (x0-5, y0-5, x0+w+5, y0+h+5), 'black')                                  # sleeve of the ShVAK's drum: notched front flange, seams, bolts
    fill('rectangle', (x0-5, y0-5, x0+9, y0+h+5), 'iron', 190); shade((x0+9, y0-5, x0+13, y0+h+5), 130)
    for i in range(12): y = y0+h*(i+.5)/12; fill('rectangle', (x0+2, y-2, x0+9, y+2), 'hole', 70); D['hi'].line([(x0+13)*K, (y+h/24)*K, (x0+w+5)*K, (y+h/24)*K], fill=60, width=2*K); bolt(x0+20, y, 3); bolt(x0+w-8, y, 3)
    x0, y0, w, h = RECT['spring']; fill('rectangle', (x0-5, y0-5, x0+w+5, y0+h+5), 'black')                                # recoil spring round a barrel
    for i in range(12): a = x0+w*i/12; q = [(a, y0-5), (a+6, y0-5), (a+6+w/12, y0+h+5), (a+w/12, y0+h+5)]; fill('polygon', q, 'steel', 200)
    x0, y0, w, h = RECT['drum']; cx, cy = x0+w/2, y0+h/2; fill('rectangle', (x0-5, y0-5, x0+w+5, y0+h+5), 'cast')           # ends of the magazines: rim, bolts, hub
    for r, v in ((.90, 60), (.62, 60), (.22, 60)): D['hi'].ellipse([(cx-r*w/2)*K, (cy-r*w/2)*K, (cx+r*w/2)*K, (cy+r*w/2)*K], outline=v, width=3*K); D['col'].ellipse([(cx-r*w/2)*K, (cy-r*w/2)*K, (cx+r*w/2)*K, (cy+r*w/2)*K], outline=(70, 72, 75), width=2*K)
    for i in range(12): t = 2*np.pi*i/12; bolt(cx+.76*w/2*np.cos(t), cy+.76*w/2*np.sin(t), 3.5)
    for n, m in (('t_steel', 'steel'), ('t_dark', 'dark'), ('t_cast', 'cast'), ('t_iron', 'iron')):                    # turned parts: faint rings
        x0, y0, w, h = RECT[n]; fill('rectangle', (x0-5, y0-5, x0+w+5, y0+h+5), m)
        for i in range(0, w, 32 if m == 'cast' else 24): v = int(rng.integers(118, 139)); D['hi'].rectangle([(x0+i)*K, (y0-5)*K, (x0+i+14)*K, (y0+h+5)*K], fill=v)
    # painted skin: panel lines, rivets, an oval access hatch on both sides. Rows: right side, slope, top, slope, left side, slope, bottom, slope
    x0, y0, w, h = RECT['skin']; fill('rectangle', (x0-5, y0-5, x0+w+5, y0+h+5), 'paint')
    def seam(*b): D['hi'].line([q*K for q in b], fill=40, width=2*K); D['col'].line([q*K for q in b], fill=(128, 130, 134), width=2*K)
    for u in (.14, .44, .93): seam(x0+w*u, y0, x0+w*u, y0+h); [bolt(x0+w*u+q, y0+h*(i+.5)/22, 2.2, 'paint') for i in range(22) for q in (-8, 8)]
    for v, q in zip(SKIN[1:6], (-7, 7, -7, 7, -7)): seam(x0, y0+h*v, x0+w, y0+h*v); [bolt(x0+14+i*24, y0+h*v+q, 1.8, 'paint') for i in range(37)]
    for v in ((SKIN[0]+SKIN[1])/2, (SKIN[4]+SKIN[5])/2):
        a, b = x0+w*.55, y0+h*v; q = [(a-0)*K, (b-26)*K, (a+230)*K, (b+26)*K]; D['hi'].rounded_rectangle(q, 26*K, outline=36, width=3*K); D['col'].rounded_rectangle(q, 26*K, outline=(122, 124, 128), width=2*K); [bolt(a+22+i*37, b+j*17, 2.4, 'steel') for i in range(6) for j in (-1, 1)]
    # foot of the flexible mounts
    x0, y0, w, h = RECT['foot']; cx, cy = x0+w/2, y0+h/2; fill('rectangle', (x0-5, y0-5, x0+w+5, y0+h+5), 'paint'); fill('ellipse', (cx-72, cy-72, cx+72, cy+72), 'cast', 150); shade((cx-88, cy-88, cx+88, cy+88), 175, 'ellipse')
    for i in range(4): t = np.pi*i/2+.4; D['hi'].line([(cx+90*np.cos(t))*K, (cy+90*np.sin(t))*K, (cx+130*np.cos(t))*K, (cy+130*np.sin(t))*K], fill=40, width=2*K); D['col'].line([(cx+90*np.cos(t))*K, (cy+90*np.sin(t))*K, (cx+130*np.cos(t))*K, (cy+130*np.sin(t))*K], fill=(128, 130, 134), width=2*K)
    for i in range(8): t = np.pi*(i+.5)/4; bolt(cx+103*np.cos(t), cy+103*np.sin(t), 8)
    # ammunition cans
    for n, a, b in (('can50', 'KAL .50', '100 ROUNDS'), ('can303', 'KAL .303', '200 ROUNDS')):
        x0, y0, w, h = RECT[n]; fill('rectangle', (x0-5, y0-5, x0+w+5, y0+h+5), 'olive'); worn(rect(x0+1, y0+1, x0+w-1, y0+h-1), 'olive', 2); shade((x0, y0, x0+w, y0+12), 165)
        D['hi'].rectangle([(x0+12)*K, (y0+h*.30)*K, (x0+w-12)*K, (y0+h-12)*K], outline=80, width=3*K); fill('rectangle', (x0+w*.42, y0+4, x0+w*.58, y0+h*.24), 'iron', 190); bolt(x0+w*.5, y0+h*.17, 5, 'steel')
        text(x0+w/2, y0+h*.54, a, int(w*.19), (226, 222, 200)); text(x0+w/2, y0+h*.77, b, int(w*.095), (226, 222, 200))
    # belt: cartridges side by side, bullets to the left (front), with links
    x0, y0, w, h = RECT['belt']; fill('rectangle', (x0-5, y0-5, x0+w+5, y0+h+5), 'black')
    x0, y0, w, h = RECT['belt']; n = 9
    for i in range(n):
        y, q = y0+h*(i+.5)/n, h/n*.40; fill('rectangle', (x0+w*.34, y-q, x0+w, y+q), 'brass', 150); fill('polygon', [(x0+w*.34, y-q), (x0+w*.34, y+q), (x0+w*.26, y+q*.6), (x0+w*.26, y-q*.6)], 'brass'); fill('polygon', [(x0+w*.26, y-q*.6), (x0+w*.26, y+q*.6), (x0+w*.03, y)], 'copper', 150)
        D['col'].line([(x0+w*.34)*K, (y-q*.35)*K, (x0+w)*K, (y-q*.35)*K], fill=(214, 190, 130), width=2*K)
        for u in (.45, .72): fill('rectangle', (x0+w*u, y-h/n/2, x0+w*(u+.07), y+h/n/2), 'iron', 180)
    # muzzle: hole 21 px in radius
    x0, y0, w, h = RECT['disc']; cx, cy = x0+w/2, y0+h/2; fill('rectangle', (x0-5, y0-5, x0+w+5, y0+h+5), 'steel'); fill('ellipse', (cx-21, cy-21, cx+21, cy+21), 'hole', 40)
    for m in ('steel', 'iron', 'black', 'cast', 'dark', 'paint', 'brass', 'red', 'plate', 'castplate', 'olive'):
        x0, y0, w, h = RECT[m]; c = dict(plate='black', castplate='cast').get(m, m); fill('rectangle', (x0-5, y0-5, x0+w+5, y0+h+5), c); worn(rect(x0+4, y0+4, x0+w-4, y0+h-4), c, 2)
        if 'plate' in m: [bolt(x0+a, y0+b, 4) for a in (13, w-13) for b in (13, h-13)]

def save(out, name='kerbach_guns', recolor=True):
    blot, mid, fine = noise(48), noise(320), noise(2000); f = lambda n: np.asarray(IM[n], 'f4')/255; blur = lambda n, r: np.asarray(IM[n].filter(ImageFilter.GaussianBlur(r)), 'f4')/255
    half = lambda a, m, s=SIZE: Image.fromarray((np.clip(a, 0, 1)*255).astype('u1'), m).resize((s, s), Image.BOX); T = out+'/'+name; mask = f('mask'); light = 1-.45*mask[..., :1]      # white paint gets less grime
    h = blur('hi', 1.6)-.5; rgb = np.clip(f('col')*(1+light*(.10*blot+.12*mid+.08*fine)[..., None])*blur('ao', 4)[..., None], 0, 1); shine = np.clip(f('gl')*(1+.3*mid), 0, 1)
    half(np.dstack([rgb, shine]), 'RGBA').save(T+'.png'); small = lambda a: np.asarray(Image.fromarray(a.astype('f4')).resize((SIZE, SIZE), Image.BOX))
    H = small(h)*3.2+small(mid)*.05; dx, dy = np.roll(H, -1, 1)-np.roll(H, 1, 1), np.roll(H, -1, 0)-np.roll(H, 1, 0); n = np.dstack([-dx, dy, np.ones_like(H)]); n /= np.linalg.norm(n, axis=2, keepdims=True)
    Image.fromarray(((n*.5+.5)*255).astype('u1'), 'RGB').save(T+'_NRM.png')
    metal = f('met'); half(mask, 'RGB', SIZE//2).save(T+'_MASK.png'); half(np.dstack([metal, np.ones_like(metal), np.zeros_like(metal), shine]), 'RGBA', SIZE//2).save(T+'_MET.png')
    if not recolor: return
    lum = rgb@np.array((.299, .587, .114), 'f4'); mean = lambda a: ','.join(f'{float((a*mask[..., i]).sum()/mask[..., i].sum()):.3f}' for i in range(3))
    # the engines' recolor file, turned towards the guns: same colors to pick from, own picture
    own = {'kerbach_guns2': 'big', 'kerbach_guns3': 'ww1'}.get(name); tag = 'Gun'+name[12:]      # the big cannons (kerbach_big_...) and the First World War's guns (kerbach_ww1_...) have pictures and files of their own
    src = open(out+'/../KerbachEngineering_Recolor.cfg').read(); cut = src.index('KSP_COLOR_PRESET'); t = src[src.index('@PART'):cut].replace('Kerbach_Default', f'Kerbach_{tag}_Default').replace('Kerbach_Paint', f'Kerbach_{tag}_Paint').replace('Parts/kerbach', 'Parts/'+name)
    NOT4 = ''.join(f',~name[{n}]' for n in GUNS4); t = t.replace('\t\tmesh = Keel\n\t\tmesh = AltCowl\n', '').replace('\t\tmesh = StraightCowl\n\t\tmesh = ExtraCowl\n\t\tmesh = Hub\n\t\tmesh = Hub2\n', '').replace(':HAS[!MODULE[ModuleWeapon]]', f':HAS[@MODULE[ModuleWeapon],~name[kerbach_big_*],~name[kerbach_ww1_*]{NOT4}]'); assert t.count(name) == 6 and ':HAS[@MODULE[ModuleWeapon],~name' in t, t.count(name)
    who = '|'.join(GUNS4) if name == 'kerbach_guns4' else own and f'kerbach_{own}_*'
    if who: t = t.replace('|kerbachDesign_*]', ']').replace(f'@PART[kerbach_*]:HAS[@MODULE[ModuleWeapon],~name[kerbach_big_*],~name[kerbach_ww1_*]{NOT4}]', f'@PART[{who}]:HAS[@MODULE[ModuleWeapon]]'); assert f'@PART[{who}]' in t
    import re
    for k, a in (('_DiffuseNorm', lum), ('_MetalNorm', metal), ('_SmoothnessNorm', shine)): t, c = re.subn(rf'(vector = {k},).*', rf'\g<1>{mean(a)}', t); assert c == 1
    open(out+f"/../KerbachEngineering_Recolor_{'Guns'+name[12:]}.cfg", 'w').write('// Recolor support for the guns, which have a picture of their own. Needs Textures Unlimited and Module Manager; ignored without them.\n// Main = painted skin, Second = bare metal, Detail = castings. The colors to pick from are in KerbachEngineering_Recolor.cfg. Written by gun_sheet.py.\n'+t)
    if name == 'kerbach_guns': turret_shells(out)

SHELLS = dict(kerbach_domes=('TurretRing', 'TurretDome', 'TurretDome2'), kerbach_turrets=('SperryRing', 'SperryBall'))      # the glazed turrets' own pictures and the meshes that wear them
def turret_shells(out):
    """Lets the guns' looks "Original" and "Recolorable" cover the shells of the glazed turrets, too. Same names as before, because saved aircraft store them; a gun without these meshes ignores them.
    Run by gun_sheet.py, dome_sheet.py and turret_sheet.py; part_skins.py makes the other paints from it."""
    import re, os
    f = out+'/../KerbachEngineering_Recolor_Guns.cfg'
    if not os.path.exists(f) or not all(os.path.exists(f'{out}/{n}_MASK.png') for n in SHELLS): return
    t = open(f).read(); t = re.sub(r'\tMATERIAL\n\t\{(?:(?!\n\t\}).)*?Parts/(?:'+'|'.join(SHELLS)+r')\b.*?\n\t\}\n', '', t, flags=re.S); gun = re.findall(r'\tMATERIAL\n\t\{.*?\n\t\}\n', t, re.S); assert len(gun) == 2
    for g in gun:
        new = g
        for n, meshes in SHELLS.items():
            q = re.sub(r'(\t\tmesh = \w+\n)+', ''.join(f'\t\tmesh = {m}\n' for m in meshes), g).replace('Parts/kerbach_guns', 'Parts/'+n)
            if '_MaskTex' in g:
                i = Image.open(f'{out}/{n}_MASK.png').convert('RGB'); M = np.asarray(i, 'f4')/255; a, e = (np.asarray(Image.open(f'{out}/{n}{x}.png').convert('RGBA').resize(i.size, Image.BOX), 'f4')/255 for x in ('', '_MET'))
                for k, v in (('_DiffuseNorm', a[..., :3]@np.array((.299, .587, .114), 'f4')), ('_MetalNorm', e[..., 0]), ('_SmoothnessNorm', a[..., 3])): q, c = re.subn(rf'(vector = {k},).*', lambda z: z[1]+','.join(f'{float((v*M[..., j]).sum()/max(1e-6, M[..., j].sum())):.3f}' for j in range(3)), q); assert c == 1
            new += q
        t = t.replace(g, new)
    open(f, 'w').write(t)

if __name__ == '__main__': paint(); save(sys.argv[1])
