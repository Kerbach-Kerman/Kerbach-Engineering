"""Wright R-1820-97 Cyclone with the B-17G Flying Fortress's three-blade propeller and turbosupercharger. Usage: python r1820.py OUTDIR
Uses kerbach_radial.png (radial_sheet.py) as it is. x = 0 is the tip of the propeller hub.
One row of nine cylinders, 1.40 m across, propeller 3.53 m (11 ft 7 in). x = 2.00 is the firewall, where it bolts to the aircraft.
Looks are the same as the R-1830's, with the turbo underneath as on the B-17's outer engines, and the SBD Dauntless's cowl without it (us_cowls.py)."""
import sys
from propkit import *
L, XP, RP = 2.00, .43, 1.765
root, mat = start('r1820'); cylmat = radial_mat('kerbach_radial', 'KSP/Specular'); blurmat = radial_mat('kerbach_blur', 'KSP/Alpha/Translucent')
def painted(m, sw, pts, seg):                            # lathe in one plain colour of the sheet
    for (x0, r0), (x1, r1) in zip(pts, pts[1:]):
        for j in range(seg):
            a, b = 360*j/seg, 360*(j+1)/seg; m.quad([m.p(x0, r0, a), m.p(x1, r1, a), m.p(x1, r1, b), m.p(x0, r0, b)], [m.sw(sw, *q) for q in ((.3, .3), (.3, .7), (.7, .7), (.7, .3))])

# ---- one row of nine big cylinders, fins painted
y = Mesh(L); XC = 1.06; CYL = [90+40*k for k in range(9)]
for a in CYL:
    ribbed(y, XC, a, [(.28, .096), (.455, .096)], (0, 128), 14); ribbed(y, XC, a, [(.455, .096), (.46, .124), (.585, .124), (.625, .100), (.655, .055), (.66, 0)], (128, 256), 14, sx=1.08)
    for o in (-1, 1): rocker(y, XC-.01, .650, a, o*.088, (.074, .095, .15))

# ---- always shown: blue-grey nose case, crankcase, blower, plumbing
c = Mesh(L)
c.lathe('steel', [(.50, 0), (.50, .055), (.66, .055)], 16)
painted(c, 'blue', [(.65, .052), (.65, .092), (.665, .104), (.69, .112), (.70, .150), (.725, .195), (.765, .232), (.82, .258), (.875, .268)], 28)
painted(c, 'blue', [(.875, .268), (.875, .292), (.905, .292), (.91, .280), (.95, .288), (1.18, .288), (1.21, .275)], 27)
c.lathe('alu', [(1.21, .275), (1.22, .37), (1.27, .39), (1.34, .375), (1.38, .32)], 28)
c.lathe('cast', [(1.38, .32), (1.42, .30), (1.44, .33), (1.55, .33), (1.59, .29), (1.63, .21), (1.72, .19), (1.725, 0)], 28)
c.bolts(.873, .280, 27, .011); c.bolts(.663, .088, 8, .009)
c.box('cast', .73, .215, 90, (.10, .09, .11), .014); c.cyl('steel', .70, .245, 90, .035, .09, 'along', 10)                        # propeller governor
c.box('cast', .84, .285, 270, (.13, .10, .15), .018); c.cyl('brass', .84, .340, 270, .022, .02, 'out', 8)                          # oil sump, between the two lowest cylinders
IG = .345; c.pipe('iron', [(.90, IG, a) for a in range(0, 361, 15)], .014, 5, 1)                                                  # ignition ring
for a in CYL:
    for o in (-1, 1):
        c.pipe('black', [(.835, .255, a+o*9), (.955, .628, a+o*8.2)], .015, 6, 1); c.cyl('steel', .845, .270, a+o*9, .022, .045, 'out', 8)      # pushrods, all in front on this engine
    c.pipe('iron', [(.90, IG, a+3), (.905, .43, a+3), (.945, .535, a+2)], .008, 4, 1); c.cyl('brass', .930, .535, a+2, .018, .045, 'along', 8)     # spark plug in the front of the head
    c.pipe('black', [(1.29, .37, a+14), (1.30, .46, a+14), (1.21, .575, a+12), (1.14, .575, a+9)], .037, 7, 2)                       # intake pipes
c.box('cast', 1.50, .37, 90, (.24, .15, .17), .02); c.box('dark', 1.50, .452, 90, (.18, .012, .13), .003)                         # carburettor
for a in (55, 125): c.cyl('black', 1.73, .14, a, .060, .16, 'along', 12)                                                           # two magnetos
c.cyl('steel', 1.79, .05, 270, .065, .16, 'along', 12); c.cyl('red', 1.76, .16, 200, .040, .12, 'along', 10); c.cyl('steel', 1.76, .16, 340, .040, .12, 'along', 10)
c.pipe('copper', [(1.46, .335, 215), (1.54, .355, 225), (1.66, .27, 235), (1.76, .16, 240)], .013, 5, 2)

# ---- turbosupercharger: lies flat on the belly, its turbine wheel open to the air below
XT, RT = 1.74, .205
def turbo(m, r):
    """r = how far its turbine face sits below the centre line."""
    m.cyl('iron', XT, r-.055, 270, RT, .10, 'out', 24, bev=.022); m.cyl('steel', XT, r-.002, 270, RT-.030, .012, 'out', 24, bev=.003)
    m.cyl('dark', XT, r+.002, 270, RT-.045, .012, 'out', 24, bev=.002); f = m.frame(XT, r+.012, 270)
    for k in range(20):                                  # turbine blades, a little tilted
        t0, t1 = 2*math.pi*k/20, 2*math.pi*(k+.62)/20; q = [f@V((R*math.cos(t), h, -R*math.sin(t))) for R, t, h in ((.082, t0, 0), (RT-.052, t0, 0), (RT-.052, t1, .010), (.082, t1, .010))]
        m.quad(q, [m.sw('iron', *w) for w in ((.3, .3), (.7, .3), (.7, .7), (.3, .7))])
    m.cyl('alu', XT, r+.018, 270, .082, .030, 'out', 16, bev=.010); m.cyl('iron', XT, r+.036, 270, .030, .012, 'out', 8)

# ---- shown without the cowl: exhaust collector down to the turbo, and the engine mount
b = Mesh(L); RX = 1.295
b.pipe('iron', [(RX, .555, a) for a in range(-90, 271, 10)], .050, 8, 1)
for a in CYL: b.pipe('iron', [(XC+.09, .565, a-10), (1.22, .580, a-10), (RX, .56, a-7)], .036, 7, 1)
b.pipe('iron', [(RX, .56, 270), (1.38, .60, 270), (1.48, .615, 270), (1.60, .60, 270)], .066, 10, 2); turbo(b, .640)
b.pipe('white', [(XT, .50, 270), (XT, .42, 262), (1.62, .39, 235), (1.52, .40, 190)], .050, 8, 3)                                  # compressed air back towards the carburettor
b.cyl('alu', XT, .50, 270, .150, .09, 'out', 20, bev=.03)
b.pipe('black', [(1.42, .40, a) for a in range(0, 361, 20)], .022, 6, 1)
for k in range(4):
    e = 45+90*k
    for o in (-26, 26): b.pipe('black', [(1.42, .40, e+o), (1.98, .58, e)], .019, 6, 1)
    b.box('iron', 1.975, .58, e, (.10, .10, .05), .008); b.cyl('iron', 1.405, .40, e, .032, .06, 'along', 8)

# ---- shown with the cowl: short, plain drum with a rounded lip and flaps all the way round, open at the bottom for the exhaust
RC = .752
def front(w, bends=False):
    w.lathe('paint', [(.855, .520), (.828, .527), (.812, .548), (.815, .576), (.840, .616), (.89, .663), (.96, .703), (1.05, .733), (1.16, .749), (1.28, RC), (1.40, .750)], 48)
    w.lathe('dark', [(1.40, .742), (1.10, .722), (.97, .690), (.90, .630), (.855, .520)], 48)
    def plate(a0, a1, r0, r1, x0, x1, n=2, t=.008):
        P = lambda i, k, d: w.p((x0, x1)[k], (r0, r1)[k]-d, a0+(a1-a0)*i/n); u = lambda i: (a0+(a1-a0)*i/n)/360
        for i in range(n):
            w.quad([P(i, 0, 0), P(i, 1, 0), P(i+1, 1, 0), P(i+1, 0, 0)], [(u(i), w.bv('paint', .70)), (u(i), w.bv('paint', .99)), (u(i+1), w.bv('paint', .99)), (u(i+1), w.bv('paint', .70))])
            w.quad([P(i+1, 0, t), P(i+1, 1, t), P(i, 1, t), P(i, 0, t)], [(u(i), w.bv('dark', q)) for q in (.1, .9, .9, .1)])
            w.quad([P(i, 1, 0), P(i, 1, t), P(i+1, 1, t), P(i+1, 1, 0)], [w.sw('iron', .5+.1*q, .5) for q in (0, 1, 1, 0)])
    for k in range(17): plate(-79+20*k+.7, -59+20*k-.7, .749, .778, 1.405, 1.58)            # seventeen flaps, the eighteenth place is the exhaust's
    w.lathe('dark', [(1.42, .56), (1.52, .65), (1.60, .712)], 40)
    w.pipe('iron', [(1.36, .60, 270), (1.44, .690, 270), (1.52, .725, 270), (1.62, .710, 270)], .070, 10, 3); turbo(w, .748)
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=(.50, .05, .47), verts=bm.verts); bmesh.ops.bevel(bm, geom=bm.edges[:], offset=.02, segments=1, affect='EDGES')
    if bends:                                            # cut into strips, so that it bends with the skin and the skin can't come through it
        for k, way in ((k, way) for way in ((1, 0, 0), (0, 0, 1)) for k in range(-4, 5)): bmesh.ops.bisect_plane(bm, geom=bm.verts[:]+bm.edges[:]+bm.faces[:], plane_co=[k*.0525*q for q in way], plane_no=way)
    w.add(bm, 'iron', w.frame(XT, .690, 270))            # heat shield the turbo sits in
w = Mesh(L); front(w, True)                                             # standard: flat end that bolts to a fuselage
w.lathe('paint', [(1.575, .700), (1.62, .714), (1.67, .717), (1.72, .720), (1.77, .720), (1.82, .720), (1.865, .720), (1.91, .720), (1.955, .720), (2.00, .720)], 40, uo=.3)      # short rings, so that the Match button can bend it
w.lathe('steel', [(2.00, .720), (2.001, 0)], 40)

# ---- nacelles: the same front with a long tail, to hang on a wing
TAIL = 4.20
def nacelle(lift):
    """lift = how far the tail tip sits above the centre line: .33 keeps the top straight and sweeps the belly up, 0 is straight."""
    n = Mesh(L); front(n); X1 = 1.95
    def size(x):
        t = max(0, (x-X1)/(TAIL-X1)); h = .720*math.sqrt(max(0, 1-t**2.3))*(1-.12*t)
        return (.700+.020*math.sin(math.pi/2*min(1, (x-1.575)/.15)) if x < X1 else h), lift*t**1.6
    def ring(x, m=40): h, l = size(x); return [V((h*math.cos(2*math.pi*j/m), l+h*math.sin(2*math.pi*j/m), L/2-x)) for j in range(m)]
    def skin(X, v):
        R = [ring(x) for x in X]
        for i in range(len(X)-1):
            v0, v1 = (n.bv('paint', v[0]+(v[1]-v[0])*(x-X[0])/(X[-1]-X[0])) for x in X[i:i+2])
            for j in range(40):
                k = (j+1) % 40; P = [R[i][j], R[i+1][j], R[i+1][k], R[i][k]]; T = [(.3+j/40, v0), (.3+j/40, v1), (.3+(j+1)/40, v1), (.3+(j+1)/40, v0)]
                if X[i+1] == TAIL: P.pop(2); T.pop(2)
                n.quad(P, T)
    skin([1.575, 1.64, 1.75, 1.95, 2.18, 2.45, 2.72, 3.00, 3.28, 3.52], (0, 1)); skin([3.52, 3.71, 3.88, 4.02, 4.12, 4.18, TAIL], (.72, .97))
    return n, ring
n, ring = nacelle(.33); z, ring0 = nacelle(0)

# ---- propeller: long Hydromatic dome and wide blades
h = Mesh(L)
h.lathe('alu', [(0, 0), (.004, .030), (.018, .060), (.045, .080), (.09, .092), (.24, .096), (.255, .112), (.30, .114), (.32, .125), (.35, .134), (.50, .134), (.52, .115), (.53, .058)], 22)
for k in range(3): h.cyl('steel', XP, .165, 90+120*k, .072, .15, 'out', 12); h.cyl('iron', XP, .235, 90+120*k, .082, .025, 'out', 12)
p = Mesh(L); pitch = lambda r: math.degrees(math.atan(.75*RP*math.tan(math.radians(26))/r))
blades(p, XP, RP, 3, [(r, ch, t, min(62, pitch(r))) for r, ch, t in ((.23, .112, .112), (.35, .132, .098), (.52, .205, .070), (.75, .272, .048), (1.05, .298, .034), (1.35, .286, .024), (1.58, .235, .017), (1.71, .150, .011), (RP, .055, .007))])
q = Mesh(L); disc(q, XP, RP)

# ---- the SBD Dauntless's cowl, a fifth look without the turbo (us_cowls.py)
import us_cowls
us, u = us_cowls.dauntless(); usmat = us_cowls.own_mat('kerbach_dauntless_cowl', 'KSP/Bumped Specular', 'kerbach_dauntless_cowl', True)

O = {}
for m, k in ((c, 'Core'), (b, 'Bare'), (w, 'Cowl'), (n, 'AltCowl'), (z, 'StraightCowl')): O[k] = m.obj(k, mat, root)
O['ExtraCowl'] = u.obj('ExtraCowl', usmat, root); O['Cylinders'] = y.obj('Cylinders', cylmat, root)
hold = empty('PropAnim', parent=root); spin = empty('PropSpin', parent=hold)
O['Hub'] = h.obj('Hub', mat, spin); O['Blades'] = p.obj('Blades', cylmat, spin); O['Blur'] = q.obj('Blur', blurmat, spin)
for k, o in O.items(): print(k, len(o.data.polygons), 'tris')
# attachment surfaces. The propeller has none, so it cannot hit anything.
hull(O['Core'], 'CoreHull1', [(.0, .06), (.09, .092), (.53, .125)], L, 12); hull(O['Core'], 'CoreHull2', [(.65, .10), (.725, .195), (.875, .292)], L)
hull(O['Bare'], 'BareHull1', [(.93, .69), (1.15, .69)], L); hull(O['Bare'], 'BareHull2', [(1.15, .61), (1.35, .61)], L); hull(O['Bare'], 'BareHull3', [(1.35, .42), (2.00, .61)], L)
FH = [(.812, .548), (.89, .663), (1.05, .733), (1.28, RC), (1.58, .756)]
hull(O['Cowl'], 'CowlHull1', FH, L); hull(O['Cowl'], 'CowlHull2', [(1.58, .718), (2.00, .720)], L)
for o, k, g in (('AltCowl', 'AltHull', ring), ('StraightCowl', 'StraightHull', ring0)):
    hull(O[o], k+'1', FH, L)
    hull(O[o], k+'2', [v for x in (1.58, 1.951, 2.45, 3.00) for v in g(x, 18)], L); hull(O[o], k+'3', [v for x in (3.00, 3.52, 3.88, 4.12, TAIL) for v in g(x, 18)], L)
hull(O['ExtraCowl'], 'ExtraHull1', [(x+2.13, r) for x, r in us_cowls.NOSE[1::2]+[(-.60, .772)]], L); hull(O['ExtraCowl'], 'ExtraHull2', [v+V((0, 0, us_cowls.SHIFT['dauntless'])) for x in (us.X0, -.40, us.L) for v in (us_cowls.pt(u, x, *p) for p in us.ring(x)[::3])], L)
empty('exhaustTransform', (0, -.80, L/2-XT), 180, root)
f = sys.argv[1]+'/r1820.mu'; finish(root, L, f, XP)
animate(f, 'r1820')
