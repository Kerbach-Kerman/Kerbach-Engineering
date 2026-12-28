"""The Wildcat's cowl for the R-1830 (mesh Cowl, look Stubby): sections, and where each piece lies on its own picture kerbach_r1830_cowl.png. Used by r1830.py (model) and r1830_cowl_sheet.py (paint).
x = metres behind the propeller's tip, as in r1830.py: LIP is the cowl's front edge, BEAD where its rounded front ends, FLAP to GAP the cooling flaps, L the joint, 1.387 m behind the lip. The aircraft's frames are measured from the lip.
Sections are distances from the propeller line, every 7.5 degrees from the crown (90) down one side to the belly (-90), off Jumpei Temma's F4F-4 sheets (1/48, 246 points a metre, so good to about half a centimetre).
The skin is painted true to scale: along the engine, and round it from the crown down. Left and right share one half."""
from propkit import *
from v12kit import own_mat
L, LIP, BEAD, FLAP, GAP, STEP = 2.15, .763, 1.084, 1.553, 1.775, 1.786
RE = .657                                               # radius of the flat end
SECTIONS = [(BEAD, [.685, .681, .677, .677, .676, .675, .675, .675, .675, .674, .673, .672, .672]+[.672]*12),
 (GAP, [.768, .762, .753, .744, .733, .725, .721, .719, .717, .716, .716, .718, .723, .730, .735, .740, .746, .751, .758, .762, .766, .765, .762, .760, .760]),
 (STEP, [.752, .746, .739, .730, .720, .714, .711, .709, .708, .708, .707, .709, .714, .722, .727, .732, .736, .741, .746, .750, .751, .748, .744, .743, .744]),      # the body starts a step further in
 (L, [.806, .798, .784, .767, .755, .748, .744, .740, .733, .726, .720, .717, .717, .725, .737, .746, .755, .763, .767, .773, .783, .784, .782, .777, .775])]       # what the f4f cockpit starts with
def ease(t): t = min(1, max(0, t)); return t*t*(3-2*t)
def lerp(a, b, t): return a+(b-a)*t
def off_top(a): return abs((a-90+180) % 360-180)        # degrees from the crown
def at_angle(R, a): f = off_top(a)/7.5; i = min(23, int(f)); return lerp(R[i], R[i+1], f-i)
def rad(x, a):
    i = max(k for k in range(3) if SECTIONS[k][0] <= x+1e-9 or k == 0); (p, A), (q, B) = SECTIONS[i:i+2]; t = min(1, max(0, (x-p)/(q-p))); return lerp(at_angle(A, a), at_angle(B, a), t)
def body(x, a):                                         # behind the flaps, as built: it runs to a circle, which the match button replaces
    return lerp(rad(x, a), RE, ease((x-STEP)/(L-STEP)))
# ---- the rounded front with the air scoop in its top
MOUTH = 20.                                             # half the scoop's width, degrees
NOSE = [(0, 0), (.008, .07), (.024, .20), (.049, .365), (.080, .50), (.115, .625), (.190, .814), (.255, .92), (BEAD-LIP, 1)]      # behind the lip, share of the way out to the skin
def scoop(a): d = off_top(a)/MOUTH; return .072*(1-d*d)**.5 if d < 1 else 0
def nose(k, a):
    """(x, distance) of the front's k-th ring. The crown is fuller than the rest, because it carries the scoop."""
    s, g = NOSE[k]; w = ease((43-off_top(a))/26); r = .503+scoop(a); return LIP+s-.006*(w if s < .01 else 0), r+(rad(BEAD, a)-r)*g**(1-.42*w)

# ---- the picture
SIZE_M, PX = 2048, 700                                  # pixels a metre
RUN = [0]                                               # length of the skin from the lip back to each ring of the front, taken at the side
for (p, g), (q, h) in zip(NOSE, NOSE[1:]): RUN.append(RUN[-1]+math.hypot(q-p, (h-g)*.17))
def run(x):
    s = x-LIP
    for (p, _), (q, _), a, b in zip(NOSE, NOSE[1:], RUN, RUN[1:]):
        if s <= q: return lerp(a, b, max(0, (s-p)/(q-p)))
    return RUN[-1]+x-BEAD
def girth(R):
    """Distance round the skin from the crown, every 7.5 degrees."""
    d = [0]
    for i in range(24): d.append(d[-1]+math.dist((R[i]*math.cos(math.radians(7.5*i)), R[i]*math.sin(math.radians(7.5*i))), (R[i+1]*math.cos(math.radians(7.5*i+7.5)), R[i+1]*math.sin(math.radians(7.5*i+7.5)))))
    return d
ROUND = {}
def down(x, a):
    k = round(max(x, BEAD), 4)
    if k not in ROUND: ROUND[k] = girth([(rad if k < STEP else body)(k, 90-7.5*i) for i in range(25)])
    f = off_top(a)/7.5; i = min(23, int(f)); return lerp(ROUND[k][i], ROUND[k][i+1], f-i)
RECT = dict(cowl=(10, 10, 1730, round(run(L)*PX)), end=(10, 1090, 760, 760))
SWATCH_M = 'iron black dark steel paint'.split(); RECT.update({n: (1770, 10+i*150, 120, 120) for i, n in enumerate(SWATCH_M)})
def uv(name, px, py): x, y, w, h = RECT[name]; return (x+min(w, max(0, px)))/SIZE_M, 1-(y+min(h, max(0, py)))/SIZE_M
def angle(x, up):
    """Angle at which the skin is that high above the propeller line; for the painter. Behind the step too the real section counts, because the button moves the skin straight out to it."""
    lo, hi = -90., 90.
    for _ in range(40): m = (lo+hi)/2; lo, hi = (m, hi) if rad(max(x, BEAD), m)*math.sin(math.radians(m)) < up else (lo, m)
    return lo

class Skin(Mesh):                                       # like Mesh, but its plain colours come from the cowl's picture
    @staticmethod
    def sw(n, u, t): return uv(n, 120*min(1, max(0, u)), 120*min(1, max(0, t)))
    @staticmethod
    def bv(band, t): return 0
    def ring(w, sw, A, B, ang):
        """Strip between two rings, functions angle -> (x, distance), front to back; sw = None takes the painted skin."""
        for a0, a1 in zip(ang, ang[1:]):
            q = [(A, a0), (B, a0), (B, a1), (A, a1)]; P = [w.p(*f(a), a) for f, a in q]
            T = [uv('cowl', down(f(a)[0], a)*PX, run(f(a)[0])*PX) for f, a in q] if sw is None else [w.sw(sw, .2+.6*(k in (2, 3)), .2+.6*(k in (1, 2))) for k in range(4)]
            keep = [k for k in range(4) if (P[k]-P[k-1]).length > 1e-5]; len(keep) > 2 and w.quad([P[k] for k in keep], [T[k] for k in keep])
    def spin(w, sw, pts, seg=48):                       # round liner in one plain colour
        for (x0, r0), (x1, r1) in zip(pts, pts[1:]): w.ring(sw, lambda a: (x0, r0), lambda a: (x1, r1), [360*j/seg for j in range(seg+1)])
FLAPS = [(36, 60), (11.2, 36), (-12.4, 11.2), (-70, -39.4)]      # on the left; the same on the right
def cowl(w):
    A = sorted({90+d*s for d in (0, 4, 8, 12, 15.5, 18, 19.5, MOUTH, 26, 32, 38, 45) for s in (1, -1)}|{37.5-7.5*i for i in range(35)}); A = [a for a in A if a >= A[-1]-360+1e-6]; A = [A[-1]-360]+A
    N = [lambda a, k=k: nose(k, a) for k in range(len(NOSE))]; lip = lambda x, r: lambda a: (x-.006*ease((43-off_top(a))/26), r)
    w.ring('paint', lip(.800, .474), lip(.775, .479), A); w.ring('paint', lip(.775, .479), lip(.764, .491), A); w.ring('paint', lip(.764, .491), lip(LIP, .503), A)
    for f, g in zip(N, N[1:]): w.ring(None, f, g, A)
    g = [a for a in A if 90-MOUTH-1e-6 <= a <= 90+MOUTH+1e-6]; inner = lip(LIP, .503); back = lambda f: lambda a: (.99, f(a)[1])                       # the scoop's mouth
    w.ring('dark', inner, back(inner), g); w.ring('dark', back(inner), back(N[0]), g); w.ring('dark', back(N[0]), N[0], g)
    B = [7.5*j for j in range(49)]; on = lambda x: lambda a: (x, rad(x, a))
    for x0, x1 in zip((BEAD, 1.24, 1.40), (1.24, 1.40, FLAP)): w.ring(None, on(x0), on(x1), A if x0 == BEAD else B)
    ends = sorted([(180-b, 180-a, 1) for a, b in FLAPS]+[(a % 360, a % 360+b-a, 1) for a, b in FLAPS]); parts = []
    for i, (a, b, _) in enumerate(ends): c = ends[(i+1) % len(ends)][0]+360*(i == len(ends)-1); parts += [(a, b, 1)]+([(b, c, 0)] if c-b > .01 else [])
    for a, b, open_ in parts:                            # flaps stand a little open; the panels between them are fixed
        n = max(1, round((b-a)/7.5)); g = [a+(b-a)*i/n for i in range(n+1)]
        if open_: g[0] += .35; g[-1] -= .35
        e = lambda x, d=0: lambda a: (x, rad(x, a)+.026*open_*(x-FLAP)/(GAP-FLAP)-d)
        w.ring(None, e(FLAP), e(GAP), g); w.ring('dark', e(GAP, .008), e(FLAP, .008), g); w.ring('steel', e(GAP), e(GAP, .008), g)
        for a_, s in ((g[0], 1), (g[-1], -1)):
            if open_: q = [w.p(*e(FLAP)(a_), a_), w.p(*e(GAP, .008)(a_), a_), w.p(*e(GAP)(a_), a_)]; w.quad(q[::s], [w.sw('paint', u, v) for u, v in ((.2, .2), (.8, .2), (.8, .4))][::s])
    X = [STEP, 1.83, 1.89, 1.96, 2.03, 2.10, L]; sk = lambda x: lambda a: (x, body(x, a))      # one piece from the step to the joint: the match button bends this
    for x0, x1 in zip(X, X[1:]): w.ring(None, sk(x0), sk(x1), B)
    q = [w.p(L, RE, a) for a in B[:-1]]; w.quad(q, [uv('end', 380+570*p.x, 380-570*p.y) for p in q])
    w.spin('dark', [(1.56, .655), (1.10, .650), (.94, .620), (.84, .565), (.80, .474)])         # inside of the front, then what is seen under the flaps
    w.spin('dark', [(1.54, .56), (1.68, .64), (STEP, .706)])
    for s in (-1, 1):                                    # the two exhausts, cut off along the belly
        e = 270+s*20.4; w.pipe('iron', [(1.55, .60, e), (1.68, .710, e), (1.80, .748, e), (1.95, .752, e)], .058, 12, 3); w.cyl('black', 1.948, .752, e, .049, .010, 'along', 12)
