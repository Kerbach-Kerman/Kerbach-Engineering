"""Shvetsov ASh-82FN with the La-5FN's three-blade propeller and big spinner. Usage: python ash82.py OUTDIR
Uses kerbach_radial.png (radial_sheet.py) unchanged, with the R-1830's black blade. x = 0 is the tip of the starter dog on the spinner.
Engine 1.26 m across, propeller 3.10 m. x = 2.55 is the firewall, where it bolts to the aircraft. Looks are the same as the R-1830's."""
import sys
from propkit import *
L, XP, RP = 2.55, .52, 1.55
root, mat = start('ash82'); cylmat = radial_mat('kerbach_radial', 'KSP/Specular'); blurmat = radial_mat('kerbach_blur', 'KSP/Alpha/Translucent')

def plain(m, pts, seg):                                  # lathe in the white paint, from a strip of the sheet without panel lines, there and back
    U = lambda j: .905+.075*abs((j*6/seg) % 2-1)
    for i, ((x0, r0), (x1, r1)) in enumerate(zip(pts, pts[1:])):
        v0, v1 = (m.bv('paint', .1+.8*k/(len(pts)-1)) for k in (i, i+1))
        for j in range(seg):
            a, b = 360*j/seg, 360*(j+1)/seg; q = [(m.p(x0, r0, a), (U(j), v0)), (m.p(x1, r1, a), (U(j), v1)), (m.p(x1, r1, b), (U(j+1), v1)), (m.p(x0, r0, b), (U(j+1), v0))]
            if r0 == 0: q.pop(3)
            m.quad([p for p, _ in q], [t for _, t in q])

# ---- cylinders: two rows of seven, fins painted
y = Mesh(L); FRONT, REAR = 1.13, 1.37
CYL = [(x, a0+360*k/7) for x, a0 in ((FRONT, 90), (REAR, 90+360/14)) for k in range(7)]
for x, a in CYL:
    ribbed(y, x, a, [(.28, .084), (.44, .084)], (0, 128)); ribbed(y, x, a, [(.44, .084), (.445, .106), (.555, .106), (.592, .076), (.597, 0)], (128, 256), sx=1.05)
    for o in (-1, 1): rocker(y, x, .583, a, o*.066, (.064, .088, .135))

# ---- always shown: nose case, crankcase, blower, plumbing, the fourteen exhaust pipes
c = Mesh(L)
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
STEP = 11.5                                              # seven pipes on each side, one for each cylinder, coming out in a row
for side in (0, 180):
    mine = sorted(((a-side+180) % 360-180, x, a) for x, a in CYL if math.cos(math.radians(a-side)) > 1e-6 or (abs(math.cos(math.radians(a-side))) <= 1e-6 and (side == 0) == (math.sin(math.radians(a)) > 0)))
    assert len(mine) == 7, (side, len(mine))
    for k, (d, x, a) in enumerate(mine):
        e = side+(k-3)*STEP; s = side+d
        c.pipe('iron', [(x+.09, .53, s-7*(1 if d > 0 else -1)), (1.60, .57, side+d*.88), (1.84, .585, side+(d+(k-3)*STEP)/2), (2.02, .605, e), (2.20, .668, e)], .036, 8, 2)
        c.cyl('dark', 2.197, .667, e, .031, .012, 'along', 8)

# ---- shown without the cowl: engine mount
b = Mesh(L)
b.pipe('black', [(1.69, .43, a) for a in range(0, 361, 20)], .021, 6, 1)
for k in range(4):
    e = 45+90*k
    for o in (-26, 26): b.pipe('black', [(1.69, .43, e+o), (2.53, .54, e)], .018, 6, 1)
    b.box('iron', 2.525, .54, e, (.10, .10, .05), .008); b.cyl('iron', 1.67, .43, e, .031, .06, 'along', 8)

# ---- shown with the cowl: tight one-piece nose ring, shutters round the spinner, air intake along the top, exhaust gap and plate on each side
RC, RB = .675, .640                                      # cowl, and the body behind the exhaust gap
SIDE = 46                                                # half angle of the exhaust gap
def tube(w, band, st, seg=16, base=.54):
    """Half-round fairing on top: st = (x, half width, height of its crest above the centre line)."""
    P = lambda x, hw, top, j, k=1.: V((hw*k*math.cos(math.pi*j/seg), base+(top-base)*(k if j not in (0, seg) else 1)*math.sin(math.pi*j/seg)**.75, L/2-x))
    for (x0, *q0), (x1, *q1) in zip(st, st[1:]):
        v0, v1 = (w.bv(band, .05+.9*(x-st[0][0])/(st[-1][0]-st[0][0])) for x in (x0, x1))
        for j in range(seg): w.quad([P(x0, *q0, j), P(x1, *q1, j), P(x1, *q1, j+1), P(x0, *q0, j+1)], [(.4+.0055*j, v0), (.4+.0055*j, v1), (.4055+.0055*j, v1), (.4055+.0055*j, v0)])
    x, *q = st[0]
    for j in range(seg):
        w.quad([P(x, *q, j, .86), P(x, *q, j), P(x, *q, j+1), P(x, *q, j+1, .86)], [w.sw('iron', *u) for u in ((.3, .3), (.3, .7), (.7, .7), (.7, .3))])
        w.quad([V((0, base, L/2-x-.003)), P(x+.003, *q, j, .87), P(x+.003, *q, j+1, .87)], [w.sw('black', *u) for u in ((.5, .5), (.3, .7), (.7, .7))])
def front(w):
    w.lathe('paint', [(.80, .440), (.72, .446), (.690, .458), (.680, .476), (.688, .502), (.72, .545), (.78, .592), (.87, .632), (.99, .660), (1.12, .672), (1.32, RC)], 56, uo=-.395)
    w.lathe('paint', [(1.32, RC), (1.325, RC-.004), (1.33, RC), (2.02, RC)], 56, uo=-.395)         # both turned so that the painted louvres sit underneath
    w.lathe('dark', [(2.02, RC-.008), (1.30, RC-.012), (.99, .645), (.80, .575), (.72, .47), (.80, .440)], 40)
    w.lathe('dark', [(1.98, .56), (2.02, .56), (2.10, .625)], 40)
    for i in range(24):                                   # shutters, half open
        for r0, r1, w0, w1, dx in ((.315, .452, .040, .062, 0),):
            f = w.frame(.715+.012*(i % 2), 0, 15*i); t = math.radians(38 if i % 2 else -38); g = lambda u, r: f@V((u*math.cos(t), r, u*math.sin(t)))
            q = [g(-w0, r0), g(w0, r0), g(w1, r1), g(-w1, r1)]; T = [w.sw('iron', *u) for u in ((.35, .3), (.65, .3), (.65, .7), (.35, .7))]; w.quad(q, T); w.quad(q[::-1], T[::-1])
    def plate(band, a0, a1, r0, r1, x0, x1, n=8, t=.008):
        P = lambda i, k, d: w.p((x0, x1)[k], (r0, r1)[k]-d, a0+(a1-a0)*i/n); u = lambda i: (a0+(a1-a0)*i/n)/360
        for i in range(n):
            w.quad([P(i, 0, 0), P(i, 1, 0), P(i+1, 1, 0), P(i+1, 0, 0)], [(u(i), w.bv(band, .70)), (u(i), w.bv(band, .97)), (u(i+1), w.bv(band, .97)), (u(i+1), w.bv(band, .70))])
            w.quad([P(i, 1, 0), P(i, 1, t), P(i+1, 1, t), P(i+1, 1, 0)], [w.sw('iron', .5+.1*q, .5) for q in (0, 1, 1, 0)])
            w.quad([P(i+1, 0, 0), P(i+1, 0, t), P(i, 0, t), P(i, 0, 0)], [w.sw('iron', .5+.1*q, .5) for q in (0, 1, 1, 0)])
        for i, o in ((0, 1), (n, -1)): w.quad([P(i, 0, 0), P(i, 0, t), P(i, 1, t), P(i, 1, 0)][::o], [w.sw('iron', .5+.1*q, .5) for q in (0, 1, 1, 0)])
    for c0 in (90, 270): plate('paint', c0-90+SIDE, c0+90-SIDE, RC, RB+.004, 2.02, 2.16, 12)            # closed above and below
    for c0 in (0, 180): plate('steel', c0-SIDE+3, c0+SIDE-3, RB+.020, RB+.010, 2.215, 2.49, 10, .022)   # heat plate behind the pipes, slightly proud
    tube(w, 'paint', [(.735, .150, .672), (.79, .158, .712), (.92, .162, .742), (1.15, .160, .756), (1.45, .150, .758), (1.80, .136, .750), (2.10, .115, .728), (2.33, .085, .692), (2.50, .045, .635)])
    for a in (58, 122): w.cyl('iron', .885, .592, a, .040, .22, 'along', 12); w.cyl('dark', .776, .592, a, .031, .012, 'along', 12)      # the two gun ports
    w.box('paint', 2.24, .635, 270, (.36, .20, .50), .05); w.box('dark', 1.994, .655, 270, (.26, .115, .014), .004); w.box('dark', 2.486, .655, 270, (.26, .115, .014), .004)      # oil cooler underneath
w = Mesh(L); front(w)                                             # standard: flat end that bolts to a fuselage
w.lathe('paint', [(2.06, .610), (2.12, RB-.004), (2.20, RB), (2.55, RB)], 48, uo=.3); w.lathe('steel', [(2.55, RB), (2.551, 0)], 48)

# ---- nacelles: the same front with a long tail, to hang on a wing
TAIL, X0 = 4.40, 2.50
def nacelle(lift):
    """lift = how far the tail tip sits above the centre line: .29 keeps the top straight and sweeps the belly up, 0 is straight."""
    n = Mesh(L); front(n)
    def size(x):
        t = max(0, (x-X0)/(TAIL-X0)); return (RB if x > 2.12 else RB-.030*(2.12-x)/.06)*math.sqrt(max(0, 1-t**2.3))*(1-.12*t), lift*t**1.6
    def ring(x, m=48): h, l = size(x); return [V((h*math.cos(2*math.pi*j/m), l+h*math.sin(2*math.pi*j/m), L/2-x)) for j in range(m)]
    def skin(X, v, m=48):
        R = [ring(x) for x in X]
        for i in range(len(X)-1):
            v0, v1 = (n.bv('paint', v[0]+(v[1]-v[0])*(x-X[0])/(X[-1]-X[0])) for x in X[i:i+2])
            for j in range(m):
                k = (j+1) % m; P = [R[i][j], R[i+1][j], R[i+1][k], R[i][k]]; T = [(.3+j/m, v0), (.3+j/m, v1), (.3+(j+1)/m, v1), (.3+(j+1)/m, v0)]
                if X[i+1] == TAIL: P.pop(2); T.pop(2)
                n.quad(P, T)
    skin([2.06, 2.12, 2.30, 2.50, 2.70, 2.93, 3.17, 3.40, 3.63, 3.83], (0, 1)); skin([3.83, 3.99, 4.14, 4.26, 4.34, 4.38, TAIL], (.72, .97))
    return n, ring
n, ring = nacelle(.29); z, ring0 = nacelle(0)

# ---- propeller: big spinner with the starter dog at its tip
h = Mesh(L)
h.cyl('iron', .035, 0, 0, .030, .07, 'along', 10); h.box('iron', .022, 0, 0, (.085, .024, .030), .005)
SPIN = [(.05, 0), (.052, .034), (.075, .075), (.12, .128), (.19, .186), (.28, .238), (.38, .278), (.48, .305), (.58, .322), (.665, .328)]
plain(h, SPIN, 36); h.lathe('steel', [(.665, .328), (.672, .318), (.674, .05)], 36)
for k in range(3): h.cyl('dark', XP, .297, 90+120*k, .088, .024, 'out', 14); h.cyl('steel', XP, .30, 90+120*k, .064, .055, 'out', 12)
p = Mesh(L); pitch = lambda r: math.degrees(math.atan(.75*RP*math.tan(math.radians(27))/r))
blades(p, XP, RP, 3, [(r, ch, t, min(60, pitch(r))) for r, ch, t in ((.24, .10, .10), (.36, .140, .084), (.50, .200, .058), (.70, .245, .040), (.95, .255, .028), (1.20, .232, .020), (1.40, .182, .014), (1.50, .124, .010), (RP, .046, .007))])
q = Mesh(L); disc(q, XP, RP)

O = {}
for m, k in ((c, 'Core'), (b, 'Bare'), (w, 'Cowl'), (n, 'AltCowl'), (z, 'StraightCowl')): O[k] = m.obj(k, mat, root)
O['Cylinders'] = y.obj('Cylinders', cylmat, root)
hold = empty('PropAnim', parent=root); spin = empty('PropSpin', parent=hold)
O['Hub'] = h.obj('Hub', mat, spin); O['Blades'] = p.obj('Blades', cylmat, spin); O['Blur'] = q.obj('Blur', blurmat, spin)
for k, o in O.items(): print(k, len(o.data.polygons), 'tris')
# attachment surfaces. The propeller blades have none, so they cannot hit anything.
hull(O['Core'], 'CoreHull1', [(.0, .03), (.12, .128), (.28, .238), (.48, .305), (.665, .328)], L, 12); hull(O['Core'], 'CoreHull2', [(.75, .115), (.84, .19), (.97, .30)], L)
hull(O['Bare'], 'BareHull1', [(1.02, .62), (1.50, .62)], L); hull(O['Bare'], 'BareHull2', [(1.50, .56), (1.72, .56)], L); hull(O['Bare'], 'BareHull3', [(1.72, .45), (2.55, .57)], L)
FH = [(.680, .476), (.72, .545), (.87, .632), (1.12, .672), (2.02, RC), (2.16, .645)]
hull(O['Cowl'], 'CowlHull1', FH, L); hull(O['Cowl'], 'CowlHull2', [(2.16, RB), (2.55, RB)], L)
for o, k, g in (('AltCowl', 'AltHull', ring), ('StraightCowl', 'StraightHull', ring0)):
    hull(O[o], k+'1', FH, L)
    hull(O[o], k+'2', [v for x in (2.16, 2.50, 2.93, 3.40) for v in g(x, 18)], L); hull(O[o], k+'3', [v for x in (3.40, 3.83, 4.14, 4.34, TAIL) for v in g(x, 18)], L)
empty('exhaustTransform', (.67, 0, L/2-2.20), 180, root)
f = sys.argv[1]+'/ash82.mu'; finish(root, L, f, XP)
animate(f, 'ash82')
