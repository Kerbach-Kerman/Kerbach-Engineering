"""The Clerget 9B's cowls, those of the Sopwith Camel: shapes, and where each piece lies on their own picture kerbach_clerget_cowl.png. Used by clerget9b.py (model) and clerget_cowl_sheet.py (paint). First rotary made like a74_cowl.py.
x = metres behind the propeller hub's front, L = the flat end. Measured off the F.1 three-view on airwar.ru (133 points a metre) and the drawing with sizes in Flight, 1918: cowl 1.06 across and .375 deep, firewall .5575 behind the hub's front.
The engine is longer than the space in front of the real firewall, so the part brings the first .54 m of the fuselage with it, as far as the seam where the Camel's metal panels end; the cockpit (camel_shape.py) starts there.
The skin is painted true to scale: along the engine, and round it from the crown down. Left and right share one half."""
from v12kit import *
L, XF, XS, TAIL = 1.10, .5575, .3425, 2.62               # flat end, the real firewall, where the cut under the chin starts, tip of the nacelles
R, RB, FLOOR = .530, .552, -.390                         # radius of the cowl, of the round end; height of the fuselage's belly at the firewall
PROF = [(.196, .383), (.186, .390), (.1825, .400), (.187, .420), (.200, .441), (.222, .468), (.250, .490), (.285, .509), (.315, .521), (XS, .528), (.375, R), (XF, R)]
CUT = [(XS, -.530), (.360, -.508), (.3775, -.490), (.4125, -.4575), (.445, -.432), (.475, -.4125), (.515, -.397), (XF, FLOOR)]      # the cowl's lower edge rises to the belly: exhaust, oil and air leave here
CORNER = 48.75                                           # the box's lower corner, degrees below the horizontal
def ease(t): t = min(1, max(0, t)); return t*t*(3-2*t)
def table(T, x):
    for a, b in zip(T, T[1:]):
        if x <= b[0]: return a[1]+(b[1]-a[1])*max(0, (x-a[0])/(b[0]-a[0]))
    return T[-1][1]
ANG = [7.5*j for j in range(48)]; ANG[30], ANG[42] = 180+CORNER, 360-CORNER
def flare(x, r=R-.004):
    """Skin behind the firewall: the cowl's circle cut off flat at the belly, which grows into the round flat end."""
    t = ease((x-.62)/(L-.62)); P = []
    for a in ANG: s = math.sin(math.radians(a)); q = min(r, FLOOR/s) if s < 0 else r; q += (RB-q)*t; P.append((q*math.cos(math.radians(a)), q*s))
    return P
def tail(lift):
    """Section of a nacelle; lift = how far the tail tip sits above the centre line: .25 keeps the top straight and sweeps the belly up, 0 is straight."""
    def sec(x):
        if x <= L: return flare(x)
        t = (x-L)/(TAIL-L); r, l = RB*math.sqrt(max(0, 1-t**2.3))*(1-.12*t), lift*t**1.6; return [(r*math.cos(math.radians(a)), l+r*math.sin(math.radians(a))) for a in ANG]
    return sec

# ---- the picture: rows run along the engine
SIZE_M, PX = 2048, 420                                  # pixels a metre
ARC = [0]
for _a, _b in zip(PROF, PROF[1:]): ARC.append(ARC[-1]+math.dist(_a, _b))
def arc(x):                                              # way along the nose's skin from its lip; from the foremost ring on
    return table([(p[0], s) for p, s in list(zip(PROF, ARC))[2:]], x)
XB = XF-.006                                            # front edge of the skin behind the cowl, hidden under it
RECT = dict(nose=(10, 10, 710, round(ARC[-1]*PX)), cowl=(10, 260, 740, round((L-XB)*PX)), nacelle=(770, 10, 740, round((TAIL-XB)*PX)), end=(10, 520, 500, 500))
START = dict(cowl=XB, nacelle=XB)
SWATCH_M = 'iron black dark steel paint'.split()
RECT.update({n: (1530+(i % 3)*150, 10+i//3*150, 120, 120) for i, n in enumerate(SWATCH_M)})
def uv(name, px, py): x, y, w, h = RECT[name]; return (x+min(w, max(0, px)))/SIZE_M, 1-(y+min(h, max(0, py)))/SIZE_M
def round_(a): return math.radians(abs((a-90+180) % 360-180))      # way round from the crown
def down(P):
    """Distance from the crown round to each point of a 48-point section, metres."""
    d = [0]*48
    for s in (1, -1):
        for k in range(1, 25): a, b = P[(12+s*(k-1)) % 48], P[(12+s*k) % 48]; d[(12+s*k) % 48] = max(d[(12+s*k) % 48], d[(12+s*(k-1)) % 48]+math.dist(a, b))
    return d
class Skin(Mesh):                                        # like Mesh, but its plain colours come from the cowls' picture
    @staticmethod
    def sw(n, u, t): return uv(n, 120*min(1, max(0, u)), 120*min(1, max(0, t)))
    def wrap(w, name, X, sec):
        for x0, x1 in zip(X, X[1:]):
            A, B = sec(x0), sec(x1); a, b = down(A), down(B); P = lambda x, d: uv(name, d*PX, (x-START[name])*PX)
            for j in range(48): k = (j+1) % 48; w.quad([pt(w, x0, *A[j]), pt(w, x1, *B[j]), pt(w, x1, *B[k]), pt(w, x0, *A[k])], [P(x0, a[j]), P(x1, b[j]), P(x1, b[k]), P(x0, a[k])])
def patch(name): x, y, w, h = RECT[name]; return x/SIZE_M, (x+w)/SIZE_M, 1-y/SIZE_M, 1-(y+h)/SIZE_M

def front(w):
    """The Camel's cowl: a deep round lip, cut away underneath."""
    low = lambda x: -90 if x <= XS else math.degrees(math.asin(max(-1, table(CUT, x)/R))); n = 48
    ang = lambda x: [low(x)+(180-2*low(x))*j/n for j in range(n+1)]; X = [p[0] for p in PROF]
    rows = [(x, r, s) for (x, r), s in zip(PROF, ARC)][:10]+[(x, table(PROF, x), arc(x)) for x, _ in CUT[1:]]
    for (x0, r0, s0), (x1, r1, s1) in zip(rows, rows[1:]):
        A, B = ang(x0 if r0 > .5 else 0), ang(x1 if r1 > .5 else 0)
        for j in range(n): w.quad([w.p(x0, r0, A[j]), w.p(x1, r1, B[j]), w.p(x1, r1, B[j+1]), w.p(x0, r0, A[j+1])][::1], [uv('nose', R*round_(a)*PX, s*PX) for a, s in ((A[j], s0), (B[j], s1), (B[j+1], s1), (A[j+1], s0))])
    IN = [(x, R-.007) for x, _ in CUT[::-1]]+[(.315, .513), (.285, .500), (.250, .480), (.222, .458), (.203, .434), (.193, .412), (.196, .383)]
    for (x0, r0), (x1, r1) in zip(IN, IN[1:]):           # inside of the cowl
        A, B = ang(x0), ang(x1)
        for j in range(n): w.quad([w.p(x0, r0, A[j]), w.p(x1, r1, B[j]), w.p(x1, r1, B[j+1]), w.p(x0, r0, A[j+1])], [Skin.sw('iron', *t) for t in ((.3, .3), (.3, .6), (.6, .6), (.6, .3))])
    for m in (1, -1): w.pipe('steel', [(x, R-.003, 90+m*(90-low(x))) for x, _ in CUT], .006, 5, 1)                     # rolled edge of the cut
    cap(w, XF-.001, [(y*.992, z*.992) for y, z in flare(XF)], (*Skin.sw('dark', .1, .1)[:1], Skin.sw('dark', .9, .1)[0], Skin.sw('dark', .1, .1)[1], Skin.sw('dark', .1, .9)[1]))      # firewall behind the engine
    n = 48; A = ang(XF)
    for x0, r0, x1, r1 in ((.543, R+.003, .5585, R+.003), (.5585, R+.003, .5586, R-.006), (.5429, R-.002, .543, R+.003)):    # the band that holds it to the firewall
        for j in range(n): w.quad([w.p(x0, r0, A[j]), w.p(x1, r1, A[j]), w.p(x1, r1, A[j+1]), w.p(x0, r0, A[j+1])], [Skin.sw('steel', *t) for t in ((.3, .3), (.3, .6), (.6, .6), (.6, .3))])
    for up in (.2875, -.265):                             # its catches, two a side
        a = math.degrees(math.asin(up/R))
        for e in (a, 180-a): w.box('steel', .5515, R+.004, e, (.030, .014, .050), .004); w.cyl('iron', .5515, R+.011, e, .006, .006, 'out', 6)
def scoops(w):
    """Air for the carburettor: a round hole in either side, behind the firewall."""
    x = 1.030; r = math.hypot(*flare(x)[2])
    for a in (17, 163): w.cyl('steel', x, r, a, .047, .014, 'out', 18); w.cyl('dark', x, r+.0065, a, .038, .003, 'out', 18)
