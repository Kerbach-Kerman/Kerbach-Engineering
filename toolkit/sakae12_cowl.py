"""The Sakae 12's cowls and spinner as on the A6M2 Zero: sections, and where each piece lies on their own picture kerbach_sakae12_cowl.png. Used by sakae12.py (model) and sakae12_cowl_sheet.py (paint). Made like vk105_cowl.py, for a radial engine: a nose ring, flaps, and the fixed panels behind them that run into the cockpit.
x = metres behind the front of the model. The drawing (A6M2 Model 21 three-view, 97.8 points a metre, good to about a centimetre) counts from the spinner's tip, which is TIP further back: D() turns its distances into x. Heights are from the propeller line."""
from v12kit import *
L, TIP, TAIL = 2.00, .082, 3.65
def D(d): return d+TIP
X0, FLAP, FEND, REAR0, XF, BACK, RS = D(.575), D(1.289), D(1.499), D(1.46), D(1.68), D(.555), .236
RE = .600                                               # radius of the flat end, on the propeller line
# half width, top, bottom, squareness above and below per station of the drawing; the widest place is .03 above the propeller line. Under the nose without the intake. The bottom is a centimetre lower than drawn, so that the cylinders fit.
NOSE = [(.575, .408, .408, .412, 2, 2), (.580, .432, .436, .438, 2, 2), (.593, .468, .473, .472, 2, 2), (.615, .500, .500, .494, 2, 2), (.645, .525, .527, .510, 2, 2), (.690, .550, .555, .522, 2, 2), (.737, .564, .572, .529, 2, 2), (.850, .574, .585, .540, 2.02, 2.02),
        (.950, .576, .593, .545, 2.04, 2.04), (1.10, .574, .603, .548, 2.06, 2.06), (1.289, .565, .615, .550, 2.1, 2.1), (1.499, .558, .634, .552, 2.15, 2.15)]
BODY = [(1.46, .542, .606, .540, 2.15, 2.15), (1.53, .546, .622, .549, 2.2, 2.2), (1.70, .547, .640, .558, 2.25, 2.22), (1.918, .547, .652, .565, 2.3, 2.25)]      # the last is the cockpit's front section (a6m2_shape.py)
GROOVE = 70                                             # where the machine guns' grooves lie, degrees up from the side
HALF = [90, 82.5, 76, 73.6, 72.4, 70, 67.6, 66.4, 63, 57]+[52.5-7.5*i for i in range(20)]      # directions from the crown down one side to the belly
def lerp(a, b, t): return a+(b-a)*t
def ease(t): t = min(1, max(0, t)); return t*t*(3-2*t)
def size(table, x):
    d = min(table[-1][0], max(table[0][0], x-TIP)); i = next(k for k in range(len(table)-1) if d <= table[k+1][0]+1e-9); a, b = table[i:i+2]; t = (d-a[0])/(b[0]-a[0]); return [lerp(p, q, t) for p, q in zip(a[1:], b[1:])]
def reach(table, x, a):
    """Distance from the propeller line to the skin in the direction a, without the grooves."""
    w, t, b, hi, lo = size(table, x); c, s = math.cos(math.radians(a)), math.sin(math.radians(a)); z = .03*ease((x-X0)/.10); r0, r1 = 0, 1.2
    for _ in range(30): r = (r0+r1)/2; u = r*s-z; f = (abs(r*c)/w)**(hi if u > 0 else lo)+(abs(u)/((t-z) if u > 0 else (b+z)))**(hi if u > 0 else lo); r0, r1 = (r, r1) if f < 1 else (r0, r)
    return r0
def groove(x, a, table):
    d = x-TIP; k = max(0, 1-(abs(a-GROOVE)/3.6)**4)
    if k < .01: return 0
    return k*(.042*ease((d-.67)/.09) if table is NOSE else .042*(1-ease((d-1.60)/.05)))
def full(R): return [(r*math.cos(math.radians(a)), r*math.sin(math.radians(a))) for r, a in zip(R, HALF)]+[(-r*math.cos(math.radians(a)), r*math.sin(math.radians(a))) for r, a in list(zip(R, HALF))[-2:0:-1]]      # crown, right side, belly, left side
def nose(x): return full([reach(NOSE, x, a)-groove(x, a, NOSE) for a in HALF])
def body(x): return full([reach(BODY, x, a)-groove(x, a, BODY) for a in HALF])
def flare(x): t = ease((x-XF)/(L-XF)); return full([lerp(reach(BODY, x, a)-groove(x, a, BODY), RE, t) for a in HALF])
def tail(lift):
    """Section of a nacelle; lift = height of the tail tip: .27 keeps the top nearly straight and sweeps the belly up, 0 is straight."""
    P = body(XF); W = max(p[0] for p in P); T_, B_ = P[0][1], -P[len(HALF)-1][1]; c, H = (T_-B_)/2, (T_+B_)/2
    def sec(x):
        t = max(0, (x-XF)/(TAIL-XF)); h = math.sqrt(max(0, 1-t**2.2))*(1-.10*t); z = lerp(c, lift, ease(t)*.35+.65*t**1.5); k = ease(1.5*t); Q = []
        for s, u in P: a = math.atan2((u-c)/H, s/W); Q.append((h*lerp(s, W*math.cos(a), k), z+h*lerp(u-c, H*math.sin(a), k)))
        return Q
    return sec
SPIN = [(TIP+d, r) for d, r in ((0, 0), (.004, .030), (.018, .062), (.045, .097), (.09, .133), (.16, .171), (.24, .200), (.34, .222), (.45, .233), (.555, RS))]
FLAPS = [66.4, 33, 6, -23, -44]                         # edges of the four flaps a side
LATCH = [(.60, .055), (.80, .085), (1.025, .085), (1.22, .085)]      # fasteners along the joint of the two halves: place and half height; .14 above the propeller line on the left side of the aircraft, below it on the right

# ---- the picture: rows run along the engine
SIZE_M, PX = 2048, 400                                  # pixels a metre
RECT = dict(cowl=(10, 10, 780, round((L-X0)*PX)), nacelle=(806, 10, 770, round((TAIL-X0)*PX)), spinner=(1590, 10, 440, round(.68*PX)), chin=(1590, 300, 300, 330), matrix=(1590, 650, 300, 120), end=(10, 940, 560, 560))
SWATCH_M = 'iron black dark steel paint'.split()
RECT.update({n: (1590+(i % 3)*150, 960+i//3*150, 120, 120) for i, n in enumerate(SWATCH_M)})
def uv(name, px, py): x, y, w, h = RECT[name]; return (x+min(w, max(0, px)))/SIZE_M, 1-(y+min(h, max(0, py)))/SIZE_M
N, HN = 2*len(HALF)-2, len(HALF)
def down(P):
    """Distance from the crown round to each point of a section, metres."""
    d = [0]*N
    for i in range(1, HN): d[i] = d[i-1]+(math.dist(P[2], P[8])*(HALF[i-1]-HALF[i])/(HALF[2]-HALF[8]) if 2 < i <= 8 else math.dist(P[i], P[i-1]))      # straight across the groove, so that paint beside it doesn't shift
    for i in range(HN, N): d[i] = d[N-i]
    return d
def place(sec, x, up):
    """How far down from the crown a height lies on the section at x."""
    P = sec(x); d = down(P)
    for i in range(HN-1):
        if P[i+1][1] <= up <= P[i][1]: return d[i]+(d[i+1]-d[i])*(P[i][1]-up)/max(1e-9, P[i][1]-P[i+1][1])
    return 0 if up > 0 else d[HN-1]

class Skin(Mesh):                                        # like Mesh, but its plain colours come from the cowls' picture
    @staticmethod
    def sw(n, u, t): return uv(n, 120*min(1, max(0, u)), 120*min(1, max(0, t)))
    def wrap(w, name, X, sec, only=None, lift=(0, 0), back=False):
        """Skin through the sections at X. only = the directions to cover, as (from, to) on one side; lift moves the first and last section outwards; back = the inside in plain dark."""
        for n, (x0, x1) in enumerate(zip(X, X[1:])):
            g = [lerp(*lift, m/(len(X)-1)) for m in (n, n+1)]; A, B = sec(x0), sec(x1); a, b = down(A), down(B); P = lambda x, d: uv(name, d*PX, (x-X0)*PX)
            A, B = ([(s*(1+q/max(.1, math.hypot(s, u))), u*(1+q/max(.1, math.hypot(s, u)))) for s, u in S] for S, q in ((A, g[0]), (B, g[1])))
            for j in range(N):
                k = (j+1) % N; h = [HALF[q] if q < HN else HALF[N-q] for q in (j, k)]
                if only and not (min(only) <= min(h) and max(h) <= max(only)): continue
                q = [pt(w, x0, *A[j]), pt(w, x0, *A[k]), pt(w, x1, *B[k]), pt(w, x1, *B[j])]; t = [P(x0, a[j]), P(x0, a[k]), P(x1, b[k]), P(x1, b[j])]
                if back: w.quad(q[::-1], [w.sw('dark', *z) for z in ((.2, .2), (.8, .2), (.8, .8), (.2, .8))])
                else: w.quad(q, t)
    def spinner(w):
        d = [0]
        for a, b in zip(SPIN, SPIN[1:]): d.append(d[-1]+math.dist(a, b))
        for ((x0, r0), a), ((x1, r1), b) in zip(zip(SPIN, d), zip(SPIN[1:], d[1:])):
            for j in range(36):                          # the picture covers half the way round and is mirrored
                f = lambda i: 440*(1-abs(1-(i/18) % 2)); q = [(w.p(x0, r0, 10*j), uv('spinner', f(j), a*PX)), (w.p(x1, r1, 10*j), uv('spinner', f(j), b*PX)), (w.p(x1, r1, 10*j+10), uv('spinner', f(j+1), b*PX)), (w.p(x0, r0, 10*j+10), uv('spinner', f(j+1), a*PX))]
                r0 < 1e-6 and q.pop(3); w.quad([p for p, _ in q], [t for _, t in q])
def patch(name): x, y, w, h = RECT[name]; return x/SIZE_M, (x+w)/SIZE_M, 1-y/SIZE_M, 1-(y+h)/SIZE_M
