"""Jet engines of the late 1940s and 1950s, one builder for all of them. Usage: python jets50.py OUTDIR [rd45f vk1f j47 avon welland]
Writes <engine>.mu, and <engine>.cfg from jets50_cfg.py. Measurements are metres, x = distance behind the engine's own front face.
rd45f, vk1f   nine cans round a two-sided centrifugal compressor: derwent5.py's engine stretched to the Nene's size (the Derwent V was a small Nene)
welland       ten reverse-flow cans: j31.py's engine (both come from Whittle's W.2B) in the Derwent's Meteor nacelle
j47, avon     axial engines, built here by axial()
The other cowls are the rear fuselages of the MiG-15, MiG-17F, F-86D and Hunter without fin and tailplanes. TAILS holds their sections, measured off
scale drawings: the first one is also the rear end of the cockpit that belongs to it (cockpits.py uses section()), so the two meet without a step.
vk1f and j47 have an afterburner: petals that open, clips and glow as in yj93.py, whose glow picture they share."""
import sys, os
from jetkit import *
from bands import SIZE, BANDS
HERE = os.path.dirname(os.path.abspath(__file__))
sin, cos, rad = math.sin, math.cos, math.radians
def span(a, b, n): return [a+(b-a)*i/n for i in range(n+1)]
def ring(n, a0=0): return [a0+360*k/n for k in range(n)]
def curve(X, R, x):                                               # smooth line through the stations
    n = len(X)-1; x = min(max(x, X[0]), X[-1]); i = max(0, min(n-1, sum(x >= q for q in X)-1)); h = X[i+1]-X[i]; t = (x-X[i])/h
    m = [(R[min(k+1, n)]-R[max(k-1, 0)])/(X[min(k+1, n)]-X[max(k-1, 0)])*h for k in (i, i+1)]
    return (2*t**3-3*t*t+1)*R[i]+(t**3-2*t*t+t)*m[0]+(3*t*t-2*t**3)*R[i+1]+(t**3-t*t)*m[1]

# ================ rear fuselages
# x0 = where the tail begins behind the aircraft's nose, front = the same place in the engine's own x
# rows = (behind the aircraft's nose, half width, top, bottom, height of the widest place, roundness above, below), heights from the jet pipe's centre line
# spine = (half width, height, from x, gone at x) of the fairing on top; seams = panel joints behind the nose; stretch = the part behind this x is so much longer
TAILS = dict(
 # MiG-15bis three-view, 67.2 px/m; the fuselage is round. Joint of the wing frame to jet pipe
 mig15=dict(x0=4.12, front=-.78, spine=None, seams=(4.86, 5.91, 6.78, 7.79),
  rows=((4.12, .725, .725, -.725, 0, 2, 2), (5.0, .715, .712, -.715, 0, 2, 2), (5.91, .650, .645, -.655, 0, 2, 2), (6.78, .570, .575, -.572, 0, 2, 2), (7.40, .468, .480, -.462, 0, 2, 2), (7.79, .378, .385, -.376, 0, 2, 2), (8.11, .303, .303, -.303, 0, 2, 2))),
 # the MiG-17F's longer tail for the VK-1F: the same front, 1.2 m more behind it, cut off where the afterburner's nozzle comes out. The length is my estimate
 mig17=dict(x0=4.12, front=-.78, spine=None, seams=(4.95, 5.90, 6.90, 7.95),
  rows=((4.12, .725, .725, -.725, 0, 2, 2), (5.1, .718, .716, -.718, 0, 2, 2), (6.2, .675, .675, -.675, 0, 2, 2), (7.3, .600, .600, -.600, 0, 2, 2), (8.3, .508, .508, -.508, 0, 2, 2), (9.0, .430, .430, -.430, 0, 2, 2), (9.32, .392, .392, -.392, 0, 2, 2))),
 # F-86D three-view, 92.7 px/m, sections C and D of a 1:72 sheet for the roundness; the pipe lies .16 m above the nose's centre line
 f86d=dict(x0=5.80, front=-.16, spine=None, seams=(6.75, 8.05, 9.35, 10.10),
  rows=((5.80, .716, .610, -1.090, -.22, 2.15, 3.1), (7.0, .718, .620, -1.040, -.20, 2.15, 3.1), (8.05, .700, .620, -.930, -.16, 2.15, 3.0), (9.35, .650, .600, -.775, -.10, 2.15, 2.7), (10.10, .605, .545, -.635, -.05, 2.1, 2.5), (10.70, .515, .465, -.500, -.02, 2.05, 2.2), (11.05, .435, .412, -.420, 0, 2, 2), (11.20, .398, .392, -.396, 0, 2, 2))),
 # Hunter F.6, Jumpei Temma's section sheet, 163.7 px/m; circles whose centre climbs .10 m towards the jet pipe
 hunter=dict(x0=7.00, front=-.30, spine=(.107, .131, 10.4, 11.9), seams=(8.03, 8.72, 9.88, 11.28, 12.66),
  rows=((7.00, .660, .565, -.755, -.095, 2, 2), (8.68, .640, .560, -.722, -.082, 2, 2), (9.88, .608, .548, -.668, -.060, 2, 2), (11.28, .564, .521, -.607, -.043, 2, 2), (12.66, .482, .452, -.512, -.030, 2, 2), (13.35, .375, .368, -.382, -.007, 2, 2), (13.72, .304, .304, -.304, 0, 2, 2))))
def section(tail, x, n=72, spine=True):
    """The skin at x (behind the aircraft's nose): n points (side, up), anticlockwise from the pilot's right as seen from behind; 90 degrees is the top."""
    T = TAILS[tail]; X = [r[0] for r in T['rows']]; W, U, D, C, P, Q = (curve(X, [r[k] for r in T['rows']], x) for k in range(1, 7)); o = []
    for j in range(n):
        a = 360*j/n
        if spine and T['spine'] and abs(a-90) < 30: d = abs(a-90); i = int(d//5); K = (0, 3, 6, 8.6, 9.6, 17, 30); a = 90+math.copysign(K[i]+(K[i+1]-K[i])*(d/5-i), a-90)      # more points where the narrow fairing is
        k, s = cos(rad(a)), sin(rad(a)); e = 2/(P if s > 0 else Q); o.append((W*math.copysign(abs(k)**e, k), C+(U-C if s > 0 else C-D)*math.copysign(abs(s)**e, s)))
    if spine and T['spine']:
        w, h, x1, x2 = T['spine']; f = max(0, min(1, (x2-x)/(x2-x1))); f = f*f*(3-2*f)
        foot = C+(U-C)*math.sqrt(1-(w/W)**2); o = [(y, max(z, foot+(U+h*f-foot)*math.sqrt(1-(y/w)**2))) if z > C and abs(y) < w and f > 0 else (y, z) for y, z in o]
    return o

class Skin(Mesh):
    def at(s, x, y, z): return V((y, z, s.L/2-x))
    def hull_(s, tail, xs, v, uo, n=72, band='paint', d=0., inner=False):
        """Skin over sections: xs are engine x. Paint runs round it by real length."""
        T = TAILS[tail]; back = T['x0']-T['front']; R = [grown(section(tail, x+back, n), d) for x in xs]
        q = R[0]; g = [0]
        for a, b in zip(q, q[1:]+q[:1]): g.append(g[-1]+math.dist(a, b))
        for i in range(len(xs)-1):
            v0, v1 = (s.bv(band, v[0]+(v[1]-v[0])*(xs[k]-xs[0])/(xs[-1]-xs[0])) for k in (i, i+1))
            for j in range(n):
                k = (j+1) % n; u0, u1 = uo+g[j]/g[-1], uo+g[j+1]/g[-1]; P = [s.at(xs[i], *R[i][j]), s.at(xs[i+1], *R[i+1][j]), s.at(xs[i+1], *R[i+1][k]), s.at(xs[i], *R[i][k])]
                U = [(u0, v0), (u0, v1), (u1, v1), (u1, v0)]; s.quad(P[::-1] if inner else P, U[::-1] if inner else U)
    def on(s, tail, x, a, h=0.):
        """A point on the skin at engine x and angle a from the pipe's centre line, h above it."""
        T = TAILS[tail]; q = section(tail, x+T['x0']-T['front'], 144); a = a % 360; best = min(q, key=lambda p: abs((math.degrees(math.atan2(p[1], p[0]))-a+180) % 360-180)); i = q.index(best)
        for p, w in ((q[i-1], best), (best, q[(i+1) % 144])):
            b0, b1 = (((math.degrees(math.atan2(k[1], k[0]))-a+180) % 360)-180 for k in (p, w))
            if b0 <= 0 <= b1 and b1 > b0: t = -b0/(b1-b0); best = (p[0]+(w[0]-p[0])*t, p[1]+(w[1]-p[1])*t)
        r = math.hypot(*best)+h; return s.p(x, r, a)
    def line(s, tail, pts, w=.006, sw='black', h=.0016):
        """Thin line on the skin through (x, angle): edges of doors and hatches."""
        uv = [s.sw(sw, *k) for k in ((.4, .4), (.6, .4), (.6, .6), (.4, .6))]
        for (x0, a0), (x1, a1) in zip(pts, pts[1:]):
            n = max(1, round(max(abs(x1-x0)/.3, abs(a1-a0)/6)))
            for i in range(n):
                (xa, aa), (xb, ab) = ((x0+(x1-x0)*t, a0+(a1-a0)*t) for t in (i/n, (i+1)/n)); d = V((xb-xa, rad(ab-aa)*.6)); d = d.normalized()*w/2; e = math.degrees(d.x/.6)
                q = [s.on(tail, xa-d.y, aa+e, h), s.on(tail, xb-d.y, ab+e, h), s.on(tail, xb+d.y, ab-e, h), s.on(tail, xa+d.y, aa-e, h)]
                o = s.on(tail, xa, aa, 1)-s.on(tail, xa, aa); f = (q[1]-q[0]).cross(q[2]-q[0]).dot(o) > 0; s.quad(q if f else q[::-1], uv)
    def hatch(s, tail, x0, x1, a0, a1): s.line(tail, [(x0, a0), (x1, a0), (x1, a1), (x0, a1), (x0, a0)])
    def port(s, tail, x, a, r):
        k = math.degrees(r/.6); s.line(tail, [(x+r*cos(rad(t)), a+k*sin(rad(t))) for t in range(0, 361, 30)], .005)
def grown(q, d):
    if not d: return q
    n = len(q); o = []
    for i in range(n):
        t = V(q[(i+1) % n])-V(q[i-1]); t.normalize(); o.append((q[i][0]+t.y*d, q[i][1]-t.x*d))
    return o
def tail_cowl(L, tail, pipe, doors):
    """Rear fuselage: closed front bulkhead with the attachment point, skin in pieces of about a metre so that the paint keeps its shape, rim round the pipe."""
    T = TAILS[tail]; m = Skin(L); FX = T['front']; sh = T['front']-T['x0']; EX = T['rows'][-1][0]+sh; S = [FX]+[x+sh for x in T['seams']]+[EX]
    for i, (p, q) in enumerate(zip(S, S[1:])):
        n = max(2, round((q-p)/.16)); m.hull_(tail, span(p+(.005 if i else 0), q-(.005 if q < EX else 0), n), (0, min(1, (q-p)/1.05)), (0, .37, .12, .6, .85, .2)[i])
        if i: m.hull_(tail, [p-.007, p+.007], (.2, .4), 0, band='dark', d=-.002)
    # bulkhead: a rim and a slightly sunk plate with stiffeners
    q = section(tail, T['x0']); mid = (max(p[1] for p in q)+min(p[1] for p in q))/2; n = len(q); g = lambda k: [(y*k, mid+(z-mid)*k) for y, z in q]
    R = [(FX, g(1)), (FX, g(.955)), (FX+.012, g(.945)), (FX+.012, g(.45)), (FX+.012, g(.02))]
    for i, ((x0, A), (x1, B)) in enumerate(zip(R, R[1:])):
        for j in range(n): k = (j+1) % n; v0, v1 = m.bv('alu', .2*i), m.bv('alu', .2*i+.18); m.quad([m.at(x0, *A[j]), m.at(x0, *A[k]), m.at(x1, *B[k]), m.at(x1, *B[j])], [(j/n, v0), ((j+1)/n, v0), ((j+1)/n, v1), (j/n, v1)])
    w = T['rows'][0][1]
    for a in range(0, 360, 45): m.add(cube((.03, .55*w, .02)), 'cast', M.Translation(m.at(FX+.010, 0, mid))@M.Rotation(rad(a), 4, 'Z')@M.Translation((0, .56*w, 0)))
    m.add(cube((.30*w, .30*w, .03), .01), 'cast', M.Translation(m.at(FX+.010, 0, mid)))
    # rim at the back and the dark gap round the pipe
    r = T['rows'][-1][1]; r1 = pipe[0]
    m.lathe('alu', [(EX, r), (EX+.004, r-.006), (EX, r-.014)], 72, v=(.1, .3)); m.lathe('dark', [(EX, r-.014), (EX-.12, r-.012), (EX-.12, r1-.02)], 60)
    doors(m); return m, FX, EX, mid
def cube(size, bev=.004):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=size, verts=bm.verts); bmesh.ops.bevel(bm, geom=bm.edges[:], offset=min(bev, min(size)*.3), segments=1, affect='EDGES'); return bm

# ================ pieces for engines
def flange(m, x, r, w=.028, h=.024, n=36, seg=48):
    m.lathe('alu', [(x-w/2, r-h), (x-w/2, r-.002), (x-w/2+.002, r), (x+w/2-.002, r), (x+w/2, r-.002), (x+w/2, r-h)], seg, v=(.1, .5)); m.bolts(x-w/2, r-.009, n, .0065, 'brass', 0, .008)
def hoop(m, sw, x, r, w=.010): m.pipe(sw, [(x, r, a) for a in range(0, 361, 12)], w, 6, 1)
def polar(x, y): return math.hypot(x, y), math.degrees(math.atan2(y, x))
def can_(m, a, st, band, u, seg=20, rep=.33):                       # combustion chamber: st = (x, distance of its axis from the centre line, radius)
    for (x0, c0, r0), (x1, c1, r1), v in ((p, q, i) for i, (p, q) in enumerate(zip(st, st[1:]))):
        P = lambda x, c, r, t: m.frame(x, c, a)@V((r*cos(t), r*sin(t), 0)); v0, v1 = (m.bv(band, .05+.9*(k-st[0][0])/(st[-1][0]-st[0][0])) for k in (x0, x1))
        for j in range(seg):
            t0, t1 = 2*math.pi*j/seg, 2*math.pi*(j+1)/seg; m.quad([P(x0, c0, r0, t0), P(x0, c0, r0, t1), P(x1, c1, r1, t1), P(x1, c1, r1, t0)][::-1], [(u+rep*j/seg, v0), (u+rep*(j+1)/seg, v0), (u+rep*(j+1)/seg, v1), (u+rep*j/seg, v1)][::-1])
def rail(m, x0, x1, r0, top, legs):                               # mounting rail along the top, reaching the wing
    for x in legs:
        for a in (78, 102): m.pipe('iron', [(x, r0, a), (x, top-.03, 90+(a-90)*.2)], .016, 8, 1)
        m.box('iron', x, top-.03, 90, (.11, .05, .08), .008)
    m.box('steel', (x0+x1)/2, top-.012, 90, (.075, .024, x1-x0), .006)
def reheat(m, x0, x1, r0, r1, fuel):
    """Afterburner pipe between two flanges, spray rings, bands, jacks."""
    m.lathe('heat', [(x0, r0), (x0+.10, r0+.004), (x0+.55, r1), (x0+.62, r1)], 56, v=(.05, .62)); flange(m, x0+.635, r1+.026)
    n = max(1, round((x1-x0-.65)/.62)); X = span(x0+.65, x1, n)
    for i, (p, q) in enumerate(zip(X, X[1:])):
        m.lathe('heat', [(p, r1), (q, r1)], 56, v=(.12+.12*i, .60+.12*i), uo=.3*i)
        for s in (p+.10, (p+q)/2, q-.10): m.lathe('alu', [(s-.018, r1-.001), (s-.014, r1+.012), (s+.014, r1+.012), (s+.018, r1-.001)], 56, v=(.1, .6), uo=s)
    for s in fuel:
        hoop(m, 'copper', s, r1+.030, .009)
        for a in ring(18, 6): m.pipe('copper', [(s, r1+.03, a), (s+.05, r1+.028, a+3), (s+.07, r1-.004, a+3)], .006, 5, 1)
    for a in (38, 142, 218, 322):                                 # jacks that move the nozzle
        m.cyl('white', x1-.42, r1+.045, a, .022, .36, 'along', 14); m.cyl('iron', x1-.62, r1+.045, a, .027, .05, 'along', 14); m.pipe('white', [(x1-.26, r1+.045, a), (x1+.03, r1+.03, a)], .011, 7, 1); m.box('iron', x1-.65, r1+.030, a, (.05, .05, .04), .006)

# ================ nozzle petals that move, and what glows
class Nozzle:
    """Petals hinged on a ring: dry and wet are the exit radii at (idle, full throttle)."""
    N = 24
    def __init__(s, name, root, mat, L, x, r, length, dry, wet):
        s.name, s.L, s.x, s.r, s.len, s.dry, s.wet, s.root, s.mat, s.flaps = name, L, x, r, length, dry, wet, root, mat, []
        s.node = empty('Nozzle', parent=root); g = s.glow = mat.copy(); g.name = f'kerbach_{name}_hot'; p = g.mumatprop; p.shaderName = 'KSP/Emissive/Bumped Specular'
        i = p.texture.properties.add(); i.name, i.tex, i.type = '_Emissive', 'kerbach_yj93_glow', 0; i = p.color.properties.add(); i.name, i.value = '_EmissiveColor', (0, 0, 0, 1)
        tip = max(wet+dry)
        for key, mt, band, off, th, ln, k0, v in (('NozzleFlap', mat, 'steel', 0, .010, length, 1.06, (.05, .75)), ('HotFlap', s.glow, 'heat', -.022, .006, length*.94, 1.12, (.95, .45))):
            for odd in (0, 1):
                m = Mesh(L); w0, w1 = (2*math.pi*(q+off)/s.N*k0*(1.18 if odd else 1) for q in (r, tip)); s.petal(m, band, ln, w0, w1, r, tip, off-(.007 if odd else 0), th, v, .4*odd, key == 'HotFlap')
                if key == 'NozzleFlap' and not odd: m.quad([V((.0035+math.sqrt((r-.05)**2-y*y)-(r-.05), y, -z)) for y, z in ((-w1*.42, length*.90), (w1*.42, length*.90), (w1*.42, length*.95), (-w1*.42, length*.95))][::1], [m.sw('iron', .5, .5)]*4)
                first = m.obj(f'{key}{odd:02d}', mt, s.node)
                for i in range(odd, s.N, 2):
                    o = first if i == odd else bpy.data.objects.new(f'{key}{i:02d}', first.data)
                    if i != odd: bpy.context.collection.objects.link(o); o.parent = s.node
                    o.rotation_mode = 'QUATERNION'; o.location, o.rotation_quaternion, _ = s.place(i, dry[0]).decompose(); s.flaps.append((o.name, i))
    def place(s, i, e): return M.Rotation(rad(360/s.N*i), 4, 'Z')@M.Translation(V((s.r, 0, s.L/2-s.x)))@M.Rotation(math.asin((s.r-e)/s.len), 4, 'Y')
    @staticmethod
    def petal(m, band, length, w0, w1, R0, R1, off, th, v, uo, hot, cols=3, rows=4, lap=.03):
        def pt(i, j, low): f = j/rows; w = w0+(w1-w0)*f; R = R0+(R1-R0)*f; y = w*(i/cols-.5); return V((math.sqrt(R*R-y*y)-R+off-(th if low else 0), y, lap-f*(length+lap)))
        uv = lambda i, j: (uo+(w0+(w1-w0)*j/rows)*(i/cols-.5)*.4, m.bv(band, v[0]+(v[1]-v[0])*j/rows))
        for j in range(rows):
            for i in range(cols):
                q = [(i, j), (i, j+1), (i+1, j+1), (i+1, j)]; t = [uv(*k) for k in q]; m.quad([pt(*k, False) for k in q], t); m.quad([pt(*k, True) for k in q][::-1], t[::-1])
        rim = [(0, j) for j in range(rows)]+[(i, rows) for i in range(cols)]+[(cols, rows-j) for j in range(rows)]+[(cols-i, 0) for i in range(cols)]
        for k, a in enumerate(rim): b = rim[(k+1) % len(rim)]; m.quad([pt(*a, False), pt(*a, True), pt(*b, True), pt(*b, False)], [uv(*a), uv(*a), uv(*b), uv(*b)])
    def inside(s, x0, r0, r1):
        """Tailpipe seen from behind: liner, flame holders, turbine cone."""
        h = Mesh(s.L); xe = s.x+.01
        h.loft('heat', lambda x, a: (x, r1-(.004 if x0+.5 < x < xe-.03 and round(x/.03) % 2 else 0)), [xe]+span(xe-.03, x0+.45, 40)+[x0+.35], (.96, .62), 0, 40); h.lathe('heat', [(x0+.35, r1), (x0, r0)], 40, v=(.62, .5)); h.lathe('dark', [(x0, r0), (x0-.004, r0*.5)], 40)
        h.lathe('heat', [(x0-.002, r0*.60), (x0+.12, r0*.58), (x0+.32, r0*.38), (x0+.45, r0*.12), (x0+.47, 0)], 36, v=(.45, .95)); h.blades(x0+.03, r0*.6, r0*.99, 54, .045, -38, 12, 'heat')
        for r in (.38*r1, .70*r1): h.lathe('heat', [(x0+.74, r-.017), (x0+.695, r-.001), (x0+.695, r+.001), (x0+.74, r+.017)], 40, v=(.60, .85)); h.lathe('dark', [(x0+.74, r+.013), (x0+.705, r), (x0+.74, r-.013)], 40)
        for a in ring(8, 7): h.box('heat', x0+.71, r1*.60, a, (.012, r1*.78, .024), .003)
        h.obj('HotTailpipe', s.glow, s.node)
    def clips(s, path):
        """The add-on can't write animations, so they go into the finished file (as in yj93.py)."""
        from io_object_mu.mu import Mu, MuAnimation, MuClip, MuCurve, MuKey
        K = [0, .25, .5, .75, 1]; mu = Mu().read(path); node = next(o for o in mu.obj.children if o.transform.name == 'Nozzle'); names = {o.transform.name for o in node.children}; an = MuAnimation()
        def clip(n): q = MuClip(); q.name, q.lbCenter, q.lbSize, q.wrapMode = s.name.upper()+n, (0., 0., 0.), (0., 0., 0.), 8; an.clips.append(q); return q
        def track(c, p, prop, typ, vals):
            q = MuCurve(); q.path, q.property, q.type, q.wrapMode, q.keys = p, prop, typ, (8, 8), []; d = [(w-v)*4 for v, w in zip(vals, vals[1:])]
            for i, (k, v) in enumerate(zip(K, vals)): e = MuKey(); e.time, e.value, e.tangent, e.tangentMode = k, v, (d[max(i-1, 0)], d[min(i, 3)]), 10; q.keys.append(e)
            c.curves.append(q)
        for n, (a, b) in (('NozzleDry', s.dry), ('NozzleWet', s.wet)):
            c = clip(n)
            for p, i in s.flaps:
                assert p in names; Q = []
                for t in K:
                    q = s.place(i, a+(b-a)*t).to_quaternion(); q = -q if q.w < 0 else q; q = (-q.x, -q.z, -q.y, q.w)
                    if Q and sum(u*v for u, v in zip(Q[-1], q)) < 0: q = tuple(-u for u in q)
                    Q.append(q)
                for j, k in enumerate('xyzw'): track(c, p, 'm_LocalRotation.'+k, 0, [q[j] for q in Q])
        c = clip('Heat')
        for p in sorted(n for n in names if n.startswith('Hot')):
            for n, v in (('r', 1.), ('g', .80), ('b', .62), ('a', 1.)): track(c, p, '_EmissiveColor.'+n, 1, [v*t for t in K])
        an.clip, an.autoPlay = s.name.upper()+'NozzleDry', 0; node.animation = an; mu.write(path)

def borrowed(script, kz, kr, until, change=()):
    """Core and Bare of an earlier engine, its lines run again with this engine's proportions: kz along, kr across."""
    t = open(os.path.join(HERE, script)).read(); t = t[:t.index(until)]; t = '\n'.join(q for q in t.split('\n') if not q.startswith(('root, mat = start', 'import sys')))
    for a, b in change: assert a in t, a; t = t.replace(a, b)
    env = dict(globals()); exec(compile(t, script, 'exec'), env); L0 = env['L']
    def fit(m, L):                                                # x runs from the front face, so shift as well as stretch
        m.v = [V((v.x*kr, v.y*kr, L/2-(L0/2-v.z)*kz)) for v in m.v]; m.L = L; return m
    return env, fit

# ================ the engines: each returns L, meshes, hulls and the places the .cfg needs
def nene(name, L, kz, kr, tail, burner):
    root, mat = start(name); env, fit = borrowed('derwent5.py', kz, kr, '# ---- shown with the cowl')
    c, b = fit(env['c'], L), fit(env['b'], L); top = .715; e = 2.25*kz; pr = .268*kr; noz = None      # top: the skin of the tail; the bare engine's rail reaches a little into the wing
    if burner:                                                    # the Derwent's pipe ends inside the afterburner
        x1 = L-.42; r1 = .375; reheat(b, e-.10, x1, pr+.012, r1, (e+.30, e+.42)); noz = Nozzle(name, root, mat, L, x1, r1, .42, (.330, .285), (.300, .345)); noz.inside(e-.05, pr, r1-.012); c.lathe('steel', [(x1-.10, r1), (x1-.09, r1+.018), (x1+.012, r1+.018), (x1+.012, r1-.03)], 60, v=(.1, .7)); flange(b, e-.10, pr+.035)
    else:                                                         # ribbed jet pipe, as on the VK-1 in its stand
        for i in range(5): x = 1.72*kz+.095*i; b.lathe('alu', [(x-.012, .254*kr), (x-.009, .266*kr), (x+.009, .266*kr), (x+.012, .254*kr)], 48, v=(.1, .5))
    def doors(m):
        for s in (0, 180):
            f = lambda a: a if s == 0 else 180-a
            for x, a, r in ((-.35, 30, .06), (.55, 33, .055), (.60, -34, .055), (1.35, 26, .075), (2.05, 20, .055)): m.port(tail, x, f(a), r)
            m.hatch(tail, .05, .48, f(38), f(58)); x = TAILS[tail]['rows'][-1][0]-4.12-.78
            m.line(tail, [(x-.98, f(-9)), (x-.92, f(0)), (x-.40, f(8)), (x-.36, f(4)), (x-.36, f(-34)), (x-.88, f(-42)), (x-.95, f(-36)), (x-.98, f(-9))], .008)      # airbrake
            m.box('white', 1.02, (m.on(tail, 1.02, f(-20))).xy.length, f(-20), (.10, .008, .13), .003)
        for x, a in ((1.06, 270), (1.9, 268)): m.cyl('iron', x, m.on(tail, x, a).xy.length, a, .018, .03, 'out', 10, bev=.004)
    w, FX, EX, mid = tail_cowl(L, tail, (r1+.03 if burner else .27,), doors)
    if not burner: w.lathe('heat', [(EX-.12, .272), (EX-.004, .268), (EX+.012, .264), (EX+.012, .252)], 40, v=(.35, .95)); w.lathe('heat', [(EX+.012, .252), (L-.02, .246*kr)], 40, v=(1, .5))
    hulls = [(b, 'BareHull1', [(0, .30*kr), (.085*kz, .355*kr), (.47*kz, .43*kr)]), (b, 'BareHull2', [(.50*kz, .475*kr), (.57*kz, .527*kr), (.915*kz, .537*kr), (1.36*kz, .395*kr)]), (b, 'BareHull3', [(1.36*kz, .395*kr), (1.58*kz, .385*kr), (1.66*kz, .262*kr)]),
             (b, 'BareHull4', [(1.66*kz, .262*kr), (e+.45, .40), (L-.42, .40), (L, .34)] if burner else [(1.66*kz, .262*kr), (e, .268*kr)]), (b, 'BareHull5', [b.frame(.98*kz, .50*kr, 90)@V((x, y, z)) for x in (-.04, .04) for y in (-.05, .195*kr) for z in (-.50*kz, .50*kz)])]
    return finish_(name, root, mat, L, c, b, w, tail, hulls, noz, top, .98*kz, FX, EX, mid)

def rd45f(): return nene('rd45f', 2.46, 2.46/2.25, 1.26/1.09, 'mig15', False)
def vk1f(): return nene('vk1f', 4.72, 2.60/2.25, 1.30/1.09, 'mig17', True)

def axial(name, L, R, st, cans, extra, tail, doors, cowl_pipe, noz=None, top=.60, legs=(.5, 2.0)):
    """st = the case behind the front frame [(x, r)], R = radius of the front flange, cans = (stations, material, how many, first angle)."""
    root, mat = start(name); c, b = Mesh(L), Mesh(L)
    # air intake: lip, duct, struts, bullet, first blades
    c.lathe('alu', [(.030, R-.024), (.004, R-.022), (-.002, R-.012), (0, R), (.030, R)], 56, v=(0, .6)); c.lathe('steel', [(.34, R-.05), (.12, R-.036), (.030, R-.024)], 56, v=(.9, .1)); c.bolts(0, R-.010, 40, .006, 'brass', 0, .006)
    BR = R*.40
    c.lathe('cast', [(-.16, 0), (-.150, .045), (-.115, BR*.55), (-.05, BR*.84), (.03, BR), (.34, BR)], 40, v=(.05, .9)); c.lathe('dark', [(.33, BR), (.33, R-.05)], 40)
    c.blades(.27, BR, R-.045, 34, .07, 48, 14); c.blades(.315, BR, R-.047, 40, .045, -60, 6)
    for a in ring(6 if name == 'avon' else 4, 0): c.box('cast', .12, (BR+R)/2-.02, a, (.026, R-BR-.03, .15), .008)
    b.lathe('cast' if name == 'avon' else 'paint', [(.030, R), (.33, R-.004)], 56, v=(0, .5)); flange(b, .345, R+.018)
    b.lathe('cast', st, 56, v=(.05, .95), uo=.2)
    x0, x1 = st[0][0], st[-1][0]; rr = lambda x: curve([q[0] for q in st], [q[1] for q in st], x)
    n = 11 if name == 'avon' else 9
    for i in range(1, n): x = .37+(1.36-.37)*i/n; b.lathe('cast', [(x-.012, rr(x)-.002), (x-.009, rr(x)+.014), (x+.009, rr(x)+.014), (x+.012, rr(x)-.002)], 56, v=(.3, .6), uo=.1*i)
    for s in (0, 180):                                            # split line of the compressor case
        b.box('alu', .87, rr(.87)+.012, s, (.035, .05, .98), .005)
        for i in range(12): b.cyl('iron', .42+.082*i, rr(.87)+.022, s, .009, .05, 'around', 6, bev=.003)
    S, band, n, a0 = cans
    b.lathe('dark', [(S[0][0]-.01, .20), (S[0][0]-.01, S[0][1]-.02), (S[-1][0]+.01, S[-1][1]-.03)], 40)
    for i, a in enumerate(ring(n, a0)):
        can_(b, a, S, band, i*.21 % 1)
        for x, y, r in S[2:-1:2]: b.lathe('alu', [(-.010, r-.004), (-.008, r+.008), (.008, r+.008), (.010, r-.004)], 20, v=(0, .4), uo=.1*i, rep=.3, at=b.frame(x, y, a))
        x = (S[1][0]+S[2][0])/2; y = S[1][1]; r = S[2][2]; b.cyl('brass', x+.06, y+r-.004, a, .018, .03, 'out', 10); b.pipe('iron', [(x+.22, y+.02, a+180/n-7), (x+.22, y+.02, a+180/n+7)], .026, 8, 1)
        b.pipe('copper', [(S[0][0]-.06, y+.05, a+4), (S[0][0]-.01, y+r+.02, a+4), (x+.06, y+r+.026, a)], .007, 6, 2)
    hoop(b, 'copper', S[0][0]-.06, S[0][1]+.05, .010)
    extra(b, c); rail(b, legs[0]-.12, legs[-1]+.12, R-.03, top, legs)
    if noz: r1 = noz[1]; N = Nozzle(name, root, mat, L, *noz); N.inside(2.93, .40, r1-.012); c.lathe('steel', [(noz[0]-.10, r1), (noz[0]-.09, r1+.018), (noz[0]+.012, r1+.018), (noz[0]+.012, r1-.03)], 60, v=(.1, .7))
    else: N = None
    w, FX, EX, mid = tail_cowl(L, tail, (cowl_pipe,), doors)
    X = [q[0] for q in st]; hulls = [(b, 'BareHull1', [(0, R), (.36, R+.018)]), (b, 'BareHull2', [(.36, rr(.4)+.014), (1.36, rr(1.3)+.014), (S[0][0], S[0][1]+.09)]), (b, 'BareHull3', [(S[0][0], S[0][1]+.10), (S[1][0], S[1][1]+S[1][2]), (S[-1][0], S[-1][1]+S[-1][2]+.01)]),
        (b, 'BareHull5', [b.frame((legs[0]+legs[-1])/2, 0, 90)@V((x, y, z)) for x in (-.04, .04) for y in (R-.06, top) for z in (-(legs[-1]-legs[0])/2-.12, (legs[-1]-legs[0])/2+.12)])]
    return root, mat, c, b, w, hulls, N, top, (legs[0]+legs[-1])/2, FX, EX, mid

def plumbing(b, R, x1, seed):
    """Boxes, pumps and pipes that both axial engines wear round the compressor."""
    b.box('cast', .60, R+.030, 270, (.34, .15, .42), .02); b.box('cast', .98, R+.015, 268, (.26, .12, .26), .016); b.cyl('white', .42, R+.05, 262, .055, .20, 'along', 18); b.cyl('iron', .50, R+.035, 288, .048, .30, 'along', 16); b.cyl('red', .75, R+.115, 270, .024, .03, 'out', 10)
    for a, x, z, w, h, k in ((60, .55, .30, .15, .085, 'black'), (118, .62, .24, .17, .09, 'black'), (150, .95, .20, .12, .07, 'white'), (28, .98, .24, .13, .07, 'cast'), (205, .70, .26, .14, .08, 'black'), (330, .75, .22, .14, .08, 'cast')): b.box(k, x, R+.018, a, (w, h, z), .012); b.cyl('brass', x, R+.018+h/2, a, .016, .02, 'out', 8)
    b.cyl('white', .92, R+.045, 48, .042, .34, 'along', 16); b.cyl('iron', .78, R+.045, 48, .046, .03, 'along', 16); b.cyl('iron', 1.06, R+.045, 48, .046, .03, 'along', 16); b.cyl('white', .90, R+.04, 136, .034, .28, 'along', 14)
    P = ((12, 1.62, .016, 'white'), (20, 1.45, .010, 'copper'), (66, 1.60, .014, 'black'), (74, x1, .010, 'copper'), (108, x1, .014, 'white'), (128, 1.55, .012, 'black'), (163, 1.6, .016, 'white'), (170, 1.35, .009, 'blue'), (192, 1.6, .014, 'white'), (222, 1.5, .012, 'blue'), (232, x1, .010, 'copper'), (240, 1.55, .016, 'black'), (300, 1.5, .014, 'white'), (310, x1, .009, 'copper'), (318, 1.6, .012, 'blue'), (346, 1.55, .013, 'black'))
    for i, (a, xe, r, k) in enumerate(P):
        j = (seed*7+i*5) % 11; s = -1 if j % 2 else 1; m1 = .72+.05*j; b.pipe(k, [(.40, R-.01, a), (.45, R+.028+.004*(j % 3), a), (m1, R+.028+.004*(j % 3), a), (m1+.10, R+.030, a+s*7), (min(xe, 1.45), R+.030, a+s*7), (xe if xe > 1.45 else 1.50, R+(.03 if xe < 1.7 else .055), a+s*7), ((xe if xe > 1.45 else 1.50)+.05, R-.03, a+s*7)], r, 7, 3)
    for i, a in enumerate((35, 95, 160, 215, 285, 335)): x = .52+.11*(i % 4); b.pipe(('iron', 'white', 'copper')[i % 3], [(x, R+.02, a-14), (x, R+.048, a-9), (x, R+.048, a+9), (x+.03, R+.02, a+14)], .010, 6, 3)

def j47():
    L, R = 5.36, .455
    st = [(.36, .425), (1.36, .405), (1.42, .425), (1.56, .455)]; S = [(1.58, .325, .095), (1.66, .335, .128), (1.72, .335, .131), (2.34, .335, .131), (2.36, .335, .128), (2.46, .345, .105)]
    def extra(b, c):
        b.lathe('dark', [(1.555, .43), (1.56, .492), (1.585, .492), (1.59, .30)], 56, v=(0, .6)); b.bolts(1.556, .478, 40, .008, 'white')                           # the big fire wall ring
        b.lathe('heat', [(2.44, .30), (2.45, .455), (2.86, .462)], 56, v=(.1, .55)); [b.lathe('alu', [(x-.012, .455), (x-.010, .474), (x+.010, .474), (x+.012, .455)], 56, v=(.1, .5)) for x in (2.46, 2.58, 2.84)]; b.bolts(2.448, .466, 48, .006, 'white')
        b.lathe('alu', [(1.36, .405), (1.362, .432), (1.385, .432), (1.387, .41)], 56, v=(.1, .5))
        plumbing(b, .435, 2.40, 1); reheat(b, 2.86, 4.90, .455, .425, (3.10, 3.24)); b.box('black', 1.10, .505, 98, (.20, .10, .26), .014); b.box('black', 2.95, .50, 70, (.14, .06, .20), .01)
        for a in (0, 180): b.cyl('cast', 1.47, .455, a, .06, .07, 'out', 16); b.cyl('steel', 1.47, .495, a, .036, .05, 'out', 14)
        for a in (55, 125, 200, 250, 290, 340): b.pipe('copper', [(1.50, .47, a), (1.60, .515, a), (2.40, .50, a), (2.90, .50, a+3), (3.10 if a % 2 else 3.24, .457, a+3)], .009, 6)
    def doors(m):
        t = 'f86d'
        for s in (0, 180):
            f = lambda a: a if s == 0 else 180-a
            m.hatch(t, .20, .62, f(22), f(42)); m.hatch(t, .95, 1.72, f(26), f(38)); m.line(t, [(1.0, f(28)), (1.68, f(31)), (1.68, f(33.5)), (1.0, f(36)), (1.0, f(28))], .005)
            m.line(t, [(.70, f(-1)), (.86, f(-10)), (1.22, f(-10)), (1.22, f(8)), (.98, f(8)), (.86, f(0)), (.70, f(-1))]); m.hatch(t, 2.12, 2.35, f(12), f(34)); m.port(t, 1.85, f(26), .07); m.port(t, 1.88, f(12), .045); m.hatch(t, 3.0, 3.11, f(10), f(20)); m.hatch(t, 3.36, 3.45, f(-24), f(-15))
            m.line(t, [(2.62, f(-6)), (2.62, f(-52)), (3.50, f(-52)), (3.50, f(-6)), (2.62, f(-6))], .008)                     # airbrake
            for i in range(5): m.line(t, [(4.62+.055*i, f(44-6*i)), (4.68+.055*i, f(39-6*i))], .022)                            # slots over the afterburner
        for x in (.9, 2.4): m.cyl('iron', x, m.on(t, x, 270).xy.length, 270, .018, .03, 'out', 10, bev=.004)
    root, mat, *r = axial('j47', L, R, st, (S, 'steel', 8, 22.5), extra, 'f86d', doors, .455, (4.90, .425, .46, (.360, .300), (.300, .358)), .62, (.60, 1.47, 2.50))
    c, b, w, hulls, N, top, xm, FX, EX, mid = r; hulls += [(b, 'BareHull4', [(2.44, .475), (2.86, .475), (3.5, .45), (4.90, .45), (L, .39)])]
    return finish_('j47', root, mat, L, c, b, w, 'f86d', hulls, N, top, xm, FX, EX, mid)

def avon():
    L, R = 3.10, .475
    st = [(.36, .440), (1.30, .400), (1.36, .425), (1.48, .440)]; S = [(1.46, .345, .080), (1.56, .368, .130), (1.64, .372, .150), (1.98, .372, .152), (2.06, .366, .138), (2.16, .360, .136), (2.24, .372, .100)]
    def extra(b, c):
        b.lathe('alu', [(1.46, .43), (1.462, .468), (1.486, .468), (1.49, .30)], 56, v=(.1, .7)); b.bolts(1.461, .455, 40, .007, 'brass')
        b.lathe('steel', [(2.22, .30), (2.225, .505), (2.245, .513), (2.27, .513), (2.29, .497), (2.42, .490)], 56, v=(.05, .5)); b.bolts(2.226, .502, 48, .006, 'white')
        r = .490
        for i in range(5):                                        # stepped exhaust cone, as on the engine in the museum
            x = 2.42+.115*i; q = r-.024; b.lathe('heat', [(x, r), (x+.095, q+.004), (x+.105, q+.009), (x+.112, q+.004), (x+.115, q)], 56, v=(.05+.17*i, .22+.17*i), uo=.17*i); r = q
        b.lathe('heat', [(2.995, r), (3.075, r-.006), (3.078, r+.012), (L, r+.012), (L, r-.016)], 56, v=(.8, .98)); b.bolts(3.077, r+.004, 36, .006, 'white')
        plumbing(b, .440, 2.15, 4); b.pipe('white', [(.50, .45, 82), (.52, .55, 82), (.95, .56, 80), (1.32, .55, 72), (1.42, .44, 68)], .055, 12, 5)     # hot air duct
        for a in (0, 180): b.cyl('cast', 2.26, .505, a, .055, .05, 'out', 16); b.cyl('steel', 2.26, .535, a, .034, .04, 'out', 14)
        b.box('cast', 1.42, .46, 90, (.16, .06, .14), .01)
        c.lathe('heat', [(L, .354), (2.44, .372)], 40, v=(1, .4)); c.lathe('dark', [(2.44, .372), (2.44, .10)], 40); c.blades(2.47, .20, .370, 54, .045, -38, 12, 'heat'); c.lathe('heat', [(2.45, .22), (2.60, .215), (2.85, .13), (3.02, .03), (3.04, 0)], 30, v=(.3, .95))
        for a in ring(4, 45): c.box('dark', 2.68, .28, a, (.016, .17, .10), .005)
    def doors(m):
        t = 'hunter'
        for s in (0, 180):
            f = lambda a: a if s == 0 else 180-a
            for x0, x1, a0, a1 in ((.12, .24, 40, 52), (.65, .80, 14, 21), (2.17, 2.32, 10, 24), (2.62, 2.87, -6, 10), (3.42, 3.66, 62, 68)): m.hatch(t, x0, x1, f(a0), f(a1))
            for x, a, r in ((1.82, 6, .035), (5.02, 6, .05), (.85, -22, .04)): m.port(t, x, f(a), r)
            m.line(t, [(1.75, f(-19)), (5.55, f(-22))], .005); m.box('iron', 5.63, m.on(t, 5.63, f(26)).xy.length, f(26), (.02, .02, .14), .005); m.box('iron', 5.63, m.on(t, 5.63, f(-26)).xy.length, f(-26), (.02, .02, .14), .005)
        x0, x1 = 2.72, 3.80; m.line(t, [(x0, 236), (x1, 236), (x1, 304), (x0, 304), (x0, 236)], .008)                          # airbrake under the belly
        for x in (.8, 1.55): m.cyl('iron', x, m.on(t, x, 270).xy.length, 270, .018, .03, 'out', 10, bev=.004)
    root, mat, *r = axial('avon', L, R, st, (S, 'steel', 8, 22.5), extra, 'hunter', doors, .275, None, .69, (.60, 1.47, 2.26))
    c, b, w, hulls, N, top, xm, FX, EX, mid = r; hulls += [(b, 'BareHull4', [(2.22, .513), (2.42, .490), (3.0, .37), (L, .38)])]
    w.lathe('heat', [(EX-.12, .280), (EX-.01, .276), (EX+.020, .272), (EX+.020, .258)], 48, v=(.35, .95)); w.lathe('heat', [(EX+.020, .258), (EX-1.2, .30), (L-.01, .352)], 40, v=(1, .5))
    return finish_('avon', root, mat, L, c, b, w, 'hunter', hulls, N, top, xm, FX, EX, mid)

def welland():
    kz, kr, L = 1.575/1.83, 1.09/1.05, 1.575; root, mat = start('welland')
    env, fit = borrowed('j31.py', kz, kr, '# ---- shown with the cowl', (("b.lathe('steel', [(.925, .115), (1.445, .115)]", "b.lathe('paint', [(.925, .115), (1.445, .115)]"), ("b.lathe('steel', [(1.480, .112)]+", "b.lathe('heat', [(1.480, .112)]+"),      # white cans, bronze domes
        ("for x0, x1, h, sw, v in ((.985", "for x0, x1, h, sw, v in () and ((.985"), ("b.box('white', 1.185, wrap(54)+.002, 54, (.05, .004, .12), .001); b.box('white', 1.185, wrap(126)+.002, 126, (.05, .004, .12), .001)", ""), ("c.lathe('heat', [(1.56, .240), (1.795, .236)]", "c.lathe('blade', [(1.56, .240), (1.795, .236)]")))      # no sheet round them; black jet pipe
    c, b = fit(env['c'], L), fit(env['b'], L); zz, zr = .80, .965
    env2, fit2 = borrowed('derwent5.py', zz, zr, 'w, skin, fairing = cowl(False)'); w, skin, fairing = env2['cowl'](False)
    P = [w.p(*skin(x, a), a) for x in (-.97, -.50, .35, 1.30, 2.30, 3.42) for a in range(0, 360, 18)]; Q = [w.p(x, r, a) for x, r in ((3.40, .262), (3.60, .254)) for a in range(0, 360, 18)]
    mv = lambda pts: [V((v.x*zr, v.y*zr, L/2-(1.125-v.z)*zz)) for v in pts]; w = fit2(w, L)
    hulls = [(b, 'BareHull1', [(0, .19*kr), (.11*kz, .235*kr), (.17*kz, .242*kr), (.385*kz, .43*kr)]), (b, 'BareHull2', [(.42*kz, .47*kr), (.455*kz, .485*kr), (.555*kz, .485*kr), (.885*kz, .522*kr)]), (b, 'BareHull3', [(.885*kz, .522*kr), (1.48*kz, .522*kr), (1.585*kz, .44*kr)]), (b, 'BareHull4', [(1.585*kz, .256*kr), (L, .256*kr)]),
             (b, 'BareHull5', [b.frame(.9325*kz, .50*kr, 90)@V((x, y, z)) for x in (-.04, .04) for y in (-.03, .170*kr) for z in (-.485*kz, .485*kz)]), (w, 'CowlHull1', mv(P)), (w, 'CowlHull2', mv(fairing)), (w, 'CowlHull3', mv(Q))]
    return finish_('welland', root, mat, L, c, b, w, None, hulls, None, .670*kr, .9325*kz, -.97*zz-.024, 3.60*zz, 0)

def finish_(name, root, mat, L, c, b, w, tail, hulls, noz, top, xm, FX, EX, mid):
    O = {}
    for m, n in ((c, 'Core'), (b, 'Bare'), (w, 'Cowl')): O[id(m)] = o = m.obj(n, mat, root); print(n, len(o.data.polygons), 'tris')
    if tail:
        T = TAILS[tail]; back = T['x0']-T['front']; X = [T['x0']]+list(T['seams'])+[T['rows'][-1][0]]
        for i in range(0, len(X)-1): hulls.append((w, f'CowlHull{i+1}', [w.at(x-back, *p) for x in (X[i], X[i+1]) for p in section(tail, x, 24, False)]))
        if T['spine']: q, h, x1, x2 = T['spine']; u = lambda x: max(p[1] for p in section(tail, x)); hulls.append((w, f'CowlHull{len(X)}', [w.at(x-back, y, u(x)-d) for x in (T['x0'], x1) for y, d in ((-q*.8, .09), (-q*.5, .02), (0, 0), (q*.5, .02), (q*.8, .09))]))
    if noz and tail: hulls.append((w, 'CowlHull9', [(noz.x-.10, noz.r+.018), (L, noz.dry[0])]))
    for m, n, p in hulls: hull(O[id(m)], n, p, L)
    if noz: empty('flamePoint', (0, 0, L/2-noz.x+.05), -90, root)
    path = f'{OUT}/{name}.mu'; finish(root, L, path)
    if noz: noz.clips(path)
    from io_object_mu.mu import Mu
    for o in Mu().read(path).obj.children:
        if hasattr(o, 'shared_mesh'): print('  ', o.transform.name, len(o.shared_mesh.verts), 'points'); assert len(o.shared_mesh.verts) < 65000
    G = [n for _, n, _ in hulls]
    return dict(L=L, top=top, xm=xm, front=FX, back=EX, mid=mid, bare=[n for n in G if n.startswith('Bare')], cowl=[n for n in G if n.startswith('Cowl')], burner=bool(noz))
ALL = dict(j47=j47, avon=avon, rd45f=rd45f, vk1f=vk1f, welland=welland)
if __name__ == '__main__':
    OUT = sys.argv[1]
    import jets50_cfg
    for n in sys.argv[2:] or ALL: jets50_cfg.write(OUT, n, ALL[n]()); print('FINISHED', n)
