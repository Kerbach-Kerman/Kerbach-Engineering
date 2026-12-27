"""Ishikawajima Ne-20. Usage: python ne20.py OUTDIR"""
import sys
from jetkit import *
L = 2.70
root, mat = start('ne20')

def arc(m, band, x0, x1, r0, r1, a0, a1, n=8, uo=0., c=.02):
    """Curved tank or panel hugging the engine, with softened front and rear edges."""
    prof = [(x0, r0), (x0, r1-c), (x0+c, r1), (x1-c, r1), (x1, r1-c), (x1, r0)]; d = [0]
    for p, q in zip(prof, prof[1:]): d.append(d[-1]+math.dist(p, q))
    A = [a0+(a1-a0)*i/n for i in range(n+1)]; w = math.radians(a1-a0)*r1*PX_M/SIZE
    for i in range(5):
        for j in range(n):
            q = [(i, j), (i+1, j), (i+1, j+1), (i, j+1)]
            m.quad([m.p(*prof[k], A[l]) for k, l in q], [(uo+w*l/n, m.bv(band, .85*d[k]/d[-1])) for k, l in q])
    for a, o in ((a0, 1), (a1, -1)):
        m.quad([m.p(x, r, a) for x, r in prof][::-o], [(uo+x*PX_M/SIZE, m.bv(band, (r-r0)*2)) for x, r in prof][::-o])

# ---- always shown: double-ring intake, starter, compressor face, jet pipe, exhaust cone
c = Mesh(L)
c.lathe('alu', [(.62, .235), (.40, .232), (.20, .226), (.06, .214), (.018, .216)], v=(.2, 1))
c.lathe('alu', [(.018, .216), (0, .226), (.006, .242), (.03, .258)], v=(0, .3))
c.lathe('paint', [(.03, .258), (.09, .283), (.18, .301), (.28, .309), (.36, .310)])
c.lathe('alu', [(.22, .083), (.09, .083), (.066, .092), (.060, .104), (.070, .118), (.11, .130), (.24, .138), (.62, .138)], 24)
c.lathe('dark', [(.22, 0), (.22, .083)], 24); c.cyl('steel', .19, 0, 0, .045, .07); c.cyl('orange', .15, 0, 0, .018, .03)
c.lathe('dark', [(.60, .13), (.60, .24)]); c.blades(.55, .136, .232, 24, .055)
for a in (45, 135, 225, 315): c.box('steel', .40, .183, a, (.018, .11, .12), .006)
c.lathe('steel', [(2.24, .292), (2.33, .300)], v=(.4, .5))
c.lathe('heat', [(2.33, .300), (2.42, .292), (2.54, .268), (2.64, .240), (2.70, .222)])
c.lathe('heat', [(2.70, .222), (2.695, .212), (2.62, .234), (2.50, .262), (2.20, .270)], v=(1, .5))
c.lathe('dark', [(2.20, .275), (2.20, .08)]); c.blades(2.25, .15, .268, 30, .05, -35)
c.lathe('heat', [(2.20, .155), (2.32, .150), (2.50, .105), (2.62, .066)], 24, v=(.3, .95))
c.lathe('dark', [(2.62, .066), (2.625, 0)], 24); c.cyl('iron', 2.655, 0, 0, .014, .07)
for a in (30, 150, 270): c.box('dark', 2.36, .21, a, (.022, .13, .12), .006)

# ---- shown without the cowl
b = Mesh(L)
b.lathe('alu', [(.36, .310), (.365, .292), (.365, .24)], v=(0, .3))
b.lathe('steel', [(.365, .246), (.70, .246), (.76, .275)], uo=.2)
b.lathe('cast', [(.76, .24), (.76, .335), (.785, .335), (.785, .24)], 40, v=(0, .6))                # front bulkhead
b.lathe('steel', [(.785, .262), (.96, .252), (.965, .270), (.985, .270), (.99, .250), (1.18, .246)], uo=.5)
b.lathe('cast', [(1.18, .24), (1.18, .300), (1.205, .300), (1.21, .255), (1.36, .250), (1.44, .262), (1.54, .285), (1.56, .287)], uo=.3)
b.lathe('steel', [(1.56, .285), (1.56, .316), (1.585, .316), (1.59, .302), (1.62, .302), (1.625, .316), (1.65, .316), (1.655, .302)], v=(0, .5))
b.lathe('steel', [(1.655, .302), (2.00, .302), (2.24, .300)], uo=.1); b.lathe('steel', [(2.24, .296), (2.24, .318), (2.265, .318), (2.27, .302), (2.33, .302)], v=(0, .5))
for x, r, n in ((.758, .322, 28), (1.178, .287, 24), (1.558, .308, 32), (2.238, .310, 32)): b.bolts(x, r, n, .009)
# mounting horseshoe above the bulkhead, with the starter dial
b.cyl('alu', .80, .275, 90, .150, .022, 'along', 28); b.cyl('black', .786, .375, 90, .020, .006, 'along', 10)
for a in (74, 106): b.cyl('black', .786, .365, a, .014, .006, 'along', 10)
b.cyl('steel', .74, .345, 66, .042, .06, 'along', 18); b.cyl('brass', .70, .345, 66, .014, .03, 'along', 10)
# oil tanks behind the nose, above and below
arc(b, 'paint', .375, .735, .245, .318, 48, 132, 10); arc(b, 'paint', .375, .735, .245, .318, 232, 308, 10, .45)
b.cyl('brass', .50, .325, 90, .028, .025, 'out', 12); b.cyl('red', .56, .325, 270, .022, .03, 'out', 10)
# coolant and oil hoses down both sides between the tanks
for s in (1, -1):
    f = lambda a: 90-s*(90-a)
    for x, k in ((.45, 0), (.52, .03), (.61, .05)):
        b.pipe('white', [(x, .285, f(44)), (x, .290, f(30)), (x+k, .285, f(4)), (x, .290, f(-26)), (x, .285, f(-48))], .017)
        for a in (31, -27): b.cyl('black', x, .288, f(a), .023, .055, 'around', 10)
    b.box('cast', .68, .275, f(-8), (.10, .07, .09), .012); b.cyl('brass', .68, .32, f(-8), .018, .03, 'out', 10)
# compressor case: split flange, ribs, control boxes, oil pumps below
for a in (0, 180):
    b.box('cast', 1.08, .262, a, (.022, .04, .18), .005); b.box('cast', .875, .272, a, (.022, .04, .16), .005)
    for x in (.82, .88, .94, 1.02, 1.08, 1.14): b.cyl('iron', x, .272, a, .009, .036, 'around', 6, bev=.003)
for a in (35, 145, 215, 325): b.box('cast', 1.08, .256, a, (.014, .028, .18), .004)
b.box('cast', .90, .305, 90, (.16, .08, .13), .015); b.cyl('steel', .90, .35, 97, .032, .05, 'out')
b.box('cast', 1.09, .295, 94, (.12, .09, .11), .015); b.cyl('red', 1.09, .345, 94, .018, .04, 'out', 10)
b.box('steel', 1.07, .285, 28, (.11, .06, .13), .012); b.cyl('black', 1.07, .32, 28, .018, .03, 'out', 10)
b.box('cast', .89, .30, 270, (.18, .10, .15), .018); b.cyl('iron', 1.03, .30, 262, .036, .14); b.cyl('red', 1.05, .305, 284, .034, .13)
b.pipe('copper', [(.90, .33, 80), (1.00, .30, 66), (1.18, .315, 58), (1.36, .30, 58), (1.36, .322, 60)], .010)
b.pipe('black', [(1.09, .32, 100), (1.22, .325, 112), (1.40, .30, 112), (1.56, .335, 112), (1.62, .335, 112), (1.80, .322, 112), (1.84, .322, 112), (1.84, .300, 112)], .010); b.cyl('brass', 1.84, .306, 112, .020, .016, 'out', 10)
b.pipe('blue', [(.96, .33, 86), (1.12, .335, 74), (1.24, .325, 60), (1.12, .30, 45), (1.07, .305, 34)], .009)
b.pipe('iron', [(1.05, .315, 268), (1.20, .325, 258), (1.36, .322, 252)], .011)
# red fuel ring feeding twelve burners
b.pipe('red', [(1.36, .322, a) for a in range(0, 361, 10)], .010, 6, 1)
for a in range(15, 375, 30):
    b.pipe('red', [(1.36, .322, a), (1.44, .325, a), (1.475, .285, a)], .007, 6, 2)
    b.cyl('red', 1.485, .285, a, .017, .05, 'out', 8); b.box('cast', 1.525, .292, a+15, (.014, .03, .06), .004)
# wing mounts and burner drain line
for x in (1.605, 2.255): b.box('iron', x, .375, 90, (.07, .14, .036), .008); b.cyl('brass', x, .435, 90, .015, .09, 'around', 10)
b.pipe('iron', [(1.61, .32, 268), (1.70, .315, 268), (2.18, .315, 268), (2.255, .33, 268)], .009)

# ---- shown with the cowl: the closed Kikka nacelle (side photo: seam at 1.07 m, deeper belly, wing on top at the rear)
w = Mesh(L)
X = [.12, .36, .55, .75, 1.07, 1.40, 1.72, 2.00, 2.25, 2.48]     # stations, then radius at the top, sides and bottom
T, S, B = ([.2915, .345, .374, .398, .416, .420, .414, .396, .355, .296], [.2915, .334, .354, .366, .375, .375, .368, .350, .323, .287],
           [.2915, .340, .364, .380, .388, .386, .375, .352, .321, .286])
def curve(Y, x):                                                  # smooth line through the stations
    i = max(0, min(len(X)-2, sum(x >= q for q in X)-1)); h = X[i+1]-X[i]; t = (x-X[i])/h
    m = [(Y[min(k+1, len(X)-1)]-Y[max(k-1, 0)])/(X[min(k+1, len(X)-1)]-X[max(k-1, 0)])*h for k in (i, i+1)]
    return (2*t**3-3*t*t+1)*Y[i]+(t**3-2*t*t+t)*m[0]+(3*t*t-2*t**3)*Y[i+1]+(t**3-t*t)*m[1]
def skin(x, a, d=0):
    k = math.sin(math.radians(a)); r = curve(S, x)+(curve(T if k > 0 else B, x)-curve(S, x))*k*k
    side = math.exp(-((math.degrees(math.asin(abs(k)))-4)/24)**2)*.075*max(0, (x-2.0)/.48)**2      # the rear edge comes to a point at each side
    return x+side, r-side*.16+d
def span(a, b, n): return [a+(b-a)*i/n for i in range(n+1)]
w.loft('paint', skin, span(.12, 1.063, 11), uo=0.); w.loft('paint', skin, span(1.079, 1.70, 5), uo=.5); w.loft('paint', skin, span(1.70, 2.48, 9), uo=.5)
w.loft('dark', lambda x, a: skin(1.063 if x < 1.079 else 1.079, a, 0 if x in (1.063, 1.079) else -.012), [1.063, 1.0631, 1.0789, 1.079])       # main seam
w.loft('dark', lambda x, a: (skin(2.48, a)[0]-(x-2.48), skin(2.48, a)[1]-(x-2.48)*.35), [2.48, 2.53])                        # inside of the rear edge
for s in (0, 180):
    f = lambda a: a if s == 0 else 180-a
    for a in (33, 10, -36):                                       # cooling scoops, three each side
        x, r = skin(1.84, f(a)); g = bmesh.new()
        q = [g.verts.new(p) for p in ((-.028, -.006, .035), (.028, -.006, .035), (.022, .026, .030), (-.022, .026, .030), (0, -.012, -.075))]
        for k in ((0, 1, 2, 3), (1, 0, 4), (2, 1, 4), (3, 2, 4), (0, 3, 4)): g.faces.new([q[j] for j in k])
        bmesh.ops.recalc_face_normals(g, faces=g.faces); w.add(g, 'paint', w.frame(x, r, f(a)), .2)
        w.box('black', x-.036, r+.010, f(a), (.036, .018, .004), .001)
    for x in (.50, .70, .95): w.box('iron', x, skin(x, f(1.4))[1], f(1.4), (.055, .010, .018), .003)                         # straps across the split line
    for x, a in ((.63, -13), (.50, -24)): w.cyl('iron', x, skin(x, f(a))[1], f(a), .016, .022, 'out', 10, bev=.004)          # drain ports
fair = bmesh.new()                                                # wing seat: a leaf shape that runs back into a tail over the exhaust
out = [(-.60, 0), (-.54, .050), (-.36, .098), (-.08, .122), (.22, .112), (.46, .074), (.66, .034), (.80, 0)]
loop = out+[(x, -y) for x, y in out[-2:0:-1]]
R = [[fair.verts.new((y*k, h-(max(0, x-.3)*.20 if n else max(0, x-.1)*.16), -x*e)) for x, y in loop] for n, (k, h, e) in enumerate(((1.45, .33, 1), (1.12, .432, .96), (.90, .455, .90)))]
for P, Q in zip(R, R[1:]):
    for i in range(len(loop)): k = (i+1) % len(loop); fair.faces.new((P[i], P[k], Q[k], Q[i]))
n = len(loop)                                                     # top, in strips so that it follows the slope
for i in range(len(out)-1): fair.faces.new([R[-1][j] for j in dict.fromkeys((i, i+1, (n-i-1) % n, (n-i) % n))])
fairing = [w.frame(1.86, 0, 90)@v.co for v in fair.verts]
bmesh.ops.recalc_face_normals(fair, faces=fair.faces)
if sum(f.normal.y for f in fair.faces) < 0: bmesh.ops.reverse_faces(fair, faces=fair.faces)
w.add(fair, 'paint', w.frame(1.86, 0, 90), .1)

O = {}
for m, n in ((c, 'Core'), (b, 'Bare'), (w, 'Cowl')): O[n] = m.obj(n, mat, root); print(n, len(O[n].data.polygons), 'tris')
# attachment surfaces, one set for each look
hull(O['Core'], 'CoreHull1', [(0, .226), (.03, .258), (.09, .283), (.18, .301), (.36, .310)], L)
hull(O['Core'], 'CoreHull2', [(2.24, .305), (2.33, .302), (2.42, .292), (2.54, .268), (2.70, .222)], L)
for i, p in enumerate(([(.36, .318), (.735, .318)], [(.76, .335), (.785, .335)], [(.785, .262), (1.36, .262), (1.56, .290)], [(1.56, .306), (2.24, .306)])):
    hull(O['Bare'], f'BareHull{i+1}', p, L)
hull(O['Cowl'], 'CowlHull1', [w.p(*skin(x, a), a) for x in (.12, .45, 1.0, 1.5, 2.0, 2.48) for a in range(0, 360, 18)], L)
hull(O['Cowl'], 'CowlHull2', fairing, L)
finish(root, L, sys.argv[1]+'/ne20.mu')
