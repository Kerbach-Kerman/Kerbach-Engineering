"""Napier Sabre IIA with the Hawker Typhoon's three-blade propeller, spinner and chin radiator. Usage: python sabre.py OUTDIR
Needs kerbach_sabre.png (sabre_sheet.py) next to the shared sheet. x = 0 is the tip of the spinner, heights are measured from the propeller line.
24 cylinders lying down in an H: two blocks, each with an upper and a lower row of six, and two crankshafts one above the other.
Engine 2.06 m long, 1.02 m wide, 1.17 m high; propeller 4.27 m (14 ft). x = 2.85 is the firewall. Looks are the same as the R-1830's,
plus RingCowl: the ring radiator tried on Tempest V NV768, which makes the nose look like a radial engine's."""
import sys
from v12kit import *
L, XP, RP, TAIL = 2.85, .42, 2.134, 4.95
SB, RS = .620, .395                                     # back and radius of the spinner
root, mat = start('sabre'); mymat = own_mat('kerbach_sabre', 'KSP/Specular', 'kerbach_sabre'); blurmat = own_mat('kerbach_sabre_blur', 'KSP/Alpha/Translucent', 'kerbach_sabre')
FACE, TOP, RAD = own(0, 352), own(352, 416, 0, 320), own(416, 512, 256, 512)
X0, X1, W0, H0 = 1.17, 2.18, .455, .35                  # cylinder blocks: front, back, outer face, half height
class E:                                                # what V12.stubs needs to know
    L, dir, wide, port, cyl = L, 1, 0, 0, [X0+.01+.165*(i+.5) for i in range(6)]
    bp = staticmethod(lambda s, a, h: (s*W0, 0))
wall = lambda *a, **k: V12.wall(None, *a, **k)

# ---- always shown, on the engine's own picture: the two blocks and the stubs, each shared by an upper and a lower cylinder
y = Mesh(L)
for s in (1, -1):
    wall(y, X0, X1, [(s*W0, H0-.02), (s*W0, -H0+.02)], (0, 0), FACE, mirror=s < 0)
    wall(y, X0, X1, [(s*.19, H0), (s*(W0-.02), H0), (s*W0, H0-.02)], (s*.3, 0), TOP)
    wall(y, 1.42, 1.96, [(s*(.345+.0495*math.cos(t)), .405+.0495*math.sin(t)) for t in (math.radians(a) for a in (100, 80, 60, 40, 20, 0, -15))], (s*.345, .405), own(361, 407, 312, 712), mirror=s < 0)      # lettering on the mixture pipe
    wall(y, X0, X1, [(s*.19, -H0), (s*(W0-.02), -H0), (s*W0, -H0+.02)], (s*.3, 0), own(416, 512, 0, 256))
    q = [(s*.15, H0), (s*(W0-.02), H0), (s*W0, H0-.02), (s*W0, -H0+.02), (s*(W0-.02), -H0), (s*.15, -H0)]
    cap(y, X0, q, V12.END); cap(y, X1, q, V12.END, False)
V12.stubs(E, y, ((-.02, 0, 0), (.045, .008, 0), (.095, .055, 0), (.128, .150, 0)), ((.040, .042), (.040, .050), (.034, .056), (.024, .060)), 10)

# ---- always shown, on the shared sheet
c = Mesh(L); CASE = [(-.20, .33), (-.20, .385), (-.16, .415), (.16, .415), (.20, .385), (.20, .33)]
block(c, X0-.02, X1+.02, CASE, main('cast')); block(c, X0-.02, X1+.02, [(a, -u) for a, u in CASE], main('cast'))                                               # crankcase, above and below
block(c, 1.30, 2.05, [(-.15, -.40), (-.12, -.455), (.12, -.455), (.15, -.40)], main('steel'))                                                                 # sump
c.lathe('steel', [(.40, 0), (.40, .062), (.82, .070)], 14)
G = [(.800, .115, .115, 2), (.806, .165, .165, 2), (.850, .195, .195, 2), (.960, .260, .270, 2.2), (1.03, .310, .330, 2.5)]                                    # black nose of the reduction gear, then the bare casting
skin(c, [(x, oval(w, h, h, 0, n, 28)) for x, w, h, n in G], flat('black'), True); cap(c, .800, oval(.115, .115, .115, 0, 2, 28), flat('iron'))
skin(c, [(x, oval(w, h, h, 0, n, 28)) for x, w, h, n in [(1.03, .325, .345, 2.5), (1.06, .345, .365, 2.7), (1.155, .385, .385, 3.2)]], main('steel'), True); cap(c, 1.03, oval(.325, .345, .345, 0, 2.5, 28), flat('iron'))
c.bolts(.804, .140, 14, .010); c.bolts(.905, .228, 12, .010, a0=15)
c.lathe('steel', [(2.19, .325), (2.24, .345), (2.26, .345), (2.262, .365), (2.295, .365), (2.297, .335), (2.36, .315), (2.42, .24), (2.45, .225), (2.455, .19), (2.55, .175), (2.575, .15), (2.58, 0)], 30)      # supercharger, with the clutch behind it
for k in range(26): t = 2*math.pi*k/26; f = c.frame(2.262, *sq(.355*math.cos(t), .355*math.sin(t))); q = [f@V((.008*a, .008*b, .008)) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]; c.quad(q, [c.sw('iron', .5+.1*a, .5+.1*b) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
c.box('cast', 2.47, *sq(0, -.50), (.30, .20, .20), .02); c.box('dark', 2.47, *sq(0, -.607), (.24, .014, .15), .003)                                           # four-barrel carburettor, breathing from below
for s in (1, -1):
    c.pipe('iron', at((2.47, s*.085, -.40), (2.52, s*.13, -.30), (2.44, s*.17, -.14)), .062, 12, 3)                                                           # twin intakes to the supercharger
    c.pipe('black', at((2.27, s*.27, .16), (2.36, s*.33, .30), (2.24, s*.345, .405), (1.24, s*.345, .405)), .048, 12, 3)                                      # mixture pipes along the blocks
    c.pipe('black', at((2.27, s*.27, -.16), (2.36, s*.33, -.30), (2.24, s*.33, -.405), (1.24, s*.33, -.405)), .048, 12, 3)
    for z in (.405, -.405): c.cyl('iron', 1.225, *sq(s*(.345 if z > 0 else .33), z), .050, .03, 'along', 12)
    c.pipe('iron', at((2.12, s*.468, .10), (1.128, s*.468, .10), (1.128, s*.445, .335), (1.20, s*.40, .36)), .019, 8, 2)                                      # coolant round the block
    c.pipe('iron', at((1.128, s*.468, .10), (1.128, s*.468, -.335), (2.10, s*.450, -.352)), .019, 8, 2)
    c.pipe('iron', at((X0, s*.465, .342), (X1, s*.465, .342)), .014, 6, 1)                                                                                    # plug lead tubes
    for x in E.cyl:
        for z in (1, -1):
            for o in (-.017, .017): c.pipe('black', at((x+o, s*.452, z*.21), (x+o, s*.484, z*.225), (x+o+.022, s*.468, z*.335)), .0085, 5, 1)
    c.cyl('black', 2.315, *sq(s*.40, .02), .058, .24, 'around', 12)                                                                                           # oil filters behind the blocks, upright
    # on top, front to back: distributors with their thick lead bundles, magnetos
    c.cyl('black', 1.27, *sq(s*.13, .475), .066, .10, 'along', 14); c.cyl('iron', 1.33, *sq(s*.13, .475), .052, .05, 'along', 12)
    for o, k in ((0, 0), (.05, .03)): c.pipe('black', at((1.23, s*(.12+o), .485), (1.12-k, s*(.14+o), .47-k), (1.10-k, s*(.24+o), .40-k), (1.18, s*(.36+o), .36)), .021, 8, 3)
    c.box('cast', 1.46, *sq(s*.13, .455), (.11, .10, .14), .012); c.cyl('steel', 1.555, *sq(s*.13, .465), .038, .06, 'along', 12)
    for x in (1.35, 2.02): c.box('cast', x, *sq(s*.25, .39), (.08, .07, .07), .01)
c.cyl('steel', 1.64, *sq(0, .47), .075, .11, 'out', 14)                                                                                                       # air compressor
for z in (.445, .47, .495): c.cyl('iron', 1.64, *sq(0, z), .086, .008, 'out', 14)
c.cyl('blue', 1.88, *sq(.135, .475), .070, .26, 'along', 16); c.cyl('steel', 1.735, *sq(.135, .475), .058, .05, 'along', 14); c.cyl('iron', 2.03, *sq(.135, .475), .050, .05, 'along', 12)       # generator
c.cyl('steel', 1.96, *sq(-.11, .475), .066, .30, 'along', 14); c.cyl('brass', 2.18, *sq(-.11, .47), .058, .13, 'along', 14); c.cyl('dark', 2.25, *sq(-.11, .47), .045, .02, 'along', 10)         # Coffman starter and its five-cartridge breech
for k in range(5): t = 2*math.pi*k/5; c.cyl('copper', 2.262, *sq(-.11+.026*math.cos(t), .47+.026*math.sin(t)), .010, .012, 'along', 7)
c.box('cast', 1.77, *sq(-.12, .45), (.10, .08, .10), .012); c.pipe('copper', at((1.77, -.12, .49), (1.72, -.05, .53), (1.66, 0, .53)), .010, 6, 2)
c.pipe('brass', at((1.52, .19, .46), (1.62, .24, .47), (2.10, .24, .47), (2.22, .15, .38)), .010, 6, 2)
c.pipe('iron', at((1.12, .05, .36), (1.16, .02, .47), (1.36, 0, .47), (1.54, 0, .43)), .016, 7, 2)
for s in (1, -1): c.cyl('cast', 1.58, *sq(s*.10, -.485), .072, .09, 'along', 14); c.pipe('iron', at((1.58, s*.15, -.49), (1.50, s*.27, -.49), (1.30, s*.33, -.42)), .026, 8, 2)            # coolant pumps
c.cyl('steel', 1.82, *sq(0, -.49), .050, .09, 'out', 12); c.pipe('red', at((1.86, 0, -.51), (2.10, .05, -.51), (2.36, .07, -.50)), .016, 7, 2)                  # fuel pump and its pipe

# ---- shown without the cowl: the engine mount
b = Mesh(L)
for s in (1, -1):
    b.pipe('iron', at((L-.04, s*.40, .33), (2.20, s*.475, .29), (1.22, s*.500, .06)), .021, 8, 2)
    b.pipe('iron', at((L-.04, s*.40, -.40), (2.20, s*.475, -.31), (1.22, s*.500, -.29)), .021, 8, 2)
    b.pipe('iron', at((L-.04, s*.40, -.40), (2.24, s*.475, .27)), .016, 7, 1)
    for x, z in ((1.24, .07), (1.24, -.29), (2.14, .285), (2.14, -.30)): b.box('iron', x, *sq(s*.478, z), (.07, .06, .07), .01)
    for z in (.33, -.40): b.box('iron', L-.025, *sq(s*.40, z), (.09, .09, .05), .008)
    b.pipe('iron', at((L-.05, s*.40, .33), (L-.05, s*.40, -.40)), .014, 6, 1); b.pipe('iron', at((L-.05, s*.40, .33), (L-.05, -s*.40, -.40)), .014, 6, 1)
for z in (.33, -.40): b.pipe('iron', at((L-.05, .40, z), (L-.05, -.40, z)), .014, 6, 1)

# ---- cowl. Its section is the body around the engine and the radiator bath below it, with a skin stretched around both.
# Lengths, heights and the chin follow a scale three-view of the Typhoon IB (89.8 points a metre).
ZE, RE, XL, XO, N, ZB = -.03, .625, .75, 2.35, 48, -.86           # centre and radius of the flat end; lip of the chin, its outlet; points around
def ease(t): t = min(1, max(0, t)); return t*t*(3-2*t)
def lerp(a, b, t): return a+(b-a)*t
def interp(x, K):
    if x <= K[0][0]: return K[0][1:]
    for p, q in zip(K, K[1:]):
        if x <= q[0]: t = (x-p[0])/(q[0]-p[0]); t = lerp(t, ease(t), .5); return [lerp(a, b, t) for a, b in zip(p[1:], q[1:])]
    return K[-1][1:]
def shape(x):                                            # body: half width, top, depth, widest height, squareness
    t = min(1, max(0, (x-SB)/.46)); q = math.sin(math.pi/2*t); d = ease((x-1.1)/.6)
    return [lerp(RS, .548, q), lerp(RS, .600, math.sin(math.pi/2*min(1, max(0, (x-SB)/.72)))), lerp(lerp(RS, .560, q), .655, d), 0, lerp(2, 2.75, q)]
BATH = [(XL, .500, -.800, .325), (.95, .572, -.835, .350), (1.20, .598, -.848, .352), (1.55, .600, -.848, .345), (1.90, .570, -.835, .285), (2.15, .500, -.865, .175), (XO, .420, -.885, .075)]      # bath: half width, centre, half height
def body(x): W, T_, B_, m, k = shape(x); return oval(W, T_, B_+.150*ease((x-1.55)/.75), m, k, 96)      # behind the radiator the belly comes down towards the fuselage's, which is deeper than the engine
def convex(P):
    P = sorted(set((round(a, 6), round(u, 6)) for a, u in P)); out = []
    for Q in (P, P[::-1]):
        h = []
        for p in Q:
            while len(h) > 1 and (h[-1][0]-h[-2][0])*(p[1]-h[-2][1])-(h[-1][1]-h[-2][1])*(p[0]-h[-2][0]) <= 0: h.pop()
            h.append(p)
        out += h[:-1]
    return out
def ray(P, o, t):                                        # distance from o, in direction t, to the edge of the shape P: (nearest, farthest)
    d = (math.cos(t), math.sin(t)); D = []
    for a, b_ in zip(P, P[1:]+P[:1]):
        e = (b_[0]-a[0], b_[1]-a[1]); k = d[0]*e[1]-d[1]*e[0]
        if abs(k) < 1e-12: continue
        w = (a[0]-o[0], a[1]-o[1]); r = (w[0]*e[1]-w[1]*e[0])/k; m = (w[0]*d[1]-w[1]*d[0])/k
        if r > 0 and -1e-9 <= m <= 1+1e-9: D.append(r)
    return (min(D), max(D)) if D else (9, 0)
def full(x): w, z, h = interp(x, BATH); return convex(body(x)+oval(w, z+h, h-z, z, 2.4, 96))
def ring(x, n=N):                                        # the stretched skin, or the body alone in front of the lip
    if x < XL: return oval(*shape(x), n)
    P = full(x); o = (0, -.12); return [(o[0]+r*math.cos(t), o[1]+r*math.sin(t)) for t in (2*math.pi*j/n for j in range(n)) for r in (ray(P, o, t)[1],)]
def bath(x, keep=.02):                                   # the part of the section below the body, seen from the middle of the bath
    P, B, z = full(x), body(x), interp(x, BATH)[1]; o = (0, z); R = []
    for j in range(N): t = 2*math.pi*(j+.5)/N; r = min(ray(P, o, t)[1], ray(B, o, t)[0]+keep); R.append((r*math.cos(t), z+r*math.sin(t)))
    return R
def paintskin(w, X, sec, v, n=N):                        # wraps the paint sheet once around
    for (x0, v0), (x1, v1) in zip(zip(X, v), zip(X[1:], v[1:])):
        A, B = sec(x0), sec(x1); a, z = w.bv('paint', v0), w.bv('paint', v1)
        for j in range(n):
            k = (j+1) % n; w.quad([pt(w, x0, *A[j]), pt(w, x1, *B[j]), pt(w, x1, *B[k]), pt(w, x0, *A[k])], [(.25+j/n, a), (.25+j/n, z), (.25+(j+1)/n, z), (.25+(j+1)/n, a)])
def tube(w, R, uv, inward=False):                        # rings of points joined in order; faces the way the order turns
    for i, ((x0, A), (x1, B)) in enumerate(zip(R, R[1:])):
        n = len(A); a, z = (lerp(uv[2], uv[3], (i+k)/(len(R)-1)) for k in (0, 1))
        for j in range(n):
            k = (j+1) % n; q = [pt(w, x0, *A[j]), pt(w, x1, *B[j]), pt(w, x1, *B[k]), pt(w, x0, *A[k])]; t = [(lerp(uv[0], uv[1], j/n), a), (lerp(uv[0], uv[1], j/n), z), (lerp(uv[0], uv[1], (j+1)/n), z), (lerp(uv[0], uv[1], (j+1)/n), a)]
            w.quad(q, t)
def crescents(w, x, front, wide):                            # closes the thin gaps between body and skin that bath() cannot see
    A = ring(x) if x >= XL else None; o = (0, -.12); B = [(r*math.cos(t), o[1]+r*math.sin(t)) for t in (2*math.pi*j/N for j in range(N)) for r in (ray(body(x), o, t)[1]*.985,)]
    for j in range(N):
        k = (j+1) % N
        if max(math.dist(A[j], B[j]), math.dist(A[k], B[k])) < wide and min(A[j][1], A[k][1]) < .1:
            q = [pt(w, x, *A[j]), pt(w, x, *B[j]), pt(w, x, *B[k]), pt(w, x, *A[k])]; f = (q[2]-q[0]).cross(q[3]-q[1]); (f.z > 0) != front and q.reverse(); w.quad(q, [(.3, w.bv('paint', .5))]*4)
VX = lambda x: (x-SB)/(L-SB)
def front(w):
    X = [SB, .64, .67, .71, XL]; paintskin(w, X, lambda x: oval(*shape(x), N), [VX(x) for x in X])
    X = [XL, .80, .87, .95, 1.07, 1.20, 1.35, 1.50, 1.70, 1.90, 2.05, 2.20, XO]; paintskin(w, X, ring, [VX(x) for x in X])
    cap(w, SB+.0005, oval(*shape(SB), N), flat('iron')); crescents(w, XL, True, .22); crescents(w, XO, False, .11)
    # rounded lip, duct to the radiator
    O = bath(XL); z = ZB; M_ = [(.400*math.copysign(abs(math.cos(t))**.85, math.cos(t)), z+.235*math.copysign(abs(math.sin(t))**.85, math.sin(t))) for t in (2*math.pi*(j+.5)/N for j in range(N))]
    mix = lambda k: [(lerp(a[0], m[0], k), lerp(a[1], m[1], k)) for a, m in zip(O, M_)]; grow = lambda k, dz=0: [(a*k, z+dz+(u-z)*k) for a, u in M_]
    p = (.30, .33, w.bv('paint', .55), w.bv('paint', .60)); tube(w, [(XL, mix(0)), (XL-.021, mix(.22)), (XL-.029, mix(.55)), (XL-.022, mix(.85)), (XL+.002, mix(1))][::-1], p)
    d = (0, 1, w.bv('dark', .2), w.bv('dark', .8)); tube(w, [(XL+.002, grow(1)), (1.08, grow(1.04)), (1.38, grow(1.14, -.015))][::-1], d)
    # air for the engine: a round pipe in the middle of the radiator, held by struts
    ringp = lambda x, r: (x, [(r*math.cos(t), z+r*math.sin(t)) for t in (2*math.pi*j/24 for j in range(24))])
    tube(w, [ringp(1.045, .122), ringp(1.38, .128)], main('steel', .2, .6)); tube(w, [ringp(1.30, .100), ringp(1.050, .108), ringp(1.036, .115), ringp(1.045, .122)], main('steel', .2, .6))
    cap(w, 1.30, ringp(0, .101)[1], flat('black'))
    for k in range(4):
        t = math.radians(45+90*k); d_ = (math.cos(t), math.sin(t)); w.pipe('iron', at((1.10, .118*d_[0], z+.118*d_[1]), (1.10, .235*d_[0], z+min(.19, .235)*d_[1])), .010, 6, 1)
    # outlet with its flap
    O2 = bath(XO, .005); zo = interp(XO, BATH)[1]; sh = lambda k: [(a*k, zo+(u-zo)*k) for a, u in O2]; tube(w, [(XO, sh(1)), (XO, sh(.94)), (2.28, sh(.90))], d); cap(w, 2.28, sh(.905), flat('black'), False)
    skin(w, [(XO-.02, [(.30, -.940), (0, -.963), (-.30, -.940), (-.30, -.930), (0, -.953), (.30, -.930)]), (XO+.13, [(.29, -.945), (0, -.965), (-.29, -.945), (-.29, -.938), (0, -.958), (.29, -.938)])], main('paint', .60, .64, .4), True); cap(w, XO+.13, [(.29, -.945), (0, -.965), (-.29, -.945), (-.29, -.938), (0, -.958), (.29, -.938)], flat('iron'), False)
    stubslot(w, full)
def stubslot(w, sec):                                    # dark slot the stubs come out of, lying on the skin
    for s in (1, -1):
        X = [1.195, 1.215]+[1.215+.95*i/6 for i in range(1, 7)]+[2.185]
        def edge(x, u, o=.004): r = ray(sec(x), (0, u), 0)[1]; return s*(r+o), u
        skin(w, [(x, [edge(x, -.066*h), edge(x, 0, .007), edge(x, .066*h)]) for x, h in zip(X, [.5]+[1]*7+[.5])], flat('black'))
        for z_ in (.072, -.072): w.pipe('iron', at(*[(x, *edge(x, z_, .002)) for x in X]), .006, 4, 1)
z = ZB
K = [(.400*1.14*math.copysign(abs(math.cos(t))**.85, math.cos(t)), z-.015+.235*1.14*math.copysign(abs(math.sin(t))**.85, math.sin(t))) for t in (2*math.pi*(j+.5)/N for j in range(N))]
def flare(x): t = ease((x-2.05)/(L-2.05)); W, T_, B_, m, k = shape(x); return oval(lerp(W, RE, t), lerp(T_, ZE+RE, t), lerp(B_, RE-ZE, t), lerp(m, ZE, t), lerp(k, 2, t), N)
def tail(lift):
    """lift = height of the tail tip: .34 keeps the top nearly straight and sweeps the belly up, 0 is straight."""
    def sec(x):
        t = max(0, (x-2.05)/(TAIL-2.05)); W, T_, B_, m, k = shape(x); h = math.sqrt(max(0, 1-t**2.2))*(1-.10*t); q = (T_-B_)/2; H = (T_+B_)/2; zc = lerp(q, lift, ease(t)*.35+.65*t**1.5)
        return oval(W*h, zc+H*h, H*h-zc, zc+(m-q)*h, lerp(k, 2, min(1, 1.5*t)), N)
    return sec
def morph(sec):                                          # starts exactly where the skin of the front ends, above the outlet
    e = [(r*math.cos(t), -.12+r*math.sin(t)) for t in (2*math.pi*j/N for j in range(N)) for r in (ray(body(XO), (0, -.12), t)[1],)]
    def f(x):
        k = 1-ease((x-XO)/.45); S = sec(x); Q = [(r*math.cos(t), -.12*k+c_*(1-k)+r*math.sin(t)) for c_ in ((max(p[1] for p in S)+min(p[1] for p in S))/2,) for t in (2*math.pi*j/N for j in range(N)) for r in (ray(S, (0, -.12*k+c_*(1-k)), t)[1],)]
        return [(lerp(a[0], b_[0], k), lerp(a[1], b_[1], k)) for a, b_ in zip(Q, e)]
    return f
w = Mesh(L); front(w); fl = morph(flare); X = [XO, 2.40, 2.45, 2.50, 2.55, 2.60, 2.65, 2.70, 2.75, 2.80, L]; paintskin(w, X, fl, [VX(x) for x in X]); cap(w, L, fl(L), (.2, .5, w.bv('steel', .1), w.bv('steel', .9)), False)
def nacelle(lift):
    n = Mesh(L); front(n); sec = morph(tail(lift)); X = [XO, 2.50, 2.65, 2.95, 3.25, 3.55, 3.85]; paintskin(n, X, sec, [.05+.95*i/6 for i in range(7)])
    X = [3.85, 4.13, 4.37, 4.58, 4.76, 4.86, 4.93, TAIL-.0001]; paintskin(n, X, sec, [.72+.25*i/7 for i in range(8)]); return n, sec
n, ring1 = nacelle(.34); s0, ring0 = nacelle(0.)
rad = Mesh(L); cap(rad, 1.379, K, RAD)                    # radiator core, on the engine's own picture; shown with every cowl

# ---- ring radiator of the test Tempest V: an open ring cowl round the spinner, a gap for the air to leave, a gill ring, then a slim body
def slim(x, n=N):                                        # body behind the ring: round at the front, then the same as the other looks without the bath
    t = ease((x-1.04)/.36); f = ease((x-2.05)/(L-2.05)); W, T_, B_, m, k = lerp(.625, .548, t), lerp(.635, .600, t), lerp(.640, .655, t), 0, lerp(2, 2.75, t)
    return oval(lerp(W, RE, f), lerp(T_, ZE+RE, f), lerp(B_, RE-ZE, f), lerp(m, ZE, f), lerp(k, 2, f), n)
t = Mesh(L); X = [1.10, 1.17, 1.25, 1.33, 1.42, 1.60, 1.80, 2.05, 2.20, 2.35, 2.50, 2.65, 2.75, L]; paintskin(t, X, slim, [VX(x) for x in X]); stubslot(t, lambda x: slim(x, 96))
cap(t, L, slim(L), (.2, .5, t.bv('steel', .1), t.bv('steel', .9)), False)
t.lathe('dark', [(.90, .425), (1.04, .60), (1.10, .640)], N)                                                                                                  # throat behind the radiator, seen through the gap
t.lathe('paint', [(.676, .562), (.668, .580), (.672, .602), (.69, .630), (.73, .662), (.79, .688), (.87, .703), (.96, .708), (1.085, .704)], N, v=(.04, .17))      # ring cowl
t.lathe('steel', [(.89, .602), (.80, .572), (.72, .555), (.676, .562)], N, v=(.3, .6)); t.lathe('dark', [(1.085, .704), (1.085, .692), (.98, .672), (.90, .610)], N)
t.lathe('steel', [(SB-.004, .385), (.80, .398), (.88, .420), (.905, .425)], N, v=(.1, .4))                                                                     # inner wall, from the spinner to the radiator
t.lathe('paint', [(1.122, .690), (1.128, .700), (1.150, .699), (1.188, .682)], N, v=(.08, .15)); t.lathe('dark', [(1.188, .682), (1.186, .664), (1.140, .668), (1.122, .690)], N)      # gill ring
for k in range(24): t.box('iron', 1.105, .678, 15*k+7.5, (.012, .026, .07), .003)                                                                              # links holding the gill
u = Mesh(L)                                              # ring radiator, on the engine's own picture
for k in range(24):
    a0, a1 = 15*k, 15*k+15; u.quad([u.p(.885, .425, a0), u.p(.885, .610, a0), u.p(.885, .610, a1), u.p(.885, .425, a1)][::-1], [(RAD[0]+.01, RAD[2]), (RAD[0]+.01, RAD[3]), (RAD[1]-.12, RAD[3]), (RAD[1]-.12, RAD[2])][::-1])

# ---- propeller
h = Mesh(L)
SPIN = [(0, 0), (.005, .034), (.02, .078), (.06, .138), (.12, .196), (.20, .252), (.29, .300), (.38, .337), (.47, .365), (.555, .386), (SB-.012, RS)]
h.lathe('paint', SPIN, 40, v=(.04, .27)); h.lathe('steel', [(SB-.012, RS), (SB-.006, RS-.01), (SB-.004, .07)], 40)
for k in range(3): h.cyl('dark', XP, .330, 90+120*k, .118, .036, 'out', 18); h.cyl('steel', XP, .355, 90+120*k, .078, .06, 'out', 16)
p = Mesh(L); pitch = lambda r: math.degrees(math.atan(.75*RP*math.tan(math.radians(28))/r))
blades(p, XP, RP, 3, [(r, ch, t, min(62, pitch(r))) for r, ch, t in ((.33, .130, .125), (.50, .180, .098), (.70, .270, .068), (.98, .335, .050), (1.30, .355, .037), (1.60, .335, .027), (1.85, .285, .019), (2.02, .205, .014), (2.10, .125, .011), (RP, .045, .007))], tex=(.501, .999, 513, 577, 62))
q = Mesh(L); disc(q, XP, RP, tex=(256, 768, 249.856))

O = {}
for m, k in ((c, 'Core'), (b, 'Bare'), (w, 'Cowl'), (n, 'AltCowl'), (s0, 'StraightCowl')): O[k] = m.obj(k, mat, root)
O['Cylinders'] = y.obj('Cylinders', mymat, root)
O['Radiator'] = rad.obj('Radiator', mymat, root)
O['RingCowl'] = grp = empty('RingCowl', parent=root); ringm = t.obj('Keel', mat, grp); u.obj('RingRadiator', mymat, grp)      # the painted part is called Keel because the recolor file knows that name
hold = empty('PropAnim', parent=root); spin = empty('PropSpin', parent=hold)
O['Hub'] = h.obj('Hub', mat, spin); O['Blades'] = p.obj('Blades', mymat, spin); O['Blur'] = q.obj('Blur', blurmat, spin)
for k, o in O.items(): o.data and print(k, len(o.data.polygons), 'tris')
print('RingCowl', len(ringm.data.polygons), 'tris')
# everything always shown must fit inside the cowl, except the stubs
for name, m in (('Core', c), ('Cylinders', y)):
    out = {}
    for v in m.v:
        x = L/2-v.z
        if x < SB+.005: continue
        P = body(x) if x < XL else full(x) if x < XO else fl(x); a = math.atan2(v.y+.12, v.x); f = math.hypot(v.x, v.y+.12)/ray(P, (0, -.12), a)[1]
        if f > .985: out[(round(x, 1), round(v.x, 2), round(v.y, 2))] = round(f, 2)
        if x > .905: f = math.hypot(v.x, v.y+.03)/ray(slim(x, 96) if x > 1.10 else oval(*[lerp(.43, .64, (x-.905)/.195)]*3, 0, 2, 96), (0, -.03), math.atan2(v.y+.03, v.x))[1]; f > .985 and out.update({('ring', round(x, 1), round(v.x, 2), round(v.y, 2)): round(f, 2)})
    print('sticks out', name, len(out), dict(list(out.items())[:60 if name == 'Core' else 8]))
# attachment surfaces. The propeller blades have none, so they cannot hit anything.
R = lambda f, *X, n=16: [pt(c, x, *p) for x in X for p in f(x)[::max(1, N//n)]]
hull(O['Core'], 'CoreHull1', [(.0, .02), (.12, .196), (.29, .300), (.47, .365), (SB, RS)], L, 14); hull(O['Core'], 'CoreHull2', [(.80, .165), (.96, .265), (1.17, .40)], L)
hull(O['Bare'], 'BareHull1', [pt(c, x, s*a, u) for x in (1.13, 2.19) for s in (1, -1) for a, u in ((.485, .34), (.485, -.34), (.20, .54), (.13, -.52))], L)
hull(O['Bare'], 'BareHull2', [pt(c, x, s*a, u) for x in (2.19, 2.58) for s in (1, -1) for a, u in ((.35, .33), (.42, 0), (.15, -.60), (.33, -.35))], L)
hull(O['Bare'], 'BareHull3', [pt(c, x, s*a, u) for x in (2.58, L) for s in (1, -1) for a, u in ((.42, .35), (.42, -.42))], L)
for o, k, g in (('Cowl', 'CowlHull', fl), ('AltCowl', 'AltHull', ring1), ('StraightCowl', 'StraightHull', ring0)):
    hull(O[o], k+'1', R(ring, SB, XL-.0001, XL, 1.20, 1.50, 1.90, XO), L)
    if o == 'Cowl': hull(O[o], k+'2', R(g, XO, 2.55, L), L)
    else: hull(O[o], k+'2', R(g, XO, 2.95, 3.55), L); hull(O[o], k+'3', R(g, 3.55, 4.13, 4.58, 4.86, TAIL-.0001), L)
hull(grp, 'RingHull1', [(.67, .58), (.73, .662), (.87, .703), (1.10, .705), (1.188, .682)], L, 18); hull(grp, 'RingHull2', R(slim, 1.19, 1.42, 2.05, 2.35, L), L)
for s in (1, -1): empty('exhaustTransform', (s*.60, 0, L/2-1.95), 180, root)
f = sys.argv[1]+'/sabre.mu'; finish(root, L, f, XP)
animate(f, 'sabre')
