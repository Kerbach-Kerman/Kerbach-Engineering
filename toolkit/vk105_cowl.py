"""The VK-105's cowls and spinner: sections, and where each piece lies on their own picture kerbach_vk105_cowl.png. Used by vk105.py (model) and vk105_cowl_sheet.py (paint). Made like merlin_cowl.py.
x = metres behind the spinner's tip: back edge of the spinner BACK, flat end L. Lengths and sections follow V. Kondratyev's Yak-9 drawings (1:50, 120 points a metre, so good to about a centimetre).
The skin is painted true to scale: along the engine, and round it from the crown down. Left and right share one half."""
from v12kit import *
L, X0, BACK, RS, TAIL = 2.50, .54, .515, .303, 4.25
TIP = 0
ZE, RE, XF = -.125, .625, 2.12                          # centre and radius of the flat end, where the flare to it starts
FRONT = [.54, .56, .60, .66, .75, .85, .953, 1.10, 1.30, 1.517, 1.76, 1.94, XF]
def ease(t): t = min(1, max(0, t)); return t*t*(3-2*t)
def lerp(a, b, t): return a+(b-a)*t
# The real cowl's cross-sections: metres from the point ZE below the propeller line, every 7.5 degrees from the crown (90) down one side to the belly (-90).
# The last is the firewall's, where the cockpit starts. Under the nose they leave out the oil cooler; the machine gun's groove is smoothed over.
SECTIONS = [(X0, [ZE*-math.sin(math.radians(90-7.5*i))+math.sqrt(RS*RS-(ZE*math.cos(math.radians(90-7.5*i)))**2) for i in range(25)]),
 (.750, [.463, .465, .469, .480, .483, .477, .455, .428, .396, .370, .348, .335, .325, .315, .309, .306, .302, .300, .300, .300, .300, .301, .303, .306, .309]),
 (.953, [.503, .505, .510, .515, .517, .508, .486, .459, .433, .414, .399, .386, .378, .374, .371, .373, .378, .385, .392, .398, .402, .404, .404, .402, .400]),
 (1.517, [.542, .545, .550, .558, .560, .550, .532, .506, .475, .453, .437, .428, .424, .423, .429, .438, .453, .469, .486, .508, .525, .533, .530, .518, .512]),
 (1.760, [.555, .558, .563, .570, .570, .559, .540, .514, .483, .459, .442, .432, .428, .427, .435, .444, .460, .479, .500, .522, .543, .557, .563, .564, .564]),
 (L, [.589, .593, .602, .604, .598, .586, .564, .537, .506, .478, .457, .446, .442, .443, .452, .464, .484, .510, .540, .564, .583, .596, .603, .603, .602])]
def rad(x):
    """The 25 distances at x, on a smooth curve through the measured sections."""
    x = min(SECTIONS[-1][0], max(X0, x)); i = max(k for k in range(len(SECTIONS)-1) if SECTIONS[k][0] <= x or k == 0); X = [s[0] for s in SECTIONS]; t = (x-X[i])/(X[i+1]-X[i]); R = []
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
def crown(sec, x, s):
    """Height of the skin's upper side at a distance s from the middle."""
    P = sorted(sec(x)[:25])
    for (a, u), (b, w) in zip(P, P[1:]):
        if a <= s <= b: return u+(w-u)*(s-a)/max(1e-9, b-a)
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
BORE = .040                                             # the spinner is hollow: a cannon's muzzle can sit just behind the hole
SPIN = [(.004, BORE+.005), (0, BORE+.010), (.006, .060), (.04, .092), (.10, .138), (.17, .182), (.24, .219), (.31, .252), (.38, .279), (.45, .297), (BACK, RS)]

# ---- the picture: rows run along the engine
SIZE_M, PX = 2048, 400                                  # pixels a metre
RECT = dict(cowl=(10, 10, 780, round((L-X0)*PX)), nacelle=(806, 10, 770, round((TAIL-X0)*PX)), spinner=(1590, 10, 440, round(.60*PX)), cooler=(1590, 270, 300, 330), matrix=(1590, 620, 300, 120), end=(10, 940, 560, 560))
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
