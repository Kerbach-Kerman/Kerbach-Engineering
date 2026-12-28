"""Mercedes D.IIIa, the Albatros D.Va's upright straight six, with its two-blade wooden propeller and round spinner. Usage: python mercedes_d3a.py OUTDIR
Needs kerbach_mercedes.png (mercedes_sheet.py) next to the shared sheet. the tip of the spinner is at x = .07; the propeller sits straight on the crankshaft.
Engine 1.65 m long, 0.49 m wide, 1.07 m high; propeller 2.78 m across with 2.05 m pitch. x = 2.05 is the firewall. Points are (x, side, up), side + = left.
The cylinders stand out of a long opening in the top of the cowl, as on the aircraft. Exhaust on the right, carburettor on the left.
A fifth look is the Fokker D.VII's nose, with its square radiator (kerbach_mercedes_grille.png from mercedes_grille_sheet.py) and a bare propeller hub:
objects ExtraCowl, Radiator and PlainHub, shown instead of Cowl and Hub."""
import sys
from v12kit import *
import ww1_cowl as wc
L, XP, RP, RS, XT, XS = 2.05, .27, 1.39, .330, .07, .365  # length, propeller, spinner radius, its tip and its back
MOVE = .08                                               # the engine is described where it first stood and moved forward by this, to its place in the Albatros
root, mat = start('mercedes_d3a'); mymat = own_mat('kerbach_mercedes', 'KSP/Specular', 'kerbach_mercedes'); blurmat = own_mat('kerbach_mercedes_blur', 'KSP/Alpha/Translucent', 'kerbach_mercedes')
CYL = [.72+.187*i for i in range(6)]
JACKET, CASE, SUMP, SPRING, PIPE, CAM = (0, 128), own(128, 256), own(512, 592, 512), (592, 640), own(640, 704, 512), own(832, 896, 512)
NOSE, END, TOP = own(704, 832, 512, 640), own(704, 832, 640, 768), own(704, 832, 768, 896)

# ---- always shown, on the engine's own picture: crankcase, cylinders, valve springs, camshaft, exhaust
y = Mesh(L)
def post(m, x, s, pts, rows, seg=16, u=(0, 1)):           # upright lathe: pts = (height, radius)
    d = [0]
    for p, q in zip(pts, pts[1:]): d.append(d[-1]+math.dist(p, q))
    W = lambda k: rv(rows[0]+1+(rows[1]-rows[0]-2)*d[k]/d[-1]); U = lambda j: u[0]+(u[1]-u[0])*j/seg
    P = lambda k, j: pt(m, x+pts[k][1]*math.sin(2*math.pi*j/seg), s+pts[k][1]*math.cos(2*math.pi*j/seg), pts[k][0])
    for i in range(len(pts)-1):
        for j in range(seg): m.quad([P(i, j), P(i, j+1), P(i+1, j+1), P(i+1, j)], [(U(j), W(i)), (U(j+1), W(i)), (U(j+1), W(i+1)), (U(j), W(i+1))])
def top(m, x, s, z, r, uv, seg=16):
    q = [(math.cos(2*math.pi*j/seg), math.sin(2*math.pi*j/seg)) for j in range(seg)]
    P = [pt(m, x+r*b, s+r*a, z) for a, b in q]; T = [(uv[0]+(uv[1]-uv[0])*(.5+.5*b), uv[2]+(uv[3]-uv[2])*(.5+.5*a)) for a, b in q]
    if (P[1]-P[0]).cross(P[2]-P[1]).y < 0: P.reverse(); T.reverse()
    m.quad(P, T)
def tube(m, pts, rad, uv, seg=10, smooth=4):              # pipe on the engine's own picture through (x, side, up); rad = one radius or one per point
    P = [pt(m, *p) for p in pts]; path = [P[0]]
    for a, b, c in zip(P, P[1:], P[2:]):
        k = min(.45, .07/min((a-b).length, (c-b).length)); p, q = b.lerp(a, k), b.lerp(c, k); path += [p.lerp(b, t).lerp(b.lerp(q, t), t) for t in (i/smooth for i in range(smooth+1))]
    path.append(P[-1]); R = []; nn = None
    for i, o in enumerate(path):
        t = (path[min(i+1, len(path)-1)]-path[max(i-1, 0)]).normalized(); nn = t.orthogonal().normalized() if nn is None else (nn-t*nn.dot(t)).normalized(); b = t.cross(nn)
        R.append([o+(nn*math.cos(w)+b*math.sin(w))*rad for w in (2*math.pi*j/seg for j in range(seg))])
    U = lambda i: uv[0]+(uv[1]-uv[0])*i/(len(R)-1); W = lambda j: uv[2]+(uv[3]-uv[2])*j/seg
    for i in range(len(R)-1):
        for j in range(seg): k = (j+1) % seg; m.quad([R[i][j], R[i][k], R[i+1][k], R[i+1][j]], [(U(i), W(j)), (U(i), W(j+1)), (U(i+1), W(j+1)), (U(i+1), W(j))])
    return R, path
XC0, XC1 = .57, 1.83; UP_, LOW = [(.10, .200), (.185, .165), (.232, .035), (.245, .022), (.245, -.022)], [(.245, -.022), (.205, -.045), (.180, -.190), (.110, -.285)]
for s in (1, -1):
    H = [(s*a, u) for a, u in UP_]; skin(y, [(XC0, H), (XC1, H)], CASE if s > 0 else (CASE[1], CASE[0])+CASE[2:])
skin(y, [(XC0, [(.10, .2), (-.10, .2)]), (XC1, [(.10, .2), (-.10, .2)])], SUMP)
def pan(f): return [(s*a, -.022+(u+.022)*f) for s, P in ((1, LOW), (-1, LOW[::-1])) for a, u in P]
SH = [(XC0, .62), (.72, .85), (1.10, 1), (1.62, 1), (XC1, .80)]; skin(y, [(x, pan(f)) for x, f in SH], SUMP)
for x, f, fr in ((XC0, SH[0][1], True), (XC1, SH[-1][1], False)): cap(y, x, [(a, u) for a, u in UP_]+pan(f)[1:-1]+[(-a, u) for a, u in UP_[::-1]], END, fr)
y_ = [(.175*math.cos(t), .175*math.sin(t)) for t in (2*math.pi*j/28 for j in range(28))]                                   # round cover round the crankshaft
skin(y, [(.525, [(a*.93, u*.93) for a, u in y_]), (.54, y_), (.572, y_)], SUMP, True); cap(y, .525, [(a*.93, u*.93) for a, u in y_], NOSE)
for x in CYL:
    post(y, x, 0, [(.198, .100), (.212, .100), (.214, .074), (.250, .074), (.262, .087), (.598, .087), (.622, .080), (.640, .060)], JACKET, 20); top(y, x, 0, .640, .060, TOP, 20)
    for s in (1, -1):
        post(y, x, s*.052, [(.615, .030), (.655, .028)], JACKET, 10, (.1, .4)); post(y, x, s*.066, [(.645, .021), (.712, .021)], SPRING, 10, (.55, .7)); top(y, x, s*.066, .713, .024, TOP, 10)
skin(y, [(.655, [(.033*math.cos(t), .690+.033*math.sin(t)) for t in (2*math.pi*j/14 for j in range(14))]), (1.76, [(.033*math.cos(t), .690+.033*math.sin(t)) for t in (2*math.pi*j/14 for j in range(14))])], CAM, True)
# exhaust: six curved stubs into one pipe on the right that sweeps up and out behind the last cylinder
EX = (-.195, .600)
for x in CYL: tube(y, [(x, -.060, .560), (x+.004, -.130, .566), (x+.045, EX[0]+.02, EX[1]-.012), (x+.085, *EX)], .030, PIPE, 10, 3)
R, path = tube(y, [(CYL[0]+.028, *EX), (1.72, *EX), (1.86, -.215, .625), (2.06, -.265, .660)], .042, PIPE, 12)
u, v = PIPE[0]+.004, (PIPE[2]+PIPE[3])/2; y.quad(R[0][::-1], [(u, v)]*12)
y.quad([path[-1]+(p-path[-1])*.9-(path[-1]-path[-2]).normalized()*.006 for p in R[-1]], [(.52, rv(668))]*12)

# ---- always shown, on the shared sheet
c = Mesh(L)
c.lathe('steel', [(.19, 0), (.19, .030), (.36, .032), (.485, .040)], 14); c.lathe('steel', [(.36, .032), (.36, .105), (.375, .105), (.376, .034)], 20)
for x, s in [(x, s) for x in (CYL[0]-.095, *[q+.0935 for q in CYL]) for s in (1, -1)]:                                     # webs and studs of the crankcase
    if x < XC1: c.box('alu', x, *sq(s*.195, .085), (.13, .045, .018), .006, spin=0); c.cyl('steel', x, *sq(s*.078, .206), .012, .022, 'out', 6)
for x in (.66, 1.20, 1.74):
    for s in (1, -1): c.box('alu', x, *sq(s*.262, 0), (.034, .05, .085), .006)                                              # feet on the engine bearers
for a, b in zip(CYL, CYL[1:]): c.pipe('black', at((a+.06, -.066, .335), (b-.06, -.066, .335)), .021, 8, 1); c.pipe('black', at((a+.05, 0, .585), (b-.05, 0, .585)), .024, 8, 1); c.cyl('iron', (a+b)/2, *sq(-.066, .335), .027, .034, 'along', 8)
for x in CYL:                                                                                                              # rockers, camshaft boxes, plugs
    c.box('black', x, *sq(0, .722), (.072, .045, .078), .008); c.cyl('black', x, *sq(0, .752), .016, .014, 'out', 8)
    for s in (1, -1): c.box('iron', x, *sq(s*.052, .726), (.05, .014, .020), .004); c.cyl('brass', x+.035, *sq(s*.098, .505), .009, .045, 'out', 6)
def horizontal(m, sw, x, s0, s1, up, r, seg=10): m.pipe(sw, at((x, s0, up), (x, s1, up)), r, seg, 1)
c.lathe('alu', [(1.745, 0), (1.745, .050), (1.765, .066), (1.835, .066), (1.855, .045), (1.857, 0)], 18, at=off(c, .690)); c.lathe('alu', [(.590, 0), (.592, .040), (.66, .044), (.668, .030)], 16, at=off(c, .690))
c.pipe('iron', at((1.80, 0, .635), (1.80, 0, .17)), .023, 10, 1); c.cyl('alu', 1.80, *sq(0, .225), .036, .05, 'out', 12)                                 # upright shaft to the camshaft
c.box('alu', 1.875, *sq(0, .06), (.27, .24, .10), .02); c.lathe('steel', [(1.92, .07), (1.945, .065), (1.96, .03), (1.975, 0)], 18)                           # gear case behind
for s in (1, -1): c.cyl('black', 1.905, *sq(s*.150, .155), .048, .13, 'along', 14); c.cyl('brass', 1.835, *sq(s*.150, .155), .034, .02, 'along', 12); c.box('steel', 1.905, *sq(s*.150, .100), (.10, .02, .10), .004)
c.cyl('alu', 1.86, *sq(0, -.13), .060, .07, 'along', 16); c.pipe('iron', at((1.88, 0, -.13), (1.97, -.02, -.13), (1.97, -.13, -.02), (1.93, -.135, .28), (1.74, -.10, .335), (1.70, -.06, .335)), .020, 8)      # coolant pump and its pipe
c.pipe('black', at((CYL[0]-.06, 0, .575), (.600, -.02, .565), (.575, -.075, .50), (.565, -.120, .30)), .026, 10); c.cyl('brass', .565, *sq(-.12, .295), .030, .02, 'out', 10)
# intake side: two branches meeting in the carburettor on the left
for x in CYL: horizontal(c, 'black', x, .055, .150, .560, .028)
XB = 1.19
for a, b, w in ((CYL[0]-.02, CYL[2], -.055), (CYL[5]+.02, CYL[3], .055)): c.pipe('black', at((a, .150, .560), (b, .150, .560), (XB+w, .155, .515), (XB+w, .165, .385)), .036, 10); c.cyl('iron', XB+w, *sq(.165, .385), .044, .02, 'along', 10)
for a in (CYL[0]-.02, CYL[5]+.02): c.cyl('black', a, *sq(.150, .560), .037, .012, 'along', 12)
def upright(m, sw, x, s, z0, z1, r, seg=14):               # capped cylinder standing straight up
    bm = bmesh.new(); h = (z1-z0)/2; bv = min(.008, r*.3); rings = [[bm.verts.new((q*math.cos(t), z, q*math.sin(t))) for t in (2*math.pi*j/seg for j in range(seg))] for z, q in ((-h, r-bv), (-h+bv, r), (h-bv, r), (h, r-bv))]
    for A, B in zip(rings, rings[1:]):
        for j in range(seg): bm.faces.new((A[j], B[j], B[(j+1) % seg], A[(j+1) % seg]))
    bm.faces.new(rings[0]); bm.faces.new(rings[-1][::-1]); m.add(bm, sw, M.Translation(pt(m, x, s, (z0+z1)/2)))
def brick(m, band, x, s, z, size, bev=.008):               # box square to the aircraft: size = (across, up, along)
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=size, verts=bm.verts); bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bev, segments=1, affect='EDGES'); m.add(bm, band, M.Translation(pt(m, x, s, z)))
brick(c, 'alu', XB, .160, .335, (.085, .115, .185), .016); upright(c, 'white', XB, .178, .215, .30, .036); brick(c, 'steel', XB, .160, .396, (.09, .012, .20), .004)
for d in (-.035, .040): upright(c, 'brass', XB+d, .238, .200, .315, .032); upright(c, 'iron', XB+d, .238, .245, .258, .034); upright(c, 'copper', XB+d, .238, .188, .204, .013, 8)
for s in (1, -1):                                          # ignition: a tube along each side, one lead to every plug
    c.pipe('iron', at((CYL[0], s*.118, .462), (1.76, s*.118, .462), (1.87, s*.150, .36), (1.885, s*.150, .20)), .011, 6)
    for x in CYL: c.pipe('black', at((x-.01, s*.118, .462), (x+.030, s*.140, .495), (x+.035, s*.122, .507)), .005, 5, 2)
c.pipe('copper', at((1.02, .245, .11), (1.05, .262, .19), (XB-.035, .24, .19)), .007, 5); c.pipe('copper', at((1.70, .20, .15), (1.86, .235, .05), (2.03, .22, .05)), .009, 5)
upright(c, 'brass', 1.03, .118, .235, .30, .020, 10); upright(c, 'copper', 1.03, .118, .30, .33, .012, 8)                                                   # crankcase breather
# ---- shown without the cowl: engine bearers and mount
b = Mesh(L)
for s in (1, -1):
    b.add((lambda bm: (bmesh.ops.create_cube(bm, size=1), bmesh.ops.scale(bm, vec=(.055, .062, L-.60-.02), verts=bm.verts), bm)[-1])(bmesh.new()), 'cast', M.Translation(pt(b, (.60+L-.02)/2, s*.268, -.055)))
    for x in (.66, 1.20, 1.74): b.cyl('steel', x, *sq(s*.275, .032), .012, .03, 'out', 6)
    b.pipe('black', at((1.25, s*.268, -.09), (2.02, s*.268, -.36)), .016, 7, 1); b.pipe('black', at((2.02, s*.268, -.05), (2.02, s*.268, -.38)), .016, 7, 1); b.pipe('black', at((1.80, s*.268, -.05), (2.02, s*.30, .26)), .014, 7, 1); brick(b, 'iron', 2.03, s*.268, -.38, (.08, .08, .03)); brick(b, 'iron', 2.03, s*.30, .27, (.07, .07, .03))
b.pipe('black', at((2.02, .268, -.055), (2.02, -.268, -.055)), .016, 7, 1); b.pipe('black', at((2.02, .30, .27), (2.02, -.30, .27)), .014, 7, 1)

for m_ in (c, y): wc.move(m_, MOVE)
wc.move(b, MOVE, 1.92)
# ---- nacelles' cowl: takes the spinner's round shape back; long opening along the top for the cylinders. The Albatros's own cowl follows below
ZE, RE, WO, XO = -.12, .625, .210, (.47, 1.80)           # centre and radius of the flat end, half width and ends of the opening
def ease(t): t = min(1, max(0, t)); return t*t*(3-2*t)
def lerp(a, b, t): return a+(b-a)*t
X0 = XS+.008; NB, NT = 42, 6                             # points round the body and across the top
def shape(x): t = max(0, (x-X0)/(L-X0)); return lerp(RS, RE, .62*t**.8+.38*ease(t)), ZE*ease(t*1.05)                       # radius and height of the middle
def section(cx):                                         # cx(x) -> half width, half height, middle. Body from the left edge of the opening round below to the right edge, then the top
    w, h, z = cx; a0 = math.acos(min(.97, WO/w)); A = [a0-(math.pi+2*a0)*j/NB for j in range(NB+1)]; T = [math.pi-a0-(math.pi-2*a0)*j/NT for j in range(NT+1)]
    f = lambda a: (w*math.cos(a), z+h*math.sin(a)); return [f(a) for a in A], [f(a) for a in T]
def paintskin(w, X, sec, v, hole=None):
    for (x0, v0), (x1, v1) in zip(zip(X, v), zip(X[1:], v[1:])):
        A, B = section(sec(x0)), section(sec(x1)); p, q = w.bv('paint', v0), w.bv('paint', v1); N = NB+NT
        for part, (P, Q) in enumerate(zip(A, B)):
            if part and hole and hole[0]-1e-6 <= x0 and x1 <= hole[1]+1e-6: continue
            for j in range(len(P)-1):
                k = j+part*NB; F4 = [pt(w, x0, *P[j]), pt(w, x1, *Q[j]), pt(w, x1, *Q[j+1]), pt(w, x0, *P[j+1])]; T = [(.25-k/N, p), (.25-k/N, q), (.25-(k+1)/N, q), (.25-(k+1)/N, p)]; w.quad(F4[::-1], T[::-1])
body = lambda x: (shape(x)[0],)*2+(shape(x)[1],)
XB_ = [X0, .42, XO[0], .56, .68, .84, 1.02, 1.22, 1.42, 1.62, XO[1]]
def front(w, sec=body, X=XB_, scale=None):
    paintskin(w, X, sec, [(x-X0)/(L-X0) for x in X], XO); r = RS-.004; cap(w, X0+.001, [(r*math.cos(2*math.pi*j/36), r*math.sin(2*math.pi*j/36)) for j in range(36)], flat('iron'))
    edge = lambda x, s: section(sec(x))[0][0 if s > 0 else -1]; I = [x for x in X if XO[0] <= x <= XO[1]]
    for s in (1, -1):                                    # inner walls of the opening
        for x0, x1 in zip(I, I[1:]):
            (a, u0), (_, u1) = edge(x0, s), edge(x1, s); q = [pt(w, x0, a, u0), pt(w, x1, a, u1), pt(w, x1, a, .03), pt(w, x0, a, .03)]; q = q if (q[1]-q[0]).cross(q[2]-q[1]).x*s < 0 else q[::-1]; w.quad(q, [w.sw('iron', *t) for t in ((.3, .3), (.6, .3), (.6, .6), (.3, .6))])
        w.pipe('iron', at((I[0]-.007, *edge(I[0], s)), *[(x, *edge(x, s)) for x in I[1:-1]], (I[-1]+.007, *edge(I[-1], s))), .007, 5, 1)
    for x, d in ((XO[0], 1), (XO[1], -1)):               # ends of the opening
        T = section(sec(x))[1]; q = [(-WO, .03)]+T+[(WO, .03)]; cap(w, x, q, flat('iron'), d < 0); w.pipe('iron', at(*[(x, *p) for p in T]), .007, 5, 1)
    for i in range(18): a = 360*(i+.5)/18; r_, z = shape(.41); w.cyl('steel', .41, r_-.001, a, .006, .005, 'out', 6)
    for s in (1, -1):                                    # cooling gills low on each side
        for k in range(4):
            x = .74+.09*k; w_, h, z = sec(x); t = math.radians(-58); a, u = s*w_*math.cos(t), z+h*math.sin(t); w.box('paint', x, *sq(a*1.004, u*1.004), (.17, .016, .045), .007); w.box('dark', x+.026, *sq(a*1.0, u*1.0), (.15, .012, .012), .002)
# ---- the Albatros's cowl: its own sections and picture (ww1_cowl.py, ww1_cowl_sheet.py)
SK, w = wc.SHARK, wc.Skin(L); X = [SK.x0, .42, XO[0], .56, .68, .84, 1.02, 1.22, 1.42, 1.62, XO[1]]; SK.wrap(w, X+[XO[1]+(L-XO[1])*i/8 for i in range(1, 9)], SK.flare, XO); SK.end(w)
r = RS-.004; cap(w, SK.x0+.001, [(r*math.cos(2*math.pi*j/36), r*math.sin(2*math.pi*j/36)) for j in range(36)], (*w.sw('iron', .1, .1), *w.sw('iron', .9, .9))[0:1]+(w.sw('iron', .9, .1)[0], w.sw('iron', .1, .9)[1], w.sw('iron', .1, .1)[1]))
lip = lambda x, s: (s*SK.half(x)[20][0], SK.half(x)[20][1]); I = [x for x in X if x >= XO[0]]
for s in (1, -1):                                        # inner walls and rim of the opening
    for x0, x1 in zip(I, I[1:]): (a, u0), (_, u1) = lip(x0, s), lip(x1, s); w.plate('iron', [(x0, a, u0), (x1, a, u1), (x1, a, .03), (x0, a, .03)], (-s, 0, 0))
    w.pipe('iron', at((I[0]-.007, *lip(I[0], s)), *[(x, *lip(x, s)) for x in I[1:-1]], (I[-1]+.007, *lip(I[-1], s))), .007, 5, 1)
for x, d in ((XO[0], -1), (XO[1], 1)): T = [(a, u) for a, u in SK.half(x)[20:]]; T += [(-a, u) for a, u in T[-2::-1]]; w.plate('iron', [(x, *p) for p in [(WO, .03)]+T+[(-WO, .03)]], (0, 0, d)); w.pipe('iron', at(*[(x, *p) for p in T]), .007, 5, 1)

# ---- nacelles: slimmer behind, with a long tail, to hang on a wing
TAIL = 3.75; RN, XM = .50, XO[1]
def nacelle(lift):
    """lift = height of the tail tip: .22 keeps the top nearly level and sweeps the belly up, 0 is straight."""
    def sec(x):
        t = min(1, max(0, (x-X0)/(1.45-X0))); r = lerp(RS, RN, math.sin(math.pi/2*t)); z = -.07*ease(t); q = max(0, (x-XM)/(TAIL-XM)); h = math.sqrt(max(0, 1-q**2.1))*(1-.12*q)
        return max(r*h, WO*1.0001 if x <= XM else r*h), r*h, lerp(z, lift, ease(q)*.35+.65*q**1.5)
    n = Mesh(L); front(n, sec); tail(n, sec); return n, sec
def tail(n, sec):                                        # behind the opening the section is a plain ring
    X = [XM, 2.05, 2.30, 2.55, 2.80, 3.02, 3.22, 3.40, 3.54, 3.65, 3.72, TAIL]; m = NB+NT
    def ring(x):
        w_, h, z = sec(x)
        if x == XM: A = section((w_, h, z)); return A[0]+A[1][1:-1]
        a0 = math.acos(WO/sec(XM)[0]); A = [a0-(math.pi+2*a0)*j/NB for j in range(NB+1)]+[math.pi-a0-(math.pi-2*a0)*j/NT for j in range(1, NT)]; return [(w_*math.cos(a), z+h*math.sin(a)) for a in A]
    for i, (x0, x1) in enumerate(zip(X, X[1:])):
        A, B = ring(x0), ring(x1); f = lambda x: (x-XM)/(2.80-XM) if x1 <= 2.80 else .72+.25*(x-2.80)/(TAIL-2.80); p, q = n.bv('paint', f(x0)), n.bv('paint', f(x1))
        for j in range(m):
            k = (j+1) % m; P = [pt(n, x0, *A[j]), pt(n, x1, *B[j]), pt(n, x1, *B[k]), pt(n, x0, *A[k])]; T = [(.25-j/m, p), (.25-j/m, q), (.25-(j+1)/m, q), (.25-(j+1)/m, p)]
            if x1 == TAIL: P.pop(2); T.pop(2)
            n.quad(P[::-1], T[::-1])
n, ring1 = nacelle(.22); z, ring0 = nacelle(-.03)

# ---- the Fokker D.VII's nose: square radiator shell with a slight prow, flat sides, the same round flat end
FW = [(.50, .355, .640, .360, 4.0), (.555, .364, .637, .390, 4.0), (.625, .368, .632, .410, 4.0), (.72, .385, .590, .450, 3.9), (.84, .402, .565, .490, 3.7), (1.05, .435, .557, .550, 3.3), (1.30, .475, .550, .605, 2.9), (1.55, .520, .540, .655, 2.5), (1.75, .562, .527, .695, 2.25), (1.90, .595, .516, .724, 2.1), (L, RE, ZE+RE, RE-ZE, 2.0)]
FXO, FN = (.555, 1.90), NB+NT                              # ends of the opening, points round
def fdim(x):                                               # half width, top, depth, squareness
    for A, B in zip(FW, FW[1:]):
        if x <= B[0]: return [lerp(a, b, (x-A[0])/(B[0]-A[0])) for a, b in zip(A[1:], B[1:])]
def even(P, n):                                            # n+1 points at equal distances along a line of points
    d = [0]; [d.append(d[-1]+math.dist(a, b)) for a, b in zip(P, P[1:])]; out = []; i = 0
    for k in range(n+1):
        q = d[-1]*k/n
        while i < len(d)-2 and d[i+1] < q: i += 1
        out.append(tuple(lerp(a, b, min(1, (q-d[i])/(d[i+1]-d[i]))) for a, b in zip(P[i], P[i+1])))
    return out
def fsection(x, dim=None, k=1):                            # like section(): body from the left edge of the opening round below, then the top
    W, T_, B_, n = dim or fdim(x); m, H_ = (T_-B_)/2, (T_+B_)/2; a0 = math.acos((WO/W)**(n/2))
    f = lambda a: (k*W*math.copysign(abs(math.cos(a))**(2/n), math.cos(a)), m+(H_-(1-k)*W)*math.copysign(abs(math.sin(a))**(2/n), math.sin(a)))
    return even([f(a0-(math.pi+2*a0)*j/600) for j in range(601)], NB), even([f(math.pi-a0-(math.pi-2*a0)*j/200) for j in range(201)], NT)
def loop_(x, dim=None, k=1): A, T = fsection(x, dim, k); return A+T[1:-1]
prow = lambda s: .388+.074*abs(s)/.35                      # the front is a shallow V, seen from above
fk, rad = Mesh(L), Mesh(L); FRONT = (.348, .632, .315, 4.0)
def band(m, A, B, v0, v1):                                 # skin between two loops of (x, side, up)
    p, q = m.bv('paint', v0), m.bv('paint', v1)
    for j in range(FN): k = (j+1) % FN; m.quad([pt(m, *A[j]), pt(m, *A[k]), pt(m, *B[k]), pt(m, *B[j])], [(.62+.02*math.sin(2*math.pi*j_/FN), w_) for j_, w_ in ((j, p), (j+1, p), (j+1, q), (j, q))])      # plain paint, no rivets
lip = [(prow(s)+.034, s, u) for s, u in loop_(0, FRONT)]; mid_ = [(prow(s)+.010, s, u) for s, u in loop_(0, FRONT, .975)]; face = [(prow(s), s, u) for s, u in loop_(0, FRONT, .925)]
band(fk, face, mid_, .28, .285); band(fk, mid_, lip, .285, .29); band(fk, lip, [(FW[0][0], *p) for p in loop_(FW[0][0])], .29, .31)
for (x0, *_), (x1, *_) in zip(FW, FW[1:]):
    A, B = fsection(x0), fsection(x1); p, q = (fk.bv('paint', (x-FW[0][0])/(L-FW[0][0])) for x in (x0, x1))
    for part, (P, Q) in enumerate(zip(A, B)):
        if part and FXO[0] <= x0 and x1 <= FXO[1]: continue
        for j in range(len(P)-1): k = j+part*NB; fk.quad([pt(fk, x0, *P[j]), pt(fk, x0, *P[j+1]), pt(fk, x1, *Q[j+1]), pt(fk, x1, *Q[j])], [(.25-k/FN, p), (.25-(k+1)/FN, p), (.25-(k+1)/FN, q), (.25-k/FN, q)])
cap(fk, L, loop_(L), (.2, .5, fk.bv('steel', .1), fk.bv('steel', .9)), False)
# the radiator: honeycomb with its lower edge cut away for the propeller hub
HALF = [(0, .495), (.255, .483), (.290, .470), (.303, .435), (.306, .010), (.215, .010), (0, .195)]; GR = HALF+[(-s, u) for s, u in HALF[-2:0:-1]]; GC = (0, .30); BACK = .012
ang = lambda p: math.atan2(p[1]-GC[1], p[0]-GC[0])
def hit(P, a):                                             # where a ray from the middle of the grille meets the outline P
    c, s = math.cos(a), math.sin(a)
    for (x0, y0), (x1, y1) in zip(P, P[1:]+P[:1]):
        x0, x1, y0, y1 = x0-GC[0], x1-GC[0], y0-GC[1], y1-GC[1]; n0, n1 = c*y0-s*x0, c*y1-s*x1
        if n0*n1 <= 0 and n0 != n1:
            t = n0/(n0-n1); x, y = lerp(x0, x1, t), lerp(y0, y1, t)
            if x*c+y*s > 0: return x+GC[0], y+GC[1]
OUT_ = [(s, u) for _, s, u in face]; angles = []
for a in sorted([ang(p) for p in OUT_+GR]+[math.pi/2, -math.pi/2]):
    if not angles or a-angles[-1] > 1e-4: angles.append(a)
for a0, a1 in zip(angles, angles[1:]+[angles[0]+2*math.pi]):
    (o0, o1), (g0, g1) = ([hit(P, a) for a in (a0, a1)] for P in (OUT_, GR)); f = lambda p, d=0: pt(fk, prow(p[0])+d, *p)
    uv = lambda p: (.62+p[0]*.04, fk.bv('paint', .30+p[1]*.02))                       # a plain part of the paint
    fk.quad([f(o0), f(o1), f(g1), f(g0)], [uv(o0), uv(o1), uv(g1), uv(g0)])
    fk.quad([f(g0), f(g1), f(g1, BACK), f(g0, BACK)], [fk.sw('black', *t) for t in ((.3, .3), (.3, .6), (.6, .6), (.6, .3))])
def cutter(p): return pt(rad, prow(p[0])+BACK, *p)
for s in (1, -1):                                          # one flat pane on each side of the prow
    P = [(s*a, u) for a, u in HALF]; P = P if s < 0 else P[::-1]
    q = [cutter(p) for p in P]; rad.quad(q, [(.5+p[0]/.56, .02+p[1]/.56) for p in P])
for (s0, u0), (s1, u1) in zip(GR, GR[1:]+GR[:1]):          # frame, one straight bar per edge with a little overlap
    k = .005/math.dist((s0, u0), (s1, u1)); fk.pipe('iron', at(*[(prow(s)-.002, s, u) for s, u in ((lerp(s0, s1, -k), lerp(u0, u1, -k)), (lerp(s0, s1, 1+k), lerp(u0, u1, 1+k)))]), .0065, 6, 1)
fk.pipe('iron', at((prow(0)-.001, 0, .492), (prow(0)-.001, 0, .197)), .005, 6, 1)      # joint of the two panes
# opening for the cylinders
fe = lambda x, s: fsection(x)[0][0 if s > 0 else -1]; I = [q[0] for q in FW if FXO[0] <= q[0] <= FXO[1]]
for s in (1, -1):
    for x0, x1 in zip(I, I[1:]):
        (a, u0), (_, u1) = fe(x0, s), fe(x1, s); q = [pt(fk, x0, a, u0), pt(fk, x1, a, u1), pt(fk, x1, a, .03), pt(fk, x0, a, .03)]; q = q if (q[1]-q[0]).cross(q[2]-q[1]).x*s < 0 else q[::-1]; fk.quad(q, [fk.sw('iron', *t) for t in ((.3, .3), (.6, .3), (.6, .6), (.3, .6))])
    fk.pipe('iron', at((I[0]-.007, *fe(I[0], s)), *[(x, *fe(x, s)) for x in I[1:-1]], (I[-1]+.007, *fe(I[-1], s))), .007, 5, 1)
for x, front_ in ((FXO[0], False), (FXO[1], True)): T = fsection(x)[1]; cap(fk, x, [(-WO, .03)]+T+[(WO, .03)], flat('iron'), front_); fk.pipe('iron', at(*[(x, *p) for p in T]), .007, 5, 1)
# rows of small scoops on the side panels, open to the rear; turn buttons; filler
def side(x, u, o=0): W, T_, B_, n = fdim(x); return W*(1-min(1, abs((u-(T_-B_)/2)/((T_+B_)/2)))**n)**(1/n)+o
for s in (1, -1):
    for i in range(4):
        for j in range(3):
            x, u, r, h = .86+.135*i+.03*(j % 2), -.075-.10*j, .034, .020; A = [math.radians(90+30*k) for k in range(7)]; up = [u+r*math.sin(a) for a in A]
            B = [pt(fk, x+r*math.cos(a), s*side(x+r*math.cos(a), w_, -.001), w_) for a, w_ in zip(A, up)]; E = [pt(fk, x, s*side(x, w_, h*abs(math.cos(a))**.7), w_) for a, w_ in zip(A, up)]; Z = [pt(fk, x, s*side(x, w_, -.001), w_) for w_ in up]
            for k in range(6):
                for q, sw_ in (([B[k], B[k+1], E[k+1], E[k]], 0), ([E[k], E[k+1], Z[k+1], Z[k]], 1)):
                    n_ = sum(((q[a_]-q[0]).cross(q[a_+1]-q[0]) for a_ in (1, 2)), V((0, 0, 0))); want = V((s, 0, .3)) if not sw_ else V((0, 0, -1)); q = q if n_.dot(want) > 0 else q[::-1]
                    fk.quad(q, [fk.sw('black', .4, .4)]*4 if sw_ else [(.62+.01*a_, fk.bv('paint', .30+.01*k)) for a_ in range(4)])
    for x, u in ((.60, .33), (.60, -.06), (.76, .20), (1.42, .10), (1.42, -.34), (.80, -.34)): f = pt(fk, x, s*side(x, u, .004), u); fk.cyl('brass', x, *sq(f.x, u), .010, .012, 'out', 8)
for s in (1, -1):
    for z_ in (.09, .20): x = prow(z_); fk.cyl('brass', x-.004, *sq(s*z_, -.075), .009, .012, 'along', 8); fk.cyl('brass', x-.004, *sq(s*z_, -.115), .009, .012, 'along', 8)
upright(fk, 'brass', .47, .175, .56, .715, .022, 12); upright(fk, 'brass', .47, .175, .715, .742, .036, 12); upright(fk, 'copper', .47, .175, .742, .752, .022, 10)

# ---- propeller: round spinner, wooden blades
h = Mesh(L)
SP = [(XT+(XS-XT)*a, RS*b) for a, b in ((0, 0), (.0095, .127), (.043, .268), (.107, .423), (.202, .572), (.321, .701), (.464, .814), (.619, .899), (.786, .963), (.917, .992), (.985, 1))]; h.lathe('paint', SP, 40, v=(.04, .27)); h.lathe('steel', [(XS-.006, RS), (XS, RS-.006), (XS+.001, .06)], 40)
for k in (90, 270): h.cyl('dark', XP, .272, k, .092, .060, 'out', 18)
for i in range(12): a = 15+30*i; h.cyl('steel', .345, .327, a, .006, .006, 'out', 6)
p = Mesh(L); pitch = lambda r: math.degrees(math.atan(2.05/(2*math.pi*r)))
blades(p, XP, RP, 2, [(r, ch, t, wd or pitch(r)) for r, ch, t, wd in ((.03, .170, .118, 8), (.12, .140, .114, 22), (.24, .150, .100, 38), (.36, .165, .074, 0), (.50, .192, .054, 0), (.66, .212, .040, 0), (.84, .216, .030, 0), (1.02, .204, .023, 0), (1.18, .178, .017, 0), (1.29, .142, .012, 0), (1.35, .100, .009, 0), (1.38, .060, .007, 0), (RP, .026, .005, 0))], tex=(.001, .999, 261, 389, 118))
ph = Mesh(L); wood = lambda j: (.02+.10*abs((j/6) % 2-1))      # bare hub of the Fokker look: wooden boss between two plates (own picture)
W_ = lambda k: rv(256+128*k)
for (x0, r0), (x1, r1), v0, v1 in (((.200, .118), (.206, .126), .5, .55), ((.206, .126), (.334, .126), .1, .9), ((.334, .126), (.340, .118), .45, .5)):
    for j in range(24): a, b_ = 15*j, 15*(j+1); ph.quad([ph.p(x0, r0, a), ph.p(x1, r1, a), ph.p(x1, r1, b_), ph.p(x0, r0, b_)], [(wood(j), W_(v0)), (wood(j), W_(v1)), (wood(j+1), W_(v1)), (wood(j+1), W_(v0))])
ph2 = Mesh(L)
ph2.lathe('steel', [(.092, 0), (.092, .034), (.100, .040), (.170, .040), (.172, .048), (.186, .050), (.186, .104), (.200, .106), (.200, .119)], 24); ph2.lathe('steel', [(.340, .119), (.340, .108), (.352, .106), (.354, .034)], 24)
for i in range(8): ph2.cyl('black', .178, .083, 45*i, .013, .020, 'along', 6); ph2.cyl('dark', .1855, .077, 22.5+45*i, .012, .002, 'along', 8)
q = Mesh(L); disc(q, XP, RP, tex=(256, 768, 250))

O = {}
for m, k in ((c, 'Core'), (b, 'Bare'), (w, 'Cowl'), (n, 'AltCowl'), (z, 'StraightCowl'), (fk, 'ExtraCowl')): O[k] = m.obj(k, wc.material() if k == 'Cowl' else mat, root)
O['Cylinders'] = y.obj('Cylinders', mymat, root); hold = empty('PropAnim', parent=root); spin = empty('PropSpin', parent=hold)
grille = own_mat('kerbach_mercedes_grille', 'KSP/Specular', 'kerbach_mercedes_grille'); O['Radiator'] = rad.obj('Radiator', grille, O['ExtraCowl'])
O['Hub'] = h.obj('Hub', mat, spin); O['PlainHub'] = ph2.obj('PlainHub', mat, spin); O['Boss'] = ph.obj('Boss', mymat, O['PlainHub']); O['Blades'] = p.obj('Blades', mymat, spin); O['Blur'] = q.obj('Blur', blurmat, spin)
for k, o in O.items(): print(k, len(o.data.polygons), 'tris')
print('outside Cowl', SK.outside((c, y), .40, lambda x, a, u: a < WO+.001 and u > 0 and XO[0]-.01 < x < XO[1]+.01 or u > .55 and x > 1.7))
for name, sec in (('Nacelle', ring1), ('Straight', ring0)):      # below the opening everything must stay inside the cowl
    bad = set()
    for m in (c, y):
        for v in m.v:
            x = L/2-v.z
            if x < X0+.01 or (abs(v.x) < WO+.001 and v.y > 0 and XO[0]-.01 < x < XO[1]+.01): continue
            w_, h_, z0 = sec(x); f = math.hypot(v.x/w_, (v.y-z0)/h_)
            if f > .985: bad.add((round(x, 1), round(v.x, 1), round(v.y, 1)))
    print('outside', name, sorted(bad)[:40])
# attachment surfaces. The propeller blades have none, so they cannot hit anything.
R_ = lambda f, *X, k=3: [pt(c, x, *p) for x in X for p in sum(section(f(x)), [])[::k]]
def Rt(f, *X, m=16): return [pt(c, x, f(x)[0]*math.cos(2*math.pi*j/m), f(x)[2]+f(x)[1]*math.sin(2*math.pi*j/m)) for x in X for j in range(m)]
hull(O['Core'], 'CoreHull1', [SP[1], SP[3], SP[5], SP[7], (XS, RS)], L, 14)
hull(O['Core'], 'CoreHull2', [pt(c, x, s, u) for x in (.54, 1.68) for s, u in ((.10, .20), (-.10, .20), (.10, .60), (-.10, .60), (.05, .74), (-.05, .74))], L)
hull(O['Bare'], 'BareHull1', [pt(c, x, s, u) for x in (.49, 1.75) for s, u in ((.10, .2), (-.10, .2), (.27, .03), (-.27, .03), (.27, -.08), (-.27, -.08), (.11, -.28), (-.11, -.28))], L)
hull(O['Bare'], 'BareHull2', [pt(c, x, s, u) for x in (1.75, L) for s, u in ((.30, .28), (-.30, .28), (.30, -.38), (-.30, -.38))], L)
for o, k, g in (('Cowl', 'CowlHull', None), ('AltCowl', 'AltHull', ring1), ('StraightCowl', 'StraightHull', ring0)):
    if o == 'Cowl': Rc = lambda *X: [pt(c, x, *p) for x in X for p in SK.flare(x)[::3]]; hull(O[o], k+'1', Rc(SK.x0, .56, .92, 1.30), L); hull(O[o], k+'2', Rc(1.30, XO[1], 1.93, L), L)
    else: hull(O[o], k+'1', Rt(g, X0, .60, .92, 1.30), L); hull(O[o], k+'2', Rt(g, 1.30, 1.80, 2.30, 2.80), L); hull(O[o], k+'3', Rt(g, 2.80, 3.22, 3.54, 3.72, 3.7499), L)
Rf = lambda *X, k=3: [pt(c, x, *p) for x in X for p in loop_(x)[::k]]
hull(O['ExtraCowl'], 'ExtraHull1', [pt(c, *p) for p in lip[::3]+face[::4]]+Rf(.625), L); hull(O['ExtraCowl'], 'ExtraHull2', Rf(.625, .84, 1.30), L); hull(O['ExtraCowl'], 'ExtraHull3', Rf(1.30, 1.75, L), L)
bad = set()                                                # what sticks out of the Fokker cowl below its opening (the exhaust pipe should)
for m in (c, y):
    for v in m.v:
        x = L/2-v.z
        if x < .39 or (abs(v.x) < WO+.001 and v.y > 0 and x > FXO[0]-.012 and x < FXO[1]+.01): continue
        W, T_, B_, n = fdim(min(L, max(x, FW[0][0]))); m_ = (T_-B_)/2; f = abs(v.x/W)**n+abs((v.y-m_)/((T_+B_)/2))**n
        if f > .97 or x < prow(v.x)+.004: bad.add((round(x, 2), round(v.x, 1), round(v.y, 1)))
print('outside Fokker', sorted(bad)[:60])
empty('exhaustTransform', (-.265, .66, L/2-1.98), 180, root)
f = sys.argv[1]+'/mercedes_d3a.mu'; finish(root, L, f, XP)
animate(f, 'mercedes_d3a')
