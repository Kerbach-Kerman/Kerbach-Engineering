"""Fiat A.74 R.C.38 with the Fiat CR.42's three-blade propeller and pointed spinner. Usage: python a74.py OUTDIR
Its own picture is kerbach_a74.png (a74_sheet.py). x = 0 is the tip of the spinner.
Engine 1.195 m across, propeller 2.90 m. x = 1.90 is the firewall, where it bolts to the aircraft. Looks are the same as the R-1830's."""
import sys
from propkit import *
L, XP, RP = 1.90, .385, 1.45
root, mat = start('a74'); cylmat = radial_mat('kerbach_radial', 'KSP/Specular', 'kerbach_a74'); blurmat = radial_mat('kerbach_blur', 'KSP/Alpha/Translucent', 'kerbach_a74')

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
    for o in (-1, 1): rocker(y, x, .556, a, o*.068, (.070, .076, .150))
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
EX, XC, RQ = (-54, 234), 1.40, .485                      # outlets, where the collector sits
for e, s in zip(EX, (1, -1)):
    c.pipe('iron', [(XC, RQ, e+s*k) for k in range(0, 139, 9)], .038, 8, 1)                                                         # from the top down to the outlet
    c.pipe('iron', [(XC, RQ, 270+s*2), (XC, RQ, 270+s*14), (XC, RQ, 270+s*26), (XC, RQ, e)], .034, 8, 1)
    P = [(XC-.01, RQ-.02, e), (1.45, .56, e), (1.52, .655, e), (1.62, .715, e), (1.72, .728, e)]
    c.pipe('iron', P, .064, 12, 3); c.pipe('iron', [(1.69, .727, e), (1.712, .728, e)], .070, 12, 1); c.cyl('dark', 1.7215, .728, e, .056, .008, 'along', 12)
for x, a in CYL: c.pipe('iron', [(x+.085, .49, a-6), (1.34, .495, a-6), (XC, RQ, a-4)], .027, 6, 1)

# ---- shown without the cowl: engine mount
b = Mesh(L)
b.pipe('black', [(1.45, .385, a) for a in range(0, 361, 20)], .019, 6, 1)
for k in range(4):
    e = 45+90*k
    for o in (-26, 26): b.pipe('black', [(1.45, .385, e+o), (1.88, .50, e)], .016, 6, 1)
    b.box('iron', 1.875, .50, e, (.09, .09, .05), .008); b.cyl('iron', 1.435, .385, e, .028, .055, 'along', 8)

# ---- shown with the cowl: wide nose ring, two straps, a blister over every rocker box, flaps, chin intake
RC, RB = .632, .605
FL = [(-30+i*21.2, -30+(i+1)*21.2) for i in range(5)]     # five cowl flaps a side, above the exhaust
def blister(w, x, a, r, l=.050, h=.030, t=.024, seg=10):
    """Teardrop bump, round in front and drawn out behind."""
    f = w.frame(x, r, a); out = []
    for k, z in ((1, 0), (.72, .72), (0, 1)):
        out.append([f@V((h*k*math.cos(q), t*z-.003, l*k*math.sin(q)*(1 if math.sin(q) > 0 else 1.7))) for q in (2*math.pi*j/seg for j in range(seg))])
    U = lambda j, k: (.92+.03*math.cos(2*math.pi*j/seg)*(1-k/2), w.bv('paint', .5+.08*math.sin(2*math.pi*j/seg)*(1-k/2)))
    for j in range(seg):
        n = (j+1) % seg; w.quad([out[0][j], out[1][j], out[1][n], out[0][n]], [U(j, 0), U(j, 1), U(j+1, 1), U(j+1, 0)]); w.quad([out[1][j], out[2][j], out[1][n]], [U(j, 1), U(j, 2), U(j+1, 1)])
def chin(w, st, seg=16, base=.50):
    """Half-round fairing underneath: st = (x, half width, depth of its keel below the centre line)."""
    P = lambda x, hw, low, j, k=1.: V((-hw*k*math.cos(math.pi*j/seg), -(base+(low-base)*(k if j not in (0, seg) else 1)*math.sin(math.pi*j/seg)**.62), L/2-x))
    for (x0, *q0), (x1, *q1) in zip(st, st[1:]):
        v0, v1 = (w.bv('paint', .05+.9*(x-st[0][0])/(st[-1][0]-st[0][0])) for x in (x0, x1)); u = lambda j: .905+.075*j/seg
        for j in range(seg): w.quad([P(x0, *q0, j), P(x1, *q1, j), P(x1, *q1, j+1), P(x0, *q0, j+1)], [(u(j), v0), (u(j), v1), (u(j+1), v1), (u(j+1), v0)])
    for (x, *q), o, d in ((st[0], 1, .004), (st[-1], -1, -.004)):                                                                   # both ends open: lip and dark hollow
        for j in range(seg):
            w.quad([P(x, *q, j, .90), P(x, *q, j), P(x, *q, j+1), P(x, *q, j+1, .90)][::o], [w.sw('white', *u) for u in ((.3, .3), (.3, .7), (.7, .7), (.7, .3))][::o])
            w.quad([V((0, -base, L/2-x-d)), P(x+d, *q, j, .91), P(x+d, *q, j+1, .91)][::o], [w.sw('black', *u) for u in ((.5, .5), (.3, .7), (.7, .7))][::o])
def front(w):
    ring = [(.665, .425), (.62, .430), (.590, .440), (.580, .455), (.586, .474), (.610, .505), (.65, .537), (.71, .572), (.78, .601), (.85, .620)]
    plain(w, ring+[(.868, .624), (.870, .631), (.890, .632), (.892, .626)], 56)              # one smooth piece
    w.lathe('paint', [(.892, .626), (1.00, RC-.001), (1.10, RC), (1.218, .628), (1.220, .635), (1.240, .634), (1.242, .627), (1.37, .618)], 56, uo=-.395)
    w.lathe('dark', [(1.37, .610), (1.10, .622), (.90, .616), (.75, .575), (.66, .520), (.63, .470), (.665, .425)], 40)
    for x, a in CYL:                                      # one bump for each of the 28 rocker boxes
        for o in (-1, 1):
            if (a+o*7) % 360 < 258 or (a+o*7) % 360 > 282: blister(w, x-.005 if x == FRONT else x-.03, a+o*7, .626)
    for a in (33, 147, 213, 327):                         # hinges and catches along the panel joints
        for x in (.94, 1.05, 1.16): w.box('iron', x, .632, a, (.030, .012, .045), .004)
    def plate(a0, a1, r0, r1, x0, x1, n=4, t=.008):
        P = lambda i, k, d: w.p((x0, x1)[k], (r0, r1)[k]-d, a0+(a1-a0)*i/n); u = lambda i: (a0+(a1-a0)*i/n)/360
        for i in range(n):
            w.quad([P(i, 0, 0), P(i, 1, 0), P(i+1, 1, 0), P(i+1, 0, 0)], [(u(i), w.bv('paint', .70)), (u(i), w.bv('paint', .99)), (u(i+1), w.bv('paint', .99)), (u(i+1), w.bv('paint', .70))])
            w.quad([P(i+1, 0, t), P(i+1, 1, t), P(i, 1, t), P(i, 0, t)], [(u(i), w.bv('dark', q)) for q in (.1, .9, .9, .1)])
            w.quad([P(i, 1, 0), P(i, 1, t), P(i+1, 1, t), P(i+1, 1, 0)], [w.sw('iron', .5+.1*q, .5) for q in (0, 1, 1, 0)])
        for i, o in ((0, 1), (n, -1)): w.quad([P(i, 0, 0), P(i, 0, t), P(i, 1, t), P(i, 1, 0)][::o], [w.sw('iron', .5+.1*q, .5) for q in (0, 1, 1, 0)])
    for a0, a1 in FL: plate(a0+.6, a1-.6, .617, .640, 1.372, 1.51); plate(180-a1+.6, 180-a0-.6, .617, .640, 1.372, 1.51)
    plate(76.5, 103.5, .617, .612, 1.372, 1.53); plate(250, 290, .617, .610, 1.372, 1.53, 6)                                      # fixed on top and at the chin
    w.lathe('dark', [(1.33, .555), (1.44, .555), (1.52, .590)], 40)
    chin(w, [(.665, .150, .640), (.70, .172, .672), (.76, .188, .700), (.86, .196, .718), (1.00, .194, .722), (1.18, .182, .718), (1.36, .160, .706), (1.55, .125, .685), (1.60, .115, .678)])
w = Mesh(L); front(w)                                             # standard: flat end that bolts to a fuselage
w.lathe('paint', [(1.50, .590), (1.56, .601), (1.66, RB), (1.90, RB)], 48, uo=.3); w.lathe('steel', [(1.90, RB), (1.901, 0)], 48)

# ---- nacelles: the same front with a long tail, to hang on a wing
TAIL, X0 = 3.55, 1.72
def nacelle(lift):
    """lift = how far the tail tip sits above the centre line: .27 keeps the top straight and sweeps the belly up, 0 is straight."""
    n = Mesh(L); front(n)
    def size(x):
        t = max(0, (x-X0)/(TAIL-X0)); return (RB*math.sqrt(max(0, 1-t**2.3))*(1-.12*t) if x > X0 else RB-.015*max(0, (1.66-x)/.16)**2), lift*t**1.6
    def ring(x, m=48): h, l = size(x); return [V((h*math.cos(2*math.pi*j/m), l+h*math.sin(2*math.pi*j/m), L/2-x)) for j in range(m)]
    def skin(X, v, m=48):
        R = [ring(x) for x in X]
        for i in range(len(X)-1):
            v0, v1 = (n.bv('paint', v[0]+(v[1]-v[0])*(x-X[0])/(X[-1]-X[0])) for x in X[i:i+2])
            for j in range(m):
                k = (j+1) % m; P = [R[i][j], R[i+1][j], R[i+1][k], R[i][k]]; T = [(.3+j/m, v0), (.3+j/m, v1), (.3+(j+1)/m, v1), (.3+(j+1)/m, v0)]
                if X[i+1] == TAIL: P.pop(2); T.pop(2)
                n.quad(P, T)
    skin([1.50, 1.58, 1.66, 1.72, 1.90, 2.12, 2.36, 2.58, 2.80, 3.00], (0, 1)); skin([3.00, 3.16, 3.30, 3.42, 3.50, 3.53, TAIL], (.72, .97))
    return n, ring
n, ring = nacelle(.27); z, ring0 = nacelle(0)

# ---- propeller: pointed spinner in front of the blades, bare hub behind it
h = Mesh(L)
SPIN = [(0, 0), (.004, .014), (.020, .038), (.05, .070), (.09, .104), (.14, .139), (.19, .166), (.24, .186), (.285, .198), (.305, .201)]
plain(h, SPIN, 36); plain(h, [(.305, .201), (.306, .206), (.340, .208), (.341, .203)], 36); h.lathe('steel', [(.341, .203), (.345, .195), (.347, .04)], 36)
for a in range(0, 360, 40): h.box('iron', .323, .209, a, (.008, .006, .034), .002)                                                  # catches round its rim
h.lathe('steel', [(.340, .10), (.445, .10), (.455, .085), (.456, .045)], 18)
for k in range(3): h.cyl('steel', XP, .115, 90+120*k, .058, .11, 'out', 14); h.cyl('iron', XP, .160, 90+120*k, .063, .025, 'out', 14)
p = Mesh(L); pitch = lambda r: math.degrees(math.atan(.75*RP*math.tan(math.radians(25))/r))
blades(p, XP, RP, 3, [(r, ch, t, min(60, pitch(r))) for r, ch, t in ((.165, .086, .086), (.26, .108, .074), (.40, .160, .052), (.60, .205, .035), (.85, .222, .025), (1.08, .208, .018), (1.27, .168, .013), (1.38, .116, .009), (RP, .040, .006))], tex=(.0, 1, 258, 514, 124))
q = Mesh(L); disc(q, XP, RP, tex=(192, 832, 188))

O = {}
for m, k in ((c, 'Core'), (b, 'Bare'), (w, 'Cowl'), (n, 'AltCowl'), (z, 'StraightCowl')): O[k] = m.obj(k, mat, root)
O['Cylinders'] = y.obj('Cylinders', cylmat, root)
hold = empty('PropAnim', parent=root); spin = empty('PropSpin', parent=hold)
O['Hub'] = h.obj('Hub', mat, spin); O['Blades'] = p.obj('Blades', cylmat, spin); O['Blur'] = q.obj('Blur', blurmat, spin)
for k, o in O.items(): print(k, len(o.data.polygons), 'tris')
# attachment surfaces. The propeller blades have none, so they cannot hit anything.
hull(O['Core'], 'CoreHull1', [(.0, .02), (.09, .104), (.19, .166), (.341, .205)], L, 12); hull(O['Core'], 'CoreHull2', [(.60, .092), (.69, .19), (.85, .285)], L)
hull(O['Bare'], 'BareHull1', [(.86, .59), (1.25, .59)], L); hull(O['Bare'], 'BareHull2', [(1.25, .525), (1.44, .525)], L); hull(O['Bare'], 'BareHull3', [(1.44, .40), (1.90, .53)], L)
FH = [(.580, .455), (.65, .537), (.78, .601), (.88, .630), (1.10, .634), (1.24, .634), (1.51, .632)]
hull(O['Cowl'], 'CowlHull1', FH, L); hull(O['Cowl'], 'CowlHull2', [(1.51, .600), (1.90, RB)], L)
for o, k, g in (('AltCowl', 'AltHull', ring), ('StraightCowl', 'StraightHull', ring0)):
    hull(O[o], k+'1', FH, L)
    hull(O[o], k+'2', [v for x in (1.51, 1.721, 2.12, 2.58) for v in g(x, 18)], L); hull(O[o], k+'3', [v for x in (2.58, 3.00, 3.30, 3.50, TAIL) for v in g(x, 18)], L)
empty('exhaustTransform', (0, -.589, L/2-1.72), 180, root)
f = sys.argv[1]+'/a74.mu'; finish(root, L, f, XP)
animate(f, 'a74')
