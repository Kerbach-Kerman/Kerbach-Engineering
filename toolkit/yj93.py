"""General Electric YJ93-GE-3, the engine of the North American XB-70. Usage: python yj93.py OUTDIR
Eleven-stage compressor with six rows of variable vanes, ring combustor, two-stage turbine and a long afterburner with a nozzle that moves.
Proportions follow the GE cutaway drawing and the museum engine. In the XB-70 six of them sat side by side in a bay under the wing, so Cowl is
made up: a plain fuselage section with a 1.25 m front and an air duct through it. The nozzle stays outside it.
Nozzle holds the moving flaps and three clips: YJ93NozzleDry, YJ93NozzleWet and YJ93Heat. Flaps and the parts that glow have names of their own,
so the recolour patch leaves them alone. The glow picture kerbach_yj93_glow.png uses the layout of kerbach.png and is written here too."""
import sys
from jetkit import *
from bands import SIZE, BANDS
L = 6.01
OUT = sys.argv[1]
root, mat = start('yj93')
z0 = L/2
sin, cos, rad = math.sin, math.cos, math.radians

def curve(X, R, x):                                               # smooth line through the stations
    n = len(X)-1; i = max(0, min(n-1, sum(x >= q for q in X)-1)); h = X[i+1]-X[i]; t = (x-X[i])/h
    m = [(R[min(k+1, n)]-R[max(k-1, 0)])/(X[min(k+1, n)]-X[max(k-1, 0)])*h for k in (i, i+1)]
    return (2*t**3-3*t*t+1)*R[i]+(t**3-2*t*t+t)*m[0]+(3*t*t-2*t**3)*R[i+1]+(t**3-t*t)*m[1]
def oval(a, p, q, n=2.15): s, k = sin(rad(a)), cos(rad(a)); return (abs(k/p)**n+abs(s/q)**n)**(-1/n)
def span(a, b, n): return [a+(b-a)*i/n for i in range(n+1)]
def ring(n, a0=0): return [a0+360*k/n for k in range(n)]
def flange(m, x, r, w=.028, h=.024, n=36, seg=48):
    m.lathe('alu', [(x-w/2, r-h), (x-w/2, r-.002), (x-w/2+.002, r), (x+w/2-.002, r), (x+w/2, r-.002), (x+w/2, r-h)], seg, v=(.1, .5)); m.bolts(x-w/2, r-.009, n, .0065, 'brass', 0, .008)
def hoop(m, sw, x, r, rad_=.010, seg=48):                         # round pipe that circles the engine
    for k in range(seg):
        a0, a1 = 360*k/seg, 360*(k+1)/seg; q = [(x+rad_*cos(t), r+rad_*sin(t)) for t in (math.pi*2*j/5 for j in range(5))]
        for j in range(5): (xa, ra), (xb, rb) = q[(j+1) % 5], q[j]; m.quad([m.p(xa, ra, a0), m.p(xb, rb, a0), m.p(xb, rb, a1), m.p(xa, ra, a1)], [m.sw(sw, .2*(j+1), k % 2), m.sw(sw, .2*j, k % 2), m.sw(sw, .2*j, (k+1) % 2), m.sw(sw, .2*(j+1), (k+1) % 2)])
def peg(m, sw, f, w, h, l, ends=True):                            # low-poly block without a bottom: X = around, Y = outwards, Z = forwards
    c = lambda x, y, z: (f@V((x*w/2, y*h, z*l/2)))*SCALE; uv = [m.sw(sw, *k) for k in ((.4, .4), (.6, .4), (.6, .6), (.4, .6))]
    m.quad([c(-1, 1, 1), c(1, 1, 1), c(1, 1, -1), c(-1, 1, -1)], uv); m.quad([c(1, 1, 1), c(1, 0, 1), c(1, 0, -1), c(1, 1, -1)], uv); m.quad([c(-1, 1, -1), c(-1, 0, -1), c(-1, 0, 1), c(-1, 1, 1)], uv)
    if ends: m.quad([c(1, 1, 1), c(-1, 1, 1), c(-1, 0, 1), c(1, 0, 1)], uv); m.quad([c(-1, 1, -1), c(1, 1, -1), c(1, 0, -1), c(-1, 0, -1)], uv)
def polar(x, y): return math.hypot(x, y), math.degrees(math.atan2(y, x))
def flat(m, band, x, y, s, size, bev=.012, uo=0.):                # box kept square to the engine's own axes: size = (across, up, along)
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=size, verts=bm.verts)
    bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bev, segments=1, affect='EDGES'); m.add(bm, band, M.Translation(V((x, y, z0-s))), uo)
def can(m, sw, x, y, s0, s1, r, seg=14):                          # cylinder lying along the engine at x, y
    R, A = polar(x, y); m.cyl(sw, (s0+s1)/2, R, A, r, s1-s0, 'along', seg)
def drop(m, sw, x, y, s, r, h, seg=14):                           # cylinder standing up and down
    bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r, radius2=r*.94, depth=h); m.add(bm, sw, M.Translation(V((x, y, z0-s)))@M.Rotation(math.pi/2, 4, 'X'))
def line(m, sw, pts, r, seg=7, smooth=3): m.pipe(sw, [(s, *polar(x, y)) for x, y, s in pts], r, seg, smooth)

# ================ always shown: air intake face, the ring that carries the nozzle
c = Mesh(L)
c.lathe('alu', [(.028, .528), (.026, .546), (.0, .546), (-.002, .540), (-.002, .518), (.004, .508), (.030, .505)][::-1], 56, v=(0, .6))
c.bolts(-.002, .530, 48, .006, 'brass', 0, .006)
c.lathe('steel', [(.330, .500), (.120, .500), (.030, .505)], 56, v=(.9, .1), rep=1)                                    # duct wall
c.lathe('steel', [(-.020, 0), (-.012, .050), (.010, .095), (.040, .125), (.070, .138), (.090, .138), (.092, .182), (.100, .190), (.330, .190)], 40, v=(.05, .9))      # bullet
for k in range(3): c.bolts(.0915, .162, 4, .007, 'white', 30*k, .006)
for a in ring(20):                                                                                                     # inlet struts
    for r0, r1 in ((.186, .502),):
        prof = [(0, .060), (.0085, .085), (.0085, .115), (.004, .170), (0, .190), (-.004, .170), (-.0085, .115), (-.0085, .085)]; f = c.frame(0, 0, a)
        for i in range(8):
            (y0, s0), (y1, s1) = prof[i], prof[(i+1) % 8]; u = i*.02
            c.quad([f@V((y0, r0, -s0)), f@V((y1, r0, -s1)), f@V((y1, r1, -s1)), f@V((y0, r1, -s0))][::1], [(u, c.bv('alu', .1)), (u+.02, c.bv('alu', .1)), (u+.02, c.bv('alu', .9)), (u, c.bv('alu', .9))])
c.blades(.250, .190, .497, 32, .085, 48, 14); c.blades(.322, .190, .497, 44, .045, -60, 6)
c.lathe('dark', [(.352, .190), (.352, .500)], 40)
c.lathe('steel', [(.028, .528), (.060, .524), (.075, .516), (.262, .516)], 56, v=(.1, .6)); flange(c, .276, .538)
for a in ring(10, 18): c.box('steel', .165, .519, a, (.014, .034, .150), .004)
# nozzle ring: black skin with fine ribs, two raised bands, rivets at the back edge
c.lathe('blade', [(5.055, .612), (4.985, .612), (4.975, .628), (4.980, .642), (5.020, .656), (5.090, .6655), (5.150, .6668)], 72, v=(.0, .35), rep=2)
for x in (5.160, 5.330): c.lathe('alu', [(x-.012, .6655), (x-.008, .6705), (x+.008, .6705), (x+.012, .6655)], 72, v=(.1, .3))
c.loft('blade', lambda x, a: (x, .6668-.0009*(x-5.150)/.05+(.0022 if round(a/2.5) % 2 else 0)), [5.150, 5.345], (.05, .45), 0, 144)
c.lathe('dark', [(5.345, .6640), (5.352, .660), (5.352, .630), (5.300, .630)], 72); c.lathe('dark', [(5.060, .640), (5.060, .505)], 48)
for a in ring(72): f = c.frame(5.330, .670, a); peg(c, 'brass', f, .009, .0045, .009)

# ================ the moving nozzle and everything that glows
N = 24                                                            # places round the ring: 12 flaps with 12 seals between them
OUT_R, OUT_S, OUT_L = .650, 5.360, .650                           # outer flaps hinge here
PRI_R, PRI_S, PRI_L = .500, 4.960, .290                           # throat flaps hinge here
GAP_R, GAP_S, LAP = .034, .012, .035                              # inner flap tips stop this far inside the outer ones; outer flaps reach under the ring
def pose(throat, exit_):
    """Throat and exit radius -> where each kind of flap sits: hinge radius, hinge x, inward tilt."""
    a = math.asin((OUT_R-exit_)/OUT_L); b = math.asin((PRI_R-throat)/PRI_L)
    ts = PRI_S+PRI_L*cos(b); er, es = exit_-GAP_R, OUT_S+OUT_L*cos(a)-GAP_S
    return dict(outer=(OUT_R, OUT_S, a), primary=(PRI_R, PRI_S, b), inner=(throat, ts, math.atan2(throat-er, es-ts)), reach=math.hypot(er-throat, es-ts))
mix = lambda p, q, t: pose(*(a+(b-a)*t for a, b in zip(p, q)))
DRY = lambda t: mix((.430, .565), (.360, .505), t)                # half open when idling, closes as dry thrust rises
WET = lambda t: mix((.372, .518), (.468, .635), t)                # opens as the afterburner is turned up
REST = DRY(0); INNER_L = min(f(t/10)['reach'] for f in (DRY, WET) for t in range(11))

glow = mat.copy(); glow.name = 'kerbach_yj93_hot'; p = glow.mumatprop; p.shaderName = 'KSP/Emissive/Bumped Specular'
i = p.texture.properties.add(); i.name, i.tex, i.type = '_Emissive', 'kerbach_yj93_glow', 0
i = p.color.properties.add(); i.name, i.value = '_EmissiveColor', (0, 0, 0, 1)
nozzle = empty('Nozzle', parent=root)

def flap(m, band, length, w0, w1, R0, R1, off, th, v, uo=0., cols=3, rows=4, lap=0., inward=False):
    """Plate hinged at the origin: X = outwards, Y = across, Z = forwards. It is curved to radius R0 at the hinge and R1 at the tip."""
    def pt(i, j, low):
        f = j/rows; w = w0+(w1-w0)*f; R = R0+(R1-R0)*f; y = w*(i/cols-.5); d = math.sqrt(R*R-y*y)-R+off; return V((d-(th if low != inward else 0), y, lap-f*(length+lap)))
    uv = lambda i, j: (uo+(w0+(w1-w0)*j/rows)*(i/cols-.5)*.4, m.bv(band, v[0]+(v[1]-v[0])*j/rows))
    for j in range(rows):
        for i in range(cols):
            q = [(i, j), (i+1, j), (i+1, j+1), (i, j+1)]; t = [uv(*k) for k in q]
            m.quad([pt(*k, inward) for k in q][::-1], t[::-1]); m.quad([pt(*k, not inward) for k in q], t)
    rim = [(0, j) for j in range(rows)]+[(i, rows) for i in range(cols)]+[(cols, rows-j) for j in range(rows)]+[(cols-i, 0) for i in range(cols)]
    for k, a in enumerate(rim):
        b = rim[(k+1) % len(rim)]; q = [pt(*a, inward), pt(*b, inward), pt(*b, not inward), pt(*a, not inward)]; m.quad(q[::-1], [uv(*a), uv(*b), uv(*b), uv(*a)][::-1])
kinds = {}
def kind(key, k, band, *a, **kw):
    m = Mesh(L); flap(m, band, *a, **kw); kinds[key, k] = m; return m
o1 = kind('outer', 0, 'blade', OUT_L, .166, .126, .62, .56, .0, .012, (.02, .60), 0, 4, 4, LAP)
o2 = kind('outer', 1, 'dark', OUT_L-.012, .192, .222, .62, .56, -.013, .006, (.1, .9), .3, 4, 4, LAP)
for u, w in ((.050, .150), (.440, .125)):                        # cross straps with rivets
    n = 6
    for j in range(4):
        y = [(-.5+(j+q)/4)*w for q in (0, 1)]; R = .60; h = [math.sqrt(R*R-q*q)-R for q in y]; uv = [o1.sw('iron', *q) for q in ((.4, .4), (.6, .4), (.6, .6), (.4, .6))]
        A = lambda q, dz, d: V((h[q]+d, y[q], -u+dz)); o1.quad([A(0, .013, .003), A(0, -.013, .003), A(1, -.013, .003), A(1, .013, .003)], uv); o1.quad([A(0, .013, .0), A(0, .013, .003), A(1, .013, .003), A(1, .013, .0)], uv); o1.quad([A(0, -.013, .003), A(0, -.013, .0), A(1, -.013, .0), A(1, -.013, .003)], uv)
    for j in range(5):
        y = (j/4-.5)*w*.86; x = math.sqrt(.36-y*y)-.60+.003; s = .0045; q = [V((x+.003, y+a*s, -u+b*s)) for a, b in ((-1, 1), (-1, -1), (1, -1), (1, 1))]; o1.quad(q, [o1.sw('brass', .5, .5)]*4)
kind('primary', 0, 'heat', PRI_L, .126, .088, .48, .41, .0, .008, (.98, .70), 0, 3, 3, inward=True); kind('primary', 1, 'heat', PRI_L-.006, .150, .175, .48, .41, .009, .005, (.98, .70), .4, 4, 3, inward=True)
kind('inner', 0, 'heat', INNER_L, .090, .112, .41, .53, .006, .008, (.72, .30), .1, 3, 6, inward=True); kind('inner', 1, 'heat', INNER_L-.008, .175, .220, .41, .53, .015, .005, (.80, .38), .6, 4, 6, inward=True)
place = lambda key, i, P: (M.Rotation(rad(15*i), 4, 'Z')@M.Translation(V((P[key][0], 0, z0-P[key][1])))@M.Rotation(P[key][2], 4, 'Y'))
flaps = []
for key, name in (('outer', 'NozzleFlap'), ('primary', 'HotThroat'), ('inner', 'HotFlap')):
    for k in (0, 1):
        first = kinds[key, k].obj(f'{name}{k:02d}', mat if key == 'outer' else glow, nozzle)
        for i in range(k, N, 2):
            o = first if i == k else bpy.data.objects.new(f'{name}{i:02d}', first.data)
            if i != k: bpy.context.collection.objects.link(o); o.parent = nozzle
            o.rotation_mode = 'QUATERNION'; o.location, o.rotation_quaternion, _ = place(key, i, REST).decompose(); flaps.append((o.name, key, i))

h = Mesh(L)                                                       # inside of the tailpipe
def liner(x, a): return x, .503-(.0035 if 4.15 < x < 4.95 and round((x-4.15)/.02) % 2 else 0)
h.loft('heat', liner, [4.972]+span(4.93, 4.17, 38)+[4.05, 3.90], (.96, .62), 0, 40)
h.lathe('heat', [(3.90, .503), (3.60, .520), (3.345, .520)], 40, v=(.62, .50)); h.lathe('dark', [(3.345, .520), (3.340, .300)], 40)
h.lathe('heat', [(3.330, .300), (3.42, .305), (3.56, .292), (3.70, .255), (3.82, .195), (3.90, .115), (3.935, .045), (3.942, 0)], 36, v=(.45, .95))      # tail cone
h.blades(3.375, .300, .518, 60, .045, -38, 12, 'heat')            # last row of the turbine
for r in (.185, .300, .415):                                      # flame holders: three gutters on struts
    h.lathe('heat', [(4.085, r-.017), (4.040, r-.001), (4.040, r+.001), (4.085, r+.017)], 40, v=(.60, .85)); h.lathe('dark', [(4.085, r+.013), (4.050, r), (4.085, r-.013)], 40)
for a in ring(12, 7): h.box('heat', 4.050, .345, a, (.012, .340, .026), .003)
for a in ring(24, 5): h.pipe('iron', [(3.960, .250, a), (3.940, .505, a)], .007, 5, 1)

# ================ shown without the cowl
b = Mesh(L)
b.lathe('steel', [(.290, .516), (.300, .502), (.760, .500), (1.200, .496)], 56, v=(.05, .95)); flange(b, 1.215, .522, .028, .030)
b.lathe('steel', [(1.230, .496), (1.740, .490)], 56, v=(.1, .9), uo=.3); flange(b, 1.755, .524, .028, .040)
for sx in (0, 180):                                               # where the two halves of the case bolt together
    for d in (-1.35, 1.35):
        b.box('alu', .745, .514, sx+d, (.016, .044, .88), .003); b.box('alu', 1.485, .508, sx+d, (.016, .044, .49), .003)
def vanes(s, R, n, l, tw):
    """One row of variable vanes: a stem and lever for each, joined by the ring that turns them all."""
    for a in ring(n):
        if 101 < a < 166 or 247 < a < 293: continue                # out of sight behind the oil tank and the gearbox
        peg(b, 'iron', b.frame(s, R-.004, a), .019, .036, .019); q, w = b.p(s, R+.028, a), b.p(s+l, R+.028, a+tw); d = (q-w).normalized(); o = V((cos(rad(a)), sin(rad(a)), 0)); x = o.cross(d)
        f = M((x, o, d)).transposed().to_4x4(); f.translation = (q+w)/2; peg(b, 'brass', f, .012, .008, l+.016, False)
    r = R+.031; b.lathe('alu', [(s+l-.010, r-.004), (s+l-.010, r+.010), (s+l+.010, r+.010), (s+l+.010, r-.004)], 48, v=(.2, .5))
for s, n, l in ((.370, 40, .062), (.520, 40, .060), (.665, 44, .058), (.800, 44, .055), (.925, 48, .052), (1.045, 48, .048)): vanes(s, .499, n, l, 3.4)
for i in range(5):                                                # the five fixed rows behind them: raised bands and vane bolts
    s = 1.300+.090*i; b.lathe('steel', [(s-.016, .490), (s-.013, .502), (s+.013, .502), (s+.016, .490)], 56, v=(.3, .5))
    for a in ring(40, 4.5*(i % 2)): peg(b, 'brass', b.frame(s, .500, a), .012, .009, .012)
for a, g in ((22, 1), (198, -1)):                                 # the rods and jacks that drive the rings
    b.pipe('white', [(.355, .490, a), (.368, .556, a), (1.095, .556, a), (1.108, .490, a)], .011, 8, 2); b.cyl('white', .77, .560, a+7*g, .025, .42, 'along', 14); b.cyl('iron', .87, .560, a+7*g, .029, .05, 'along', 14); b.pipe('white', [(.57, .560, a+7*g), (.43, .560, a+7*g), (.415, .500, a+7*g)], .010, 7, 2)
    for s in (.432, .580, .723, .855, .977, 1.093): b.box('iron', s, .546, a+1.5*g, (.018, .036, .016), .003)
# compressor rear frame, fuel manifolds, ring combustor
b.lathe('cast', [(1.770, .500), (1.790, .478), (1.900, .484), (2.060, .512), (2.100, .530)], 56, v=(.1, .8)); flange(b, 2.115, .562, .032, .038)
for a in ring(36, 5):
    peg(b, 'brass', b.frame(1.835, .478, a), .030, .034, .030); b.pipe('white', [(1.835, .508, a), (1.850, .534, a), (2.055, .548, a)], .0062, 4, 1)
hoop(b, 'copper', 2.056, .550); hoop(b, 'copper', 1.976, .534, .008)
b.lathe('heat', [(2.130, .532), (2.150, .541), (2.560, .541)], 56, v=(.03, .32)); b.lathe('alu', [(2.560, .541), (2.566, .548), (2.590, .548), (2.596, .541)], 56, v=(.2, .4))
b.lathe('heat', [(2.596, .541), (2.955, .543), (2.978, .550)], 56, v=(.10, .50), uo=.3); flange(b, 2.995, .578, .036, .038)
for a in (10, 60, 128, 232, 300, 345): b.cyl('iron', 2.30, .555, a, .026, .034, 'out', 12); b.cyl('brass', 2.30, .578, a, .013, .016, 'out', 8)      # borescope and drain plugs
for a in (152, 206, 335, 28): b.pipe('iron', [(2.66, .540, a), (2.675, .574, a), (2.905, .574, a), (2.92, .540, a)], .015, 8, 3)
# turbine case and rear frame
b.lathe('heat', [(3.012, .546), (3.030, .552), (3.080, .555), (3.084, .566), (3.110, .566), (3.114, .555), (3.240, .556)], 56, v=(.25, .62)); flange(b, 3.256, .580, .028, .030)
b.lathe('heat', [(3.272, .556), (3.290, .552), (3.560, .552)], 56, v=(.30, .68), uo=.5)
for a in ring(8, 22.5):
    b.box('steel', 3.415, .558, a, (.092, .026, .19), .008)
    for dx in (-3.2, 3.2):
        for s in (3.345, 3.415, 3.485): peg(b, 'brass', b.frame(s, .570, a+dx), .013, .009, .013)
for a in (0, 180): b.cyl('cast', 3.42, .565, a, .078, .05, 'out', 18); b.cyl('steel', 3.42, .595, a, .050, .05, 'out', 16); b.cyl('dark', 3.42, .614, a, .028, .016, 'out', 12)      # main mounts
b.lathe('alu', [(3.560, .552), (3.566, .574), (3.606, .576), (3.614, .570), (3.618, .540)], 56, v=(.2, .7))
# afterburner: pipe, spray rings, wrapped bands, truss
b.lathe('heat', [(3.618, .540), (3.640, .536), (3.900, .536)], 56, v=(.12, .50)); b.lathe('alu', [(3.900, .536), (3.902, .560), (3.914, .566), (3.950, .566), (3.962, .560), (3.964, .536)], 56, v=(.1, .9)); b.bolts(3.902, .555, 48, .006, 'brass', 0, .006)
b.lathe('heat', [(3.964, .536), (4.250, .536)], 56, v=(.15, .55), uo=.2); b.lathe('heat', [(4.250, .536), (4.655, .536)], 56, v=(.20, .70), uo=.6); b.lathe('heat', [(4.785, .536), (4.950, .536)], 56, v=(.55, .80))
for s, g in ((3.852, -1), (4.012, 1)):
    hoop(b, 'white', s, .562, .011)
    for a in ring(24): b.pipe('copper', [(s, .562, a+1), (s+g*.105, .560, a+1), (s+g*.135, .558, a+5), (s+g*.105, .560, a+9), (s, .562, a+9)], .0065, 4, 1)
for a in ring(24, 5): peg(b, 'iron', b.frame(3.932, .560, a), .024, .022, .086)
for s, w in ((4.255, .042), (4.430, .040), (4.560, .036)): b.lathe('alu', [(s-w/2-.006, .535), (s-w/2, .564), (s-w/4, .572), (s+w/4, .572), (s+w/2, .564), (s+w/2+.006, .535)], 56, v=(.1, .8), uo=s)
b.lathe('steel', [(4.655, .536), (4.668, .574), (4.695, .590), (4.740, .592), (4.772, .578), (4.785, .536)], 56, v=(.1, .5))
for a in (40, 136, 236, 340):                                     # jacks that move the nozzle
    b.cyl('white', 4.46, .590, a, .023, .38, 'along', 14); b.cyl('iron', 4.66, .590, a, .028, .06, 'along', 14); b.pipe('white', [(4.66, .590, a), (4.99, .600, a)], .011, 7, 1); b.box('iron', 4.255, .586, a, (.05, .03, .05), .006)
for a in (64, 112, 176, 214, 256, 318, 8): b.box('black', 4.62, .598, a, (.11, .055, .16), .012, uo=a/360)      # nozzle control units
for a in (192, 197, 202): b.pipe('copper', [(3.66, .545, a), (3.72, .590, a), (4.10, .592, a), (4.62, .585, a+1.5)], .0065, 6)
for k in range(24):
    for j in (0, 15): b.pipe('iron', [(4.770, .560, 15*k+j), (5.030, .632, 15*k+7.5)], .0085, 4, 1)
b.lathe('alu', [(4.930, .536), (4.935, .556), (4.965, .560), (4.985, .548), (4.99, .520)], 56, v=(.2, .6))
b.lathe('dark', [(4.99, .520), (4.99, .612)], 48)
# right side: ribbed oil tank wrapped round the case
def arc(band, prof, a0, a1, n, v, uo=0.):
    d = [0]
    for q, w in zip(prof, prof[1:]): d.append(d[-1]+math.dist(q, w))
    for i in range(len(prof)-1):
        v0, v1 = (b.bv(band, v[0]+(v[1]-v[0])*d[k]/d[-1]) for k in (i, i+1))
        for j in range(n):
            w0, w1 = a0+(a1-a0)*j/n, a0+(a1-a0)*(j+1)/n; b.quad([b.p(*prof[i], w0), b.p(*prof[i+1], w0), b.p(*prof[i+1], w1), b.p(*prof[i], w1)], [(uo+j*.012, v0), (uo+j*.012, v1), (uo+j*.012+.012, v1), (uo+j*.012+.012, v0)])
    for a, f in ((a0, 1), (a1, -1)):                              # ends
        for (x0, r0), (x1, r1) in zip(prof, prof[1:]):
            if x1-x0 > 1e-4: q = [b.p(x0, .53, a), b.p(x1, .53, a), b.p(x1, r1, a), b.p(x0, r0, a)][::f]; b.quad(q, [b.sw('white', *k) for k in ((.3, .3), (.7, .3), (.7, .7), (.3, .7))])
pr = [(.232, .53), (.234, .585), (.246, .618), (.262, .632), (.300, .634)]; s = .312
while s < .98: pr += [(s, .635), (s+.010, .643), (s+.020, .635)]; s += .034
pr += [(1.010, .634), (1.040, .632), (1.056, .618), (1.068, .585), (1.070, .53)]
arc('alu', pr, 97, 171, 12, (0, 1))
for s in (.282, 1.022): arc('dark', [(s-.013, .632), (s-.012, .6425), (s+.012, .6425), (s+.013, .632)], 96.5, 171.5, 12, (.1, .9))
b.cyl('brass', .64, .650, 118, .030, .03, 'out', 14); b.cyl('red', .64, .670, 118, .018, .02, 'out', 10)
for s, a2, s2, r in ((.52, 216, .52, .0165), (.70, 206, .80, .0165), (.93, 206, 1.00, .0120)): b.pipe('iron', [(s, .600, 169), (s, .604, 186), (s2, .612, a2), (s2, .640, (a2+246)/2), (s2, .620, 247)], r, 8)
b.pipe('white', [(1.32, .540, 158), (1.22, .592, 160), (1.10, .604, 176), (.97, .610, 205), (.92, .635, 228), (.91, .600, 246)], .042, 12, 4)      # wrapped duct
for d in (0, 4.4): b.pipe('iron', [(1.86, .520, 183+d), (1.93, .580, 183+d), (2.34-d*.012, .588, 183+d), (2.55-d*.02, .590, 172+d), (2.57-d*.018, .590, 136), (2.76, .594, 122-d), (3.26, .602, 120-d), (3.36, .560, 119-d)], .023, 9)      # bleed air
b.box('iron', 1.865, .532, 185.2, (.12, .03, .07), .008)
b.pipe('iron', [(1.37, .490, 142), (1.36, .580, 141), (1.60, .594, 134), (1.95, .592, 116), (2.10, .594, 101), (2.24, .540, 97)], .024, 9)
for i in range(3): b.pipe('copper', [(1.24+.016*i, .510, 212+i), (1.27+.020*i, .558+.004*i, 204+i), (1.40, .562+.004*i, 194+i*3), (1.53-.020*i, .558+.004*i, 204+i), (1.56-.016*i, .490, 212+i)], .007, 6)
# along the top and left: controls and long lines
for a, r, s1, k in ((92.5, .0125, 3.10, 'white'), (88.5, .0085, 3.30, 'copper'), (85.5, .0065, 3.72, 'blue')): b.pipe(k, [(.33, .520, a), (.42, .600, a), (s1-.12, .600, a), (s1, .550, a)], r, 7)
for s in (.62, 1.215, 1.755, 2.115, 2.58, 2.995): b.box('iron', s, .585, 89, (.10, .05, .014), .003)
b.box('black', 1.95, .580, 72, (.15, .085, .17), .012); b.box('white', 1.95, .6225, 72, (.07, .003, .05), .001); b.pipe('orange', [(2.03, .590, 72), (2.20, .592, 71), (2.29, .575, 63), (2.30, .545, 60)], .010); b.pipe('orange', [(2.03, .592, 76), (2.14, .596, 84), (2.27, .592, 104), (2.30, .545, 128)], .010)
b.box('black', .60, .585, 40, (.20, .12, .25), .014); b.box('cast', .60, .652, 40, (.15, .02, .19), .006)
for dy in (-5.2, 5.2):
    for ds in (-.075, .075): b.cyl('white', .60+ds, .664, 40+dy, .008, .008, 'out', 6, bev=.002)
b.box('cast', .84, .578, 60, (.13, .09, .13), .010); b.cyl('red', .84, .632, 60, .020, .02, 'out', 10)
b.cyl('white', .67, .592, 10, .043, .44, 'along', 16); b.cyl('iron', .49, .592, 10, .047, .04, 'along', 16); b.cyl('iron', .85, .592, 10, .047, .04, 'along', 16)
for i, (a, r) in enumerate(((-8, .015), (-13, .0105), (-18, .0105))):      # afterburner fuel, all the way back to the spray rings
    b.pipe(('white', 'copper', 'iron')[i], [(.84+.05*i, .600, -62+i*3), (.86, .625, -44+i*3), (1.02, .600, a), (3.00, .602, a+3), (3.60, .600, a+4-i*2), (3.85 if i != 1 else 4.01, .566, a+7)], r, 7)
b.pipe('iron', [(.90, .594, 14), (1.05, .594, 18), (1.24, .590, 21), (1.32, .500, 24)], .013); b.pipe('iron', [(.44, .592, 8), (.33, .605, 0), (.32, .635, -34), (.36, .610, -62)], .013); b.pipe('copper', [(.72, .590, 32), (.90, .596, 22), (1.60, .592, 6), (1.98, .545, 5)], .0095)
b.pipe('iron', [(1.37, .490, 38), (1.37, .590, 38), (1.66, .594, 48), (2.20, .594, 59), (3.05, .594, 60), (3.35, .545, 60)], .020, 9)
# gearbox underneath and what it drives
flat(b, 'cast', 0, -.632, .270, (.54, .19, .46), .022); flat(b, 'cast', 0, -.550, .270, (.36, .12, .40), .012); flat(b, 'cast', 0, -.655, .030, (.40, .17, .05), .012); flat(b, 'cast', 0, -.625, .870, (.50, .17, .72), .020, .3); flat(b, 'cast', 0, -.530, .870, (.30, .11, .60), .010)
for s in (.512, .620, .880, 1.200): flat(b, 'alu', 0, -.625, s, (.516, .182, .016), .004)
can(b, 'white', .115, -.655, -.030, .010, .072, 20); can(b, 'iron', .115, -.655, -.075, -.025, .054, 16); can(b, 'steel', .115, -.655, -.100, -.07, .028, 12)      # starter pad
can(b, 'black', -.125, -.650, -.020, .010, .060, 18); can(b, 'red', -.125, -.650, -.036, -.018, .033, 12)
for x, y in ((-.215, -.60), (.215, -.60), (-.215, -.69), (.215, -.69)): can(b, 'brass', x, y, -.004, .010, .014, 8)
can(b, 'white', -.335, -.590, .33, .96, .055, 18); can(b, 'iron', -.335, -.590, .80, .87, .062, 18)      # filter
can(b, 'black', .330, -.600, .20, .64, .082, 20); can(b, 'brass', .330, -.600, .54, .56, .085, 20); can(b, 'iron', .320, -.590, .69, 1.06, .056, 16)      # generator, pump
for x, s in ((-.275, .45), (.275, .30), (-.285, .82), (.285, .82)): flat(b, 'cast', x, -.600, s, (.09, .07, .08), .008)
for x, s, r, k in ((-.120, .70, .058, 'iron'), (.110, .95, .048, 'brass'), (.02, .27, .040, 'white')): drop(b, k, x, -.735, s, r, .07)
for x0, s, w, l, y in ((-.005, .270, .42, .36, -.729), (-.010, .72, .40, .30, -.712), (-.010, 1.07, .40, .24, -.712)):      # cover plates
    flat(b, 'steel', x0, y, s, (w, .014, l), .004)
    for i in range(-2, 3):
        for j in range(-2, 3):
            if max(abs(i), abs(j)) == 2: f = b.frame(0, 0, 270); f.translation = V((x0+w*.22*i, y-.006, z0-s-l*.21*j)); peg(b, 'brass', f, .012, .008, .012)
flat(b, 'black', .040, -.580, 1.400, (.26, .13, .23), .016); can(b, 'white', -.160, -.585, 1.26, 1.62, .050, 16); can(b, 'iron', -.040, -.655, 1.22, 1.30, .048, 14)
for x, y, r in ((.080, -.590, .034), (-.085, -.588, .027)): line(b, 'white', [(x, y+.04, 1.48), (x, y, 1.75), (x*1.3, y-.008, 2.55), (x*1.1, y-.020, 3.05), (x*.8, y, 3.70), (x*.8, y+.05, 3.88)], r, 10)      # wrapped ducts running back
line(b, 'iron', [(-.335, -.555, .90), (-.375, -.460, 1.12), (-.330, -.480, 1.80), (-.245, -.555, 3.00), (-.235, -.545, 4.00), (-.22, -.50, 4.03)], .014, 7)
line(b, 'black', [(.110, -.755, .94), (.260, -.750, 1.05), (.290, -.620, 1.30), (.245, -.550, 1.90), (.22, -.49, 2.02)], .016, 8); line(b, 'black', [(-.120, -.770, .70), (-.290, -.755, .73), (-.335, -.640, .75)], .014, 8); line(b, 'copper', [(.330, -.670, .30), (.260, -.775, .28), (.02, -.775, .27)], .010, 7)
# mounting rail along the top
for s, r in ((1.215, .515), (2.115, .555), (3.256, .572)):
    for a in (79, 101): b.pipe('iron', [(s, r, a), (s, .715, 90+(a-90)*.22)], .016, 8, 1)
    b.box('iron', s, .716, 90, (.11, .036, .08), .008)
b.box('steel', 2.235, .741, 90, (.075, .022, 2.35), .006)

# ================ shown with the cowl
t = Mesh(L)
FX, EX, RX = -.90, 5.045, 3.02                                    # front, back end, red turbine line
QX = [FX, -.30, .30, 1.30, 2.30, 3.40, 4.30, EX]
QW, QT, QB = [.625, .672, .712, .722, .710, .695, .688, .684], [.625, .690, .742, .748, .746, .735, .708, .686], [.625, .705, .792, .806, .782, .735, .702, .684]      # half width, up, down
QN = [2, 2.12, 2.30, 2.34, 2.30, 2.15, 2.03, 2]
def skin(x, a, d=0): return x, oval(a, curve(QX, QW, x), curve(QX, QT if a % 360 < 180 else QB, x), curve(QX, QN, x))+d
S = [(FX, .28, 8, 0), (.28, 1.78, 6, .37), (1.78, 3.40, 6, .12), (3.40, EX, 8, .6)]
for i, (p, q, n, u) in enumerate(S):
    t.loft('paint', skin, span(p+(.006 if i else .010), q-(.006 if i < 3 else .004), n), uo=u, seg=72)
    if i: t.loft('dark', lambda x, a: skin(x, a, 0 if abs(x-p) > .0055 else -.010), [p-.006, p-.005, p+.005, p+.006], seg=72)       # panel seams
t.lathe('alu', [(FX+.020, .570), (FX+.003, .578), (FX, .586), (FX, .617), (FX+.003, .622), (FX+.010, skin(FX+.010, 0)[1])], 72, v=(.1, .9)); t.bolts(FX, .602, 48, .007, 'white', 0, .004)      # front ring
t.lathe('alu', [(.004, .507), (-.25, .515), (-.60, .545), (FX+.020, .570)], 56, v=(.95, .05))                                                # air duct
for x in (-.62, -.32): t.lathe('dark', [(x+.004, curve([FX, -.60, -.25, .004], [.572, .545, .515, .507], x)-.0012), (x-.004, curve([FX, -.60, -.25, .004], [.572, .545, .515, .507], x)-.0012)], 56)      # joints in the duct
t.lathe('alu', [(EX-.004, skin(EX, 0)[1]), (EX, .682), (EX, .676), (EX-.004, .673)], 72, v=(.1, .3)); t.lathe('dark', [(EX-.004, .673), (EX-.10, .668), (EX-.10, .560)], 60)      # back edge and the gap round the nozzle
red = [t.sw('red', *k) for k in ((.3, .3), (.3, .7), (.7, .7), (.7, .3))]
for j in range(72):                                               # red line painted round the turbine
    f = lambda x, a: t.p(*skin(x, a, .0015), a); t.quad([f(RX, 5*j), f(RX+.034, 5*j), f(RX+.034, 5*j+5), f(RX, 5*j+5)], red)
def scoop(m, x, r, a, k=1., band='paint'):
    g = bmesh.new(); q = [g.verts.new(V(p)*k) for p in ((-.040, -.01, .05), (.040, -.01, .05), (.030, .036, .042), (-.030, .036, .042), (0, -.020, -.12))]
    for n in ((0, 1, 2, 3), (1, 0, 4), (2, 1, 4), (3, 2, 4), (0, 3, 4)): g.faces.new([q[j] for j in n])
    bmesh.ops.recalc_face_normals(g, faces=g.faces); m.add(g, band, m.frame(x, r, a), .2); m.box('black', x-.052*k, r+.014*k, a, (.050*k, .024*k, .004), .001)
for side in (0, 180):
    f = lambda a: a if side == 0 else 180-a
    for x, a in ((3.60, 36), (3.60, 26), (2.05, 42)): scoop(t, x, skin(x, f(a))[1], f(a), 1.5)                                        # cooling scoops
    for x in span(.40, 3.28, 9): peg(t, 'iron', t.frame(x, skin(x, f(-28))[1]-.002, f(-28)), .050, .007, .020)                               # catches of the engine doors
    for x0, x1 in ((.292, 1.768), (1.792, 3.388)):                                                                                    # edge of the doors under the engine
        for i in range(8):
            xa, xb = x0+(x1-x0)*i/8, x0+(x1-x0)*(i+1)/8; w = .28; q = [t.p(*skin(xa, f(-24), .0012), f(-24)-w), t.p(*skin(xb, f(-24), .0012), f(-24)-w), t.p(*skin(xb, f(-24), .0012), f(-24)+w), t.p(*skin(xa, f(-24), .0012), f(-24)+w)]; t.quad(q, [t.sw('black', *k) for k in ((.3, .3), (.3, .7), (.7, .7), (.7, .3))])
    t.box('white', 2.72, skin(2.72, f(8))[1], f(8), (.12, .008, .16), .003); t.box('black', 2.72, skin(2.72, f(8))[1]+.005, f(8), (.05, .004, .014), .001)      # small hatch ahead of the red line
for i in range(8):
    x0, x1 = .292+(3.388-.292)*i/8, .292+(3.388-.292)*(i+1)/8; w = .22; t.quad([t.p(*skin(x0, 270, .0012), 270-w), t.p(*skin(x1, 270, .0012), 270-w), t.p(*skin(x1, 270, .0012), 270+w), t.p(*skin(x0, 270, .0012), 270+w)], [t.sw('black', *k) for k in ((.3, .3), (.3, .7), (.7, .7), (.7, .3))])      # where the doors meet
for x, a in ((.62, 266), (1.10, 274), (2.45, 266), (3.72, 272)): t.cyl('iron', x, skin(x, a)[1], a, .018, .03, 'out', 10, bev=.004)      # drains
for a in ring(24, 7.5): peg(t, 'iron', t.frame(EX-.030, skin(EX-.03, a)[1]-.001, a), .022, .004, .030)                                     # clips round the back edge

# ================ shown with the XB-70 cowl: one engine's share of the bay under the Valkyrie's wing
# A square slice, 1.5 m wide with flat sides, so that slices set side by side make one bay. As on the aircraft: a white deck that reaches back over
# the nozzle and ends in a drilled strip, a bare metal belly that stops short of it, and dark, open structure round the nozzles.
e = Mesh(L)
HW, UP, DN, BE, DE, BW, LIP = .75, .75, -.70, 4.98, 5.88, 4.80, .03      # half width, deck, belly, back end of belly and of deck, bulkhead, rim of the mouth
def face(m, sw, q, n, uv=None):                                   # flat quad turned to look along n; q = [(across, up, station)]
    P = [V((x, y, z0-s)) for x, y, s in q]; uv = uv or [m.sw(sw, *k) for k in ((.3, .3), (.3, .7), (.7, .7), (.7, .3))]
    if (P[1]-P[0]).cross(P[2]-P[0]).dot(V(n)) < 0: P, uv = P[::-1], uv[::-1]
    m.quad(P, uv)
def panel(m, band, q, n, u, v): face(m, None, q, n, [(u[0], m.bv(band, v[0])), (u[0], m.bv(band, v[1])), (u[1], m.bv(band, v[1])), (u[1], m.bv(band, v[0]))])
G, PM = .004, .23                                                 # half a panel gap; turns of the texture for each metre
for i, (p, q, u) in enumerate(((FX, .28, 0), (.28, 1.78, .37), (1.78, 3.40, .12), (3.40, BE, .6))):
    s0, s1 = p+(G if i else 0), q-(G if i < 3 else 0); w = 2*HW*PM; hi = (UP-DN)*PM
    panel(e, 'paint', [(-HW, UP, s0), (-HW, UP, s1), (HW, UP, s1), (HW, UP, s0)], (0, 1, 0), (u, u+w), (0, 1))
    panel(e, 'steel', [(-HW, DN, s0), (-HW, DN, s1), (HW, DN, s1), (HW, DN, s0)], (0, -1, 0), (u, u+w), (.05, .95))
    for x, d in ((-HW, .35), (HW, .69)): panel(e, 'paint', [(x, DN, s0), (x, DN, s1), (x, UP, s1), (x, UP, s0)], (x, 0, 0), (u+d, u+d+hi), (0, 1))
    if i:                                                         # seams
        for x0, y0, x1, y1, n in ((-HW, UP, HW, UP, (0, 1)), (-HW, DN, HW, DN, (0, -1)), (-HW, DN, -HW, UP, (-1, 0)), (HW, DN, HW, UP, (1, 0))): x0, x1, y0, y1 = (k-.003*o for k, o in ((x0, n[0]), (x1, n[0]), (y0, n[1]), (y1, n[1]))); face(e, 'black', [(x0, y0, p-G), (x0, y0, p+G), (x1, y1, p+G), (x1, y1, p-G)], (*n, 0))
# the mouth: square, turning round on the way to the engine
box_r = lambda a: min((HW-LIP)/max(abs(cos(rad(a))), 1e-9), ((UP if sin(rad(a)) > 0 else -DN)-LIP)/max(abs(sin(rad(a))), 1e-9))
cu, cd = (math.degrees(math.atan2(k-LIP, HW-LIP)) for k in (UP, -DN)); QA = sorted({*range(0, 360, 5), cu, 180-cu, 180+cd, 360-cd})+[360]
def duct(x, a): k = min(1, (x-FX)/(-.06-FX)); k = k*k*(3-2*k); return x, box_r(a)*(1-k)+.507*k
XS = [.004, -.06]+span(-.13, FX, 11)
for i in range(len(XS)-1):
    v = [e.bv('alu', .95-.9*k/(len(XS)-1)) for k in (i, i+1)]
    for a0, a1 in zip(QA, QA[1:]): e.quad([e.p(*duct(XS[i], a0), a0), e.p(*duct(XS[i+1], a0), a0), e.p(*duct(XS[i+1], a1), a1), e.p(*duct(XS[i], a1), a1)], [(a0/360, v[0]), (a0/360, v[1]), (a1/360, v[1]), (a1/360, v[0])])
rect = lambda d: [(-HW+d, DN+d), (HW-d, DN+d), (HW-d, UP-d), (-HW+d, UP-d)]
for i in range(4): (o0, o1), (i0, i1) = ((r[i], r[(i+1) % 4]) for r in (rect(0), rect(LIP))); panel(e, 'alu', [(*o0, FX), (*i0, FX), (*i1, FX), (*o1, FX)], (0, 0, 1), (0, .3), (.2, .5))
# back end: bulkhead, open bay, deck over the nozzle
for a0, a1 in zip(QA, QA[1:]):
    f = lambda a: ((r := box_r(a))*cos(rad(a)), r*sin(rad(a)), BW); g = lambda a: (.56*cos(rad(a)), .56*sin(rad(a)), BW); face(e, 'black', [g(a0), f(a0), f(a1), g(a1)], (0, 0, -1))
e.lathe('dark', [(BW, .56), (5.0, .56)], 40)
IW, UN, UE = HW-.03, .692, .700                                   # inside of the walls, underside of the deck in front and at its edge
for x in (-IW, IW): face(e, 'black', [(x, DN+.012, BW), (x, DN+.012, BE), (x, UN, BE), (x, UN, BW)], (-x, 0, 0)); face(e, 'iron', [(x, DN, BE), (x, UN, BE), (x/IW*HW, UN, BE), (x/IW*HW, DN, BE)], (0, 0, -1))
face(e, 'black', [(-IW, DN+.012, BW), (-IW, DN+.012, BE), (IW, DN+.012, BE), (IW, DN+.012, BW)], (0, 1, 0)); face(e, 'iron', [(-IW, DN, BE), (-IW, DN+.012, BE), (IW, DN+.012, BE), (IW, DN, BE)], (0, 0, -1))
panel(e, 'paint', [(-HW, UP, BE), (-HW, UP, DE), (HW, UP, DE), (HW, UP, BE)], (0, 1, 0), (.6, .6+2*HW*PM), (.42, .60))
panel(e, 'dark', [(-HW, UN, BW), (-HW, UE, DE), (HW, UE, DE), (HW, UN, BW)], (0, -1, 0), (0, .5), (.1, .9))
for x in (-HW, HW): face(e, 'white', [(x, UN, BE), (x, UE, DE), (x, UP, DE), (x, UP, BE)], (x, 0, 0))
panel(e, 'alu', [(-HW, UE, DE), (-HW, UP, DE), (HW, UP, DE), (HW, UE, DE)], (0, 0, -1), (0, .5), (.2, .4))
for i in range(25):                                               # holes in the strip
    x, y = -HW+.06*(i+.5), (UE+UP)/2; q = [(x+.013*cos(k), y+.013*sin(k), DE+.0015) for k in (math.pi*j/4 for j in range(8))]; [face(e, 'black', [q[0], q[j], q[j+1], q[j+2]], (0, 0, -1)) for j in (1, 3, 5)]
for s in (5.60, 5.74): flat(e, 'iron', 0, UE-.004, s, (2*HW-.004, .016, .014), .002)      # ribs under the deck, behind the widest part of the nozzle
for x in (-.60, -.45, .45, .60): flat(e, 'iron', x, UE-.010, 5.44, (.012, .026, .84), .002)
for x in (-1, 1):                                                 # braces from the walls up to the deck
    line(e, 'iron', [(x*.728, .28, BE-.02), (x*.728, .690, 5.62)], .011, 6); flat(e, 'iron', x*.728, .275, BE, (.036, .06, .03), .004); flat(e, 'white', x*.735, -.42, BE+.004, (.026, .53, .022), .003)
flat(e, 'iron', 0, -.690, BE+.035, (.13, .030, .10), .006); can(e, 'brass', 0, -.692, BE+.075, BE+.105, .016, 10)      # roller the engine slides out on
# belly: engine doors with their catches, and slots that let cooling air out
bl = lambda x0, x1, s0, s1, k='black', h=.0012: face(e, k, [(x0, DN-h, s0), (x0, DN-h, s1), (x1, DN-h, s1), (x1, DN-h, s0)], (0, -1, 0))
for s0, s1 in ((.30, 1.76), (1.80, 3.38)):
    for x in (-.66, 0, .66): bl(x-.003, x+.003, s0, s1)
    for s in (s0, s1-.006): bl(-.66, .66, s, s+.006)
    for s in span(s0+.15, s1-.15, 4):
        for x in (-.635, .635): bl(x-.012, x+.012, s-.035, s+.035, 'iron', .002)
for s in (3.75, 4.15, 4.55):
    for x in (-.51, -.17, .17, .51): bl(x-.11, x+.11, s-.022, s+.022)

# ================ shown with the NB-58A pod: the test pod that hung under a B-58 Hustler, after photos of 55-0662
# Bare metal and round, with a square intake cut off at a slant: the flat roof reaches furthest forward and the sides sweep back to a rounded lower lip.
# The mesh is called StraightCowl because the recolour patch knows that name.
d9 = Mesh(L)
LO, TIP, MW, MT, MB, MC = -.80, -1.70, .49, .51, -.42, .17         # lower lip, roof edge, half width, roof, floor, floor corners
PX = [-.45, .05, .55, 1.00, 2.70, 3.50, 4.30, EX]
PW, PT, PB = [.690, .725, .750, .760, .760, .738, .706, .684], [.690, .728, .752, .760, .760, .738, .706, .684], [.700, .750, .782, .794, .794, .760, .714, .684]
def mouth(a, d=0.):                                               # distance from the centre line to the edge of the intake at one angle
    k, v = abs(cos(rad(a))), sin(rad(a)); w, up, dn, q = MW-d, MT-d, -MB-d, MC-d; r = min(w/max(k, 1e-9), (up if v > 0 else dn)/max(abs(v), 1e-9))
    if v < 0 and k*r > w-q and -v*r > dn-q: B = k*(w-q)-v*(dn-q); r = B+math.sqrt(B*B-(w-q)**2-(dn-q)**2+q*q)
    return r
def lip(a): return LO+(TIP-LO)*max(0, min(1, (mouth(a)*sin(rad(a))-(MB+MC))/(MT-MB-MC)))
ease = lambda k: (lambda k: k*k*(3-2*k))(max(0, min(1, k)))
def pod(x, a, d=0):
    y = max(x, PX[0]); r = oval(a, curve(PX, PW, y), curve(PX, PT if a % 360 < 180 else PB, y), 2); k = max(0, min(1, (.02-x)/(.02-lip(a))))**1.7; return x, r+(mouth(a)-r)*k+d      # bulges out all the way to the edge
co, cl = math.degrees(math.atan2(MT, MW)), math.degrees(math.atan2(-MB-MC, MW)); PA = sorted({*range(0, 360, 5), co, 180-co, 360-cl, 180+cl})+[360]
def wrap(m, band, fn, n, v, uo=0., rep=1., back=False):           # skin with ends that follow the slant: fn(t, a) gives (x, r)
    for i in range(n):
        for a0, a1 in zip(PA, PA[1:]):
            q = [(i/n, a0), ((i+1)/n, a0), ((i+1)/n, a1), (i/n, a1)]; P = [m.p(*fn(t, a), a) for t, a in q]; uv = [(uo+rep*a/360, m.bv(band, v[0]+(v[1]-v[0])*t)) for t, a in q]; m.quad(P[::-1] if back else P, uv[::-1] if back else uv)
wrap(d9, 'steel', lambda t, a: pod(lip(a)+(-.036-lip(a))*t, a), 14, (0, 1), .15, 1.05)
wrap(d9, 'alu', lambda t, a: (lip(a), mouth(a)-.014*t), 1, (.3, .4), back=True)                                                       # edge of the lip
def pipe_in(t, a): x = lip(a)+(.004-lip(a))*t; k = ease((x-LO)/(-.06-LO)); return x, (mouth(a)-.014)*(1-k)+.507*k
wrap(d9, 'alu', pipe_in, 14, (.05, .95), .4, back=True)
for x0, x1, n, u in ((.064, 1.00, 4, .37), (1.00, 2.45, 3, .12), (2.45, 3.60, 4, .6), (3.60, 4.42, 4, .85)):
    d9.loft('steel', pod, span(x0+(.004 if x0 > .1 else 0), x1-.004, n), v=(.03, .97), uo=u, seg=72); d9.loft('dark', lambda x, a: pod(x, a, 0 if abs(x-x1) > .0035 else -.008), [x1-.004, x1-.003, x1+.003, x1+.004], seg=72)
d9.loft('blade', pod, span(4.424, EX-.004, 4), v=(.05, .95), seg=72)                                                                  # dark, heat-stained tail
d9.lathe('alu', [(EX-.004, .684), (EX, .682), (EX, .676), (EX-.004, .673)], 72, v=(.1, .3)); d9.lathe('dark', [(EX-.004, .673), (EX-.10, .668), (EX-.10, .560)], 60)
def patch(sw, x0, x1, a0, a1, off, nx=1, na=1):                   # flat marking that follows the skin
    uv = [d9.sw(sw, *k) for k in ((.3, .3), (.3, .7), (.7, .7), (.7, .3))]
    for i in range(nx):
        for j in range(na):
            xs, an = (x0+(x1-x0)*i/nx, x0+(x1-x0)*(i+1)/nx), (a0+(a1-a0)*j/na, a0+(a1-a0)*(j+1)/na); d9.quad([d9.p(*pod(x, a, off), a) for x, a in ((xs[0], an[0]), (xs[1], an[0]), (xs[1], an[1]), (xs[0], an[1]))], uv)
d9.loft('cast', lambda x, a: pod(x, a, .004 if abs(x-.014) < .049 else -.002), [-.036, -.0345, .0625, .064], v=(.1, .5), seg=72)      # riveted strap behind the intake
for a in ring(48, 3):
    for x in (-.012, .040): peg(d9, 'iron', d9.frame(x, pod(x, a)[1]+.003, a), .012, .005, .012, False)
GLYPH = {'J': ((3, 0, 4, 7), (0, 0, 3, 1), (0, 1, 1, 2.4), (2, 6, 3, 7)), '-': ((.3, 3, 2.2, 4),), '9': ((0, 0, 4, 1), (3, 1, 4, 7), (0, 6, 3, 7), (0, 3, 1, 6), (1, 3, 3, 4)), '3': ((0, 0, 4, 1), (3, 1, 4, 7), (0, 6, 3, 7), (1, 3, 3, 4))}
for side in (0, 180):                                             # markings, scoops and hatches on both sides
    m1 = lambda a: a if side == 0 else 180-a
    def mark(sw, x0, x1, a0, a1, off, nx=1, na=1): q = sorted((m1(a0), m1(a1))); patch(sw, x0, x1, *q, off, nx, na)
    mark('black', 1.12, 2.18, -14, 30, .002, 4, 12); U, wd = .052, .16
    for ch in 'J-93':
        for u0, v0, u1, v1 in GLYPH[ch]:
            x0, x1 = (1.12+wd+u*U if side == 0 else 2.18-wd-u*U for u in (u0, u1)); mark('white', *sorted((x0, x1)), *(8+math.degrees((v-3.5)*U/.765) for v in (v0, v1)), .004, 1, max(1, round((v1-v0)*.9)))      # the word reads towards the tail on one side and the nose on the other
        wd += U*(2.5 if ch == '-' else 5)
    for x in (.24, .46, .68): scoop(d9, x, pod(x, m1(50))[1], m1(50), 1.5, 'steel')                                                    # three cooling scoops on each shoulder
    for x, a, k in ((2.62, -12, 'white'), (4.62, -4, 'orange')): mark(k, x-.055, x+.055, a-5.5, a+5.5, .002, 1, 3); mark('black', x-.030, x+.030, a-3, a+3, .004, 1, 2)
    for x0, x1 in ((.12, .99), (1.01, 2.44), (2.46, 3.59)): mark('black', x0, x1, -32.2, -31.8, .0015, 3)                              # edge of the engine doors
    for x in span(1.20, 3.40, 8): peg(d9, 'iron', d9.frame(x, pod(x, m1(-34))[1]-.002, m1(-34)), .050, .007, .020)
for x in (.95, 3.05): d9.box('iron', x, pod(x, 90)[1]+.004, 90, (.20, .03, .30), .008)                                                   # hooks that held it to the bomber
for i in range(12): face(d9, 'brass', [(x, MT-.017, -1.02+q) for x, q in ((-.42+.07*i+.004, 0), (-.42+.07*i+.004, .07), (-.42+.07*i+.066, .07), (-.42+.07*i+.066, 0))], (0, -1, 0))      # bleed strip in the roof of the intake

for m, n in ((c, 'Core'), (b, 'Bare'), (t, 'Cowl'), (e, 'AltCowl'), (d9, 'StraightCowl')): O = m.obj(n, mat, root); print(n, len(O.data.polygons), 'tris'); globals()[n] = O
O = h.obj('HotTailpipe', glow, nozzle); print('HotTailpipe', len(O.data.polygons), 'tris'); print('flaps', sum(len(bpy.data.objects[n].data.polygons) for n, *_ in flaps), 'tris')
# attachment surfaces: one set for each look, and the nozzle, which every look has
for i, p in enumerate(([(0, .546), (.30, .546), (1.78, .536)], [(1.78, .50), (2.10, .562), (3.00, .580), (3.61, .578)], [(3.61, .570), (4.00, .576), (4.97, .600)])): hull(Bare, f'BareHull{i+1}', p, L)
box8 = lambda x0, x1, y0, y1, s0, s1: [V((x, y, z0-s)) for x in (x0, x1) for y in (y0, y1) for s in (s0, s1)]
hull(Bare, 'BareHull4', box8(-.036, .036, .56, .752, 1.06, 3.41), L); hull(Bare, 'BareHull5', [b.p(s, r, a) for s in (.235, 1.068) for r in (.53, .640) for a in range(97, 172, 12)]+[b.p(s, .640, 171) for s in (.235, 1.068)], L)
hull(Bare, 'BareHull6', box8(-.39, .41, -.70, -.48, .02, 1.23)+box8(-.24, .24, -.735, -.6, .02, 1.23), L)
for i, st in enumerate(((FX, -.30, .28), (.28, .80, 1.30, 1.78), (1.78, 2.30, 3.40), (3.40, 4.30, EX))): hull(Cowl, f'CowlHull{i+1}', [t.p(*skin(x, a), a) for x in st for a in range(0, 360, 18)], L)
hull(AltCowl, 'AltHull1', box8(-HW, HW, DN, UP, FX, 1.78), L); hull(AltCowl, 'AltHull2', box8(-HW, HW, DN, UP, 1.78, BE), L); hull(AltCowl, 'AltHull3', box8(-HW, HW, UN, UP, BE, DE), L)
hull(StraightCowl, 'StraightHull1', [d9.p(lip(a), mouth(a), a) for a in PA[:-1] if a % 15 == 0 or a % 5]+[d9.p(*pod(LO, a), a) for a in range(0, 360, 15)], L)
for i, st in enumerate(((LO, -.40, .0, .55), (.55, 1.0, 1.78), (1.78, 2.7, 3.4), (3.4, 4.3, EX))): hull(StraightCowl, f'StraightHull{i+2}', [d9.p(*pod(x, a), a) for x in st for a in range(0, 360, 18)], L)
hull(Core, 'NozzleHull', [(4.97, .620), (5.12, .668), (5.35, .664), (5.99, .565)], L)
empty('flamePoint', (0, 0, z0-5.30), -90, root)                   # just behind the throat, where the afterburner flame starts
finish(root, L, OUT+'/yj93.mu')

# ================ the clips: the Blender add-on can't write these, so they go into the finished file
from io_object_mu.mu import Mu, MuAnimation, MuClip, MuCurve, MuKey
KEYS = [0, .25, .5, .75, 1]
def track(clip, path, prop, typ, vals):
    q = MuCurve(); q.path, q.property, q.type, q.wrapMode, q.keys = path, prop, typ, (8, 8), []; d = [(w-v)*4 for v, w in zip(vals, vals[1:])]
    for i, (k, v) in enumerate(zip(KEYS, vals)): e = MuKey(); e.time, e.value, e.tangent, e.tangentMode = k, v, (d[max(i-1, 0)], d[min(i, 3)]), 10; q.keys.append(e)
    clip.curves.append(q)
def clip(name): q = MuClip(); q.name, q.lbCenter, q.lbSize, q.wrapMode = name, (0., 0., 0.), (0., 0., 0.), 8; return q
def unity(mt):                                                    # Blender place -> Unity's own numbers
    l, q, _ = mt.decompose(); q = -q if q.w < 0 else q; return (l.x, l.z, l.y), (-q.x, -q.z, -q.y, q.w)
mu = Mu().read(OUT+'/yj93.mu'); node = next(o for o in mu.obj.children if o.transform.name == 'Nozzle'); names = {o.transform.name for o in node.children}
def weld(m):                                                      # join corners that differ only in tangent (on the plain color swatches its side doesn't matter): the add-on splits those, which put Bare over the limit
    new, idx, T = {}, [], []
    for k, (v, n, u, t) in enumerate(zip(m.verts, m.normals, m.uvs, m.tangents)):
        key = (*(round(q, 5) for q in v), *(round(q, 2) for q in n), *(round(q, 4) for q in u[:2]), t[3] > 0 or u[1] < .0625); i = new.setdefault(key, len(new)); idx.append(i)
        if i == len(T): T.append([k, V(t[:3]), t[3]])
        else: T[i][1] += V(t[:3])
    m.verts, m.normals, m.uvs = ([q[k] for k, _, _ in T] for q in (m.verts, m.normals, m.uvs)); m.tangents = [(*(t.normalized() if t.length > .1 else V((1, 0, 0))), w) for _, t, w in T]
    m.submeshes = [[tuple(idx[i] for i in f) for f in g] for g in m.submeshes]; assert len(m.verts) < 65000, len(m.verts)
for o in mu.obj.children+node.children:
    if hasattr(o, 'shared_mesh'): n0 = len(o.shared_mesh.verts); weld(o.shared_mesh); print(o.transform.name, n0, '->', len(o.shared_mesh.verts), 'points') if n0 > 1000 else None
an = MuAnimation()
for name, fn in (('YJ93NozzleDry', DRY), ('YJ93NozzleWet', WET)):
    k = clip(name)
    for path, key, i in flaps:
        assert path in names; P = [unity(place(key, i, fn(s))) for s in KEYS]
        for j in range(1, 5):                                     # keep each turn the short way round
            if sum(u*v for u, v in zip(P[j-1][1], P[j][1])) < 0: P[j] = (P[j][0], tuple(-u for u in P[j][1]))
        if key == 'inner': [track(k, path, 'm_LocalPosition.'+n, 0, [q[0][j] for q in P]) for j, n in enumerate('xyz')]
        for j, n in enumerate('xyzw'): track(k, path, 'm_LocalRotation.'+n, 0, [q[1][j] for q in P])
    an.clips.append(k)
k = clip('YJ93Heat')
for path in sorted(n for n in names if n.startswith('Hot')):
    for n, v in (('r', 1.), ('g', .80), ('b', .62), ('a', 1.)): track(k, path, '_EmissiveColor.'+n, 1, [v*s for s in KEYS])
an.clips.append(k); an.clip, an.autoPlay = 'YJ93NozzleDry', 0; node.animation = an; mu.write(OUT+'/yj93.mu')

# ================ the glow picture: hottest where the heat band is burnt, nothing outside the bands the hot parts use
import numpy as np
from PIL import Image
n = 512; y, x = np.mgrid[0:n, 0:n]; Y = (y+.5)*SIZE/n; rng = np.random.default_rng(93)
def noise(cx, cy):                                                # smooth and seamless from side to side
    g = rng.random((cy+1, cx)); fx, fy = x*cx/n, y*cy/n; i, j = fx.astype(int), fy.astype(int); u, v = fx-i, fy-j; u, v = u*u*(3-2*u), v*v*(3-2*v); i1 = (i+1) % cx; i %= cx
    return (g[j, i]*(1-u)+g[j, i1]*u)*(1-v)+(g[j+1, i]*(1-u)+g[j+1, i1]*u)*v
q0, q1 = BANDS['heat']; k = np.clip((Y-q0)/(q1-q0), 0, 1); a = np.where((Y > q0) & (Y < q1), k**1.3*(.72+.42*noise(64, 24)*.6+.42*noise(16, 40)*.4), 0)
a = np.where((Y > BANDS['dark'][0]) & (Y < BANDS['dark'][1]), .42, a); a = np.where((Y > BANDS['swatch'][0]), .30, a); a = np.clip(a, 0, 1)
rgb = np.dstack([np.clip(a*1.35, 0, 1), np.clip(a**1.6*.74, 0, 1), np.clip(a**3*.24, 0, 1)]); Image.fromarray((rgb*255).astype('u1'), 'RGB').save(OUT+'/kerbach_yj93_glow.png')
print('FINISHED yj93')
