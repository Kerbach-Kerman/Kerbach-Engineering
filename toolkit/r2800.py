"""Pratt & Whitney R-2800-8 Double Wasp with the F4U-1 Corsair's three-blade propeller. Usage: python r2800.py OUTDIR
Needs kerbach_radial.png (radial_sheet.py) next to the shared sheet, unchanged. x = 0 is the tip of the propeller hub.
Engine 1.34 m across, propeller 4.06 m (13 ft 4 in). x = 2.45 is the firewall, where it bolts to the aircraft. Looks are the same as the R-1830's."""
import sys
from propkit import *
L, XP, RP = 2.45, .44, 2.032
root, mat = start('r2800'); cylmat = radial_mat('kerbach_radial', 'KSP/Specular'); blurmat = radial_mat('kerbach_blur', 'KSP/Alpha/Translucent')
def painted(m, sw, pts, seg, at=None):                   # lathe in one plain colour of the sheet, around the centre line or a line of its own
    P = (lambda x, r, a: at@V((r*math.cos(math.radians(a)), r*math.sin(math.radians(a)), -x))) if at else m.p
    for (x0, r0), (x1, r1) in zip(pts, pts[1:]):
        for j in range(seg):
            a, b = 360*j/seg, 360*(j+1)/seg; q = [(P(x0, r0, a), (.3, .3)), (P(x1, r1, a), (.3, .7)), (P(x1, r1, b), (.7, .7)), (P(x0, r0, b), (.7, .3))]
            if r0 < 1e-6: q.pop(3)
            elif r1 < 1e-6: q.pop(2)
            m.quad([k for k, _ in q], [m.sw(sw, *k) for _, k in q])

# ---- cylinders: two rows of nine, fins painted
y = Mesh(L); FRONT, REAR = 1.17, 1.41
CYL = [(x, a0+360*k/9) for x, a0 in ((FRONT, 110), (REAR, 90)) for k in range(9)]
for x, a in CYL:
    ribbed(y, x, a, [(.30, .080), (.475, .080)], (0, 128)); ribbed(y, x, a, [(.475, .080), (.48, .106), (.605, .106), (.640, .076), (.645, 0)], (128, 256), sx=1.05)
    for o in (-1, 1): rocker(y, x, .628, a, o*.066, (.062, .085, .135))

# ---- always shown: long blue-grey nose case, crankcase, blower, accessories
c = Mesh(L)
c.lathe('steel', [(.54, 0), (.54, .060), (.70, .060)], 16)
painted(c, 'blue', [(.68, .058), (.68, .118), (.70, .130), (.725, .134), (.74, .185), (.785, .232), (.85, .264), (.93, .282), (.955, .285)], 32)
painted(c, 'black', [(.955, .285), (.955, .318), (.985, .318), (.99, .30)], 32)
c.lathe('steel', [(.99, .30), (1.08, .305), (1.29, .312), (1.52, .305)], 32)
c.lathe('alu', [(1.52, .305), (1.53, .42), (1.58, .440), (1.66, .425), (1.70, .36)], 32)
c.lathe('cast', [(1.70, .36), (1.74, .33), (1.76, .375), (1.80, .395), (1.92, .395), (1.96, .36), (1.99, .29), (2.10, .27), (2.13, .20), (2.20, .18), (2.205, 0)], 32)      # second supercharger stage at the back
c.bolts(.953, .302, 27, .011, 'brass'); c.bolts(.678, .108, 10, .009, 'brass')
for a in (52, 128): painted(c, 'black', [(-.10, 0), (-.095, .045), (-.07, .078), (-.03, .094), (.05, .094), (.09, .08)], 14, c.frame(.86, .335, a)@M.Rotation(math.radians(-14), 4, 'X')); c.cyl('black', .92, .29, a, .07, .10, 'out', 12)  # domed magnetos on the nose
c.box('black', .80, .29, 90, (.10, .15, .12), .016); c.cyl('black', .80, .385, 90, .034, .06, 'out', 10)                          # propeller governor
c.box('blue', .87, .30, 270, (.17, .13, .20), .024); c.cyl('brass', .87, .37, 270, .024, .02, 'out', 8)                          # oil sump
IG = .34; c.pipe('black', [(1.005, IG, a) for a in range(0, 361, 15)], .016, 6, 1)
for x, a in CYL:
    front = x == FRONT; top = x-(.112 if front else .10)
    for o in (-1, 1): c.pipe('copper', [(1.005, IG, a+o*2.2), (1.02, .42, a+o*2.6), (top if front else 1.23, .545, a+o*(4.5 if front else 1.2)), (x-.06, .59, a+o*(4.5 if front else 2))], .0075, 4, 1)      # two plug leads each
    for o in (-1, 1): c.pipe('black', [(1.015, .30, a+o*(3.6 if front else 4.6)), (top+.03 if front else 1.29, .605, a+o*6.0)], .014, 6, 1)                 # pushrod tubes
    c.pipe('black', [(1.59, .41, a+7), (1.60, .49, a+7), (x+.14, .575, a+6), (x+.065, .555, a+5)], .031, 6, 1)                      # intake pipes
for s in (0, 180): c.box('cast', 1.86, .42, s, (.24, .16, .17), .024); c.pipe('cast' if 'cast' in SWATCH else 'iron', [(1.86, .45, s), (1.86, .50, s+12*(1 if s == 0 else -1)), (1.72, .46, s+22*(1 if s == 0 else -1)), (1.63, .41, s+24*(1 if s == 0 else -1))], .055, 8, 2)      # ducts between the stages
c.box('cast', 1.87, .43, 90, (.26, .16, .18), .02); c.box('dark', 1.87, .515, 90, (.21, .012, .13), .003)                       # carburettor
c.cyl('steel', 2.26, .10, 90, .070, .17, 'along', 12); c.cyl('black', 2.23, .16, 200, .060, .15, 'along', 12); c.cyl('red', 2.22, .16, 340, .048, .12, 'along', 10); c.cyl('brass', 2.22, .15, 270, .036, .12, 'along', 10)
c.pipe('copper', [(1.80, .39, 245), (1.92, .42, 235), (2.08, .30, 222), (2.19, .17, 212)], .014, 5, 2)

# ---- shown without the cowl: exhaust collector and the engine mount
b = Mesh(L)
b.pipe('iron', [(1.68, .535, a) for a in range(-65, 246, 10)], .047, 8, 1)
EX = [270+s*o for s in (-1, 1) for o in (17, 27, 37)]             # three stacks low on each side
for e in EX: b.pipe('iron', [(1.68, .535, e), (1.76, .57, e), (1.92, .60, e), (2.04, .61, e)], .046, 8, 2); b.cyl('dark', 2.038, .61, e, .038, .012, 'along', 10)
for s in (-1, 1): b.pipe('iron', [(1.68, .535, 270+s*a) for a in (17, 22, 27, 32, 37)], .047, 8, 1)
for x, a in CYL: b.pipe('iron', [(x+.09, .555, a-5), (1.62, .56, a-5), (1.68, .54, a-3)], .032, 6, 1)
b.pipe('iron', [(1.76, .455, a) for a in range(0, 361, 20)], .022, 6, 1)
for k in range(4):
    e = 45+90*k
    for o in (-26, 26): b.pipe('iron', [(1.76, .455, e+o), (2.43, .60, e)], .019, 6, 1)
    b.box('iron', 2.425, .60, e, (.11, .11, .05), .008); b.cyl('iron', 1.745, .455, e, .033, .065, 'along', 8)

# ---- shown with the cowl: the Corsair's smooth ring (its air scoops are in the wings), many small flaps, a sealed panel on top
RC = .722
FL = [(-50+i*14.5, -50+(i+1)*14.5) for i in range(8)]             # eight cowl flaps a side, a little open
def front(w):
    w.lathe('paint', [(.915, .505), (.885, .512), (.872, .532), (.878, .560), (.905, .598), (.96, .640), (1.05, .680), (1.16, .705), (1.29, .717), (1.44, RC), (1.62, .720)], 48)
    w.lathe('dark', [(1.62, .712), (1.20, .695), (1.05, .668), (.95, .610), (.915, .505)], 48)
    def plate(a0, a1, r0, r1, x0, x1, n=2, t=.008):
        P = lambda i, k, d: w.p((x0, x1)[k], (r0, r1)[k]-d, a0+(a1-a0)*i/n); u = lambda i: (a0+(a1-a0)*i/n)/360
        for i in range(n):
            w.quad([P(i, 0, 0), P(i, 1, 0), P(i+1, 1, 0), P(i+1, 0, 0)], [(u(i), w.bv('paint', .70)), (u(i), w.bv('paint', .99)), (u(i+1), w.bv('paint', .99)), (u(i+1), w.bv('paint', .70))])
            w.quad([P(i+1, 0, t), P(i+1, 1, t), P(i, 1, t), P(i, 0, t)], [(u(i), w.bv('dark', q)) for q in (.1, .9, .9, .1)])
            w.quad([P(i, 1, 0), P(i, 1, t), P(i+1, 1, t), P(i+1, 1, 0)], [w.sw('iron', .5+.1*q, .5) for q in (0, 1, 1, 0)])
    for a0, a1 in FL: plate(a0+.6, a1-.6, .719, .757, 1.625, 1.84); plate(180-a1+.6, 180-a0-.6, .719, .757, 1.625, 1.84)
    plate(66.6, 113.4, .719, .713, 1.625, 1.84, 6); plate(230.6, 309.4, .719, .713, 1.625, 1.84, 10)
    w.lathe('dark', [(1.66, .54), (1.76, .62), (1.84, .682)], 48)
    for e in EX: w.pipe('iron', [(1.70, .60, e), (1.83, .672, e), (1.94, .715, e), (2.06, .728, e)], .047, 10, 2); w.cyl('dark', 2.058, .728, e, .037, .012, 'along', 10)
w = Mesh(L); front(w)                                             # standard: flat end that bolts to a fuselage
w.lathe('paint', [(1.82, .683), (1.90, .698), (2.05, .706), (2.45, .706)], 48, uo=.3); w.lathe('steel', [(2.45, .706), (2.451, 0)], 48)

# ---- nacelles: the same front with a long tail, to hang on a wing
TAIL = 4.45
def nacelle(lift):
    """lift = how far the tail tip sits above the centre line: .32 keeps the top straight and sweeps the belly up, 0 is straight."""
    n = Mesh(L); front(n)
    def size(x):
        t = max(0, (x-2.05)/(TAIL-2.05)); h = .706*math.sqrt(max(0, 1-t**2.3))*(1-.12*t)
        return (.683+.023*math.sin(math.pi/2*(x-1.82)/.23) if x < 2.05 else h), lift*t**1.6
    def ring(x, m=40): h, l = size(x); return [V((h*math.cos(2*math.pi*j/m), l+h*math.sin(2*math.pi*j/m), L/2-x)) for j in range(m)]
    def skin(X, v):
        R = [ring(x) for x in X]
        for i in range(len(X)-1):
            v0, v1 = (n.bv('paint', v[0]+(v[1]-v[0])*(x-X[0])/(X[-1]-X[0])) for x in X[i:i+2])
            for j in range(40):
                k = (j+1) % 40; P = [R[i][j], R[i+1][j], R[i+1][k], R[i][k]]; T = [(.3+j/40, v0), (.3+j/40, v1), (.3+(j+1)/40, v1), (.3+(j+1)/40, v0)]
                if X[i+1] == TAIL: P.pop(2); T.pop(2)
                n.quad(P, T)
    skin([1.82, 1.90, 2.05, 2.29, 2.58, 2.87, 3.16, 3.45, 3.71], (0, 1)); skin([3.71, 3.92, 4.11, 4.26, 4.37, 4.425, TAIL], (.72, .97))
    return n, ring
n, ring = nacelle(.32); z, ring0 = nacelle(0)

# ---- propeller: no spinner, tall Hydromatic dome
h = Mesh(L)
h.lathe('alu', [(0, 0), (.004, .040), (.020, .072), (.055, .094), (.10, .102), (.235, .106), (.25, .122), (.30, .124), (.32, .138), (.34, .148), (.52, .148), (.545, .13), (.555, .065)], 24)
h.bolts(.248, .112, 12, .009)
for k in range(3): h.cyl('steel', XP, .19, 90+120*k, .082, .17, 'out', 14); h.cyl('iron', XP, .27, 90+120*k, .092, .028, 'out', 14)
p = Mesh(L); pitch = lambda r: math.degrees(math.atan(.75*RP*math.tan(math.radians(26))/r))
blades(p, XP, RP, 3, [(r, ch, t, min(62, pitch(r))) for r, ch, t in ((.26, .128, .128), (.40, .145, .115), (.60, .225, .080), (.85, .292, .055), (1.15, .312, .038), (1.45, .292, .027), (1.72, .240, .019), (1.90, .170, .013), (1.99, .105, .010), (RP, .040, .006))])
q = Mesh(L); disc(q, XP, RP)

O = {}
for m, k in ((c, 'Core'), (b, 'Bare'), (w, 'Cowl'), (n, 'AltCowl'), (z, 'StraightCowl')): O[k] = m.obj(k, mat, root)
O['Cylinders'] = y.obj('Cylinders', cylmat, root)
hold = empty('PropAnim', parent=root); spin = empty('PropSpin', parent=hold)
O['Hub'] = h.obj('Hub', mat, spin); O['Blades'] = p.obj('Blades', cylmat, spin); O['Blur'] = q.obj('Blur', blurmat, spin)
for k, o in O.items(): print(k, len(o.data.polygons), 'tris')
# attachment surfaces. The propeller has none, so it cannot hit anything.
hull(O['Core'], 'CoreHull1', [(.0, .08), (.10, .102), (.34, .148), (.555, .13)], L, 12); hull(O['Core'], 'CoreHull2', [(.68, .12), (.785, .24), (.985, .318)], L)
hull(O['Bare'], 'BareHull1', [(1.06, .665), (1.52, .665)], L); hull(O['Bare'], 'BareHull2', [(1.52, .58), (1.74, .58)], L); hull(O['Bare'], 'BareHull3', [(1.74, .475), (2.45, .64)], L)
FRONT_HULL = [(.872, .532), (.96, .640), (1.16, .705), (1.44, .724), (1.84, .724)]
hull(O['Cowl'], 'CowlHull1', FRONT_HULL, L); hull(O['Cowl'], 'CowlHull2', [(1.84, .700), (2.45, .706)], L)
for o, k, g in (('AltCowl', 'AltHull', ring), ('StraightCowl', 'StraightHull', ring0)):
    hull(O[o], k+'1', FRONT_HULL, L)
    hull(O[o], k+'2', [v for x in (1.84, 2.051, 2.58, 3.16) for v in g(x, 18)], L); hull(O[o], k+'3', [v for x in (3.16, 3.71, 4.11, 4.37, TAIL) for v in g(x, 18)], L)
empty('exhaustTransform', (0, -.66, L/2-2.06), 180, root)
f = sys.argv[1]+'/r2800.mu'; finish(root, L, f, XP)
animate(f, 'r2800')
