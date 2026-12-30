"""Early radar-guided missiles that start from the ground, each with a launch stand that carries it.
Usage: python sams.py GameData/KerbachEngineering/Missiles [id ...]      (radars.py must have been run: the stands borrow its paint strips; exhausts.py makes the flames and smoke)
Writes <id>.mu and .cfg (the missile), <id>_stand.mu and .cfg (its stand) for every entry of SAMS, kerbach_sams.png (the missiles) and kerbach_sam_stands.png.
A missile flies along KSP's +z with +y as its top; its origin is the centre of gravity. h = metres above the rear end of the body, r = distance from the axis,
a = degrees round it from the top. A stand uses the helpers and axes of radars.py: metres, y = up, z = forward, on y = 0.
How a missile gets off its stand (BDArmory's MultiMissileLauncher): it shows a copy of the missile's model at rocket_1 and starts the real part there. subMunitionName wants the
name as KSP keeps it, with a dot for the underscore. The stand's own MissileLauncher is what the weapon manager reads, so it repeats the missile's ranges and guidance."""
import subprocess
import radars
from radars import *
from PIL import ImageFont
SHEET, STANDS, W, H = 'kerbach_sams', 'kerbach_sam_stands', 2048, 1024
BLACK, WHITE, PRIMER = (34, 35, 35), (214, 214, 206), (120, 122, 120)
CAL = .88                                                                   # Wasserfall: the drawing gives every size in calibres

def arc(h0, h1, n, r, R_, end):
    """Outline whose radius falls off along a circle of radius R_ from height h0, where it is r, to h1."""
    return [(h0+(h1-h0)*i/n, max(end, r-(R_-math.sqrt(R_**2-((h1-h0)*i/n)**2)))) for i in range(n+1)]

SAMS = dict(wasserfall=dict(title='Wasserfall Anti-Aircraft Missile', short='Wasserfall', era='ww2late', country='de', kg=3700, tnt=235, cost=1400, cg=4.0974*CAL, seg=24, radar='Würzburg',
        thrust=78, burn=45, fuel=1900, wait=5, lift=.0075, drag=.0165, steer=5, torque=320, ramp=70, speed=150, aoa=22, near=3000, far=24000, rcs=.6, exhaust='wasserfall', nozzle=.05,
        body=[(CAL*h, CAL*r) for h, r in arc(1.795, 0, 4, .5, 10, .3)[::-1]+arc(5.342, 8.455, 9, .5, 10, .012)],
        text='The first big missile built to shoot down bombers, a V-2 shrunk to a quarter of the weight. It stands on its fins, climbs straight up for a few seconds and then leans over towards its target. It flew about three dozen times in tests and never at an enemy.',
        tags='wasserfall w-10 w10 c2 ferngelenkte flakrakete peenemunde v2 v-2 german germany luftwaffe flak ww2',
        source='Shape: drawing C2/E2 of 8 February 1945, all sizes in calibres of 0.88 m. 3,700 kg, 235 kg warhead, 24 km, 770 m/s: Wikipedia. Thrust 78 kN for 45 s; fuel weight est.',
        stand='Wasserfall Launch Stand', stand_kg=1400, stand_cost=300, stand_text='The light four-legged table on which a Wasserfall stands before it leaves, with a cone underneath that spreads the flame.', stand_balance=(.55, .05)),
    lark=dict(title='SAM-N-2 Lark Anti-Aircraft Missile', short='Lark', era='postwar', country='us', kg=920, tnt=45, cost=900, cg=1.9, seg=20, radar='SCR-584',
        # leaves on a solid booster, which drops off; then a small liquid rocket keeps it at speed. booster_kg is the empty case
        thrust=70, burn=4.5, fuel=165, booster_kg=205, cruise=(2.76, 190, 260), homing='aamlead', final=4000, late_fuze=True, glimit=10, wait=2, lift='.0055, .003', drag='.007, .0036', steer=5, torque='110, 60', ramp=60, speed=250, aoa=20, near=3000, far=55000, rcs=.2, exhaust='lark', boost_exhaust='lark_booster', nozzle=.02,
        body=[(0, .165), (.35, .195), (.8, .225), (1.1, .23), (3.05, .23), (3.35, .222), (3.62, .2), (3.87, .163), (4.06, .115), (4.18, .063), (4.24, .015)],
        text='The US Navy ordered it in January 1945 against kamikaze attacks, and it became one of the first missiles to bring down a target aircraft by radar. A solid booster with a box of four fins throws it off its launcher and drops away. Then a small liquid rocket carries it on, slower than sound.',
        tags='lark sam-n-2 samn2 kaq kaq-1 ctv-n-9 fairchild convair skylark navy usn american usa',
        source='4.24 m + 1.40 m booster, wings 1.88 m, fins 1.22 m, body 46 cm, 550 + 370 kg, 45 kg warhead, Mach 0.85, 55 km: designation-systems.net. Outline, wings and fins measured off two photos. Booster and engine thrust, fuel weights: est.',
        stand='Lark Launcher', stand_kg=1500, stand_cost=350, stand_text='A frame of steel tubes on heavy beams that holds a Lark at 40 degrees, booster and all.', stand_balance=(.7, .05), pitch=40))
TILE = dict(wasserfall=dict(case=(8, 8, 1240, 488), wing=(1264, 8, 236, 236), wingb=(1510, 8, 236, 236), fin=(1264, 256, 236, 236), finb=(1510, 256, 236, 236), rudder=(1760, 8, 130, 110), dark=(1760, 132, 60, 60), steel=(1830, 132, 60, 60)),
    lark=dict(case=(8, 524, 1240, 440), booster=(1268, 524, 400, 330), wing=(1690, 524, 100, 200), wingm=(1810, 524, 100, 200), wingw=(1930, 524, 100, 200), fin=(1690, 744, 130, 130), box=(1268, 880, 300, 120), dark=(1840, 744, 60, 60), steel=(1920, 744, 60, 60)))

class Sam(Mesh):
    def __init__(s, name): super().__init__(0); s.name, s.b = name, SAMS[name]; s.end = s.b['body'][-1][0]
    def t(s, n, u, v): x, y, w, h = TILE[s.name][n]; return (x+u*w)/W, 1-(y+v*h)/H
    def P(s, h, r, a, off=0): a = math.radians(a); return V((-r*math.sin(a)-off*math.cos(a), h-s.b['cg'], r*math.cos(a)-off*math.sin(a)))
    def face(s, pts, uvs, out):
        n = V((0, 0, 0)); o = pts[0]
        for p, q in zip(pts[1:], pts[2:]): n += (p-o).cross(q-o)
        if n.dot(out) < 0: pts, uvs = pts[::-1], uvs[::-1]
        s.quad(pts, uvs)
    def flat(s, n, pts, out): s.face(pts, [s.t(n, .5+.4*math.cos(2*math.pi*i/len(pts)), .5+.4*math.sin(2*math.pi*i/len(pts))) for i in range(len(pts))], out)
    def spin(s, pts, n, seg, inside=False):
        wrap = {'case': (0, s.end), 'booster': (min(p[0] for p in pts), max(p[0] for p in pts))}.get(n)
        """Surface of revolution through (h, r); the case (and a booster) is unrolled over its strip, nose at the left."""
        for (ha, ra), (hb, rb) in zip(pts, pts[1:]):
            for j in range(seg):
                a0, a1 = 360*j/seg, 360*(j+1)/seg; q = [(ha, ra, a0), (hb, rb, a0), (hb, rb, a1), (ha, ra, a1)]; out = (s.P(0, 1, (a0+a1)/2)-s.P(0, 0, 0))*(hb-ha)+V((0, ra-rb, 0)); out = out if hb > ha else -out
                s.face([s.P(*k) for k in q], [s.t(n, 1-(h-wrap[0])/(wrap[1]-wrap[0]), a/360) if wrap else s.t(n, .1+.8*(a/360*4 % 1), .1+.8*(h-min(p[0] for p in pts))/(max(p[0] for p in pts)-min(p[0] for p in pts)+1e-9)) for h, r, a in q], -out if inside else out)
    def ring(s, n, h, r0, r1, seg):
        for j in range(seg): a, b = 360*j/seg, 360*(j+1)/seg; s.flat(n, [s.P(h, r0, a), s.P(h, r1, a), s.P(h, r1, b), s.P(h, r0, b)], V((0, -1, 0)))
    def disc(s, n, h, r, seg, up): s.flat(n, [s.P(h, r, 360*j/seg) for j in range(seg)], V((0, up, 0)))
    def fin(s, a, root, tip, thick, tiles):
        """Solid fin: root and tip = (r, front h, rear h), thick = half thickness at the root. Each side has its own picture: tiles = (towards smaller a, towards larger a)."""
        C = ((0, 0), (.3, 1), (.72, .8), (1, 0)); at = lambda k, c, side: s.P(k[1]+(k[2]-k[1])*c[0], k[0], a, side*c[1]*thick*(k[1]-k[2])/(root[1]-root[2])); top = max(root[1], tip[1]); low = min(root[2], tip[2]); uv = lambda n, k, c: s.t(n, (top-k[1]-(k[2]-k[1])*c[0])/(top-low), (tip[0]-k[0])/(tip[0]-root[0]))
        for side, n in zip((-1, 1), tiles):
            o = (s.P(0, 0, a, 1)-s.P(0, 0, a))*side
            for c, d in zip(C, C[1:]): s.face([at(root, c, side), at(root, d, side), at(tip, d, side), at(tip, c, side)], [uv(n, k, e) for k, e in ((root, c), (root, d), (tip, d), (tip, c))], o)
        s.flat('steel', [at(tip, c, 1) for c in C]+[at(tip, c, -1) for c in C[2:0:-1]], s.P(0, 1, a)-s.P(0, 0, a))
    def plate(s, a, pts, half, n):
        """Flat plate of even thickness, outline (h, r)."""
        hs, rs = zip(*pts); out = s.P(0, 0, a, 1)-s.P(0, 0, a); c = s.P(sum(hs)/len(hs), sum(rs)/len(rs), a)
        for i in (1, -1): s.face([s.P(h, r, a, i*half) for h, r in pts], [s.t(n, (r-min(rs))/(max(rs)-min(rs)), (max(hs)-h)/(max(hs)-min(hs))) for h, r in pts], out*i)
        for p, q in zip(pts, pts[1:]+pts[:1]): A, B = s.P(*p, a), s.P(*q, a); s.flat('steel', [s.P(*p, a, half), s.P(*q, a, half), s.P(*q, a, -half), s.P(*p, a, -half)], (A+B)/2-c-(B-A)*((A+B)/2-c).dot(B-A)/(B-A).length_squared)

def wasserfall(m, o):
    c = lambda *p: tuple(CAL*k for k in p); m.spin(m.b['body'], 'case', m.b['seg']); m.disc('dark', m.end, m.b['body'][-1][1], 8, 1)
    rim = m.b['body'][0][1]; m.ring('steel', 0, CAL*.292, rim, m.b['seg']); m.spin([c(0, .292), c(.2, .23), c(.45, .11)], 'dark', m.b['seg'], True); m.disc('dark', CAL*.45, CAL*.11, 8, -1)
    for a in (0, 90, 180, 270):
        up = ('wingb', 'wing') if a % 180 else ('wing', 'wingb')            # black and white quarters: black lies between 0 and 90, and between 180 and 270
        m.fin(a, c(.42, 5.4216, 3.3096), c(1.0739, 4.289, 3.5719), .055, up); m.fin(a, c(.28, 2.385, 0), c(1.03, 1.1401, 0), .06, [k.replace('wing', 'fin') for k in up[::-1]])
        m.plate(a, [c(.11, .62), c(.11, 1.38), c(.06, 1.4268), c(-.39, 1.4268), c(-.4395, 1.38), c(-.4395, 1.0), c(-.2, .66)], .032, 'rudder'); m.plate(a, [c(.02, .1), c(.02, .28), c(-.235, .28), c(-.235, .16)], .012, 'dark')
    hull(o, 'BodyHull', [m.P(h, r, 36*j) for h, r in m.b['body'][::3]+m.b['body'][-1:] for j in range(10)], 0)
    for i in (0, 90):
        hull(o, f'WingHull{i}', [m.P(CAL*h, CAL*r, i+k, z) for h, r in ((5.28, .5), (4.289, 1.0739), (3.5719, 1.0739), (3.34, .5)) for k in (0, 180) for z in (-.02, .02)], 0)
        hull(o, f'FinHull{i}', [m.P(CAL*h, CAL*r, i+k, z) for h, r in ((2.0, .5), (1.14, 1.0), (0, 1.057)) for k in (0, 180) for z in (-.02, .02)], 0)

def wasserfall_stand(p):
    """Four splayed legs under the corners of a small square table, a wheel at the end of each for moving it, and the flame cone. The rudders hang down outside the table, so the legs stand between them."""
    top, m = 1.25, p.new(); d = math.sqrt(.5); at = lambda r, y, a: (r*math.sin(math.radians(a)), y, r*math.cos(math.radians(a)))
    for a in (45, 135, 225, 315):
        b = a+90; m.rod(at(.44, top-.05, a), at(.44, top-.05, b), .045, seg=6); m.rod(at(.40, top-.33, a), at(.40, top-.33, b), .035, seg=6)       # two rings of tube
        m.rod(at(.44, top-.05, a), at(1.95, .3, a), .055, seg=6); m.rod(at(.40, top-.42, a), at(1.5, .26, a), .035, seg=6); m.rod(at(.44, top-.02, a), at(.40, top-.42, a), .05, seg=6)
        m.rod(at(1.72, .43, a), at(1.72, .43, b), .032, seg=5)                                                                                 # the low bar from leg to leg
        m.rod(at(1.95, .42, a), at(1.95, .06, a), .05, 'steel', 6); m.spin([(0, .19), (.05, .19), (.09, .06)], 10, 'steel', at(1.95, 0, a), plain=True)                 # screw jack
        x, y, z = at(2.17, .2, a); m.wheel((x, y, z), .2, .1); m.rod(at(1.95, .3, a), (x, y, z), .03, 'steel')
        x, _, z = at(.33, 0, a); m.box((x, top-.015, z), (.14, .05, .14), 'steel', RZ(-a), True)                                               # what the tail of the missile rests on
    m.spin([(.12, .62), (.3, .36), (.72, .02)], 12, 'steel', plain=True); m.spin([(.1, .64), (.12, .62)], 12, 'steel', plain=True)
    for a in (0, 90, 180, 270): m.rod(at(.6, .16, a), at(1.216, .43, a), .025, seg=5)
    m.box((-.86, .55, .86), (.34, .42, .26), spin=RZ(45)); m.box((.86, .5, -.86), (.5, .34, .34), 'grey', RZ(45)); m.rod((-.86, .78, .86), (-.86, 1.35, .86), .012, 'dark', 3)                              # junction box with an aerial, generator
    p.put(m, 'Stand'); p.block('TableHull', (-.3, .3, -.3), (.3, top-.36, .3)); q = 1.95*d
    for i, a in enumerate((45, 135, 225, 315)): p.hull('LegHull%d' % i, [tuple(v+k for v, k in zip(at(r, y, a), (x, 0, z))) for r, y in ((.45, .75), (1.95, .34)) for x in (-.05, .05) for z in (-.05, .05)])
    p.feet([(x, z) for x in (-q, q) for z in (-q, q)], .3); rack = p.pivot('launchPoints', (0, 0, 0)); p.pivot('rocket_1', (0, top+.01+p.missile['cg'], 0), rack, 90)      # the missile's +z is rocket_1's +z: straight up

def lark(m, o):
    m.spin(m.b['body'], 'case', m.b['seg']); m.disc('dark', m.end, m.b['body'][-1][1], 8, 1); rim = m.b['body'][0][1]; m.ring('steel', 0, .09, rim, m.b['seg']); m.spin([(0, .09), (.16, .05)], 'dark', m.b['seg'], True); m.disc('dark', .16, .05, 8, -1)
    for a in (0, 90, 180, 270):
        n = ('wingm', 'wing') if a % 180 == 0 else ('wingw', 'wingw')        # upright wings black with a number (mirrored on the picture for the side that is unrolled backwards), level ones white
        m.fin(a, (.21, 2.2, 1.7), (.94, 2.2, 1.7), .028, n); m.fin(a, (.15, .53, .03), (.61, .53, .03), .02, ('fin', 'fin'))
    hull(o, 'BodyHull', [m.P(h, r, 36*j) for h, r in m.b['body'][::2] for j in range(10)], 0)
    for i in (0, 90):
        hull(o, f'WingHull{i}', [m.P(h, .94, i+k, z) for h in (1.7, 2.2) for k in (0, 180) for z in (-.02, .02)], 0); hull(o, f'FinHull{i}', [m.P(h, .61, i+k, z) for h in (.03, .53) for k in (0, 180) for z in (-.02, .02)], 0)

BOX = .43                                                                   # half the width of the square of fins round the booster (est. from the photo)
def lark_booster(m, o):
    m.spin([(-1.33, .16), (-1.27, .185), (-.2, .185), (-.1, .175), (-.005, .175)], 'booster', m.b['seg']); m.ring('steel', -1.33, .1, .16, m.b['seg']); m.ring('dark', -.005, 0.001, .175, m.b['seg'])
    m.spin([(-1.4, .125), (-1.2, .06)], 'dark', m.b['seg'], True); m.spin([(-1.4, .13), (-1.33, .118)], 'steel', m.b['seg']); m.disc('dark', -1.2, .06, 8, -1)
    for a in (0, 90, 180, 270):
        m.plate(a, [(-.92, .18), (-.92, BOX-.01), (-1.3, BOX-.01), (-1.3, .18)], .012, 'steel')                 # what carries each side of the box
        p = lambda h, x, r: m.P(h, r, a, x); u = m.P(0, 1, a)-m.P(0, 0, a); L = BOX+.012                       # one side of the box: a flat board across the radius
        for r, k in ((BOX+.012, 1), (BOX-.012, -1)): m.face([p(-.88, -L, r), p(-.88, L, r), p(-1.33, L, r), p(-1.33, -L, r)], [m.t('box', 0, 0), m.t('box', 1, 0), m.t('box', 1, 1), m.t('box', 0, 1)], u*k)
        for h, k in ((-.88, 1), (-1.33, -1)): m.flat('dark', [p(h, -L, BOX+.012), p(h, L, BOX+.012), p(h, L, BOX-.012), p(h, -L, BOX-.012)], V((0, k, 0)))
    hull(o, 'BoosterHull', [m.P(h, r, 36*j) for h, r in ((-1.4, .13), (-1.27, .185), (-.01, .175)) for j in range(10)], 0)
    hull(o, 'BoxHull', [m.P(h, BOX*2**.5, a) for h in (-.88, -1.33) for a in (45, 135, 225, 315)], 0)

def lark_stand(p):
    """Beams on the ground, A-frames of tube on them, and two rails under the body on which the missile lies. The lower wing hangs between the rails."""
    m = p.new(); T = math.radians(p.missile['pitch']); c, s = math.cos(T), math.sin(T); y0, z0 = .86, .88
    at = lambda h, off=0, x=0: (x, y0+(h+1.4)*s+off*c, (h-z0)*c-off*s)         # h along the missile, off = above its axis, x to the side
    B, F, W_ = -1.55, 1.75, 1.0
    for x in (-W_, W_): m.box((x, .3, (B+F)/2), (.2, .24, F-B+.3))
    for z in (B, -.35, .75, F): m.box((0, .3, z), (2*W_-.2, .16, .16), plain=True)
    for x in (-W_, W_):
        for z in (B, F): m.rod((x, .3, z), (x, .06, z), .06, 'steel', 6); m.spin([(0, .2), (.05, .19), (.09, .07)], 10, 'steel', (x, 0, z), plain=True)
    R_ = .27; lo = -.235                                                   # rails: to the side of the axis and below it
    for x in (-1, 1):
        m.rod(at(.62, lo, x*R_), at(2.75, lo, x*R_), .04, seg=8)
        for h, z in ((2.65, F), (2.65, .75), (1.5, .75), (1.5, -.35), (.7, -.35)): m.rod(at(h, lo-.02, x*R_), (x*W_, .4, z), .04, seg=6)       # legs, splayed outwards
        m.rod(at(1.5, lo, x*R_), (x*W_, .4, F), .03, 'steel', 6);
    for h in (.72, 1.3, 2.62):                                              # cross pieces with a pad under the body
        a, b = at(h, lo-.06, -R_), at(h, lo-.06, R_); m.rod(a, b, .035, seg=6)
        for x in (-.12, .12): m.rod(at(h, lo-.06, x), at(h, -.2, x), .03, 'dark', 6)
    for i in range(5): m.rod((-.62, .52+.075*i, .88), (.62, .52+.075*i, .88), .03, 'steel', 6)                                                  # bank of springs that softens the start, seen on the photo
    for x in (-.66, .66): m.box((x, .66, .88), (.06, .5, .12), plain=True)
    m.box((-.62, .66, F-.12), (.5, .56, .34)); m.box((.6, .56, F-.12), (.6, .36, .36), 'grey'); m.rod((-.8, .94, F-.12), (-.8, 1.7, F-.12), .012, 'dark', 3); m.box((-.62, .7, F+.06), (.34, .3, .03), 'dark', plain=True)      # junction box with an aerial, generator
    p.put(m, 'Stand'); p.hull('FrameHull', [(x, y, z) for x in (-W_, W_) for y in (.2, .42) for z in (B-.1, F+.1)]); p.hull('RailHull', [at(h, o, x) for h in (.7, 2.7) for o in (lo-.05, lo) for x in (-R_, R_)]+[(x, .42, z) for x in (-.8, .8) for z in (-.3, F-.1)])
    p.feet([(x, z) for x in (-W_, W_) for z in (B, F)], .34); rack = p.pivot('launchPoints', (0, 0, 0)); p.pivot('rocket_1', at(p.missile['cg']), rack, p.missile['pitch'])

def solid(name, sheet):
    mat = bpy.data.materials.new(sheet); p = mat.mumatprop; p.shaderName = 'KSP/Diffuse'
    for g in (p.texture, p.color, p.float2, p.float3, p.vector): g.properties.clear()
    t = p.texture.properties.add(); t.name, t.tex, t.type = '_MainTex', sheet, 0; t = p.color.properties.add(); t.name, t.value = '_Color', (1, 1, 1, 1); return mat

def model(name, out):
    root, _ = start(name); m = Sam(name); hulls = empty('Hulls', parent=root); globals()[name](m, hulls); o = m.obj('Missile', solid(name, SHEET), root); n = len(o.data.polygons)
    if name+'_booster' in globals():                                        # an object of its own, which BDArmory throws off with its colliders and its flame
        drop = empty('Booster', parent=root); k = Sam(name); globals()[name+'_booster'](k, drop); n += len(k.obj('BoosterShape', solid('booster', SHEET), drop).data.polygons); empty('boostTransform', k.P(-1.38, 0, 0), 90, drop)
    assert n <= 1500, n
    empty('exhaustTransform', m.P(m.b['nozzle'], 0, 0), 90, root)           # BDArmory's flames shoot along this empty's own +y
    bpy.context.view_layer.update(); bpy.context.view_layer.objects.active = root; bpy.ops.export_object.ksp_mu(filepath=f'{out}/{name}.mu'); print(name, n, 'triangles, size', [round(d, 3) for d in o.dimensions])

def stand(name, out):
    radars.SOLID, radars.S2 = STANDS, 1024; p = Part(name, dict(de='grey').get(SAMS[name]['country'], 'olive')); p.missile = SAMS[name]; globals()[name+'_stand'](p)
    bpy.context.view_layer.update(); bpy.context.view_layer.objects.active = p.root; bpy.ops.export_object.ksp_mu(filepath=f'{out}/{name}_stand.mu'); print(name+'_stand', p.n, 'triangles')

def fuel(b):
    """Fuel, and for a missile with a booster that drops off also that and its own flame. Lift, drag and torque may then be 'with booster, without'."""
    t = f"\t\tuseFuel = true\n\t\tboosterFuelMass = {b['fuel']/1000:g}\n"
    if 'cruise' in b: t += f"""		cruiseFuelMass = {b['cruise'][2]/1000:g}
		// the empty booster drops off and falls behind
		boosterMass = {b['booster_kg']/1000:g}
		decoupleBoosters = true
		boosterDecoupleSpeed = -6
		boostTransformName = Booster
		boostExhaustTransformName = boostTransform
		boostExhaustPrefabPath = KerbachEngineering/Missiles/exhaust_{b['boost_exhaust']}
"""
    return t

def glimit(b):
    """Without a gLimit BDArmory's pronav pulls too weakly near the target and passes below it; with one it sets the angle that gives the commanded pull."""
    return f"\t\t// hardest turn in g; it also makes the last stretch of the steering exact\n\t\tgLimit = {b['glimit']}\n" if 'glimit' in b else ''

def homing(b):
    """pronav alone sinks to the ground on a shallow climb, so a missile that starts slanted aims ahead of the target first and changes to pronav for the last stretch."""
    return f"\t\thomingType = {b.get('homing', 'pronav')}\n"+(f"\t\tterminalHoming = true\n\t\tterminalHomingType = pronav\n\t\tterminalHomingRange = {b['final']}\n" if 'final' in b else '')

def launcher(b):
    """The lines of MissileLauncher that missile and stand share."""
    return f"""		shortName = {b['short']}
		missileType = missile
		// steers towards where the target will be, as long as a radar on our side keeps it locked; it has no radar of its own
{homing(b)}		pronavGain = 4
		targetingType = radar
		activeRadarRange = 0
		maxOffBoresight = 180
		guidanceActive = true
		// {'flies straight on' if 'pitch' in b else 'climbs straight up'} for so many seconds before it steers
		guidanceDelay = {b['wait']}
		decoupleForward = true
		decoupleSpeed = 1
		dropTime = 0
		boostTime = {b['burn']}
		cruiseTime = {b.get('cruise', (0, 0))[1]}
		thrust = {b['thrust']}
		cruiseThrust = {b.get('cruise', (0, 0))[0]}
		minStaticLaunchRange = {b['near']}
		maxStaticLaunchRange = {b['far']}
		engageAir = true
		engageMissile = false
		engageGround = false
		engageSLW = false
"""+('\t\t// inside its fuze distance it waits until it is as near as it gets: a small warhead does nothing from far off\n\t\tDetonateAtMinimumDistance = true\n' if b.get('late_fuze') else '')

def config(name, out):
    b = SAMS[name]; long = b['body'][-1][0]; top = max(r for _, r in b['body']); head = lambda n, title, kg, cost, text, tags: f"""// Written by toolkit/sams.py: change it there. Needs BDArmory Plus and Module Manager; skipped without them.
// {b['source']}
PART:NEEDS[BDArmory]
{{
	name = {n}
	module = Part
	author = Kerbach Engineering
	MODEL
	{{
		model = KerbachEngineering/Missiles/{n[len('kerbachMissile_'):]}
{radars.raised() if n.endswith('_stand') else ''}	}}
	rescaleFactor = 1
	TechRequired = precisionEngineering
	entryCost = {cost*4}
	cost = {cost}
	category = none
	bdacategory = Missiles
	subcategory = 0
	title = {title}
	manufacturer = Kerbach Engineering
	description = {text}
	tags = {b['tags']} {tags} sam surface to air radar guided anti aircraft kerbach
	mass = {kg/1000:g}
	dragModelType = default
	angularDrag = 1
	maxTemp = 3600
"""
    open(f'{out}/{name}.cfg', 'w').write(tagged(head('kerbachMissile_'+name, b['title'], b['kg'], b['cost'], f"{b['text']} In the game it needs a radar that locks and keeps the aircraft locked until the missile arrives, such as the {b['radar']}. It is easiest to use on its launch stand, which comes with a missile on it.", 'missile rocket')+f"""	node_attach = 0.0, {top:.4f}, 0.0, 0.0, 1.0, 0.0, 1
	node_stack_top = 0.0, {top:.4f}, 0.0, 0.0, 1.0, 0.0, 1
	attachRules = 1,1,0,0,1
	bulkheadProfiles = srf
	maximum_drag = 0.02
	minimum_drag = 0.02
	crashTolerance = 5
	breakingForce = 2000
	breakingTorque = 2000
	MODULE
	{{
		name = MissileLauncher
{launcher(b)}		// gets lighter as it burns, t
{fuel(b)}		// game values, a first guess: to be judged in KSP
		aero = true
		liftArea = {b['lift']}
		dragArea = {b['drag']}
		steerMult = {b['steer']}
		maxTorque = {b['torque']}
		torqueRampUp = {b['ramp']}
		maxAoA = {b['aoa']}
		maxTurnRateDPS = 30
{glimit(b)}		optimumAirspeed = {b['speed']}
		// goes off beside the target: -1 = the distance follows from the warhead
		DetonationDistance = -1
		missileRadarCrossSection = {b['rcs']}
		audioClipPath = BDArmory/Sounds/rocketLoop
		exhaustPrefabPath = KerbachEngineering/Missiles/exhaust_{b['exhaust']}
		explModelPath = BDArmory/Models/explosion/explosionLarge
		explSoundPath = BDArmory/Sounds/explode1
	}}
	MODULE
	{{
		name = BDExplosivePart
		tntMass = {b['tnt']}
	}}
}}
"""))
    open(f'{out}/{name}_stand.cfg', 'w').write(tagged(head(f'kerbachMissile_{name}_stand', b['stand'], b['stand_kg'], b['stand_cost'], f"{b['stand_text']} One missile is included, and the price and weight count it. Put the stand on the ground by itself: it has its own generator, battery, controls, radio and weapon manager. It can't see, so launch a {b['radar']} next to it, link to its radar in the stand's radar window, lock an aircraft and fire. Keep the lock until the missile arrives.", 'missile launcher launch stand pad base')+f"""	node_attach = 0.0, -{radars.LIFT:.1f}, 0.0, 0.0, -1.0, 0.0, 1
	node_stack_bottom = 0.0, -{radars.LIFT:.1f}, 0.0, 0.0, -1.0, 0.0, 2
	attachRules = 1,1,1,1,1
	bulkheadProfiles = srf, size2
	vesselType = Base
	// balance point, kept low also with the missile on it
	CoMOffset = 0, {round(b['stand_balance'][0]-radars.LIFT, 3)}, {b['stand_balance'][1]}
	maximum_drag = 0.2
	minimum_drag = 0.2
	crashTolerance = 12
	breakingForce = 2000
	breakingTorque = 2000
	// what the weapon manager reads: the same as the missile's
	MODULE
	{{
		name = MissileLauncher
{launcher(b)}	}}
	// holds the missile and starts it. The name is the part's as KSP keeps it, with a dot
	MODULE
	{{
		name = MultiMissileLauncher
		isMultiLauncher = true
		subMunitionName = kerbachMissile.{name}
		launchTransformName = launchPoints
		salvoSize = 1
		setSalvoSize = false
		deploySpeed = 0.1
		displayOrdinance = true
		displayOrdinanceHasColliders = false
		// the missile can't bump into the stand in its first half second
		ignoreLauncherColliders = true
		tntMass = {b['tnt']}
	}}
	MODULE
	{{
		name = ModuleMissileRearm
		MissileName = kerbachMissile.{name}
		railAmmo = 1
		maxAmmo = 1
		AccountForAmmo = true
	}}
	// sees and locks through the radar of another craft on our side, like BDArmory's data receiver
	MODULE
	{{
		name = ModuleRadar
		radarName = {b['short']} Data Link
		resourceDrain = 0.25
		canScan = false
		canLock = false
		canTrackWhileScan = false
		canReceiveRadarData = true
		radarDetectionCurve
		{{
		}}
		radarLockTrackCurve
		{{
		}}
	}}
{alone(.25)}}}
"""))

def paint_lark(D, G, q, dim, rivet, font, im):
    """White with a black nose tip and one black band, upright wings and all fins black, as on the launcher photo."""
    T = TILE['lark']; end = SAMS['lark']['body'][-1][0]; x, y, w, h = T['case']; X = lambda k: x+(1-k/end)*w; A_ = lambda a: y+a/360*h; D.rectangle(q(x-8, y-7, x+w+8, y+h+7), fill=WHITE)
    D.rectangle(q(x-8, y-7, X(3.93), y+h+7), fill=BLACK); D.rectangle(q(X(3.74), y-7, X(3.5), y+h+7), fill=BLACK)
    for k in (3.05, 2.5, 1.1, .62):                                   # joints
        D.rectangle(q(X(k)-1, y-7, X(k)+.4, y+h+7), fill=dim(WHITE, .55)); G.rectangle(q(X(k)-2, y-7, X(k)+2, y+h+7), fill=90); [rivet(X(k)+d, A_(a), WHITE) for a in range(5, 360, 10) for d in (-5, 5)]
    for a in (45, 135, 225, 315): D.rounded_rectangle(q(X(2.95), A_(a)-20, X(2.62), A_(a)+20), 12, outline=dim(WHITE, .6), width=2); D.rounded_rectangle(q(X(1.0), A_(a)-14, X(.72), A_(a)+14), 12, outline=dim(WHITE, .6), width=2)
    for a in (0, 90, 180, 270, 360): G.rectangle(q(X(2.2), A_(a)-5, X(1.7), A_(a)+5), fill=120); G.rectangle(q(X(.53), A_(a)-5, X(0), A_(a)+5), fill=120)
    for a in (45, 135, 225, 315): t = Image.new('RGBA', q(200, 40), (0, 0, 0, 0)); g = ImageDraw.Draw(t); g.text(q(100, 12), 'LARK', BLACK+(235,), font(22), anchor='mm'); g.text(q(100, 31), 'KERBACH ENGINEERING', BLACK+(235,), font(10), anchor='mm'); im.paste(t, tuple(q(X(1.75), A_(a)-20)), t)
    x, y, w, h = T['booster']; D.rectangle(q(x-6, y-6, x+w+6, y+h+6), fill=WHITE)
    for a, b in ((.03, .09), (.3, .36)): D.rectangle(q(x+w*a, y-6, x+w*b, y+h+6), fill=BLACK)
    for k in (.15, .94): D.rectangle(q(x+w*k-1, y-6, x+w*k+.4, y+h+6), fill=dim(WHITE, .55)); G.rectangle(q(x+w*k-2, y-6, x+w*k+2, y+h+6), fill=90)
    for n, c in dict(wing=BLACK, wingm=BLACK, wingw=WHITE, fin=BLACK, box=BLACK, dark=(40, 40, 40), steel=PRIMER).items():
        x, y, w, h = T[n]; D.rectangle(q(x-5, y-5, x+w+5, y+h+5), fill=c); l = dim(c, .6) if sum(c) > 300 else dim(c, 1.8)
        if n in ('dark', 'steel'): continue
        for k in (.3, .72): D.line(q(x+w*k, y, x+w*k, y+h), fill=l, width=2); [rivet(x+w*k+5, y+h*j, c) for j in np.linspace(.04, .96, 9)]
        if n in ('wing', 'wingm'): D.rectangle(q(x-5, y+h*.14, x+w+5, y+h*.27), fill=WHITE); t = Image.new('RGB', q(60, 24), BLACK); ImageDraw.Draw(t).text(q(30, 12), '191', WHITE, font(20), anchor='mm'); im.paste(t.transpose(Image.FLIP_LEFT_RIGHT) if n == 'wingm' else t, tuple(q(x+w/2-30, y+h*.075-12)))
        if n in ('wing', 'wingm', 'wingw', 'fin'): G.rectangle(q(x, y+h-10, x+w, y+h+4), fill=60)

def paint(out):
    im = Image.open(f'{out}/../Radars/{radars.SOLID}.png').convert('RGB'); im.crop((0, 0, 1024, 1024)).save(f'{out}/{STANDS}.png')
    Q = 2; rng = np.random.default_rng(1944); im = Image.new('RGB', (W*Q, H*Q), PRIMER); D = ImageDraw.Draw(im); shade = Image.new('L', im.size, 0); G = ImageDraw.Draw(shade); q = lambda *a: [round(v*Q) for v in a]; dim = lambda c, k: tuple(min(255, int(v*k)) for v in c)
    def rivet(x, y, c): D.ellipse(q(x-1.6, y-1.6, x+1.6, y+1.6), fill=dim(c, .62) if sum(c) > 300 else dim(c, 1.7))
    T = TILE['wasserfall']; b = SAMS['wasserfall']; x, y, w, h = T['case']; end = b['body'][-1][0]; X = lambda k: x+(1-k*CAL/end)*w; A_ = lambda a: y+a/360*h; D.rectangle(q(0, 0, x+w+6, y+h+7), fill=WHITE)
    swap = 2.62                                                            # below this height the black and white quarters change places
    for i in range(4): D.rectangle(q(*((0, A_(90*i)-(8 if i == 0 else 0), X(swap), A_(90*i+90)) if i % 2 == 0 else (X(swap), A_(90*i), x+w+8, A_(90*i+90)+(8 if i == 3 else 0)))), fill=BLACK)
    D.rectangle(q(0, 0, X(7.75), y+h+8), fill=BLACK)                        # black tip
    for k in (7.75, 6.9, 5.342, 4.55, 3.2, 2.62, 1.795, .25):               # joints between the sections, dark on white and light on black
        for i in range(4):
            c = im.getpixel((int(X(k-.05)*Q), int(A_(90*i+45)*Q))); D.rectangle(q(X(k)-1, A_(90*i)-(8 if i == 0 else 0), X(k)+.4, A_(90*i+90)+(8 if i == 3 else 0)), fill=dim(c, .55) if sum(c) > 300 else dim(c, 2)); [rivet(X(k)+d, A_(90*i+a), c) for a in range(5, 90, 9) for d in (-5, 5)]
        G.rectangle(q(X(k)-2, 0, X(k)+2, y+h+8), fill=90)
    for a in (45, 225, 135, 315):                                           # hatches, and a long cable cover on two sides
        c = im.getpixel((int(X(6.1)*Q), int(A_(a)*Q))); D.rounded_rectangle(q(X(6.35), A_(a)-17, X(5.75), A_(a)+17), 6*Q, outline=dim(c, .6) if sum(c) > 300 else dim(c, 1.9), width=Q); D.ellipse(q(X(2.3)-9, A_(a)-9, X(2.3)+9, A_(a)+9), outline=(120, 120, 116), width=Q)
    for a in (0, 90, 180, 270, 360): G.rectangle(q(X(5.35), A_(a)-5, X(3.3), A_(a)+5), fill=120); G.rectangle(q(X(2.05), A_(a)-5, X(0), A_(a)+5), fill=120)
    G.rectangle(q(X(.5), 0, X(0)+8, y+h+8), fill=70)
    here = os.path.dirname(os.path.abspath(__file__)); font = lambda z: ImageFont.truetype(here+'/SairaStencilOne-Regular.ttf', round(z*Q))
    for a, turn in ((135, 0), (315, 0)):                                    # reads from the nose down, on the white quarters
        t = Image.new('RGBA', q(330, 60), (0, 0, 0, 0)); g = ImageDraw.Draw(t); g.text(q(165, 18), 'WASSERFALL', BLACK+(235,), font(32), anchor='mm'); g.text(q(165, 46), 'KERBACH ENGINEERING', BLACK+(235,), font(14), anchor='mm'); im.paste(t, tuple(q(X(4.95), A_(a)-30)), t)
    paint_lark(D, G, q, dim, rivet, font, im)
    for n, c in dict(wing=WHITE, wingb=BLACK, fin=WHITE, finb=BLACK, rudder=BLACK, dark=(40, 40, 40), steel=PRIMER).items():
        x, y, w, h = T[n]; D.rectangle(q(x-5, y-5, x+w+5, y+h+5), fill=c); l = dim(c, .6) if sum(c) > 300 else dim(c, 1.8)
        if n in ('dark', 'steel'): continue
        for k in ((.3, .72) if n != 'rudder' else (.35,)): D.line(q(x+w*k, y, x+w*k, y+h), fill=l, width=Q); [rivet(x+w*k+5, y+h*j, c) for j in np.linspace(.04, .96, 12)]
        for k in (.33, .66): D.line(q(x, y+h*k, x+w, y+h*k), fill=l, width=Q); [rivet(x+w*j, y+h*k+5, c) for j in np.linspace(.04, .96, 12)]
        G.rectangle(q(x, y+h-10, x+w, y+h+4), fill=60)
    S_ = (H, W); noise = lambda n: (lambda a: ((a-a.mean())/a.std()*.2).astype('f4'))(np.asarray(Image.fromarray((rng.random((n, n*2))*255).astype('u1')).resize((W, H), Image.BICUBIC), 'f4')); blot, mid, fine = noise(18), noise(150), noise(800)
    rgb = np.asarray(im.resize((W, H), Image.BOX), 'f4')*(1+.14*blot+.08*mid+.05*fine)[..., None]*(1-.4*np.asarray(shade.resize((W, H), Image.BOX).filter(ImageFilter.GaussianBlur(3)), 'f4')/255)[..., None]
    chip = np.clip((mid*.8+fine*.7+blot*.4-.62)*7, 0, 1)[..., None]*.4; Image.fromarray(np.clip(rgb*(1-chip)+np.array((112, 112, 108), 'f4')*chip, 0, 255).astype('u1')).save(f'{out}/{SHEET}.png')

if __name__ == '__main__':
    out = os.path.abspath(sys.argv[1]); os.makedirs(out, exist_ok=True)
    if len(sys.argv) > 3: dict(model=model, stand=stand)[sys.argv[3]](sys.argv[2], out)
    else:
        paint(out); jobs = [subprocess.Popen([sys.executable, __file__, out, n, w]) for n in sys.argv[2:] or SAMS for w in ('model', 'stand')]; [config(n, out) for n in sys.argv[2:] or SAMS]; sys.exit(any([j.wait() for j in jobs]))
