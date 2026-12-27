"""Browning AN/M2 .50 cal, fixed: bare gun and gun port as two looks of one part. Usage: python anm2.py OUTDIR
Origin on the bore, 0.85 m behind the muzzle. 1.43 m long with the 36 inch barrel; proportions from the Smithsonian's side photo."""
from gunkit import *
L = 1.70; PLATE = .165                                  # PLATE: where the skin of the aircraft meets the gun port
root, mat = start('anm2')
c = G(L); muzzle(c, .20); holes(c, .085, .175, 3, R(.085), R(.175))

b = G(L); jacket(b, .20); holes(b, .22, .60, 9, R(.22), R(.60)); receiver(b); fixed_back(b)
for x, w in ((.800, .092), (1.290, .078)):              # front and rear mounts, down to the aircraft
    b.box('steel', x, 0, -.082, (.050, .034, .034), .005); b.box('steel', x, 0, -.104, (w, .012, .070), .004)
    for s in (1, -1): b.cyl('iron', x, s*(w/2-.014), -.097, .008, .008, 'out', 6, bev=.002)
for s in (1, -1): b.box('steel', .800, s*.043, -.030, (.008, .090, .034), .002)

w = G(L)                                                # gun port: collar on the skin, simple shroud behind it
w.ring('lathe', 'dark', [(.200, .024), (.120, .034)], 24); w.ring('lathe', 'steel', [(.120, .034), (.085, .036)], 24, v=(.6, .3)); w.ring('lathe', 'steel', [(.085, .036), (.082, .039), (.085, .042), (.100, .044)], 24, v=(0, .3))
w.ring('lathe', 'paint', [(.100, .044), (.120, .049), (.138, .058), (.150, .071)], 32, v=(.06, .20)); w.ring('lathe', 'steel', [(.150, .071), (.150, .094), (.154, .097), (PLATE+.004, .097), (PLATE+.004, .050)], 32, v=(0, .4))
w.ring('bolts', .1495, .084, 10, .006, h=.004)
def shroud(x, a):                                       # round at the port, boxy round the receiver
    t = min(1, max(0, (x-.58)/.20)); t = t*t*(3-2*t); e = max(0, (x-1.40)/.10); k = 1-.45*e*e
    c_, s_ = math.cos(math.radians(a)), math.sin(math.radians(a)); up = .108 if s_ > 0 else .088; n = 2+3*t
    hw, hh = .052+(.070-.052)*t, .052+(up-.052)*t
    return x, k*(abs(c_/hw)**n+abs(s_/hh)**n)**(-1/n)
XS = [PLATE, .58, .65, .71, .78, 1.40, 1.46, 1.50]
w.ring('loft', 'paint', shroud, XS, v=(.1, .7), uo=.3, seg=20)
bm = bmesh.new(); bm.faces.new([bm.verts.new(Mesh.p(w, *shroud(1.50, 18*j), 18*j)) for j in range(20)][::-1]); bm.normal_update(); assert bm.faces[:] and next(iter(bm.faces)).normal.z < 0; w.add(bm, 'cast', M())

O = {n: m.put(n, mat, root, GUN) for m, n in ((c, 'Core'), (b, 'Bare'), (w, 'Cowl'))}
for n, o in O.items(): print(n, len(o.data.polygons), 'tris')
T = lambda pts: [GUN@q for q in pts]
box = lambda x0, x1, wx, y0, y1: T([V((i*wx, y, L/2-x)) for i in (-1, 1) for y in (y0, y1) for x in (x0, x1)])
tube = lambda x0, x1, r0, r1, n=10: T([V((r*math.cos(2*math.pi*j/n), r*math.sin(2*math.pi*j/n), L/2-x)) for x, r in ((x0, r0), (x1, r1)) for j in range(n)])
hull(O['Core'], 'CoreHull1', tube(0, .20, .0155, R(.20)), L)
hull(O['Bare'], 'BareHull1', tube(.20, .775, R(.20), .040), L); hull(O['Bare'], 'BareHull2', box(.775, 1.43, .040, -.110, .090), L)
hull(O['Cowl'], 'CowlHull1', tube(.085, PLATE, .042, .097, 14), L)
hull(O['Cowl'], 'CowlHull2', T([Mesh.p(w, *shroud(x, 30*j), 30*j) for x in (PLATE, .65, .78, 1.40, 1.50) for j in range(12)]), L)
points(root, 0, L=L)
export(root, sys.argv[1]+'/anm2.mu')
