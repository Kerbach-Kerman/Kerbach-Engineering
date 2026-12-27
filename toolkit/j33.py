"""Allison J33-A-35 (General Electric I-40). Usage: python j33.py OUTDIR
Double-sided centrifugal compressor with fourteen straight-through cans. The real engine had no cowl: it sat inside the rear fuselage
of the Lockheed P-80. Cowl is that fuselage from the bulkhead behind the fuel tank to the tailpipe, without fins, measured off the P-80's
cross-section drawing. AltCowl (Alternative Cowling) is made up: a pod with a boxy front, side by side intakes and a nose cone."""
import sys
from jetkit import *
L = 2.72
root, mat = start('j33')
CANS = [90+360/14*i for i in range(14)]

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

def ribbed(m, band, x0, r0, x1, r1, v, n=60):
    """Insulation blanket: fine lengthways ridges."""
    m.loft(band, lambda x, a: (x, r0+(r1-r0)*(x-x0)/(x1-x0)+.005*(round(a*n/180) % 2)), [x0, x1], v, 0, 2*n)

# ---- always shown: accessory drive and front intake, jet pipe at the back
c = Mesh(L)
c.lathe('dark', [(.20, 0), (.20, .22), (.215, .265)], 40)
c.lathe('cast', [(.215, .265), (.21, .285), (.225, .30), (.30, .305), (.40, .345), (.455, .392)], 44)       # gearbox case
c.lathe('alu', [(.455, .392), (.450, .412), (.462, .420), (.485, .420)], 48, v=(0, .4)); c.bolts(.452, .406, 36, .007, 'white'); c.bolts(.211, .278, 26, .007, 'white')
for k in range(12): c.box('black', .335, .328, 30*k+15, (.016, .030, .20), .004)                  # webs on the case
screen(c, .485, .418, .820, .555, 130, 14, .06)                                                  # front intake
for k in range(14): c.pipe('white', [(.480, .424, CANS[k]), (.822, .562, CANS[k])], .008, 6)      # struts over the intake
c.lathe('alu', [(.820, .555), (.815, .575), (.828, .585), (.86, .585)], 52, v=(0, .4)); c.bolts(.817, .570, 42, .007, 'white')
c.cyl('steel', .10, 0, 0, .080, .20, 'along', 20); c.cyl('iron', .015, 0, 0, .050, .03, 'along', 14); c.lathe('alu', [(.125, .08), (.12, .092), (.14, .092), (.145, .08)], 20, v=(0, .3))      # starter
for r, a, w, h, sw in ((.200, 35, .056, .16, 'iron'), (.195, 88, .062, .13, 'black'), (.205, 140, .050, .17, 'brass'), (.200, 205, .058, .15, 'black'), (.200, 262, .066, .17, 'iron'), (.205, 322, .052, .13, 'red')):
    c.cyl(sw, .205-h/2, r, a, w, h, 'along', 16); c.cyl('white', .200-h, r, a, w*.45, .014, 'along', 8); c.cyl('iron', .19, r, a, w+.008, .012, 'along', 16)
c.pipe('copper', [(.09, .20, 50), (.04, .25, 62), (.09, .20, 74)], .008); c.pipe('copper', [(.10, .20, 222), (.04, .26, 234), (.08, .20, 246)], .008); c.pipe('blue', [(.12, .20, 338), (.05, .25, 2), (.10, .20, 22)], .009)
c.lathe('steel', [(1.93, .345), (1.945, .338)], 44, v=(.4, .5))
c.lathe('alu', [(1.945, .338), (1.945, .372), (1.965, .372), (1.965, .345)], 48, v=(0, .5)); c.bolts(1.943, .360, 36, .008, 'white')
for i, (p, q) in enumerate(((1.965, 2.19), (2.205, 2.43), (2.445, 2.665))):
    f = lambda x: .338-.036*(x-1.965)/.70
    ribbed(c, 'steel', p, f(p), q, f(q), (.05+.3*i, .32+.3*i)); c.lathe('alu', [(q, f(q)+.001), (q+.001, f(q)+.010), (q+.014, f(q)+.010), (q+.015, f(q))], 48, v=(0, .3))
c.lathe('heat', [(2.68, .302), (2.68, .322), (2.72, .322), (2.72, .290)], 48, v=(.8, .95)); c.bolts(2.678, .312, 32, .006)
c.lathe('heat', [(2.72, .290), (1.90, .305)], 44, v=(1, .3))
c.lathe('dark', [(1.90, .31), (1.90, .05)], 40); c.blades(1.96, .190, .303, 54, .050, -35)
c.lathe('heat', [(1.92, .195), (2.00, .190), (2.25, .125), (2.50, .025), (2.51, 0)], 28, v=(.3, .95))       # tail cone
for a in (45, 135, 225, 315): c.box('dark', 2.13, .23, a, (.018, .15, .11), .005)

# ---- shown without the cowl
b = Mesh(L)
b.lathe('dark', [(.86, .585), (.865, .605), (.955, .605), (.965, .57), (.985, .47)], 52)           # compressor case
b.lathe('alu', [(.905, .605), (.903, .622), (.922, .622), (.920, .605)], 52, v=(0, .3)); b.bolts(.903, .614, 44, .006, 'white')
screen(b, .985, .465, 1.36, .335, 100, 12, .04)                                                  # rear intake, seen between the elbows
b.lathe('cast', [(1.36, .335), (1.60, .300), (1.88, .300)], 40)                                 # centre casing
for i, a in enumerate(CANS):
    u = i*.21 % 1
    trunk(b, 'black', a, [(.90, .545, .098, .048), (.965, .555, .102, .062), (1.05, .540, .104, .078), (1.15, .528, .104, .092), (1.25, .525, .104, .100)])      # elbow from the compressor
    q = tilted(b, a, 1.03, .562, 1.42, .530)
    m = [(.055-.055*math.sin(math.radians(t)), .078*math.cos(math.radians(t))) for t in range(90, -1, -18)]
    b.lathe('dark', m+[(.075, .080), (.075, .088), (.095, .088), (.095, .082), (.20, .094), (.375, .102)], 20, uo=u, rep=.33, at=q)                          # burner housing, domed at the front
    b.cyl('iron', 1.030, .562, a, .022, .035, 'along', 10); b.cyl('brass', 1.008, .562, a, .012, .03, 'along', 8)                                                  # burner
    b.pipe('copper', [(1.000, .562, a), (.985, .60, a+3), (.975, .628, a+7)], .006, 6, 2)
    b.box('black', 1.17, .632, a, (.085, .040, .14), .012, uo=u); b.box('white', 1.17, .653, a, (.040, .003, .05), .001)                                      # cover plate with its label
    for dx in (-.055, .055):
        for t in (-3.1, 3.1): b.cyl('white', 1.17+dx, .653, a+t, .006, .008, 'out', 6, bev=.002)
    b.pipe('iron', [(1.33, .545, a+9), (1.33, .545, a+360/14-9)], .024, 8, 1)                                                                                  # flame tubes joining the cans
    q = tilted(b, a, 1.418, .530, 1.915, .372)
    b.lathe('alu', [(.004, .090), (.004, .108), (.024, .108), (.026, .102)], 22, v=(0, .4), uo=u, rep=.25, at=q)
    b.lathe('steel', [(.026, .102), (.16, .104), (.165, .108), (.178, .108), (.183, .103), (.33, .092), (.335, .096), (.348, .096), (.353, .090), (.475, .080)], 22, v=(.08, .92), uo=u, rep=.33, at=q)
for k in range(28): b.pipe('copper', [(.975, .628, 90+360/28*k), (.975, .628, 90+360/28*(k+1))], .008, 6, 1)      # fuel ring
b.lathe('dark', [(1.405, .43), (1.405, .636), (1.411, .640), (1.421, .640), (1.427, .636), (1.427, .43)], 56)       # fire wall ring round the cans
b.lathe('alu', [(1.404, .622), (1.403, .632), (1.405, .636)], 56, v=(0, .3)); b.bolts(1.404, .628, 56, .006, 'white')
b.lathe('steel', [(1.862, .30), (1.862, .470), (1.866, .476), (1.882, .476), (1.886, .468), (1.890, .435), (1.925, .368), (1.93, .345)], 52, v=(.1, .7)); b.bolts(1.860, .468, 42, .007, 'white')      # turbine case
for a in (0, 180):                                                                             # side trunnions
    b.box('cast', .905, .615, a, (.14, .06, .10), .012); b.cyl('steel', .905, .655, a, .045, .07, 'out', 18); b.cyl('iron', .905, .695, a, .024, .02, 'out', 10)
for s in (0, 180):                                                                             # braces from the gearbox to the trunnions
    f = lambda a: a if s == 0 else 180-a
    b.pipe('white', [(.905, .65, f(5)), (.42, .42, f(18))], .013, 7); b.pipe('white', [(.905, .65, f(-5)), (.42, .42, f(-18))], .013, 7)
b.pipe('white', [(.30, .33, 66), (.40, .53, 68), (.70, .665, 70), (1.00, .675, 70), (1.12, .655, 70)], .028, 10)          # wrapped cooling air pipes along the top
b.pipe('white', [(.28, .33, 118), (.40, .51, 116), (.70, .655, 116), (1.10, .665, 116), (1.40, .660, 116), (1.62, .555, 116)], .022, 9)
b.box('black', .33, .40, 95, (.19, .11, .16), .016); b.cyl('white', .33, .46, 95, .024, .03, 'out', 10); b.cyl('brass', .29, .46, 100, .012, .03, 'out', 8)       # control boxes
b.box('cast', .32, .39, 148, (.13, .10, .15), .014); b.cyl('red', .32, .445, 148, .018, .03, 'out', 8)
b.cyl('black', .26, .40, 40, .058, .24, 'along', 16); b.cyl('brass', .26, .40, 40, .061, .02, 'along', 16); b.cyl('white', .13, .40, 40, .026, .02, 'along', 10)       # filters and pumps
b.cyl('iron', .27, .39, 205, .052, .22, 'along', 14); b.cyl('steel', .24, .39, 335, .060, .20, 'along', 16); b.cyl('iron', .13, .39, 335, .025, .03, 'along', 10)
b.box('cast', .33, .39, 270, (.28, .13, .22), .02); b.cyl('red', .33, .46, 270, .024, .03, 'out', 10); b.cyl('black', .19, .37, 288, .048, .16, 'along', 14)
b.pipe('black', [(.14, .40, 40), (.07, .36, 48), (.09, .30, 62), (.19, .29, 70)], .014, 7); b.pipe('black', [(.16, .39, 205), (.08, .36, 215), (.10, .33, 235), (.22, .34, 254)], .014, 7)
b.pipe('black', [(.16, .39, 148), (.10, .36, 130), (.12, .35, 112), (.25, .37, 104)], .012, 7); b.pipe('iron', [(.12, .39, 335), (.07, .36, 318), (.10, .33, 300), (.22, .34, 285)], .013, 7)
b.pipe('blue', [(.36, .42, 40), (.60, .56, 36), (.90, .64, 34), (.975, .632, 32)], .011); b.pipe('copper', [(.38, .40, 205), (.60, .56, 208), (.90, .64, 210), (.975, .632, 212)], .011)
b.pipe('black', [(.42, .42, 262), (.62, .59, 250), (.98, .675, 250), (1.40, .672, 250), (1.86, .465, 250)], .012); b.pipe('iron', [(.41, .42, 150), (.62, .58, 152), (1.00, .665, 154), (1.40, .665, 154), (1.85, .465, 154)], .010)
XC = 1.05                                                                                       # wing mount
for x, r0 in ((.905, .61), (1.415, .63)):
    for a in (81, 99): b.pipe('iron', [(x, r0, a), (x, .722, 90)], .016, 8)
    b.box('iron', x, .722, 90, (.10, .05, .07), .010); b.cyl('brass', x, .722, 90, .014, .13, 'around', 10)
b.box('steel', 1.10, .741, 90, (.07, .022, .90), .006)

# ---- shown with the cowl: the P-80's rear fuselage
def curve(X, R, x):                                               # smooth line through the stations
    n = len(X)-1; i = max(0, min(n-1, sum(x >= q for q in X)-1)); h = X[i+1]-X[i]; t = (x-X[i])/h
    m = [(R[min(k+1, n)]-R[max(k-1, 0)])/(X[min(k+1, n)]-X[max(k-1, 0)])*h for k in (i, i+1)]
    return (2*t**3-3*t*t+1)*R[i]+(t**3-2*t*t+t)*m[0]+(3*t*t-2*t**3)*R[i+1]+(t**3-t*t)*m[1]
def oval(a, p, q, n=2.15): s, k = math.sin(math.radians(a)), math.cos(math.radians(a)); return (abs(k/p)**n+abs(s/q)**n)**(-1/n)
def span(a, b, n): return [a+(b-a)*i/n for i in range(n+1)]
def ease(t): t = max(0, min(1, t)); return t*t*(3-2*t)
t = Mesh(L)
BX, JX, RX, EX = -.11, 1.42, 1.95, 5.46                           # bulkhead, joint where the tail came off, red turbine line, end of the fuselage
QX = [BX, .60, JX, 2.20, 3.00, 3.80, 4.60, 5.20, EX]
QW, QT, QB = [.735, .740, .725, .665, .585, .500, .420, .365, .338], [.775, .775, .768, .718, .630, .540, .455, .385, .345], [.770, .770, .765, .710, .615, .525, .430, .362, .336]      # half width, up, down
def hull_skin(x, a, d=0): return x, oval(a, curve(QX, QW, x), curve(QX, QT if a % 360 < 180 else QB, x), 2.1)+d
def joint(a): return JX-.42*ease((-math.sin(math.radians(a))-.25)/.6)     # the tail section reaches further forward underneath
S = [(BX, JX, 10, 0), (JX, 2.75, 9, .37), (2.75, 4.10, 9, .12), (4.10, EX, 10, .6)]
for i, (p, q, n, u) in enumerate(S):
    edge = lambda x, a: joint(a) if x == JX else x
    t.loft('paint', lambda k, a: hull_skin((edge(p, a)+(.006 if i else .015))*(1-k)+(edge(q, a)-(.006 if i < 3 else 0))*k, a), span(0, 1, n), uo=u, seg=72)
    if i: t.loft('dark', lambda k, a: hull_skin(edge(p, a)+k, a, 0 if abs(k) > .0055 else -.010), [-.006, -.005, .005, .006], seg=72)       # panel seams
red = [t.sw('red', *z) for z in ((.3, .3), (.3, .7), (.7, .7), (.7, .3))]
for j in range(72):                                               # red line painted round the turbine
    a0, a1 = 5*j, 5*j+5; f = lambda x, a: t.p(*hull_skin(x, a, .0015), a); t.quad([f(RX, a0), f(RX+.032, a0), f(RX+.032, a1), f(RX, a1)], red)
face = [(.030, None), (.030, -.045), (0, -.040), (0, -.010), (.015, 0)]                                                                    # closed front bulkhead with a raised rim
t.loft('cast', lambda i, a: (BX+face[int(i)][0], hull_skin(BX, a, face[int(i)][1])[1] if i else .0005), range(5), seg=72)
for k in range(12): t.box('cast', BX+.022, .39, 30*k+15, (.028, .60, .018), .004)
t.lathe('alu', [(BX+.030, .20), (BX+.008, .20), (BX+.004, .19), (BX+.004, .13), (BX+.030, .12)][::-1], 40, v=(0, .5)); t.bolts(BX+.004, .16, 16, .009, 'white')
for k in range(48): t.bolts(BX, hull_skin(BX, 7.5*k)[1]-.025, 1, .007, 'white', 7.5*k, .006)
t.lathe('dark', [(EX, .335), (EX-.02, .322), (EX-.35, .335), (EX-.35, .28)], 48)                                                          # gap round the tailpipe
t.lathe('heat', [(EX-.35, .302), (EX+.05, .300), (EX+.07, .296), (EX+.07, .284)], 44, v=(.55, .95)); t.lathe('heat', [(EX+.07, .284), (2.71, .289)], 44, v=(1, .3))
def scoop(m, x, r, a):
    g = bmesh.new(); q = [g.verts.new(p) for p in ((-.040, -.01, .05), (.040, -.01, .05), (.030, .036, .042), (-.030, .036, .042), (0, -.020, -.12))]
    for k in ((0, 1, 2, 3), (1, 0, 4), (2, 1, 4), (3, 2, 4), (0, 3, 4)): g.faces.new([q[j] for j in k])
    bmesh.ops.recalc_face_normals(g, faces=g.faces); m.add(g, 'paint', m.frame(x, r, a), .2); m.box('black', x-.052, r+.014, a, (.050, .024, .004), .001)
for s in (0, 180):
    f = lambda a: a if s == 0 else 180-a
    for x, a in ((1.12, 32), (1.12, 24), (1.75, 40)): scoop(t, x, hull_skin(x, f(a))[1], f(a))                                             # cooling scoops either side of the joint
    for x in (.15, .50, .85, 1.20): t.box('iron', x, hull_skin(x, f(-40))[1], f(-40), (.050, .010, .020), .003)                            # catches of the engine doors
    for a in (75, 0, -62): t.box('iron', joint(a), hull_skin(joint(a), f(a))[1]-.004, f(a), (.045, .022, .075), .005)
    t.box('white', 1.74, hull_skin(1.74, f(-6))[1], f(-6), (.10, .008, .12), .003)                                                             # small hatch ahead of the red line
t.box('white', 3.45, hull_skin(3.45, 270)[1], 270, (.14, .012, .30), .005); t.box('dark', 3.45, hull_skin(3.45, 270)[1]+.006, 270, (.09, .006, .22), .002)      # compass sender cover under the tail
for x, a in ((.40, 268), (1.05, 272), (2.10, 266)): t.cyl('iron', x, hull_skin(x, a)[1], a, .018, .03, 'out', 10, bev=.004)               # drains

# ---- shown with the alternative cowling
w = Mesh(L)
FX, TX = -.42, 3.66                                               # intake lip, end of the tail
NX, NW, NH = [-1.36, -1.30, -1.18, -.98, -.72, FX, 0, .47], [.004, .080, .160, .240, .300, .340, .385, .418], [.004, .090, .190, .305, .410, .490, .480, .418]
NN = [2.1, 2.1, 2.15, 2.3, 2.6, 3.0, 2.6, 2.0]
def nose(x, a): return x, oval(a, curve(NX, NW, x), curve(NX, NH, x), curve(NX, NN, x))          # smooth cover over the accessories; its back half is the inner duct wall
PX, PW, PH = [FX, .10, .60, 1.10, 1.60, 2.10, 2.60, 3.10, 3.45, TX], [.70, .725, .730, .725, .705, .660, .575, .465, .390, .350], [.47, .590, .690, .735, .728, .680, .590, .475, .395, .350]
PN = [8, 6.5, 4.6, 3.4, 2.7, 2.35, 2.2, 2.1, 2, 2]                    # boxy at the front, round at the tail
def mouth(a): return max(nose(FX, a)[1]+.010, oval(a, .70, .43, 9))         # box across the nose cone: its two ends are the intakes
def cheek(a): return max(0, mouth(a)-nose(FX, a)[1]-.05)              # how wide the intake is open at this angle
def skin(x, a, d=0):
    k = ease((x-FX)/1.05); return x, mouth(a)*(1-k)+oval(a, curve(PX, PW, x), curve(PX, PH, x), curve(PX, PN, x))*k+d
SEG = 180
w.loft('paint', nose, [-1.36, -1.345, -1.325, -1.30, -1.25, -1.18, -1.08, -.98, -.85, -.72, -.57, FX], v=(.80, .97), seg=SEG); w.loft('alu', nose, span(FX, .47, 6), v=(0, 1), seg=60)
lip = [(FX+.05, 0), (FX+.012, -.003), (FX-.004, -.012), (FX, -.024), (FX+.05, -.032)]
w.loft('dark', lambda i, a: (lip[int(i)][0], skin(FX+.05 if i in (0, 4) else FX, a, lip[int(i)][1])[1]), range(4, -1, -1), seg=SEG)                  # intake lips
S = [(FX+.05, .30, 9, 0), (.30, 1.42, 8, .37), (1.42, 2.50, 8, .12), (2.50, TX, 9, .6)]              # the seam at 1.42 is where the P-80's tail came off
for i, (p, q, n, u) in enumerate(S):
    w.loft('paint', skin, span(p+(.006 if i else 0), q-(.006 if i < 3 else 0), n), uo=u, seg=SEG if i < 2 else 60)
    if i: w.loft('dark', lambda x, a: skin(x, a, 0 if abs(x-p) > .0055 else -.010), [p-.006, p-.005, p+.005, p+.006], seg=60)                       # panel seams
def duct(x, a): k = ease((x-FX-.05)/.75); return x, min(skin(FX+.05, a, -.032)[1]*(1-k)+.628*k, skin(x, a, -.022)[1])       # always under the skin
w.loft('alu', duct, span(.68, FX+.05, 10), v=(1, 0), seg=SEG)
screen(w, .470, .416, .660, .630, 130, 9, .03, .006, 60)                                          # intake mesh carried out to the duct wall
def grille(x, wire=.0055, rings=9, step=2):
    """Wire mesh across both cheek intakes, just inside the lips, where it can be seen."""
    uv = [w.sw('white', *z) for z in ((.3, .3), (.3, .7), (.7, .7), (.7, .3))]; P = lambda a, t, d=0, e=0: w.p(x, nose(x, a)[1]*(1-t)+duct(x, a)[1]*t+d, a+e)
    for a in range(0, 360, step):
        if min(cheek(a), cheek(a+step)) <= 0: continue
        e = math.degrees(wire/2/.5); w.quad([P(a, 0, 0, -e), P(a, 1, 0, -e), P(a, 1, 0, e), P(a, 0, 0, e)], uv)
        for k in range(1, rings+1): t = k/(rings+1); w.quad([P(a, t, -wire/2), P(a, t, wire/2), P(a+step, t, wire/2), P(a+step, t, -wire/2)], uv)
grille(FX+.16)
w.lathe('dark', [(TX, .350), (TX-.02, .342), (TX-.35, .400), (TX-.35, .28)], 48)                                                              # gap round the jet pipe
w.lathe('heat', [(TX-.35, .306), (TX+.12, .300), (TX+.15, .296), (TX+.15, .284)], 44, v=(.35, .95)); w.lathe('heat', [(TX+.15, .284), (2.71, .289)], 44, v=(1, .5))
for s in (0, 180):
    f = lambda a: a if s == 0 else 180-a
    for x in (.45, .85, 1.25, 1.70, 2.20): w.box('iron', x, skin(x, f(-38))[1], f(-38), (.050, .010, .020), .003)                                # cowl catches
    scoop(w, 1.75, skin(1.75, f(35))[1], f(35))                                                                                   # small cooling scoops
for x, a in ((.70, 268), (1.25, 272), (1.95, 266)): w.cyl('iron', x, skin(x, a)[1], a, .018, .03, 'out', 10, bev=.004)                          # drains
fair = bmesh.new()                                                # wing seat: a low leaf-shaped saddle, level on top
out = [(-.62, 0), (-.56, .050), (-.38, .105), (-.10, .130), (.25, .118), (.58, .076), (.84, .034), (1.0, 0)]
loop = out+[(x, -y) for x, y in out[-2:0:-1]]
def base(x, y):
    r = skin(XC+x, 90)[1]; r = skin(XC+x, 90-math.degrees(math.asin(min(1, y/r))))[1]; return math.sqrt(max(.01, r*r-y*y))-.025
rows = [[fair.verts.new((y*k, base(x*e, y*k) if n == 0 else h-max(0, x-.25)*.10-max(0, -.30-x)*.16, -x*e)) for x, y in loop] for n, (k, h, e) in enumerate(((1.35, 0, 1), (1.04, .744, .97), (.94, .756, .93)))]
for P, Q in zip(rows, rows[1:]):
    for i in range(len(loop)): k = (i+1) % len(loop); fair.faces.new((P[i], P[k], Q[k], Q[i]))
n = len(loop)
for i in range(len(out)-1): fair.faces.new([rows[-1][j] for j in dict.fromkeys((i, i+1, (n-i-1) % n, (n-i) % n))])
fairing = [w.frame(XC, 0, 90)@v.co for v in fair.verts]; bmesh.ops.recalc_face_normals(fair, faces=fair.faces)
if sum(f.normal.y for f in fair.faces) < 0: bmesh.ops.reverse_faces(fair, faces=fair.faces)
w.add(fair, 'paint', w.frame(XC, 0, 90), .1)

for m, n in ((c, 'Core'), (b, 'Bare'), (t, 'Cowl'), (w, 'AltCowl')): O = m.obj(n, mat, root); print(n, len(O.data.polygons), 'tris'); globals()[n] = O
# attachment surfaces, one set for each look
for i, p in enumerate(([(0, .25), (.12, .43), (.40, .45), (.82, .575)], [(.82, .585), (.90, .622), (1.42, .640)], [(1.42, .640), (1.88, .476)], [(1.88, .476), (1.965, .372), (2.72, .322)])):
    hull(Bare, f'BareHull{i+1}', p, L)
hull(Bare, 'BareHull5', [w.frame(1.10, .60, 90)@V((x, y, z)) for x in (-.04, .04) for y in (-.05, .152) for z in (-.45, .45)], L)
for i, st in enumerate(((BX, .60, JX, 2.20), (2.20, 3.40, 4.60, EX))): hull(Cowl, f'CowlHull{i+1}', [t.p(*hull_skin(x, a), a) for x in st for a in range(0, 360, 18)], L)
hull(Cowl, 'CowlHull3', [(EX-.02, .305), (EX+.07, .296)], L)
hull(AltCowl, 'AltHull1', [w.p(*skin(x, a), a) for x in (FX, .20, 1.10, 1.70, 2.60, TX) for a in range(0, 360, 18)], L)
hull(AltCowl, 'AltHull2', fairing, L); hull(AltCowl, 'AltHull3', [(TX-.02, .305), (TX+.15, .296)], L)
hull(AltCowl, 'AltHull4', [w.p(*nose(x, a), a) for x in (-1.36, -1.18, -.72, FX) for a in range(0, 360, 20)], L)
finish(root, L, sys.argv[1]+'/j33.mu')
