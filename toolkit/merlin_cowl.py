"""The Merlin's cowls and spinner: sections, and where each piece lies on their own picture kerbach_merlin_cowl.png. Used by merlin.py (model) and merlin_sheet.py (paint).
x = metres in the part's own measure: spinner tip TIP, back edge of the spinner BACK, flat end L. Lengths follow the Mk VIII side drawing: 2.73 m from tip to firewall.
The skin is painted true to scale: along the engine, and round it from the crown down. Left and right share one half."""
from v12kit import *
L, TIP, X0, RS, TAIL = 2.95, .22, .88, .325, 4.70
BACK = X0-.02                                           # the spinner ends here, the cowl starts at X0
ZE, RE, XF = -.12, .625, 2.18                           # centre and radius of the flat end, where the flare to it starts
FRONT = [.88, .90, .94, 1.00, 1.08, 1.18, 1.30, 1.44, 1.62, 1.82, 2.02, XF]
def ease(t): t = min(1, max(0, t)); return t*t*(3-2*t)
def lerp(a, b, t): return a+(b-a)*t
def shape(x):                                            # half width, top, depth, widest height, squareness
    t = min(1, max(0, (x-X0)/.40)); q = math.sin(math.pi/2*t); d = ease((x-X0)/1.22)**.8
    return [lerp(RS, .440, q), lerp(RS, .475, q), lerp(RS, .600, d), lerp(0, .10, t), lerp(2, 2.75, q)]
def ring(x, n=48): return oval(*shape(x), n)
def flare(x):
    t = max(0, (x-XF)/(L-XF)); t = .55*t**1.6+.45*ease(t); W, T_, B_, m, k = shape(x); return oval(lerp(W, RE, t), lerp(T_, ZE+RE, t), lerp(B_, RE-ZE, t), lerp(m, ZE, t), lerp(k, 2, t), 48)
def tail(lift):
    """Section of a nacelle; lift = height of the tail tip: .30 keeps the top nearly straight and sweeps the belly up, -.06 is straight."""
    def sec(x):
        t = max(0, (x-XF)/(TAIL-XF)); W, T_, B_, m, k = shape(x); h = math.sqrt(max(0, 1-t**2.2))*(1-.10*t); c = (T_-B_)/2; H = (T_+B_)/2; z = lerp(c, lift, ease(t)*.35+.65*t**1.5)
        return oval(W*h, z+H*h, H*h-z, z+(m-c)*h, lerp(k, 2, min(1, 1.5*t)), 48)
    return sec
SPIN = [(TIP+x, r) for x, r in ((0, 0), (.005, .022), (.025, .055), (.07, .100), (.14, .148), (.22, .190), (.31, .226), (.40, .258), (.50, .290), (.59, .315), (.64, RS))]

# ---- the picture: rows run along the engine
SIZE_M, PX = 2048, 430                                  # pixels a metre
RECT = dict(cowl=(10, 10, 770, round((L-X0)*PX)), nacelle=(800, 10, 770, round((TAIL-X0)*PX)), spinner=(1590, 10, 440, round((BACK-TIP)*1.16*PX)), intake=(1590, 480, 200, 440), end=(10, 940, 560, 560))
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
