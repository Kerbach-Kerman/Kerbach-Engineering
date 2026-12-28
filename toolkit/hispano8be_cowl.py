"""The Hispano-Suiza 8Be's SPAD S.XIII cowls: sections, and where each piece lies on their own picture kerbach_hispano8_cowl.png. Used by hispano8be.py (model) and hispano8be_cowl_sheet.py (paint). Made like vk105_cowl.py.
x = metres behind the front of the propeller hub, flat end L. Measured off the three-view with sections on drawingdatabase.com (333 points a metre, propeller 2.50 m): section AA is the one at .408, the
last one is the spad13 cockpit's front section (change both together). Between them the widths are the top view's, the heights the side view's and the shoulders the front view's.
The skin is painted true to scale: along the engine, and round it from the crown down. Left and right share one half."""
from v12kit import *
L, X0, XF, TAIL = 1.55, .192, 1.25, 3.00                # flat end, front edge of the nose ring, where the flare to the round end starts, tip of the nacelles
ZE, RE, RO = -.13, .469, .324                           # centre and radius of the round flat end; radius of the opening, which is centred on the propeller line
FRONT = [X0, .196, .206, .222, .245, .274, .312, .355, .408, .47, .53, .60, .70, .80, .95, 1.10, XF]
def ease(t): t = min(1, max(0, t)); return t*t*(3-2*t)
def lerp(a, b, t): return a+(b-a)*t
# half sections (side, up) from the crown down to the belly
HALF = [(.408, ((0, .418), (.06, .417), (.115, .407), (.145, .372), (.175, .352), (.215, .355), (.27, .328), (.33, .270), (.385, .180), (.415, .080), (.423, 0), (.417, -.110), (.395, -.225), (.362, -.325), (.336, -.372), (.25, -.443), (.13, -.490), (0, -.505))),
 (.60, ((0, .440), (.07, .439), (.13, .430), (.165, .405), (.195, .392), (.24, .388), (.30, .355), (.36, .297), (.420, .205), (.442, .100), (.447, 0), (.441, -.120), (.424, -.240), (.398, -.340), (.373, -.398), (.28, -.480), (.14, -.535), (0, -.552))),
 (.80, ((0, .462), (.09, .461), (.17, .455), (.21, .449), (.24, .440), (.28, .420), (.33, .383), (.385, .322), (.430, .225), (.453, .110), (.459, 0), (.456, -.120), (.443, -.240), (.422, -.345), (.402, -.412), (.31, -.500), (.16, -.561), (0, -.579))),
 (1.55, ((0, .470), (.10, .469), (.19, .461), (.24, .452), (.28, .438), (.33, .414), (.38, .380), (.420, .338), (.453, .272), (.475, .160), (.485, 0), (.482, -.120), (.471, -.240), (.454, -.350), (.437, -.424), (.34, -.514), (.18, -.572), (0, -.590)))]
def cast(P, a):
    """Distance from the point ZE to a half section, along a direction a degrees above the horizontal."""
    c, s = math.cos(math.radians(a)), math.sin(math.radians(a)); best = None
    for (p, q), (u, v) in zip(P, P[1:]):
        q0, v0 = q-ZE, v-ZE; dx, dy = u-p, v0-q0; det = dx*s-dy*c
        if abs(det) < 1e-12: continue
        t = (dx*q0-dy*p)/det; k = (c*q0-s*p)/det
        if t > 0 and -1e-6 <= k <= 1+1e-6: best = t if best is None else max(best, t)
    return best
def circle(r, n=60, z=0): return [(r*math.sin(math.pi*i/n), z+r*math.cos(math.pi*i/n)) for i in range(n+1)]
def egg_(w, t, b, n=60): return [(w*math.sin(math.pi*i/n), (t if i <= n/2 else b)*math.cos(math.pi*i/n)) for i in range(n+1)]
SECTIONS = [(x, [cast(P, 90-7.5*i) for i in range(25)]) for x, P in [(X0, circle(.345)), (.215, egg_(.357, .358, .374)), (.274, egg_(.378, .384, .415))]+HALF]
def rad(x):
    """The 25 distances at x, on a smooth curve through the measured sections."""
    x = min(SECTIONS[-1][0], max(X0, x)); i = max(k for k in range(len(SECTIONS)-1) if SECTIONS[k][0] <= x or k == 0); X = [s[0] for s in SECTIONS]; t = (x-X[i])/(X[i+1]-X[i]); R = []
    for j in range(25):
        v = [s[1][j] for s in SECTIONS]; g = [(b-a)/(q-p) for a, b, p, q in zip(v, v[1:], X, X[1:])]
        m = [g[0]*1.3]+[0 if a*b <= 0 else 2*a*b/(a+b) for a, b in zip(g, g[1:])]+[g[-1]]; h = X[i+1]-X[i]       # never past the measured values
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
def flare(x): t = ease((x-XF)/(L-XF)); return around([lerp(r, RE, t) for r in rad(x)])
def tail(lift):
    """Section of a nacelle; lift = height of the tail tip: .22 keeps the top nearly straight and sweeps the belly up, -.10 is straight."""
    P = ring(XF); T_, B_ = P[12][1], -P[36][1]; W = max(p[0] for p in P); c, H = (T_-B_)/2, (T_+B_)/2
    def sec(x):
        t = max(0, (x-XF)/(TAIL-XF)); h = math.sqrt(max(0, 1-t**2.2))*(1-.10*t); z = lerp(c, lift, ease(t)*.35+.65*t**1.5); k = ease(1.5*t); Q = []
        for s, u in P: a = math.atan2((u-c)/H, s/W); Q.append((h*lerp(s, W*math.cos(a), k), z+h*lerp(u-c, H*math.sin(a), k)))
        return Q
    return sec
# the bulge over each cam cover: (x, side, up, half width, height) of its middle line; it lies on the shoulder
BUMP = [(.585, .335, .318, .006, .004), (.60, .335, .322, .030, .018), (.63, .336, .326, .046, .030), (.68, .338, .331, .055, .037), (.80, .342, .338, .058, .040), (1.00, .346, .343, .058, .040), (1.10, .348, .346, .052, .034), (1.17, .350, .349, .038, .022), (1.215, .351, .351, .010, .004)]

# ---- the picture: rows run along the engine
SIZE_M, PX = 2048, 420                                  # pixels a metre
RECT = dict(cowl=(10, 10, 800, round((L-X0)*PX)), nacelle=(830, 10, 800, round((TAIL-X0)*PX)), bump=(1650, 10, round(.64*PX), 90), end=(10, 620, 560, 560))
SWATCH_M = 'iron black dark steel paint'.split()
RECT.update({n: (1650+(i % 2)*150, 330+i//2*150, 120, 120) for i, n in enumerate(SWATCH_M)})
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
    def wrap(w, name, X, sec, true=None):                # true = the section the paint is laid out for, if not the one built
        for x0, x1 in zip(X, X[1:]):
            A, B = sec(x0), sec(x1); a, b = down(true(x0) if true else A), down(true(x1) if true else B); P = lambda x, d: uv(name, d*PX, (x-X0)*PX)
            for j in range(48): k = (j+1) % 48; w.quad([pt(w, x0, *A[j]), pt(w, x1, *B[j]), pt(w, x1, *B[k]), pt(w, x0, *A[k])], [P(x0, a[j]), P(x1, b[j]), P(x1, b[k]), P(x0, a[k])])
def patch(name): x, y, w, h = RECT[name]; return x/SIZE_M, (x+w)/SIZE_M, 1-y/SIZE_M, 1-(y+h)/SIZE_M
