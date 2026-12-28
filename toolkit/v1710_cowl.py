"""The P-40E cowls and spinner of the Allison V-1710: sections, and where each piece lies on their own picture kerbach_v1710_cowl.png. Used by v1710.py (model) and v1710_sheet.py (paint).
x = metres in the part's own measure: spinner tip TIP, back edge of the spinner BACK, flat end (the firewall) L. Lengths follow Jumpei Temma's P-40E side view, sections his P-40N sheet,
which has the same Allison nose: 3.007 m (118 3/8 in, the factory's figure) from tip to firewall. The skin is painted true to scale, left and right share one half."""
from v12kit import *
L, TIP, X0, RS, TAIL = 3.05, .043, .845, .383, 4.85
BACK = X0-.015                                          # the spinner ends here, the cowl starts at X0
ZE, RE, XF = -.20, .625, 2.25                           # centre and radius of the flat end, where the flare to it starts
XC, XH, XE = .994, 2.386, 2.705                         # the chin: mouth, hinge of the cooling flaps, their end
SIDE, FLAP = 12, 19                                     # corners of a half section: the chin hangs below SIDE, its flaps below FLAP
FRONT = [.845, .90, .994, 1.04, 1.16, 1.297, 1.48, 1.679, 1.88, 2.08, XF]
def ease(t): t = min(1, max(0, t)); return t*t*(3-2*t)
def lerp(a, b, t): return a+(b-a)*t
def circle(r): return [ZE*-math.sin(math.radians(90-7.5*i))+math.sqrt(r*r-(ZE*math.cos(math.radians(90-7.5*i)))**2) for i in range(25)]      # a circle round the propeller line, seen from ZE
# The real cowl's cross-sections, without the scoop on top: metres from the point ZE below the propeller line, every 7.5 degrees from the crown (90) down one side to the belly (-90).
SECTIONS = [(X0, circle(.386)), (1.04, [.614, .613, .612, .603, .588, .567, .542, .513, .489, .457, .423, .398, .376, .352, .334, .334, .350, .382, .432, .492, .539, .580, .610, .626, .628]),
 (1.297, [.657, .650, .642, .631, .615, .594, .571, .546, .517, .490, .458, .440, .426, .419, .423, .441, .465, .503, .560, .611, .655, .695, .728, .748, .757]),
 (1.679, [.681, .680, .673, .660, .648, .625, .607, .581, .552, .526, .505, .486, .482, .480, .490, .509, .540, .577, .628, .677, .725, .763, .798, .822, .833]),
 (2.382, [.684, .681, .674, .661, .649, .630, .606, .582, .553, .527, .507, .494, .487, .490, .497, .517, .547, .581, .626, .672, .713, .752, .787, .810, .821]),
 (L, [.688, .682, .677, .667, .651, .631, .607, .584, .558, .530, .508, .493, .487, .489, .496, .512, .536, .566, .603, .644, .683, .712, .724, .723, .720])]      # the firewall: the front of the P-40E cockpit
def real(x):
    """The 25 distances at x, on a smooth curve through the measured sections: the whole outline, chin included."""
    x = min(L, max(X0, x)); n = len(SECTIONS); i = max(k for k in range(n-1) if SECTIONS[k][0] <= x+1e-9); X = [s[0] for s in SECTIONS]; t = (x-X[i])/(X[i+1]-X[i]); R = []
    for j in range(25):
        v = [s[1][j] for s in SECTIONS]; g = [(b-a)/(q-p) for a, b, p, q in zip(v, v[1:], X, X[1:])]
        m = [g[0]*1.5]+[0 if a*b <= 0 else 2*a*b/(a+b) for a, b in zip(g, g[1:])]+[g[-1]]; h = X[i+1]-X[i]       # never past the measured values
        R.append((2*t**3-3*t*t+1)*v[i]+(t**3-2*t*t+t)*h*m[i]+(3*t*t-2*t**3)*v[i+1]+(t**3-t*t)*h*m[i+1])
    return R
def rad(x):
    """The cowl's own skin: the real outline above, and below it what lies behind the chin: the round nose over the mouth, then the belly that shows behind the flaps."""
    R = real(x); nose = circle(.386+.034*ease((x-X0)/.2)+.075*ease((x-1.04)/.24)); F = SECTIONS[-1][1]
    for j in range(SIDE+1, 25):
        belly = lerp(R[j], F[j], ease((x-2.3)/.5)) if j < FLAP else F[j]*lerp(.93, 1, ease((x-XE)/(L-XE))); t = ease((x-1.30)/.25); R[j] = lerp(min(R[j], nose[j]) if x > X0 else R[j], min(belly, R[j]-.012*(x < XH)), t)
    return R
CHIN0 = [(1-.045*ease((j-SIDE)/3))*r for j, r in enumerate(SECTIONS[1][1])]      # the mouth's edge is a little smaller than the chin 5 cm further back
def chinrad(x):
    if x < 1.04: t = math.sqrt(max(0, 1-((1.04-x)/(1.04-XC))**2)); return [lerp(a, b, t) for a, b in zip(CHIN0, SECTIONS[1][1])]
    if x <= XH: return real(x)
    t = (x-XH)/(XE-XH); R = real(XH); return [r-.016*t*max(0, math.sin(math.radians(7.5*j-90))) for j, r in enumerate(R)]       # the flaps run on, closing very slightly
def around(R): return [(R[abs((j-12+24) % 48-24)]*math.cos(math.radians(7.5*j)), ZE+R[abs((j-12+24) % 48-24)]*math.sin(math.radians(7.5*j))) for j in range(48)]
def ring(x): return around(rad(x))
def whole(x): return around(chinrad(x) if XC <= x <= XH else rad(x))
def under(x, d=0, i0=SIDE):
    """The chin's outline at x from the left edge round the belly to the right one; d = how far inside the skin."""
    P = around([r-d for r in chinrad(x)]); return [P[(12-i) % 48] for i in range(i0, 49-i0)]
def reach(x, up):
    """Half the cowl's width at a height."""
    P = whole(x)[12::-1]+whole(x)[:35:-1]
    for (a, u), (b, w) in zip(P, P[1:]):
        if w <= up <= u: return a+(b-a)*(u-up)/max(1e-9, u-w)
def inside(x, s, u): R = [max(a, b) for a, b in zip(rad(x), chinrad(x) if XC < x < XE else rad(x))]; a = abs(90-math.degrees(math.atan2(u-ZE, abs(s))))/7.5; i = min(23, int(a)); return math.hypot(s, u-ZE)/lerp(R[i], R[i+1], a-i)      # 1 = on the skin
def flare(x):
    t = max(0, (x-XF)/(L-XF)); t = .55*t**1.6+.45*ease(t); return around([lerp(r, RE, t) for r in rad(x)])
XN = 2.42                                               # where a nacelle's tail starts
def tail(lift):
    """Section of a nacelle; lift = height of the tail tip: high keeps the top nearly straight and sweeps the belly up, low is straight."""
    P = ring(XN); T_, B_ = P[12][1], -P[36][1]; W = max(p[0] for p in P); c, H = (T_-B_)/2, (T_+B_)/2
    def sec(x):
        if x <= XN: return ring(x)
        t = (x-XN)/(TAIL-XN); h = math.sqrt(max(0, 1-t**2.2))*(1-.10*t); z = lerp(c, lift, ease(t)*.35+.65*t**1.5); k = ease(1.5*t); Q = []
        for s, u in P: a = math.atan2((u-c)/H, s/W); Q.append((h*lerp(s, W*math.cos(a), k), z+h*lerp(u-c, H*math.sin(a), k)))
        return Q
    return sec
SPIN = [(TIP+x*.802/.785, r) for x, r in ((0, 0), (.005, .020), (.03, .052), (.08, .092), (.16, .143), (.27, .200), (.39, .252), (.51, .300), (.62, .339), (.71, .364), (.7702, RS))]
SCOOP = [(.861, .143, .488), (.91, .148, .498), (1.13, .150, .518), (1.45, .152, .534), (1.72, .152, .5355), (2.05, .150, .526), (2.35, .144, .511), (2.55, .132, .499), (2.68, .108, .492), (2.76, .070, .488)]      # air scoop on top: x, half width, top; off the side and top views

# ---- the picture: rows run along the engine
SIZE_M, PX, PC = 2048, 400, 365                         # pixels a metre; PC = round the chin
RECT = dict(cowl=(10, 10, 800, round((L-X0)*PX)), nacelle=(830, 10, 800, round((TAIL-X0)*PX)), chin=(1650, 10, 388, round((XE-XC)*PX)), spinner=(10, 912, 440, round((BACK-TIP)*1.16*PX)), scoop=(470, 912, 160, 770), end=(10, 1310, 440, 440))
SWATCH_M = 'iron black dark steel paint'.split()
RECT.update({n: (660, 912+i*150, 120, 120) for i, n in enumerate(SWATCH_M)})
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
def along(x, i0=SIDE):
    """Distance from the chin's upper edge down to each of its corners."""
    P = under(x); d = [0]
    for a, b in zip(P[:25-SIDE], P[1:25-SIDE]): d.append(d[-1]+math.dist(a, b))
    d += d[-2::-1]; return d[i0-SIDE:len(d)-(i0-SIDE)]
def chinplace(x, up):
    P, d = under(x), along(x)
    for a, b, p, q in zip(P, P[1:25-SIDE], d, d[1:]):
        if b[1] <= up <= a[1]: return p+(q-p)*(a[1]-up)/max(1e-9, a[1]-b[1])
    return 0 if up > P[0][1] else d[24-SIDE]

class Skin(Mesh):                                        # like Mesh, but its plain colours come from the cowls' picture
    @staticmethod
    def sw(n, u, t): return uv(n, 120*min(1, max(0, u)), 120*min(1, max(0, t)))
    def wrap(w, name, X, sec):
        for x0, x1 in zip(X, X[1:]):
            A, B = sec(x0), sec(x1); a, b = down(A), down(B); P = lambda x, d: uv(name, d*PX, (x-X0)*PX)
            for j in range(48): k = (j+1) % 48; w.quad([pt(w, x0, *A[j]), pt(w, x1, *B[j]), pt(w, x1, *B[k]), pt(w, x0, *A[k])], [P(x0, a[j]), P(x1, b[j]), P(x1, b[k]), P(x0, a[k])])
    def strip(w, xa, A, xb, B, T, flip=False):
        """Quads between two open rows of points; T(i, 0 or 1) = place on the picture."""
        for i in range(len(A)-1):
            P = [pt(w, xa, *A[i]), pt(w, xa, *A[i+1]), pt(w, xb, *B[i+1]), pt(w, xb, *B[i])]; Q = [T(i, 0), T(i+1, 0), T(i+1, 1), T(i, 1)]
            w.quad(P[::-1] if flip else P, Q[::-1] if flip else Q)
    def spinner(w):
        d = [0]
        for a, b in zip(SPIN, SPIN[1:]): d.append(d[-1]+math.dist(a, b))
        for ((x0, r0), a), ((x1, r1), b) in zip(zip(SPIN, d), zip(SPIN[1:], d[1:])):
            for j in range(40):                          # the picture covers half the way round and is mirrored
                f = lambda i: 440*(1-abs(1-(i/20) % 2)); q = [(w.p(x0, r0, 9*j), uv('spinner', f(j), a*PX)), (w.p(x1, r1, 9*j), uv('spinner', f(j), b*PX)), (w.p(x1, r1, 9*j+9), uv('spinner', f(j+1), b*PX)), (w.p(x0, r0, 9*j+9), uv('spinner', f(j+1), a*PX))]
                r0 < 1e-6 and q.pop(3); w.quad([p for p, _ in q], [t for _, t in q])
def plain(name): a, b = Skin.sw(name, .2, .2), Skin.sw(name, .8, .8); return a[0], b[0], b[1], a[1]
def patch(name): x, y, w, h = RECT[name]; return x/SIZE_M, (x+w)/SIZE_M, 1-y/SIZE_M, 1-(y+h)/SIZE_M
