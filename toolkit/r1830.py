"""Pratt & Whitney R-1830-86 Twin Wasp with the F4F-4 Wildcat's three-blade propeller. Usage: python r1830.py OUTDIR
Needs kerbach_radial.png (radial_sheet.py) and kerbach_r1830_cowl.png (r1830_cowl_sheet.py) next to the shared sheet. The Wildcat's own cowl is in r1830_cowl.py. x = 0 is the tip of the propeller hub.
Engine 1.22 m across, propeller 2.97 m (9 ft 9 in). x = 2.15 is the firewall, where it bolts to the aircraft."""
import sys
from propkit import *
import r1830_cowl as wild
L, XP, RP = 2.15, .535, 1.486                          # the blades turn .23 m in front of the cowl, as on the F4F-4
root, mat = start('r1830'); cylmat = radial_mat('kerbach_radial', 'KSP/Specular'); cowlmat = wild.own_mat('kerbach_r1830_cowl', 'KSP/Bumped Specular', 'kerbach_r1830_cowl', True); blurmat = radial_mat('kerbach_blur', 'KSP/Alpha/Translucent')

# looks: Bare, Cowl = the Wildcat's, with a flat end, AltCowl / StraightCowl = nacelles for radial attachment, skewed and straight,
# ExtraCowl = the B-24 Liberator's wide oval nacelle, for radial attachment too
# ---- cylinders: two rows of seven, fins painted
y = Mesh(L)
FRONT, REAR = 1.08, 1.30
CYL = [(x, a0+360*k/7) for x, a0 in ((FRONT, 90), (REAR, 90+360/14)) for k in range(7)]
for x, a in CYL:
    ribbed(y, x, a, [(.27, .078), (.425, .078)], (0, 128)); ribbed(y, x, a, [(.425, .078), (.43, .098), (.535, .098), (.575, .070), (.58, 0)], (128, 256), sx=1.05)
    for o in (-1, 1): rocker(y, x, .565, a, o*.062, (.062, .085, .13))

# ---- always shown: crankcase, reduction gear, blower, plumbing
c = Mesh(L)
c.lathe('steel', [(.46, 0), (.46, .052), (.62, .052)], 16)
c.lathe('steel', [(.60, .05), (.60, .088), (.615, .098), (.635, .10), (.645, .125), (.68, .175), (.74, .222), (.82, .258), (.90, .276)], 28)
c.lathe('steel', [(.90, .276), (.90, .302), (.93, .302), (.935, .282), (1.00, .285), (1.19, .292), (1.40, .285)], 28)
c.lathe('alu', [(1.40, .285), (1.41, .37), (1.46, .385), (1.52, .37), (1.56, .32)], 28)
c.lathe('cast', [(1.56, .32), (1.60, .30), (1.62, .335), (1.76, .335), (1.80, .30), (1.84, .22), (1.92, .20), (1.925, 0)], 28)
c.bolts(.898, .290, 21, .011); c.bolts(.633, .092, 8, .009)
for a in (62, 118): c.box('cast', .79, .285, a, (.11, .10, .15), .016); c.cyl('black', .70, .30, a, .034, .06, 'along', 10)     # magnetos on the nose
c.cyl('steel', .735, .235, 90, .035, .10, 'along', 10); c.box('cast', .80, .27, 270, (.15, .10, .16), .02); c.cyl('brass', .80, .325, 270, .022, .02, 'out', 8)
c.pipe('iron', [(.945, .325, a) for a in range(0, 361, 15)], .013, 5, 1)                                                        # ignition ring
for x, a in CYL:
    front = x == FRONT; top = x-(.112 if front else .10)
    c.pipe('iron', [(.945, .325, a+4), (.955, .37, a+4), (top if front else 1.13, .50, a+(5 if front else 1))], .007, 4, 1)
    for o in (-1, 1): c.pipe('black', [(.965, .285, a+o*(4 if front else 5)), (top+.035 if front else 1.19, .545, a+o*6.2)], .012, 6, 1)
    c.pipe('black', [(1.47, .36, a+9), (1.485, .44, a+9), (x+.13, .52, a+7), (x+.06, .50, a+6)], .030, 6, 1)                       # intake pipes
c.box('cast', 1.70, .37, 90, (.22, .14, .16), .02); c.box('dark', 1.70, .445, 90, (.17, .012, .12), .003)                       # carburettor
c.cyl('steel', 1.98, .10, 90, .065, .16, 'along', 12); c.cyl('black', 1.96, .15, 200, .055, .12, 'along', 12); c.cyl('red', 1.96, .15, 340, .045, .12, 'along', 10)
for a in (20, 160): c.cyl('iron', 1.74, .345, a, .045, .15, 'along', 10)
c.pipe('copper', [(1.66, .34, 250), (1.72, .37, 235), (1.86, .28, 220), (1.95, .16, 212)], .013, 5, 2)

# ---- shown without the cowl: exhaust collector and the engine mount
b = Mesh(L)
RING = [(1.545, .47, a) for a in range(-80, 261, 10)]
b.pipe('iron', RING, .045, 8, 1)
for s in (-1, 1): b.pipe('iron', [(1.545, .47, 270+s*12), (1.62, .50, 270+s*14), (1.80, .535, 270+s*15), (1.92, .55, 270+s*15)], .058, 8, 2); b.cyl('dark', 1.918, .55, 270+s*15, .050, .012, 'along', 10)
for x, a in CYL: b.pipe('iron', [(x+.09, .50, a-6), (1.50, .50, a-6), (1.545, .475, a-4)], .030, 6, 1)
M_ = [(1.60, .40, a) for a in range(0, 361, 20)]; b.pipe('white', M_, .020, 6, 1)
for k in range(4):
    e = 45+90*k
    for o in (-26, 26): b.pipe('white', [(1.60, .40, e+o), (2.13, .55, e)], .017, 6, 1)
    b.box('iron', 2.125, .55, e, (.10, .10, .05), .008)
    b.cyl('iron', 1.585, .40, e, .030, .06, 'along', 8)

# ---- shown with the cowl
FL = [(-68+i*34, -34+i*34) for i in range(4)]                     # four cowl flaps a side, a little open
def front(w):
    """Ring cowl with its flaps, air scoop and exhausts."""
    w.lathe('paint', [(.80, .485), (.775, .490), (.763, .508), (.768, .532), (.795, .566), (.85, .606), (.94, .641), (1.05, .662), (1.17, .670), (1.32, .672), (1.47, .670)], 40)
    w.lathe('dark', [(1.47, .664), (1.10, .652), (.94, .625), (.84, .570), (.80, .485)], 40)
    def plate(a0, a1, r0, r1, x0, x1, n=4, t=.008):
        P = lambda i, k, d: w.p((x0, x1)[k], (r0, r1)[k]-d, a0+(a1-a0)*i/n); u = lambda i: (a0+(a1-a0)*i/n)/360
        for i in range(n):
            w.quad([P(i, 0, 0), P(i, 1, 0), P(i+1, 1, 0), P(i+1, 0, 0)], [(u(i), w.bv('paint', .70)), (u(i), w.bv('paint', .99)), (u(i+1), w.bv('paint', .99)), (u(i+1), w.bv('paint', .70))])
            w.quad([P(i+1, 0, t), P(i+1, 1, t), P(i, 1, t), P(i, 0, t)], [(u(i), w.bv('dark', q)) for q in (.1, .9, .9, .1)])
            w.quad([P(i, 1, 0), P(i, 1, t), P(i+1, 1, t), P(i+1, 1, 0)], [w.sw('iron', .5+.1*q, .5) for q in (0, 1, 1, 0)])
    for c0 in (0, 180):
        for a0, a1 in FL: plate(c0+a0+1, c0+a1-1, .670, .705, 1.475, 1.70)
    for c0 in (90, 270): plate(c0-21.5, c0+21.5, .670, .664, 1.475, 1.70)
    w.lathe('dark', [(1.50, .50), (1.62, .575), (1.70, .635)], 40)
    w.box('paint', .85, .548, 90, (.26, .075, .12), .016); w.box('dark', .787, .548, 90, (.21, .045, .012), .003)      # air scoop inside the lip
    for s in (-1, 1):
        e = 270+s*15; w.pipe('iron', [(1.55, .60, e), (1.70, .655, e), (1.90, .690, e)], .060, 10, 2); w.cyl('dark', 1.898, .690, e, .048, .012, 'along', 10)
w = wild.Skin(L); wild.cowl(w)                                     # standard: flat end that bolts to a fuselage

# ---- nacelles: the same front with a long tail, to hang on a wing
TAIL = 3.95
def nacelle(lift):
    """lift = how far the tail tip sits above the centre line: .30 keeps the top straight and sweeps the belly up, 0 is straight."""
    n = Mesh(L); front(n)
    def size(x):
        t = max(0, (x-1.90)/(TAIL-1.90)); h = .657*math.sqrt(max(0, 1-t**2.3))*(1-.12*t)
        return (.636+.021*math.sin(math.pi/2*(x-1.68)/.22) if x < 1.90 else h), lift*t**1.6
    def ring(x, m=40): h, l = size(x); return [V((h*math.cos(2*math.pi*j/m), l+h*math.sin(2*math.pi*j/m), L/2-x)) for j in range(m)]
    def skin(X, v):
        R = [ring(x) for x in X]
        for i in range(len(X)-1):
            v0, v1 = (n.bv('paint', v[0]+(v[1]-v[0])*(x-X[0])/(X[-1]-X[0])) for x in X[i:i+2])
            for j in range(40):
                k = (j+1) % 40; P = [R[i][j], R[i+1][j], R[i+1][k], R[i][k]]; T = [(.3+j/40, v0), (.3+j/40, v1), (.3+(j+1)/40, v1), (.3+(j+1)/40, v0)]
                if X[i+1] == TAIL: P.pop(2); T.pop(2)
                n.quad(P, T)
    skin([1.68, 1.76, 1.90, 2.10, 2.35, 2.60, 2.85, 3.10, 3.32], (0, 1)); skin([3.32, 3.50, 3.66, 3.79, 3.88, 3.93, TAIL], (.72, .97))
    return n, ring
n, ring = nacelle(.30); z, ring0 = nacelle(0)

# ---- the B-24's nacelle: a wide oval with a round opening, an air inlet at each side and the turbo-supercharger under the belly
B = Mesh(L)
CHEEK = [(3-35, 3+35), (177-35, 177+35)]                          # the two side inlets
ANG = [-32+5*i for i in range(15)]+[48, 58, 68, 79, 90, 101, 112, 122, 132]+[142+5*i for i in range(15)]+[222, 232, 243, 254, 265, 275, 286, 297, 308, 318, 328]
def oval(p, q, a, e=2.3): t = math.radians(a); return (abs(math.cos(t)/p)**e+abs(math.sin(t)/q)**e)**(-1/e)      # half width p, half height q
def loft(band, rows, v=(0, 1), ang=ANG, uo=0.):
    """Skin through rows = functions a -> (x, r), over the given angles, front to back."""
    for i, (f, g) in enumerate(zip(rows, rows[1:])):
        v0, v1 = (B.bv(band, v[0]+(v[1]-v[0])*k/(len(rows)-1)) for k in (i, i+1))
        for a0, a1 in zip(ang, ang[1:]):
            P = [B.p(*f(a0), a0), B.p(*g(a0), a0), B.p(*g(a1), a1), B.p(*f(a1), a1)]; T = [(uo+a0/360, v0), (uo+a0/360, v1), (uo+a1/360, v1), (uo+a1/360, v0)]
            keep = [k for k in range(4) if (P[k]-P[k-1]).length > 1e-5]
            if len(keep) > 2: B.quad([P[k] for k in keep], [T[k] for k in keep])
def side(a):                                                      # height of the side inlet at this angle, 0 outside it
    for a0, a1 in CHEEK:
        for k in (a, a-360):
            if a0 < k < a1: return .135*(1-((k-(a0+a1)/2)/35)**2)**.6
    return 0
WIDE = lambda a: oval(.79, .672, a)
def lip(r, a): c = WIDE(a); s_ = min(1, (r-.51)/(c-.51)); return .763+.30*(1-math.sqrt(1-s_*s_)), r
IN = lambda a: lip(.525, a)
OUT = lambda a: lip(.525+side(a), a)
def bend(k): return lambda a: (lambda c, r: (.763+(OUT(a)[0]-.763)+(1.063-OUT(a)[0])*(1-math.cos(math.pi/2*k)), r+(c-r)*math.sin(math.pi/2*k)))(WIDE(a), .525+side(a))
at = lambda x, d=0: lambda a: (x, WIDE(a)-d)
loft('paint', [lambda a: (.80, .485), lambda a: (.775, .490), lambda a: (.763, .510), IN], (0, .12), ANG+[328.001])
loft('paint', [OUT, bend(.22), bend(.44), bend(.70), bend(1)], (.12, .20), ANG+[328.001]); loft('paint', [bend(1), at(1.20), at(1.34), at(1.47)], (.20, 1), ANG+[328.001])
for a0, a1 in CHEEK:
    g = [a for a in ANG if a0 <= a <= a1]; back = lambda f: lambda a: (.97, f(a)[1])
    loft('paint', [IN, back(IN)], (.2, .6), g); loft('dark', [back(OUT), OUT], (.2, .8), g); loft('dark', [back(IN), back(OUT)], (.3, .7), g)
    B.box('paint', .875, .592, (a0+a1)/2, (.018, .150, .10), .004)
loft('dark', [at(1.47, .008), at(1.02, .02), lambda a: (.975, .53), lambda a: (.80, .485)], ang=ANG+[328.001])
def flap(a0, a1, lift_, n=2, t=.008):                         # panel behind the cowl; lift_ opens it
    A = [a0+(a1-a0)*i/n for i in range(n+1)]; e = lambda d: lambda a: (1.70, WIDE(a)+lift_-d); s_ = lambda d: lambda a: (1.475, WIDE(a)-.002-d)
    loft('paint', [s_(0), e(0)], (.70, .99), A); loft('dark', [e(t), s_(t)], (.9, .1), A); loft('dark', [e(0), e(t)], (.4, .5), A)
for a0, a1 in [(30+20*i, 50+20*i) for i in range(6)]+[(212, 232), (232, 252), (288, 308), (308, 328)]: flap(a0+.8, a1-.8, .032)
for a0, a1, n_ in ((-32, 30, 6), (150, 212, 6), (252, 288, 4)): flap(a0, a1, -.008, n_)
B.lathe('dark', [(1.50, .50), (1.62, .575), (1.70, .63)], 40)
def body(x):                                                      # half width, half height and height of the centre at x
    if x < 1.90: k = math.sin(math.pi/2*(x-1.60)/.30); return .735+.035*k, .632+.025*k, 0
    t = (x-1.90)/(TAIL-1.90); k = math.sqrt(max(0, 1-t**2.3)); return .77*k*(1-.10*t), .657*k*(1-.12*t), .30*t**1.6
def oring(x, ang): p, q, l = body(x); return [V((oval(p, q, a)*math.cos(math.radians(a)), l+oval(p, q, a)*math.sin(math.radians(a)), L/2-x)) if p > 1e-6 else V((0, l, L/2-x)) for a in ang]
def tail(X, v):
    A = [-30+9*i for i in range(41)]; R = [oring(x, A) for x in X]
    for i in range(len(X)-1):
        v0, v1 = (B.bv('paint', v[0]+(v[1]-v[0])*(x-X[0])/(X[-1]-X[0])) for x in X[i:i+2])
        for j in range(40):
            P = [R[i][j], R[i+1][j], R[i+1][j+1], R[i][j+1]]; T = [(.3+j/40, v0), (.3+j/40, v1), (.3+(j+1)/40, v1), (.3+(j+1)/40, v0)]
            if X[i+1] == TAIL: P.pop(2); T.pop(2)
            B.quad(P, T)
tail([1.60, 1.70, 1.90, 2.10, 2.35, 2.60, 2.85, 3.10, 3.32], (0, 1)); tail([3.32, 3.50, 3.66, 3.79, 3.88, 3.93, TAIL], (.72, .97))
belly = lambda x: body(x)[1]-body(x)[2]
TX = 2.62; tb = belly(TX)                                          # turbo-supercharger, half sunk, fed by the exhaust pipe along the belly
B.pipe('iron', [(1.62, .60, 270), (1.76, belly(1.76)+.005, 270), (2.10, belly(2.10)+.012, 270), (TX-.18, tb+.02, 270)], .062, 10, 2)
for x in (1.86, 2.22): B.cyl('steel', x, belly(x)+.010, 270, .070, .035, 'along', 12)
B.cyl('dark', TX, tb-.02, 270, .235, .07, 'out', 20); B.cyl('iron', TX, tb+.01, 270, .195, .10, 'out', 20, bev=.03); B.cyl('dark', TX, tb+.061, 270, .135, .006, 'out', 18); B.cyl('steel', TX, tb+.066, 270, .105, .012, 'out', 16); B.cyl('iron', TX, tb+.08, 270, .035, .03, 'out', 10)
B.pipe('iron', [(TX+.12, tb+.015, 270), (TX+.27, tb+.02, 270), (TX+.36, tb+.055, 270)], .055, 10, 2); B.cyl('dark', TX+.357, tb+.054, 270, .043, .012, 'along', 10)

# ---- propeller
h = Mesh(L)
h.lathe('steel', [(.079, 0), (.079, .050), (.086, .057), (.270, .057)], 18); h.lathe('alu', [(.270, .057), (.272, .098), (.284, .107), (.455, .107), (.464, .115)], 22)      # Curtiss Electric: the pitch motor in front of the hub
h.lathe('steel', [(.464, .110), (.466, .150), (.480, .162), (.590, .162), (.604, .150), (.606, .102), (.640, .098), (.642, .05)], 24); h.bolts(.271, .083, 8, .008); h.bolts(.465, .134, 9, .009)
for k in range(3): h.cyl('steel', XP, .175, 90+120*k, .066, .09, 'out', 12); h.cyl('iron', XP, .222, 90+120*k, .072, .022, 'out', 12)
p = Mesh(L); pitch = lambda r: math.degrees(math.atan(.75*RP*math.tan(math.radians(26))/r))
blades(p, XP, RP, 3, [(r, ch, t, min(62, pitch(r))) for r, ch, t in ((.20, .098, .098), (.30, .115, .085), (.45, .185, .058), (.65, .232, .040), (.90, .242, .028), (1.15, .220, .020), (1.35, .172, .014), (1.45, .110, .010), (RP, .040, .006))])
q = Mesh(L); disc(q, XP, RP)

O = {}
for m, k in ((c, 'Core'), (b, 'Bare'), (w, 'Cowl'), (n, 'AltCowl'), (z, 'StraightCowl'), (B, 'ExtraCowl')): O[k] = m.obj(k, cowlmat if k == 'Cowl' else mat, root)
O['Cylinders'] = y.obj('Cylinders', cylmat, root)
hold = empty('PropAnim', parent=root); spin = empty('PropSpin', parent=hold)
O['Hub'] = h.obj('Hub', mat, spin); O['Blades'] = p.obj('Blades', cylmat, spin); O['Blur'] = q.obj('Blur', blurmat, spin)
for k, o in O.items(): print(k, len(o.data.polygons), 'tris')
# attachment surfaces. The propeller has none, so it cannot hit anything.
hull(O['Core'], 'CoreHull1', [(.079, .06), (.62, .10)], L, 12); hull(O['Core'], 'CoreHull2', [(.62, .10), (.74, .23), (.93, .30)], L)
hull(O['Bare'], 'BareHull1', [(.97, .60), (1.42, .60)], L); hull(O['Bare'], 'BareHull2', [(1.42, .52), (1.60, .52)], L); hull(O['Bare'], 'BareHull3', [(1.60, .42), (2.15, .58)], L)
H = lambda x, f: [w.p(x, f(x, 18*i), 18*i) for i in range(20)]; hull(O['Cowl'], 'CowlHull1', [w.p(*wild.nose(k, 18*i), 18*i) for k in (0, 4) for i in range(20)]+H(wild.BEAD, wild.rad)+H(wild.GAP, wild.rad), L); hull(O['Cowl'], 'CowlHull2', H(wild.STEP, wild.body)+H(1.96, wild.body)+H(L, wild.body), L)
for o, k, g in (('AltCowl', 'AltHull', ring), ('StraightCowl', 'StraightHull', ring0)):
    hull(O[o], k+'1', [(.763, .508), (.85, .606), (1.05, .662), (1.47, .672), (1.70, .672)], L)
    hull(O[o], k+'2', [v for x in (1.70, 1.901, 2.35, 2.85) for v in g(x, 18)], L); hull(O[o], k+'3', [v for x in (2.85, 3.32, 3.66, 3.88, TAIL) for v in g(x, 18)], L)
g = [20*i for i in range(18)]; W = lambda x, r=0: [B.p(x, r or WIDE(a), a) for a in g]
hull(O['ExtraCowl'], 'WideHull1', W(.763, .52)+[B.p(*bend(.44)(a), a) for a in g]+W(1.07)+W(1.70), L)
hull(O['ExtraCowl'], 'WideHull2', [v for x in (1.70, 1.901, 2.35, 2.85) for v in oring(x, g)], L); hull(O['ExtraCowl'], 'WideHull3', [v for x in (2.85, 3.32, 3.66, 3.88, TAIL) for v in oring(x, g)], L)
empty('exhaustTransform', (0, -.60, L/2-1.92), 180, root)
f = sys.argv[1]+'/r1830.mu'; finish(root, L, f, XP)
animate(f, 'r1830')
