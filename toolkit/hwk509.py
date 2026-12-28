"""Walter HWK 109-509A (Me 163B rocket). Usage: python hwk509.py OUTDIR
Sizes: 2.578 long, 0.927 wide, 0.686 tall, 0.203 nozzle (Smithsonian); the rest is scaled from photos."""
import sys
from jetkit import *
L = 2.578
root, mat = start('hwk509')

class K(Mesh):
    """Adds square coordinates for the pump frame: (x behind the front, sideways, up)."""
    flat = False
    def p(s, x, r, a): return V((r, a, s.L/2-x)) if s.flat else Mesh.p(s, x, r, a)
    def frame(s, x, r, a, spin=0): return M.Translation(V((r, a, s.L/2-x)))@M.Rotation(math.radians(spin), 4, 'Y') if s.flat else Mesh.frame(s, x, r, a, spin)
    def sq(s, f, *a, **k):
        s.flat = True; getattr(s, f)(*a, **k); s.flat = False

# ---- always shown: rear of the thrust chamber and the nozzle
c = K(L)
c.lathe('heat', [(2.28, .100), (2.45, .100)], v=(.1, .6))
c.lathe('cast', [(2.45, .098), (2.45, .113), (2.485, .113), (2.485, .100)], 40, v=(0, .5))
c.lathe('heat', [(2.485, .1005), (2.578, .1015)], v=(.6, .9)); c.lathe('heat', [(2.578, .1015), (2.576, .094), (2.50, .092)], v=(1, .7))
c.lathe('heat', [(2.50, .092), (2.50, .083), (2.42, .064), (2.34, .045)], v=(.9, .3)); c.lathe('dark', [(2.34, .045), (2.31, .052), (2.24, .085), (2.24, 0)], v=(0, 1))
for k in range(12): c.box('cast', 2.467, .114, 30*k, (.022, .016, .046), .004)
for k in range(18): c.box('black', 2.535, .1012, 20*k+10, (.010, .003, .038), .001)          # cooling slots round the skirt

# ---- shown without the cowl
b = K(L)
# thrust tube, injector housing, chamber
b.lathe('steel', [(.68, .080), (.70, .080), (.705, .056), (1.51, .056)], 24, v=(0, .8)); b.lathe('cast', [(.695, .056), (.695, .083), (.72, .083), (.72, .056)], 24, v=(0, .5))
b.lathe('cast', [(1.51, .055), (1.51, .082), (1.55, .082), (1.55, .064)], 24, v=(0, .5))
b.lathe('steel', [(1.55, .064), (1.82, .122), (2.06, .125)], uo=.3)
b.lathe('cast', [(2.06, .12), (2.06, .140), (2.095, .140), (2.095, .128)], 36, v=(0, .5))
b.lathe('steel', [(2.095, .128), (2.115, .136), (2.20, .136), (2.235, .127), (2.265, .106), (2.285, .101)], uo=.6)
for x, r, n in ((.695, .071, 12), (1.51, .071, 12), (2.06, .132, 24)): b.bolts(x, r, n, .006, h=.008)
for k in range(12): b.box('steel', 1.62, .080, 30*k+15, (.006, .012, .10), .002)
for x in (.95, 1.25): b.cyl('iron', x, 0, 0, .0605, .022, 'along', 24, bev=.003)
for a in (8, 172, 270):                                            # inspection windows with the injector lines inside
    b.box('cast', 1.94, .124, a, (.082, .010, .125), .004); b.box('black', 1.94, .126, a, (.056, .010, .098), .004); b.pipe('brass', [(1.905, .131, a-6), (1.94, .134, a+4), (1.975, .131, a-4)], .004, 6)
# the two main feed lines and the cooling return along the top of the tube
S = b.sq
for s, sw in ((1, 'iron'), (-1, 'white')):
    b.pipe(sw, [(.40, .30, 90-s*28), (.55, .27, 90-s*30), (.80, .100, 90-s*30), (1.50, .100, 90-s*30), (1.80, .152, 90-s*24), (2.00, .160, 90-s*24), (2.10, .180, 90-s*20), (2.17, .150, 90-s*20), (2.17, .125, 90-s*20)], .017, 8)
    b.cyl('brass', 2.02, .162, 90-s*24, .024, .035, 'along', 10)
b.pipe('iron', [(.50, .24, 20), (.80, .088, 28), (1.50, .090, 28), (1.82, .147, 28), (2.13, .160, 28), (2.33, .128, 34), (2.35, .095, 34)], .012, 7)
b.pipe('white', [(2.43, .10, 262), (2.34, .135, 262), (1.90, .155, 262), (1.70, .13, 262), (1.45, .085, 262), (.80, .085, 262), (.68, .12, 262)], .010, 7)
for x in (.98, 1.28): b.box('iron', x, .085, 90, (.125, .070, .018), .004)
b.box('iron', .86, .10, 90, (.012, .10, .05), .004); b.cyl('iron', .86, .165, 90, .026, .014, 'around', 12)          # lifting eye
# pump frame: painted side plates in a dark angle frame
S('box', 'paint', .235, .235, -.05, (.012, .37, .42), .004); S('box', 'paint', .235, -.235, -.05, (.012, .37, .42), .004, uo=.3)
S('box', 'paint', .012, 0, -.05, (.44, .37, .012), .004, uo=.5); S('box', 'cast', .458, 0, -.05, (.46, .39, .014), .004)
for sx in (1, -1):
    for y in (.142, -.242):
        S('box', 'cast', .235, sx*.232, y, (.030, .026, .47), .005)
        for x in (.05, .14, .235, .33, .42): S('cyl', 'iron', x, sx*.249, y, .007, .010, 'around', 6, bev=.002)
    for x in (.012, .458): S('box', 'cast', x, sx*.232, -.05, (.032, .40, .026), .005)
    # data plate, inspection plugs
    S('box', 'brass', .30, sx*.242, .06, (.004, .035, .07), .001)
    for x, y in ((.13, -.02), (.21, -.02), (.33, -.05)): S('cyl', 'iron', x, sx*.243, y, .018, .012, 'around', 8, bev=.003)
for y in (.142, -.242): S('box', 'cast', .012, 0, y, (.46, .026, .028), .005)
for x in (.10, .235, .37): S('box', 'cast', x, 0, .142, (.45, .018, .03), .004); S('box', 'cast', x, 0, -.242, (.45, .018, .03), .004)
# tapered thrust cone with four arms, carrying the side mounts
def taper(x0, c0, s0, x1, c1, s1, band='cast'):
    g = bmesh.new(); q = [[g.verts.new((cx+i*w/2, cy+j*h/2, L/2-x)) for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))] for x, (cx, cy), (w, h) in ((x0, c0, s0), (x1, c1, s1))]
    g.faces.new(q[0]); g.faces.new(q[1]); [g.faces.new((q[0][i], q[0][(i+1) % 4], q[1][(i+1) % 4], q[1][i])) for i in range(4)]
    bmesh.ops.recalc_face_normals(g, faces=g.faces); b.add(g, band, M())
b.lathe('cast', [(.46, .150), (.60, .085), (.69, .078)], 24, v=(0, .9))
for sx in (1, -1):
    taper(.47, (sx*.20, .10), (.05, .05), .69, (sx*.055, .03), (.03, .04)); taper(.47, (sx*.20, -.21), (.05, .05), .69, (sx*.055, -.03), (.03, .04))
    taper(.47, (sx*.17, -.05), (.12, .16), .60, (sx*.13, -.03), (.10, .07)); g = bmesh.new()
    q = [g.verts.new((sx*x, y, L/2-z)) for x, y, z in ((.20, .02, .47), (.20, -.11, .47), (.20, -.11, .53), (.20, .02, .53), (.445, -.02, .50), (.445, -.06, .50), (.445, -.06, .535), (.445, -.02, .535))]
    for f in ((0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)): g.faces.new([q[i] for i in f])
    bmesh.ops.recalc_face_normals(g, faces=g.faces); b.add(g, 'cast', M())
    S('cyl', 'iron', .517, sx*.442, -.04, .026, .075, 'out', 12); S('cyl', 'brass', .517, sx*.442, -.04, .012, .095, 'out', 8, bev=.003)
# steam generator pot at the rear left, on a small shelf
S('box', 'cast', .53, -.13, .118, (.15, .016, .16), .004); S('cyl', 'cast', .53, -.13, .205, .068, .165, 'out', 20); S('cyl', 'iron', .53, -.13, .292, .082, .018, 'out', 20, bev=.004)
S('cyl', 'cast', .53, -.13, .308, .056, .02, 'out', 18); S('cyl', 'iron', .53, -.13, .322, .016, .03, 'out', 8)
for k in range(8): S('cyl', 'iron', .53+.073*math.sin(k*math.pi/4), -.13+.073*math.cos(k*math.pi/4), .303, .006, .012, 'out', 6, bev=.002)
S('pipe', 'white', [(.53, -.13, .33), (.53, -.13, .349), (.43, -.10, .349), (.36, -.08, .33), (.36, -.08, .20)], .009)
# control box, valves and pipework on top (light alloy castings)
S('cyl', 'alu', .21, 0, .215, .066, .20, 'along', 20); S('cyl', 'alu', .325, 0, .215, .078, .035, 'along', 20); S('cyl', 'alu', .10, 0, .215, .076, .03, 'along', 20)
S('box', 'alu', .10, .10, .27, (.09, .07, .12), .012); S('cyl', 'alu', .10, .10, .32, .024, .045, 'out', 10); S('cyl', 'brass', .10, .10, .345, .012, .02, 'out', 8)
S('cyl', 'alu', .17, .165, .205, .040, .11, 'out', 14); S('cyl', 'iron', .17, .165, .265, .028, .02, 'out', 8); S('cyl', 'alu', .09, -.13, .22, .046, .13, 'around', 14)
S('box', 'alu', .24, -.15, .20, (.10, .09, .14), .014); S('cyl', 'red', .24, -.15, .255, .016, .03, 'out', 10); S('cyl', 'alu', .38, .13, .195, .034, .10, 'along', 12)
S('pipe', 'white', [(.17, .165, .22), (.27, .20, .25), (.40, .16, .26), (.42, .13, .24)], .013); S('pipe', 'white', [(.10, .05, .29), (.18, .03, .335), (.30, .05, .335), (.36, .10, .28), (.38, .13, .20)], .012)
S('pipe', 'white', [(.09, -.17, .22), (.03, -.20, .20), (.03, -.20, .10), (.03, -.262, .02), (.06, -.262, -.15), (.12, -.262, -.22)], .010)
S('pipe', 'copper', [(.24, -.18, .23), (.33, -.21, .20), (.40, -.21, .17), (.46, -.18, .20)], .007)
S('pipe', 'white', [(.10, .13, .27), (.05, .25, .24), (.05, .262, .05), (.05, .262, -.12), (.22, .262, -.13), (.26, .262, -.19)], .009)
S('cyl', 'alu', .07, .252, .10, .034, .03, 'around', 12); S('cyl', 'iron', .07, .275, .10, .014, .02, 'around', 8)                       # throttle linkage
S('cyl', 'alu', .42, .252, .11, .024, .02, 'around', 12); S('pipe', 'white', [(.07, .272, .10), (.245, .272, .105), (.42, .272, .11)], .007)
# pumps hanging below, inlets forward and sideways; steam exhaust
for sx, x in ((1, .27), (-1, .16)):
    S('cyl', 'alu', x, sx*.20, -.24, .070, .10, 'around', 18); S('cyl', 'alu', x, sx*.265, -.24, .055, .06, 'around', 16, bev=.02); S('cyl', 'iron', x, sx*.155, -.24, .078, .02, 'around', 18)
    S('cyl', 'alu', x-.09, sx*.22, -.25, .034, .10, 'along', 12); S('cyl', 'iron', x-.14, sx*.22, -.25, .043, .016, 'along', 12)
S('cyl', 'cast', .23, 0, -.26, .062, .22, 'around', 18); S('cyl', 'steel', .34, 0, -.27, .034, .14, 'along', 12)
S('pipe', 'iron', [(.38, 0, -.27), (.48, 0, -.27), (.58, 0, -.29), (.62, 0, -.325)], .026, 10)

# ---- shown with the cowl: the Me 163B tail, from its section drawing
w = K(L)
X = [0, .30, .62, 1.0, 1.3, 1.6, 1.9, 2.2, 2.50]                    # stations, then radius at the top, sides and bottom
T = [.689, .640, .590, .520, .445, .365, .285, .205, .136]           # the spine that runs from the canopy to the fin; its front is the me163 cockpit's rear section (jet_shapes.py): change both together
D = [.57, .550, .500, .425, .366, .308, .250, .191, .136]
B = [.57, .570, .550, .505, .455, .390, .310, .218, .136]
def curve(Y, x, X=X):
    i = max(0, min(len(X)-2, sum(x >= q for q in X)-1)); h = X[i+1]-X[i]; t = (x-X[i])/h
    m = [(Y[min(k+1, len(X)-1)]-Y[max(k-1, 0)])/(X[min(k+1, len(X)-1)]-X[max(k-1, 0)])*h for k in (i, i+1)]
    return (2*t**3-3*t*t+1)*Y[i]+(t**3-2*t*t+t)*m[0]+(3*t*t-2*t**3)*Y[i+1]+(t**3-t*t)*m[1]
def skin(x, a, d=0):
    k = math.sin(math.radians(a))
    if k > 0: return x, 1/math.sqrt((1-k*k)/curve(D, x)**2+k*k/curve(T, x)**2)+d
    return x, curve(D, x)+(curve(B, x)-curve(D, x))*k*k+d
def span(a, b, n): return [a+(b-a)*i/n for i in range(n+1)]
def seam(x, h=.007):
    w.loft('dark', lambda y, a: skin(x-h if y < x else x+h, a, 0 if abs(y-x) > h*.99 else -.010), [x-h, x-h*.98, x+h*.98, x+h])
cuts = [0, .62, 1.30, 1.95, 2.50]
for i, (p, q) in enumerate(zip(cuts, cuts[1:])): w.loft('paint', skin, span(p+(.007 if i else 0), q-(.007 if i < 3 else 0), 6), uo=.27*i)
for x in cuts[1:-1]: seam(x)
w.lathe('cast', [(0, 0), (0, .50)], 48, v=(0, .9)); w.loft('steel', lambda k, a: (0, skin(0, a)[1] if k else .50), [0, 1], v=(0, .3)); w.bolts(.002, .535, 32, .010)
w.lathe('steel', [(2.50, .136), (2.515, .130), (2.515, .118)], 40, v=(0, .3)); w.lathe('dark', [(2.515, .118), (2.44, .116)], 40, v=(0, .6)); w.lathe('dark', [(2.44, .116), (2.44, .095)], 40)
# keel that runs on from the landing skid's housing (the cockpit's 'keel' bit) to the tail wheel
KS = [(0, .700, .150), (.44, .655, .125), (.90, .605, .100), (1.35, .578, .080), (1.78, .605, .078), (2.03, .680, .076), (2.18, .735, .070), (2.34, .795, .058), (2.45, .800, .040), (2.505, .70, .022), (2.52, .50, .008)]
kb = bmesh.new(); rings = []
for x, d, h in KS:
    top = .10; ys = [top, .5*(top+d), d-.6*h-.03, d-.25*h-.008, d]; hw = [h, h, h*.92, h*.55, 0]
    rings.append([kb.verts.new((sx*q, -y, L/2-x)) for sx, seq in ((1, range(5)), (-1, range(3, -1, -1))) for y, q in [(ys[i], hw[i]) for i in seq]])
for P, Q in zip(rings, rings[1:]):
    for i in range(8): kb.faces.new((P[i], P[i+1], Q[i+1], Q[i]))
kb.faces.new(rings[0]); kb.faces.new(rings[-1]); bmesh.ops.recalc_face_normals(kb, faces=kb.faces)
keel = [v.co.copy() for v in kb.verts]; kl = K(L); kl.add(kb, 'paint', M(), .6)      # own object, so that a look can leave it off
# hatches, fasteners, steam outlet and dump pipe
for a in (0, 180):
    for x0, x1, a0, a1 in ((.12, .50, -16, 16), (1.42, 1.82, -14, 14)):
        n = 6
        for e in (a0, a1): w.pipe('black', [(x, skin(x, a+e)[1]+.0005, a+e) for x in span(x0, x1, n)], .0035, 5, 1)
        for x in (x0, x1): w.pipe('black', [(x, skin(x, a+e)[1]+.0005, a+e) for e in span(a0, a1, n)], .0035, 5, 1)
        for x in (x0+.025, (x0+x1)/2, x1-.025):
            for e in (a0+3, a1-3): w.cyl('iron', x, skin(x, a+e)[1], a+e, .009, .006, 'out', 8, bev=.002)
w.pipe('iron', [(.72, .44, 270), (.76, .55, 270), (.86, .575, 270)], .030, 10); w.cyl('black', .862, .575, 270, .024, .006, 'along', 10)
w.pipe('white', [(1.98, .20, 236), (2.05, .29, 236), (2.42, .24, 236)], .011, 7)
w.cyl('red', .56, skin(.56, 62)[1], 62, .030, .010, 'out', 14); w.cyl('brass', .56, skin(.56, 118)[1], 118, .030, .010, 'out', 14)

# ---- shown as the Bachem Natter's tail (three-view drawing, 91 pixels a metre): deep and slab-sided, cut off blunt round the nozzle
t = K(L); NE = 2.56                                                 # rear edge; the front is round so that it stacks, the real one is an oval
NX = [0, .28, .54, .95, 1.4, 1.85, 2.25, NE]
NT = [.57, .567, .555, .515, .462, .400, .342, .298]
NS = [.57, .505, .465, .450, .418, .362, .305, .255]
NB = [.57, .592, .598, .575, .515, .432, .352, .292]
def nat(x, a, d=0):
    si, co = math.sin(math.radians(a)), math.cos(math.radians(a)); e = 2+.45*math.sin(math.pi*min(1, max(0, x/NE)))     # flatter sides in the middle
    return x, (abs(co/curve(NS, x, NX))**e+abs(si/curve(NT if si > 0 else NB, x, NX))**e)**(-1/e)+d
def nseam(x, h=.006):
    t.loft('dark', lambda y, a: nat(x-h if y < x else x+h, a, 0 if abs(y-x) > h*.99 else -.010), [x-h, x-h*.98, x+h*.98, x+h])
NC = [0, .54, 1.62, NE]
for i, (p, q) in enumerate(zip(NC, NC[1:])): t.loft('paint', nat, span(p+(.006 if i else 0), q-(.006 if i < 2 else 0), (4, 8, 7)[i]), uo=.31*i+.12)
for x in NC[1:-1]: nseam(x)
t.lathe('cast', [(0, 0), (0, .50)], 48, v=(0, .9)); t.lathe('steel', [(0, .50), (0, .57)], 48, v=(0, .3)); t.bolts(.002, .535, 32, .010)
wall = {0: (NE, 0), 1: (NE, -.022), 2: (2.47, -.030), 3: (2.30, -.040)}  # blunt rim, then the open well with the nozzle in it
t.loft('steel', lambda k, a: (wall[k][0], nat(wall[k][0], a, wall[k][1])[1]), [0, 1], v=(0, .3)); t.loft('dark', lambda k, a: (wall[k][0], nat(wall[k][0], a, wall[k][1])[1]), [1, 2, 3])
t.loft('dark', lambda k, a: (2.30, nat(2.30, a, -.040)[1] if k == 0 else .098), [0, 1])
for k in range(4): t.box('cast', 2.40, .165, 45+90*k, (.020, .13, .05), .004)                 # stays that hold the chamber
for a in (22, 58, 90, 122, 158, 202, 238, 270, 302, 338):         # couplings where the tail came off for the parachute
    t.box('iron', .60, nat(.60, a)[1], a, (.046, .018, .075), .005); t.cyl('brass', .60, nat(.60, a)[1]+.010, a, .010, .010, 'out', 8, bev=.002)
for a in (-13, 13, 167, 193):                                      # fittings for the take-off boosters
    for x in (1.18, 2.02): t.box('cast', x, nat(x, a)[1], a, (.06, .030, .10), .008); t.cyl('iron', x, nat(x, a)[1]+.014, a, .014, .045, 'along', 8, bev=.003)
for a in (0, 180):
    x0, x1, h = .74, 1.04, 13
    for e in (-h, h): t.pipe('black', [(x, nat(x, a+e)[1]+.0005, a+e) for x in span(x0, x1, 5)], .0035, 5, 1)
    for x in (x0, x1): t.pipe('black', [(x, nat(x, a+e)[1]+.0005, a+e) for e in span(-h, h, 6)], .0035, 5, 1)
    for x in (x0+.025, x1-.025):
        for e in (3-h, h-3): t.cyl('iron', x, nat(x, a+e)[1], a+e, .009, .006, 'out', 8, bev=.002)
t.cyl('red', .36, nat(.36, 62)[1], 62, .030, .010, 'out', 14); t.cyl('brass', .36, nat(.36, 118)[1], 118, .030, .010, 'out', 14)

O = {}
for m, n in ((c, 'Core'), (b, 'Bare'), (w, 'Cowl'), (kl, 'Keel'), (t, 'AltCowl')): O[n] = m.obj(n, mat, root); print(n, len(O[n].data.polygons), 'tris')
hull(O['Core'], 'CoreHull1', [(2.28, .100), (2.45, .113), (2.485, .113), (2.578, .1015)], L)
box = lambda x0, x1, wx, y0, y1: [V((i*wx, y, L/2-x)) for i in (-1, 1) for y in (y0, y1) for x in (x0, x1)]
hull(O['Bare'], 'BareHull1', box(.0, .47, .242, -.255, .155), L)
hull(O['Bare'], 'BareHull2', box(.04, .40, .15, .155, .30), L)
hull(O['Bare'], 'BareHull3', box(.47, .54, .445, -.09, .02), L)
hull(O['Bare'], 'BareHull4', [(.47, .15), (.60, .085), (.72, .083), (1.51, .060)], L)
hull(O['Bare'], 'BareHull5', [(1.51, .082), (1.82, .124), (2.06, .138), (2.20, .136), (2.28, .104)], L)
for i, xs in enumerate(((0, .3, .62, 1.0), (1.0, 1.3, 1.6, 1.9), (1.9, 2.2, 2.50))):
    hull(O['Cowl'], f'CowlHull{i+1}', [w.p(*skin(x, a), a) for x in xs for a in range(0, 360, 18)], L)
hull(O['Keel'], 'CowlHull4', keel, L)
for i, xs in enumerate(((0, .28, .54, .95), (.95, 1.4, 1.85), (1.85, 2.25, NE))):
    hull(O['AltCowl'], f'AltHull{i+1}', [t.p(*nat(x, a), a) for x in xs for a in range(0, 360, 18)], L)
finish(root, L, sys.argv[1]+'/hwk509.mu')
