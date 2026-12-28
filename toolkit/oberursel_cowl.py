"""The Oberursel's cowls on the Fokker Dr.I: shapes, and where each piece lies on their own picture kerbach_oberursel_cowl.png. Used by oberursel.py (model) and oberursel_cowl_sheet.py (paint).
x = metres behind the front of our model, L = the flat end. Measured off the three-view on airwar.ru (fokdr1-1.gif, 156.5 points a metre) and Flight's 1918 drawing of a captured machine; the cowl's 3 ft 6 in are printed on the British general arrangement.
The real firewall is XE. The crankshaft and the carburettor reach through it, so the part goes on for the first 0.33 m of the fuselage, up to the front of the middle wing.
The skin is painted true to scale. Left and right share one half."""
from v12kit import *
L, X0, XE, TAIL = 1.02, .305, .690, 2.50                # flat end, front of the cowl, firewall, tip of the nacelles
RB = .530                                               # radius of the cowl
CUT = .340                                              # the cowl is cut off this far below the propeller line at the firewall; the belly starts there
def lerp(a, b, t): return a+(b-a)*t
def table(T, x):
    for a, b in zip(T, T[1:]):
        if x <= b[0]: return lerp(a[1], b[1], max(0, (x-a[0])/(b[0]-a[0])))
    return T[-1][1]
# profile of the front: (radius, x); then the height at which its lower edge ends, by radius on the face and by x behind it
PROF = [(.108, 0), (.150, .001), (.205, .002), (.255, .004), (.300, .006), (.345, .010), (.385, .013), (.425, .028), (.460, .047), (.490, .073), (.510, .101), (.523, .140), (RB, .200), (RB, .300), (RB, XE-X0)]
EDGE = [(0, -.075), (.013, -.080), (.028, -.105), (.047, -.140), (.073, -.170), (.101, -.195), (.140, -.227), (.200, -.262), (.300, -.313), (XE-X0, -CUT)]
FACE = [(r, X0+x, math.degrees(math.asin(table(EDGE, x)/r))) for r, x in PROF]
SPLIT = 8                                               # rows of FACE in front of this one are painted as seen from the front
ANG = [90, 86, 77.9, 69.3, 60.7, 53, 47.3, 38, 29, 16.4, 8, 0, -9.6, -23.3, -36, math.degrees(math.asin(-CUT/RB)), -46.8, -55, -65, -77, -90]      # one half of a section, crown to belly, with a point in every corner of the cockpit's
RING = ANG+[180-a for a in ANG[-2:0:-1]]                # right round, by way of the belly
def stub(x):
    """Skin between the firewall and the flat end: round above, with a flat belly that comes down to the round end."""
    low = lerp(CUT, RB+.001, max(0, min(1, (x-XE)/(L-XE)))**1.4); P = []
    for a in RING: c, s = math.cos(math.radians(a)), math.sin(math.radians(a)); r = min(RB, low/-s) if s < -.01 else RB; P.append((r*c, r*s))
    return P
def tail(lift):
    """Section of a nacelle; lift = height of the tail tip: .25 keeps the top straight and sweeps the belly up, 0 is straight."""
    def sec(x): t = max(0, (x-L)/(TAIL-L)); h = RB*math.sqrt(max(0, 1-t**2.3))*(1-.12*t); return [(h*math.cos(math.radians(a)), lift*t**1.6+h*math.sin(math.radians(a))) for a in RING]
    return sec

# ---- the picture: rows run along the engine
SIZE_M, PX = 2048, 560                                  # pixels a metre
RECT = dict(cowl=(10, 10, 940, 420), nacelle=(970, 10, 940, round((TAIL-XE)*PX)), face=(10, 460, 300, 440), end=(340, 460, 600, 600))
START = dict(cowl=X0, nacelle=XE)
SWATCH_M = 'iron black dark steel paint'.split()
RECT.update({n: (10+(i % 4)*150, 1100+i//4*150, 120, 120) for i, n in enumerate(SWATCH_M)})
def uv(name, px, py): x, y, w, h = RECT[name]; return (x+min(w, max(0, px)))/SIZE_M, 1-(y+min(h, max(0, py)))/SIZE_M
def on(x, a): return uv('cowl', RB*math.radians(abs((a-90+180) % 360-180))*PX, (x-X0)*PX)      # a place on the cowl by its angle: 0 right, 90 crown
def onface(r, a): return uv('face', abs(r*math.cos(math.radians(a)))*PX, (.5-r*math.sin(math.radians(a)))*PX)
def patch(name): x, y, w, h = RECT[name]; return x/SIZE_M, (x+w)/SIZE_M, 1-y/SIZE_M, 1-(y+h)/SIZE_M
class Skin(Mesh):                                        # like Mesh, but its plain colours come from the cowls' picture
    @staticmethod
    def sw(n, u, t): return uv(n, 120*min(1, max(0, u)), 120*min(1, max(0, t)))
    def wrap(w, name, X, sec):
        n = len(RING); h = len(ANG)
        def down(P):
            d = [0]
            for a, b in zip(P[:h], P[1:h]): d.append(d[-1]+math.dist(a, b))
            return d+d[-2:0:-1]
        for x0, x1 in zip(X, X[1:]):
            A, B = sec(x0), sec(x1); a, b = down(A), down(B); P = lambda x, d: uv(name, d*PX, (x-START[name])*PX)
            for j in range(n): k = (j+1) % n; w.quad([pt(w, x0, *A[k]), pt(w, x1, *B[k]), pt(w, x1, *B[j]), pt(w, x0, *A[j])], [P(x0, a[k]), P(x1, b[k]), P(x1, b[j]), P(x0, a[j])])
