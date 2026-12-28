"""The DB 605's cowls and spinner: sections, how the cowl bends to the Bf 109 G's firewall, and where each piece lies on their own picture kerbach_db605_cowl.png. Used by db605.py (model) and db605_cowl_sheet.py (paint).
x = metres in the part's own measure: spinner tip TIP, back edge of the spinner BACK, flat end L. Sizes and sections off Jumpei Temma's Bf 109 G-6 sheets (cross-sections A to G): 2.566 m from tip to firewall.
The skin is painted true to scale: along the engine, and round it from the crown down. Left and right share one half."""
from propkit import *
L, TIP, X0, TAIL = 2.60, .034, .588, 4.35
BACK = .582                                             # the spinner ends here, the cowl starts at X0
RE, SIDES = .600, .55; XF = L-SIDES                     # radius of the flat end; the flare to it starts here, and so does the change when the cowl is matched (sides in db605.cfg)
FRONT = [.588, .61, .66, .74, .827, .92, 1.00, 1.08, 1.221, 1.36, 1.48, 1.615, 1.74, 1.86, 1.915, 1.935, XF]
BACK_X, TAIL_X = [XF, 2.13, 2.21, 2.30, 2.40, 2.50, L], [XF, 2.18, 2.34, 2.52, 2.72, 2.94, 3.17, 3.40, 3.62, 3.82, 3.99, 4.13, 4.24, 4.31, 4.34, 4.3499]
def ease(t): t = min(1, max(0, t)); return t*t*(3-2*t)
def lerp(a, b, t): return a+(b-a)*t
# The real cowl's sections A to G: metres from the propeller line at the angles HALF, from the crown (90) down one side to the belly (-90). The last one is the firewall, without the bumps over the guns.
HALF = [90, 82.5, 77.5, 72.5, 70, 67.5, 65, 62.5, 57.5, 52.5, 45, 37.5, 30, 22.5, 15, 7.5, 0, -7.5, -15, -22.5, -30, -37.5, -45, -48.75, -52.5, -60, -67.5, -75, -82.5, -90]
SECTIONS = [
 (.584, [.379, .379, .379, .379, .379, .379, .379, .379, .379, .379, .379, .379, .379, .379, .379, .379, .379, .379, .379, .379, .379, .379, .379, .379, .379, .379, .379, .379, .379, .379]),
 (.827, [.447, .451, .454, .454, .452, .45, .447, .445, .441, .435, .431, .426, .421, .417, .413, .41, .411, .414, .425, .436, .447, .454, .457, .459, .458, .453, .443, .435, .43, .427]),
 (1.221, [.508, .513, .517, .518, .517, .517, .511, .509, .497, .481, .457, .441, .426, .417, .412, .41, .411, .418, .429, .445, .464, .482, .496, .499, .502, .499, .488, .476, .467, .463]),
 (1.615, [.553, .558, .566, .569, .57, .567, .562, .555, .536, .512, .48, .452, .434, .421, .412, .41, .415, .42, .433, .453, .477, .504, .523, .528, .531, .524, .51, .496, .484, .484]),
 (1.883, [.585, .59, .598, .602, .599, .595, .587, .575, .549, .521, .484, .457, .436, .422, .414, .412, .415, .424, .437, .46, .488, .52, .542, .548, .55, .544, .528, .513, .5, .496]),
 (2.164, [.618, .623, .63, .634, .63, .622, .61, .595, .562, .53, .49, .459, .437, .423, .415, .412, .415, .424, .44, .459, .493, .529, .559, .565, .569, .56, .541, .523, .513, .508]),
 (2.6, [.667, .666, .66, .647, .637, .625, .609, .595, .562, .532, .494, .464, .443, .427, .418, .415, .419, .426, .442, .465, .499, .549, .627, .657, .617, .576, .545, .528, .517, .516])]
N = 2*(len(HALF)-1); BEL = N//2                          # points round a section: 0 is the crown, BEL the belly
def _slopes():
    X = [s[0] for s in SECTIONS]; M_ = []
    for j in range(len(HALF)):
        v = [s[1][j] for s in SECTIONS]; g = [(b-a)/(q-p) for a, b, p, q in zip(v, v[1:], X, X[1:])]; M_.append([g[0]]+[0 if a*b <= 0 else 2*a*b/(a+b) for a, b in zip(g, g[1:])]+[g[-1]])
    return M_
SLOPE = _slopes()
def rad(x):
    """Distances at the angles HALF, on a smooth curve through the measured sections."""
    x = min(L, max(SECTIONS[0][0], x)); i = max(k for k in range(len(SECTIONS)-1) if SECTIONS[k][0] <= x); (xa, A), (xb, B_) = SECTIONS[i:i+2]; h = xb-xa; t = (x-xa)/h
    return [(2*t**3-3*t*t+1)*a+(t**3-2*t*t+t)*h*m[i]+(3*t*t-2*t**3)*b+(t**3-t*t)*h*m[i+1] for a, b, m in zip(A, B_, SLOPE)]
TROUGH, TX = 67.5, (1.00, 1.935)                          # the grooves in front of the two heavy machine guns: angle, from and to
def groove(x, a):
    if not TX[0] < x < TX[1]-.001: return 0
    t = min(1, (x-TX[0])/.62); w = lerp(.018, .054, t); d = abs(math.radians(a-TROUGH))*.575; return lerp(.012, .072, t)*math.sqrt(max(0, 1-(d/w)**2))
def around(R): return [(s*R[k]*math.cos(math.radians(HALF[k])), R[k]*math.sin(math.radians(HALF[k]))) for j in range(N) for k, s in ((j, 1) if j <= BEL else (N-j, -1),)]
def ring(x): return around([r-groove(x, a) for r, a in zip(rad(x), HALF)])
def of(R, a):
    """A radius between the angles HALF; a in degrees, any side."""
    a = math.degrees(math.asin(max(-1, min(1, math.sin(math.radians(a)))))); k = next(i for i in range(len(HALF)-1) if HALF[i+1] <= a+1e-9); return lerp(R[k], R[k+1], (HALF[k]-a)/(HALF[k]-HALF[k+1]))
def real(x, a): return of(rad(x), a)
def reach(x, up):
    """Half the real cowl's width at a height."""
    lo, hi = -89., 60.
    for _ in range(30): m = (lo+hi)/2; lo, hi = (m, hi) if real(x, m)*math.sin(math.radians(m)) < up else (lo, m)
    return real(x, lo)*math.cos(math.radians(lo))
def inside(x, s, u): return math.hypot(s, u)/real(x, math.degrees(math.atan2(u, abs(s))))          # 1 = on the skin
def flare(x): t = max(0, (x-XF)/(L-XF)); t = .45*t**1.6+.55*ease(t); return around([lerp(r, RE, t) for r in rad(min(x, XF+.12*t))])
def fitted(x, a):
    """The skin after the button has matched it to the 109's firewall: the same sum as Shift() in plugin/shapes/CowlFit.cs."""
    if x <= XF: return real(x, a)
    t = (x-XF)/SIDES; f, to = real(XF, a), real(L, a); w = to-f; k = (f-real(XF-.1, a))/.1*SIDES; k = min(2*w, max(0, k)) if w >= 0 else max(2*w, min(0, k)); return f+k*(t**3-2*t*t+t)+w*(3*t*t-2*t**3)+.5*w*(t**3-t*t)
def tail(lift):
    """Section of a nacelle; lift = height of the tail tip."""
    P = around(rad(XF)); T_, B_ = P[0][1], -P[BEL][1]; W = max(p[0] for p in P); c, H = (T_-B_)/2, (T_+B_)/2
    def sec(x):
        t = max(0, (x-XF)/(TAIL-XF)); h = math.sqrt(max(0, 1-t**2.2))*(1-.10*t)*(1+.05*math.sin(math.pi*min(1, t/.5))**2); z = lerp(c, lift, ease(t)*.35+.65*t**1.5); k = ease(1.5*t); Q = []
        for s, u in P: a = math.atan2((u-c)/H, s/W); Q.append((h*lerp(s, W*math.cos(a), k), z+h*lerp(u-c, H*math.sin(a), k)))
        return Q
    return sec
def ray(P, a):
    """Distance from the propeller line to a section's outline in one direction (degrees)."""
    c, d = math.cos(math.radians(a)), math.sin(math.radians(a)); best = 0
    for (p, q), (r, s) in zip(P, P[1:]+P[:1]):
        e = c*(s-q)-d*(r-p)
        if abs(e) > 1e-12:
            t = (p*(s-q)-q*(r-p))/e; u = (p*d-q*c)/e
            if t > 0 and -1e-6 <= u <= 1+1e-6: best = max(best, t)
    return best
def laid(sec):
    """For things that lie on the skin: moves a point given on the real aircraft to where it must be on the unmatched cowl (sec = its section), so that matching brings it to its real place."""
    keep = {}
    def f(x, s, u):
        if x <= XF: return x, s, u
        P = keep.setdefault(round(x, 5), sec(x)); a = math.degrees(math.atan2(u, s)); r = math.hypot(s, u); k = (r+ray(P, a)-fitted(x, a))/r; return x, s*k, u*k
    return f
SPIN = [(TIP+x, r) for x, r in ((0, .056), (.008, .074), (.030, .112), (.07, .160), (.115, .199), (.172, .239), (.24, .278), (.31, .310), (.38, .337), (.45, .358), (.51, .371), (.546, .378))]
# The bumps over the breeches of the heavy machine guns, whose rear halves are on the cockpit (BULGE in cockpits.py): height above the skin at the firewall, every 5 degrees from 27.5 to 87.5
BUMP = [0, .029, .065, .082, .089, .090, .089, .082, .069, .050, .021, .002, 0]
def bump(t, s): i = min(11, int(t*12)); u = t*12-i; return 27.5+60*t, lerp(BUMP[i], BUMP[i+1], u)*max(0, 1-s**3.2)**.5
def bump_end(t): return max(0, 1-abs(2*t-1)**2.6)**.42

# ---- the picture: rows run along the engine
SIZE_M, PX = 2048, 400                                  # pixels a metre
RECT = dict(cowl=(10, 10, 780, round((L-X0)*PX)), nacelle=(806, 10, 770, round((TAIL-X0)*PX)), spinner=(1590, 10, 440, round((BACK-TIP)*1.27*PX)), end=(10, 940, 560, 560))
SWATCH_M = 'iron black dark steel paint'.split()
RECT.update({n: (1590+(i % 3)*150, 960+i//3*150, 120, 120) for i, n in enumerate(SWATCH_M)})
def uv(name, px, py): x, y, w, h = RECT[name]; return (x+min(w, max(0, px)))/SIZE_M, 1-(y+min(h, max(0, py)))/SIZE_M
def down(P):
    """Distance from the crown round to each point of a section, metres."""
    d = [0]*N
    for s in (1, -1):
        for k in range(1, BEL+1): a, b = P[(s*(k-1)) % N], P[(s*k) % N]; d[(s*k) % N] = max(d[(s*k) % N], d[(s*(k-1)) % N]+math.dist(a, b))
    return d
def place(sec, x, up, X=None):
    """How far down from the crown a height lies on the section at x. X = the mesh's own stations: the skin between two of them is straight, and so must the paint be."""
    X = X or [x, x]; i = max((k for k in range(len(X)-1) if X[k] <= x), default=0); t = min(1, max(0, (x-X[i])/max(1e-9, X[i+1]-X[i]))); A, B_ = keep(sec, X[i]), keep(sec, X[i+1])
    P = [lerp(p[1], q[1], t) for p, q in zip(A[0], B_[0])]; d = [lerp(p, q, t) for p, q in zip(A[1], B_[1])]
    for k in range(BEL):
        if P[k+1] <= up <= P[k]: return d[k]+(d[k+1]-d[k])*(P[k]-up)/max(1e-9, P[k]-P[k+1])
    return 0 if up > 0 else d[BEL]
KEPT = {}
def keep(sec, x):
    if (sec, x) not in KEPT: P = sec(x); KEPT[sec, x] = P, down(P)
    return KEPT[sec, x]
def pt(m, x, s, u): return V((s, u, m.L/2-x))

class Skin(Mesh):                                        # like Mesh, but its plain colours come from the cowls' picture
    @staticmethod
    def sw(n, u, t): return uv(n, 120*min(1, max(0, u)), 120*min(1, max(0, t)))
    def face(w, P, out, c='paint', T=None):
        """Flat face of plain colour; out = a direction it must look to."""
        n = V((0, 0, 0))
        for p, q in zip(P, P[1:]+P[:1]): n += p.cross(q)
        if n.length < 1e-9: return
        T = [w.sw(c, *t) for t in T or [(.2+.6*(i in (1, 2)), .2+.6*(i > 1)) for i in range(len(P))]]; w.quad(P if n.dot(out) > 0 else P[::-1], T if n.dot(out) > 0 else T[::-1])
    def sheet(w, G, mid, c='paint', flip=1):
        """Skin through rows of points; mid(point) = the point it must look away from."""
        I, J = len(G)-1, len(G[0])-1
        for i in range(I):
            for j in range(J): q = [G[i][j], G[i+1][j], G[i+1][j+1], G[i][j+1]]; m = sum(q, V((0, 0, 0)))/4; w.face(q, (m-mid(m))*flip, c, [(.03+.94*e/I, .03+.94*f/J) for e, f in ((i, j), (i+1, j), (i+1, j+1), (i, j+1))])
    def wrap(w, name, X, sec):
        for x0, x1 in zip(X, X[1:]):
            A, B_ = sec(x0), sec(x1); a, b = down(A), down(B_); P = lambda x, d: uv(name, d*PX, (x-X0)*PX)
            for j in range(N): k = (j+1) % N; w.quad([pt(w, x0, *A[k]), pt(w, x1, *B_[k]), pt(w, x1, *B_[j]), pt(w, x0, *A[j])], [P(x0, a[k]), P(x1, b[k]), P(x1, b[j]), P(x0, a[j])])
    def cap(w, x, P, c, front=True):
        o = pt(w, x, 0, 0); r = max(math.hypot(*p) for p in P); T = lambda p: uv('end', 280+275*p[0]/r, 280-275*p[1]/r) if c == 'end' else w.sw(c, .5+.4*p[0]/r, .5+.4*p[1]/r)
        for p, q in zip(P, P[1:]+P[:1]):
            v = [o, pt(w, x, *p), pt(w, x, *q)]; t = [T((0, 0)), T(p), T(q)]; f = ((v[1]-v[0]).cross(v[2]-v[0]).z > 0) == front; w.quad(v if f else v[::-1], t if f else t[::-1])
    def spinner(w):
        d = [0]
        for a, b in zip(SPIN, SPIN[1:]): d.append(d[-1]+math.dist(a, b))
        for ((x0, r0), a), ((x1, r1), b) in zip(zip(SPIN, d), zip(SPIN[1:], d[1:])):
            for j in range(40):                          # the picture covers half the way round and is mirrored
                f = lambda i: 440*(1-abs(1-(i/20) % 2)); q = [(w.p(x0, r0, 9*j), uv('spinner', f(j), a*PX)), (w.p(x1, r1, 9*j), uv('spinner', f(j), b*PX)), (w.p(x1, r1, 9*j+9), uv('spinner', f(j+1), b*PX)), (w.p(x0, r0, 9*j+9), uv('spinner', f(j+1), a*PX))]
                w.quad([p for p, _ in q], [t for _, t in q])
