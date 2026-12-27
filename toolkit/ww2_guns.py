"""The simple guns: Browning .303, MG 151/20, MK 108, VYa-23 and the flexible .303. Made to be cheap to draw, because aircraft carry many:
each look is ONE mesh with one material on the shared sheet, plain boxes and 8-sided barrels, no bevels.
Usage: python ww2_guns.py OUTDIR [id]   writes <id>.mu and <id>.cfg. New gun = one Gun line plus one function that draws it.
Coordinates: x = metres behind the muzzle, then sideways, then up from the bore. Shapes measured off side photos."""
from gunkit import *
from collections import namedtuple
Gun = namedtuple('Gun', 'id title short length plate port foot attach kg port_kg rpm spread effective range ammo shells case heat sound cost tags text')
FIRE, CANNON = 'BDArmory/Parts/browninganm2/sounds/fire', 'BDArmory/Parts/Sidam/shot'
# plate = where the aircraft's skin meets the gun port; port = shroud stations (x, half width, top, bottom); foot = underside of the mounts; attach = x of the bare gun's attach point
# kg = real gun plus my estimate for its mounts; spread, effective range and heat (about 9 seconds of steady fire) are my choices
GUNS = [
 Gun('browning303', 'Browning .303 Mk II Machine Gun', 'Browning .303', 1.135, .075, [(.075, .036, .036, .036), (.50, .036, .036, .036), (.60, .046, .068, .095), (1.10, .046, .068, .095), (1.15, .030, .045, .060)], -.108, .74, 11, 3, 1200, .20, 1800, 4000,
  '303BritishAmmo', '303APBullet; 303IncBullet', .26, 59, FIRE, 120, 'browning 303 7.7mm machinegun british', "The rifle caliber gun of the Spitfire and the Hurricane, which carried eight of them. Each one does little damage, so fit plenty."),
 Gun('mg151', 'Mauser MG 151/20 Cannon', 'MG 151/20', 1.766, .34, [(.34, .050, .050, .050), (.74, .050, .050, .050), (.86, .105, .115, .130), (1.70, .105, .115, .130), (1.79, .070, .075, .085)], -.150, 1.12, 44, 6, 720, .20, 2200, 4000,
  '20mmWW2Ammo', '20x82APIBullet; 20x82HEBullet; 20x82MineBullet', .38, 100, CANNON, 300, 'mauser mg151 20mm cannon german', "The 20 mm cannon of the Bf 109 and the Fw 190. Its thin-walled mine shell carries far more explosive than an ordinary shell."),
 Gun('mk108', 'Rheinmetall-Borsig MK 108 Cannon', 'MK 108', 1.057, .11, [(.11, .058, .058, .058), (.34, .058, .058, .058), (.43, .122, .145, .115), (1.02, .122, .145, .115), (1.08, .085, .100, .080)], -.130, .72, 63, 6, 600, .26, 1000, 2500,
  '30x90Ammo', '30x90MineBullet', .50, 120, CANNON, 400, 'rheinmetall borsig mk108 30mm cannon german me262 me163', "The short 30 mm cannon of the Me 262 and the Me 163B. A few hits bring down a bomber, but the slow shells drop quickly, so get close."),
 Gun('vya23', 'Volkov-Yartsev VYa-23 Cannon', 'VYa-23', 2.147, .55, [(.55, .056, .056, .056), (.68, .058, .130, .058), (1.24, .058, .150, .058), (1.36, .068, .150, .090), (2.13, .068, .130, .090), (2.17, .050, .095, .065)], -.112, 1.70, 71, 8, 540, .18, 2500, 4000,
  '23x152Ammo', '23x152APIBullet; 23x152HEBullet', .70, 140, CANNON, 450, 'volkov yartsev vya23 23mm cannon soviet russian il2', "The long 23 mm cannon in the wings of the Il-2. Heavy and slow to fire, but fast shells make it good against vehicles."),
 Gun('browning303_turret', 'Browning .303 Flexible Mount', '.303 Flexible', 1.135, 0, None, 0, 0, 35, 0, 1200, .28, 1500, 4000,
  '303BritishAmmo', '303APBullet; 303IncBullet', .26, 59, FIRE, 240, 'browning 303 7.7mm machinegun british turret flexible', "A single .303 on a swivelling post for a gunner's window or a rear seat. The can beside the gun holds 200 rounds, and it also draws from other .303 ammunition boxes. Limit how far it swings in the editor so that it can not hit your own tail."),
]

class S(G):
    """gunkit's G with plain shapes: no bevels, few sides."""
    def slab(s, band, pts, w, side=0, uo=0.):
        """Side view outline [(x, up), ...] pulled out to the half width w."""
        cx = sum(p[0] for p in pts)/len(pts); bm = bmesh.new(); A, B = ([bm.verts.new((q, y, cx-x)) for x, y in pts] for q in (-w, w))
        bm.faces.new(A); bm.faces.new(B); [bm.faces.new((A[i-1], A[i], B[i], B[i-1])) for i in range(len(pts))]
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:]); s.add(bm, band, M.Translation(V((side, 0, s.L/2-cx))), uo)
    def blk(s, band, x0, x1, y0, y1, w, side=0, uo=0.): s.slab(band, [(x0, y0), (x1, y0), (x1, y1), (x0, y1)], w, side, uo)
    def tube(s, band, pts, seg=8, up=0, side=0, **k): s.lathe(band, pts, seg, at=M.Translation(V((side, up, s.L/2))), **k)
    def bar(s, sw, x, side, up, r, w, seg=8):
        """Short round bar lying across the gun, w = half length."""
        s.slab(sw, [(x+r*math.cos(2*math.pi*(j+.5)/seg), up+r*math.sin(2*math.pi*(j+.5)/seg)) for j in range(seg)], w, side)
    def decal(s, sw, x0, x1, y0, y1, w):
        """Flat painted-on patch on both sides, 2 triangles each: slots, feed openings, panels."""
        for q in (1, -1):
            P = [s.p(x, q*w, y) for x, y in ((x1, y0), (x0, y0), (x0, y1), (x1, y1))]; P = P if q < 0 else P[::-1]
            s.quad(P, [s.sw(sw, u, t) for u, t in ((.3, .3), (.7, .3), (.7, .7), (.3, .7))])
    def barrel(s, band, pts, bore):
        """Dark bore, muzzle face and the outside, front to back."""
        r = pts[0][1]; s.tube('dark', [(.03, 0), (0, bore)], v=(.3, .6)); s.tube('steel', [(0, bore), (0, r)], v=(0, .1)); s.tube(band, pts, v=(.1, .8))
    def skin(s, band, st):
        """Eight-sided shroud through stations (x, half width, top, bottom)."""
        def ring(x, w, t, b): c = .586*min(w, t, b); return [s.p(x, a, y) for a, y in ((w, c-b), (w, t-c), (w-c, t), (c-w, t), (-w, t-c), (-w, c-b), (c-w, -b), (w-c, -b))]
        R_ = [ring(*q) for q in st]; x0, x1 = st[0][0], st[-1][0]; vv = lambda x: s.bv(band, .1+.6*(x-x0)/(x1-x0))
        for (A, qa), (B, qb) in zip(zip(R_, st), zip(R_[1:], st[1:])):
            for j in range(8): k = (j+1) % 8; s.quad([A[j], B[j], B[k], A[k]], [(.3+j/8, vv(qa[0])), (.3+j/8, vv(qb[0])), (.3+(j+1)/8, vv(qb[0])), (.3+(j+1)/8, vv(qa[0]))])
        s.quad(R_[-1][::-1], [s.sw('white', .5, .5)]*8)
    def collar(s, x, r_barrel, r_plate):
        """Gun port on the aircraft's skin: dark gap round the barrel, painted cone, steel flange."""
        a, d = r_barrel+.010, min(.045, x-.01); s.tube('dark', [(x, r_barrel), (x-d+.012, a)], 10, v=(.2, .8)); s.tube('steel', [(x-d+.012, a), (x-d, a+.005)], 10, v=(0, .1))
        s.tube('paint', [(x-d, a+.005), (x-.010, r_plate-.022)], 10, v=(.06, .2)); s.tube('steel', [(x-.010, r_plate-.022), (x-.007, r_plate), (x+.003, r_plate), (x+.003, r_barrel)], 10, v=(0, .3))
    def make(s, name, mat, parent, turn): s.v = [turn@q for q in s.v]; o = s.obj(name, mat, parent, sharp=50); print(name, len(o.data.polygons), 'triangles'); return o

# Every gun: muzzle(m, x1) draws the barrel back to x1 (seen in both looks), body(m) the rest of the bare gun.
def slots303(m, x0, x1, r):
    """Cooling slots of the jacket, five staggered rows, none underneath."""
    for k in range(5):
        a = math.radians(-18+54*k); n = V((math.cos(a), math.sin(a), 0)); t = V((-n.y, n.x, 0)); x = .05+.055*(k % 2)
        while x+.065 < x1:
            if x >= x0-.001: m.quad([n*(r+.0012)+t*q+V((0, 0, m.L/2-z)) for q, z in ((-.004, x+.065), (.004, x+.065), (.004, x), (-.004, x))], [m.sw('black', u, v) for u, v in ((.1, .1), (.2, .1), (.2, .2), (.1, .2))])
            x += .11
def muzzle303(m, x1, slots=True):
    m.barrel('cast', [(0, .0085), (.02, .0085), (.02, .0165), (x1, .0180)], .0045)
    if slots: slots303(m, 0, x1, .0178)
def body303(m):
    m.tube('steel', [(.525, .018), (.525, .030), (.592, .030)], 8, v=(0, .4)); m.bar('iron', .580, 0, -.070, .016, .034); m.blk('black', .560, .592, -.066, -.022, .014)      # collar, front lug
    m.slab('black', [(.590, -.050), (.630, -.077), (1.043, -.077), (1.043, .052), (.590, .046)], .031)
    m.blk('iron', .640, .760, .046, .060, .024); m.blk('black', .760, 1.030, .050, .057, .020)                                               # feed cover, top plate
    m.decal('iron', .625, 1.035, -.075, -.062, .0318); m.decal('iron', .790, 1.035, .036, .046, .0318); m.decal('black', .632, .750, .004, .040, .0322)
    m.decal('iron', .800, .950, -.006, .004, .0322); m.blk('iron', .885, .900, -.006, .008, .012, .042)                                     # charging slot and handle
    m.tube('steel', [(1.043, .018), (1.135, .018), (1.135, 0)], 8, v=(.1, .4))                              # buffer
def feet(m, *xs, w=.030, top, bottom):
    for x in xs: m.blk('steel', x-.022, x+.022, bottom, top, w*.55); m.blk('steel', x-.030, x+.030, bottom, bottom+.010, w)

def muzzle151(m, x1): m.barrel('dark', [(0, .0185), (.06, .0185), (min(x1, .74), .0205)], .010)
def body151(m):
    m.tube('steel', [(.74, .0205), (.74, .036), (.835, .040)], 8, v=(.1, .5))
    m.tube('cast', [(.835, .040), (.835, .076), (.850, .084), (.985, .084), (.985, .050)], 10, up=-.005, v=(0, .9))                          # round front housing
    m.slab('black', [(.980, -.100), (1.400, -.100), (1.480, -.066), (1.720, -.066), (1.720, .040), (.980, .040)], .056)
    m.slab('black', [(.980, .040), (1.735, .040), (1.735, .078), (1.700, .092), (.980, .092)], .040)                                         # raised top
    m.blk('cast', 1.010, 1.200, -.010, .062, .092); m.decal('black', 1.030, 1.180, .002, .050, .0928)                                       # belt feed, straight through
    m.decal('iron', 1.260, 1.690, -.004, .012, .0568); m.decal('iron', 1.260, 1.500, .054, .078, .0408); m.decal('iron', 1.000, 1.380, -.094, -.080, .0568)
    m.tube('steel', [(1.720, .031), (1.766, .031), (1.766, 0)], 8, up=-.010, v=(.1, .4))
    m.blk('iron', 1.450, 1.480, -.094, -.050, .020)

def muzzle108(m, x1): m.barrel('dark', [(0, .0235), (min(x1, .22), .0235)]+([(.22, .0235), (.22, .0320), (x1, .0330)] if x1 > .22 else []), .015)
def body108(m):
    m.tube('steel', [(.415, .033), (.415, .044), (.440, .044)], 8, v=(.1, .4))
    m.tube('cast', [(.440, .044), (.440, .094), (.455, .101), (.575, .101), (.575, .060)], 10, v=(0, .9))
    m.slab('black', [(.570, -.088), (1.030, -.088), (1.030, .070), (.570, .082)], .098)
    m.slab('cast', [(.590, .080), (.610, .122), (.840, .122), (.870, .074)], .082)                                                           # stamped feed cover
    for q in (-.045, -.015, .015, .045): m.quad([m.p(x, q+d, .1235) for x, d in ((.820, -.006), (.820, .006), (.630, .006), (.630, -.006))], [m.sw('black', u, t) for u, t in ((.3, .3), (.7, .3), (.7, .7), (.3, .7))])
    m.decal('iron', .600, 1.010, -.080, -.066, .0988); m.decal('iron', .600, 1.010, .036, .048, .0988); m.decal('black', .660, .820, -.030, .020, .0988)
    m.blk('iron', .910, 1.000, .070, .108, .045); m.blk('steel', 1.030, 1.057, -.060, .050, .070); m.bar('iron', .960, 0, .020, .018, .112)

def muzzle23(m, x1): m.barrel('dark', [(0, .0190), (.10, .0190), (min(x1, .83), .0205)], .0115)
def body23(m):
    m.tube('steel', [(.83, .0205), (.83, .0235), (1.385, .0235)], 8, v=(.1, .7))
    m.tube('steel', [(.700, 0), (.700, .013), (.720, .017), (1.090, .017), (1.090, .007), (1.385, .007)], 8, up=.104, v=(.1, .7))            # gas cylinder and rod
    for a, b in ((.825, .885), (.967, 1.022)): m.blk('iron', a, b, -.028, .088, .028)
    m.blk('cast', 1.115, 1.385, .018, .076, .030); m.blk('iron', 1.280, 1.335, .076, .142, .024)
    m.slab('cast', [(1.380, -.040), (1.450, -.072), (1.740, -.072), (1.800, -.045), (2.134, -.062), (2.134, .098), (2.090, .108), (1.380, .108)], .045)
    m.blk('iron', 2.100, 2.147, -.066, .102, .050); m.decal('black', 1.515, 1.690, .008, .058, .0458); m.decal('iron', 1.420, 2.080, .076, .088, .0458); m.decal('iron', 1.780, 2.060, -.020, .040, .0458)

DRAW = dict(browning303=(muzzle303, body303, (.86,), .023, .018, .040), mg151=(muzzle151, body151, (1.02, 1.36), .045, .0200, .078), mk108=(muzzle108, body108, (.62, .97), .070, .0235, .095), vya23=(muzzle23, body23, (1.50, 1.98), .036, .0200, .085))

def fixed(g, out):
    muzzle, body, mounts, w, rb, _ = DRAW[g.id]; L = g.length; root, mat = start(g.id); b, c = S(L), S(L); under = {'browning303': -.070, 'mg151': -.060, 'mk108': -.080, 'vya23': -.040}[g.id]
    front = {'browning303': .53, 'mg151': .74, 'mk108': .42, 'vya23': .83}[g.id]
    muzzle(b, front); body(b); feet(b, *mounts, w=w, top=under, bottom=g.foot)
    if g.id == 'browning303': b.blk('steel', .555, .605, g.foot, -.080, .023)
    rp = max(g.port[0][1:])+.028; muzzle(c, g.plate, slots=False) if g.id == 'browning303' else muzzle(c, g.plate); c.collar(g.plate, rb, rp); c.skin('paint', g.port)
    O = b.make('Bare', mat, root, GUN), c.make('Cowl', mat, root, GUN)
    T = lambda pts: [GUN@q for q in pts]
    tube = lambda x0, x1, r, n=8: T([V((r*math.cos(2*math.pi*j/n), r*math.sin(2*math.pi*j/n), L/2-x)) for x in (x0, x1) for j in range(n)])
    body_ = [q for q in b.v if L/2+q.y > front+.03]     # after the turn: forward = -Y, up = Z
    lo, hi = ([fn(q[i] for q in body_) for i in range(3)] for fn in (min, max))
    hull(O[0], 'BareHull1', tube(0, front+.05, .021), L); hull(O[0], 'BareHull2', [V((a, y, h)) for a in (lo[0], hi[0]) for y in (lo[1], hi[1]) for h in (lo[2], hi[2])], L)
    hull(O[1], 'CowlHull1', tube(max(0, g.plate-.045), g.plate, rp), L)
    hull(O[1], 'CowlHull2', T([V((i*w_, y, L/2-x)) for x, w_, t, d in g.port for i in (1, -1) for y in (t, -d)]), L)
    points(root, 0, L=L, eject=(g.attach, g.foot))
    export(root, f'{out}/{g.id}.mu')

def turret(g, out):
    """Same mount as the .50 cal, drawn simply. BDArmory turns yawTransform and pitchTransform, which must rest at zero rotation."""
    H, P = .42, .70; root, mat = start(g.id); base = empty('turretBase', (0, 0, 0), 0, root); base.rotation_euler = (0, 0, math.pi)
    yaw = empty('yawTransform', (0, 0, 0), 0, base); pitch = empty('pitchTransform', (0, 0, H), 0, yaw)
    f = S(0); f.post('paint', [(.025, .050), (.025, .140), (0, .150)], seg=12, v=(.04, .2)); f.post('cast', [(.170, .036), (.060, .040), (.025, .075)], seg=8, v=(0, .9))
    y = S(0); y.post('steel', [(.200, 0), (.200, .040), (.150, .040)], seg=8, v=(0, .4)); y.blk('steel', -.030, .030, .200, .222, .068)
    for q in (1, -1): y.blk('steel', -.024, .024, .222, H+.020, .006, q*.062); y.bar('iron', 0, q*.070, H, .016, .008, 6)
    L = 2*P; m = S(L); muzzle303(m, .53); body303(m); m.blk('steel', P-.030, P+.200, -.092, -.077, .040)
    for q in (1, -1): m.blk('steel', P-.030, P+.030, -.092, .020, .005, q*.047); m.bar('iron', P, q*.052, 0, .012, .004, 6)
    for h in (.045, -.050): m.blk('iron', 1.043, 1.150, h-.005, h+.005, .010)                                                               # frame and spade grips
    m.blk('iron', 1.138, 1.150, -.055, .050, .055)
    for q in (1, -1): m.blk('black', 1.135, 1.160, -.050, .050, .011, q*.058)
    m.blk('iron', .560, .566, .028, .105, .0025); m.blk('iron', .985, .991, .057, .085, .003)                                              # front sight, then the ring sight
    ring = [(.026*math.cos(t), .108+.026*math.sin(t)) for t in (math.pi/4*k for k in range(9))]; m.pipe('iron', [(.988, a, h) for a, h in ring], .0022, 3, 1)
    m.blk('paint', .600, .800, -.110, .040, .050, -.125, .3); m.blk('steel', .595, .805, .040, .048, .054, -.125); m.blk('steel', .660, .740, -.080, -.070, .022, -.060)      # can on the left
    m.slab('brass', [(.660, .040), (.725, .040), (.725, .052), (.660, .052)], .026, -.052)                                                  # belt into the feed opening
    O = [q.make(n, mat, par, AIM) for q, n, par in ((f, 'Core', base), (y, 'Bare', yaw), (m, 'Cowl', pitch))]
    box = lambda l, x0, x1, a0, a1, y0, y1: [AIM@V((r, q, l/2-x)) for r in (a0, a1) for q in (y0, y1) for x in (x0, x1)]
    hull(O[0], 'CoreHull1', [AIM@V((r*math.cos(math.pi/6*j), q, r*math.sin(math.pi/6*j))) for q, r in ((0, .15), (.025, .14), (.17, .036)) for j in range(12)], 0)
    hull(O[1], 'BareHull1', box(0, -.03, .03, -.068, .068, .15, H+.02), 0)
    hull(O[2], 'CowlHull1', box(L, 0, .59, -.02, .02, -.02, .02), L); hull(O[2], 'CowlHull2', box(L, .59, 1.135, -.034, .034, -.09, .06), L); hull(O[2], 'CowlHull3', box(L, .595, .805, -.18, -.07, -.11, .05), L)
    points(pitch, 0, turn=0, L=L, eject=(.85, -.095))
    export(root, f'{out}/{g.id}.mu')

def config(g, here):
    """The .cfg comes from the tested .50 cal's: same modules, other figures."""
    import re
    t = open(f"{here}/{'anm2_turret' if g.port is None else 'anm2'}.cfg").read(); L = g.length; node = lambda y, z, d: f'node_attach = 0.0, {y:g}, {z:.4g}, {d}, 0'
    def put(k, v, n=1): nonlocal t; t, c = re.subn(rf'(?m)^(\s*{k} = ).*$', lambda m: m[1]+str(v), t); assert c == n, (g.id, k, c)
    if g.port:
        low, face = node(g.foot, g.attach-L/2, '0.0, -1.0, 0.0'), node(0, g.plate-L/2, '0.0, 0.0, -1.0')
        t = t.replace('node_attach = 0.0, -0.11, 0.2, 0.0, -1.0, 0.0, 0', low).replace('node_attach = 0.0, 0.0, -0.685, 0.0, 0.0, -1.0, 0', face); assert t.count(low) == 2 and t.count(face) == 1
        t = t.replace('mass = 0.005', f'mass = {g.port_kg/1000:g}'); t, c = re.subn(r'(?m)^(\tmass = ).*$', rf'\g<1>{g.kg/1000:g}', t); assert c == 1
        text = g.text+' Mount it bare, or switch to the gun port and set it into a leading edge or nose so that only the barrel shows.'
    else:
        put('mass', f'{g.kg/1000:g}'); text = g.text; t = t.replace('name = 50CalAmmo', 'name = '+g.ammo); put('amount', 200); put('maxAmount', 200)
    for k, v in dict(model='KerbachEngineering/Parts/'+g.id, title=g.title, description=text+f" Needs a supply of {'.303' if '303' in g.id else g.ammo[:2]+' mm'} ammunition.", tags=f'{g.tags} gun fixed weapon ww2 kerbach'.replace('fixed ', '' if g.port is None else 'fixed '), cost=g.cost, shortName=g.short,
                     roundsPerMinute=g.rpm, maxDeviation=g.spread, maxEffectiveDistance=g.effective, maxTargetingRange=g.range, bulletType=g.shells, ammoName=g.ammo, shellScale=g.case, heatPerShot=g.heat, fireSoundPath=g.sound).items(): put(k, v)
    return t.replace('kerbach_anm2_turret', 'kerbach_'+g.id).replace('kerbach_anm2', 'kerbach_'+g.id)

if __name__ == '__main__':                              # the .mu add-on can only be started once, so every gun gets its own run
    import subprocess
    if len(sys.argv) > 2:
        g = next(g for g in GUNS if g.id == sys.argv[2]); print('==', g.id); (fixed if g.port else turret)(g, sys.argv[1])
        open(f'{sys.argv[1]}/{g.id}.cfg', 'w').write(config(g, os.path.dirname(os.path.abspath(__file__))))
    else: [subprocess.run([sys.executable, __file__, sys.argv[1], g.id], check=True) for g in GUNS]
