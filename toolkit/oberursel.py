"""Oberursel UR.II rotary with the Fokker Dr.I's two-blade wooden propeller. Usage: python oberursel.py OUTDIR
Needs kerbach_oberursel.png (oberursel_sheet.py) next to the shared sheet. x = 0 is the front of the propeller shaft.
Engine 1.005 m across, propeller 2.60 m across with 2.22 m pitch. x = .69 is the real firewall, x = 1.02 the flat end that bolts to the fuselage.
The cowls and their picture are in oberursel_cowl.py and oberursel_cowl_sheet.py.
A rotary like the Clerget (clerget9b.py): crankcase and cylinders turn with the propeller, so they all hang under PropSpin, and
Cylinders and CylParts swap for CylBlur as the throttle opens. The engine's shapes are taken from photos."""
import sys
from oberursel_cowl import *
from propkit import *
XP, RP = .20, 1.30; HF = XP-.10; XC = .455                    # XC: the ring of cylinders
root, mat = start('oberursel'); cowlmat = own_mat('kerbach_oberursel_cowl', 'KSP/Bumped Specular', 'kerbach_oberursel_cowl', True)
cylmat = radial_mat('kerbach_oberursel', 'KSP/Specular', 'kerbach_oberursel'); blurmat = radial_mat('kerbach_oberursel_blur', 'KSP/Alpha/Translucent', 'kerbach_oberursel')
CYL = [90+40*k for k in range(9)]; deg = lambda s, r: math.degrees(s/r)

# ---- turning: slim dark cylinders with painted fins, the head wider and coarser
y = Mesh(L)
for a in CYL:
    ribbed(y, XC, a, [(.222, .055), (.250, .057), (.254, .068), (.412, .070)], (0, 128), 14)
    ribbed(y, XC, a, [(.412, .070), (.414, .074), (.448, .074), (.458, .052), (.460, 0)], (128, 256), 14)
# ---- turning with them: one push rod in front, forked rocker on top, copper intake pipe beside each cylinder
k = Mesh(L)
for a in CYL:
    k.cyl('steel', XC, .216, a, .066, .030, 'out', 14)                                                           # foot of the cylinder and its nuts
    for i in range(6): k.cyl('iron', XC+.060*math.cos(math.pi*(i+.5)/3), .234, a+deg(.060*math.sin(math.pi*(i+.5)/3), .234), .007, .012, 'out', 6)
    k.pipe('white', [(.372, .205, a), (.374, .480, a)], .0065, 6, 1)
    k.cyl('steel', .374, .478, a, .011, .020, 'out', 8)
    k.box('steel', .418, .489, a, (.020, .016, .110), .004); k.box('steel', .505, .487, a, (.016, .014, .075), .004)      # rocker: front arm and rear arm
    k.cyl('iron', XC, .487, a, .013, .056, 'around', 8)
    for s in (-1, 1): k.box('iron', XC, .472, a+deg(s*.023, .472), (.007, .034, .030), .002)                          # its two posts
    for s in (-1, 1): k.cyl('steel', XC+s*.044, .468, a, .014, .026, 'out', 8)                                     # valve springs
    k.pipe('copper', [(.522, .185, a-20), (.524, .245, a-19.5), (.520, .365, a-17.5), (.512, .440, a-15), (.492, .447, a-7)], .019, 8, 3)
    k.cyl('copper', .522, .310, a-18.4, .024, .018, 'out', 10)                                                   # joint in the pipe
    k.cyl('brass', XC+.012, .432, a+deg(.088, .432), .008, .034, 'around', 6)                                      # spark plug and its wire
    k.pipe('brass', [(.556, .150, a+9), (.520, .270, a+17), (XC+.012, .432, a+deg(.106, .432))], .0025, 4, 1)
# ---- turning: crankcase, nose and propeller hub. Round, so it stays as it is at speed.
h = Mesh(L)
F = lambda pts: [(x+HF, r) for x, r in pts]                # the propeller and its hub stand this much further back than they were first built
h.lathe('dark', F([(.012, 0), (.000, .017)]), 12); h.lathe('steel', F([(.000, .017), (.000, .028), (.030, .030)]), 16)    # hollow shaft end
h.lathe('steel', F([(.016, .030), (.016, .044), (.030, .046), (.030, .086), (.036, .088), (.040, .088)]), 28)
for i in range(8):
    e = 22.5+45*i; h.cyl('iron', HF+.024, .067, e, .010, .014, 'along', 6); h.cyl('steel', HF+.010, .067, e, .0055, .020, 'along', 6)         # nuts on long studs
h.lathe('steel', F([(.162, .090), (.172, .090), (.174, .058), (.216, .058)]), 24)
h.lathe('steel', [(.316, .062), (.320, .074), (.323, .125), (.325, .172), (.327, .190), (.327, .196)], 36)                 # dished front of the crankcase
h.lathe('steel', [(.327, .196), (.329, .214), (.342, .214), (.344, .204), (.540, .204), (.542, .214), (.560, .214), (.564, .190), (.572, .165), (.580, .150), (.582, .050)], 36)
h.bolts(.3285, .205, 18, .0085, h=.006)
for a in CYL: h.cyl('brass', .581, .135, a+9, .007, .006, 'along', 6)                                              # ignition contacts
# ---- the wooden boss between the hub plates
w0 = Mesh(L); W = lambda q: rv(256+128*q)
for (x0, r0), (x1, r1), v0, v1 in ((F(p)+[v, w]) for p, v, w in (([(.040, .092), (.044, .100)], .5, .55), ([(.044, .100), (.158, .100)], .06, .94), ([(.158, .100), (.162, .092)], .45, .5))):
    for j in range(24):
        q0, q1 = 360*j/24, 360*(j+1)/24; f = lambda t: .16*abs((t/12) % 2-1)
        w0.quad([w0.p(x0, r0, q0), w0.p(x1, r1, q0), w0.p(x1, r1, q1), w0.p(x0, r0, q1)], [(f(j), W(v0)), (f(j), W(v1)), (f(j+1), W(v1)), (f(j+1), W(v0))])
p = Mesh(L); pitch = lambda r: math.degrees(math.atan(2.22/(2*math.pi*r)))
blades(p, XP, RP, 2, [(r, c, t, w or pitch(r)) for r, c, t, w in ((.04, .140, .112, 10), (.12, .118, .104, 24), (.20, .122, .084, 42), (.32, .148, .062, 0), (.46, .184, .044, 0),
    (.62, .214, .032, 0), (.78, .234, .025, 0), (.94, .240, .020, 0), (1.08, .226, .016, 0), (1.18, .194, .012, 0), (1.25, .146, .009, 0), (1.285, .092, .007, 0), (RP, .036, .005, 0))], tex=(.001, .999, 261, 389, 118))
def sabre(v):                                                 # the blade curves back towards its tip
    r = abs(v.y); return V((v.x+math.copysign(.055*max(0, (r-.45)/.85)**2-.018*math.sin(math.pi*min(1, r/.9)), v.y), v.y, v.z))
p.v = [sabre(v) for v in p.v]
q = Mesh(L); disc(q, XP, RP, tex=(256, 768, 250))
# ---- the cylinders as a blur: front and back disc and the rim between them
z = Mesh(L); RB = .510; cu, cv, cr = 704/R_SIZE, rv(704), 188/R_SIZE; seg = 40; pol = lambda r, a: (cu+cr*r/RB*math.cos(math.radians(a)), cv-cr*r/RB*math.sin(math.radians(a)))
def sheet(P, T): z.quad(P, T); z.quad(P[::-1], T[::-1])
for j in range(seg):
    a0, a1 = 360*j/seg, 360*(j+1)/seg
    for x in (.545, .372): sheet([z.p(x, r, a) for r, a in ((.200, a0), (RB, a0), (RB, a1), (.200, a1))], [pol(r, a) for r, a in ((.200, a0), (RB, a0), (RB, a1), (.200, a1))])
    sheet([z.p(x, .498, a) for x, a in ((.372, a0), (.545, a0), (.545, a1), (.372, a1))], [pol(r, a) for r, a in ((.42, a0), (.47, a0), (.47, a1), (.42, a1))])

# ---- fixed: crankshaft, distributor plate with one magneto, oil pump, carburettor
c = Mesh(L)
c.lathe('steel', [(.570, .044), (.770, .044), (.772, .056), (.830, .056), (.832, .040), (.900, .040)], 18)
c.lathe('cast', [(.600, .044), (.602, .160), (.622, .160), (.630, .135), (.634, .044)], 28); c.bolts(.6015, .150, 9, .007)
c.cyl('black', .690, .118, 90, .046, .10, 'along', 14); c.box('iron', .690, .160, 90, (.05, .02, .08), .005); c.cyl('brass', .637, .118, 90, .022, .02, 'along', 8)      # magneto on top
c.pipe('black', [(.735, .125, 90), (.765, .13, 80), (.68, .165, 62), (.625, .150, 55)], .005, 5, 1)
c.cyl('brass', .690, .110, 235, .034, .11, 'along', 10); c.pipe('copper', [(.745, .11, 235), (.79, .12, 238), (.90, .16, 245), (1.01, .17, 248)], .008, 5, 2)
c.pipe('copper', [(.690, .140, 235), (.70, .17, 255), (.80, .13, 290), (.86, .044, 300)], .007, 5, 2)
c.lathe('alu', [(.900, .040), (.902, .052), (.950, .056), (.952, .046)], 16); c.lathe('cast', [(.940, .046), (.950, .072), (1.006, .076), (1.012, .0)], 18)      # block-tube carburettor on the hollow shaft
c.box('brass', .975, .085, 90, (.03, .04, .03), .005); c.pipe('copper', [(.975, .070, 0), (.98, .12, 0), (1.01, .15, 10)], .007, 5, 2)

# ---- shown without the cowl: pressed mounting plate and the tubes to the airframe
b = Mesh(L)
b.lathe('alu', [(.772, .056), (.772, .235), (.766, .250), (.774, .262), (.784, .250), (.784, .056)], 36); b.bolts(.7715, .078, 8, .009)
for i in range(8): b.cyl('dark', .7715, .165, 22.5+45*i, .036, .003, 'along', 14); b.cyl('dark', .7845, .165, 22.5+45*i, .036, .003, 'along', 14)      # lightening holes
for i in range(4):
    e = 45+90*i
    b.box('iron', .780, .235, e, (.05, .05, .03), .006)
    for o in (-1, 1): b.pipe('black', [(.785, .235, e+o*5), (1.000, .37, e+o*9)], .012, 6, 1)
    b.box('iron', 1.008, .372, e, (.16, .06, .024), .006)

# ---- shown with the cowl: closed round the hub, with two cooling holes like eyes, and cut away below
EYE = (.240, 43, .075); EY = (1, 5); N = 52                 # eye: distance from the shaft, angle, radius; rows it takes from the grid
S_ = [0]
for (r0, x0, _), (r1, x1, _) in zip(FACE, FACE[1:]): S_.append(S_[-1]+math.dist((r0, x0), (r1, x1)))
def interp(t, X, Y):
    for x0, x1, y0, y1 in zip(X, X[1:], Y, Y[1:]):
        if t <= x1: return y0+(y1-y0)*(t-x0)/(x1-x0)
    return Y[-1]
def front(w, whole=True):                                   # whole: a round firewall, for the nacelles
    ang = lambda i, j: FACE[i][2]+(180-2*FACE[i][2])*j/N
    def skin(din, dx, band):                                # din, dx: how far this skin lies inside the outer one
        R = [f[0] for f in FACE]; X = [f[1] for f in FACE]
        def quad(Q, i):                                     # Q: (radius, x, s, angle), i: its row
            P = [w.p(x+dx, r-din, a) for r, x, _, a in Q]; n = (P[1]-P[0]).cross(P[2]-P[0])+(P[2]-P[0]).cross(P[3]-P[0]); m = (P[0]+P[2])/2; out = n.dot(V((m.x, m.y, .3))) > 0
            U = [(onface(r, a) if i < SPLIT else on(x, a)) if band == 'paint' else w.sw('dark', .3+.4*(a % 90)/90, .3+.4*s/S_[-1]) for r, x, s, a in Q]
            if out != (band == 'paint'): P, U = P[::-1], U[::-1]
            w.quad(P, U)
        G = lambda i, j: (FACE[i][0], FACE[i][1], S_[i], ang(i, j)); J = []
        for e in (EYE[1], 180-EYE[1]):
            m = min(range(N+1), key=lambda j: abs(ang(3, j)-e)); J.append((m-6, m+6, e))
        for i in range(len(FACE)-1):
            for j in range(N):
                if EY[0] <= i < EY[1] and any(j0 <= j < j1 for j0, j1, _ in J): continue
                quad([G(i, j), G(i+1, j), G(i+1, j+1), G(i, j+1)], i)
        for j0, j1, e in J:                                 # fill between the gap in the grid and the round hole
            B = [(i, j0) for i in range(EY[0], EY[1])]+[(EY[1], j) for j in range(j0, j1)]+[(i, j1) for i in range(EY[1], EY[0], -1)]+[(EY[0], j) for j in range(j1, j0, -1)]
            cx, cy = (EYE[0]*f(math.radians(e)) for f in (math.cos, math.sin)); H = []
            for i, j in B:
                r, a = FACE[i][0], math.radians(ang(i, j)); t = math.atan2(r*math.sin(a)-cy, r*math.cos(a)-cx); X1, Y1 = cx+EYE[2]*math.cos(t), cy+EYE[2]*math.sin(t); q = math.hypot(X1, Y1)
                H.append((q, interp(q, R, X), interp(q, R, S_), math.degrees(math.atan2(Y1, X1))))
            for n in range(len(B)): m = (n+1) % len(B); quad([G(*B[n]), G(*B[m]), H[m], H[n]], 0)
            if band == 'paint': w.pipe('iron', [(x+.003, r, a) for r, x, _, a in H+H[:1]], .0050, 6, 1)
    skin(0, 0, 'paint'); skin(.006, .007, 'dark')
    for s in (1, -1): w.pipe('paint', [(x+.003, r-.003, A if s > 0 else 180-A) for r, x, A in FACE], .006, 6, 1)         # rolled edges
    r, x, A = FACE[0]; w.pipe('paint', [(x+.003, r, A+(180-2*A)*i/20) for i in range(21)], .006, 6, 1)
    a0 = FACE[-1][2]+.5; K = 48                              # the steel strap that holds the cowl on the firewall's rim, and its buckles
    for (x0, r0), (x1, r1) in zip([(XE-.036, RB), (XE-.034, RB+.004), (XE-.006, RB+.004)], [(XE-.034, RB+.004), (XE-.006, RB+.004), (XE-.004, RB)]):
        for j in range(K): p, q = (a0+(180-2*a0)*(j+e)/K for e in (0, 1)); w.quad([w.p(x0, r0, p), w.p(x1, r1, p), w.p(x1, r1, q), w.p(x0, r0, q)], [w.sw('steel', .3+.4*u, .3+.4*v) for u, v in ((j % 2, 0), (j % 2, 1), (1-j % 2, 1), (1-j % 2, 0))])
    for a in (52, 128, -20, 200): w.box('iron', XE-.020, RB+.006, a, (.042, .010, .026), .003)
    rim = [(RB-.002, a) for a in ([360*j/40 for j in range(41)] if whole else [a0-.5+(181-2*a0)*j/40 for j in range(41)])]; rim = rim if whole else rim+rim[:1]      # bare metal firewall round the crankshaft
    for (r0, p), (r1, q) in zip(rim, rim[1:]): w.quad([w.p(XE-.001, r0, p), w.p(XE-.001, r1, q), w.p(XE-.001, .055, q), w.p(XE-.001, .055, p)][::-1 if (q-p) < 0 or (q-p) > 180 else 1], [w.sw('steel', *z) for z in ((.2, .2), (.8, .2), (.6, .7), (.4, .7))])
w = Skin(L); front(w, False)                                # standard: flat end that bolts to a fuselage, or bends to the cockpit behind it
w.wrap('cowl', [XE, XE+.02, .74, .78, .82, .86, .90, .94, .98, L], stub); cap(w, L, stub(L), patch('end'), False)

# ---- nacelles: the same front with a long tail, to hang on a wing
def nacelle(lift):
    n = Skin(L); front(n); sec = tail(lift); n.wrap('nacelle', [XE, .86, L, 1.20, 1.40, 1.60, 1.78, 1.94, 2.07, 2.19, 2.31, 2.40, 2.455, 2.485, TAIL-.0001], sec)
    return n, lambda x, m: [pt(n, x, *q) for q in sec(min(x, TAIL-.0001))[::len(RING)//m]]
n, ring = nacelle(.25); s, ring0 = nacelle(0)

O = {}
for m, name in ((c, 'Core'), (b, 'Bare'), (w, 'Cowl'), (n, 'AltCowl'), (s, 'StraightCowl')): O[name] = m.obj(name, cowlmat if isinstance(m, Skin) else mat, root)
hold = empty('PropAnim', parent=root); spin = empty('PropSpin', parent=hold)
for m, name, t in ((h, 'Hub', mat), (w0, 'Boss', cylmat), (p, 'Blades', cylmat), (q, 'Blur', blurmat), (y, 'Cylinders', cylmat), (k, 'CylParts', mat), (z, 'CylBlur', blurmat)): O[name] = m.obj(name, t, spin)
for name, o in O.items(): print(name, len(o.data.polygons), 'tris')
# attachment surfaces, all fixed. The propeller blades have none, so they cannot hit anything.
hull(O['Core'], 'CoreHull1', F([(.0, .03), (.03, .088), (.17, .092)])+[(.327, .204)], L, 16)
hull(O['Bare'], 'BareHull1', [(.345, .49), (.55, .49)], L); hull(O['Bare'], 'BareHull2', [(.55, .20), (.775, .262), (L, .40)], L)
FR = [(FACE[i][1], FACE[i][0]) for i in (0, 5, 8, 10, 12)]+[(XE, RB)]
hull(O['Cowl'], 'CowlHull1', FR, L); hull(O['Cowl'], 'CowlHull2', [pt(w, x, *q) for x in (XE, L) for q in stub(x)[::2]], L)
for o, name, g in (('AltCowl', 'AltHull', ring), ('StraightCowl', 'StraightHull', ring0)):
    hull(O[o], name+'1', FR, L)
    hull(O[o], name+'2', [v for x in (XE, L+.001, 1.40, 1.78) for v in g(x, 18)], L); hull(O[o], name+'3', [v for x in (1.78, 2.07, 2.31, 2.455, TAIL) for v in g(x, 18)], L)
empty('exhaustTransform', (0, -.50, L/2-.60), 180, root)

def spin_engine(path, name, swap=(.05, .08)):
    """Add the cylinders to the clip in which the blades swap for their blur."""
    mu = Mu().read(path); hold = next(o for o in mu.obj.children if o.transform.name == 'PropAnim'); s0, s1 = swap
    clip = next(c for c in hold.animation.clips if c.name == name+'Swap')
    for o, v0, v1 in (('Cylinders', 1, .001), ('CylParts', 1, .001), ('CylBlur', .001, 1)):
        clip.curves += [curve('PropSpin/'+o, 'm_LocalScale.'+a, [(0, v0, 0), (s0, v0, 0), (s1, v1, 0), (1, v1, 0)]) for a in 'xyz']
    next(o for o in hold.children[0].children if o.transform.name == 'CylBlur').transform.localScale = (.001,)*3
    mu.write(path)
f = sys.argv[1]+'/oberursel.mu'; finish(root, L, f, XP)
animate(f, 'oberursel'); spin_engine(f, 'oberursel')
