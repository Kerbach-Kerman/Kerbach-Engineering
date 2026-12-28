"""The ASh-82FN's cowls and spinner: shapes measured off H. Leonard's La-5FN three-view (117.5 points a metre, so good to about a centimetre), and where each piece lies on their own picture
kerbach_ash82_cowl.png. Used by ash82.py (model) and ash82_cowl_sheet.py (paint). Made like vk105_cowl.py, but for a radial: a round cowl, a slot for the exhausts, and behind it the fuselage's own oval.
x = metres behind the tip of the starter dog, flat end L; heights are from the propeller line. The drawing has no cross-sections: the oval between its side and top views passes through the panel joint that both views show.
The skin is painted true to scale: along the engine, and round it from the crown down. Left and right share one half."""
from v12kit import *
L, D, XP, TAIL = 2.365, .14, .38, 4.25                   # D: the engine sits this much further forward than the distances in ash82.py say
RC, X1, X2, XF, RB = .648, 1.773, 2.06, 2.08, .640       # cowl's radius and rear edge, end of the heat plate, start and radius of the flare to the flat end
SLOT, X3 = (-22.5, 37.5), 1.85                           # the exhaust slot: degrees above the horizontal, and its rear edge
NOSE = [(.540, .432), (.545, .448), (.560, .463), (.580, .482), (.600, .497), (.650, .530), (.700, .556), (.800, .596), (.900, .622), (1.000, .641), (1.035, .645), (1.100, RC), (1.40, RC), (X1, RC)]
BODY = [(X1, .570, .660, -.648, 2.3, 2.5), (X2, .545, .667, -.645, 2.3, 2.6), (L, .535, .667, -.638, 2.3, 2.6)]     # x, half width, top, bottom, roundness below and above; the last is the front end of the la5fn cockpit
SPIN = [(.065, 0), (.067, .045), (.080, .071), (.100, .094), (.150, .148), (.200, .194), (.250, .229), (.300, .257), (.400, .297), (.500, .318), (.536, .326)]
def ease(t): t = min(1, max(0, t)); return t*t*(3-2*t)
def lerp(a, b, t): return a+(b-a)*t
def table(T, x):
    for a, b in zip(T, T[1:]):
        if x <= b[0]: break
    t = min(1, max(0, (x-a[0])/(b[0]-a[0]))); return [lerp(p, q, t) for p, q in zip(a[1:], b[1:])]
def nose(x): return table(NOSE, x)[0]
def oval(x, a):
    w, t, b, lo, hi = table(BODY, x); c, s = abs(math.cos(math.radians(a))), math.sin(math.radians(a)); n, h = (hi, t) if s > 0 else (lo, -b); return ((c/w)**n+(abs(s)/h)**n)**(-1/n)
def rad(x, a):
    """Distance from the propeller line to the fuselage behind the cowl: round at the cowl's edge, the fuselage's oval from X2 on; the heat plate behind the exhausts dives in sooner."""
    e = abs(math.degrees(math.asin(math.sin(math.radians(a))))); e = math.copysign(e, math.sin(math.radians(a))); m = ease(1-max(0, SLOT[0]-e, e-SLOT[1])/7.5)
    t = lerp(ease((x-X1)/(X2-X1)), ease((x-1.63)/(X2-1.63)), m); return lerp(RC-.004, oval(x, a), t)
ANG = [7.5*j for j in range(48)]
def around(f): return [(f(a)*math.cos(math.radians(a)), f(a)*math.sin(math.radians(a))) for a in ANG]
def ring(x): return around(lambda a: rad(x, a))
def flare(x): t = max(0, (x-XF)/(L-XF)); return around(lambda a: lerp(rad(x, a), RB, ease(t)))
def outer(x, a): return nose(x) if x <= X1 else rad(x, a)
def crown(x, s):
    """Height of the skin's upper side at a distance s from the middle."""
    a = 90.
    for _ in range(6): a = math.degrees(math.acos(min(.99, abs(s)/outer(x, a))))
    return outer(x, a)*math.sin(math.radians(a))
def tail(lift):
    """Section of a nacelle; lift = height of the tail tip."""
    P = ring(XF); T_, B_, W = P[12][1], -P[36][1], P[0][0]; c, H = (T_-B_)/2, (T_+B_)/2
    def sec(x):
        t = max(0, (x-XF)/(TAIL-XF)); h = math.sqrt(max(0, 1-t**2.2))*(1-.10*t); z = lerp(c, lift, ease(t)*.35+.65*t**1.5); k = ease(1.5*t); Q = []
        for s, u in P: a = math.atan2((u-c)/H, s/W); Q.append((h*lerp(s, W*math.cos(a), k), z+h*lerp(u-c, H*math.sin(a), k)))
        return Q
    return sec
# air intake along the top: x, height of its crest, half width. Its mouth leans back, from the cowl's lip to MOUTH
INTAKE = [(.600, .553, .140), (.650, .582, .147), (.700, .606, .152), (.800, .643, .160), (.900, .670, .165), (1.000, .686, .169), (1.150, .701, .172), (1.300, .710, .174), (1.500, .716, .174), (1.660, .718, .172), (1.780, .713, .160), (1.860, .703, .134), (1.920, .692, .100), (1.970, .680, .055)]
GUN = (.227, .536)                                       # the cannons' ports beside it: side, up
COOLER = (1.410, 1.960, .303, -.843)                     # oil cooler underneath: from, to, half width, bottom

# ---- the picture: rows run along the engine
SIZE_M, PX = 2048, 400                                  # pixels a metre
def run(P):
    d = [0]
    for a, b in zip(P, P[1:]): d.append(d[-1]+math.dist(a, b))
    return d
NOSE_D = run(NOSE); HALF = math.pi*RC
def along(x): return table([(p[0], d) for p, d in zip(NOSE, NOSE_D)], x)[0]                     # way over the cowl's skin from its lip
RECT = dict(cowl=(10, 10, round(HALF*PX), round(NOSE_D[-1]*PX)), body=(10, 610, 850, round((L-X1)*PX)), nacelle=(880, 10, 850, round((TAIL-X1)*PX)), intake=(10, 870, 260, 580), cooler=(290, 870, 420, 270), spinner=(290, 1160, 440, 250), matrix=(290, 1430, 300, 120), end=(880, 1030, 560, 560))
SWATCH_M = 'iron black dark steel paint'.split()
RECT.update({n: (10+i*150, 1600, 120, 120) for i, n in enumerate(SWATCH_M)})
def uv(name, px, py): x, y, w, h = RECT[name]; return (x+min(w, max(0, px)))/SIZE_M, 1-(y+min(h, max(0, py)))/SIZE_M
def down(P):
    """Distance from the crown round to each point of a 48-point section, metres."""
    d = [0]*48
    for s in (1, -1):
        for k in range(1, 25): a, b = P[(12+s*(k-1)) % 48], P[(12+s*k) % 48]; d[(12+s*k) % 48] = max(d[(12+s*k) % 48], d[(12+s*(k-1)) % 48]+math.dist(a, b))
    return d
def place(sec, x, up):
    """How far down from the crown a height lies on the section at x."""
    P = sec(x); d = down(P); Q = [(P[i % 48][1], d[i % 48]) for i in range(12, -13, -1)]
    for (u0, a), (u1, b) in zip(Q, Q[1:]):
        if u1 <= up <= u0: return a+(b-a)*(u0-up)/max(1e-9, u0-u1)
    return 0 if up > 0 else d[36]

class Skin(Mesh):                                        # like Mesh, but its plain colours come from the cowls' picture
    @staticmethod
    def sw(n, u, t): return uv(n, 120*min(1, max(0, u)), 120*min(1, max(0, t)))
    def lathe(w, name, pts, seg=48):                     # in one plain colour
        for (x0, r0), (x1, r1) in zip(pts, pts[1:]):
            for j in range(seg): a, b = 360*j/seg, 360*(j+1)/seg; w.quad([w.p(x0, r0, a), w.p(x1, r1, a), w.p(x1, r1, b), w.p(x0, r0, b)], [Skin.sw(name, *q) for q in ((.3, .3), (.3, .7), (.7, .7), (.7, .3))])
    def wrap(w, name, X, sec, but=lambda a: False):
        """Skin of the body; but = directions that are left open."""
        for x0, x1 in zip(X, X[1:]):
            A, B = sec(x0), sec(x1); a, b = down(A), down(B); P = lambda x, d: uv(name, d*PX, (x-X1)*PX)
            for j in range(48):
                k = (j+1) % 48
                if not but(7.5*j+3.75): w.quad([pt(w, x0, *A[j]), pt(w, x1, *B[j]), pt(w, x1, *B[k]), pt(w, x0, *A[k])], [P(x0, a[j]), P(x1, b[j]), P(x1, b[k]), P(x0, a[k])])
    def round(w):
        """The cowl itself, from its lip to its rear edge."""
        f = lambda j: HALF*PX*abs(((j-12+24) % 48)-24)/24
        for (x0, r0), (x1, r1), a, b in zip(NOSE, NOSE[1:], NOSE_D, NOSE_D[1:]):
            for j in range(48):
                e, g = f(j), f(j+1); w.quad([w.p(x0, r0, 7.5*j), w.p(x1, r1, 7.5*j), w.p(x1, r1, 7.5*j+7.5), w.p(x0, r0, 7.5*j+7.5)], [uv('cowl', e, a*PX), uv('cowl', e, b*PX), uv('cowl', g, b*PX), uv('cowl', g, a*PX)])
    def spinner(w):
        d = run(SPIN)
        for ((x0, r0), a), ((x1, r1), b) in zip(zip(SPIN, d), zip(SPIN[1:], d[1:])):
            for j in range(40):                          # the picture covers half the way round and is mirrored
                f = lambda i: 440*(1-abs(1-(i/20) % 2)); q = [(w.p(x0, r0, 9*j), uv('spinner', f(j), a*PX)), (w.p(x1, r1, 9*j), uv('spinner', f(j), b*PX)), (w.p(x1, r1, 9*j+9), uv('spinner', f(j+1), b*PX)), (w.p(x0, r0, 9*j+9), uv('spinner', f(j+1), a*PX))]
                r0 < 1e-6 and q.pop(3); w.quad([p for p, _ in q], [t for _, t in q])
def plain(name): a, b = Skin.sw(name, .2, .2), Skin.sw(name, .8, .8); return a[0], b[0], b[1], a[1]
def patch(name): x, y, w, h = RECT[name]; return x/SIZE_M, (x+w)/SIZE_M, 1-y/SIZE_M, 1-(y+h)/SIZE_M
