"""Rolls-Royce Falcon III with the Bristol F.2B Fighter's two-blade wooden propeller. Usage: python falcon.py OUTDIR
Needs kerbach_falcon.png (falcon_sheet.py) next to the shared sheet. x = 0 is the front of the propeller hub; crankshaft and propeller share one line.
V12 of 60 degrees with twelve separate cylinders. Engine 1.73 m long, 1.02 m wide, 0.945 m high; propeller 2.95 m, pitch 2.85 m. x = 2.15 is the firewall.
Points are (side, up) as in v12kit.py, whose skin(), cap() and oval() are used; its engine block is not. Looks are the same as the R-1830's."""
import sys
from v12kit import *
L, XP, RP, TAIL = 2.15, .10, 1.475, 3.75
X0, PITCH = .69, .146; CYL = [X0+PITCH*(i+.5) for i in range(6)]
root, mat = start('falcon'); mymat = own_mat('kerbach_falcon', 'KSP/Specular', 'kerbach_falcon'); blurmat = own_mat('kerbach_falcon_blur', 'KSP/Alpha/Translucent', 'kerbach_falcon')
def bp(s, across, h): return s*(h*.5+across*.8660), h*.8660-across*.5                  # a point of bank s (+1 left, -1 right); across > 0 is the outside of the V
def B(x, s, across, h): return (x, *bp(s, across, h))

# ---- always shown, on the engine's own picture: cylinders, crankcase, sump
y = Mesh(L); CASE, ALU, EDGE = own(128, 224), own(98, 126), own(226, 254)
for s in (1, -1):
    for x in CYL:
        ribbed(y, x, 90-30*s, [(.165, .056), (.195, .057), (.200, .066), (.425, .066), (.455, .058), (.475, .030), (.476, 0)], (1, 95), 14)
HALF = [(.215, -.045), (.215, .095), (.150, .120), (.030, .192)]                        # right half from the sump joint up to the V
XS = [.62, .66, 1.52, 1.57]
for s in (1, -1):
    side = [(s*a, u) for a, u in HALF[:2]][::-1]; V12.wall(None, y, XS[0], XS[-1], side, (0, 0), CASE, mirror=s < 0)
top = HALF[1:]+[(-a, u) for a, u in HALF[:0:-1]]; skin(y, [(XS[0], top), (XS[-1], top)], ALU)
pan = lambda f: [(.215, -.045), (.215, -.060), (.150, -.075-.155*f), (.05, -.085-.205*f), (-.05, -.085-.205*f), (-.150, -.075-.155*f), (-.215, -.060), (-.215, -.045)]
SUMP = [(XS[0], .12), (.74, .30), (1.20, 1), (1.27, 1), (1.50, .30), (XS[-1], .22)]; skin(y, [(x, pan(f)) for x, f in SUMP], ALU)
for x, f, fr in ((XS[0], .12, True), (XS[-1], .22, False)): cap(y, x, pan(f)[:-1]+[(-.215, -.045)]+top[::-1], ALU, fr)

# ---- always shown, on the shared sheet
c = Mesh(L)
c.lathe('steel', [(.19, .036), (.36, .046), (.385, .046)], 16)                          # propeller shaft
c.lathe('alu', [(.380, .046), (.382, .098), (.415, .104), (.420, .128), (.445, .146), (.50, .153), (.575, .157), (.590, .178), (.620, .178)], 32)      # epicyclic reduction gear
c.bolts(.381, .074, 10, .009); c.bolts(.419, .117, 14, .008); c.bolts(.589, .168, 22, .009)
for a in (0, 180): c.cyl('brass', .505, .153, a, .048, .014, 'out', 18); [c.cyl('iron', .505+.038*math.cos(t), .162, a+math.degrees(.038*math.sin(t)/.162), .005, .008, 'out', 6) for t in (math.pi/4*i for i in range(8))]
c.box('cast', .455, .165, 270, (.09, .05, .08), .012)
for s in (1, -1):
    # camshaft in its bronze housing on top of the bank, rocker boxes, valves
    c.pipe('brass', [(.675, *sq(*bp(s, 0, .560))), (1.60, *sq(*bp(s, 0, .560)))], .023, 10, 1)
    for x in CYL:
        P = lambda ac, h, dx=0: (x+dx, *sq(*bp(s, ac, h)))
        c.box('steel', x, .578, 90-30*s, (.125, .030, .050), .007)
        for ac in (-.047, .047):
            c.cyl('iron', *P(ac, .512), .017, .070, 'out', 8); c.cyl('steel', *P(ac, .600), .009, .018, 'out', 6)
        c.box('cast', x, *sq(*bp(s, .066, .430)), (.030, .075, .072), .008)                                            # exhaust port flange
        c.pipe('iron', [P(.070, .430), P(.125, .420, .015), (x+.055, *sq(s*.468, .325)), (x+.085, *sq(s*.490, .300))], .027, 8, 3)
        c.cyl('brass', *P(-.072, .375, -.035), .010, .040, 'around', 6); c.cyl('brass', *P(.072, .330, -.035), .010, .040, 'around', 6)     # plugs
        c.pipe('copper', [P(-.02, .470), P(-.045, .610)], .010, 6, 1)                                                     # water outlet
        c.cyl('copper', *P(.060, .215), .013, .050, 'around', 7)
    c.pipe('iron', at((.735, s*.490, .300), (1.54, s*.490, .300), (1.70, s*.575, .285)), .034, 10, 3)                         # exhaust pipe, cut short so that it fits any aircraft
    c.cyl('black', 1.695, *sq(s*.571, .286), .026, .02, 'along', 10)
    c.cyl('iron', .732, *sq(s*.490, .300), .034, .012, 'along', 12)
    c.pipe('copper', at((.70, *bp(s, -.045, .610)), (1.10, *bp(s, -.045, .635)), (1.56, *bp(s, -.045, .610))), .015, 7, 2)     # water rail, joined across the V in front
    c.pipe('copper', at((.665, s*.230, .118), (1.58, s*.230, .118), (1.64, s*.12, -.10)), .014, 7, 2)
    # induction: a carburettor for every three cylinders, two in front and two behind
    for xc, d, group in ((.655, 1, CYL[:3]), (1.625, -1, CYL[3:])):
        c.cyl('alu', xc, *sq(s*.068, .305), .046, .13, 'out', 12, bev=.012); c.box('alu', xc-.005*d, *sq(s*.068, .375), (.10, .035, .09), .008); c.cyl('alu', xc-.03*d, *sq(s*.150, .285), .026, .10, 'out', 10)
        c.pipe('brass', at((xc, s*.066, .380), (xc, s*.070, .490), (xc+.11*d, s*.105, .490), (group[1]+.13*d, s*.115, .470)), .030, 9, 3)
        for x in group: c.pipe('white', at((x, s*.112, .478), (x, *bp(s, -.060, .440))), .024, 8, 1)
    # magnetos with their leads, inclined camshaft drive, breather horn, engine feet
    c.cyl('black', 1.685, *sq(s*.175, .055), .055, .12, 'along', 14); c.cyl('brass', 1.752, *sq(s*.175, .055), .020, .018, 'along', 8); c.cyl('steel', 1.615, *sq(s*.175, .055), .034, .05, 'along', 10)
    for k in range(3): c.pipe('black', at((1.745, s*(.150+.025*k), .100), (1.765, s*(.17+.03*k), .16), (1.60, s*(.215+.012*k), .20+.022*k), (1.30-.25*k, *bp(s, .080, .262+.016*k))), .006, 5, 2)
    c.pipe('iron', at(*[B(x, s, .080, .275) for x in (.70, 1.56)]), .009, 6, 1)
    c.pipe('white', at((1.610, s*.06, .12), (1.595, *bp(s, 0, .545))), .015, 8, 1); c.cyl('steel', 1.60, *sq(*bp(s, 0, .558)), .038, .055, 'along', 12)
    c.lathe('steel', [(1.655, .046), (1.645, .024), (1.625, .013)], 12, at=M.Translation((*bp(s, 0, .558), L/2))); c.lathe('steel', [(1.625, .014), (1.645, .026), (1.655, .048), (1.655, .046)], 12, at=M.Translation((*bp(s, 0, .558), L/2)))
    for x in (.72, 1.47): c.box('cast', x, *sq(s*.245, .010), (.085, .10, .07), .010); c.box('cast', x, *sq(s*.225, .055), (.05, .10, .035), .008)
c.pipe('copper', at((.70, *bp(1, -.045, .610)), (.675, .08, .575), (.675, -.08, .575), (.70, *bp(-1, -.045, .610))), .015, 7, 2)
c.lathe('alu', [(1.570, .150), (1.630, .145), (1.640, .120), (1.690, .110), (1.695, 0)], 24)
for s in (1, -1): c.cyl('cast', 1.655, *sq(s*.065, -.185), .048, .13, 'out', 12); c.cyl('iron', 1.655, *sq(s*.065, -.262), .026, .035, 'out', 8)       # water and oil pumps
c.pipe('copper', at((1.23, .02, -.288), (1.40, .04, -.292), (1.64, .06, -.275)), .011, 6, 2); c.cyl('brass', 1.235, *sq(0, -.292), .018, .02, 'out', 8)

# ---- shown without the cowl: the engine mount
b = Mesh(L)
for s in (1, -1):
    b.pipe('iron', at((.66, s*.262, -.042), (1.60, s*.262, -.042), (L-.03, s*.340, -.060)), .021, 8, 2)
    b.pipe('iron', at((1.47, s*.262, -.055), (L-.03, s*.300, -.330)), .016, 7, 1); b.pipe('iron', at((1.62, s*.262, -.040), (L-.03, s*.300, .330)), .014, 7, 1)
    b.pipe('iron', at((L-.04, s*.300, .330), (L-.04, s*.340, -.060), (L-.04, s*.300, -.330)), .014, 6, 2)
    for u, w in ((.330, .300), (-.060, .340), (-.330, .300)): b.box('iron', L-.025, *sq(s*w, u), (.08, .08, .05), .008)
for u in (.330, -.330): b.pipe('iron', at((L-.04, .300, u), (L-.04, -.300, u)), .014, 6, 1)

# ---- cowl: the Fighter's tall oval nose with the radiator in it; the flat end is a 1.25 m circle
ZE, RE, XF = .12, .625, 1.66                             # centre and radius of the flat end, start of the widening
def ease(t): t = min(1, max(0, t)); return t*t*(3-2*t)
def lerp(a, b, t): return a+(b-a)*t
def shape(x):                                            # half width, top, depth, widest height, squareness
    q = math.sin(math.pi/2*min(1, max(0, (x-.235)/.50))); return [lerp(.365, .460, q), lerp(.500, .690, q), lerp(.315, .375, q), lerp(.09, .13, q), lerp(2.15, 2.6, q)]
def ring(x, n=48, g=0): W, T_, B_, m, k = shape(x); return oval(W-g, T_-g, B_-g, m, k, n)
def paintskin(w, X, sec, v, n=48):                      # wraps the paint sheet once around
    for (x0, v0), (x1, v1) in zip(zip(X, v), zip(X[1:], v[1:])):
        P, Q = sec(x0), sec(x1); a, z = w.bv('paint', v0), w.bv('paint', v1)
        for j in range(n):
            k = (j+1) % n; w.quad([pt(w, x0, *P[j]), pt(w, x1, *Q[j]), pt(w, x1, *Q[k]), pt(w, x0, *P[k])], [(.25+j/n, a), (.25+j/n, z), (.25+(j+1)/n, z), (.25+(j+1)/n, a)])
def strip(w, A, Z, uv):                                  # joins two closed outlines [(x, side, up)]; uv = (u0, u1, v at A, v at Z)
    n = len(A)
    for j in range(n):
        k = (j+1) % n; u0, u1 = uv[0]+(uv[1]-uv[0])*j/n, uv[0]+(uv[1]-uv[0])*(j+1)/n; w.quad([pt(w, *A[j]), pt(w, *Z[j]), pt(w, *Z[k]), pt(w, *A[k])], [(u0, uv[2]), (u0, uv[3]), (u1, uv[3]), (u1, uv[2])])
FRONT = [.235, .27, .33, .41, .52, .64, .80, 1.00, 1.25, 1.50, XF]
def front(w, end=None):
    F = FRONT[:end]; paintskin(w, F, ring, [(x-.235)/(L-.235) for x in F]); R = lambda x, g: [(x, *p) for p in ring(.235, 48, g)]
    S_ = main('steel'); strip(w, R(.224, .012), R(.2352, 0), (S_[0], S_[1], S_[2], S_[3])); strip(w, R(.224, .034), R(.224, .012), (S_[0], S_[1], S_[2], S_[3])); f = flat('iron'); strip(w, R(.300, .040), R(.224, .034), f)      # polished shell of the radiator
    cap(w, .300, ring(.235, 48, .040), (.05, .45, w.bv('dark', .15), w.bv('dark', .85)))                                  # core
    W, T_, B_, m, k = shape(.235); N = 17
    for i in range(N):                                   # shutters across the core, open round the shaft
        u = -B_+.06+(T_+B_-.12)*i/(N-1); e = abs(u-m)/((T_-m) if u > m else (B_+m)); a = (W-.042)*(1-min(1, e+.03)**k)**(1/k); gap = math.sqrt(max(0, .092**2-u*u))
        for s0, s1 in (((-a, -gap), (gap, a)) if gap else ((-a, a),)):
            q = [(.262, s0, u-.016), (.248, s0, u+.010), (.248, s1, u+.010), (.262, s1, u-.016)]; P = [pt(w, *z) for z in q]; T = [w.sw('steel', *z) for z in ((.2, .2), (.2, .8), (.8, .8), (.8, .2))] if 'steel' in SWATCH else [(s0, w.bv('steel', .2)), (s0, w.bv('steel', .8)), (s1, w.bv('steel', .8)), (s1, w.bv('steel', .2))]
            w.quad(P[::-1], T[::-1]); w.quad(P, T)
    w.pipe('white', at((.246, 0, T_-.045), (.246, 0, .10)), .007, 6, 1); w.pipe('white', at((.246, 0, -.10), (.246, 0, -B_+.045)), .007, 6, 1)
    w.lathe('steel', [(.300, .080), (.243, .080), (.240, .092), (.246, .098), (.300, .098)], 24)                          # sleeve the shaft passes through
    w.cyl('brass', .30, *sq(0, shape(.30)[1]+.012), .030, .035, 'out', 12)                                                # filler cap
    def edge(s, x, u, o=.004):
        W, T_, B_, m, k = shape(x); return s*(W*(1-min(1, abs((u-m)/((T_-m) if u > m else (B_+m))))**k)**(1/k)+o), u
    for s in (1, -1):
        for x in CYL: skin(w, [(x+d, [edge(s, x+d, .340+z, .006) for z in (-.045*h, 0, .045*h)]) for d, h in ((-.045, .5), (-.02, 1), (.06, 1), (.085, .5))], flat('black'))      # holes for the exhaust
        for x in [CYL[0]-.05+.073*i for i in range(12)]:                                  # louvres over the cylinder heads
            A = [edge(s, x, u, .001) for u in (.475, .565)]; Z = [edge(s, x+.040, u, .013) for u in (.475, .565)]
            w.quad([pt(w, x, *A[0]), pt(w, x+.040, *Z[0]), pt(w, x+.040, *Z[1]), pt(w, x, *A[1])][::s], [(.3, w.bv('paint', .5)), (.32, w.bv('paint', .5)), (.32, w.bv('paint', .55)), (.3, w.bv('paint', .55))][::s])
            E_ = [edge(s, x+.040, u, .0) for u in (.475, .565)]; w.quad([pt(w, x+.040, *Z[0]), pt(w, x+.040, *E_[0]), pt(w, x+.040, *E_[1]), pt(w, x+.040, *Z[1])][::s], [w.sw('black', .5, .5)]*4)
    for x in (.62, 1.48): w.pipe('white', at(*[(x, *p) for p in ring(x, 48, -.001)], (x, *ring(x, 48, -.001)[0])), .005, 4, 1)      # straps that hold the panels
w = Mesh(L); front(w, -1)
def flare(x):
    t = max(0, (x-1.50)/(L-1.50)); t = .55*t**1.6+.45*ease(t); W, T_, B_, m, k = shape(x); return oval(lerp(W, RE, t), lerp(T_, ZE+RE, t), lerp(B_, RE-ZE, t), lerp(m, ZE, t), lerp(k, 2, t), 48)
X = [1.50, 1.58, XF, 1.76, 1.86, 1.96, 2.06, L]; paintskin(w, X, flare, [(x-.235)/(L-.235) for x in X]); cap(w, L, flare(L), (.2, .5, w.bv('steel', .1), w.bv('steel', .9)), False)

# ---- nacelles: the same front with a long tail, to hang on a wing
def nacelle(lift):
    """lift = height of the tail tip: .50 keeps the top nearly straight and sweeps the belly up, .15 is straight."""
    n = Mesh(L); front(n)
    def sec(x):
        t = max(0, (x-XF)/(TAIL-XF)); W, T_, B_, m, k = shape(x); h = math.sqrt(max(0, 1-t**2.2))*(1-.10*t); mid = (T_-B_)/2; H = (T_+B_)/2; z = lerp(mid, lift, ease(t)*.35+.65*t**1.5)
        return oval(W*h, z+H*h, H*h-z, z+(m-mid)*h, lerp(k, 2, min(1, 1.5*t)), 48)
    X = [XF, 1.88, 2.12, 2.38, 2.64, 2.88]; paintskin(n, X, sec, [i/5 for i in range(6)]); X = [2.88, 3.10, 3.30, 3.47, 3.60, 3.69, 3.735, 3.7499]; paintskin(n, X, sec, [.72+.25*i/7 for i in range(8)])
    return n, sec
n, ring1 = nacelle(.50); z, ring0 = nacelle(.15)

# ---- turning: hub plates, wooden boss, blades
h = Mesh(L)
h.lathe('steel', [(-.012, 0), (-.012, .028), (-.002, .032), (-.002, .042), (.012, .044), (.012, .098), (.022, .100), (.026, .100)], 24)
h.lathe('steel', [(.174, .100), (.188, .100), (.190, .050), (.200, .036)], 24); h.bolts(.012, .078, 8, .012, h=.016)
w0 = Mesh(L); vv = lambda q: rv(256+128*q)
for (x0, r0), (x1, r1), v0, v1 in (((.026, .100), (.030, .110), .5, .55), ((.030, .110), (.170, .110), .1, .9), ((.170, .110), (.174, .100), .45, .5)):
    for j in range(24):
        q0, q1 = 360*j/24, 360*(j+1)/24; f = lambda t: .16*abs((t/12) % 2-1)
        w0.quad([w0.p(x0, r0, q0), w0.p(x1, r1, q0), w0.p(x1, r1, q1), w0.p(x0, r0, q1)], [(f(j), vv(v0)), (f(j), vv(v1)), (f(j+1), vv(v1)), (f(j+1), vv(v0))])
p = Mesh(L); pitch = lambda r: math.degrees(math.atan(2.85/(2*math.pi*r)))
blades(p, XP, RP, 2, [(r, ch, t, a or pitch(r)) for r, ch, t, a in ((.04, .165, .130, 14), (.13, .140, .122, 28), (.24, .150, .098, 46), (.36, .180, .074, 0), (.52, .225, .054, 0),
    (.70, .256, .040, 0), (.90, .262, .030, 0), (1.08, .250, .023, 0), (1.24, .222, .017, 0), (1.37, .172, .012, 0), (1.44, .110, .008, 0), (RP, .040, .005, 0))], tex=(.001, .999, 261, 389, 118))
q = Mesh(L); disc(q, XP, RP, tex=(256, 768, 250))

O = {}
for m, k in ((c, 'Core'), (b, 'Bare'), (w, 'Cowl'), (n, 'AltCowl'), (z, 'StraightCowl')): O[k] = m.obj(k, mat, root)
O['Cylinders'] = y.obj('Cylinders', mymat, root); hold = empty('PropAnim', parent=root); spin = empty('PropSpin', parent=hold)
for m, k, t in ((h, 'Hub', mat), (w0, 'Boss', mymat), (p, 'Blades', mymat), (q, 'Blur', blurmat)): O[k] = m.obj(k, t, spin)
for k, o in O.items(): print(k, len(o.data.polygons), 'tris')
for name, m in (('Core', c), ('Cylinders', y)):           # only the exhaust may show outside the cowl
    out = {}
    for v in m.v:
        x = L/2-v.z
        if x < .30: continue
        W, T_, B_, mm, k = shape(x); u = (v.y-mm)/((T_-mm) if v.y > mm else (B_+mm)); f = (abs(v.x)/W)**k+abs(u)**k
        if f > .97 and not (abs(v.x) > .40 and .24 < v.y < .40): out[(round(x, 1), round(v.x, 2), round(v.y, 2))] = round(f, 2)
    print('sticks out', name, len(out), dict(list(out.items())[:30]))
# attachment surfaces. The propeller blades have none, so they cannot hit anything.
R = lambda f, *X, n=16: [pt(c, x, *p) for x in X for p in f(x)[::48//n]]
hull(O['Core'], 'CoreHull1', [(-.012, .04), (.012, .10), (.188, .10)], L, 14); hull(O['Core'], 'CoreHull2', [(.38, .098), (.445, .146), (.62, .178)], L)
top = [bp(s, *a) for s in (1, -1) for a in ((.075, .19), (.075, .59), (-.06, .61))]+[(s*.225, u) for s in (1, -1) for u in (.10, -.06)]
hull(O['Bare'], 'BareHull1', [pt(c, x, *a) for x in (.66, 1.60) for a in top], L); hull(O['Bare'], 'BareHull2', [pt(c, x, *a) for x, f in SUMP for a in pan(f)], L)
hull(O['Bare'], 'BareHull3', [pt(c, x, *a) for x, k in ((1.60, .75), (L, 1)) for s in (1, -1) for a in ((s*.30*k, .33*k), (s*.34*k, -.06), (s*.30*k, -.33*k))], L)
for o, k, g in (('Cowl', 'CowlHull', flare), ('AltCowl', 'AltHull', ring1), ('StraightCowl', 'StraightHull', ring0)):
    hull(O[o], k+'1', R(ring, .235, .33, .48, .70, XF), L)
    if o == 'Cowl': hull(O[o], k+'2', R(g, 1.50, 1.76, 1.96, L), L)
    else: hull(O[o], k+'2', R(g, XF, 2.12, 2.64), L); hull(O[o], k+'3', R(g, 2.64, 3.10, 3.47, 3.69, 3.7499), L)
for s in (1, -1): empty('exhaustTransform', (s*.59, .283, L/2-1.72), 180, root)
f = sys.argv[1]+'/falcon.mu'; finish(root, L, f, XP)
animate(f, 'falcon')
