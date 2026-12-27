"""Allison V-1710-39 with the Curtiss P-40E's three-blade propeller, spinner and chin radiators. Usage: python v1710.py OUTDIR
Needs kerbach_v1710.png (v1710_sheet.py) next to the shared sheet. x = 0 is the tip of the spinner, heights are measured from the propeller line.
Engine 2.18 m long, 0.74 m wide, propeller 3.35 m (11 ft). The crankshaft runs 0.21 m below the propeller line. x = 3.05 is the firewall. Looks are the same as the R-1830's,
plus the P-38J Lightning's boom nacelle. Its object is called Keel, a name the recolor file already knows; the exhaust stubs are their own object, because the P-38 hides them."""
import sys
from v12kit import *
from mathutils.geometry import tessellate_polygon
L, XP, RP, TAIL, CR = 3.05, .66, 1.6765, 4.85, -.21
root, mat = start('v1710'); mymat = own_mat('kerbach_v1710', 'KSP/Specular', 'kerbach_v1710'); blurmat = own_mat('kerbach_v1710_blur', 'KSP/Alpha/Translucent', 'kerbach_v1710')
e = V12(L, x0=1.165, pitch=.166, crank=CR, port=.40, head=.36)
ROUND, HONEY = own(416, 512, 512, 768), own(704, 960, 512, 768)
def ease(t): t = min(1, max(0, t)); return t*t*(3-2*t)
def lerp(a, b, t): return a+(b-a)*t
def ring_at(s, u, r, n=20): return [(s+r*math.cos(2*math.pi*i/n), u+r*math.sin(2*math.pi*i/n)) for i in range(n)]

# ---- always shown, on the engine's own picture: block, crankcase, stubs, radiators
y = Mesh(L); e.blocks(y); st = Mesh(L)
e.stubs(st, path=((-.02, 0, 0), (.090, .012, 0), (.170, .055, -.004), (.225, .140, -.010)), size=((.027, .030), (.030, .034), (.031, .042), (.026, .060)))
e.crankcase(y, 1.13, 2.20, [(1.13, .80), (1.25, 1), (2.12, 1), (2.20, .85)], pan=((.185, -.09), (.155, -.21), (.075, -.275)))
RAD = [(.198, -.665, .182, 1.27, 1.60), (-.198, -.665, .182, 1.27, 1.60), (0, -.862, .100, 1.28, 1.58)]      # two coolant radiators, oil cooler below: side, up, radius, front, back
for s, u, r, a, b in RAD:
    for x, f in ((a+.012, True), (b-.012, False)): cap(y, x, ring_at(s, u, r-.012), HONEY, f)

# ---- always shown, on the shared sheet
c = Mesh(L); cl = off(c, CR)
c.lathe('steel', [(.70, 0), (.70, .062), (.90, .062)], 14)
G = [(.845, .120, .120, .120), (.850, .165, .165, .20), (.90, .190, .175, .31), (1.02, .205, .175, .385), (1.10, .225, .17, .42), (1.105, .245, .19, .44), (1.13, .245, .19, .44)]       # reduction gear case, propeller shaft above the crankshaft
g = lambda w_, t, b_: oval(w_, t, b_, (t-b_)/2, 2.3, 28)
skin(c, [(x, g(*q)) for x, *q in G], main('steel'), True); cap(c, .845, g(*G[0][1:]), flat('iron')); cap(c, 1.13, g(*G[-1][1:]), flat('iron'), False)
for i in range(24):
    s, u = oval(.234, .178, .428, -.125, 2.3, 24)[i]; c.cyl('iron', 1.102, *sq(s, u), .010, .016, 'along', 6)
c.bolts(.858, .146, 12, .009)
c.cyl('steel', .955, *sq(0, .262), .070, .15, 'along', 16); c.pipe('iron', at((1.00, .05, .25), (1.10, .11, .22), (1.18, .13, .20)), .014, 6, 2)                   # coolant header tank over the gear case
# accessory housing, supercharger and carburettor
H = lambda w_, t, b_: oval(w_, t, b_, (t-b_)/2, 3.2, 24)
skin(c, [(2.20, H(.235, .05, .46)), (2.26, H(.25, .07, .48)), (2.44, H(.245, .07, .46)), (2.47, H(.20, .04, .42))], main('cast'), True); cap(c, 2.20, H(.235, .05, .46), flat('iron')); cap(c, 2.47, H(.20, .04, .42), flat('iron'), False)
sc = off(c, .02); c.lathe('steel', [(2.27, .10), (2.28, .205), (2.33, .243), (2.42, .243), (2.425, .262), (2.45, .262), (2.455, .235), (2.52, .19), (2.55, .12), (2.62, .105), (2.62, 0)], 28, at=sc)
for k in range(18): t = 2*math.pi*k/18; c.cyl('iron', 2.455, *sq(.252*math.cos(t), .02+.252*math.sin(t)), .008, .014, 'along', 6)
c.pipe('iron', at((2.58, 0, .02), (2.735, 0, .02), (2.735, 0, .24)), .098, 14, 4)                                                                                # inlet elbow
c.box('cast', 2.735, *sq(0, .275), (.25, .085, .20), .012); c.box('steel', 2.735, *sq(0, .335), (.28, .045, .23), .008); c.box('dark', 2.735, *sq(0, .359), (.20, .008, .16), .002)          # downdraft carburettor
for s in (1, -1): c.cyl('iron', 2.735, *sq(s*.145, .275), .036, .05, 'around', 10)
for s in (1, -1):
    a = e.bp(s, 0, .515); c.cyl('steel', 2.225, *sq(*a), .058, .06, 'along', 14); c.cyl('black', 2.305, *sq(*a), .076, .11, 'along', 16)                          # distributor behind each camshaft
    c.cyl('steel', 1.150, *sq(*e.bp(s, 0, .53)), .055, .04, 'along', 14)
    c.pipe('iron', at((2.36, a[0], a[1]), (2.42, s*.22, .20), (2.40, s*.10, .315), (2.31, 0, .315)), .012, 6, 2)
c.cyl('black', 2.27, *sq(0, .300), .060, .15, 'along', 14)                                                                                                       # magneto in the V
c.cyl('black', 2.58, *sq(.150, -.26), .072, .24, 'along', 16); c.cyl('steel', 2.485, *sq(.150, -.26), .080, .05, 'along', 16)                                      # generator
c.cyl('blue', 2.60, *sq(-.150, -.24), .058, .28, 'along', 14); c.cyl('iron', 2.765, *sq(-.150, -.24), .040, .06, 'along', 12)                                      # starter
c.cyl('cast', 2.36, *sq(0, -.505), .078, .13, 'along', 14); c.cyl('steel', 2.51, *sq(0, -.36), .050, .10, 'along', 12)                                              # coolant pump, oil pump
# inlet manifolds in the V
c.pipe('iron', at((2.33, 0, .225), (1.68, 0, .225), (1.24, 0, .225)), .052, 12, 1)
for i in range(3):
    for s in (1, -1):
        a, b = e.cyl[2*i], e.cyl[2*i+1]; m = (a+b)/2; c.pipe('iron', at((m, s*.02, .262), (m, s*.075, .285), (a+.03, s*.105, .275), (a, s*.150, .225)), .023, 7, 2); c.pipe('iron', at((m, s*.02, .262), (m, s*.075, .285), (b-.03, s*.105, .275), (b, s*.150, .225)), .023, 7, 2)
# coolant pipes along the crankcase, branches to the blocks
for s in (1, -1):
    f = lambda x, a_, h: (x, *sq(*e.bp(s, a_, h)))
    c.pipe('iron', [f(1.22, .118, .270), f(2.12, .118, .270)]+at((2.24, s*.29, -.09), (2.30, s*.27, -.38), (2.33, s*.08, -.50)), .019, 8, 2)
    for x in e.cyl: c.pipe('iron', [f(x+.03, .118, .270), f(x+.03, .080, .305)], .013, 6, 1)
    c.pipe('iron', at((2.30, s*.06, -.555), (2.10, s*.12, -.60), (1.80, s*.198, -.665), (1.60, s*.198, -.665)), .036, 9, 3)                                       # pump to radiators
    c.pipe('iron', at((1.30, s*.36, -.60), (1.10, s*.33, -.40), (1.03, s*.27, -.05), (1.02, s*.13, .18), (.99, s*.05, .24)), .022, 8, 3)                           # radiators to header tank
    for x in (1.27, 2.07): c.box('steel', x, *sq(s*.222, CR+.06), (.03, .10, .15), .006)                                                                          # mounting pads
c.box('brass', 1.67, *sq(.224, CR+.07), (.012, .06, .09), .002)
c.pipe('copper', at((1.57, .04, -.87), (1.85, .05, -.84), (2.20, .06, -.60), (2.36, .05, -.50)), .018, 7, 3); c.pipe('copper', at((1.57, -.04, -.87), (1.88, -.05, -.84), (2.25, -.08, -.58), (2.50, -.04, -.40)), .018, 7, 3)
for s, u, r, a, b in RAD:                                # radiator shells: open rims in front of the honeycomb
    t = off(c, u)@M.Translation((s, 0, 0)); c.lathe('alu', [(a+.012, r-.012), (a, r-.012), (a, r), (b, r), (b, r-.012), (b-.012, r-.012)], 24, at=t)
    for x in (a+.07, b-.07): c.lathe('steel', [(x-.02, r), (x-.018, r+.006), (x+.018, r+.006), (x+.02, r)], 24, at=t)
for x in (1.34, 1.53): c.pipe('iron', at((x, .36, -.56), (x, .27, -.45), (x, .17, -.36)), .011, 6, 1); c.pipe('iron', at((x, -.36, -.56), (x, -.27, -.45), (x, -.17, -.36)), .011, 6, 1)
e.leads(c, h=.425, rail=.012)

# ---- shown without the cowl: the engine mount
b = Mesh(L); FW = L-.04
for s in (1, -1):
    b.pipe('iron', at((FW, s*.38, .10), (2.42, s*.33, -.12), (2.07, s*.262, -.17), (1.20, s*.262, -.17)), .024, 8, 2)
    b.pipe('iron', at((FW, s*.38, -.50), (2.07, s*.270, -.185)), .021, 8, 1); b.pipe('iron', at((FW, s*.38, .10), (2.50, s*.324, -.345)), .015, 6, 1); b.pipe('iron', at((FW, s*.38, .10), (FW, s*.38, -.50)), .015, 6, 1)
    b.pipe('iron', at((2.40, s*.32, -.32), (1.53, s*.36, -.56)), .013, 6, 1)
    for x in (1.27, 2.07): b.box('iron', x, *sq(s*.252, -.17), (.05, .065, .10), .008)
    for u in (.10, -.50): b.box('iron', L-.022, *sq(s*.38, u), (.09, .09, .044), .008)
for u in (.10, -.50): b.pipe('iron', at((FW, .38, u), (FW, -.38, u)), .014, 6, 1)
b.pipe('iron', at((FW, .38, .10), (FW, -.38, -.50)), .012, 6, 1)

# ---- cowl: nose behind the spinner, air scoop on top, chin with the radiators, cooling flaps behind it
ZE, RE = -.20, .625                                      # centre and radius of the flat end
X0, XC = .803, .955                                      # front of the cowl and of the chin
def table(T, x):
    for p, q in zip(T, T[1:]):
        if x <= q[0]: t = max(0, (x-p[0])/(q[0]-p[0])); return [lerp(a, b_, t) for a, b_ in zip(p[1:], q[1:])]
    return list(T[-1][1:])
NOSE = [(X0, .383, .383, .383, 0, 2), (.87, .412, .392, .405, 0, 2.12), (.96, .432, .400, .425, 0, 2.3), (1.10, .446, .412, .455, .01, 2.6), (1.35, .455, .424, .480, .02, 2.75), (1.70, .460, .436, .490, .02, 2.75), (2.10, .462, .443, .490, .02, 2.75)]      # half width, top, depth, widest height, squareness
def shape(x):
    q = table(NOSE, x); t = ease((x-2.0)/.70); q[2] = lerp(q[2], .800, t); q[3] = lerp(q[3], -.12, t); return q      # deeper behind the radiators
def ring(x, n=48): return oval(*shape(x), n)
CHIN = [(XC, .425, -.02, .800, -.42, 2.35), (1.02, .448, -.02, .862, -.44, 2.4), (1.12, .462, -.02, .922, -.45, 2.45), (1.28, .472, -.02, .980, -.46, 2.5), (1.50, .478, -.02, 1.022, -.46, 2.5), (1.80, .480, -.02, 1.043, -.46, 2.5), (2.10, .480, -.02, 1.036, -.46, 2.5), (2.36, .478, -.02, 1.015, -.46, 2.5), (2.66, .470, -.02, .965, -.46, 2.5)]
def chin(x, d=0): q = table(CHIN, x); return oval(q[0]-d, q[1]-d, q[2]-d, q[3], q[4], 48)
def paintskin(w, X, sec, v, n=48, u0=.25):               # wraps the paint sheet once around
    for (xa, v0), (xb, v1) in zip(zip(X, v), zip(X[1:], v[1:])):
        A, B = sec(xa), sec(xb); a, z = w.bv('paint', v0), w.bv('paint', v1)
        for j in range(n): k = (j+1) % n; w.quad([pt(w, xa, *A[j]), pt(w, xb, *B[j]), pt(w, xb, *B[k]), pt(w, xa, *A[k])], [(u0+j/n, a), (u0+j/n, z), (u0+(j+1)/n, z), (u0+(j+1)/n, a)])
def edge(s, x, u, o=.004):                               # a point on the side of the nose
    W, T_, B_, m, k = shape(x); d = (u-m)/(T_-m) if u > m else (m-u)/(B_+m); return s*(W*(1-min(1, abs(d))**k)**(1/k)+o), u
SY = e.bp(1, e.wide, e.port)[1]                          # height of the exhaust ports
def front(w):
    X = [q[0] for q in NOSE]; paintskin(w, X, ring, [(x-X0)/(L-X0) for x in X]); cap(w, X0+.0005, ring(X0), flat('iron'))
    # chin: outside, lip, dark inside, flaps
    X = [q[0] for q in CHIN]; paintskin(w, X[:-1], chin, [.10+.62*(x-XC)/(2.36-XC) for x in X[:-1]], u0=.31); paintskin(w, X[-2:], chin, [.76, .90], u0=.31)
    lip = [chin(XC), [(s*.985, -.42+(u+.42)*.985) for s, u in chin(XC, .004)], chin(XC, .022)]
    for A, B, xa, xb in ((lip[0], lip[1], XC, XC-.010), (lip[1], lip[2], XC-.010, XC)):
        for j in range(48): k = (j+1) % 48; q = flat('iron'); w.quad([pt(w, xa, *A[j]), pt(w, xa, *A[k]), pt(w, xb, *B[k]), pt(w, xb, *B[j])], [(q[0], q[2])]*4)
    I = [XC, 1.10, 1.24, 1.34]; q = flat('black')
    for xa, xb in zip(I, I[1:]):
        A, B = chin(xa, .022), chin(xb, .022)
        for j in range(48): k = (j+1) % 48; w.quad([pt(w, xa, *A[k]), pt(w, xb, *B[k]), pt(w, xb, *B[j]), pt(w, xa, *A[j])], [(q[0], q[2])]*4)
    cap(w, 1.34, chin(1.34, .022), flat('black'))        # closes the duct around the radiators
    A, B = chin(2.66), chin(2.66, .014); q = flat('iron')
    for j in range(48): k = (j+1) % 48; w.quad([pt(w, 2.66, *A[k]), pt(w, 2.66, *A[j]), pt(w, 2.66, *B[j]), pt(w, 2.66, *B[k])], [(q[0], q[2])]*4)
    cap(w, 2.66-.0005, chin(2.66, .014), flat('black'), False)
    for i in (28, 31, 34, 36, 38, 41, 44): w.pipe('black', at(*[(x, *[p*1.001 for p in chin(x)[i]]) for x in (2.365, 2.66)]), .0045, 4, 1)      # gaps between the flaps
    w.pipe('black', at(*[(2.36, *[p*1.001 for p in chin(2.36)[i]]) for i in range(27, 46)]), .004, 4, 1)
    # carburettor scoop on top
    P = lambda h, z: [(h, .30), (h, z-.045), (h-.030, z-.010), (h-.060, z), (-h+.060, z), (-h+.030, z-.010), (-h, z-.045), (-h, .30)]
    T_ = [(.850, .112, .484), (.90, .118, .498), (1.10, .122, .518), (1.45, .124, .536), (1.80, .122, .532), (2.15, .112, .510), (2.45, .095, .478), (2.70, .075, .440)]
    skin(w, [(x, P(h, z)) for x, h, z in T_], main('paint', .15, .85, .35))
    x, h, z = T_[0]; cap(w, x, P(h, z), flat('iron')); In = [(s*.86, max(.402, .44+(u-.44)*.72)) for s, u in P(h, z)]; cap(w, x-.002, In, flat('black'))
    for s in (1, -1):
        X = [1.165, 1.19]+[1.19+1.06*i/6 for i in range(1, 7)]+[2.275]; h_ = [.45]+[1]*7+[.45]      # dark slot the stubs come out of
        skin(w, [(x, [edge(s, x, SY-.070*k), edge(s, x, SY, .006), edge(s, x, SY+.062*k)]) for x, k in zip(X, h_)], flat('black'))
        for z_ in (.066, -.074): w.pipe('iron', at(*[(x, *edge(s, x, SY+z_, .002)) for x in X]), .006, 4, 1)
        for x in (.868, 1.105): w.pipe('iron', at(*[(x, *edge(s, x, u, .001)) for u in (-.125, -.02, .08, .185)]), .0045, 4, 1)      # louvred panel with its cooling holes
        for u in (-.125, .185): w.pipe('iron', at(*[(x, *edge(s, x, u, .001)) for x in (.868, .95, 1.03, 1.105)]), .0045, 4, 1)
        for i in range(3):
            for j in range(5):
                x, u = .935+.052*i, -.055+.045*j; C = pt(w, x, *edge(s, x, u, .0035)); n = (pt(w, x, *edge(s, x, u+.01))-pt(w, x, *edge(s, x, u-.01))).normalized(); q = flat('black')
                P8 = [C+n*(.014*math.sin(t))+V((0, 0, .014*math.cos(t))) for t in (2*math.pi*k/8 for k in range(8))]; w.quad(P8 if s < 0 else P8[::-1], [(q[0], q[2])]*8)
w = Mesh(L); front(w)
def flare(x):
    t = max(0, (x-2.10)/(L-2.10)); t = .4*t**1.6+.6*ease(t); W, T_, B_, m, k = shape(x); return oval(lerp(W, RE, t), lerp(T_, ZE+RE, t), lerp(B_, RE-ZE, t), lerp(m, ZE, t), lerp(k, 2, t), 48)
X = [2.10, 2.25, 2.40, 2.55, 2.70, 2.83, 2.94, L]; paintskin(w, X, flare, [(x-X0)/(L-X0) for x in X]); cap(w, L, flare(L), (.2, .5, w.bv('steel', .1), w.bv('steel', .9)), False)

# ---- nacelles: the same front with a long tail, to hang on a wing
def nacelle(lift):
    """lift = height of the tail tip: high keeps the top nearly straight and sweeps the belly up, low is straight."""
    n = Mesh(L); front(n)
    def sec(x):
        t = max(0, (x-2.40)/(TAIL-2.40)); W, T_, B_, m, k = shape(x); h = math.sqrt(max(0, 1-t**2.2))*(1-.10*t); c_ = (T_-B_)/2; H_ = (T_+B_)/2; z = lerp(c_, lift, ease(t)*.35+.65*t**1.5)
        return oval(W*h, z+H_*h, H_*h-z, z+(m-c_)*h, lerp(k, 2, min(1, 1.5*t)), 48)
    X = [2.10, 2.25, 2.40, 2.55, 2.70, 2.95, 3.22, 3.50, 3.76]; paintskin(n, X, sec, [i/8 for i in range(9)]); X = [3.76, 4.04, 4.29, 4.50, 4.66, 4.77, 4.83, 4.8499]; paintskin(n, X, sec, [.72+.25*i/7 for i in range(8)])
    return n, sec
n, ring1 = nacelle(.26); z, ring0 = nacelle(-.17)

# ---- P-38J Lightning: one smooth nacelle from the spinner to the tail boom, deep chin with three intakes, turbocharger on top
LE, ZB, RB = 5.60, .04, .3125                            # end of the nacelle: a 0.625 m circle, 4 cm above the propeller line
BOOM = [(X0, .392, .386, .800, 0, 2.05), (1.00, .440, .426, .905, -.03, 2.35), (1.27, .480, .462, .988, -.05, 2.70), (1.60, .508, .486, 1.018, -.06, 2.75), (2.10, .536, .500, 1.010, -.06, 2.7), (2.60, .545, .503, .960, -.05, 2.6), (3.10, .530, .494, .865, -.03, 2.5),
        (3.60, .495, .472, .735, 0, 2.4), (4.10, .450, .443, .600, .01, 2.3), (4.60, .400, .410, .465, .03, 2.2), (5.10, .350, .378, .345, .035, 2.1), (LE, RB, ZB+RB, RB-ZB, ZB, 2)]
def boom(x):                                             # smooth curve through the stations
    X = [q[0] for q in BOOM]; i = max(0, min(len(X)-2, sum(a <= x for a in X)-1)); h = X[i+1]-X[i]; t = (x-X[i])/h; P = [q[1:] for q in BOOM]
    m = [[(P[min(j+1, len(X)-1)][k]-P[max(j-1, 0)][k])/(X[min(j+1, len(X)-1)]-X[max(j-1, 0)]) for k in range(5)] for j in (i, i+1)]
    return [(1+2*t)*(1-t)**2*P[i][k]+t*(1-t)**2*h*m[0][k]+t*t*(3-2*t)*P[i+1][k]+t*t*(t-1)*h*m[1][k] for k in range(5)]
def bring(x, n=48): return oval(*boom(x), n)
def on(s, x, u, o=.003):                                 # a point on the side of the nacelle
    W, T_, B_, m, k = boom(x); d = (u-m)/(T_-m) if u > m else (m-u)/(B_+m); return s*(W*(1-min(1, abs(d))**k)**(1/k)+o), u
def patch(w, X, i0, i1, uv, o=.004): skin(w, [(x, [tuple(p*(1+o/math.hypot(*q)) for p in q) for q in (bring(x)[i % 48] for i in range(i0, i1+1))]) for x in X], uv)      # plate lying on the skin between two corners of the ring
def blister(w, s, x0, x1, u, h, d, mouth=.8):            # half a teardrop on the side, open in front
    X = [x0+(x1-x0)*i/8 for i in range(9)]; R_ = []
    for x in X:
        t = (x-x0)/(x1-x0); f = math.sqrt(max(0, 1-t**1.7)); c_ = [(math.cos(a), math.sin(a)) for a in (math.pi*(i/8-.5) for i in range(9))]; R_.append((x, [(on(s, x, u+h*f*b_, -.004)[0]+s*d*f*a, u+h*f*b_) for a, b_ in c_]))
    skin(w, R_, main('paint', .2, .8, .3)); M_ = [(on(s, x0, u, 0)[0]+(p[0]-on(s, x0, u, 0)[0])*mouth, u+(p[1]-u)*mouth) for p in R_[0][1]]; cap(w, x0, R_[0][1], flat('iron')); cap(w, x0-.002, M_, flat('black'))
lb = Mesh(L)
lean = lambda u: .16*min(1, max(0, (-u-.22)/.55))**1.3   # the chin's face leans back towards the bottom
def frontx(p): return X0+lean(p[1])
B1 = [1.00, 1.10, 1.18, 1.27, 1.42, 1.60, 1.85, 2.10, 2.35, 2.60]; F, a = bring(X0), [0]+[(x-X0)/(2.60-X0) for x in B1]
for j in range(48):                                      # first strip, from the leaning edge of the face
    k = (j+1) % 48; G_ = bring(1.00); lb.quad([pt(lb, frontx(F[j]), *F[j]), pt(lb, 1.00, *G_[j]), pt(lb, 1.00, *G_[k]), pt(lb, frontx(F[k]), *F[k])], [(.25+(j+q_)/48, lb.bv('paint', v)) for q_, v in ((0, 0), (0, a[1]), (1, a[1]), (1, 0))])
paintskin(lb, B1, bring, a[1:])
X = [2.60, 2.85, 3.10, 3.35, 3.60, 3.85, 4.10, 4.35]; paintskin(lb, X, bring, [i/7 for i in range(8)]); X = [4.35, 4.60, 4.85, 5.10, 5.35, LE]; paintskin(lb, X, bring, [.72+.25*i/5 for i in range(6)]); cap(lb, LE, bring(LE), (.2, .4, lb.bv('steel', .1), lb.bv('steel', .5)), False)
# face with its three holes: two big ones feed the coolant radiators, the small one the oil cooler
ell = lambda s, u, a_, b_, n=20: [(s+a_*math.cos(2*math.pi*i/n), u+b_*math.sin(2*math.pi*i/n)) for i in range(n)]
HOLE = [ell(.158, -.588, .122, .142), ell(-.158, -.588, .122, .142), ell(0, -.462, .046, .042)]
loops = [F]+HOLE; flatpts = [p for l in loops for p in l]
for t in tessellate_polygon([[V((*p, 0)) for p in l] for l in loops]):
    P = [pt(lb, frontx(flatpts[i]), *flatpts[i]) for i in t]; f_ = (P[1]-P[0]).cross(P[2]-P[0])
    if f_.length < 1e-9: continue
    T = [(.06+.05*flatpts[i][0], lb.bv('paint', .18+.05*flatpts[i][1])) for i in t]; lb.quad(P if f_.z > 0 else P[::-1], T if f_.z > 0 else T[::-1])
def tube(w, A, B, sw):                                   # inside of a duct, seen from the front. A, B: rings of 3D points
    q = flat(sw); n_ = len(A)
    for j in range(n_): k = (j+1) % n_; w.quad([A[k], B[k], B[j], A[j]], [(q[0], q[2])]*4)
for h_, r_ in zip(HOLE, RAD):
    o_ = (sum(p[0] for p in h_)/20, sum(p[1] for p in h_)/20); lip = [[pt(lb, frontx(p)-x, o_[0]+(p[0]-o_[0])*g_, o_[1]+(p[1]-o_[1])*g_) for p in h_] for g_, x in ((1.09, 0), (1.05, .012), (.97, .010), (.95, -.02))]
    for A, B in zip(lip, lip[1:]): tube(lb, A, B, 'white')
    big = r_[2] > .15; E = [pt(lb, r_[3]+.004, *p) for p in ring_at(*r_[:2], r_[2]-.013)] if big else [pt(lb, frontx(p)+.05, *p) for p in h_]; tube(lb, lip[-1], E, 'black')
    if not big: q = flat('black'); lb.quad(E, [(q[0], q[2])]*20)
# exhaust shrouds, small vents, cooling flaps
for s in (1, -1):
    blister(lb, s, 1.10, 1.92, .135, .070, .062); blister(lb, s, 1.02, 1.17, -.14, .030, .036)
    i0, i1 = ((29, 33) if s < 0 else (39, 43)); patch(lb, [1.88, 1.95, 2.02], i0, i1, flat('black')); patch(lb, [1.62, 1.75, 1.89], i0, i1, main('steel', .2, .5, .1), .014)                             # oil and coolant air leaves behind these flaps
patch(lb, [2.28, 2.36, 2.44], 34, 38, flat('black')); patch(lb, [2.00, 2.15, 2.29], 34, 38, main('steel', .2, .5, .1), .016)                                          # intercooler flap under the belly
# turbocharger, sunk into the top of the boom behind the wing
XT = 4.25; top_ = boom(XT)[1]; tm = M.Translation((0, top_, L/2-XT))@M.Rotation(math.pi/2, 4, 'X')
patch(lb, [3.55, 3.80, 4.05, 4.30, 4.55, 4.80, 5.00], 8, 16, main('steel', .1, .9, .5), .003)                                                                       # heat-proof steel deck
lb.lathe('heat', [(-.03, .235), (.018, .228), (.045, .205), (.045, .170), (.012, .160), (.012, .080), (.050, .070), (.062, .045), (.062, 0)], 30, at=tm)
for k in range(24):
    t0, t1 = (2*math.pi*(k+d)/24 for d in (0, .55)); q = flat('iron'); P = [tm@V((r_*math.cos(t), r_*math.sin(t), -z_)) for r_, t, z_ in ((.080, t0, .016), (.162, t0, .016), (.162, t1, .032), (.080, t1, .032))]; lb.quad(P, [(q[0], q[2])]*4); lb.quad(P[::-1], [(q[0], q[2])]*4)
lb.box('steel', XT, *sq(0, top_+.052), (.40, .012, .028), .003)                                                                                                       # bar across the wheel
for s in (1, -1): lb.pipe('iron', at((3.60, s*.10, boom(3.60)[1]-.055), (3.85, s*.13, boom(3.85)[1]-.020), (4.08, s*.13, boom(4.08)[1]-.010)), .062, 10, 2)            # exhaust pipes into it
for s in (1, -1):                                        # cooling air scoops in front
    S_ = []
    for i in range(8): t = i/7; x = 3.05+.48*t; f = math.sqrt(max(0, 1-t**1.8)); z0 = on(1, x, .1)[1]; W, T_, B_, m, k = boom(x); up_ = lambda s_: m+(T_-m)*(1-(abs(s_)/W)**k)**(1/k)-.004; S_.append((x, [(s*.21+.045*f*math.cos(v), up_(s*.21+.045*f*math.cos(v))+.060*f*math.sin(v)) for v in (math.pi*j/8 for j in range(9))]))
    skin(lb, S_, main('paint', .2, .8, .2)); cap(lb, S_[0][0], S_[0][1], flat('iron')); mc = (s*.21, S_[0][1][4][1]-.035); cap(lb, S_[0][0]-.002, [(mc[0]+(p[0]-mc[0])*.78, mc[1]+(p[1]-mc[1])*.72) for p in S_[0][1]], flat('black'))

# ---- propeller: Curtiss Electric
h = Mesh(L)
SPIN = [(0, 0), (.005, .020), (.03, .052), (.08, .092), (.16, .143), (.27, .200), (.39, .252), (.51, .300), (.62, .339), (.71, .364), (.785, .383)]
h.lathe('paint', SPIN, 36, v=(.04, .27)); h.lathe('steel', [(.785, .383), (.790, .372), (.792, .065)], 36); h.lathe('dark', [(.508, .3005), (.510, .3015), (.514, .3025), (.516, .3022)], 36)
for k in range(3): h.cyl('dark', XP, .335, 90+120*k, .098, .040, 'out', 16); h.cyl('steel', XP, .350, 90+120*k, .066, .06, 'out', 14)
p = Mesh(L); pitch = lambda r: math.degrees(math.atan(.75*RP*math.tan(math.radians(27))/r))
blades(p, XP, RP, 3, [(r, ch, t, min(60, pitch(r))) for r, ch, t in ((.29, .110, .105), (.42, .135, .088), (.58, .190, .062), (.78, .238, .045), (1.00, .256, .033), (1.22, .246, .024), (1.42, .212, .017), (1.56, .160, .012), (1.64, .098, .009), (RP, .034, .006))], tex=(.501, .999, 513, 577, 62))
q = Mesh(L); disc(q, XP, RP, tex=(256, 768, 249.856))

O = {}
for m, k in ((c, 'Core'), (b, 'Bare'), (w, 'Cowl'), (n, 'AltCowl'), (z, 'StraightCowl'), (lb, 'Keel')): O[k] = m.obj(k, mat, root)
O['Cylinders'] = y.obj('Cylinders', mymat, root); O['Stubs'] = st.obj('Stubs', mymat, root)
hold = empty('PropAnim', parent=root); spin = empty('PropSpin', parent=hold)
O['Hub'] = h.obj('Hub', mat, spin); O['Blades'] = p.obj('Blades', mymat, spin); O['Blur'] = q.obj('Blur', blurmat, spin)
for k, o in O.items(): print(k, len(o.data.polygons), 'tris')
# everything always shown must fit inside the cowl (nose, scoop or chin), except the stubs
def level(q, s, u): W, T_, B_, m, k = q; d = (u-m)/(T_-m) if u > m else (m-u)/(B_+m); return (abs(s)/W)**k+abs(d)**k
for name, m in (('Core', c), ('Cylinders', y)):
    out = {}
    for v in m.v:
        x = L/2-v.z
        if x < .83: continue
        f = min(level(shape(x), v.x, v.y), level(table(CHIN, x), v.x, v.y) if XC < x < 2.66 else 9)
        if f > .97: out[(round(x, 1), round(v.x, 2), round(v.y, 2))] = round(f, 2)
    boomout = max(level(boom(L/2-v.z), v.x, v.y) for v in m.v if .97 < L/2-v.z < LE); print('fullest place in the P-38 nacelle', name, round(boomout, 2), '(must stay below 1)')
    print('sticks out', name, len(out), dict(list(out.items())[:60 if name == 'Core' else 8]))
# attachment surfaces. The propeller blades have none, so they cannot hit anything.
R = lambda f, *X, n=18: [pt(c, x, *p_) for x in X for p_ in f(x)[::max(1, 48//n)]]
hull(O['Core'], 'CoreHull1', [(0, .02), (.16, .143), (.39, .252), (.62, .339), (.785, .383)], L, 14); hull(O['Core'], 'CoreHull2', [pt(c, x, *p_) for x, *q_ in (G[1], G[3], G[-1]) for p_ in g(*q_)[::2]], L)
hull(O['Core'], 'CoreHull3', [pt(c, x, *p_) for x in (1.27, 1.60) for s, u, r, *_ in RAD for p_ in ring_at(s, u, r, 12)], L)
top = [e.bp(s, *a) for s in (1, -1) for a in ((.105, .505), (.102, .575), (.072, .600), (-.072, .600))]+[(s*.225, CR) for s in (1, -1)]+[(s*.155, CR-.21) for s in (1, -1)]
hull(O['Bare'], 'BareHull1', [pt(c, x, *a) for x in (1.14, 2.20) for a in top], L); hull(O['Bare'], 'BareHull2', [pt(c, x, *a) for x in (2.20, 2.84) for a in ((.14, .355), (-.14, .355), (.25, .02), (-.25, .02), (.24, -.42), (-.24, -.42))], L)
hull(O['Bare'], 'BareHull3', [pt(c, x, *a) for x in (2.84, L) for a in ((.38, .10), (-.38, .10), (.38, -.50), (-.38, -.50))], L)
for o, k, g_ in (('Cowl', 'CowlHull', flare), ('AltCowl', 'AltHull', ring1), ('StraightCowl', 'StraightHull', ring0)):
    hull(O[o], k+'1', R(ring, X0, .96, 1.35, 2.10), L); hull(O[o], k+'2', R(chin, XC, 1.12, 1.50, 2.10, 2.66), L)
    if o == 'Cowl': hull(O[o], k+'3', R(g_, 2.10, 2.40, 2.70, L), L)
    else: hull(O[o], k+'3', R(g_, 2.10, 2.70, 3.22, 3.76), L); hull(O[o], k+'4', R(g_, 3.76, 4.29, 4.66, 4.8499, n=16), L)
for i, X in enumerate(((X0, 1.00, 1.27, 1.60, 2.10), (2.10, 2.60, 3.10, 3.60), (3.60, 4.10, 4.60), (4.60, 5.10, LE))): hull(O['Keel'], f'BoomHull{i+1}', R(bring, *X), L)
hull(O['Keel'], 'BoomHull5', [tm@V((.235*math.cos(t), .235*math.sin(t), -z_)) for z_ in (-.05, .062) for t in (2*math.pi*k/14 for k in range(14))], L)
for s in (1, -1): empty('exhaustTransform', (s*.52, SY, L/2-2.10), 180, root)
f = sys.argv[1]+'/v1710.mu'; finish(root, L, f, XP)
animate(f, 'v1710')
