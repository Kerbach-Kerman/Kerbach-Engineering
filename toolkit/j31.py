"""General Electric J31 (I-16). Usage: python j31.py OUTDIR
Double-sided centrifugal compressor with ten reverse-flow cans: their burner domes face the rear, round the jet pipe.
The cowl is made up: the real engine was buried in the Bell P-59's wing roots, so it borrows that aircraft's intake shape."""
import sys
from jetkit import *
L = 1.83
root, mat = start('j31')
CANS = [90+36*i for i in range(10)]; RC, RO = .405, .117          # can centre line and radius

def screen(m, x0, r0, x1, r1, n, k, depth=.03, wire=.0045, seg=40):
    """Wire mesh intake: n wires lengthways and k round, standing clear of a dark hollow behind them."""
    m.lathe('dark', [(x0, r0), (x0+.004, r0-depth), (x1-.004, r1-depth), (x1, r1)], seg)
    R = lambda x: r0+(r1-r0)*(x-x0)/(x1-x0); uv = [m.sw('iron', *z) for z in ((.3, .3), (.3, .7), (.7, .7), (.7, .3))]
    strip = lambda xa, xb, a, b, h: m.quad([m.p(xa, R(xa)+h, a), m.p(xb, R(xb)+h, a), m.p(xb, R(xb)+h, b), m.p(xa, R(xa)+h, b)], uv)
    for i in range(n): a = 360*i/n; w = math.degrees(wire/2/max(r0, r1)); strip(x0, x1, a-w, a+w, 0)
    for i in range(1, k+1):
        x = x0+(x1-x0)*i/(k+1)
        for j in range(seg): strip(x-wire/2, x+wire/2, 360*j/seg, 360*(j+1)/seg, .001)

def wrap(a, d=0):
    """Radius of a sheet pulled tight round the ten cans."""
    t = abs((a-90+18) % 36-18); q = math.radians(t)
    if t < 4.05: return RC*math.cos(q)+math.sqrt((RO+.003)**2-(RC*math.sin(q))**2)+d
    return (RC*math.cos(math.radians(18))+RO+.003)/math.cos(math.radians(18-t))+d

# ---- always shown: accessory drive and front intake, jet pipe at the back
c = Mesh(L)
c.lathe('dark', [(.10, 0), (.10, .16), (.11, .205)], 40)
c.lathe('alu', [(.11, .205), (.10, .215), (.105, .235), (.15, .240), (.17, .240)], 40, v=(0, .4)); c.bolts(.102, .222, 20, .007, 'white')
screen(c, .17, .238, .385, .400, 90, 11, .045)                                               # front intake
c.lathe('alu', [(.385, .400), (.380, .418), (.390, .432), (.42, .432)], 48, v=(0, .4)); c.bolts(.384, .424, 40, .007, 'white')
for k in range(10): c.pipe('white', [(.165, .246, 36*k), (.385, .412, 36*k)], .009, 6)          # struts over the intake
c.cyl('steel', .055, 0, 0, .075, .11, 'along', 20); c.cyl('iron', .005, 0, 0, .042, .03, 'along', 14)     # starter
for r, a, w, h, sw in ((.150, 35, .042, .08, 'iron'), (.145, 90, .048, .07, 'black'), (.150, 145, .040, .08, 'brass'), (.145, 210, .046, .08, 'iron'), (.150, 270, .050, .07, 'black'), (.150, 330, .040, .08, 'red')):
    c.cyl(sw, .10-h/2+.005, r, a, w, h, 'along', 16); c.cyl('white', .096-h, r, a, w*.45, .012, 'along', 8)
c.pipe('copper', [(.06, .15, 50), (.03, .19, 62), (.06, .15, 76)], .007); c.pipe('copper', [(.06, .15, 225), (.03, .19, 240), (.06, .15, 256)], .007)
c.lathe('steel', [(1.46, .285), (1.50, .262), (1.56, .240)], 40, v=(.3, .6)); c.lathe('heat', [(1.56, .240), (1.795, .236)], 40, v=(0, .85))
c.lathe('heat', [(1.795, .236), (1.795, .256), (1.83, .256), (1.83, .226)], 40, v=(.8, .95)); c.bolts(1.793, .247, 28, .006)
c.lathe('heat', [(1.83, .226), (1.05, .226)], 40, v=(1, .3))
c.lathe('dark', [(1.05, .23), (1.05, .05)], 40); c.blades(1.12, .135, .224, 48, .040, -35)
c.lathe('heat', [(1.08, .140), (1.16, .136), (1.40, .075), (1.60, .015), (1.61, 0)], 24, v=(.3, .95))      # tail cone
for a in (45, 135, 225, 315): c.box('dark', 1.27, .165, a, (.014, .13, .10), .005)

# ---- shown without the cowl
b = Mesh(L)
b.lathe('cast', [(.42, .432), (.425, .470), (.455, .478), (.525, .478), (.555, .470), (.56, .432)], 48)       # compressor case
b.lathe('alu', [(.482, .478), (.480, .492), (.500, .492), (.498, .478)], 48, v=(0, .3)); b.bolts(.480, .485, 40, .006, 'white')
b.lathe('alu', [(.56, .432), (.575, .425), (.575, .395)], 48, v=(0, .4))
screen(b, .575, .392, .790, .290, 80, 9, .040)                                                 # rear intake, seen between the cones
b.lathe('steel', [(.79, .292), (.80, .305), (.83, .305), (.84, .290), (1.46, .285)], 40)          # centre casing
b.lathe('dark', [(.955, RC-.02), (.956, .285)], 40)
for i, a in enumerate(CANS):
    u = i*.23 % 1; q = b.frame(0, RC, a); q0 = b.frame(0, .418, a)
    b.lathe('alu', [(.548, .066), (.548, .082), (.572, .082), (.572, .066)], 20, v=(0, .4), uo=u, rep=.2, at=q0)            # elbow flange on the compressor
    b.lathe('cast', [(.572, .064), (.64, .062), (.70, .066), (.80, .084), (.885, .106)], 20, uo=u, rep=.33, at=q0)            # delivery cone
    b.lathe('alu', [(.885, .106), (.885, .1235), (.925, .1235), (.925, .115)], 24, v=(0, .5), uo=u, rep=.3, at=q)
    b.lathe('steel', [(.925, .115), (1.445, .115)], 24, v=(.05, .8), uo=u, rep=.33, at=q)                                     # can
    b.lathe('alu', [(1.445, .115), (1.445, .1235), (1.480, .1235), (1.480, .112)], 24, v=(0, .5), uo=u, rep=.3, at=q)
    b.lathe('steel', [(1.480, .112)]+[(1.480+.105*math.sin(math.radians(t)), .112*math.cos(math.radians(t))) for t in range(12, 91, 13)], 24, v=(.1, .7), uo=u, rep=.33, at=q)     # burner dome
    for x, s in ((.884, 1), (1.481, -1)):
        for k in range(14):                                                                  # flange bolts, facing outwards from each end
            t = 2*math.pi*k/14; o = [q@V((.1185*math.cos(t)+.0045*dx, .1185*math.sin(t)+.0045*dy, -x+s*.003)) for dx, dy in ((-1, -1), (1, -1), (1, 1), (-1, 1))][::s]
            b.quad(o, [b.sw('white', *z) for z in ((.4, .4), (.6, .4), (.6, .6), (.4, .6))])
    b.cyl('iron', 1.592, RC, a, .026, .035, 'along', 12); b.cyl('brass', 1.622, RC, a, .015, .045, 'along', 8)                # burner
    f = b.frame(1.64, RC, a); pts = [(0, 0)]+[(.034*math.cos(t*math.pi/3), .034*math.sin(t*math.pi/3)-.034) for t in range(1, 11)]    # looped fuel line
    P = [f@V((x, y, -.0022*k)) for k, (x, y) in enumerate(pts)]
    b.pipe('copper', [(L/2-p.z, math.hypot(p.x, p.y), math.degrees(math.atan2(p.y, p.x))) for p in P]+[(1.655, .300, a+6)], .005, 5, 1)
    b.pipe('iron', [(1.40, RC-.03, a+13), (1.40, RC-.03, a+23)], .020, 8, 1)
for k in range(20): b.pipe('copper', [(1.655, .300, 18*k), (1.655, .300, 18*k+18)], .008, 6, 1)      # fuel ring round the jet pipe
n = 80                                                    # sheet steel band round the cans
for x0, x1, h, sw, v in ((.985, 1.385, 0, 'steel', (.05, .85)), (.985, 1.005, .004, 'alu', (0, .3)), (1.365, 1.385, .004, 'alu', (0, .3))):
    b.loft(sw, lambda x, a: (x, wrap(a, h)), [x0, x1], v, 0, n)
    b.loft('dark', lambda x, a: (abs(x), wrap(a, h if x > 0 else -.006)), [-x0, x0], (0, .3), 0, n); b.loft('dark', lambda x, a: (x if x < 9 else x1, wrap(a, h if x < 9 else -.006)), [x1, 9], (0, .3), 0, n)
b.box('white', 1.185, wrap(54)+.002, 54, (.05, .004, .12), .001); b.box('white', 1.185, wrap(126)+.002, 126, (.05, .004, .12), .001)      # maker's plates
for a in (0, 180):                                                                             # side trunnions
    b.box('cast', .49, .490, a, (.12, .05, .09), .010); b.cyl('steel', .49, .515, a, .036, .026, 'out', 18)
b.box('black', .33, .435, 118, (.13, .08, .12), .014); b.cyl('white', .33, .482, 118, .020, .02, 'out', 10)     # control box, filter, pump, oil sump
b.cyl('brass', .32, .425, 60, .040, .16, 'along', 16); b.cyl('black', .32, .425, 60, .043, .02, 'along', 16)
b.box('cast', .31, .415, 270, (.22, .10, .18), .018); b.cyl('red', .31, .470, 270, .020, .02, 'out', 10)
b.pipe('white', [(.05, .10, 160), (.05, .30, 152), (.30, .45, 152), (.50, .515, 152), (.64, .465, 160)], .012, 7)
b.pipe('copper', [(.36, .47, 114), (.50, .525, 110), (.62, .50, 108), (.90, .50, 108), (1.45, .50, 108), (1.60, .44, 108), (1.655, .31, 108)], .009)
b.pipe('black', [(.40, .43, 64), (.50, .525, 70), (.62, .50, 72), (.95, .50, 72), (1.45, .50, 72), (1.62, .42, 72), (1.655, .31, 72)], .008)
b.pipe('blue', [(.24, .42, 60), (.14, .36, 58), (.05, .25, 50), (.05, .16, 38)], .009); b.pipe('iron', [(.24, .43, 268), (.10, .33, 262), (.05, .16, 262)], .011)
for x, r0 in ((.49, .47), (1.375, .50)):                                                       # wing mounts
    for a in (74, 106): b.pipe('iron', [(x, r0, a), (x, .638, 90)], .015, 8)
    b.box('iron', x, .640, 90, (.09, .045, .07), .010); b.cyl('brass', x, .640, 90, .013, .12, 'around', 10)
b.box('steel', .9325, .658, 90, (.065, .024, .97), .006)

# ---- shown with the cowl: a pod with an intake that can be square (the P-59's) or round
X = [-.70, -.55, -.25, .15, .60, 1.05, 1.45, 1.80, 2.08]
def cowl(W, H, N):
    """A pod: half widths W, half heights H and squareness N (2 = round) at the stations X."""
    w = Mesh(L)
    def curve(R, x):
        n = len(X)-1; i = max(0, min(n-1, sum(x >= q for q in X)-1)); h = X[i+1]-X[i]; t = (x-X[i])/h
        m = [(R[min(k+1, n)]-R[max(k-1, 0)])/(X[min(k+1, n)]-X[max(k-1, 0)])*h for k in (i, i+1)]
        return (2*t**3-3*t*t+1)*R[i]+(t**3-2*t*t+t)*m[0]+(3*t*t-2*t**3)*R[i+1]+(t**3-t*t)*m[1]
    def shape(a, p, q, n):                                             # flatter above than below, like the P-59's intake
        s, k = math.sin(math.radians(a)), math.cos(math.radians(a)); n = n if s > 0 else n+(min(n, 2.2)-n)*.6*s*s
        return (abs(k/p)**n+abs(s/q)**n)**(-1/n)
    def skin(x, a, d=0): return x, shape(a, curve(W, x), curve(H, x), curve(N, x))+d
    def span(a, b, n): return [a+(b-a)*i/n for i in range(n+1)]
    lip = [(-.70, 0), (-.735, -.012), (-.750, -.030), (-.740, -.048), (-.70, -.056)]
    w.loft('dark', lambda i, a: (lip[int(i)][0], skin(-.70, a, lip[int(i)][1])[1]), range(4, -1, -1), seg=64)          # black intake lip
    S = [(-.70, -.10, 7, 0), (-.10, .62, 7, .37), (.62, 1.36, 7, .12), (1.36, 2.08, 8, .6)]
    for i, (p, q, n, u) in enumerate(S):
        w.loft('paint', skin, span(p+(.006 if i else 0), q-(.006 if i < 3 else 0), n), uo=u, seg=64)
        if i: w.loft('dark', lambda x, a: skin(x, a, 0 if abs(x-p) > .0055 else -.010), [p-.006, p-.005, p+.005, p+.006], seg=64)     # panel seams
    def duct(x, a): t = (x+.70)/1.08; t = t*t*(3-2*t); return x, skin(-.70, a, -.056)[1]*(1-t)+.520*t
    w.loft('alu', duct, span(.38, -.70, 9), v=(1, 0), seg=64); w.lathe('dark', [(.38, .40), (.38, .522)], 64)                      # intake duct, square to round
    NOSE = [(.162-.420*math.sin(math.radians(t)), .260*math.cos(math.radians(t))) for t in range(90, -1, -6)]                            # smooth cover over the accessories
    w.lathe('paint', NOSE, 48, v=(.80, .97)); w.lathe('dark', [(.162, .260), (.169, .254), (.169, .236)], 48)
    w.lathe('dark', [(2.08, .315), (2.06, .306), (1.90, .330), (1.90, .22)], 48)                                                     # gap round the jet pipe
    w.lathe('heat', [(1.90, .242), (2.19, .238), (2.22, .234), (2.22, .222)], 40, v=(.35, .95)); w.lathe('heat', [(2.22, .222), (1.82, .226)], 40, v=(1, .5))
    for s in (0, 180):
        f = lambda a: a if s == 0 else 180-a
        for x in (-.40, .25, .95, 1.60): w.box('iron', x, skin(x, f(-30))[1], f(-30), (.045, .010, .020), .003)                    # cowl catches
    for x, a in ((.20, 268), (.90, 272), (1.25, 266)): w.cyl('iron', x, skin(x, a)[1], a, .016, .03, 'out', 10, bev=.004)            # drains
    fair = bmesh.new(); XC = .915                                       # wing seat: a low leaf-shaped saddle, level on top
    out = [(-.56, 0), (-.50, .045), (-.34, .092), (-.08, .112), (.18, .100), (.36, .062), (.50, .028), (.58, 0)]
    loop = out+[(x, -y) for x, y in out[-2:0:-1]]
    def base(x, y): p, q, n = (curve(z, XC+x) for z in (W, H, N)); return q*(1-abs(y/p)**n)**(1/n)-.025
    rows = [[fair.verts.new((y*k, base(x*e, y*k) if n == 0 else h-max(0, x-.20)*.22, -x*e)) for x, y in loop] for n, (k, h, e) in enumerate(((1.35, 0, 1), (1.04, .656, .97), (.94, .670, .93)))]
    for P, Q in zip(rows, rows[1:]):
        for i in range(len(loop)): k = (i+1) % len(loop); fair.faces.new((P[i], P[k], Q[k], Q[i]))
    n = len(loop)
    for i in range(len(out)-1): fair.faces.new([rows[-1][j] for j in dict.fromkeys((i, i+1, (n-i-1) % n, (n-i) % n))])
    fairing = [w.frame(XC, 0, 90)@v.co for v in fair.verts]; bmesh.ops.recalc_face_normals(fair, faces=fair.faces)
    if sum(f.normal.y for f in fair.faces) < 0: bmesh.ops.reverse_faces(fair, faces=fair.faces)
    w.add(fair, 'paint', w.frame(XC, 0, 90), .1)
    return w, skin, fairing
w, skin, fairing = cowl([.445, .500, .565, .605, .620, .610, .550, .440, .315],
                        [.385, .455, .545, .600, .618, .608, .548, .440, .315], [4.2, 4.0, 3.5, 3.0, 2.7, 2.5, 2.3, 2.1, 2.0])        # square: the P-59's intake; squareness fades to round at the tail
R = [.420, .482, .558, .602, .620, .610, .550, .440, .315]
o, oskin, ofairing = cowl(R, R, [2]*9)                                # round, like the Derwent's

for m, n in ((c, 'Core'), (b, 'Bare'), (w, 'Cowl'), (o, 'AltCowl')): O = m.obj(n, mat, root); print(n, len(O.data.polygons), 'tris'); globals()[n] = O
# attachment surfaces, one set for each look
for i, p in enumerate(([(0, .19), (.11, .235), (.17, .242), (.385, .43)], [(.42, .47), (.455, .485), (.555, .485), (.885, .518)], [(.885, .522), (1.48, .522), (1.585, .44)], [(1.585, .256), (1.83, .256)])):
    hull(Bare, f'BareHull{i+1}', p, L)
hull(Bare, 'BareHull5', [w.frame(.9325, .50, 90)@V((x, y, z)) for x in (-.04, .04) for y in (-.03, .170) for z in (-.485, .485)], L)
hull(Cowl, 'CowlHull1', [w.p(*skin(x, a), a) for x in (-.70, -.25, .60, 1.05, 1.45, 2.08) for a in range(0, 360, 18)], L)
hull(Cowl, 'CowlHull2', fairing, L); hull(Cowl, 'CowlHull3', [(2.06, .242), (2.22, .234)], L)
hull(AltCowl, 'AltHull1', [o.p(*oskin(x, a), a) for x in (-.70, -.25, .60, 1.05, 1.45, 2.08) for a in range(0, 360, 18)], L)
hull(AltCowl, 'AltHull2', ofairing, L); hull(AltCowl, 'AltHull3', [(2.06, .242), (2.22, .234)], L)
finish(root, L, sys.argv[1]+'/j31.mu')
