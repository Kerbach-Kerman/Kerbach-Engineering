"""Cowls and spinners of the late big radials, one adjustable set for all: Centaurus (Sea Fury), Hercules (Beaufighter), R-3350 Turbo Compound. Shapes are in SPEC, and so is what late_cowl_sheet.py paints.
Used by late_radials.py (model) and late_cowl_sheet.py (paint). Made like ash82_cowl.py, for any round cowl with a body of measured sections behind it.
x = metres behind the spinner's tip, flat end L; heights are from the propeller line. Skins are painted true to scale: along the engine, and round it from the crown down. Left and right share one half.
NOSE: (x, radius) of the cowl from its lip to its rear edge X1. BODY: (x, 25 distances from the propeller line, every 7.5 degrees from the crown to the belly); it starts below the cowl.
XF: from here the body changes to the round flat end RB (the Match button bends the same stretch to the cockpit behind). TAIL: tip of the nacelles."""
from v12kit import *
from seafury_shape import FIREWALL
O = lambda r: (r,)*25                                     # a round section
_A = (.734,)*5+(.732, .724, .690, .635, .628, .626, .626, .627, .630, .634, .682, .728)+(.732,)*8        # Centaurus: flush with the cowl above and below, a step for the exhausts between
SPEC = dict(
    centaurus=dict(L=2.84, TAIL=5.0, XF=2.48, RB=.64, XP=.58, RP=1.943, NB=5,
        NOSE=[(.800, .505), (.804, .522), (.812, .537), (.830, .555), (.860, .586), (.890, .610), (.930, .636), (.980, .664), (1.030, .685), (1.080, .701), (1.130, .711), (1.200, .717), (1.550, .725), (1.900, .731), (2.090, .736)],
        INNER=[(.800, .505), (.808, .496), (.850, .492), (.900, .500)], THROAT=[(.900, .500), (1.00, .60), (1.15, .690), (1.60, .710), (2.088, .722)],
        BODY=[(1.98, tuple(min(r, .715) for r in _A)), (2.06, tuple(min(r, .728) for r in _A)), (2.10, _A), (2.84, FIREWALL)],
        SPIN=[(0, 0), (.006, .032), (.025, .065), (.055, .112), (.118, .187), (.22, .262), (.32, .307), (.41, .331), (.58, .382), (.70, .404), (.758, .413), (.785, .419)], SPINLINES=(.41, .755),
        RINGS=[(1.200, (-5, 5)), (1.900, (-5, 5))], JOINS=[([(1.2, .110), (1.9, .110)], (6, -6)), ([(1.2, -.50), (1.9, -.50)], (6,)), ([(1.9, .38), (2.085, .38)], (-5,)), ([(1.9, -.29), (2.085, -.29)], (5,)), ([(.845, -.40), (1.2, -.46)], ())],
        STUDS=[(x, u) for x in (1.24, 1.55, 1.86) for u in (.150, .070)]+[(x, -.46) for x in (1.26, 1.40, 1.55, 1.70, 1.84)], TOP=(1.2, 1.9, .11),
        PLATE=[(2.105, .345), (2.19, .345), (2.19, -.20), (2.105, -.20)],
        BLINES=[([(2.19, .42), (2.55, .42), (2.55, -.28), (2.19, -.28), (2.19, .42)], (6,)), ([(2.55, .40), (2.84, .40)], (6,)), ([(2.09, .57), (2.84, .60)], (6, -6)), ([(2.1, -.25), (2.45, -.11), (2.84, -.09)], (6,))],
        BSTUDS=[(x, u) for x in (2.13, 2.74) for u in (.60, .55)]+[(2.22, u) for u in (.38, .15, -.05, -.24)]+[(2.52, u) for u in (.38, .15, -.05, -.24)], NRINGS=(2.84, 3.40, 4.00, 4.60)),
    # Hercules: lengths off the Beaufighter's side profiles, whose cowl is 1.34 m across; made 1.39 m so that the engine (52 in) fits. Its leading edge is the exhaust collector.
    hercules=dict(L=2.10, TAIL=4.30, XF=1.80, RB=.64, XP=.34, RP=1.943, NB=3,
        NOSE=[(.500, .520), (.503, .540), (.512, .560), (.530, .583), (.555, .605), (.590, .628), (.630, .648), (.680, .667), (.730, .680), (.785, .690), (1.00, .695), (1.405, .695), (1.656, .695)],
        INNER=[(.500, .520), (.504, .500), (.525, .486), (.570, .484)], THROAT=[(.570, .484), (.64, .53), (.72, .62), (.80, .672), (1.40, .683), (1.655, .700)], METALLIP=.605, FLAPS=(1.405, 1.656, .022),
        BODY=[(1.45, O(.600)), (1.62, O(.628)), (1.80, O(.640)), (2.10, O(.640))],
        SPIN=[(0, 0), (.004, .024), (.016, .050), (.040, .083), (.080, .121), (.130, .158), (.190, .193), (.260, .226), (.340, .254), (.410, .272), (.470, .283), (.490, .285)], SPINLINES=(.215, .455),
        RINGS=[(.605, (5,)), (.785, (-5,)), (.835, (5,)), (1.330, (-5,)), (1.380, ())], JOINS=[([(.835, .05), (1.33, .05)], (6, -6)), ([(.835, -.52), (1.33, -.52)], (6,))],
        STUDS=[(x, u) for x in (.875, 1.08, 1.29) for u in (.092, .008)]+[(x, u) for x in (.81, 1.355) for u in (.60, .45, .28, .10, -.08, -.26, -.43, -.58)], TOP=None, PLATE=None,
        BLINES=[([(1.68, .40), (2.10, .40)], (6,)), ([(1.68, -.36), (2.10, -.40)], (6,)), ([(1.80, .635), (1.80, -.635)], (5, -5))], BSTUDS=[(1.90, u) for u in (.36, .1, -.1, -.33)], NRINGS=(2.10, 2.65, 3.20, 3.75)),
    # R-3350 Turbo Compound: no drawing of a cowl was found. Its width follows the engine's own cowl seal (56.59 in) with room for the sheet, its length the engine's (89.53 in); the hub is a Hamilton Standard's, without a spinner.
    r3350=dict(L=2.76, TAIL=4.95, XF=2.46, RB=.65, XP=.40, RP=2.132, NB=4,
        NOSE=[(.660, .530), (.664, .549), (.676, .570), (.700, .597), (.740, .627), (.790, .656), (.850, .683), (.920, .708), (1.000, .728), (1.080, .741), (1.160, .748), (1.260, .750), (1.700, .750), (2.120, .750), (2.390, .750)],
        INNER=[(.660, .530), (.666, .512), (.690, .500), (.740, .500)], THROAT=[(.740, .500), (.85, .58), (1.00, .680), (1.15, .726), (2.10, .736), (2.389, .752)], FLAPS=(2.120, 2.390, .030),
        BODY=[(2.18, O(.655)), (2.36, O(.685)), (2.46, O(.695)), (2.76, O(.695))],
        SPIN=[(0, 0), (.003, .030), (.012, .056), (.030, .080), (.055, .096), (.090, .106), (.170, .110), (.250, .112), (.262, .128), (.300, .134), (.330, .160), (.400, .172), (.470, .168), (.500, .140)], SPINLINES=(), METALSPIN=1,
        RINGS=[(.98, (-5, 5)), (1.16, (5,)), (2.06, (-5, 5))], JOINS=[([(1.16, .30), (2.06, .30)], (6, -6)), ([(1.16, -.30), (2.06, -.30)], (6, -6)), ([(1.61, .30), (1.61, -.30)], (5, -5)), ([(1.16, -.70), (2.06, -.70)], (6,))],
        STUDS=[(x, u) for x in (1.21, 1.40, 1.56, 1.66, 1.85, 2.02) for u in (.345, .255, -.255, -.345)], TOP=None, PLATE=None,
        BLINES=[([(2.44, .42), (2.76, .42)], (6,)), ([(2.44, -.42), (2.76, -.42)], (6,))], BSTUDS=[(2.60, u) for u in (.38, .15, -.15, -.38)], NRINGS=(2.76, 3.35, 3.95, 4.50)))

def ease(t): t = min(1, max(0, t)); return t*t*(3-2*t)
def lerp(a, b, t): return a+(b-a)*t
def table(T, x):
    for a, b in zip(T, T[1:]):
        if x <= b[0]: break
    t = min(1, max(0, (x-a[0])/(b[0]-a[0]))); return [lerp(p, q, t) for p, q in zip(a[1:], b[1:])]
def run(P):
    d = [0]
    for a, b in zip(P, P[1:]): d.append(d[-1]+math.dist(a, b))
    return d
def down(P):
    """Distance from the crown round to each point of a 48-point section, metres."""
    d = [0]*48
    for s in (1, -1):
        for k in range(1, 25): a, b = P[(12+s*(k-1)) % 48], P[(12+s*k) % 48]; d[(12+s*k) % 48] = max(d[(12+s*k) % 48], d[(12+s*(k-1)) % 48]+math.dist(a, b))
    return d
SIZE_M, PX = 2048, 400                                    # pixels a metre
SWATCH_M = 'iron black dark steel paint copper'.split()
class Late:
    def __init__(s, name):
        s.name = name; s.__dict__.update(SPEC[name]); s.X1 = s.NOSE[-1][0]; s.D = run(s.NOSE); s.RC = max(r for _, r in s.NOSE); s.HALF = math.pi*s.RC; s.X0 = s.BODY[0][0]
        wide = max(max(down(s.ring(x))) for x, _ in s.BODY); assert wide*PX < 1010 and s.HALF*PX < 1010, (wide, s.HALF)
        s.RECT = dict(cowl=(10, 10, round(s.HALF*PX), round(s.D[-1]*PX)), body=(10, 764, round(wide*PX), round((s.L-s.X0)*PX)), nacelle=(1034, 10, round(wide*PX), round((s.TAIL-s.X0)*PX)), spinner=(10, 1124, 440, round(run(s.SPIN)[-1]*PX)), end=(466, 1124, 540, 500), scoop=(1100, 1300, 400, 560))
        s.RECT.update({n: (10+i*150, 1640, 120, 120) for i, n in enumerate(SWATCH_M)}); assert s.D[-1]*PX < 740 and s.RECT['body'][3] < 350 and s.RECT['nacelle'][3] < 1280, s.RECT
    def nose(s, x): return table(s.NOSE, x)[0]
    def along(s, x): return table([(p[0], d) for p, d in zip(s.NOSE, s.D)], x)[0]             # way over the cowl's skin from its lip
    def around(s, R): return [(R[i]*math.cos(math.radians(7.5*j)), R[i]*math.sin(math.radians(7.5*j))) for j in range(48) for i in [abs((j+12) % 48-24)]]
    def radii(s, x): return table([(x_, *R) for x_, R in s.BODY], x)
    def ring(s, x): return s.around(s.radii(x))
    def flare(s, x): t = ease((x-s.XF)/(s.L-s.XF)); return s.around([lerp(r, s.RB, t) for r in s.radii(x)])
    def tail(s, lift):
        """Section of a nacelle; lift = height of the tail tip."""
        P = s.ring(s.XF); T_, B_, W = P[12][1], -P[36][1], max(p[0] for p in P); c, H = (T_-B_)/2, (T_+B_)/2
        def sec(x):
            t = max(0, (x-s.XF)/(s.TAIL-s.XF)); h = math.sqrt(max(0, 1-t**2.2))*(1-.10*t); z = lerp(c, lift, ease(t)*.35+.65*t**1.5); k = ease(1.5*t); Q = []
            for y, u in P: a = math.atan2((u-c)/H, y/W); Q.append((h*lerp(y, W*math.cos(a), k), z+h*lerp(u-c, H*math.sin(a), k)))
            return Q
        return sec
    def place(s, sec, x, up):
        """How far down from the crown a height lies on the section at x."""
        P = sec(x); d = down(P); Q = [(P[i % 48][1], d[i % 48]) for i in range(12, -13, -1)]
        for (u0, a), (u1, b) in zip(Q, Q[1:]):
            if u1 <= up <= u0: return a+(b-a)*(u0-up)/max(1e-9, u0-u1)
        return 0 if up > 0 else d[36]
    def uv(s, name, px, py): x, y, w, h = s.RECT[name]; return (x+min(w, max(0, px)))/SIZE_M, 1-(y+min(h, max(0, py)))/SIZE_M
    def patch(s, name): x, y, w, h = s.RECT[name]; return x/SIZE_M, (x+w)/SIZE_M, 1-y/SIZE_M, 1-(y+h)/SIZE_M

class Skin(Mesh):                                         # like Mesh, but its plain colours come from the cowls' picture; k = the engine's Late
    def __init__(w, k): super().__init__(k.L); w.k = k
    @staticmethod
    def sw(n, u, t): return (10+SWATCH_M.index(n)*150+120*min(1, max(0, u)))/SIZE_M, 1-(1640+120*min(1, max(0, t)))/SIZE_M
    def lathe(w, name, pts, seg=48):                      # in one plain colour
        for (x0, r0), (x1, r1) in zip(pts, pts[1:]):
            for j in range(seg): a, b = 360*j/seg, 360*(j+1)/seg; w.quad([w.p(x0, r0, a), w.p(x1, r1, a), w.p(x1, r1, b), w.p(x0, r0, b)], [Skin.sw(name, *q) for q in ((.3, .3), (.3, .7), (.7, .7), (.7, .3))])
    def wrap(w, name, X, sec, real=None):
        """Skin through the sections sec; real = the sections it is painted for, if others: where the round end is, lines then run straight after Match."""
        real = real or sec
        for x0, x1 in zip(X, X[1:]):
            A, B = sec(x0), sec(x1); a, b = down(real(x0)), down(real(x1)); P = lambda x, d: w.k.uv(name, d*PX, (x-w.k.X0)*PX)
            for j in range(48): k = (j+1) % 48; w.quad([pt(w, x0, *A[j]), pt(w, x1, *B[j]), pt(w, x1, *B[k]), pt(w, x0, *A[k])], [P(x0, a[j]), P(x1, b[j]), P(x1, b[k]), P(x0, a[k])])
    def ring(w, x0=None, x1=None, but=lambda a: False, lift=0):
        """The cowl itself between two x (default all of it), without the directions but; lift = how far its rear edge is raised, for flaps."""
        k = w.k; x0 = k.NOSE[0][0] if x0 is None else x0; x1 = k.X1 if x1 is None else x1; f = lambda j: k.HALF*PX*abs(((j-12+24) % 48)-24)/24; X = [x0]+[x for x, _ in k.NOSE if x0 < x < x1]+[x1]
        for a, b in zip(X, X[1:]):
            r0, r1 = (k.nose(x)+lift*(x-x0)/(x1-x0) for x in (a, b)); ya, yb = k.along(a)*PX, k.along(b)*PX
            for j in range(48):
                if not but(7.5*j+3.75): e, g = f(j), f(j+1); w.quad([w.p(a, r0, 7.5*j), w.p(b, r1, 7.5*j), w.p(b, r1, 7.5*j+7.5), w.p(a, r0, 7.5*j+7.5)], [k.uv('cowl', e, ya), k.uv('cowl', e, yb), k.uv('cowl', g, yb), k.uv('cowl', g, ya)])
    def spinner(w):
        S = w.k.SPIN; d = run(S)
        for ((x0, r0), a), ((x1, r1), b) in zip(zip(S, d), zip(S[1:], d[1:])):
            for j in range(40):                           # the picture covers half the way round and is mirrored
                f = lambda i: 440*(1-abs(1-(i/20) % 2)); q = [(w.p(x0, r0, 9*j), w.k.uv('spinner', f(j), a*PX)), (w.p(x1, r1, 9*j), w.k.uv('spinner', f(j), b*PX)), (w.p(x1, r1, 9*j+9), w.k.uv('spinner', f(j+1), b*PX)), (w.p(x0, r0, 9*j+9), w.k.uv('spinner', f(j+1), a*PX))]
                r0 < 1e-6 and q.pop(3); w.quad([p for p, _ in q], [t for _, t in q])
