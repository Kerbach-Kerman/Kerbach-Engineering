"""Nakajima Sakae 12 (NK1C) with the A6M2 Zero's three-blade propeller and spinner. Usage: python sakae12.py OUTDIR
Needs kerbach_radial.png (radial_sheet.py) next to the shared sheet. x = 0 is the tip of the spinner.
Engine 1.15 m across, propeller 2.90 m. x = 2.00 is the firewall, where it bolts to the aircraft. Looks are the same as the R-1830's."""
import sys
from propkit import *
L, XP, RP = 2.00, .40, 1.45
root, mat = start('sakae12'); cylmat = radial_mat('kerbach_radial', 'KSP/Specular'); blurmat = radial_mat('kerbach_blur', 'KSP/Alpha/Translucent')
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
c.lathe('steel', [(.50, 0), (.50, .050), (.64, .050)], 16)
painted(c, 'blue', [(.63, .048), (.63, .105), (.645, .118), (.68, .124), (.70, .165), (.74, .205), (.80, .232), (.83, .238)], 28)
c.lathe('steel', [(.83, .238), (.83, .268), (.855, .268), (.86, .255), (.92, .268), (1.08, .275), (1.27, .268)], 28)
c.lathe('alu', [(1.27, .268), (1.28, .35), (1.33, .365), (1.39, .35), (1.43, .30)], 28)
c.lathe('cast', [(1.43, .30), (1.47, .285), (1.49, .315), (1.60, .315), (1.64, .28), (1.69, .20), (1.77, .18), (1.775, 0)], 28)
c.bolts(.828, .253, 21, .010); c.bolts(.628, .092, 8, .008)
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
EX = (215, 325)                                                   # one exhaust pipe low on each side
for e, s in zip(EX, (-1, 1)): b.pipe('iron', [(1.41, .445, e), (1.48, .48, e), (1.64, .515, e), (1.76, .525, e)], .056, 8, 2); b.cyl('dark', 1.758, .525, e, .048, .012, 'along', 10)
for x, a in CYL: b.pipe('iron', [(x+.085, .47, a-6), (1.36, .475, a-6), (1.41, .45, a-4)], .028, 6, 1)
b.pipe('black', [(1.46, .375, a) for a in range(0, 361, 20)], .019, 6, 1)
for k in range(4):
    e = 45+90*k
    for o in (-26, 26): b.pipe('black', [(1.46, .375, e+o), (1.98, .50, e)], .016, 6, 1)
    b.box('iron', 1.975, .50, e, (.09, .09, .05), .008); b.cyl('iron', 1.445, .375, e, .028, .055, 'along', 8)

# ---- shown with the cowl: smooth one-piece ring with two gun troughs on top, flaps, chin intake, oil cooler
RC = .615
FL = [(-46+i*23, -23+i*23) for i in range(4)]                     # four cowl flaps a side, a little open
TROUGH = (70, 110)
def front(w):
    prof = [(.735, .425), (.712, .432), (.700, .450), (.705, .474), (.735, .510), (.79, .548), (.88, .583), (.99, .604), (1.12, .613), (1.24, RC), (1.36, .612)]
    dip = {.735: .012, .79: .036, .88: .040, .99: .032, 1.12: .016}                    # troughs run out towards the back
    XS = [q[0] for q in prof]; seg = 72
    for i in range(len(prof)-1):
        (x0, r0), (x1, r1) = prof[i], prof[i+1]; v0, v1 = i/(len(prof)-1), (i+1)/(len(prof)-1); d0, d1 = (dip.get(x, 0) if k > 3 else 0 for x, k in ((x0, i), (x1, i+1)))
        for j in range(seg):
            a0, a1 = 360*j/seg, 360*(j+1)/seg; f = lambda r, d, a: r-(d if a in TROUGH else 0)
            w.quad([w.p(x0, f(r0, d0, a0), a0), w.p(x1, f(r1, d1, a0), a0), w.p(x1, f(r1, d1, a1), a1), w.p(x0, f(r0, d0, a1), a1)], [(j/seg, w.bv('paint', v0)), (j/seg, w.bv('paint', v1)), ((j+1)/seg, w.bv('paint', v1)), ((j+1)/seg, w.bv('paint', v0))])
    for a in TROUGH: w.pipe('black', [(.755, .488, a), (.79, .515, a), (.88, .546, a), (.99, .575, a), (1.12, .594, a)], .026, 8, 1)        # blast tubes lying in them
    w.lathe('dark', [(1.36, .604), (1.05, .560), (.88, .530), (.79, .490), (.735, .425)], 40)
    def plate(a0, a1, r0, r1, x0, x1, n=4, t=.008):
        P = lambda i, k, d: w.p((x0, x1)[k], (r0, r1)[k]-d, a0+(a1-a0)*i/n); u = lambda i: (a0+(a1-a0)*i/n)/360
        for i in range(n):
            w.quad([P(i, 0, 0), P(i, 1, 0), P(i+1, 1, 0), P(i+1, 0, 0)], [(u(i), w.bv('paint', .70)), (u(i), w.bv('paint', .99)), (u(i+1), w.bv('paint', .99)), (u(i+1), w.bv('paint', .70))])
            w.quad([P(i+1, 0, t), P(i+1, 1, t), P(i, 1, t), P(i, 0, t)], [(u(i), w.bv('dark', q)) for q in (.1, .9, .9, .1)])
            w.quad([P(i, 1, 0), P(i, 1, t), P(i+1, 1, t), P(i+1, 1, 0)], [w.sw('iron', .5+.1*q, .5) for q in (0, 1, 1, 0)])
    for c0 in (0, 180):
        for a0, a1 in FL: plate(c0+a0+1, c0+a1-1, .612, .640, 1.365, 1.56)
    for c0 in (90, 270): plate(c0-43.5, c0+43.5, .612, .606, 1.365, 1.56, 9)
    w.lathe('dark', [(1.39, .455), (1.49, .52), (1.56, .580)], 40)
    w.box('paint', .90, .565, 270, (.20, .11, .32), .024); w.box('dark', .741, .572, 270, (.15, .060, .012), .003)     # carburettor intake at the chin
    w.box('paint', 1.70, .600, 270, (.30, .20, .46), .045); w.box('dark', 1.474, .610, 270, (.21, .12, .014), .004)     # oil cooler scoop behind it
    w.box('dark', 1.926, .610, 270, (.21, .12, .014), .004)
    for e in EX: w.pipe('iron', [(1.42, .55, e), (1.55, .600, e), (1.74, .628, e)], .056, 10, 2); w.cyl('dark', 1.738, .628, e, .046, .012, 'along', 10)
w = Mesh(L); front(w)                                             # standard: flat end that bolts to a fuselage
w.lathe('paint', [(1.54, .582), (1.62, .594), (1.75, .600), (2.00, .600)], 40, uo=.3); w.lathe('steel', [(2.00, .600), (2.001, 0)], 40)

# ---- nacelles: the same front with a long tail, to hang on a wing
TAIL = 3.65
def nacelle(lift):
    """lift = how far the tail tip sits above the centre line: .27 keeps the top straight and sweeps the belly up, 0 is straight."""
    n = Mesh(L); front(n)
    def size(x):
        t = max(0, (x-1.75)/(TAIL-1.75)); h = .600*math.sqrt(max(0, 1-t**2.3))*(1-.12*t)
        return (.582+.018*math.sin(math.pi/2*(x-1.54)/.21) if x < 1.75 else h), lift*t**1.6
    def ring(x, m=40): h, l = size(x); return [V((h*math.cos(2*math.pi*j/m), l+h*math.sin(2*math.pi*j/m), L/2-x)) for j in range(m)]
    def skin(X, v):
        R = [ring(x) for x in X]
        for i in range(len(X)-1):
            v0, v1 = (n.bv('paint', v[0]+(v[1]-v[0])*(x-X[0])/(X[-1]-X[0])) for x in X[i:i+2])
            for j in range(40):
                k = (j+1) % 40; P = [R[i][j], R[i+1][j], R[i+1][k], R[i][k]]; T = [(.3+j/40, v0), (.3+j/40, v1), (.3+(j+1)/40, v1), (.3+(j+1)/40, v0)]
                if X[i+1] == TAIL: P.pop(2); T.pop(2)
                n.quad(P, T)
    skin([1.54, 1.62, 1.75, 1.95, 2.18, 2.42, 2.65, 2.88, 3.08], (0, 1)); skin([3.08, 3.24, 3.39, 3.51, 3.59, 3.63, TAIL], (.72, .97))
    return n, ring
n, ring = nacelle(.27); z, ring0 = nacelle(0)

# ---- propeller
h = Mesh(L)
SPIN = [(0, 0), (.006, .022), (.03, .056), (.08, .098), (.15, .142), (.24, .184), (.34, .216), (.45, .238), (.56, .250), (.585, .250)]
h.lathe('alu', SPIN, 28); h.lathe('steel', [(.585, .250), (.590, .240), (.592, .045)], 28)
for k in range(3): h.cyl('dark', XP, .222, 90+120*k, .076, .020, 'out', 14); h.cyl('steel', XP, .225, 90+120*k, .056, .05, 'out', 12)
p = Mesh(L); pitch = lambda r: math.degrees(math.atan(.75*RP*math.tan(math.radians(26))/r))
blades(p, XP, RP, 3, [(r, ch, t, min(62, pitch(r))) for r, ch, t in ((.18, .088, .088), (.30, .112, .074), (.45, .165, .050), (.65, .205, .035), (.90, .213, .025), (1.12, .192, .018), (1.30, .150, .013), (1.40, .102, .009), (RP, .038, .006))], tex=(.501, .999, 514, 578, 60))
q = Mesh(L); disc(q, XP, RP, tex=(704, 832, 188))

O = {}
for m, k in ((c, 'Core'), (b, 'Bare'), (w, 'Cowl'), (n, 'AltCowl'), (z, 'StraightCowl')): O[k] = m.obj(k, mat, root)
O['Cylinders'] = y.obj('Cylinders', cylmat, root)
hold = empty('PropAnim', parent=root); spin = empty('PropSpin', parent=hold)
O['Hub'] = h.obj('Hub', mat, spin); O['Blades'] = p.obj('Blades', cylmat, spin); O['Blur'] = q.obj('Blur', blurmat, spin)
for k, o in O.items(): print(k, len(o.data.polygons), 'tris')
# attachment surfaces. The propeller blades have none, so they cannot hit anything.
hull(O['Core'], 'CoreHull1', [(.0, .02), (.15, .142), (.34, .216), (.585, .25)], L, 12); hull(O['Core'], 'CoreHull2', [(.62, .10), (.70, .18), (.83, .27)], L)
hull(O['Bare'], 'BareHull1', [(.88, .565), (1.29, .565)], L); hull(O['Bare'], 'BareHull2', [(1.29, .49), (1.46, .49)], L); hull(O['Bare'], 'BareHull3', [(1.46, .39), (2.00, .53)], L)
hull(O['Cowl'], 'CowlHull1', [(.700, .450), (.79, .548), (.99, .604), (1.36, .615), (1.56, .610)], L); hull(O['Cowl'], 'CowlHull2', [(1.56, .597), (2.00, .600)], L)
for o, k, g in (('AltCowl', 'AltHull', ring), ('StraightCowl', 'StraightHull', ring0)):
    hull(O[o], k+'1', [(.700, .450), (.79, .548), (.99, .604), (1.36, .615), (1.56, .610)], L)
    hull(O[o], k+'2', [v for x in (1.56, 1.751, 2.18, 2.65) for v in g(x, 18)], L); hull(O[o], k+'3', [v for x in (2.65, 3.08, 3.39, 3.59, TAIL) for v in g(x, 18)], L)
empty('exhaustTransform', (0, -.36, L/2-1.76), 180, root)
f = sys.argv[1]+'/sakae12.mu'; finish(root, L, f, XP)
animate(f, 'sakae12')
