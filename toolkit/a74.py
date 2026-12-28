"""Fiat A.74 R.C.38 with the Fiat CR.42's three-blade propeller and pointed spinner. Usage: python a74.py OUTDIR
Its own pictures are kerbach_a74.png (a74_sheet.py) and, for the cowls, kerbach_a74_cowl.png (a74_cowl_sheet.py). x = 0 is the tip of the spinner.
Engine 1.195 m across, propeller 2.90 m. x = 1.90 is the firewall, where it bolts to the aircraft. Looks are the same as the R-1830's."""
import sys
from a74_cowl import *
XP, RP = .41, 1.45
root, mat = start('a74'); cowlmat = own_mat('kerbach_a74_cowl', 'KSP/Bumped Specular', 'kerbach_a74_cowl', True); cylmat = radial_mat('kerbach_radial', 'KSP/Specular', 'kerbach_a74'); blurmat = radial_mat('kerbach_blur', 'KSP/Alpha/Translucent', 'kerbach_a74')

def plain(m, pts, seg, uv=None):                         # lathe without panel lines: white paint, or uv(j, k) on the engine's own picture
    n = len(pts)-1
    U = lambda j: .905+.075*abs((j*6/seg) % 2-1)
    T = uv or (lambda j, k: (U(j), m.bv('paint', .1+.8*k/n)))
    for i, ((x0, r0), (x1, r1)) in enumerate(zip(pts, pts[1:])):
        for j in range(seg):
            a, b = 360*j/seg, 360*(j+1)/seg; q = [(m.p(x0, r0, a), T(j, i)), (m.p(x1, r1, a), T(j, i+1)), (m.p(x1, r1, b), T(j+1, i+1)), (m.p(x0, r0, b), T(j+1, i))]
            if r0 == 0: q.pop(3)
            m.quad([p for p, _ in q], [t for _, t in q])

# ---- cylinders: two rows of seven, fins painted; the smooth grey-green nose case shares their picture
y = Mesh(L); FRONT, REAR = .96, 1.17
CYL = [(x, a0+360*k/7) for x, a0 in ((FRONT, 90), (REAR, 90+360/14)) for k in range(7)]
for x, a in CYL:
    ribbed(y, x, a, [(.26, .080), (.42, .080)], (0, 128)); ribbed(y, x, a, [(.42, .080), (.425, .098), (.525, .098), (.558, .070), (.563, 0)], (128, 256), sx=1.05)
    for o in (-1, 1): rocker(y, x, .549, a, o*.078, (.070, .076, .150))
NOSE = [(.625, .095), (.64, .108), (.655, .150), (.69, .190), (.735, .222), (.785, .243), (.825, .250)]
plain(y, NOSE, 32, lambda j, k: (.45+.5*abs(j/16-1), rv(660+340*k/6)))

# ---- always shown: shaft, crankcase, blower, plumbing, exhaust collector with one outlet low on each side
c = Mesh(L)
c.lathe('steel', [(.41, .050), (.60, .050)], 16); c.lathe('steel', [(.60, .050), (.60, .092), (.628, .096)], 24)
c.lathe('cast', [(.823, .246), (.823, .285), (.850, .285), (.855, .268)], 28); c.lathe('steel', [(.855, .268), (.90, .278), (1.06, .285), (1.27, .278)], 28)
c.lathe('alu', [(1.27, .278), (1.28, .36), (1.33, .375), (1.38, .36), (1.42, .31)], 28)
c.lathe('cast', [(1.42, .31), (1.45, .29), (1.47, .32), (1.57, .32), (1.60, .28), (1.65, .20), (1.72, .18), (1.725, 0)], 28)
c.bolts(.821, .266, 28, .010); c.bolts(.598, .076, 10, .008)
c.box('cast', .74, .235, 90, (.11, .07, .12), .014); c.cyl('steel', .73, .285, 90, .034, .055, 'out', 10)                          # governor on top of the nose case
c.box('cast', .745, .245, 270, (.15, .10, .13), .016)                                                                               # oil pump underneath, with its pipes
for o in (-2, -1, 1, 2): c.pipe('copper', [(.735, .27, 270+o*7), (.76, .30, 270+o*13), (.82, .30, 270+o*18), (.90, .285, 270+o*19)], .008, 5, 2)
for x, a in CYL:
    front = x == FRONT
    for o in (-1, 1):
        if front: c.pipe('white', [(.838, .275, a+o*12.8), (.875, .545, a+o*8.6)], .0145, 7, 1); c.cyl('iron', .841, .300, a+o*12.4, .021, .035, 'out', 7, bev=.004)      # fourteen bright pushrod tubes
        else: c.pipe('white', [(1.285, .33, a+o*10), (1.255, .545, a+o*8.0)], .0145, 7, 1)                                         # the rear row's are behind it
    c.pipe('black', [(1.33, .36, a+9), (1.35, .43, a+9), (x+.13, .50, a+5), (x+.065, .49, a+4)], .029, 6, 1)        # intake pipes
    c.pipe('iron', [(1.40, .30, a-10), (1.36, .40, a-10), (x+.10, .47, a-3), (x+.06, .44, a-2)], .008, 4, 1)                       # ignition leads
c.box('cast', 1.51, .37, 270, (.20, .16, .15), .02); c.box('dark', 1.51, .455, 270, (.15, .012, .11), .003)                         # updraught carburettor
for a in (60, 120): c.cyl('black', 1.72, .13, a, .055, .15, 'along', 12)                                                            # magnetos
c.cyl('steel', 1.77, .05, 270, .055, .14, 'along', 12); c.cyl('red', 1.74, .15, 200, .035, .10, 'along', 10); c.cyl('brass', 1.74, .15, 340, .030, .10, 'along', 10)
EX, XC, RQ = (-50, 230), 1.40, .485                      # outlets, where the collector sits
for e, s in zip(EX, (1, -1)):
    c.pipe('iron', [(XC, RQ, e+s*k) for k in range(0, 139, 9)], .038, 8, 1)                                                         # from the top down to the outlet
    c.pipe('iron', [(XC, RQ, 270+s*2), (XC, RQ, 270+s*14), (XC, RQ, 270+s*26), (XC, RQ, e)], .034, 8, 1)
    P = [(XC-.01, RQ-.02, e), (1.44, .55, e+4*s), (1.505, .655, e+4*s), (1.58, .735, e+s), (1.67, .780, e-2*s)]
    c.pipe('iron', P, .060, 12, 3); c.cyl('dark', 1.669, .780, e-2*s, .052, .012, 'along', 12)
for x, a in CYL: c.pipe('iron', [(x+.085, .49, a-6), (1.34, .495, a-6), (XC, RQ, a-4)], .027, 6, 1)

# ---- shown without the cowl: engine mount
b = Mesh(L)
b.pipe('black', [(1.45, .385, a) for a in range(0, 361, 20)], .019, 6, 1)
for k in range(4):
    e = 45+90*k
    for o in (-26, 26): b.pipe('black', [(1.45, .385, e+o), (1.88, .50, e)], .016, 6, 1)
    b.box('iron', 1.875, .50, e, (.09, .09, .05), .008); b.cyl('iron', 1.435, .385, e, .028, .055, 'along', 8)

# ---- shown with the cowl, on a picture of its own (a74_cowl.py): round cowl, a blister for every valve, flaps, intake under the chin
FRONT_X = [x for x, _ in PROF]
def blister(w, x, a, r, l=.046, h=.026, t=.022, seg=10):
    """Teardrop bump, round in front and drawn out behind."""
    f = w.frame(x, r, a); out = []
    for k, z in ((1, 0), (.72, .72), (0, 1)):
        out.append([f@V((h*k*math.cos(q), t*z-.003, l*k*math.sin(q)*(1 if math.sin(q) > 0 else 1.5))) for q in (2*math.pi*j/seg for j in range(seg))])
    U = lambda j, k: Skin.sw('paint', .5+.35*math.cos(2*math.pi*j/seg)*(1-k/2), .5+.35*math.sin(2*math.pi*j/seg)*(1-k/2))
    for j in range(seg):
        n = (j+1) % seg; w.quad([out[0][j], out[1][j], out[1][n], out[0][n]], [U(j, 0), U(j, 1), U(j+1, 1), U(j+1, 0)]); w.quad([out[1][j], out[2][j], out[1][n]], [U(j, 1), U(j, 2), U(j+1, 1)])
def chin(w, st):
    """The intake's fairing: st = (x, distance of its lowest line from the centre line). It follows the cowl's skin and is open in front."""
    A = [270+o*d for o in (-1, 1) for d, _ in (STEPS[:0:-1] if o < 0 else STEPS)]
    R = lambda x, low, a, k=1., base=0: (lambda r: r+(low-r)*k*table(STEPS, abs(a-270)))(cowl_r(x)-.002-base)
    for (x0, l0), (x1, l1) in zip(st, st[1:]):
        for a, b in zip(A, A[1:]): w.quad([w.p(x0, R(x0, l0, a), a), w.p(x1, R(x1, l1, a), a), w.p(x1, R(x1, l1, b), b), w.p(x0, R(x0, l0, b), b)], [on(x0, a), on(x1, a), on(x1, b), on(x0, b)])
    (x, low), xd = st[0], .75; dk = lambda u, t: Skin.sw('dark', u, t)
    I = [(a, R(x, low, 270+(a-270)*1.09, .88)) for a in (270+(a-270)*.92 for a in A)]; O_ = [(a, R(x, low, a)) for a in A]                          # lip, then a dark duct
    for (a, r), (b, q), (c_, t), (d, u) in zip(O_, O_[1:], I, I[1:]):
        w.quad([w.p(x, r, a), w.p(x, q, b), w.p(x+.004, u, d), w.p(x+.004, t, c_)], [Skin.sw('paint', *z) for z in ((.3, .3), (.7, .3), (.7, .7), (.3, .7))])
        w.quad([w.p(x+.004, t, c_), w.p(x+.004, u, d), w.p(xd, u+.03, d), w.p(xd, t+.03, c_)], [dk(*z) for z in ((.2, .2), (.8, .2), (.8, .8), (.2, .8))])
        w.quad([w.p(xd, t+.03, c_), w.p(xd, u+.03, d), w.p(xd, .50, d), w.p(xd, .50, c_)], [Skin.sw('black', *z) for z in ((.2, .2), (.8, .2), (.8, .8), (.2, .8))])
def lathe(w, name, pts, seg):
    for (x0, r0), (x1, r1) in zip(pts, pts[1:]):
        for j in range(seg): a, b = 360*j/seg, 360*(j+1)/seg; t = .2+.6*abs((j*6/seg) % 2-1); w.quad([w.p(x0, r0, a), w.p(x1, r1, a), w.p(x1, r1, b), w.p(x0, r0, b)], [Skin.sw(name, t, .3), Skin.sw(name, t, .7), Skin.sw(name, t+.1, .7), Skin.sw(name, t+.1, .3)])
def front(w):
    lathe(w, 'paint', [(.565, .452), (.535, .453), (.521, .460), PROF[0]], 48); w.wrap('cowl', FRONT_X, ring)
    lathe(w, 'dark', [(1.52, .594), (1.10, .5975), (.90, .5975), (.80, .588), (.73, .568), (.66, .538), (.59, .498), (.565, .452)], 48)
    for x, a in CYL:                                      # two bumps a cylinder, over the outer ends of its rocker boxes
        for o in (-1, 1):
            if abs(a % 360+o*13.5-270) > 17: blister(w, x, a+o*13.5, .603)
    for a in (-13, 193):                                  # catches of the side panels
        for x in (.853, 1.277): w.box('iron', x, .606, a, (.075, .012, .022), .004)
    def plate(a0, a1, r0, r1, x0, x1, n=4, t=.008):
        P = lambda i, k, d: w.p((x0, x1)[k], (r0, r1)[k]-d, a0+(a1-a0)*i/n); T = lambda i, k: on((x0, x1)[k], a0+(a1-a0)*i/n)
        for i in range(n):
            w.quad([P(i, 0, 0), P(i, 1, 0), P(i+1, 1, 0), P(i+1, 0, 0)], [T(i, 0), T(i, 1), T(i+1, 1), T(i+1, 0)])
            w.quad([P(i+1, 0, t), P(i+1, 1, t), P(i, 1, t), P(i, 0, t)], [Skin.sw('dark', *q) for q in ((.2, .2), (.2, .8), (.8, .8), (.8, .2))])
            w.quad([P(i, 1, 0), P(i, 1, t), P(i+1, 1, t), P(i+1, 1, 0)], [Skin.sw('iron', .5+.1*q, .5) for q in (0, 1, 1, 0)])
        for i, o in ((0, 1), (n, -1)): w.quad([P(i, 0, 0), P(i, 0, t), P(i, 1, t), P(i, 1, 0)][::o], [Skin.sw('iron', .5+.1*q, .5) for q in (0, 1, 1, 0)])
    for a0, a1 in zip(FLAPS, FLAPS[1:]): plate(a0+.5, a1-.5, .602, .606, 1.522, 1.657); plate(180-a1+.5, 180-a0-.5, .602, .606, 1.522, 1.657)
    plate(FLAPS[-1]+.5, 179.5-FLAPS[-1], .602, .598, 1.522, 1.657, 10); plate(250, 290, .602, .598, 1.522, 1.657, 6)               # fixed on top, where the guns fire through, and at the chin
    lathe(w, 'dark', [(1.50, .55), (1.60, .565), (1.64, .582)], 40)
    for s in (90-18.5, 90+18.5):                          # troughs of the two guns with the ends of their blast tubes
        X = [1.317, 1.330, 1.36, 1.51]; H = [.35, .8, 1, 1]
        for (x0, h0), (x1, h1) in zip(zip(X, H), zip(X[1:], H[1:])):
            for a, b in ((-1, 0), (0, 1)): w.quad([w.p(x0, .6052, s+2.7*h0*a), w.p(x1, .6052, s+2.7*h1*a), w.p(x1, .6052, s+2.7*h1*b), w.p(x0, .6052, s+2.7*h0*b)], [Skin.sw('black', *q) for q in ((.3, .3), (.3, .7), (.7, .7), (.7, .3))])
        w.pipe('iron', [(1.43, .610, s), (1.66, .610, s)], .019, 8, 1); w.cyl('black', 1.4285, .610, s, .012, .006, 'along', 8)
    chin(w, [(.554, .580), (.60, .612), (.66, .640), (.735, .662), (.85, .687), (.96, KEEL), (1.20, KEEL), (1.45, KEEL), (1.655, KEEL)])
w = Skin(L); front(w)                                             # standard: flat end that bolts to a fuselage, or bends to the cockpit behind it
w.wrap('cowl', [XR, 1.56, 1.62, 1.655, XF, 1.70, 1.74, 1.78, 1.82, 1.86, L], flare); cap(w, L, flare(L), patch('end'), False)

# ---- nacelles: the same front with a long tail, to hang on a wing
def nacelle(lift):
    n = Skin(L); front(n); sec = tail(lift); n.wrap('nacelle', [XR, 1.58, 1.66, 1.72, 1.90, 2.12, 2.36, 2.58, 2.80, 3.00, 3.16, 3.30, 3.42, 3.50, 3.53, TAIL-.0001], sec)
    return n, lambda x, m: [pt(n, x, *q) for q in sec(min(x, TAIL-.0001))[::3]]
n, tail_ring = nacelle(.27); z, tail_ring0 = nacelle(0)

# ---- propeller: pointed spinner in front of the blades, bare hub behind it
h = Mesh(L)
SPIN = [(0, 0), (.004, .013), (.019, .036), (.047, .066), (.085, .099), (.132, .131), (.179, .157), (.226, .176), (.268, .187), (.287, .190)]
plain(h, SPIN, 36); plain(h, [(.287, .190), (.288, .194), (.322, .196), (.323, .191)], 36); h.lathe('steel', [(.323, .191), (.327, .183), (.329, .04)], 36)
for a in range(0, 360, 40): h.box('iron', .305, .197, a, (.008, .006, .034), .002)                                                  # catches round its rim
h.lathe('steel', [(.322, .10), (.470, .10), (.480, .085), (.481, .045)], 18)
for k in range(3): h.cyl('steel', XP, .115, 90+120*k, .058, .11, 'out', 14); h.cyl('iron', XP, .160, 90+120*k, .063, .025, 'out', 14)
p = Mesh(L); pitch = lambda r: math.degrees(math.atan(.75*RP*math.tan(math.radians(25))/r))
blades(p, XP, RP, 3, [(r, ch, t, min(60, pitch(r))) for r, ch, t in ((.165, .086, .086), (.26, .108, .074), (.40, .160, .052), (.60, .205, .035), (.85, .222, .025), (1.08, .208, .018), (1.27, .168, .013), (1.38, .116, .009), (RP, .040, .006))], tex=(.0, 1, 258, 514, 124))
q = Mesh(L); disc(q, XP, RP, tex=(192, 832, 188))

O = {}
for m, k in ((c, 'Core'), (b, 'Bare'), (w, 'Cowl'), (n, 'AltCowl'), (z, 'StraightCowl')): O[k] = m.obj(k, cowlmat if isinstance(m, Skin) else mat, root)
O['Cylinders'] = y.obj('Cylinders', cylmat, root)
hold = empty('PropAnim', parent=root); spin = empty('PropSpin', parent=hold)
O['Hub'] = h.obj('Hub', mat, spin); O['Blades'] = p.obj('Blades', cylmat, spin); O['Blur'] = q.obj('Blur', blurmat, spin)
for k, o in O.items(): print(k, len(o.data.polygons), 'tris')
# attachment surfaces. The propeller blades have none, so they cannot hit anything.
hull(O['Core'], 'CoreHull1', [(.0, .02), (.085, .099), (.179, .157), (.323, .194)], L, 12); hull(O['Core'], 'CoreHull2', [(.60, .092), (.69, .19), (.85, .285)], L)
hull(O['Bare'], 'BareHull1', [(.86, .59), (1.25, .59)], L); hull(O['Bare'], 'BareHull2', [(1.25, .525), (1.44, .525)], L); hull(O['Bare'], 'BareHull3', [(1.44, .40), (1.90, .53)], L)
FH = [(.517, .468), (.60, .515), (.732, .576), (.855, .604), (1.10, .606), (1.30, .606), (1.51, .604)]
hull(O['Cowl'], 'CowlHull1', FH, L); hull(O['Cowl'], 'CowlHull2', [(1.51, .600), (1.90, RB)], L)
for o, k, g in (('AltCowl', 'AltHull', tail_ring), ('StraightCowl', 'StraightHull', tail_ring0)):
    hull(O[o], k+'1', FH, L)
    hull(O[o], k+'2', [v for x in (1.51, 1.721, 2.12, 2.58) for v in g(x, 18)], L); hull(O[o], k+'3', [v for x in (2.58, 3.00, 3.30, 3.50, TAIL) for v in g(x, 18)], L)
empty('exhaustTransform', (0, -.614, L/2-1.67), 180, root)
f = sys.argv[1]+'/a74.mu'; finish(root, L, f, XP)
animate(f, 'a74')
