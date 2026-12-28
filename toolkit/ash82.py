"""Shvetsov ASh-82FN with the La-5FN's three-blade propeller and big spinner. Usage: python ash82.py OUTDIR
Uses kerbach_radial.png (radial_sheet.py) unchanged, with the R-1830's black blade, and kerbach_ash82_cowl.png (ash82_cowl_sheet.py) for cowls and spinner, whose shapes are in ash82_cowl.py.
x = 0 is the tip of the starter dog on the spinner. Engine 1.26 m across, propeller 3.10 m. x = 2.365 is where it bolts to the aircraft. Looks are the same as the R-1830's.
The engine itself (y, c, b) keeps distances of its own, which are D = .14 larger: Mesh(E_)."""
import sys
from ash82_cowl import *
RP, E_ = 1.55, L+2*D
root, mat = start('ash82'); cylmat = radial_mat('kerbach_radial', 'KSP/Specular'); cowlmat = own_mat('kerbach_ash82_cowl', 'KSP/Bumped Specular', 'kerbach_ash82_cowl', True); blurmat = radial_mat('kerbach_blur', 'KSP/Alpha/Translucent')

# ---- cylinders: two rows of seven, fins painted
y = Mesh(E_); FRONT, REAR = 1.13, 1.37
CYL = [(x, a0+360*k/7) for x, a0 in ((FRONT, 90), (REAR, 90+360/14)) for k in range(7)]
for x, a in CYL:
    ribbed(y, x, a, [(.28, .084), (.44, .084)], (0, 128)); ribbed(y, x, a, [(.44, .084), (.445, .106), (.555, .106), (.592, .076), (.597, 0)], (128, 256), sx=1.05)
    for o in (-1, 1): rocker(y, x, .564, a, o*.066, (.064, .088, .135))

# ---- always shown: nose case, crankcase, blower, plumbing, the fourteen exhaust pipes
c = Mesh(E_)
c.lathe('steel', [(.69, .056), (.78, .056)], 16)
c.lathe('cast', [(.76, .05), (.76, .115), (.78, .130), (.81, .140), (.84, .190), (.88, .235), (.94, .268), (.97, .275)], 28)
c.lathe('steel', [(.97, .275), (.97, .305), (.995, .305), (1.00, .290), (1.07, .300), (1.25, .306), (1.47, .300)], 28)
c.lathe('alu', [(1.47, .300), (1.48, .395), (1.54, .412), (1.61, .395), (1.66, .34)], 28)
c.lathe('cast', [(1.66, .34), (1.70, .32), (1.72, .355), (1.87, .355), (1.91, .31), (1.97, .23), (2.12, .21), (2.125, 0)], 28)
c.bolts(.968, .290, 21, .011); c.bolts(.758, .100, 8, .009)
c.box('cast', .87, .25, 270, (.13, .11, .13), .016); c.cyl('steel', .86, .235, 90, .042, .12, 'along', 10)                         # sump and governor on the nose
IG = .50; c.pipe('iron', [(.995, IG, a) for a in range(0, 361, 12)], .013, 5, 1)                                                  # ignition ring
for a in (55, 125): c.pipe('iron', [(.92, .265, a), (.96, .37, a), (.992, IG, a)], .013, 5, 1)
for x, a in CYL:
    front = x == FRONT; top = x-.106
    c.pipe('iron', [(.995, IG, a+3), (1.005, .55, a+3), (top if front else 1.27, .535, a+(3 if front else 1))], .007, 4, 1)
    for o in (-1, 1): c.pipe('black', [(.945, .262, a+o*(5 if front else 4)), (top+.03 if front else 1.26, .565, a+o*6.4)], .012, 6, 1)     # pushrods
    c.pipe('black', [(1.55, .39, a+9), (1.565, .47, a+9), (x+.14, .545, a+7), (x+.065, .52, a+6)], .031, 6, 1)                      # intake pipes
c.box('cast', 1.80, .43, 90, (.24, .19, .17), .02)                                                                                 # air duct from the intake on top
c.box('cast', 1.80, .37, 270, (.20, .12, .15), .02)
for k in range(7): c.pipe('copper', [(1.80, .41, 270+(k-3)*4), (1.68, .46, 270+(k-3)*17), (1.60, .47, 270+(k-3)*26)], .006, 4, 1)   # fuel injection lines from the pump underneath
for a in (60, 120): c.cyl('black', 2.06, .15, a, .060, .17, 'along', 12)                                                            # magnetos
c.cyl('steel', 2.17, .06, 270, .060, .16, 'along', 12); c.cyl('red', 2.14, .17, 200, .038, .12, 'along', 10); c.cyl('brass', 2.14, .17, 340, .034, .12, 'along', 10)
STEP, MID = 7.7, 7.5                                     # seven pipes on each side, one for each cylinder, ending in a row in the slot behind the cowl
for side in (0, 180):
    mine = sorted(((a-side+180) % 360-180, x, a) for x, a in CYL if math.cos(math.radians(a-side)) > 1e-6 or (abs(math.cos(math.radians(a-side))) <= 1e-6 and (side == 0) == (math.sin(math.radians(a)) > 0)))
    assert len(mine) == 7, (side, len(mine)); mid = MID if side == 0 else -MID
    for k, (d, x, a) in enumerate(mine):
        o = mid+(k-3)*STEP; e = side+o; s = side+d
        c.pipe('iron', [(x+.09, .53, s-7*(1 if d > 0 else -1)), (1.60, .550, side+d*.88), (1.75, .562, side+(d+o)/2), (1.87, .580, e), (1.985, .612, e)], .035, 8, 2)
        c.cyl('dark', 1.983, .611, e, .030, .012, 'along', 8)

# ---- shown without the cowl: engine mount
b = Mesh(E_)
b.pipe('black', [(1.69, .43, a) for a in range(0, 361, 20)], .021, 6, 1)
for k in range(4):
    e = 45+90*k
    for o in (-26, 26): b.pipe('black', [(1.69, .43, e+o), (2.485, .54, e)], .018, 6, 1)
    b.box('iron', 2.480, .54, e, (.10, .10, .05), .008); b.cyl('iron', 1.67, .43, e, .031, .06, 'along', 8)

# ---- shown with the cowl: tight one-piece nose ring, shutters round the spinner, air intake along the top, exhaust slot and heat plate on each side
def slot(a): e = math.degrees(math.asin(math.sin(math.radians(a)))); return SLOT[0] < e < SLOT[1]
def front(w):
    w.round(); w.lathe('paint', [(.63, .405), (.575, .407), (.550, .416), (.540, .432)], 48); w.lathe('dark', [(X1, RC-.008), (1.05, RC-.012), (.85, .600), (.68, .530), (.61, .47), (.63, .405)], 40)
    w.lathe('iron', [(X1, RC), (X1+.0005, RC-.008)], 48)
    w.wrap(w.name, [X1-.02, X3], ring, slot); w.wrap(w.name, [X3, 1.92, 1.99, X2, XF], ring)
    for s0 in (0, 1):                                     # the slot: floor, and its edges
        A = [SLOT[0]+7.5*i for i in range(9)]; A = A if s0 == 0 else [180-a for a in A[::-1]]; P = lambda x, r, a: w.p(x, r, a); f = lambda a: rad(X3, a)
        T = [Skin.sw('dark', *q) for q in ((.3, .3), (.3, .7), (.7, .7), (.7, .3))]
        for a, b in zip(A, A[1:]): w.quad([P(1.66, .50, a), P(1.79, .53, a), P(1.79, .53, b), P(1.66, .50, b)], T); w.quad([P(1.79, .53, a), P(X3, f(a), a), P(X3, f(b), b), P(1.79, .53, b)], T)
        for a, o in ((A[0], 1), (A[-1], -1)): q = [P(X1-.02, .50, a), P(X1-.02, rad(X1, a), a), P(X3, f(a), a), P(X3, .50, a)][::o]; w.quad(q, T[::o])
    for i in range(24):                                   # shutters, half open
        r0, r1, w0, w1 = .315, .440, .040, .058; f = w.frame(.585+.012*(i % 2), 0, 15*i); t = math.radians(38 if i % 2 else -38); g = lambda u, r: f@V((u*math.cos(t), r, u*math.sin(t)))
        q = [g(-w0, r0), g(w0, r0), g(w1, r1), g(-w1, r1)]; T = [w.sw('iron', *u) for u in ((.35, .3), (.65, .3), (.65, .7), (.35, .7))]; w.quad(q, T); w.quad(q[::-1], T[::-1])
    # air intake: flat top with rounded edges, its mouth leaning back
    N = 20; R = []
    for x, top, hw in INTAKE:
        base = crown(x, 0); P = []
        for i in range(N+1): c, s = math.cos(math.pi*i/N), math.sin(math.pi*i/N); y_ = hw*math.copysign(abs(c)**.55, c); P.append((y_, crown(x, y_)-.006+(top-base+.006)*s**.55))
        R.append((x, P))
    lean = lambda u: max(.541, .545+(u-.43)*.437); x, P = R[0]; F = []                     # its front edge leans back from the cowl's lip and keeps to the cowl's skin
    for i in range(N+1):
        y_, s = P[i][0]*(.87+.13*math.sin(math.pi*i/N)), math.sin(math.pi*i/N); u = .45
        for _ in range(12): q = crown(lean(u), y_)-.006; u = q+(INTAKE[0][1]-q)*s**.55
        F.append((lean(u), y_, u))
    G = run(R[6][1]); tex = lambda i, x: uv('intake', 260*G[i]/G[-1], (x-.545)*PX)
    A = [pt(w, *q) for q in F]
    for (xa, P0), (xb, P1) in zip(R, R[1:]):
        for i in range(N): w.quad([pt(w, xa, *P0[i]) if xa > .6 else A[i], pt(w, xb, *P1[i]), pt(w, xb, *P1[i+1]), pt(w, xa, *P0[i+1]) if xa > .6 else A[i+1]], [tex(i, xa), tex(i, xb), tex(i+1, xb), tex(i+1, xa)])
    m_ = (0, .500); I = [(x_, m_[0]+(y_-m_[0])*.80, m_[1]+(u-m_[1])*.76) for x_, y_, u in F]; I = [(lean(u)-.002, y_, u) for _, y_, u in I]; n = len(F)
    face = lambda q, name: (w.quad(q, [w.sw(name, *u) for u in ((.3, .3), (.7, .3), (.7, .7), (.3, .7))][:len(q)]) if (q[1]-q[0]).cross(q[2]-q[0]).z > 0 else w.quad(q[::-1], [w.sw(name, *u) for u in ((.3, .3), (.7, .3), (.7, .7), (.3, .7))][:len(q)]))
    for i in range(n): k = (i+1) % n; face([pt(w, *F[i]), pt(w, *F[k]), pt(w, *I[k]), pt(w, *I[i])], 'paint')
    for i in range(n): k = (i+1) % n; face([pt(w, *I[i]), pt(w, *I[k]), pt(w, lean(.5)-.001, 0, .5)], 'black')
    for s in (1, -1):                                     # the two gun ports: a short tube that runs back into the cowl
        r_, a = sq(s*GUN[0], GUN[1]); w.pipe('paint', [(.690, r_-.012, a), (.80, r_-.004, a), (1.00, r_+.012, a)], .043, 14, 1); o_ = V((s*GUN[0]*(1-.012/r_), GUN[1]*(1-.012/r_), L/2-.689)); [w.quad([o_, o_+V((.043*math.cos(q+.45), .043*math.sin(q+.45), 0)), o_+V((.043*math.cos(q), .043*math.sin(q), 0))][::-1], [w.sw('paint', *u) for u in ((.5, .5), (.7, .3), (.3, .3))]) for q in (2*math.pi*j/14 for j in range(14))]; w.cyl('iron', .688, r_-.010, a, .034, .008, 'along', 14); w.cyl('black', .684, r_-.010, a, .026, .006, 'along', 12)
    # oil cooler underneath
    x0, x1, hw, z = COOLER; I = [(x0, hw-.010, z+.040), (x0+.010, hw-.003, z+.024), (x0+.05, hw, z+.012), (x0+.15, hw, z+.003), (1.66, hw, z), (1.80, hw, z+.006), (x1, hw-.004, z+.018)]; N = 24
    def tub(x, a, z, t=-.44, n=4.2): return [(x, a*math.copysign(abs(c)**(2/n), c), t-(t-z)*abs(s)**(2/n)) for c, s in ((math.cos(math.pi*i/N), math.sin(math.pi*i/N)) for i in range(N+1))]
    T = [tub(*q) for q in I]; G = run(T[4]); PT = patch('cooler'); tx = lambda i, r: (PT[0]+(PT[1]-PT[0])*G[i]/G[-1], PT[2]+(PT[3]-PT[2])*(I[r][0]-x0)/(x1-x0))
    def strip(A, B, uv_, inwards=False):
        for i in range(N):
            P = [(pt(w, *A[i]), uv_(i, 0)), (pt(w, *B[i]), uv_(i, 1)), (pt(w, *B[i+1]), uv_(i+1, 1)), (pt(w, *A[i+1]), uv_(i+1, 0))]; f = (P[2][0]-P[0][0]).cross(P[3][0]-P[1][0]); c = sum((p for p, _ in P), V((0, 0, 0)))/4
            (f.z < 0 if inwards == 'lip' else (f.dot(V((c.x, c.y+.60, 0))) < 0) != inwards) and P.reverse(); w.quad([p for p, _ in P], [t for _, t in P])
    for r in range(len(T)-1): strip(T[r], T[r+1], lambda i, e, r=r: tx(i, r+e))
    lip, deep = tub(x0-.002, hw-.050, z+.075), tub(x0+.13, hw-.055, z+.080)
    strip(T[0], lip, lambda i, e: Skin.sw('paint', .2+.6*i/N, .3+.4*e), 'lip'); strip(lip, deep, lambda i, e: Skin.sw('dark', .2+.6*i/N, .3+.4*e), True)
    a, b_, c_, d = patch('matrix'); h_ = hw-.055; w.quad([pt(w, x0+.12, q, u) for q, u in ((-h_, z+.08), (h_, z+.08), (h_, -.60), (-h_, -.60))], [(a, d), (b_, d), (b_, c_), (a, c_)])      # the radiator's face
    cap(w, x1, [(q, u) for _, q, u in T[-1]], plain('black'), False)
    x = x1+.004; w.quad([pt(w, *q) for q in ((x-.13, -.25, z+.004), (x-.13, .25, z+.004), (x+.055, .24, z+.028), (x+.055, -.24, z+.028))], [w.sw('paint', *u) for u in ((.2, .2), (.8, .2), (.8, .8), (.2, .8))])      # its outlet flap
    w.quad([pt(w, *q) for q in ((x-.13, -.25, z+.008), (x+.055, -.24, z+.032), (x+.055, .24, z+.032), (x-.13, .25, z+.008))], [w.sw('paint', *u) for u in ((.2, .2), (.2, .8), (.8, .8), (.8, .2))])
w = Skin(L); w.name = 'body'; front(w)                            # standard: the fuselage's oval, then a round flat end; the Match button carries the oval on to a cockpit
w.wrap('body', [XF, 2.14, 2.20, 2.26, 2.32, L], flare); cap(w, L, flare(L), patch('end'), False)

# ---- nacelles: the same front with a long tail, to hang on a wing
def nacelle(lift):
    """lift = how far the tail tip sits above the centre line: .29 keeps the top straight and sweeps the belly up, 0 is straight."""
    n = Skin(L); n.name = 'nacelle'; sec = tail(lift); front(n); n.wrap('nacelle', [XF, 2.42, 2.74, 3.04, 3.28, 3.54, 3.76, 3.94, 4.08, 4.17, 4.23, TAIL-.0001], sec); return n, sec
n, ring1 = nacelle(.29); z, ring0 = nacelle(0)

# ---- propeller: big spinner with the starter dog at its tip
h, sp = Mesh(L), Skin(L); sp.spinner()
h.cyl('iron', .040, 0, 0, .030, .08, 'along', 10); h.box('iron', .022, 0, 0, (.085, .024, .030), .005); h.lathe('steel', [(.536, .326), (.541, .316), (.543, .05)], 36)
for k in range(3): h.cyl('dark', XP, .272, 90+120*k, .092, .034, 'out', 14); h.cyl('steel', XP, .278, 90+120*k, .066, .055, 'out', 12)
p = Mesh(L); pitch = lambda r: math.degrees(math.atan(.75*RP*math.tan(math.radians(27))/r))
blades(p, XP, RP, 3, [(r, ch, t, min(60, pitch(r))) for r, ch, t in ((.24, .10, .10), (.36, .140, .084), (.50, .200, .058), (.70, .245, .040), (.95, .255, .028), (1.20, .232, .020), (1.40, .182, .014), (1.50, .124, .010), (RP, .046, .007))])
q = Mesh(L); disc(q, XP, RP)

O = {}
for m, k in ((c, 'Core'), (b, 'Bare'), (w, 'Cowl'), (n, 'AltCowl'), (z, 'StraightCowl')): O[k] = m.obj(k, mat if k in ('Core', 'Bare') else cowlmat, root)
O['Cylinders'] = y.obj('Cylinders', cylmat, root)
hold = empty('PropAnim', parent=root); spin = empty('PropSpin', parent=hold)
O['Hub'] = h.obj('Hub', mat, spin); O['Spinner'] = sp.obj('Spinner', cowlmat, spin); O['Blades'] = p.obj('Blades', cylmat, spin); O['Blur'] = q.obj('Blur', blurmat, spin)
for k, o in O.items(): print(k, len(o.data.polygons), 'tris')
# attachment surfaces. The propeller blades have none, so they cannot hit anything.
hull(O['Core'], 'CoreHull1', [(.0, .03)]+SPIN[2::2], L, 12); hull(O['Core'], 'CoreHull2', [(.75, .115), (.84, .19), (.97, .30)], E_)
hull(O['Bare'], 'BareHull1', [(1.02, .62), (1.50, .62)], E_); hull(O['Bare'], 'BareHull2', [(1.50, .56), (1.72, .56)], E_); hull(O['Bare'], 'BareHull3', [(1.72, .45), (L+D, .57)], E_)
R = lambda f, *X, n=16: [pt(w, x, *p) for x in X for p in f(x)[::48//n]]
for o, k, g in (('Cowl', 'CowlHull', flare), ('AltCowl', 'AltHull', ring1), ('StraightCowl', 'StraightHull', ring0)):
    hull(O[o], k+'1', [w.p(x, r, 18*j) for x, r in NOSE[::2]+[(X1, RC)] for j in range(20)]+R(ring, X2), L)
    if o == 'Cowl': hull(O[o], k+'2', R(g, XF, 2.20, 2.32, L), L)
    else: hull(O[o], k+'2', R(g, XF, 2.74, 3.28), L); hull(O[o], k+'3', R(g, 3.28, 3.76, 4.08, 4.23, TAIL-.0001), L)
for s in (1, -1): empty('exhaustTransform', (s*.62, .08, L/2-1.85), 180, root)
f = sys.argv[1]+'/ash82.mu'; finish(root, L, f, XP)
animate(f, 'ash82')
