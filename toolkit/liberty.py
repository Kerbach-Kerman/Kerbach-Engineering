"""Liberty L-12 with the wooden two-blade propeller and flat radiator nose of the American DH-4. Usage: python liberty.py OUTDIR
Needs kerbach_liberty.png (liberty_sheet.py) next to the shared sheet. x = 0 is the front of the propeller hub, heights are measured from the propeller line,
which is also the crankshaft: there is no gearing. Engine 1.71 m long, 0.69 m wide, 1.05 m high; propeller 2.90 m (9 ft 6 in). x = 2.05 is the firewall.
Same four looks and object names as r1830.py. Points are (x, side, up), as in v12kit.py. The radiator belongs to the cowls, so Bare is the engine alone."""
import sys
from v12kit import *
import ww1_cowl as wc
L, XP, RP, TAIL = 2.05, .125, 1.448, 3.95
TEX = 'kerbach_liberty'; root, mat = start('liberty'); mymat = own_mat(TEX, 'KSP/Specular', TEX); blurmat = own_mat(TEX+'_blur', 'KSP/Alpha/Translucent', TEX)
e = V12(L, x0=.548, pitch=.168, crank=0, bank=22.5)      # only for the places of the cylinders: separate ones, 45 degrees between the banks
CASE, ASH, CORE, ENDP, PLAIN, CAMS, WOOD = own(192, 320), own(320, 416), own(416, 512, 0, 512), own(416, 512, 512, 768), own(900, 1020, 520, 1016), own(768, 832, 512, 1024), own(832, 896, 512, 1024)
def bank(m, x, s, across=0, h=0, tilt=0):
    """Axes on a bank: X = outside of the V, Y = away from the crankshaft, Z = forwards for s = 1. tilt leans Y outwards."""
    f = m.frame(x, 0, 90-22.5*s)
    if s < 0: f = f@M.Rotation(math.pi, 4, 'Y')
    return f@M.Translation((across, h, 0))@M.Rotation(-math.radians(tilt), 4, 'Z')
def turned(m, f, pts, uv, seg=12):
    """Lathe standing on the axes f: pts = (height, radius), uv = place on the picture."""
    d = [0]
    for p, q in zip(pts, pts[1:]): d.append(d[-1]+math.dist(p, q))
    for i in range(len(pts)-1):
        for j in range(seg):
            P = lambda k, t: f@V((pts[k][1]*math.cos(t), pts[k][0], pts[k][1]*math.sin(t))); t0, t1 = 2*math.pi*j/seg, 2*math.pi*(j+1)/seg; a, b = (uv[2]+(uv[3]-uv[2])*d[k]/d[-1] for k in (i, i+1)); U = lambda k: uv[0]+(uv[1]-uv[0])*k/seg
            q = [(P(i, t1), (U(j+1), a)), (P(i+1, t1), (U(j+1), b)), (P(i+1, t0), (U(j), b)), (P(i, t0), (U(j), a))]
            if pts[i+1][1] < 1e-6: q.pop(1)
            m.quad([p for p, _ in q[::-1]], [t for _, t in q[::-1]])
def kbox(m, name, f, size, bev=.006):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=size, verts=bm.verts); bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bev, segments=1, affect='EDGES'); m.add(bm, name, f)
def rod(m, name, x, s, a0, h0, a1, h1, r, seg=6, dx=0): m.pipe(name, at((x, *e.bp(s, a0, h0)), (x+dx, *e.bp(s, a1, h1))), r, seg, 1)

# ---- always shown, on the engine's own picture: cylinders, springs, camshaft housings, crankcase
y = Mesh(L); JACKET, SPRING = own(0, 128), own(128, 192, 0, 512)
for s in (1, -1):
    for x in e.cyl:
        turned(y, bank(y, x, s), [(.266, .083), (.280, .083), (.284, .068), (.330, .067), (.338, .076), (.505, .076), (.545, .081), (.590, .078), (.603, .060), (.605, 0)], JACKET, 14)
        for o in (1, -1): turned(y, bank(y, x, s, o*.042, .585, o*16), [(0, .021), (.066, .021), (.067, 0)], SPRING, 8)
    q = lambda P: [e.bp(s, a, h) for a, h in P]
    e.wall(y, .545, 1.60, q([(.034, .668), (.034, .700), (.018, .722), (-.018, .722), (-.034, .700), (-.034, .668)]), e.bp(s, 0, .68), CAMS)
    e.wall(y, .545, 1.60, q([(-.034, .668), (.034, .668)]), e.bp(s, 0, .70), PLAIN)
    for x, f in ((.545, True), (1.60, False)): cap(y, x, q([(.034, .668), (.034, .700), (.018, .722), (-.018, .722), (-.034, .700), (-.034, .668)]), PLAIN, f)
HALF = [(.182, .222), (.176, .12), (.190, .055), (.252, .022), (.252, -.012)]; X0, X1 = .50, 1.585
for s in (1, -1): e.wall(y, X0, X1, [(s*a, h) for a, h in HALF], (0, .1), CASE)
top = [(.182, .222), e.bp(1, -.083, .270), e.bp(-1, -.083, .270), (-.182, .222)]; e.wall(y, X0, X1, top, (0, 0), PLAIN)
pan = lambda f: [(.252, -.012), (.205, -.020), (.165, -.02-.10*f), (.07, -.02-.19*f), (-.07, -.02-.19*f), (-.165, -.02-.10*f), (-.205, -.020), (-.252, -.012)]
SUMP = [(X0, .55), (.70, .75), (1.20, .9), (1.32, 1.55), (1.52, 1.62), (X1, 1.1)]; skin(y, [(x, pan(f)) for x, f in SUMP], PLAIN)
for x, f, front in ((X0, .55, True), (X1, 1.1, False)): cap(y, x, HALF[:-1] and [*HALF, *pan(f)[1:-1], *[(-a, h) for a, h in HALF[::-1]], *top[2:0:-1]], ENDP, front)
for s in (1, -1):                                        # feet: webs that spread out to the mounting flange
    for k in range(7):
        x = e.x0+.012+.168*k; P = [(s*.180, .20), (s*.252, .024), (s*.180, .05)]
        for d, fr in ((-.006, True), (.006, False)): cap(y, x+d, P, PLAIN, fr)
        e.wall(y, x-.006, x+.006, P[:2], (0, 0), PLAIN)

# ---- always shown, on the shared sheet
c = Mesh(L)
c.lathe('steel', [(.215, .045), (.40, .045), (.405, .062), (.455, .062)], 16); c.lathe('alu', [(.452, .05), (.452, .095), (.470, .112), (.501, .150)], 24); c.bolts(.458, .10, 10, .008)      # crankshaft and its front bearing
for s in (1, -1):
    for x in e.cyl:                                      # ports, rockers, plugs
        kbox(c, 'cast', bank(c, x, s, .080, .555), (.050, .060, .066), .008); kbox(c, 'cast', bank(c, x, s, -.080, .555), (.044, .056, .062), .008)
        for o in (1, -1): kbox(c, 'steel', bank(c, x, s, o*.050, .672, o*12), (.060, .012, .020), .003); kbox(c, 'iron', bank(c, x, s, o*.026, .694), (.030, .036, .034), .005)
        for o in (1, -1): f = bank(c, x, s, o*.060, .612); c.cyl('white', x-.052, *sq(*e.bp(s, o*.050, .612)), .009, .040, 'out', 6)
        rod(c, 'iron', x-.012, s, .040, .318, .092, .318, .011, 6)                                                    # water into the foot of each jacket
        c.pipe('iron', at((x, s*.215, .180), (x, s*.224, .215), (x, *e.bp(s, .072, .345))), .012, 6, 2)
        rod(c, 'black', x-.052, s, -.045, .755, -.050, .632, .0035, 4); rod(c, 'black', x-.052, s, -.030, .752, .050, .632, .0035, 4)
    c.pipe('iron', at((e.cyl[0]-.03, s*.215, .180), (1.56, s*.215, .175), (1.66, s*.17, .05), (1.66, s*.06, -.10)), .021, 8, 3)       # water main along the crankcase
    a, h = e.bp(s, -.040, .749); c.pipe('black', at((.50, a, h), (1.625, a, h)), .020, 8, 1); [c.cyl('black', x, *sq(a, h), .0215, .006, 'along', 8) for x in (.50, 1.624)]                          # tube with the plug wires
    for x in (.62, 1.12, 1.56): rod(c, 'iron', x, s, -.036, .75, -.018, .715, .006, 5)
    c.cyl('steel', .540, *sq(*e.bp(s, 0, .692)), .040, .022, 'along', 12)
    p = sq(*e.bp(s, 0, .690)); c.cyl('steel', 1.615, *p, .068, .030, 'along', 18); c.cyl('black', 1.650, *p, .062, .044, 'along', 18); c.cyl('brass', 1.678, *p, .018, .016, 'along', 8)      # distributor on the end of each camshaft
    c.pipe('black', at((1.655, *e.bp(s, -.05, .700)), (1.665, *e.bp(s, -.05, .745)), (1.620, *e.bp(s, -.040, .749))), .012, 6, 3)
    c.pipe('iron', at((1.60, *e.bp(s, 0, .66)), (1.60, *e.bp(s, 0, .27))), .024, 8, 1); c.cyl('steel', 1.60, *sq(*e.bp(s, 0, .29)), .036, .05, 'out', 10)      # shafts that drive the camshafts
    for g in range(2):                                   # inlet manifolds down the V: each feeds three cylinders
        xs = e.cyl[3*g:3*g+3]; z = [e.bp(s, -.100, .552)]; a, h = z[0]
        c.pipe('iron', at((xs[0]-.02, s*.082, h+.012), (xs[2]+.02, s*.082, h+.012)), .031, 9, 1)
        for x in (xs[0]-.022, xs[2]+.022): c.cyl('iron', x, *sq(s*.082, h+.012), .034, .012, 'along', 10)
        for x in xs: c.pipe('iron', at((x, s*.080, h+.008), (x, *e.bp(s, -.075, .556))), .025, 7, 1)
for g in range(2):                                       # two Zenith carburettors between the banks
    x = e.cyl[3*g+1]; kbox(c, 'cast', c.frame(x, .575, 90), (.13, .045, .10), .010); c.cyl('brass', x, .505, 90, .036, .10, 'out', 12); kbox(c, 'brass', c.frame(x, .435, 90), (.066, .080, .15), .010); c.cyl('copper', x+.092, .43, 90, .024, .055, 'out', 10); c.cyl('iron', x, .610, 90, .024, .03, 'out', 10)
c.pipe('copper', at((e.cyl[1], 0, .39), (e.cyl[1]+.10, 0, .345), (1.50, 0, .345), (1.68, 0, .30), (1.70, .10, .20)), .008, 5, 2)
c.pipe('iron', at((e.x0, 0, .640), (1.52, 0, .640)), .018, 8, 1); [c.cyl('iron', x, .640, 90, .021, .010, 'along', 8) for x in (e.x0, 1.52)]                                                    # warm water leaves along the middle
for x in e.cyl:
    for s in (1, -1): c.pipe('iron', at((x+.05, 0, .640), (x+.05, *e.bp(s, -.055, .60))), .009, 5, 1)
c.cyl('blue', 1.625, .43, 90, .052, .20, 'out', 14); c.cyl('steel', 1.625, .54, 90, .044, .03, 'out', 14); c.cyl('steel', 1.625, .315, 90, .040, .04, 'out', 12)      # upright generator
kbox(c, 'cast', c.frame(1.60, .06, 90), (.26, .30, .055), .012); c.cyl('steel', 1.635, 0, 90, .070, .03, 'along', 16)
c.cyl('cast', 1.62, *sq(0, -.20), .072, .10, 'along', 16); c.cyl('cast', 1.42, *sq(0, -.335), .058, .030, 'out', 14); c.cyl('steel', 1.42, *sq(0, -.352), .050, .012, 'out', 14)      # water pump, oil strainer
c.pipe('copper', at((1.30, .15, -.12), (1.05, .185, -.06), (.62, .185, -.05), (.51, .13, -.04)), .009, 5, 2); c.cyl('brass', .62, *sq(-.17, -.07), .020, .05, 'along', 8)

# ---- shown without the cowl: exhaust stubs and the DH-4's wooden engine bearers
b, by = Mesh(L), Mesh(L); PORT = e.bp(1, .10, .555)
for s in (1, -1):
    for x in e.cyl:
        P = at((x, s*(PORT[0]-.015), PORT[1]), (x+.02, s*(PORT[0]+.10), PORT[1]-.030), (x+.06, s*(PORT[0]+.24), PORT[1]-.075)); b.pipe('iron', P, .026, 9, 1); t = (b.p(*P[2])-b.p(*P[1])).normalized()
        n = t.orthogonal().normalized(); k = t.cross(n); b.quad([b.p(*P[2])+(n*math.cos(i)+k*math.sin(i))*.0255+t*.0005 for i in (2*math.pi*j/9 for j in range(9))], [b.sw('black', .5, .5)]*9)
        kbox(b, 'iron', bank(b, x, s, .108, .555), (.010, .066, .070), .003)
    block(by, .46, L, [(s*.215, -.105), (s*.215, -.014), (s*.285, -.014), (s*.285, -.105)], ASH)
    for k in range(7): b.cyl('steel', e.x0+.054+.168*k, *sq(s*.268, .018), .010, .016, 'out', 6) if k < 6 else None
    b.pipe('black', at((L-.03, s*.25, -.42), (1.20, s*.25, -.115)), .015, 7, 1); b.pipe('black', at((L-.03, s*.25, -.42), (L-.03, s*.25, -.10)), .015, 7, 1)
    b.box('iron', L-.03, *sq(s*.25, -.43), (.09, .06, .06), .008); kbox(b, 'iron', b.frame(L-.03, 0, 90)@M.Translation((s*.25, -.06, 0)), (.086, .10, .06), .006); kbox(b, 'iron', b.frame(1.20, 0, 90)@M.Translation((s*.25, -.112, 0)), (.08, .02, .09), .004)
b.pipe('black', at((L-.03, .25, -.42), (L-.03, -.25, -.42)), .013, 6, 1)
block(by, .47, .53, [(.285, -.185), (.285, -.106), (-.285, -.106), (-.285, -.185)], ASH); block(by, 1.88, 1.96, [(.215, -.105), (.215, -.020), (-.215, -.020), (-.215, -.105)], ASH)

# ---- cowl: tall flat radiator with shutters in front, slim body, round 1.25 m flat end
ZE, RE, MID = .14, .625, .25                             # centre and radius of the flat end; height of the widest place
def ease(t): t = min(1, max(0, t)); return t*t*(3-2*t)
def lerp(a, b, t): return a+(b-a)*t
def sec(w, top, low, mid=MID, nt=3.2, nb=5., n=48):      # arched on top, nearly square below
    P = []
    for j in range(n):
        t = 2*math.pi*j/n; co, si = math.cos(t), math.sin(t); k = 2/(nt if si > 0 else nb); P.append((math.copysign(abs(co)**k, co)*w, mid+math.copysign(abs(si)**k, si)*((top-mid) if si > 0 else (mid-low))))
    return P
HOOD = (.412, .775, -.485)
def edge(x, u, g):                                       # half width of the skin g(x) at the height u
    P = [p for p in g(x) if p[0] >= 0]; P.sort(key=lambda p: p[1])
    for (a0, h0), (a1, h1) in zip(P, P[1:]):
        if h0 <= u <= h1 and h1 > h0: return a0+(a1-a0)*(u-h0)/(h1-h0)
    return max(p[0] for p in P)
def paintskin(w, X, g, v, n=48):                         # wraps the paint sheet once around
    for (x0, v0), (x1, v1) in zip(zip(X, v), zip(X[1:], v[1:])):
        A, B = g(x0), g(x1); a, z = w.bv('paint', v0), w.bv('paint', v1)
        for j in range(n): k = (j+1) % n; w.quad([pt(w, x0, *A[j]), pt(w, x1, *B[j]), pt(w, x1, *B[k]), pt(w, x0, *A[k])], [(.25+j/n, a), (.25+j/n, z), (.25+(j+1)/n, z), (.25+(j+1)/n, a)])
SHELL = [(.352, -.058), (.318, -.050), (.303, -.030), (.306, -.008), (.330, .006), (.44, .012), (.545, .012)]              # radiator shell: (x, how far outside the hood)
grow = lambda o: sec(HOOD[0]+o, HOOD[1]+o, HOOD[2]-o)
def front(w, wy, g):
    v = [.02, .05, .08, .11, .14, .30, .45]
    for (x0, o0), (x1, o1), v0, v1 in zip(SHELL, SHELL[1:], v, v[1:]): paintskin(w, [x0, x1], lambda x: grow(o0 if x == x0 else o1), [v0, v1])
    A, B = grow(.012), grow(-.002)
    for j in range(48): k = (j+1) % 48; w.quad([pt(w, .545, *p) for p in (A[j], B[j], B[k], A[k])], [w.sw('iron', .5, .5)]*4)      # step down behind the radiator
    cap(wy, .350, grow(-.052), CORE)
    I = lambda u: edge(0, u, lambda x: grow(-.056)); z = HOOD[2]+.082; N = 25; st = (HOOD[1]-.075-z)/(N-1)
    for i in range(N):                                   # shutters
        u = z+st*i; a = min(I(u-.014), I(u+.014))-.004
        P = [pt(w, *q) for q in ((.336, a, u+.013), (.336, -a, u+.013), (.316, -a, u-.011), (.316, a, u-.011))]; T = [(0, w.bv('steel', .1)), (.35, w.bv('steel', .1)), (.35, w.bv('steel', .2)), (0, w.bv('steel', .2))]
        w.quad(P, T); w.quad(P[::-1], T[::-1])
    for s in (1, -1): w.pipe('white', at((.313, s*.275, z), (.313, s*.275, HOOD[1]-.115)), .009, 6, 1)
    w.cyl('brass', .43, *sq(0, HOOD[1]+.018), .036, .030, 'out', 14); w.cyl('black', .43, *sq(0, HOOD[1]+.034), .026, .014, 'out', 10)      # filler cap
    for x in (.350, .535):
        P = [(x, *p) for p in grow(.0125)]; [w.cyl('iron', x, *sq(*p[1:]), .005, .005, 'out', 5) for p in P[::2]]
    # exhaust: a dark slot over the ports and a pipe that collects six cylinders on each side
    lo, hi = PORT[1]-.075, PORT[1]+.045; X = [.575, .60]+[.60+.94*i/8 for i in range(1, 9)]+[1.565]
    for s in (1, -1):
        O = lambda x, u, o: (s*(edge(x, u, g)+o), u)
        skin(w, [(x, [O(x, lerp(PORT[1]-.015, lo, q), .003), O(x, PORT[1]-.015, .004), O(x, lerp(PORT[1]-.015, hi, q), .003)]) for x, q in zip(X, [.4]+[1]*9+[.4])], flat('black'))
        for u in (lo, hi): w.pipe('iron', at(*[(x, *O(x, u, .002)) for x in X]), .005, 4, 1)
        path = [(e.cyl[0]-.045, s*(edge(.6, PORT[1]-.02, g)-.02), PORT[1]-.012)]; far = 0
        for i in range(9): x = .64+.135*i; far = max(far, edge(x, PORT[1]-.02-.055*i/8, g)+.036); path.append((x, s*far, PORT[1]-.015-.055*i/8))
        path.append((1.86, s*(far+.012), PORT[1]-.080)); w.pipe('iron', at(*path), .043, 12, 1)
        for x in e.cyl: w.pipe('iron', at((x, s*(PORT[0]+.02), PORT[1]), (x+.02, s*(edge(x, PORT[1], g)+.02), PORT[1]-.012)), .028, 8, 1)
        d = V(path[-1])-V(path[-2]); d.normalize(); q = V(path[-1])+d*.0008; R = [pt(w, q.x, q.y+.040*math.cos(i), q.z+.040*math.sin(i)) for i in (2*math.pi*j/12 for j in range(12))]
        w.quad(R if (R[1]-R[0]).cross(R[2]-R[0]).z < 0 else R[::-1], [w.sw('black', .5, .5)]*12)
        kbox(w, 'paint', w.frame(1.02, 0, 90)@M.Translation((s*(edge(1.02, .08, g)+.004), .08, 0)), (.014, .30, .52), .006)                  # access panel
flare_t = lambda x: ease((x-1.18)/(L-1.18))
def flare(x):
    t = flare_t(x); return sec(lerp(HOOD[0], RE, t), lerp(HOOD[1], ZE+RE, t), lerp(HOOD[2], ZE-RE, t), lerp(MID, ZE, t), lerp(3.2, 2, t**2), lerp(5, 2, t))
X = [.545, .80, 1.02, 1.18, 1.32, 1.46, 1.60, 1.74, 1.88, L]; wy = Mesh(L); front(Mesh(L), wy, flare)      # the radiator core of the nacelles
# the standard look: the DH-4's own sections and picture (ww1_cowl.py, ww1_cowl_sheet.py)
TC, w, wt = wc.TALL, wc.Skin(L), Mesh(L); shell = [(.290, -.052), (.252, -.045), (.237, -.028), (.240, -.008), (.262, .006), (.340, .010), (.420, .012), (.472, .012)]
for (x0, o0), (x1, o1) in zip(shell, shell[1:]): TC.band(w, x0, TC.grown(max(TC.x0, x0), o0), x1, TC.grown(max(TC.x0, x1), o1), .30 if x1 < .26 else None)
X = [.472, .62, .80, 1.00, 1.20, 1.38, 1.488, 1.515, 1.555, 1.585, TC.xf]; TC.band(w, .472, TC.grown(.472, .012), .4721, TC.ring(.472)); TC.wrap(w, X+[TC.xf+(L-TC.xf)*i/8 for i in range(1, 9)], TC.flare); TC.end(w); core = TC.grown(.235, -.052); cap(wt, .288, core, CORE)
def within(u): P = sorted((p for p in core if p[0] >= 0), key=lambda p: p[1]); return max(.02, next((a+(b-a)*(u-h)/max(1e-9, k-h) for (a, h), (b, k) in zip(P, P[1:]) if h <= u <= k), .02))
z0_, z1_ = min(p[1] for p in core)+.03, max(p[1] for p in core)-.03; N_ = 26
for i in range(N_): u = z0_+(z1_-z0_)*i/(N_-1); a = min(within(u-.014), within(u+.014))-.004; w.plate('steel', [(.272, a, u+.013), (.272, -a, u+.013), (.252, -a, u-.011), (.252, a, u-.011)])      # shutters
for s in (1, -1): w.pipe('steel', at((.249, s*.262, z0_), (.249, s*.262, z1_-.05)), .009, 6, 1)
w.cyl('brass', .345, *sq(0, TC.half(.345)[24][1]+.022), .036, .034, 'out', 14); w.cyl('black', .345, *sq(0, TC.half(.345)[24][1]+.040), .026, .014, 'out', 10)
for s in (1, -1):                                        # exhaust manifold on each side
    o = lambda x, u: s*(TC.reach(x, u)+.036); path = [(e.cyl[0]-.075, s*(TC.reach(.5, .455)-.02), .455), (e.cyl[0]-.03, o(.55, .455), .455)]+[(x, o(x, .45), .455-.040*(x-.55)) for x in (.80, 1.05, 1.30, 1.55)]+[(1.82, o(1.6, .40), .395)]; w.pipe('iron', at(*path), .040, 12, 2)
    for x in e.cyl: w.pipe('iron', at((x, s*(PORT[0]+.02), PORT[1]), (x+.02, o(x, .45), .455)), .028, 8, 1)
    d = V(path[-1])-V(path[-2]); d.normalize(); q = V(path[-1])+d*.0008; w.plate('black', [(q.x, q.y+.037*math.cos(i), q.z+.037*math.sin(i)) for i in (2*math.pi*j/12 for j in range(12))], (0, 0, -1))
    for k in range(4):                                   # scoops low on each side
        x, u = .66+.17*k, -.42; c0, c1 = TC.reach(x, u), TC.reach(x+.11, u); h_ = .034; P = [(x, s*(c0+h_), u-h_), (x, s*(c0+h_), u+h_), (x+.11, s*(c1-.002), u+h_), (x+.11, s*(c1-.002), u-h_)]; w.plate('paint', P, (s, 0, 0))
        for v_ in (u-h_, u+h_): w.plate('paint', [(x, s*(c0-.01), v_), (x, s*(c0+h_), v_), (x+.11, s*(c1-.002), v_)])
        w.plate('dark', [(x+.004, s*(c0-.002), u-h_), (x+.004, s*(c0+h_-.002), u-h_), (x+.004, s*(c0+h_-.002), u+h_), (x+.004, s*(c0-.002), u+h_)], (0, 0, 1))
def bolts_out(m, x, g):
    for p in g(x)[::2]: m.cyl('iron', x, *sq(*p), .006, .006, 'out', 6)

# ---- nacelles: the same front with a long tail, to hang on a wing
def nacelle(lift):
    """lift = height of the tail tip: .60 keeps the top nearly straight and sweeps the belly up, .145 is straight."""
    m = Mesh(L)
    def g(x):
        t = max(0, (x-1.62)/(TAIL-1.62)); h = math.sqrt(max(0, 1-t**2.2))*(1-.10*t); cz = (HOOD[1]+HOOD[2])/2; z = lerp(cz, lift, ease(t)*.35+.65*t**1.5); q = min(1, 1.5*t)
        return sec(HOOD[0]*h, z+(HOOD[1]-cz)*h, z-(cz-HOOD[2])*h, z+(MID-cz)*h, lerp(3.2, 2, q), lerp(5, 2, q))
    front(m, Mesh(L), g); X = [.545, .80, 1.05, 1.34, 1.62, 1.80, 1.98, 2.20, 2.46, 2.70]; paintskin(m, X, g, [.45]+[i/8 for i in range(9)]); X = [2.70, 2.94, 3.18, 3.40, 3.60, 3.76, 3.87, 3.93, TAIL-.0001]; paintskin(m, X, g, [.72+.25*i/8 for i in range(9)]); return m, g
n, ring1 = nacelle(.60); z_, ring0 = nacelle(.145)

# ---- propeller
h, w0 = Mesh(L), Mesh(L)
h.lathe('steel', [(-.012, 0), (-.012, .030), (.004, .034), (.004, .050), (.012, .052), (.012, .108), (.024, .112)], 24)
for k in range(8): t = 45*k; h.cyl('iron', .006, .084, t, .013, .018, 'along', 6)
h.cyl('black', -.002, 0, 90, .046, .036, 'along', 8)
h.lathe('steel', [(.222, .112), (.236, .108), (.238, .050)], 24)
u0, u1, v0, v1 = WOOD                                    # boss between the hub plates
for (x0, r0), (x1, r1), a, z in (((.024, .108), (.030, .118), 0, .08), ((.030, .118), (.216, .118), .08, .92), ((.216, .118), (.222, .108), .92, 1)):
    for j in range(24):
        t0, t1 = 360*j/24, 360*(j+1)/24; f = lambda i: u0+(u1-u0)*abs((i/12) % 2-1); W = lambda q: v0+(v1-v0)*q
        w0.quad([w0.p(x0, r0, t0), w0.p(x1, r1, t0), w0.p(x1, r1, t1), w0.p(x0, r0, t1)], [(f(j), W(a)), (f(j), W(z)), (f(j+1), W(z)), (f(j+1), W(a))])
p = Mesh(L); pitch = lambda r: math.degrees(math.atan(2.13/(2*math.pi*r)))
blades(p, XP, RP, 2, [(r, ch, t, q or pitch(r)) for r, ch, t, q in ((.04, .175, .150, 12), (.14, .160, .142, 26), (.24, .172, .112, 42), (.36, .200, .084, 0), (.52, .232, .060, 0), (.72, .256, .042, 0), (.92, .266, .030, 0),
    (1.10, .262, .022, 0), (1.24, .246, .017, 0), (1.34, .212, .013, 0), (1.40, .166, .010, 0), (1.432, .112, .008, 0), (RP, .040, .006, 0))], tex=(.501, .999, 513, 641, 126))
q = Mesh(L); disc(q, XP, RP, tex=(256, 768, 249.856))

O = {}
for m, k in ((c, 'Core'), (b, 'Bare'), (w, 'Cowl'), (n, 'AltCowl'), (z_, 'StraightCowl')): O[k] = m.obj(k, wc.material() if k == 'Cowl' else mat, root)
O['Cylinders'] = y.obj('Cylinders', mymat, root); O['BareWood'] = by.obj('BareWood', mymat, O['Bare'])
O['CowlRad'] = wt.obj('CowlRad', mymat, O['Cowl']); O['AltRad'] = wy.obj('AltRad', mymat, O['AltCowl']); O['StraightRad'] = wy.obj('StraightRad', mymat, O['StraightCowl'])
hold = empty('PropAnim', parent=root); spin = empty('PropSpin', parent=hold)
for m, k, t in ((h, 'Hub', mat), (w0, 'Boss', mymat), (p, 'Blades', mymat), (q, 'Blur', blurmat)): O[k] = m.obj(k, t, spin)
for k, o in O.items(): print(k, len(o.data.polygons), 'tris')
for k, m in (('Core', c), ('Cylinders', y)):             # everything always shown must fit inside the cowl
    out = {(round(L/2-v.z, 1), round(v.x, 2), round(v.y, 2)) for v in m.v if L/2-v.z > .36 and not (HOOD[2] < v.y < HOOD[1] and all(abs(v.x) < edge(L/2-v.z, v.y, g)-.003 for g in (ring0, ring1)))}; print('sticks out', k, len(out), sorted(out)[:20])
print('sticks out of Cowl', TC.outside((c, y), .30))
# attachment surfaces. The propeller blades have none, so they cannot hit anything.
R = lambda f, *X, n=16: [pt(c, x, *p) for x in X for p in f(x)[::48//n]]
hull(O['Core'], 'CoreHull1', [(-.01, .05), (.01, .108), (.236, .108)], L, 14)
eng = [e.bp(s, *a) for s in (1, -1) for a in ((.10, .555), (.03, .72), (-.04, .775))]+[(s*.285, -.014) for s in (1, -1)]+[(s*.285, -.105) for s in (1, -1)]
hull(O['Bare'], 'BareHull1', [pt(c, x, *a) for x in (.50, 1.60) for a in eng+[(.07, -.30), (-.07, -.30)][:2*(x > 1)]], L); hull(O['Bare'], 'BareHull2', [pt(c, x, *a) for x in (1.60, L) for a in ((.285, -.014), (-.285, -.014), (.27, -.42), (-.27, -.42))], L)
for o, k, g in (('Cowl', 'CowlHull', flare), ('AltCowl', 'AltHull', ring1), ('StraightCowl', 'StraightHull', ring0)):
    if o == 'Cowl': Rc = lambda *X: [pt(c, x, *p) for x in X for p in TC.flare(x)[::2]]; hull(O[o], k+'1', Rc(.236, .30, .80, 1.488), L); hull(O[o], k+'2', Rc(1.52, 1.75, L), L); continue
    hull(O[o], k+'1', [pt(c, x, *a) for x, q in ((.303, -.03), (.33, .006), (.545, .012), (1.18, 0)) for a in grow(q)[::3]], L)
    hull(O[o], k+'2', R(g, 1.18, 1.62, 2.08, 2.70), L); hull(O[o], k+'3', R(g, 2.70, 3.18, 3.60, 3.87, TAIL-.0001), L)
for s in (1, -1): empty('exhaustTransform', (s*.50, PORT[1]-.08, L/2-1.80), 180, root)
f = sys.argv[1]+'/liberty.mu'; finish(root, L, f, XP)
animate(f, 'liberty')
