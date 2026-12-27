"""Rolls-Royce Derwent V. Usage: python derwent5.py OUTDIR
Nine combustion cans round a double-sided centrifugal compressor. The Meteor nacelle is longer than the engine at both ends."""
import sys
from jetkit import *
L = 2.25
root, mat = start('derwent5')
CANS = [90+40*i for i in range(9)]

def tilted(m, a, x0, r0, x1, r1):
    """Matrix for lathe(at=...): local x runs from (x0, r0) towards (x1, r1) in the plane at angle a."""
    o, e = m.p(x0, r0, a), m.p(x1, r1, a); z = (o-e).normalized(); t = math.radians(a); c = V((math.sin(t), -math.cos(t), 0)); y = z.cross(c)
    q = M((c, y, z)).transposed().to_4x4(); q.translation = o; return q
def trunk(m, sw, a, st, seg=14):
    """Cast duct through stations (x, r, half width, half height), squarish at first and round at the end."""
    rings = []
    for i, (x, r, w, h) in enumerate(st):
        n = i/(len(st)-1); e = .55+.45*n; p, q = st[max(i-1, 0)], st[min(i+1, len(st)-1)]
        d = V((q[1]-p[1], q[0]-p[0])).normalized(); f = m.frame(x, r, a); ring = []
        for j in range(seg):
            t = 2*math.pi*j/seg; cs, sn = math.cos(t), math.sin(t)
            u, v = w*math.copysign(abs(cs)**e, cs), h*math.copysign(abs(sn)**e, sn); ring.append(f@V((u, v*d.y, v*d.x)))
        rings.append(ring)
    for A, B in zip(rings, rings[1:]):
        for j in range(seg):
            k = (j+1) % seg; m.quad([A[j], B[j], B[k], A[k]], [m.sw(sw, *z) for z in ((.3, .3), (.3, .7), (.7, .7), (.7, .3))])

def screen(m, x0, r0, x1, r1, n, k, depth=.03, wire=.0045, seg=40):
    """Wire mesh intake: n wires lengthways and k round, standing clear of a dark hollow behind them."""
    m.lathe('dark', [(x0, r0), (x0+.004, r0-depth), (x1-.004, r1-depth), (x1, r1)], seg)
    R = lambda x: r0+(r1-r0)*(x-x0)/(x1-x0); uv = [m.sw('iron', *z) for z in ((.3, .3), (.3, .7), (.7, .7), (.7, .3))]
    strip = lambda xa, xb, a, b, h: m.quad([m.p(xa, R(xa)+h, a), m.p(xb, R(xb)+h, a), m.p(xb, R(xb)+h, b), m.p(xa, R(xa)+h, b)], uv)
    for i in range(n): a = 360*i/n; w = math.degrees(wire/2/max(r0, r1)); strip(x0, x1, a-w, a+w, 0)
    for i in range(1, k+1):
        x = x0+(x1-x0)*i/(k+1)
        for j in range(seg): strip(x-wire/2, x+wire/2, 360*j/seg, 360*(j+1)/seg, .001)

# ---- always shown: accessory case and intake screen at the front, turbine and jet pipe at the back
c = Mesh(L)
c.lathe('dark', [(.075, 0), (.075, .20), (.085, .325)], 40)
c.lathe('alu', [(.085, .325), (.078, .345), (.085, .358), (.105, .358), (.105, .345)], 40, v=(0, .4))
c.lathe('dark', [(.105, .345), (.175, .345)], 40)
c.lathe('alu', [(.175, .345), (.175, .368), (.20, .368), (.20, .352)], 40, v=(0, .4))
screen(c, .20, .352, .445, .405, 120, 11)                                                     # front intake
c.lathe('alu', [(.445, .405), (.445, .43), (.47, .43)], 40, v=(0, .4))
for k in range(12):                                                                            # bracing over the screen
    a = 30*k; c.pipe('white', [(.20, .362, a), (.45, .418, a+15)], .008, 6); c.pipe('white', [(.20, .362, a+30), (.45, .418, a+15)], .008, 6)
c.bolts(.078, .335, 30, .008, 'white')
c.cyl('steel', .055, 0, 0, .085, .09, 'along', 20); c.cyl('iron', .015, 0, 0, .045, .03, 'along', 14)      # starter
for r, a, w, h, sw in ((.22, 40, .055, .075, 'iron'), (.22, 95, .065, .070, 'black'), (.22, 150, .050, .075, 'brass'), (.23, 215, .060, .075, 'iron'), (.22, 270, .070, .070, 'black'), (.23, 325, .050, .075, 'red')):
    c.cyl(sw, .080-h/2+.005, r, a, w, h, 'along', 16); c.cyl('white', .076-h, r, a, w*.45, .012, 'along', 8)
c.pipe('copper', [(.05, .20, 55), (.03, .27, 70), (.05, .20, 84)], .008); c.pipe('copper', [(.05, .20, 230), (.03, .28, 243), (.05, .20, 255)], .008)
c.lathe('steel', [(1.66, .262), (1.68, .258)], 40, v=(.4, .5)); c.lathe('heat', [(1.68, .258), (2.225, .254)], 40, v=(0, .85))
c.lathe('heat', [(2.225, .254), (2.225, .268), (2.25, .268), (2.25, .246)], 40, v=(.8, .95)); c.bolts(2.223, .261, 28, .006)
c.lathe('heat', [(2.25, .246), (1.44, .250)], 40, v=(1, .4))
c.lathe('dark', [(1.44, .255), (1.44, .05)], 40); c.blades(1.50, .150, .248, 54, .045, -35)
c.lathe('heat', [(1.46, .155), (1.54, .150), (1.75, .095), (1.95, .02), (1.96, 0)], 24, v=(.3, .95))
for a in (45, 135, 225, 315): c.box('dark', 1.68, .185, a, (.016, .13, .09), .005)

# ---- shown without the cowl
b = Mesh(L)
b.lathe('dark', [(.47, .43), (.485, .455), (.60, .455), (.64, .40), (.66, .28)], 40)           # compressor case
screen(b, .66, .285, .93, .240, 88, 12, .025)                                                  # rear intake, between the cans
b.lathe('cast', [(.93, .240), (1.20, .215), (1.36, .235)], 32)                                 # centre casing
for k in range(18): b.box('iron', .80, .262, 20*k, (.008, .012, .26), .002)                     # rear screen ribs
for i, a in enumerate(CANS):
    trunk(b, 'black', a, [(.50, .425, .115, .050), (.57, .455, .118, .072), (.66, .462, .105, .080), (.76, .450, .100, .088), (.85, .432, .112, .106), (.915, .418, .120, .118)])
    q = tilted(b, a, .905, .420, 1.375, .300); u = i*.21 % 1
    b.lathe('alu', [(0, .10), (0, .134), (.022, .134), (.022, .124)], 22, v=(0, .4), uo=u, rep=.25, at=q)      # joint flange
    b.lathe('steel', [(.022, .124), (.10, .126), (.20, .122), (.33, .108), (.44, .094), (.475, .092)], 22, v=(.08, .92), uo=u, rep=.33, at=q)
    b.lathe('alu', [(.105, .1255), (.108, .131), (.122, .131), (.125, .125)], 22, v=(0, .3), uo=u, rep=.25, at=q)
    for k in range(10):                                                                        # flange bolts
        t = 2*math.pi*k/10; o = [q@V((.129*math.cos(t)+dx, .129*math.sin(t)+dy, .008)) for dx, dy in ((-.006, -.006), (.006, -.006), (.006, .006), (-.006, .006))]
        b.quad(o, [b.sw('iron', *z) for z in ((.4, .4), (.6, .4), (.6, .6), (.4, .6))])
    b.cyl('black', .595, .535, a, .040, .022, 'out', 12); b.cyl('white', .595, .552, a, .016, .016, 'out', 6)     # burner cap and feed
    b.pipe('copper', [(.535, .505, a+20), (.555, .54, a+12), (.595, .553, a)], .006, 6, 2)
    b.pipe('iron', [(1.10, .425, a+8), (1.10, .425, a+32)], .020, 8)                           # flame tubes joining the cans
    b.cyl('brass', 1.17, .468, a-5, .012, .035, 'out', 8)
for k in range(18): b.pipe('copper', [(.535, .505, 20*k), (.535, .505, 20*k+20)], .008, 6, 1)   # fuel ring
b.bolts(.468, .443, 36, .008, 'white')
b.lathe('steel', [(1.36, .215), (1.36, .395), (1.385, .395), (1.39, .372), (1.44, .372), (1.445, .392), (1.465, .392), (1.47, .366), (1.55, .360), (1.555, .385), (1.58, .385), (1.585, .345), (1.63, .285), (1.66, .262)], 44, v=(0, 1))
for x, r, n in ((1.358, .384, 40), (1.443, .383, 36), (1.553, .374, 36)): b.bolts(x, r, n, .007, 'white')
for a in (0, 180):                                                                             # side trunnions
    b.box('cast', .47, .455, a, (.13, .07, .085), .012); b.cyl('steel', .47, .505, a, .042, .07, 'out', 18); b.cyl('iron', .47, .545, a, .022, .02, 'out', 10)
for s in (0, 180):                                                                             # bracing rods from the turbine to the trunnions, between the cans
    f = lambda a: a if s == 0 else 180-a
    b.pipe('white', [(.48, .49, f(6)), (.56, .55, f(17)), (.66, .50, f(29)), (1.42, .385, f(30))], .011); b.pipe('white', [(.48, .49, f(-4)), (.62, .50, f(-10)), (1.42, .385, f(-10))], .011)
b.pipe('white', [(.42, .44, 66), (.55, .59, 70), (.95, .565, 70), (1.22, .50, 70), (1.44, .43, 66), (1.44, .37, 66)], .022, 9)      # wrapped cooling air pipes
b.pipe('white', [(.46, .44, 292), (.62, .57, 290), (.95, .555, 290), (1.44, .43, 290), (1.44, .37, 290)], .018, 9)
b.box('black', .39, .46, 110, (.17, .10, .13), .016); b.cyl('white', .39, .52, 110, .022, .03, 'out', 10)                             # control boxes on top
b.box('cast', .36, .44, 142, (.12, .09, .12), .014); b.cyl('red', .36, .49, 142, .016, .03, 'out', 8)
b.cyl('black', .34, .455, 38, .052, .20, 'along', 16); b.cyl('brass', .34, .455, 38, .055, .02, 'along', 16)                          # filters, pumps, oil sump
b.cyl('iron', .33, .445, 205, .045, .18, 'along', 14); b.box('cast', .34, .44, 270, (.24, .11, .19), .02); b.cyl('red', .34, .50, 270, .022, .025, 'out', 10)
b.pipe('black', [(.42, .51, 112), (.58, .60, 106), (1.00, .54, 110), (1.36, .42, 110), (1.42, .385, 110)], .009)
b.pipe('blue', [(.44, .46, 40), (.52, .54, 34), (.535, .51, 30)], .010); b.pipe('copper', [(.42, .45, 205), (.52, .55, 208), (.535, .51, 210)], .010)
b.pipe('iron', [(.43, .48, 262), (.60, .575, 250), (1.00, .535, 250), (1.40, .39, 250)], .010)
for x, r0 in ((.52, .45), (1.44, .37)):                                                        # wing mounts, reaching up to the wing
    for a in (78, 102): b.pipe('iron', [(x, r0, a), (x, .665, 90)], .016, 8)
    b.box('iron', x, .665, 90, (.10, .05, .07), .010); b.cyl('brass', x, .665, 90, .014, .13, 'around', 10)
b.box('steel', .98, .683, 90, (.07, .024, 1.00), .006)

# ---- shown with the cowl: the round Meteor nacelle with its intake duct and long jet pipe
def cowl(square):
    """The round Meteor nacelle, or the same pod with a squarish intake."""
    w = Mesh(L)
    X = [-.97, -.80, -.50, -.10, .35, .80, 1.30, 1.80, 2.30, 2.80, 3.20, 3.42]
    R = [.415, .492, .575, .642, .675, .682, .668, .630, .565, .475, .385, .330]
    def curve(x):                                                     # smooth line through the stations
        n = len(X)-1; i = max(0, min(n-1, sum(x >= q for q in X)-1)); h = X[i+1]-X[i]; t = (x-X[i])/h
        m = [(R[min(k+1, n)]-R[max(k-1, 0)])/(X[min(k+1, n)]-X[max(k-1, 0)])*h for k in (i, i+1)]
        return (2*t**3-3*t*t+1)*R[i]+(t**3-2*t*t+t)*m[0]+(3*t*t-2*t**3)*R[i+1]+(t**3-t*t)*m[1]
    def sf(n, a):                                                 # superellipse: 1 on the axes, bulging at the corners, rounder below
        k, t = math.cos(math.radians(a)), math.sin(math.radians(a)); n = n if t > 0 else n+(min(n, 2.2)-n)*.6*t*t
        return (abs(k)**n+abs(t)**n)**(-1/n)
    def sq(x, x1=3.2): return 2+2.2*min(1, max(0, (x1-x)/(x1+.70)))**1.4 if square else 2                                      # squareness fades towards x1
    def ring(band, pts, v=(0, 1)):                                # lathe for the round look, squared off for the other
        if not square: return w.lathe(band, pts, 48, v=v)
        w.loft(band, lambda i, a: (pts[i][0], pts[i][1]*sf(sq(pts[i][0], .30), a)), range(len(pts)), v)
    def skin(x, a, d=0): return (x, curve(x)*sf(sq(x), a)+d) if square else (x, curve(x)*(1-.035*math.cos(math.radians(a))**2*max(0, math.sin(math.pi*(x+.97)/4.39)))+d)      # a little taller than wide
    def span(a, b, n): return [a+(b-a)*i/n for i in range(n+1)]
    ring('dark', [(-.90, .350), (-.97, .356), (-.992, .368), (-1.0, .385), (-.992, .402), (-.97, .415)])                            # black intake lip
    S = [(-.97, -.10, 9, 0), (-.10, .90, 7, .37), (.90, 1.95, 7, .12), (1.95, 3.42, 11, .6)]
    for i, (p, q, n, u) in enumerate(S):
        w.loft('paint', skin, span(p+(.006 if i else 0), q-(.006 if i < 3 else 0), n), uo=u)
        if i: w.loft('dark', lambda x, a: skin(x, a, 0 if abs(x-p) > .0055 else -.010), [p-.006, p-.005, p+.005, p+.006])                   # panel seams
    ring('alu', [(.44, .610), (.25, .600), (0, .535), (-.35, .440), (-.70, .368), (-.90, .350)], (1, 0))                          # intake duct
    w.lathe('dark', [(.44, .40), (.44, .612)], 48)
    NOSE = [(.190-.570*math.sin(math.radians(t)), .374*math.cos(math.radians(t))) for t in range(90, -1, -6)]                              # smooth cover over the accessories
    w.lathe('paint', NOSE, 48, v=(.80, .97)); w.lathe('dark', [(.190, .374), (.198, .366), (.198, .340)], 48)
    screen(w, .200, .372, .425, .606, 130, 11, .03, .006, 48)                                              # intake mesh carried out to the duct wall, so it shows round the cover
    w.lathe('dark', [(3.42, .330), (3.40, .322), (3.05, .400), (3.05, .24)], 48)                                                              # gap round the jet pipe
    w.lathe('heat', [(3.05, .262), (3.57, .258), (3.60, .254), (3.60, .244)], 40, v=(.35, .95)); w.lathe('heat', [(3.60, .244), (2.24, .246)], 40, v=(1, .5))
    for s in (0, 180):
        f = lambda a: a if s == 0 else 180-a
        for x in (-.45, .10, .60, 1.20, 1.70): w.box('iron', x, skin(x, f(-30))[1], f(-30), (.050, .010, .020), .003)                        # cowl catches
        for x, a in ((.62, 38), (1.45, -48)):                                                                                             # small cooling scoops
            r = skin(x, f(a))[1]; g = bmesh.new(); q = [g.verts.new(p) for p in ((-.040, -.01, .05), (.040, -.01, .05), (.030, .036, .042), (-.030, .036, .042), (0, -.020, -.12))]
            for k in ((0, 1, 2, 3), (1, 0, 4), (2, 1, 4), (3, 2, 4), (0, 3, 4)): g.faces.new([q[j] for j in k])
            bmesh.ops.recalc_face_normals(g, faces=g.faces); w.add(g, 'paint', w.frame(x, r, f(a)), .2); w.box('black', x-.052, r+.014, f(a), (.050, .024, .004), .001)
    for x, a in ((.30, 268), (1.05, 272), (1.55, 266)): w.cyl('iron', x, skin(x, a)[1], a, .018, .03, 'out', 10, bev=.004)                  # drains
    fair = bmesh.new()                                                # wing seat: a low leaf-shaped saddle, level on top
    out = [(-.62, 0), (-.56, .050), (-.38, .105), (-.10, .130), (.25, .118), (.58, .076), (.84, .034), (1.0, 0)]
    loop = out+[(x, -y) for x, y in out[-2:0:-1]]; XC = .78
    def base(x, y): r, n = curve(XC+x), sq(XC+x); return max(.1, r*max(0, 1-abs(y/r)**n)**(1/n))-.025
    rows = [[fair.verts.new((y*k, base(x*e, y*k) if n == 0 else h-max(0, x-.25)*.10-max(0, -.30-x)*.10, -x*e)) for x, y in loop] for n, (k, h, e) in enumerate(((1.35, 0, 1), (1.04, .698, .97), (.94, .712, .93)))]
    for P, Q in zip(rows, rows[1:]):
        for i in range(len(loop)): k = (i+1) % len(loop); fair.faces.new((P[i], P[k], Q[k], Q[i]))
    n = len(loop)
    for i in range(len(out)-1): fair.faces.new([rows[-1][j] for j in dict.fromkeys((i, i+1, (n-i-1) % n, (n-i) % n))])
    fairing = [w.frame(XC, 0, 90)@v.co for v in fair.verts]; bmesh.ops.recalc_face_normals(fair, faces=fair.faces)
    if sum(f.normal.y for f in fair.faces) < 0: bmesh.ops.reverse_faces(fair, faces=fair.faces)
    w.add(fair, 'paint', w.frame(XC, 0, 90), .1)
    return w, skin, fairing
w, skin, fairing = cowl(False); o, oskin, ofairing = cowl(True)

for m, n in ((c, 'Core'), (b, 'Bare'), (w, 'Cowl'), (o, 'AltCowl')): O = m.obj(n, mat, root); print(n, len(O.data.polygons), 'tris'); globals()[n] = O
# attachment surfaces, one set for each look
for i, p in enumerate(([(0, .30), (.085, .355), (.20, .366), (.47, .43)], [(.50, .475), (.57, .527), (.915, .537), (1.36, .395)], [(1.36, .395), (1.58, .385), (1.66, .262)], [(1.66, .262), (2.25, .268)])):
    hull(Bare, f'BareHull{i+1}', p, L)
hull(Bare, 'BareHull5', [w.frame(.98, .50, 90)@V((x, y, z)) for x in (-.04, .04) for y in (-.05, .195) for z in (-.50, .50)], L)
hull(Cowl, 'CowlHull1', [w.p(*skin(x, a), a) for x in (-.97, -.50, .35, 1.30, 2.30, 3.42) for a in range(0, 360, 18)], L)
hull(Cowl, 'CowlHull2', fairing, L); hull(Cowl, 'CowlHull3', [(3.40, .262), (3.60, .254)], L)
hull(AltCowl, 'AltHull1', [o.p(*oskin(x, a), a) for x in (-.97, -.50, .35, 1.30, 2.30, 3.42) for a in range(0, 360, 18)], L)
hull(AltCowl, 'AltHull2', ofairing, L); hull(AltCowl, 'AltHull3', [(3.40, .262), (3.60, .254)], L)
finish(root, L, sys.argv[1]+'/derwent5.mu')
