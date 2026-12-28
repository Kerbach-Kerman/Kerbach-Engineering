"""Shields and mantlets of the tank and anti-tank guns: every gun has its own shape (SHAPE) and its own painted plates on kerbach_tankshields.png (2048 px).
tank_guns.py builds the shapes from here; this file paints them, so the paint always follows the plates. Usage: python tank_shields.py OUTDIR
Writes kerbach_tankshields.png (alpha = shine), _NRM, _MASK, _MET and _CAMO (the same plates in three colors).

SHAPE: w = half width at the widest row, d = extra distance in front of the trunnions
rows = [(height above the trunnions, share of the width, how far it leans back)], bottom to top; cols = [(share of the way from the opening to the edge, how far it bends back, share of the height)]
m = the mantlet that moves with the gun: rows [(share of its height, depth, share of its width)], inner = flat part of its width, bevel = how far the sides bend back, wide = half width or None (just covers the opening), up/down = extra height
style = riveted, welded or cast; fit = fittings [(kind, across, up)] in metres; mfit the same on the mantlet, up from the bore; words = [(across, up, text, height, color)]"""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from collections import namedtuple
SIZE_5 = 2048
def M(rows, inner=.6, bevel=.03, wide=None, up=0, down=0, collar=1.35): return dict(rows=rows, inner=inner, bevel=bevel, wide=wide, up=up, down=down, collar=collar)
NAVY, RED, INK, YEL = (52, 72, 112), (140, 46, 38), (62, 64, 68), (176, 138, 44)
SHAPE = dict(
 # a plate that two soldiers could carry: flat, with an arched top
 m1916=dict(w=.40, rows=[(-.32, .80, 0), (-.10, 1, 0), (.40, 1, 0)], cols=[(0, 0, 1), (.42, 0, 1), (1, .0, .68)], m=M([(0, .03, 1), (1, .03, 1)], 1, 0), style='riveted', fit=[('flap', -.24, .16), ('eye', .24, .20), ('handle', .25, -.10)], words=[(-.24, -.14, 'KE', .07, NAVY), (.24, .02, 'CARRY HERE', .022, INK)]),
 # Vickers Medium: flat face, beveled all round
 qf3pdr=dict(w=.54, rows=[(-.38, 1, 0), (.24, 1, 0), (.44, .78, .13)], cols=[(0, 0, 1), (.55, 0, 1), (1, .17, 1)], m=M([(0, .05, 1), (.5, .07, 1), (1, .05, 1)], .7, .03), style='riveted', fit=[('flap', -.225, .12), ('flap', .225, .12), ('plug', .225, -.18)], words=[(-.225, -.11, 'No. 3', .060, INK), (-.225, -.24, 'MIND THE RECOIL', .018, RED)]),
 # Panzer III: a wide box with a bolted outer mantlet
 kwk38=dict(w=.76, rows=[(-.34, 1, 0), (.12, 1, 0), (.36, .90, .05)], cols=[(0, 0, 1), (.66, 0, 1), (1, .24, .90)], m=M([(0, .06, 1), (.25, .10, 1), (.75, .10, 1), (1, .05, 1)], .86, .03, .33), style='welded', fit=[('flap', -.46, .08), ('flap', .46, .08), ('bolts', .0, .0)], mfit=[('hole', .22, .09), ('eye', -.22, .09)], words=[(-.46, -.18, '38', .12, RED), (.46, -.20, 'VORSICHT', .03, INK)]),
 # Stuart: low octagon with a round cast mantlet
 m6=dict(w=.56, rows=[(-.34, .72, .05), (-.12, 1, 0), (.20, 1, 0), (.40, .66, .09)], cols=[(0, 0, 1), (.50, .02, 1), (1, .15, 1)], m=M([(0, .03, .7), (.25, .09, 1), (.75, .09, 1), (1, .03, .7)], .5, .05, .24), style='riveted', fit=[('flap', -.195, .10), ('plug', .195, .11)], mfit=[('hole', .15, .05)], words=[(.195, -.03, 'KE 7', .052, INK), (-.195, -.04, 'NO STEP', .024, RED)]),
 # 2-pounder: tall and narrow, folded back twice
 qf2pdr=dict(w=.48, rows=[(-.38, 1, 0), (.10, 1, 0), (.36, .90, .06), (.56, .64, .18)], cols=[(0, 0, 1), (1, .10, 1)], m=M([(0, .04, 1), (1, .04, 1)], .8, .02), style='welded', fit=[('flap', -.28, .22), ('handle', .30, .20), ('handle', .30, -.20)], words=[(-.28, -.05, '2', .13, INK), (-.28, -.24, 'LIFT WITH A FRIEND', .02, INK)]),
 # Pak 36: low, very wide, sloped, with folded wings
 pak36=dict(w=.92, rows=[(-.40, .88, .05), (-.08, 1, 0), (.34, .80, .20)], cols=[(0, 0, 1), (.42, 0, 1), (1, .36, .74)], m=M([(0, .03, 1), (1, .03, 1)], 1, 0), style='welded', fit=[('flap', -.32, .14), ('bolts', 0, 0), ('eye', .32, .16)], words=[(-.55, -.16, 'KE', .09, NAVY), (.52, -.12, 'KNOCK KNOCK', .032, RED)]),
 # T-26, BT-7: the front of a round drum
 k20=dict(w=.52, rows=[(-.38, 1, 0), (.42, 1, 0)], cols=[(0, 0, 1), (.36, .03, 1), (.72, .12, 1), (1, .27, 1)], m=M([(0, .04, 1), (.3, .09, 1), (.7, .09, 1), (1, .04, 1)], .55, .04, .20), style='riveted', fit=[('flap', -.315, .14), ('plug', .315, .14)], words=[(.315, -.12, '45', .07, RED), (-.315, -.12, 'KE', .055, INK)]),
 # T-34: sloped back all round, with the armored trough under the barrel
 f34=dict(w=.90, rows=[(-.50, 1, 0), (-.06, .95, .05), (.48, .62, .24)], cols=[(0, 0, 1), (.40, .03, 1), (1, .34, 1)], m=M([(0, .16, 1), (.55, .22, 1), (1, .07, .9)], .45, .07, .32, collar=1.5), style='cast', fit=[('eye', -.30, .30), ('lift', .44, .24), ('lift', -.52, .20)], mfit=[('bolts', 0, 0)], words=[(-.50, -.24, '34', .14, RED), (.50, -.30, 'KE-76', .045, INK)]),
 # Tiger: a slab of a mantlet as wide as the turret, behind it hardly any shield
 kwk36=dict(w=.92, rows=[(-.52, 1, 0), (.52, 1, 0)], cols=[(0, 0, 1), (.80, 0, 1), (1, .24, 1)], m=M([(0, .13, 1), (.28, .20, 1), (.72, .20, 1), (1, .13, 1)], .32, .07, .66, collar=1.45), style='welded', fit=[], mfit=[('hole', .42, .10), ('eye', -.40, .11), ('eye', -.48, .11)], words=[(-.86, -.10, '8', .11, RED), (.86, -.10, '8', .11, RED)], mwords=[(.42, -.18, 'KE', .10, NAVY)]),
 # T-34-85: rounded casting with a pig's snout
 zis53=dict(w=.84, rows=[(-.58, .82, .08), (-.12, 1, 0), (.26, .90, .06), (.52, .58, .24)], cols=[(0, 0, 1), (.45, .05, 1), (1, .32, 1)], m=M([(0, .09, .75), (.4, .24, 1), (.65, .24, 1), (1, .08, .75)], .45, .09, .30, collar=1.35), style='cast', fit=[('lift', -.50, .26), ('lift', .50, .26), ('plug', .54, -.02)], words=[(-.50, -.14, '85', .13, INK), (.50, -.28, '53-KE-9', .04, INK)]),
 # Pershing: broad cast mantlet with a bulge in the middle
 m3_90=dict(w=.94, rows=[(-.50, .88, .07), (0, 1, 0), (.48, .78, .15)], cols=[(0, 0, 1), (.62, .02, 1), (1, .25, 1)], m=M([(0, .07, .92), (.35, .20, 1), (.68, .20, 1), (1, .07, .92)], .38, .12, .56, collar=1.3), style='cast', fit=[('lift', .68, .28), ('lift', -.68, .28)], mfit=[('hole', .36, .05), ('eye', -.36, .06)], words=[(-.72, -.16, '90', .12, INK), (.72, -.20, 'LAST WORD', .034, RED)]),
 # Centurion: angular wedge, mantlet under a canvas cover
 qf20pdr=dict(w=.88, rows=[(-.52, .90, .04), (-.10, 1, 0), (.52, .82, .10)], cols=[(0, 0, 1), (.24, 0, 1), (1, .34, 1)], m=M([(0, .10, 1), (.5, .16, .94), (1, .10, 1)], .7, .04, .34, collar=1.6), style='welded', canvas=True, fit=[('handle', -.55, .22), ('box', .56, .02), ('flap', -.54, -.02)], words=[(-.55, -.30, '20', .12, INK), (.56, -.33, 'TEA INSIDE', .035, NAVY)]),
 # Conqueror: one enormous smooth casting
 l1=dict(w=1.12, rows=[(-.66, .76, .12), (-.16, 1, 0), (.28, .86, .09), (.58, .50, .30)], cols=[(0, 0, 1), (.40, .07, 1), (1, .48, .96)], m=M([(0, .10, .8), (.4, .24, 1), (.7, .22, 1), (1, .09, .8)], .5, .10, .40, collar=1.35), style='cast', fit=[('lift', -.62, .26), ('lift', .62, .26)], words=[(-.66, -.14, 'KE', .12, NAVY), (.66, -.16, '120', .11, INK)]),
 # T-10: a pike, two sloped faces that meet in the middle
 d25ta=dict(w=1.00, rows=[(-.64, 1, 0), (-.14, .96, .05), (.54, .56, .34)], cols=[(0, 0, 1), (1, .52, .94)], m=M([(0, .10, .85), (.38, .24, 1), (.66, .22, .95), (1, .08, .62)], .36, .11, .36, collar=1.35), style='cast', fit=[('lift', -.48, .26), ('lift', .48, .26)], words=[(-.56, -.18, '122', .13, RED), (.56, -.30, 'KE-10-A', .045, INK)]),
)

class Shape:
    """Geometry shared by the model and the painter. half = half width of the opening, ot, ob = its top and bottom."""
    def __init__(s, spec): s.__dict__.update(spec); s.st, s.sb = s.rows[-1][0], s.rows[0][0]
    def lean(s, u):
        r = s.rows
        if u <= r[0][0]: return r[0][2]
        for a, b in zip(r, r[1:]):
            if u <= b[0]: return a[2]+(b[2]-a[2])*(u-a[0])/(b[0]-a[0])
        return r[-1][2]
    def up(s, u):                                       # height on the unfolded plate
        n = 0; r = [q for q in s.rows]; z = lambda a, b: math.hypot(b-a, s.lean(b)-s.lean(a)); c = sorted({0, u, *[q[0] for q in r if min(0, u) < q[0] < max(0, u)]}); return math.copysign(sum(z(a, b) for a, b in zip(c, c[1:])), u)
    def flat(s, half):
        """(sideways, height) on the unfolded plate of each corner, [row][column]"""
        a = [half]
        for p, q in zip(s.cols, s.cols[1:]): a.append(a[-1]+math.hypot((q[0]-p[0])*(s.w-half), q[1]-p[1]))
        return [[(half+(v-half)*(s.w*w-half)/(s.w-half), s.up(u)*c[2]) for v, c in zip(a, s.cols)] for u, w, _ in s.rows]
    def pts(s, half): return [[(half+c[0]*(s.w*w-half), u*c[2], b+c[1]) for c in s.cols] for u, w, b in s.rows]       # sideways, up, back
    def bend(s, half, q):                               # how far the plate has bent back at q, sideways
        f = max(0, min(1, (abs(q)-half)/(s.w-half)))
        for a, b in zip(s.cols, s.cols[1:]):
            if f <= b[0]: return a[1]+(b[1]-a[1])*(f-a[0])/(b[0]-a[0])

Size = namedtuple('Size', 'half ot ob top bot ho')      # opening and mantlet, worked out from the gun
def size(g):
    """Opening for the gun and the mantlet that covers it, from the lowest to the highest elevation."""
    s = Shape(SHAPE[g.id]); k = g.breech[4]/.09; r_p = max(r for x, r in g.barrel if x <= g.P); H = g.H; floor_ = max(math.sin(math.radians(g.high))*(g.breech[1]-g.P), 0)
    c = foot(g)[0]; d = c*.75+.10+.05*k; near = [q for q in g.cyl if q[0] < g.P-d+.05]; cr = g.cradle and g.cradle[0] < g.P-d+.05
    half = max([r_p*1.12, g.cradle[4] if cr else 0]+[abs(q[4])+q[2] for q in near])+.015
    ups = [r_p]+[q[3]+q[2] for q in near]; downs = [-r_p]+[q[3]-q[2] for q in near]+([g.cradle[3]] if cr else []); hi, lo = math.radians(g.high), math.radians(-g.low)
    ot = min((max(ups)+g.lift)/math.cos(hi)+d*math.tan(hi)+.015, s.st-.04); ob = max((min(downs)+g.lift)-d*math.tan(lo)-.015, s.sb+.03)
    top = max(max(ups)+.02, ot-g.lift+(d+.05)*math.tan(lo))+s.m['up']; bot = min(min(downs)-.02, ob-g.lift-(d+.05)*math.tan(hi)+.02)-s.m['down']
    return s, d, Size(half, ot, ob, top, bot, max(half+.03, s.m['wide'] or 0))
def foot(g):
    """Half length of the cheeks and radius of the foot, as build() uses them."""
    BX0, BX1, BT, BB, BW = g.breech; k = BW/.09; w_in = max(BW, max([abs(c[4])+c[2] for c in g.cyl]+[g.cradle[4] if g.cradle else 0]))+.012; cw = .010+.012*k; R = max(.17, w_in*1.75); r_t = max((w_in+2*cw)*1.05, R*.8); return min(r_t*.92, .20*g.H+.10*k), R, r_t, w_in, cw, k
def mantlet(s, z):
    """Rows of the mantlet: (height from the bore, depth, half width), and its unfolded heights."""
    r = [(z.bot+(z.top-z.bot)*t, e, z.ho*w) for t, e, w in s.m['rows']]; v = [0]
    for a, b in zip(r, r[1:]): v.append(v[-1]+math.hypot(b[0]-a[0], b[1]-a[1]))
    i = next(i for i in range(1, len(r)) if r[i][0] >= 0); f = (0-r[i-1][0])/(r[i][0]-r[i-1][0]); at0 = v[i-1]+(v[i]-v[i-1])*f; return r, [q-at0 for q in v]

def layout(guns):
    """Places every plate on the picture at one scale: {id: (x, y, w, h)}, {id_m: ...}, pixels per metre."""
    want = {}
    for g in guns:
        s, d, z = size(g); f = s.flat(z.half); want[g.id] = (2*max(q[0] for r in f for q in r), max(q[1] for r in f for q in r)-min(q[1] for r in f for q in r)); r, v = mantlet(s, z); want[g.id+'_m'] = (2*z.ho+.0, v[-1]-v[0])
    order = sorted(want, key=lambda n: -want[n][1])
    def put(ppm):
        R = {'edge': (6, SIZE_5-70, 700, 60), 'inside': (SIZE_5-330, SIZE_5-330, 320, 320)}; free = SIZE_5-84; y = 6; left = order[:]
        while left:                                     # shelves: the tallest first, then whatever still fits
            h = round(want[left[0]][1]*ppm); x = 6; lim = SIZE_5-6
            if y+h > SIZE_5-340: lim = SIZE_5-344
            if y+h > free: return None
            for n in left[:]:
                w = round(want[n][0]*ppm)
                if x+w <= lim: R[n] = (x, y, w, round(want[n][1]*ppm)); x += w+12; left.remove(n)
            if x == 6: return None
            y += h+12
        return R
    ppm = next(p for p in range(700, 100, -4) if put(p)); return put(ppm), ppm

if __name__ == '__main__':
    import numpy as np, tank_guns as tk
    from PIL import Image, ImageDraw, ImageFont, ImageFilter
    from skin_paint import noise, spread, step, trail
    OUT = sys.argv[1]; R, PPM = tk.RECT5, tk.PPM5; S = SIZE_5; K = 2; print('pixels per metre:', PPM); font = lambda z: ImageFont.truetype(os.path.dirname(os.path.abspath(__file__))+'/SairaStencilOne-Regular.ttf', max(6, round(z)))
    rng = np.random.default_rng(76); L = {n: Image.new('RGB' if n == 'ink' else 'L', (S*K, S*K), 0) for n in 'on seam weld bolt up hole metal ink inked cast canvas smooth'.split()}; D = {n: ImageDraw.Draw(i) for n, i in L.items()}; tone = np.zeros((S, S), 'f4')
    line = lambda n, P, w, v=255: D[n].line([(x*K, y*K) for x, y in P], fill=v, width=round(w*K), joint='curve')
    def dot(n, x, y, r, v=255): D[n].ellipse([(x-r)*K, (y-r)*K, (x+r)*K, (y+r)*K], fill=v)
    def poly(n, P, v=255): D[n].polygon([(x*K, y*K) for x, y in P], fill=v)
    def box(n, x0, y0, x1, y1, r=3, v=255): D[n].rounded_rectangle([x0*K, y0*K, x1*K, y1*K], r*K, fill=v)
    def bolt(x, y, r=2.6): dot('bolt', x, y, r)
    def along(P, gap, inset=0, fn=bolt, centre=None):
        """Bolts along a line, moved towards the centre."""
        for (x0, y0), (x1, y1) in zip(P, P[1:]):
            l = math.dist((x0, y0), (x1, y1)); n = max(1, round(l/gap)); nx, ny = (y0-y1)/max(l, 1), (x1-x0)/max(l, 1)
            if centre and ((centre[0]-x0)*nx+(centre[1]-y0)*ny) < 0: nx, ny = -nx, -ny
            for i in range(n+1):
                t = i/n
                if inset and l > 4*inset: t = (inset+(l-2*inset)*t)/l
                fn(x0+(x1-x0)*t+nx*inset, y0+(y1-y0)*t+ny*inset)
    def bead(x, y): dot('weld', x+rng.normal()*.3, y+rng.normal()*.3, 2.7, int(rng.integers(150, 255)))
    def fitting(kind, x, y, m):
        """m = pixels per metre. Everything is painted; heights go into the normal map."""
        if kind == 'flap':                              # lookout flap with a slit and two hinges
            box('up', x-.060*m, y-.036*m, x+.060*m, y+.036*m, 5, 230); box('hole', x-.036*m, y-.006*m, x+.036*m, y+.006*m, 2); line('seam', [(x-.048*m, y+.020*m), (x+.048*m, y+.020*m)], .8, 120); [box('metal', x+q*m-.013*m, y-.050*m, x+q*m+.013*m, y-.030*m, 2) for q in (-.036, .036)]; [bolt(x+a*m, y+b*m, 2) for a in (-.050, .050) for b in (-.024, .024)]
        elif kind == 'plug': dot('seam', x, y, .046*m, 160); dot('seam', x, y, .042*m, 0); dot('up', x, y, .042*m, 235); dot('metal', x, y, .016*m); dot('bolt', x, y, .010*m); [bolt(x+.033*m*math.cos(a), y+.033*m*math.sin(a), 2) for a in np.arange(6)*math.pi/3]
        elif kind == 'eye': dot('up', x, y, .034*m, 235); dot('metal', x, y, .024*m); dot('hole', x, y, .015*m)
        elif kind == 'hole': dot('up', x, y, .048*m, 235); dot('up', x, y, .030*m, 150); dot('metal', x, y, .025*m); dot('hole', x, y, .016*m)
        elif kind == 'handle': [bolt(x, y+q*m, 3.4) for q in (-.055, .055)]; line('metal', [(x, y-.055*m), (x, y+.055*m)], .016*m); line('up', [(x, y-.050*m), (x, y+.050*m)], .013*m, 255)
        elif kind == 'lift': dot('weld', x, y, .040*m, 150); dot('up', x, y, .032*m, 250); dot('hole', x, y, .013*m)
        elif kind == 'box':                             # stowage box with a lid and two catches
            box('seam', x-.128*m, y-.098*m, x+.128*m, y+.098*m, 5, 200); box('seam', x-.12*m, y-.09*m, x+.12*m, y+.09*m, 5, 0); box('up', x-.12*m, y-.09*m, x+.12*m, y+.09*m, 5, 235); line('seam', [(x-.12*m, y-.045*m), (x+.12*m, y-.045*m)], 1.6); [box('metal', x+q*m-.010*m, y-.062*m, x+q*m+.010*m, y-.022*m, 1) for q in (-.07, .07)]
    def words(x, y, w, h, c, m):
        f = font(h*m*K*1.3); l, t, r, b = D['inked'].textbbox((0, 0), w, font=f); p = (x*K-(l+r)/2, y*K-(t+b)/2); D['inked'].text(p, w, fill=255, font=f); D['ink'].text(p, w, fill=c, font=f)
    def sheet(P, w=.05):
        """Every plate its own slight tone."""
        global tone
        q = Image.new('L', (S, S)); ImageDraw.Draw(q).polygon(P, fill=1); tone[np.asarray(q) > 0] = rng.normal()*w
    for g in tk.GUNS4:
        s, d, z = size(g); f = s.flat(z.half); x, y, w, h = R[g.id]; m = w/(2*max(q[0] for r in f for q in r)); vt = max(q[1] for r in f for q in r); cx = x+w/2; at = lambda a, u: (cx+a*m, y+(vt-u)*m); cast, riv = s.style == 'cast', s.style == 'riveted'
        ring = lambda q: [at(q*a, u) for a, u in [f[0][j] for j in range(len(s.cols))]+[f[i][-1] for i in range(1, len(s.rows))]+[f[-1][j] for j in range(len(s.cols)-2, -1, -1)]]
        out = ring(1)+ring(-1)[::-1]; D['on'].rectangle([(x-5)*K, (y-5)*K, (x+w+5)*K, (y+h+5)*K], fill=255); mid = at(0, 0)
        if cast: D['cast'].rectangle([(x-5)*K, (y-5)*K, (x+w+5)*K, (y+h+5)*K], fill=255)
        else:
            for q in (1, -1):
                for i in range(len(s.rows)-1):
                    for j in range(len(s.cols)-1): sheet([at(q*a, u) for a, u in (f[i][j], f[i][j+1], f[i+1][j+1], f[i+1][j])])
        bent = [j for j in range(1, len(s.cols)-1) if abs((s.cols[j][1]-s.cols[j-1][1])*(s.cols[j+1][0]-s.cols[j][0])-(s.cols[j+1][1]-s.cols[j][1])*(s.cols[j][0]-s.cols[j-1][0])) > 1e-4]; folded = [i for i in range(1, len(s.rows)-1) if s.rows[i-1][2] != s.rows[i][2] or s.rows[i+1][2] != s.rows[i][2]]
        folds = [[at(q*f[i][j][0], f[i][j][1]) for i in range(len(s.rows))] for q in (1, -1) for j in bent]+[[at(q*a, u) for a, u in f[i]] for q in (1, -1) for i in folded]
        if not cast:
            for P in folds:
                if riv: line('seam', P, 1.8); along(P, .052*m, .017*m, centre=(-1e4, P[0][1]) if P[0][0] == P[-1][0] else None); along(P, .052*m, .017*m, centre=(1e4, 1e4))
                else: along(P, 2.6, 0, bead)
        else:
            a = [at(q, s.up(-.02)) for q in (-9, 9)]; line('seam', [(x, a[0][1]), (x+w, a[0][1])], 1.2, 60); D['weld'].line([((x)*K, a[0][1]*K), ((x+w)*K, a[0][1]*K)], fill=60, width=5*K)      # where the two halves of the mold met
        if riv: along(out, .055*m, .024*m, centre=mid); [along(p, .055*m, .030*m, centre=mid) for p in ()]
        if s.style == 'welded': along(out, 2.6, .034*m, bead, centre=mid) if g.id == 'qf2pdr' else None
        o_ = [at(a, s.up(u)) for a, u in ((-z.half, z.ob), (-z.half, z.ot), (z.half, z.ot), (z.half, z.ob))]
        if not cast: e = .030*m; along([(o_[0][0]-e, o_[0][1]), (o_[1][0]-e, o_[1][1]-e), (o_[2][0]+e, o_[2][1]-e), (o_[3][0]+e, o_[3][1])], .06*m)
        line('metal', o_+o_[:1], 3)
        for kind, a, u in s.fit:
            if kind != 'bolts': fitting(kind, *at(a, s.up(u)), m)
            else: [along([at(q*(z.half+.10), s.up(u_)) for u_ in (s.sb+.06, s.st-.06)], .10*m, 0, lambda X, Y: bolt(X, Y, 3.6)) for q in (1, -1)]
        for a, u, t, e, c in s.words: words(*at(a, s.up(u)), t, e, c, m)
        for P in (out+out[:1],): line('metal', P, 2.2, 150)
        # mantlet
        r, v = mantlet(s, z); x, y, w, h = R[g.id+'_m']; mm = w/(2*z.ho); cx = x+w/2; at = lambda a, u: (cx+a*mm, y+(v[-1]-u)*mm); D['on'].rectangle([(x-5)*K, (y-5)*K, (x+w+5)*K, (y+h+5)*K], fill=255); inner = s.m['inner']
        P = [at(q, u) for (_, _, q), u in zip(r, v)]; P += [at(-q, u) for (_, _, q), u in list(zip(r, v))[::-1]]; mid = at(0, 0)
        if s.__dict__.get('canvas'):
            D['canvas'].rectangle([(x-5)*K, (y-5)*K, (x+w+5)*K, (y+h+5)*K], fill=255); line('metal', P+P[:1], .040*mm); along(P+P[:1], .07*mm, .012*mm, centre=mid)
        elif cast or g.id == 'm6': D['cast'].rectangle([(x-5)*K, (y-5)*K, (x+w+5)*K, (y+h+5)*K], fill=255)
        else: sheet(P); along(P+P[:1], .075*mm, .022*mm, lambda X, Y: bolt(X, Y, 3.2), centre=mid)
        if len(r) > 2 and not (cast or s.__dict__.get('canvas') or g.id == 'm6'): [along([at(-r[i][2]*.96, v[i]), at(r[i][2]*.96, v[i])], 2.6, 0, bead) for i in range(1, len(r)-1)]
        rb = max(q for a, q in g.barrel if a < g.P-d); dot('weld', *mid, rb*1.62*mm, 230); dot('weld', *mid, rb*1.50*mm, 0); dot('metal', *mid, rb*1.12*mm)
        if s.__dict__.get('canvas') is None: [bolt(mid[0]+rb*1.95*mm*math.cos(a), mid[1]+rb*1.95*mm*math.sin(a), 2.8) for a in np.arange(8)*math.pi/4+.39 if abs(rb*1.95*math.cos(a)) < z.ho-.02]
        for kind, a, u in s.__dict__.get('mfit', ()):
            if kind != 'bolts': fitting(kind, *at(a, u), mm)
            else: along([at(-r[0][2]*.8, v[0]+.03), at(r[0][2]*.8, v[0]+.03)], .07*mm)
        for a, u, t, e, c in s.__dict__.get('mwords', ()): words(*at(a, u), t, e, c, mm)
    x, y, w, h = R['inside']; D['on'].rectangle([(x-5)*K, (y-5)*K, (x+w+5)*K, (y+h+5)*K], fill=255)      # inside of every shield: ribs and bolts
    for i in (0, .5, 1): box('up', x+w*i-9, y-5, x+w*i+9, y+h+5, 1, 210); [bolt(x+w*i, y+8+j*22, 3) for j in range(15)]; box('up', x-5, y+h*i-7, x+w+5, y+h*i+7, 1, 210)
    x, y, w, h = R['edge']; D['on'].rectangle([(x-5)*K, (y-5)*K, (x+w+5)*K, (y+h+5)*K], fill=255); D['smooth'].rectangle([(x-5)*K, (y-5)*K, (x+w+5)*K, (y+h+5)*K], fill=255)
    A = {n: np.asarray(i.resize((S, S), Image.BOX), 'f4')/255 for n, i in L.items()}; B = lambda n, r: np.asarray(L[n].resize((S, S), Image.BOX).filter(ImageFilter.GaussianBlur(r)), 'f4')/255
    blot, mid_, fine, brush = noise(70), noise(9), noise(1.4), noise(26, 1.2); hole, metal, inked, canv, cas = A['hole'], A['metal']*(1-A['hole']), A['inked'], A['canvas']*(1-A['metal']), A['cast']
    up = np.maximum(B('up', .7), A['bolt']); H = 3.2*B('up', .9)+1.7*B('bolt', .7)+1.5*B('weld', .8)-2.2*B('seam', .7)-3*B('hole', .8)+(.20*noise(3.2)+.30*noise(7)*1)*cas+.05*mid_*(1-cas)+canv*(.45*noise(34, 5)+.45*noise(5, 30))
    rim = np.clip(B('up', 4)+B('bolt', 3)*1.6+B('weld', 4)*.8-up*1.2, 0, 1); ao = 1-.42*rim-.55*B('seam', 1.2)-.12*B('seam', 6)
    src = np.clip(A['seam']*.8+A['bolt']*.9+A['weld']*.5+B('up', 1)*.35+A['hole'], 0, 1); streak = np.clip(trail(src*np.clip(.55+.8*noise(5, 40), 0, 2), 46)*7, 0, 1)*(1-.7*up); streak = spread(streak, 1.6, 1)
    foot_ = np.zeros((S, S), 'f4')
    for n, (x, y, w, h) in R.items():
        if n not in ('edge', 'inside'): foot_[y:y+h, x:x+w] = np.linspace(0, 1, h)[:, None]**3
    dirt = np.clip(.30*streak+.30*foot_*step(noise(24), -.2, 2)+.13*step(blot, .7, 1.4)+.10*spread(A['seam']+A['bolt']*.6, 7, 7)*3, 0, .60)
    chip = step(B('metal', 2.2)*1.0+.9*B('bolt', 1)*0+.30*noise(4)*(B('metal', 5) > .05)*.6, .55, .1)*(1-A['up'])*.75
    worn = np.clip(np.clip(spread(H, 1.2, 1.2)-spread(H, 4, 4), 0, 1)*.35, 0, .14)          # raised edges rubbed lighter
    t = 1+.022*blot+.012*mid_+.010*fine+.018*brush*(1-cas)+tone+.014*noise(16)*cas+worn*(1-A['bolt']*.8)
    paint = np.array((222, 223, 225), 'f4')/255; grime = np.array((104, 94, 78), 'f4')/255; steel = np.array((132, 133, 134), 'f4')/255
    x, y, w, h = R['inside']; t[y-5:y+h+5, x-5:x+w+5] *= .80
    def coat(base):
        base = base*np.clip(t, .5, 1.12)[..., None]; base = base*(1-inked[..., None]*.86)+A['ink']*(inked*.86)[..., None]*np.clip(t, .8, 1.1)[..., None]
        base = base*(1-dirt[..., None])+grime*dirt[..., None]*np.clip(base.mean(2, keepdims=True)*1.15, .3, 1)
        cv = np.array((118, 114, 98), 'f4')/255*np.clip(1+.05*blot+.05*fine+.09*noise(34, 5)+.07*noise(5, 30), .5, 1.4)[..., None]; base = base*(1-canv[..., None])+cv*canv[..., None]*(1-.5*dirt[..., None])
        q = np.clip(np.maximum(metal*.85, chip), 0, 1)[..., None]; base = base*(1-q)+steel*np.clip(1+.10*mid_+.06*fine, .6, 1.3)[..., None]*q; base = base*np.clip(ao, .35, 1)[..., None]; return np.clip(base*(1-hole[..., None])+.045*hole[..., None], 0, 1)
    ms = np.clip(np.maximum(metal*.85, chip), 0, 1); shine = np.clip((.20+.03*blot-.10*dirt)*(1-ms)+.44*ms-.16*canv, .02, 1)*(1-hole); keep = lambda a, n, z=S: Image.fromarray((np.clip(a, 0, 1)*255+.5).astype('u1')).resize((z, z), Image.BOX).save(f'{OUT}/kerbach_tankshields{n}.png')
    keep(np.dstack([coat(paint*np.ones((S, S, 1), 'f4')), shine]), ''); red = np.clip(1-ms-hole-inked*.86-canv, 0, 1); keep(np.dstack([red, ms*(1-hole), 0*ms]), '_MASK', S//2); keep(np.dstack([ms*.75, 0*ms+1, 0*ms, shine]), '_MET', S//2)
    n1, n2 = noise(46), noise(46); a, b = step(n1, .35, .16)[..., None], step(n2, .62, .16)[..., None]; c = np.array((164, 146, 102), 'f4')*(1-a)+np.array((88, 98, 66), 'f4')*a; c = c*(1-b)+np.array((112, 74, 52), 'f4')*b; keep(np.dstack([coat(c/255), shine]), '_CAMO')
    dx, dy = np.roll(H, -1, 1)-np.roll(H, 1, 1), np.roll(H, -1, 0)-np.roll(H, 1, 0); n = np.dstack([-dx, dy, np.full_like(H, 2)]); n /= np.linalg.norm(n, axis=2, keepdims=True); keep(n*.5+.5, '_NRM')
