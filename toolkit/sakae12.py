"""Nakajima Sakae 12 (NK1C) with the A6M2 Zero's three-blade propeller and spinner. Usage: python sakae12.py OUTDIR
Needs kerbach_radial.png (radial_sheet.py) and kerbach_sakae12_cowl.png (sakae12_cowl_sheet.py) next to the shared sheet. Cowl sections, spinner and the tip's place are in sakae12_cowl.py; they follow the drawing, so that the cowl runs into the a6m2 cockpit.
Engine 1.08 m across the rocker boxes (the real one's 1.15 does not fit under the drawing's cowl), propeller 2.90 m. x = 2.00 is the firewall, where it bolts to the aircraft. Looks are the same as the R-1830's."""
import sys
from propkit import *
from sakae12_cowl import *
XP, RP = D(.46), 1.45
root, mat = start('sakae12'); cylmat = radial_mat('kerbach_radial', 'KSP/Specular'); cowlmat = own_mat('kerbach_sakae12_cowl', 'KSP/Bumped Specular', 'kerbach_sakae12_cowl', True); blurmat = radial_mat('kerbach_blur', 'KSP/Alpha/Translucent')
def painted(m, sw, pts, seg):                            # lathe in one plain colour of the sheet
    for (x0, r0), (x1, r1) in zip(pts, pts[1:]):
        for j in range(seg):
            a, b = 360*j/seg, 360*(j+1)/seg; m.quad([m.p(x0, r0, a), m.p(x1, r1, a), m.p(x1, r1, b), m.p(x0, r0, b)], [m.sw(sw, *q) for q in ((.3, .3), (.3, .7), (.7, .7), (.7, .3))])

# ---- cylinders: two rows of seven, fins painted
y = Mesh(L); FRONT, REAR = .98, 1.18
CYL = [(x, a0+360*k/7) for x, a0 in ((FRONT, 90), (REAR, 90+360/14)) for k in range(7)]
for x, a in CYL:
    ribbed(y, x, a, [(.25, .073), (.40, .073)], (0, 128)); ribbed(y, x, a, [(.40, .073), (.405, .092), (.505, .092), (.540, .066), (.545, 0)], (128, 256), sx=1.05)
    for o in (-1, 1): rocker(y, x, .532, a, o*.060, (.056, .078, .125))

# ---- always shown: blue-grey nose case, crankcase, blower, plumbing
c = Mesh(L)
c.lathe('steel', [(.58, 0), (.58, .050), (.66, .050)], 16)
painted(c, 'blue', [(.648, .048), (.648, .105), (.655, .118), (.68, .124), (.70, .165), (.74, .205), (.80, .232), (.83, .238)], 28)
c.lathe('steel', [(.83, .238), (.83, .268), (.855, .268), (.86, .255), (.92, .268), (1.08, .275), (1.27, .268)], 28)
c.lathe('alu', [(1.27, .268), (1.28, .35), (1.33, .365), (1.39, .35), (1.43, .30)], 28)
c.lathe('cast', [(1.43, .30), (1.47, .285), (1.49, .315), (1.60, .315), (1.64, .28), (1.69, .20), (1.77, .18), (1.775, 0)], 28)
c.bolts(.828, .253, 21, .010); c.bolts(.647, .092, 8, .008)
c.box('cast', .72, .20, 90, (.10, .09, .10), .014); c.cyl('steel', .70, .175, 270, .040, .10, 'along', 10)                          # governor and oil sump on the nose
IG = .455; c.pipe('iron', [(.865, IG, a) for a in range(0, 361, 12)], .012, 5, 1)                                                 # wide ignition ring in front of the cylinder heads
for a in (55, 125): c.pipe('iron', [(.79, .235, a), (.83, .32, a), (.862, IG, a)], .012, 5, 1)
for x, a in CYL:
    front = x == FRONT; top = x-.092
    c.pipe('iron', [(.865, IG, a+3), (.875, .50, a+3), (top if front else 1.09, .485, a+(3 if front else 1))], .006, 4, 1)
    for o in (-1, 1): c.pipe('black', [(.815, .228, a+o*(5 if front else 4)), (top+.03 if front else 1.08, .512, a+o*6.4)], .011, 6, 1)  # pushrods of both rows start at the nose case
    c.pipe('black', [(1.34, .34, a+9), (1.355, .42, a+9), (x+.12, .49, a+7), (x+.055, .47, a+6)], .028, 6, 1)                       # intake pipes
c.box('cast', 1.55, .37, 270, (.20, .16, .16), .02); c.box('dark', 1.55, .455, 270, (.15, .012, .12), .003)                       # updraught carburettor, underneath
for a in (60, 120): c.cyl('black', 1.76, .13, a, .055, .15, 'along', 12)                                                            # two magnetos at the back
c.cyl('steel', 1.82, .05, 270, .055, .14, 'along', 12); c.cyl('red', 1.79, .15, 200, .035, .10, 'along', 10); c.cyl('brass', 1.79, .15, 340, .030, .10, 'along', 10)
c.pipe('copper', [(1.52, .32, 215), (1.60, .34, 225), (1.72, .25, 235), (1.80, .15, 240)], .012, 5, 2)

# ---- shown without the cowl: exhaust collector and the engine mount
b = Mesh(L)
b.pipe('iron', [(1.41, .445, a) for a in range(-80, 261, 10)], .042, 8, 1)
EX = (239, 301)                                                   # one exhaust pipe low on each side
for e, s in zip(EX, (-1, 1)): b.pipe('iron', [(1.41, .445, e), (1.48, .48, e), (1.64, .515, e), (1.76, .525, e)], .056, 8, 2); b.cyl('dark', 1.758, .525, e, .048, .012, 'along', 10)
for x, a in CYL: b.pipe('iron', [(x+.085, .47, a-6), (1.36, .475, a-6), (1.41, .45, a-4)], .028, 6, 1)
b.pipe('black', [(1.46, .375, a) for a in range(0, 361, 20)], .019, 6, 1)
for k in range(4):
    e = 45+90*k
    for o in (-26, 26): b.pipe('black', [(1.46, .375, e+o), (1.98, .50, e)], .016, 6, 1)
    b.box('iron', 1.975, .50, e, (.09, .09, .05), .008); b.cyl('iron', 1.445, .375, e, .028, .055, 'along', 8)

def squeeze(m, r0=.40, k=.80):                           # the outer parts drawn in a little, so that the cowl's belly covers them
    def f(v): r = math.hypot(v.x, v.y); q = r if r < r0 else r0+(r-r0)*k; return V((v.x*q/max(1e-9, r), v.y*q/max(1e-9, r), v.z))
    m.v = [f(v) for v in m.v]
squeeze(y); squeeze(c)

# ---- cowl: nose ring with two grooves for the guns, flaps, the panels behind them, intake at the chin, oil cooler
def tub(x, a, z, top=-.41, n=3., m=14): return [(-a*math.copysign(abs(math.cos(math.pi*i/m))**(2/n), math.cos(math.pi*i/m)), top-(top-z)*math.sin(math.pi*i/m)**(2/n)) for i in range(m+1)]
def tray(w, rows, name, span, flip=False):
    """Trough-shaped skin under the belly through rows (x, half width, bottom); its upper edges lie inside the cowl."""
    R = [(x, tub(x, *q)) for x, *q in rows]; g = [0]
    for a, b in zip(R[len(R)//2][1], R[len(R)//2][1][1:]): g.append(g[-1]+math.dist(a, b))
    for (x0, A), (x1, B) in zip(R, R[1:]):
        for i in range(len(A)-1):
            T = [(abs(2*g[k]/g[-1]-1), (x-span[0])/(span[1]-span[0])) for k, x in ((i, x0), (i, x1), (i+1, x1), (i+1, x0))]
            T = [uv(name, RECT[name][2]*u, RECT[name][3]*v) for u, v in T] if name in ('chin',) else [w.sw(name, .2+.6*u, .2+.6*min(1, max(0, v))) for u, v in T]
            q = [pt(w, x0, *A[i]), pt(w, x1, *B[i]), pt(w, x1, *B[i+1]), pt(w, x0, *A[i+1])]; n = (q[2]-q[0]).cross(q[3]-q[1]); o = V(((A[i][0]+A[i+1][0]), A[i][1]+A[i+1][1]+.8, 0)); s_ = (n.dot(o) < 0) != flip
            w.quad(q[::-1] if s_ else q, T[::-1] if s_ else T)
def face(w, x, a, z, name, top=-.41): cap(w, x, tub(x, a, z, top), patch(name) if name in ('matrix',) else [w.sw(name, .2, .2)[0], w.sw(name, .8, .2)[0], w.sw(name, .2, .2)[1], w.sw(name, .2, .8)[1]])
NX = [D(q[0]) for q in NOSE[:-1]]; NX = sorted(set(NX+[D(.665), D(.70), D(.72), D(.76), D(1.19)]))
def front(w, name):
    w.wrap(name, NX, nose)
    for a, b in ((.408, .392), (.392, .386)): x0, x1 = (X0, X0+.006) if a > .4 else (X0+.006, X0+.05); [w.quad([w.p(x1, b, k), w.p(x0, a, k), w.p(x0, a, k+7.5), w.p(x1, b, k+7.5)], [w.sw('paint', *q) for q in ((.3, .7), (.3, .3), (.7, .3), (.7, .7))]) for k in (7.5*i for i in range(48))]
    r = [(X0, .408), (D(.625), .386), (D(.72), .455), (D(.85), .505), (FLAP, .528), (D(1.40), .528)]                    # the inside
    for (x0, r0), (x1, r1) in zip(r[1:], r[2:]):
        for k in range(32): a, b = 11.25*k, 11.25*k+11.25; w.quad([w.p(x1, r1, a), w.p(x0, r0, a), w.p(x0, r0, b), w.p(x1, r1, b)], [w.sw('dark', *q) for q in ((.3, .7), (.3, .3), (.7, .3), (.7, .7))])
    fs = [(a, b, 1) for a, b in zip(FLAPS, FLAPS[1:])]+[(90, FLAPS[0], 0), (FLAPS[-1], -90, 0)]                             # flaps, a little open; the top and the belly stay shut
    for a, b, o in fs:
        for s in (1, -1):
            k = 4 if b != -90 and a != 90 else 6; g = .35 if o else 0; A = [a-g+(b-a+2*g)*i/k for i in range(k+1)] if o else [q for q in HALF if b <= q <= a]
            P = lambda x, q, e: (lambda r: (s*r*math.cos(math.radians(q)), r*math.sin(math.radians(q))))(reach(NOSE, x, q)-groove(x, q, NOSE)+e); lift = .010*o
            for q0, q1 in zip(A, A[1:]):
                f = [(FLAP, q0, -.001), (FEND, q0, lift), (FEND, q1, lift), (FLAP, q1, -.001)]; Z = [pt(w, x, *P(x, q, e)) for x, q, e in f]; sec = nose; T = [uv(name, place(sec, x, P(x, q, 0)[1])*PX, (x-X0)*PX) for x, q, _ in f]
                Y = [pt(w, x, *P(x, q, e-.007)) for x, q, e in f]; E_ = [Z[1], Y[1], Y[2], Z[2]]; dk = [w.sw('dark', *z) for z in ((.3, .3), (.3, .7), (.7, .7), (.7, .3))]
                if s < 0: Z, T, Y, E_ = Z[::-1], T[::-1], Y[::-1], E_[::-1]
                w.quad(Z[::-1], T[::-1]); w.quad(Y, dk); w.quad(E_[::-1], [w.sw('iron', *z) for z in ((.3, .3), (.3, .7), (.7, .7), (.7, .3))])
    for a in (GROOVE, 180-GROOVE): w.pipe('black', [(D(1.47), .575, a), (D(1.64), .586, a)], .015, 8, 1); w.pipe('steel', [(D(1.465), .575, a), (D(1.50), .577, a)], .010, 6, 1)      # muzzles of the guns, at the grooves' rear end
    for s in (1, -1):                                         # the joint of the two halves with its fasteners
        J = [D(q) for q in (.60, .66, .74, .90, 1.10, 1.285)]; w.pipe('dark', [(x, reach(NOSE, x, a)+.0005, a if s > 0 else 180+a) for x in J for a in [math.degrees(math.asin(.14/.57))]], .0022, 4, 1)
        for d, hh in LATCH:
            a = math.degrees(math.asin(.14/.57)); x = D(d); R = lambda x_, q: reach(NOSE, max(x_, X0+.004), q)
            rim_ = [(x+(.030 if d > .7 else .016)*math.cos(t), a+math.degrees(hh/.57)*math.sin(t)) for t in (2*math.pi*i/12 for i in range(12))]; o = lambda x_, q, e: w.p(x_, R(x_, q)+e, q if s > 0 else 180+q); M_ = o(x, a, .016)
            for (x0, q0), (x1, q1) in zip(rim_, rim_[1:]+rim_[:1]): w.quad([M_, o(x0, q0, -.001), o(x1, q1, -.001)], [w.sw('paint', *q) for q in ((.5, .5), (.7, .3), (.3, .3))])
    C = [(.566, .134, -.482), (.572, .142, -.494), (.592, .147, -.514), (.64, .148, -.542), (.71, .148, -.574), (.80, .148, -.606), (.90, .148, -.626), (1.0, .148, -.634), (1.15, .147, -.630), (1.289, .145, -.620), (1.44, .140, -.600)]
    tray(w, [(D(x), a, z) for x, a, z in C], 'chin', (D(.566), D(1.92))); tray(w, [(D(.566), .134, -.482), (D(.572), .126, -.472), (D(.63), .124, -.466)], 'dark', (D(.566), D(.63)), True)
    for k in range(-3, 3):                                    # the intake's mouth, dark, just in front of the nose ring
        for d0, d1 in ((.5745, .5755), (.5755, .588)): r = {.5745: .412, .5755: .428, .588: .474}; w.quad([w.p(D(d0)-.003, r[d0], 270+4.8*k), w.p(D(d1)-.003, r[d1], 270+4.8*k), w.p(D(d1)-.003, r[d1], 274.8+4.8*k), w.p(D(d0)-.003, r[d0], 274.8+4.8*k)], [w.sw('dark', *q) for q in ((.3, .3), (.3, .7), (.7, .7), (.7, .3))])
    O_ = [(1.361, .143, -.734), (1.372, .149, -.738), (1.45, .150, -.730), (1.58, .149, -.710), (1.71, .146, -.682), (1.80, .140, -.652), (1.867, .130, -.614), (1.905, .115, -.565)]
    tray(w, [(D(x), a, z) for x, a, z in O_], 'chin', (D(.566), D(1.92))); tray(w, [(D(1.361), .143, -.734), (D(1.368), .136, -.726), (D(1.43), .134, -.722)], 'dark', (D(1.36), D(1.43)), True); face(w, D(1.415), .136, -.724, 'matrix')
    for e in EX: w.pipe('iron', [(D(1.36), .46, e), (D(1.46), .500, e), (D(1.60), .548, e)], .052, 10, 2); w.cyl('dark', D(1.599), .548, e, .043, .010, 'along', 10)
    f = [w.p(D(1.36), .47, 11.25*k) for k in range(32)], [w.p(D(1.47), .53, 11.25*k) for k in range(32)]                    # dark wall behind the flaps
    for k in range(32): m = (k+1) % 32; w.quad([f[0][k], f[1][k], f[1][m], f[0][m]], [w.sw('dark', *q) for q in ((.3, .3), (.3, .7), (.7, .7), (.7, .3))])
RX = [REAR0, D(1.50), D(1.53), D(1.57), D(1.60), D(1.62), D(1.64), XF]
w = Skin(L); front(w, 'cowl'); w.wrap('cowl', RX, body); w.wrap('cowl', [XF, D(1.72), D(1.76), D(1.80), D(1.84), D(1.88), L], flare); cap(w, L, flare(L), patch('end'), False)      # standard: round flat end, which the match button bends to the fuselage
def nacelle(lift):
    n = Skin(L); front(n, 'nacelle'); n.wrap('nacelle', RX, body); sec = tail(lift); n.wrap('nacelle', [XF, 1.95, 2.18, 2.42, 2.65, 2.88, 3.08, 3.24, 3.39, 3.51, 3.59, 3.63, TAIL-.002], sec); cap(n, TAIL-.002, sec(TAIL-.002), patch('end'), False); return n, lambda x, m=18: [pt(n, x, *q) for q in (sec(x) if x >= XF else body(x))[::3]]
n, ring = nacelle(.27); z, ring0 = nacelle(0)

# ---- propeller
sp = Skin(L); sp.spinner(); h = Mesh(L); h.lathe('steel', [(BACK, RS), (BACK+.004, RS-.010), (BACK+.006, .045)], 28)
for k in range(3): h.cyl('dark', XP, .206, 90+120*k, .078, .022, 'out', 14); h.cyl('steel', XP, .212, 90+120*k, .056, .05, 'out', 12)
p = Mesh(L); pitch = lambda r: math.degrees(math.atan(.75*RP*math.tan(math.radians(26))/r))
blades(p, XP, RP, 3, [(r, ch, t, min(62, pitch(r))) for r, ch, t in ((.18, .088, .088), (.30, .112, .074), (.45, .165, .050), (.65, .205, .035), (.90, .213, .025), (1.12, .192, .018), (1.30, .150, .013), (1.40, .102, .009), (RP, .038, .006))], tex=(.501, .999, 514, 578, 60))
q = Mesh(L); disc(q, XP, RP, tex=(704, 832, 188))

O = {}
for m, k in ((c, 'Core'), (b, 'Bare'), (w, 'Cowl'), (n, 'AltCowl'), (z, 'StraightCowl')): O[k] = m.obj(k, mat if k in ('Core', 'Bare') else cowlmat, root)
O['Cylinders'] = y.obj('Cylinders', cylmat, root)
hold = empty('PropAnim', parent=root); spin = empty('PropSpin', parent=hold)
O['Hub'] = h.obj('Hub', mat, spin); O['Spinner'] = sp.obj('Spinner', cowlmat, spin); O['Blades'] = p.obj('Blades', cylmat, spin); O['Blur'] = q.obj('Blur', blurmat, spin)
for k, o in O.items(): print(k, len(o.data.polygons), 'tris')
# attachment surfaces. The propeller blades have none, so they cannot hit anything.
hull(O['Core'], 'CoreHull1', [(TIP, .02), (TIP+.16, .171), (TIP+.34, .222), (BACK, RS)], L, 12); hull(O['Core'], 'CoreHull2', [(.65, .10), (.70, .18), (.83, .27)], L)
hull(O['Bare'], 'BareHull1', [(.88, .535), (1.29, .535)], L); hull(O['Bare'], 'BareHull2', [(1.29, .49), (1.46, .49)], L); hull(O['Bare'], 'BareHull3', [(1.46, .39), (2.00, .53)], L)
g = [q for x in (X0, D(.615), D(.737), D(.95), FEND) for q in [pt(w, x, *p) for p in nose(x)[::4]]]
hull(O['Cowl'], 'CowlHull1', g, L); hull(O['Cowl'], 'CowlHull2', [pt(w, x, *p) for x in (FEND-.01, XF, L) for p in (flare(x) if x > XF else body(x))[::3]], L)
for o, k, r_ in (('AltCowl', 'AltHull', ring), ('StraightCowl', 'StraightHull', ring0)):
    hull(O[o], k+'1', g, L); hull(O[o], k+'2', [v for x in (FEND-.01, XF, 2.18, 2.65) for v in r_(x)], L); hull(O[o], k+'3', [v for x in (2.65, 3.08, 3.39, 3.59, TAIL-.002) for v in r_(x)], L)
out_ = [(round(L/2-v.z, 2), round(math.degrees(math.atan2(v.y, v.x)))) for m in (c, y) for v in m.v if X0+.05 < L/2-v.z < L-.01 and math.hypot(v.x, v.y) > reach(NOSE if L/2-v.z < FEND else BODY, L/2-v.z, math.degrees(math.atan2(v.y, v.x)))-.006]
print('sticks out of the cowl (the chin hides -75 to -105):', sorted(set(q for q in out_ if not -106 < q[1] < -74))[:20])
empty('exhaustTransform', (0, -.36, L/2-1.76), 180, root)
f = sys.argv[1]+'/sakae12.mu'; finish(root, L, f, XP)
animate(f, 'sakae12')
