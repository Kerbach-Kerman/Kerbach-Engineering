"""Pratt & Whitney R-2800-8 Double Wasp with the F4U-1 Corsair's three-blade propeller. Usage: python r2800.py OUTDIR [four]
four: the later R-2800-18W with the F4U-4's four paddle blades (r2800_four.mu): smiling scoop in the cowl's lower lip, fewer and larger flaps,
two exhaust stacks a side at mid height and one lower down, two-piece nose case. Propeller 4.01 m (13 ft 2 in).
Needs kerbach_radial.png (radial_sheet.py) next to the shared sheet, unchanged. x = 0 is the tip of the propeller hub.
Engine 1.34 m across, propeller 4.06 m (13 ft 4 in). x = 2.45 is the firewall, where it bolts to the aircraft. Looks are the same as the R-1830's,
plus Keel: the P-47 Thunderbolt's deep oval cowl (the name is one the recolor patch already knows)."""
import sys
from propkit import *
F4 = 'four' in sys.argv[2:]; NAME = 'r2800_four' if F4 else 'r2800'
L, XP, RP = 2.45, .55, 2.007 if F4 else 2.032; NB, A0 = (4, 45) if F4 else (3, 90)      # blades and angle of the first
root, mat = start(NAME); cylmat = radial_mat('kerbach_radial', 'KSP/Specular'); blurmat = radial_mat('kerbach_blur', 'KSP/Alpha/Translucent')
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
if F4:                                                            # the later engine's nose: bolted flange half way, magnetos standing on it
    painted(c, 'blue', [(.80, .240), (.80, .272), (.83, .272), (.83, .255)], 32); c.bolts(.798, .257, 22, .010, 'brass')
    for a in (50, 130): c.cyl('blue', .90, .32, a, .085, .13, 'out', 14); c.cyl('black', .90, .405, a, .078, .05, 'out', 14); c.box('black', .985, .37, a, (.09, .10, .05), .01)
else:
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
EX = [270+s*o for s in (-1, 1) for o in ((56, 82, 98) if F4 else (17, 27, 37))]             # three stacks on each side, low down on the early one
for e in EX: b.pipe('iron', [(1.68, .535, e), (1.76, .57, e), (1.92, .60, e), (2.04, .61, e)], .046, 8, 2); b.cyl('dark', 2.038, .61, e, .038, .012, 'along', 10)
for s in (-1, 1)*(not F4): b.pipe('iron', [(1.68, .535, 270+s*a) for a in (17, 22, 27, 32, 37)], .047, 8, 1)
for x, a in CYL: b.pipe('iron', [(x+.09, .555, a-5), (1.62, .56, a-5), (1.68, .54, a-3)], .032, 6, 1)
b.pipe('iron', [(1.76, .455, a) for a in range(0, 361, 20)], .022, 6, 1)
for k in range(4):
    e = 45+90*k
    for o in (-26, 26): b.pipe('iron', [(1.76, .455, e+o), (2.43, .60, e)], .019, 6, 1)
    b.box('iron', 2.425, .60, e, (.11, .11, .05), .008); b.cyl('iron', 1.745, .455, e, .033, .065, 'along', 8)

# ---- shown with the cowl: the Corsair's smooth ring (the early one's air scoops are in the wings), flaps, a sealed panel on top
# Lengths and widths off Jumpei Temma's F4U-1 and F4U-4 sheets: the flat end is station 72 (inches), the lip 4.5 (2 on the later one), the flaps end at 48.2.
RC = .682
NF = 4 if F4 else 8; FL = [(-50+i*116/NF, -50+(i+1)*116/NF) for i in range(NF)]             # cowl flaps on each side, a little open
fwd = lambda x: x-.065*min(1, max(0, (1.30-x)/.30))*F4             # the later cowl reaches further forward
def scoop(w, PR):
    """Smiling air intake in the lower lip: a crescent that fades into the ring at its ends and towards the back."""
    W, N = 46, 24; d = [0]
    for a, b in zip(PR, PR[1:]): d.append(d[-1]+math.dist(a, b))
    st = [(x, q, v/d[-1]) for (x, q), v in zip(PR, d) if q >= .598 and x > PR[3][0]]; out = [.135, .098, .062, .036, .018, 0][:len(st)]
    A = [270-W+2*W*j/N for j in range(N+1)]; s = lambda a: max(0, 1-((a-270)/W)**2)**1.5
    def skin(rows, band, flip=1):                          # rows: (x, radius by angle, v)
        for (x0, f0, v0), (x1, f1, v1) in zip(rows, rows[1:]):
            for a, b in zip(A, A[1:]): w.quad([w.p(x0, f0(a), a), w.p(x1, f1(a), a), w.p(x1, f1(b), b), w.p(x0, f0(b), b)], [(q/360, w.bv(band, t)) for q, t in ((a, v0), (a, v1), (b, v1), (b, v0))])
    x0, r0, v0 = st[0]; top = lambda a: r0+out[0]*s(a)
    skin([(x0+.10, lambda a: r0+.10*s(a), .9), (x0+.02, lambda a: max(r0, top(a)-.026*s(a)), .1)], 'dark')
    skin([(x0+.02, lambda a: top(a)-.026*s(a), v0), (x0-.002, lambda a: top(a)-.018*s(a), v0), (x0-.008, lambda a: top(a)-.008*s(a), v0), (x0+.004, top, v0)]+[(x, lambda a, q=q, o=o: q+.002+o*s(a), v) for (x, q, v), o in zip(st[1:], out[1:])], 'paint')
    skin([(x0+.06, lambda a: r0-.02, .1), (x0+.0601, lambda a: r0+.12*s(a), .9)], 'dark')
def front(w):
    PR = [(fwd(x), q) for x, q in [(.80, .470), (.76, .484), (.742, .505), (.746, .532), (.775, .575), (.83, .617), (.90, .643), (.98, .661), (1.04, .669), (1.30, .677), (1.62, RC)]]
    w.lathe('paint', PR, 48)
    w.lathe('dark', [(fwd(x), q) for x, q in ((1.62, .674), (1.10, .661), (.98, .650), (.88, .610), (.80, .470))], 48)
    if F4: scoop(w, PR)
    def plate(a0, a1, r0, r1, x0, x1, n=16//NF, t=.008):
        P = lambda i, k, d: w.p((x0, x1)[k], (r0, r1)[k]-d, a0+(a1-a0)*i/n); u = lambda i: (a0+(a1-a0)*i/n)/360
        for i in range(n):
            w.quad([P(i, 0, 0), P(i, 1, 0), P(i+1, 1, 0), P(i+1, 0, 0)], [(u(i), w.bv('paint', .70)), (u(i), w.bv('paint', .99)), (u(i+1), w.bv('paint', .99)), (u(i+1), w.bv('paint', .70))])
            w.quad([P(i+1, 0, t), P(i+1, 1, t), P(i, 1, t), P(i, 0, t)], [(u(i), w.bv('dark', q)) for q in (.1, .9, .9, .1)])
            w.quad([P(i, 1, 0), P(i, 1, t), P(i+1, 1, t), P(i+1, 1, 0)], [w.sw('iron', .5+.1*q, .5) for q in (0, 1, 1, 0)])
    for a0, a1 in FL: plate(a0+.6, a1-.6, .679, .715, 1.625, 1.84); plate(180-a1+.6, 180-a0-.6, .679, .715, 1.625, 1.84)
    plate(66.6, 113.4, .679, .674, 1.625, 1.84, 6); plate(230.6, 309.4, .679, .674, 1.625, 1.84, 10)
    w.lathe('dark', [(1.66, .54), (1.76, .62), (1.84, .682)], 48)
    for e in EX: w.pipe('iron', [(1.70, .60, e), (1.83, .672, e), (1.94, .715, e), (2.06, .728, e)], .047, 10, 2); w.cyl('dark', 2.058, .728, e, .037, .012, 'along', 10)
w = Mesh(L); front(w)                                             # standard: flat end that bolts to a fuselage
w.lathe('paint', [(1.82, .640), (1.90, .668), (1.97, .682), (2.05, .686), (2.12, .688), (2.19, .690), (2.26, .694), (2.33, .699), (2.39, .703), (2.45, .706)], 48, uo=.3)      # short rings, so that the Match button can bend it; w.lathe('steel', [(2.45, .706), (2.451, 0)], 48)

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

# ---- the P-47's cowl: round on top, a deep oval below with the oil coolers and the intercooler duct, fading to a round flat end
END = 3.25; DROP = .30
def egg(R, x, a, x_drop=None):                            # radius at angle a: circle above, ellipse below
    k = min(1, max(0, ((x if x_drop is None else x_drop)-1.84)/(END-1.84))); D = R+DROP*(.5+.5*math.cos(math.pi*k)); t = math.radians(a)
    return R if math.sin(t) >= 0 else 1/math.hypot(math.cos(t)/R, math.sin(t)/D)
def sweep(x, a): return x+.13*max(0, -math.sin(math.radians(a)))**1.5*min(1, max(0, (1.35-x)/.4))      # the lower lip sits further back
T = Mesh(L)
NOSE = [(.930, .500), (.895, .508), (.880, .530), (.886, .560), (.915, .600), (.965, .642), (1.05, .682), (1.16, .706), (1.29, .718), (1.44, .722), (1.62, .720)]
def shell(band, prof, v=(0, 1), uo=0., seg=56):          # loft through (x, radius) stations, v by distance
    d = [0]
    for a, b in zip(prof, prof[1:]): d.append(d[-1]+math.dist(a, b))
    for i in range(len(prof)-1):
        T.loft(band, lambda x, a, i=i: (sweep(x, a), egg(prof[i][1] if x == prof[i][0] else prof[i+1][1], x, a)), [prof[i][0], prof[i+1][0]], tuple(v[0]+(v[1]-v[0])*q/d[-1] for q in d[i:i+2]), uo, seg)
shell('paint', NOSE); shell('dark', [(1.62, .710), (1.20, .694), (1.05, .668), (.965, .615), (.930, .500)])
def flap(a0, a1, open_, n, t=.008):
    P = lambda i, k, d: T.p((1.625, 1.84)[k], egg(.719, 1.6, a0+(a1-a0)*i/n)+(0, open_)[k]-d, a0+(a1-a0)*i/n); u = lambda i: (a0+(a1-a0)*i/n)/360
    for i in range(n):
        T.quad([P(i, 0, 0), P(i, 1, 0), P(i+1, 1, 0), P(i+1, 0, 0)], [(u(i), T.bv('paint', .70)), (u(i), T.bv('paint', .99)), (u(i+1), T.bv('paint', .99)), (u(i+1), T.bv('paint', .70))])
        T.quad([P(i+1, 0, t), P(i+1, 1, t), P(i, 1, t), P(i, 0, t)], [(u(i), T.bv('dark', q)) for q in (.1, .9, .9, .1)])
        T.quad([P(i, 1, 0), P(i, 1, t), P(i+1, 1, t), P(i+1, 1, 0)], [T.sw('iron', .5+.1*q, .5) for q in (0, 1, 1, 0)])
for k in range(16): flap(-34+15.5*k+.6, -34+15.5*(k+1)-.6, .036, 2)      # sixteen flaps over the top and sides, none under the belly
flap(214.6, 325.4, -.006, 12)
shell('dark', [(1.66, .54), (1.76, .62), (1.84, .682)]); T.loft('dark', lambda k, a: (1.64+.001*k, .40+(egg(.712, 1.6, a)-.40)*k), [0, 1], seg=56)      # bulkhead behind the engine
shell('paint', [(1.82, .683), (1.90, .698), (2.05, .706), (2.30, .706), (2.55, .706), (2.80, .706), (3.03, .706), (END, .706)], uo=.3); T.lathe('steel', [(END, .706), (END+.001, 0)], 56)
for s in (-1, 1):                                         # round oil coolers left and right, a duct between them
    e = 270+s*18; T.cyl('steel', 1.42, .803, e, .110, .36, 'along', 18); T.cyl('dark', 1.238, .803, e, .096, .012, 'along', 18)
    f_ = T.frame(1.228, .803, e)
    for q in range(-3, 4):
        w_ = math.sqrt(.096**2-(q*.026)**2); T.quad([f_@V(p_) for p_ in ((-w_, q*.026-.004, 0), (-w_, q*.026+.004, 0), (w_, q*.026+.004, 0), (w_, q*.026-.004, 0))], [T.sw('iron', *q_) for q_ in ((.4, .4), (.4, .6), (.6, .6), (.6, .4))])
SH = [270+k*9 for k in range(-6, 7)]
for a, b_ in zip(SH, SH[1:]):                             # shelf that parts the engine's air from the coolers'
    for r_, o in ((.678, 1), (.690, -1)): T.quad([T.p(1.03, r_, a), T.p(1.60, r_, a), T.p(1.60, r_, b_), T.p(1.03, r_, b_)][::-o], [T.sw('white', *q_) for q_ in ((.3, .3), (.3, .7), (.7, .7), (.7, .3))][::-o])
    T.quad([T.p(1.03, .690, a), T.p(1.03, .678, a), T.p(1.03, .678, b_), T.p(1.03, .690, b_)], [T.sw('white', .5, .5)]*4)

# ---- propeller: no spinner, tall Hydromatic dome
h = Mesh(L); back = lambda P: [(x+.11, r) for x, r in P]      # as far ahead of the cowl as on the drawings
if F4: h.lathe('alu', back([(0, 0), (.004, .045), (.012, .052), (.030, .090), (.065, .118), (.12, .132), (.225, .138), (.24, .152), (.285, .154), (.30, .160), (.34, .172), (.52, .172), (.545, .15), (.555, .065)]), 24); h.bolts(.348, .145, 16, .009)
else: h.lathe('alu', back([(0, 0), (.004, .040), (.020, .072), (.055, .094), (.10, .102), (.235, .106), (.25, .122), (.30, .124), (.32, .138), (.34, .148), (.52, .148), (.545, .13), (.555, .065)]), 24); h.bolts(.358, .112, 12, .009)
for k in range(NB): h.cyl('steel', XP, .19, A0+360/NB*k, .082, .17, 'out', 14); h.cyl('iron', XP, .27, A0+360/NB*k, .092, .028, 'out', 14)
p = Mesh(L); pitch = lambda r: math.degrees(math.atan(.75*RP*math.tan(math.radians(26))/r))
PADDLE = ((.26, .128, .128), (.40, .155, .112), (.60, .245, .080), (.85, .325, .056), (1.15, .362, .040), (1.45, .362, .029), (1.70, .335, .020), (1.86, .275, .014), (1.96, .180, .010), (RP, .070, .006))
blades(p, XP, RP, NB, [(r, ch, t, min(62, pitch(r))) for r, ch, t in (PADDLE if F4 else ((.26, .128, .128), (.40, .145, .115), (.60, .225, .080), (.85, .292, .055), (1.15, .312, .038), (1.45, .292, .027), (1.72, .240, .019), (1.90, .170, .013), (1.99, .105, .010), (RP, .040, .006)))], A0)
q = Mesh(L); disc(q, XP, RP)

for m in (y, c, b):                                        # cylinder heads and their pipes drawn in a little, so that the real cowl, 1.36 m wide, covers them
    for i, v in enumerate(m.v):
        r = math.hypot(v.x, v.y)
        if r > .45: q_ = (.45+(r-.45)*.80)/r; m.v[i] = V((v.x*q_, v.y*q_, v.z))
O = {}
for m, k in ((c, 'Core'), (b, 'Bare'), (w, 'Cowl'), (n, 'AltCowl'), (z, 'StraightCowl'), (T, 'Keel')): O[k] = m.obj(k, mat, root)
O['Cylinders'] = y.obj('Cylinders', cylmat, root)
hold = empty('PropAnim', parent=root); spin = empty('PropSpin', parent=hold)
O['Hub'] = h.obj('Hub', mat, spin); O['Blades'] = p.obj('Blades', cylmat, spin); O['Blur'] = q.obj('Blur', blurmat, spin)
for k, o in O.items(): print(k, len(o.data.polygons), 'tris')
# attachment surfaces. The propeller has none, so it cannot hit anything.
hull(O['Core'], 'CoreHull1', [(.11, .08), (.21, .13 if F4 else .102), (.45, .172 if F4 else .148), (.665, .15 if F4 else .13)], L, 12); hull(O['Core'], 'CoreHull2', [(.68, .12), (.785, .24), (.985, .318)], L)
hull(O['Bare'], 'BareHull1', [(1.06, .665), (1.52, .665)], L); hull(O['Bare'], 'BareHull2', [(1.52, .58), (1.74, .58)], L); hull(O['Bare'], 'BareHull3', [(1.74, .475), (2.45, .64)], L)
FRONT_HULL = [(fwd(x), q) for x, q in ((.742, .505), (.83, .617), (1.04, .669), (1.62, RC), (1.84, .712))]
hull(O['Cowl'], 'CowlHull1', FRONT_HULL, L); hull(O['Cowl'], 'CowlHull2', [(x, r) for x, r in ((1.90, .668), (2.05, .686), (2.26, .694), (2.45, .706))], L)
for o, k, g in (('AltCowl', 'AltHull', ring), ('StraightCowl', 'StraightHull', ring0)):
    hull(O[o], k+'1', FRONT_HULL, L)
    hull(O[o], k+'2', [v for x in (1.84, 2.051, 2.58, 3.16) for v in g(x, 18)], L); hull(O[o], k+'3', [v for x in (3.16, 3.71, 4.11, 4.37, TAIL) for v in g(x, 18)], L)
EG = lambda st: [T.p(sweep(x, a), egg(q, x, a), a) for x, q in st for a in range(0, 360, 20)]
hull(O['Keel'], 'KeelHull1', EG([(.880, .530), (.965, .642), (1.16, .706), (1.44, .724), (1.84, .724)]), L)
hull(O['Keel'], 'KeelHull2', EG([(1.84, .700), (2.05, .706), (2.30, .706), (2.55, .706)]), L); hull(O['Keel'], 'KeelHull3', EG([(2.55, .706), (2.80, .706), (3.03, .706), (END, .706)]), L)
empty('exhaustTransform', (0, -.30 if F4 else -.66, L/2-2.06), 180, root)
f = f'{sys.argv[1]}/{NAME}.mu'; finish(root, L, f, XP)
animate(f, NAME)
