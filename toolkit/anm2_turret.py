"""Browning AN/M2 .50 cal on a flexible post mount (B-17 waist, dive bomber rear seat). Usage: python anm2_turret.py OUTDIR
BDArmory turns yawTransform and pitchTransform. Both must rest at zero rotation, so an empty (turretBase) does the turn to face forward.
Mesh names follow the recolor file: Core = foot, Bare = turning yoke, Cowl = gun and cradle."""
from gunkit import *
H = .48                                                 # height of the pitch axis above the skin
root, mat = start('anm2_turret')
base = empty('turretBase', (0, 0, 0), 0, root); base.rotation_euler = (0, 0, math.pi)
yaw = empty('yawTransform', (0, 0, 0), 0, base); pitch = empty('pitchTransform', (0, 0, H), 0, yaw)

f = G(0)
f.post('paint', [(.030, .110), (.030, .185), (.022, .195), (0, .200)], seg=36, v=(.04, .2)); f.post('cast', [(.150, 0), (.150, .040), (.146, .044), (.075, .050), (.045, .075), (.030, .112)], v=(0, .9))
for k in range(10): t = math.radians(36*k); f.cyl('iron', .160*math.cos(t), .160*math.sin(t), .034, .010, .010, 'out', 6, bev=.002)

y = G(0)
y.post('steel', [(.215, 0), (.215, .044), (.209, .050), (.150, .050), (.150, 0)], v=(0, .5)); y.cyl('red', -.052, 0, .182, .011, .016, 'along', 8, bev=.003)       # swivel head and lock
y.box('steel', 0, 0, .228, (.190, .030, .080), .008)
for s in (1, -1): y.box('steel', 0, s*.086, .355, (.016, .270, .062), .005); y.cyl('steel', 0, s*.086, H, .040, .018, 'around', 20, bev=.003); y.cyl('iron', 0, s*.099, H, .018, .014, 'around', 6, bev=.003)

L = 2*PIVOT; g = G(L)
muzzle(g, .20); holes(g, .085, .60, 12, R(.085), R(.60)); jacket(g, .20); receiver(g); grips(g); sights(g)
for s in (1, -1): g.box('steel', PIVOT, s*.047, -.022, (.014, .110, .090), .004); g.cyl('iron', PIVOT, s*.064, 0, .022, .030, 'around', 14, bev=.003)
g.box('steel', PIVOT+.02, 0, -.080, (.104, .014, .300), .004)                         # cradle under the receiver
g.box('paint', .880, -.165, -.020, (.120, .190, .230), .008, uo=.3); g.box('steel', .880, -.165, .078, (.126, .010, .236), .003); g.box('steel', .880, -.078, -.076, (.076, .010, .100), .003)      # ammunition can on the left
for k in range(8):                                      # belt from the can into the feed opening
    t = k/7; a = math.pi*(1-t); g.cyl('brass', .915, -.099+.053*math.cos(a), .072+.030*math.sin(a)-.022*t, .0095, .098, 'along', 8, bev=.003); g.cyl('copper', .848, -.099+.053*math.cos(a), .072+.030*math.sin(a)-.022*t, .0055, .040, 'along', 6, bev=.002)

O = {n: m.put(n, mat, par, AIM) for m, n, par in ((f, 'Core', base), (y, 'Bare', yaw), (g, 'Cowl', pitch))}
for n, o in O.items(): print(n, len(o.data.polygons), 'tris')
box = lambda l, x0, x1, a0, a1, y0, y1: [AIM@V((r, q, l/2-x)) for r in (a0, a1) for q in (y0, y1) for x in (x0, x1)]
hull(O['Core'], 'CoreHull1', [AIM@V((r*math.cos(math.pi/8*j), q, r*math.sin(math.pi/8*j))) for q, r in ((0, .20), (.03, .19), (.15, .045)) for j in range(16)], 0)
hull(O['Bare'], 'BareHull1', box(0, -.04, .04, -.095, .095, .15, .24), 0)
for i, s in enumerate((1, -1)): hull(O['Bare'], f'BareHull{i+2}', box(0, -.035, .035, s*.078, s*.094, .24, .52), 0)
hull(O['Cowl'], 'CowlHull1', box(L, 0, .775, -.03, .03, -.03, .03), L); hull(O['Cowl'], 'CowlHull2', box(L, .775, 1.44, -.045, .045, -.085, .090), L); hull(O['Cowl'], 'CowlHull3', box(L, .765, .995, -.225, -.105, -.115, .083), L)
points(pitch, 0, turn=0, L=L)
export(root, sys.argv[1]+'/anm2_turret.mu')
