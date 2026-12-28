"""The Merlin's cowls and spinner: sections, and where each piece lies on their own picture kerbach_merlin_cowl.png. Used by merlin.py (model) and merlin_sheet.py (paint).
x = metres in the part's own measure: spinner tip TIP, back edge of the spinner BACK, flat end L. Lengths and sections follow the Mk VIII drawings: 2.73 m from tip to firewall.
The skin is painted true to scale: along the engine, and round it from the crown down. Left and right share one half."""
from v12kit import *
L, TIP, X0, RS, TAIL = 2.95, .22, .88, .325, 4.70
BACK = X0-.02                                           # the spinner ends here, the cowl starts at X0
ZE, RE, XF = -.12, .625, 2.18                           # centre and radius of the flat end, where the flare to it starts
FRONT = [.88, .90, .94, 1.00, 1.07, 1.134, 1.24, 1.38, 1.528, 1.72, 1.921, XF]
def ease(t): t = min(1, max(0, t)); return t*t*(3-2*t)
def lerp(a, b, t): return a+(b-a)*t
# The real cowl's cross-sections at 0, 10, 25.5, 41 and 60 inches behind the spinner, off the same drawings: metres from the point ZE below the propeller line,
# every 7.5 degrees from the crown (90) down one side to the belly (-90). The boxy upper corners hold the cylinder heads; the crease under them is the edge of the top panel.
SECTIONS = [(X0, [ZE*-math.sin(math.radians(90-7.5*i))+math.sqrt(RS*RS-(ZE*math.cos(math.radians(90-7.5*i)))**2) for i in range(25)]),
 (1.134, [.472, .476, .486, .501, .516, .526, .507, .456, .424, .394, .377, .367, .364, .361, .365, .374, .384, .399, .414, .421, .427, .430, .431, .431, .431]),
 (1.528, [.502, .504, .514, .525, .542, .552, .533, .472, .444, .428, .412, .406, .404, .408, .418, .431, .447, .472, .498, .524, .548, .567, .577, .581, .582]),
 (1.921, [.520, .525, .533, .546, .561, .565, .543, .483, .457, .441, .429, .425, .425, .429, .440, .453, .477, .505, .539, .575, .606, .624, .632, .636, .637]),
 (2.404, [.539, .541, .549, .559, .568, .565, .535, .486, .464, .450, .440, .436, .436, .441, .450, .467, .494, .526, .567, .613, .653, .679, .684, .679, .674])]
def rad(x):
    """The 25 distances at x, on a smooth curve through the measured sections."""
    x = min(SECTIONS[-1][0], max(X0, x)); i = max(k for k in range(4) if SECTIONS[k][0] <= x or k == 0); X = [s[0] for s in SECTIONS]; t = (x-X[i])/(X[i+1]-X[i]); R = []
    for j in range(25):
        v = [s[1][j] for s in SECTIONS]; g = [(b-a)/(q-p) for a, b, p, q in zip(v, v[1:], X, X[1:])]
        m = [g[0]*1.5]+[0 if a*b <= 0 else 2*a*b/(a+b) for a, b in zip(g, g[1:])]+[g[-1]]; h = X[i+1]-X[i]       # never past the measured values
        R.append((2*t**3-3*t*t+1)*v[i]+(t**3-2*t*t+t)*h*m[i]+(3*t*t-2*t**3)*v[i+1]+(t**3-t*t)*h*m[i+1])
    return R
def around(R): return [(R[abs((j-12+24) % 48-24)]*math.cos(math.radians(7.5*j)), ZE+R[abs((j-12+24) % 48-24)]*math.sin(math.radians(7.5*j))) for j in range(48)]
def ring(x): return around(rad(x))
def reach(x, up):
    """Half the cowl's width at a height."""
    P = ring(x)[12::-1]+ring(x)[:35:-1]
    for (a, u), (b, w) in zip(P, P[1:]):
        if w <= up <= u: return a+(b-a)*(u-up)/max(1e-9, u-w)
def inside(x, s, u): R = rad(x); a = abs(90-math.degrees(math.atan2(u-ZE, abs(s))))/7.5; i = min(23, int(a)); return math.hypot(s, u-ZE)/lerp(R[i], R[i+1], a-i)      # 1 = on the skin
def flare(x):
    t = max(0, (x-XF)/(L-XF)); t = .55*t**1.6+.45*ease(t); return around([lerp(r, RE, t) for r in rad(x)])
def tail(lift):
    """Section of a nacelle; lift = height of the tail tip: .30 keeps the top nearly straight and sweeps the belly up, -.06 is straight."""
    P = ring(XF); T_, B_ = P[12][1], -P[36][1]; W = max(p[0] for p in P); c, H = (T_-B_)/2, (T_+B_)/2
    def sec(x):
        t = max(0, (x-XF)/(TAIL-XF)); h = math.sqrt(max(0, 1-t**2.2))*(1-.10*t); z = lerp(c, lift, ease(t)*.35+.65*t**1.5); k = ease(1.5*t); Q = []
        for s, u in P: a = math.atan2((u-c)/H, s/W); Q.append((h*lerp(s, W*math.cos(a), k), z+h*lerp(u-c, H*math.sin(a), k)))
        return Q
    return sec
SPIN = [(TIP+x, r) for x, r in ((0, 0), (.005, .022), (.025, .055), (.07, .100), (.14, .148), (.22, .190), (.31, .226), (.40, .258), (.50, .290), (.59, .315), (.64, RS))]

# ---- the picture: rows run along the engine
SIZE_M, PX = 2048, 400                                  # pixels a metre
RECT = dict(cowl=(10, 10, 780, round((L-X0)*PX)), nacelle=(806, 10, 770, round((TAIL-X0)*PX)), spinner=(1590, 10, 440, round((BACK-TIP)*1.16*PX)), intake=(1590, 480, 200, 440), end=(10, 940, 560, 560))
SWATCH_M = 'iron black dark steel paint'.split()
RECT.update({n: (1590+(i % 3)*150, 960+i//3*150, 120, 120) for i, n in enumerate(SWATCH_M)})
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
    def wrap(w, name, X, sec):
        for x0, x1 in zip(X, X[1:]):
            A, B = sec(x0), sec(x1); a, b = down(A), down(B); P = lambda x, d: uv(name, d*PX, (x-X0)*PX)
            for j in range(48): k = (j+1) % 48; w.quad([pt(w, x0, *A[j]), pt(w, x1, *B[j]), pt(w, x1, *B[k]), pt(w, x0, *A[k])], [P(x0, a[j]), P(x1, b[j]), P(x1, b[k]), P(x0, a[k])])
    def spinner(w):
        d = [0]
        for a, b in zip(SPIN, SPIN[1:]): d.append(d[-1]+math.dist(a, b))
        for ((x0, r0), a), ((x1, r1), b) in zip(zip(SPIN, d), zip(SPIN[1:], d[1:])):
            for j in range(40):                          # the picture covers half the way round and is mirrored
                f = lambda i: 440*(1-abs(1-(i/20) % 2)); q = [(w.p(x0, r0, 9*j), uv('spinner', f(j), a*PX)), (w.p(x1, r1, 9*j), uv('spinner', f(j), b*PX)), (w.p(x1, r1, 9*j+9), uv('spinner', f(j+1), b*PX)), (w.p(x0, r0, 9*j+9), uv('spinner', f(j+1), a*PX))]
                r0 < 1e-6 and q.pop(3); w.quad([p for p, _ in q], [t for _, t in q])
def plain(name): a, b = Skin.sw(name, .2, .2), Skin.sw(name, .8, .8); return a[0], b[0], b[1], a[1]
def patch(name): x, y, w, h = RECT[name]; return x/SIZE_M, (x+w)/SIZE_M, 1-y/SIZE_M, 1-(y+h)/SIZE_M
