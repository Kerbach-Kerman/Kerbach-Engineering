"""All the guns: Browning AN/M2 .50 cal and .303, MG 151/20, MK 108, VYa-23, and flexible mounts for the two Brownings.
Budget (User's): about 1,000 triangles for a bare gun, less for a port, about 2,100 for a flexible mount. Each look is ONE mesh with one material on the shared sheet.
Usage: python ww2_guns.py OUTDIR [id]   writes <id>.mu, and <id>.cfg except for the .50 cal, whose .cfg files are the hand-written pattern for the rest.
New gun = one Gun line, a muzzle and a body function, and a DRAW entry. Never move plate, foot, attach, length or a mount's H and P of a finished gun: saved craft depend on them.
Coordinates: x = metres behind the muzzle, then sideways, then up from the bore. Shapes measured off side photos."""
from gunkit import *
from collections import namedtuple
Gun = namedtuple('Gun', 'id title short length plate port foot attach kg port_kg rpm spread effective range ammo shells case heat sound cost tags text')
FIRE, CANNON = 'BDArmory/Parts/browninganm2/sounds/fire', 'BDArmory/Parts/m230ChainGun/sounds/m230shot'
# plate = where the aircraft's skin meets the gun port; port = shroud stations (x, half width, top, bottom); foot = underside of the mounts; attach = x of the bare gun's attach point
# kg = real gun plus my estimate for its mounts; spread, effective range and heat (about 9 seconds of steady fire) are my choices
FIFTY = [('anm2', 1.70, .165, [(.165, .052, .052, .052), (.58, .052, .052, .052), (.78, .070, .108, .088), (1.40, .070, .108, .088), (1.50, .042, .070, .056)], -.110, 1.05), ('anm2_turret', 2.0, 0, None, 0, 0)]      # their .cfg files are written by hand
GUNS = [
 Gun('browning303', 'Browning .303 Mk II Machine Gun', 'Browning .303', 1.135, .075, [(.075, .036, .036, .036), (.50, .036, .036, .036), (.60, .046, .068, .095), (1.10, .046, .068, .095), (1.15, .030, .045, .060)], -.108, .74, 11, 3, 1150, .20, 1800, 4000,
  '303BritishAmmo', '303APBullet; 303IncBullet', .26, 62, FIRE, 120, 'browning 303 7.7mm machinegun british', "The rifle caliber gun of the Spitfire and the Hurricane, which carried eight of them. Each one does little damage, so fit plenty."),
 Gun('mg151', 'Mauser MG 151/20 Cannon', 'MG 151/20', 1.766, .34, [(.34, .050, .050, .050), (.74, .050, .050, .050), (.86, .105, .115, .130), (1.70, .105, .115, .130), (1.79, .070, .075, .085)], -.150, 1.12, 44, 6, 720, .20, 2200, 4000,
  '20mmWW2Ammo', '20x82APIBullet; 20x82HEBullet; 20x82MineBullet', .38, 100, CANNON, 300, 'mauser mg151 20mm cannon german', "The 20 mm cannon of the Bf 109 and the Fw 190. Its thin-walled mine shell carries far more explosive than an ordinary shell."),
 Gun('mk108', 'Rheinmetall-Borsig MK 108 Cannon', 'MK 108', 1.057, .11, [(.11, .058, .058, .058), (.34, .058, .058, .058), (.43, .122, .145, .115), (1.02, .122, .145, .115), (1.08, .085, .100, .080)], -.130, .72, 63, 6, 600, .26, 1000, 2500,
  '30x90Ammo', '30x90MineBullet', .50, 120, CANNON, 400, 'rheinmetall borsig mk108 30mm cannon german me262 me163', "The short 30 mm cannon of the Me 262 and the Me 163B. A few hits bring down a bomber, but the slow shells drop quickly, so get close."),
 Gun('vya23', 'Volkov-Yartsev VYa-23 Cannon', 'VYa-23', 2.147, .55, [(.55, .056, .056, .056), (.68, .058, .130, .058), (1.24, .058, .150, .058), (1.36, .068, .150, .090), (2.13, .068, .130, .090), (2.17, .050, .095, .065)], -.112, 1.70, 71, 8, 600, .18, 2500, 4000,
  '23x152Ammo', '23x152APIBullet; 23x152HEBullet', .70, 126, CANNON, 450, 'volkov yartsev vya23 23mm cannon soviet russian il2', "The long 23 mm cannon in the wings of the Il-2. Heavy, but its fast shells make it good against vehicles."),
 Gun('browning303_turret', 'Browning .303 Flexible Mount', '.303 Flexible', 1.135, 0, None, 0, 0, 35, 0, 1150, .28, 1500, 4000,
  '303BritishAmmo', '303APBullet; 303IncBullet', .26, 62, FIRE, 240, 'browning 303 7.7mm machinegun british turret flexible', "A single .303 on a swivelling post for a gunner's window or a rear seat. The can beside the gun holds 200 rounds, and it also draws from other .303 ammunition boxes. Limit how far it swings in the editor so that it can not hit your own tail."),
]
GUNS += [Gun(i, None, None, l, p, s, f, a, *[None]*14) for i, l, p, s, f, a in FIFTY]

class S(G):
    """gunkit's G with cheap shapes: 12-sided round parts, one flat chamfer where an edge catches the light, everything else painted."""
    def slab(s, band, pts, w, side=0, uo=0., ch=0):
        """Side view outline [(x, up), ...] pulled out to the half width w. ch = chamfer all round both sides."""
        cx, cy = (sum(p[i] for p in pts)/len(pts) for i in (0, 1)); bm = bmesh.new(); n = len(pts); area = sum(pts[i-1][0]*pts[i][1]-pts[i][0]*pts[i-1][1] for i in range(n))
        if area < 0: pts = pts[::-1]
        def inset(d):
            out = []
            for i in range(n):
                a, b, c = (V(pts[j % n]) for j in (i-1, i, i+1)); e, f = (b-a).normalized(), (c-b).normalized(); p, q = V((-e.y, e.x)), V((-f.y, f.x)); m = p+q; out.append(b+m*(d/max(.3, m.dot(p))))
            return out
        ch = ch if ch > .0025 else 0; rows = [(-w, ch), (ch-w, 0), (w-ch, 0), (w, ch)] if ch else [(-w, 0), (w, 0)]
        R_ = [[bm.verts.new((q, y-cy, cx-x)) for x, y in inset(d)] for q, d in rows]
        bm.faces.new(R_[0]); bm.faces.new(R_[-1]); [bm.faces.new((A[i-1], A[i], B[i], B[i-1])) for A, B in zip(R_, R_[1:]) for i in range(n)]
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:]); s.add(bm, band, M.Translation(V((side, cy, s.L/2-cx))), uo)
    def blk(s, band, x0, x1, y0, y1, w, side=0, uo=0., ch=0): s.slab(band, [(x0, y0), (x1, y0), (x1, y1), (x0, y1)], w, side, uo, ch)
    def tube(s, band, pts, seg=12, up=0, side=0, **k): s.lathe(band, pts, seg, at=M.Translation(V((side, up, s.L/2))), **k)
    def bar(s, sw, x, side, up, r, w, seg=8):
        """Short round bar lying across the gun, w = half length."""
        s.slab(sw, [(x+r*math.cos(2*math.pi*(j+.5)/seg), up+r*math.sin(2*math.pi*(j+.5)/seg)) for j in range(seg)], w, side)
    def decal(s, sw, x0, x1, y0, y1, w):
        """Flat painted-on patch on both sides, 2 triangles each: slots, feed openings, panels."""
        for q in (1, -1):
            P = [s.p(x, q*w, y) for x, y in ((x1, y0), (x0, y0), (x0, y1), (x1, y1))]; P = P if q < 0 else P[::-1]
            s.quad(P, [s.sw(sw, u, t) for u, t in ((.3, .3), (.7, .3), (.7, .7), (.3, .7))])
    def round(s, x, side, up, r, h):
        """One cartridge pointing forwards, 32 triangles."""
        n = 5; ring = lambda z, q: [V((side+q*math.cos(2*math.pi*j/n), up+q*math.sin(2*math.pi*j/n), s.L/2-z)) for j in range(n)]; A = [ring(x-h*1.55, r*.15), ring(x-h, r*.55), ring(x-h, r), ring(x+h, r)]
        for k, sw in enumerate(('copper', 'brass', 'brass')): [s.quad([A[k][j], A[k+1][j], A[k+1][(j+1) % n], A[k][(j+1) % n]], s.dot(sw, 4)) for j in range(n)]
        s.quad(A[3][::-1], s.dot('brass', n))
    def top(s, sw, x0, x1, a0, a1, y):
        s.quad([s.p(x, a, y) for x, a in ((x1, a0), (x1, a1), (x0, a1), (x0, a0))], [s.sw(sw, u, t) for u, t in ((.3, .3), (.7, .3), (.7, .7), (.3, .7))])
    def rivets(s, xs, y, w, r=.0050, h=.0030, sw='iron', sides=(1, -1)):
        """Bolt heads on the sides: low pyramids, 4 triangles each."""
        for x in xs:
            for q in sides:
                c = [s.p(x+q*a*r, q*w, y+b*r) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]; tip = s.p(x, q*(w+h), y)
                for j in range(4): s.quad([c[j], c[(j+1) % 4], tip], s.dot(sw, 3))
    @staticmethod
    def dot(sw, n):
        """Texture spot for a small face. It needs some area: a single point breaks the normal map and draws the face black."""
        return [Mesh.sw(sw, .5+.2*math.cos(2*math.pi*j/n), .5+.2*math.sin(2*math.pi*j/n)) for j in range(n)]
    def rail(s, sw, x0, x1, y0, y1, w): s.decal(sw, x0, x1, y0, y1, w+.0008)
    def barrel(s, band, pts, bore):
        """Dark bore, muzzle face with a small crown and the outside, front to back."""
        r = pts[0][1]; k = min(.002, (r-bore)*.4); s.tube('dark', [(.03, 0), (.03, bore), (0, bore)], v=(.3, .6)); s.tube('steel', [(0, bore), (0, r-k), (k, r)], v=(0, .1)); s.tube(band, [(k, r)]+pts[1:], v=(.1, .8))
    def skin(s, band, st):
        """Twelve-sided shroud through stations (x, half width, top, bottom)."""
        def ring(x, w, t, b):
            c = .732*min(w, t, b); e = .366*c; q = [(w, c-b), (w, t-c), (w-e, t-e), (w-c, t)]; return [s.p(x, a, y) for a, y in q+[(c-w, t), (e-w, t-e), (-w, t-c), (-w, c-b), (e-w, e-b), (c-w, -b), (w-c, -b), (w-e, e-b)]]
        R_ = [ring(*q) for q in st]; x0, x1 = st[0][0], st[-1][0]; vv = lambda x: s.bv(band, .1+.6*(x-x0)/(x1-x0)); n = 12
        for (A, qa), (B, qb) in zip(zip(R_, st), zip(R_[1:], st[1:])):
            for j in range(n): k = (j+1) % n; s.quad([A[j], B[j], B[k], A[k]], [(.3+j/n, vv(qa[0])), (.3+j/n, vv(qb[0])), (.3+(j+1)/n, vv(qb[0])), (.3+(j+1)/n, vv(qa[0]))])
        s.quad(R_[-1][::-1], s.dot('white', n))
    def collar(s, x, r_barrel, r_plate):
        """Gun port on the aircraft's skin: dark gap round the barrel, rolled lip, painted cone, bolted steel flange. The lip never reaches past the muzzle."""
        a, d, n = r_barrel+.010, min(.045, x-.01), 16; q = r_plate-.022; f = lambda t: a+.007+(q-a-.007)*t
        s.tube('dark', [(x, r_barrel), (x-d+.012, a)], n, v=(.2, .8)); s.tube('steel', [(x-d+.012, a), (x-d+.001, a+.002), (x-d+.001, a+.006), (x-d+.006, a+.007)], n, v=(0, .1))
        s.tube('paint', [(x-d+.006, a+.007), (x-.024, f(.35)), (x-.009, q)], n, v=(.06, .2)); s.tube('steel', [(x-.009, q), (x-.009, r_plate-.002), (x-.006, r_plate), (x+.003, r_plate), (x+.003, r_barrel)], n, v=(0, .3))
        s.ring('bolts', x-.009, (q+r_plate)/2, 8, .0055, h=.003, a0=22.5)
    def uv_faces(s):
        i = 0
        for f in s.f: yield s.uv[i:i+len(f)]; i += len(f)
    def make(s, name, mat, parent, turn):
        for uv in s.uv_faces(): assert abs(sum(uv[i-1][0]*uv[i][1]-uv[i][0]*uv[i-1][1] for i in range(len(uv)))) > 1e-12, 'face without texture area'
        s.v = [turn@q for q in s.v]; o = s.obj(name, mat, parent); print(name, len(o.data.polygons), 'triangles'); return o

# Every gun: muzzle(m, x1) draws the barrel back to x1 (seen in both looks), body(m) the rest of the bare gun.
span = lambda a, b, n: [a+(b-a)*i/(n-1) for i in range(n)]
def slots(m, x0, x1, r, first, long, step, wide, rows=6):
    """Cooling slots or holes of a jacket, staggered."""
    for k in range(rows):
        a = math.radians(30+360/rows*k); n = V((math.cos(a), math.sin(a), 0)); t = V((-n.y, n.x, 0)); x = first+step/2*(k % 2)
        while x+long < x1:
            if x >= x0: m.quad([n*(r(z)+.0008)+t*q+V((0, 0, m.L/2-z)) for q, z in ((-wide, x+long), (wide, x+long), (wide, x), (-wide, x))], [m.sw('black', u, v) for u, v in ((.1, .1), (.2, .1), (.2, .2), (.1, .2))])
            x += step
def muzzle303(m, x1, cut=True):
    m.barrel('steel', [(0, .0085), (.018, .0085)], .0045); m.tube('cast', [(.018, .0085), (.018, .0155), (.021, .0175), (.045, .0175), (.047, .0165), (x1, .0180)], v=(.1, .8))
    if cut: slots(m, 0, x1, lambda x: .0180, .058, .065, .11, .0042)
def body303(m):
    m.tube('steel', [(.505, .018), (.505, .024), (.530, .024), (.530, .029), (.534, .031), (.560, .031), (.560, .028), (.592, .028)], v=(0, .6))         # collar
    m.bar('iron', .580, 0, -.070, .016, .030); m.bar('steel', .580, 0, -.070, .009, .036, 6); m.blk('black', .560, .592, -.066, -.022, .014)               # front lug
    m.slab('black', [(.590, -.050), (.630, -.077), (1.043, -.077), (1.043, .050), (.590, .046)], .031, ch=.0025)
    m.slab('iron', [(.632, .046), (.638, .060), (.752, .060), (.765, .046)], .025, ch=.002); m.bar('iron', .628, 0, .050, .006, .022, 6)                    # feed cover and hinge
    m.blk('black', .770, 1.030, .048, .057, .020, ch=.002); m.blk('iron', .800, .830, .056, .064, .010); m.blk('black', 1.020, 1.043, -.080, .054, .0335, ch=.002)      # top plate, latch, back plate
    for q in (1, -1):
        m.blk('iron', .625, .765, -.008, -.001, .003, q*.034); m.blk('iron', .625, .765, .038, .043, .003, q*.034)      # feed tray
    m.rail('iron', .625, 1.018, -.074, -.062, .031); m.rail('iron', .790, 1.018, .034, .046, .031)                                                     # riveted rails
    m.decal('black', .635, .755, .000, .037, .0322); m.rivets(span(.640, 1.005, 8), -.068, .0318); m.rivets(span(.805, 1.005, 4), .040, .0318); m.rivets((.655, .700), -.035, .031, .006)
    m.decal('iron', .800, .950, -.008, .006, .0316); m.decal('black', .806, .944, -.004, .002, .0320); m.blk('iron', .880, .900, -.008, .006, .005, .036); m.bar('iron', .890, .048, -.001, .006, .014, 6)      # slot and charging handle
    m.tube('steel', [(1.043, .021), (1.052, .021), (1.052, .017), (1.130, .017), (1.135, .014), (1.135, 0)], v=(.1, .6))                                    # buffer
def feet(m, xs, w, top, bottom):
    """Mounts under the bare gun: a block on a bolted foot."""
    for x in xs:
        m.slab('steel', [(x-.026, bottom+.008), (x+.026, bottom+.008), (x+.018, top), (x-.018, top)], w*.55); m.blk('steel', x-.032, x+.032, bottom, bottom+.010, w)
        for q in (1, -1): m.bar('iron', x, q*(w-.001), bottom+.018, .007, .003, 6)

def muzzle151(m, x1): m.barrel('dark', [(0, .0185), (.055, .0185), (.057, .0170), (min(x1, .74), .0205)], .010)
def body151(m):
    m.tube('steel', [(.690, .0205), (.690, .026), (.740, .027), (.740, .036), (.744, .038), (.770, .038), (.770, .035), (.835, .040)], v=(.1, .9))
    m.tube('cast', [(.835, .040), (.835, .072), (.845, .080), (.862, .080), (.862, .075), (.955, .075), (.955, .084), (.985, .084), (.985, .050)], up=-.005, v=(0, .9))      # round front housing
    for k in range(8): t = math.radians(22.5+45*k); f = m.frame(.955, .0795*math.cos(t), .0795*math.sin(t)-.005); m.quad([f@V(p) for p in ((-.005, -.005, .003), (.005, -.005, .003), (.005, .005, .003), (-.005, .005, .003))], m.dot('iron', 4))
    m.slab('black', [(.980, -.100), (1.400, -.100), (1.480, -.066), (1.720, -.066), (1.720, .040), (.980, .040)], .056, ch=.004)
    m.slab('black', [(.980, .036), (1.735, .036), (1.735, .076), (1.700, .092), (.980, .092)], .040, ch=.005)                                               # raised top
    m.blk('cast', 1.005, 1.205, -.016, .068, .092, ch=.004); m.decal('black', 1.025, 1.185, -.002, .054, .0925)                                            # belt feed, straight through
    m.slab('iron', [(1.020, .090), (1.030, .106), (1.180, .106), (1.200, .090)], .030, ch=.003); m.bar('iron', 1.215, 0, .096, .007, .026, 6)               # feed cover and hinge
    m.rail('iron', 1.225, 1.700, -.006, .010, .056)                                                                                                         # rail
    m.decal('black', 1.260, 1.500, .054, .076, .0406); m.decal('iron', 1.530, 1.680, .056, .072, .0406)
    m.rivets(span(1.250, 1.680, 6), .002, .0568); m.rivets(span(1.030, 1.370, 5), -.087, .056); m.rivets((1.235, 1.700), .064, .040)
    m.blk('cast', 1.300, 1.450, -.052, -.018, .010, .064, ch=.003); m.tube('steel', [(1.240, 0), (1.240, .011), (1.300, .011)], 8, up=-.035, side=.066, v=(.1, .5))      # electric cocking gear
    m.tube('steel', [(1.450, .008), (1.560, .008), (1.560, 0)], 6, up=-.035, side=.066, v=(.1, .5))
    m.tube('steel', [(1.720, .036), (1.732, .036), (1.732, .030), (1.761, .030), (1.766, .026), (1.766, 0)], up=-.010, v=(.1, .6)); m.blk('iron', 1.710, 1.728, -.070, .040, .058, ch=.003)
    m.slab('iron', [(1.440, -.066), (1.500, -.066), (1.490, -.096), (1.460, -.096)], .018, ch=.002)

def muzzle108(m, x1): m.barrel('dark', [(0, .0235), (min(x1, .22), .0235)]+([(.22, .0290), (.225, .0320), (.330, .0320), (.330, .0350), (.350, .0350), (.350, .0330), (x1, .0330)] if x1 > .22 else []), .015)
def body108(m):
    m.tube('steel', [(.405, .033), (.405, .044), (.409, .047), (.440, .047)], v=(.1, .4)); m.bar('iron', .280, 0, .036, .008, .010, 6)
    m.tube('cast', [(.440, .047), (.440, .088), (.452, .100), (.485, .100), (.485, .095), (.525, .095), (.525, .101), (.577, .101), (.577, .060)], v=(0, .9))      # ribbed drum
    m.slab('black', [(.570, -.088), (1.030, -.088), (1.030, .066), (.990, .078), (.570, .082)], .098, ch=.006)
    m.slab('cast', [(.588, .078), (.606, .116), (.616, .122), (.836, .122), (.868, .074)], .082, ch=.006)                                                  # stamped feed cover, pressed ribs
    for q in (-.051, -.017, .017, .051): m.slab('cast', [(.630, .121), (.640, .127), (.805, .127), (.815, .121)], .009, q); m.top('black', .640, .805, q+.0115, q+.0225, .1225)
    m.blk('iron', .600, .618, .074, .092, .090); m.bar('iron', .875, 0, .082, .008, .070, 6)                                                                # cover catch and hinge
    for q in (1, -1): m.blk('cast', .650, .830, -.040, .022, .004, q*.099, ch=.003)
    m.rail('iron', .590, 1.020, -.080, -.064, .098); m.rail('iron', .590, 1.020, .034, .048, .098); m.decal('black', .665, .815, -.028, .010, .1036); m.rivets(span(.605, 1.005, 6), -.072, .0988); m.rivets(span(.605, 1.005, 6), .041, .0988); m.rivets((.860, .940), -.020, .098, .007)
    m.slab('iron', [(.905, .072), (.915, .106), (.990, .106), (1.000, .072)], .045, ch=.004); m.tube('steel', [(.880, 0), (.880, .010), (.905, .010)], 8, up=.092, side=.020, v=(.1, .4))
    m.blk('steel', 1.028, 1.050, -.066, .054, .074, ch=.004); m.tube('steel', [(1.050, .030), (1.057, .028), (1.057, 0)], 10, side=-.030, v=(.1, .4)); m.tube('steel', [(1.050, .030), (1.057, .028), (1.057, 0)], 10, side=.030, v=(.1, .4))      # twin spring caps
    m.bar('iron', .960, 0, -.020, .018, .108)

def muzzle23(m, x1): m.barrel('dark', [(0, .0190), (.09, .0190), (.10, .0175), (min(x1, .83), .0205)], .0115)
def body23(m):
    m.tube('steel', [(.830, .0205), (.830, .0245), (1.060, .0245), (1.060, .0225), (1.385, .0235)], v=(.1, .7))
    m.tube('steel', [(.700, 0), (.700, .013), (.704, .015), (.722, .015), (.722, .018), (.740, .018), (.740, .0165), (1.078, .0165), (1.078, .019), (1.094, .019), (1.094, .007), (1.385, .007)], 10, up=.104, v=(.1, .9))      # gas cylinder and rod
    for a, b in ((.825, .885), (.967, 1.022)): m.slab('iron', [(a, -.030), (b, -.030), (b, .100), (a, .100)], .026, ch=.004); m.rivets(((a+b)/2,), .055, .026, .008, .004); m.rivets(((a+b)/2,), -.018, .026, .006, .004)
    m.slab('cast', [(1.115, .018), (1.385, .018), (1.385, .076), (1.200, .076), (1.115, .060)], .030, ch=.004); m.slab('iron', [(1.275, .074), (1.283, .142), (1.330, .142), (1.340, .074)], .024, ch=.003)
    m.decal('black', 1.220, 1.360, .034, .056, .0306)
    m.slab('cast', [(1.380, -.040), (1.450, -.072), (1.740, -.072), (1.800, -.045), (2.110, -.060), (2.110, .100), (2.090, .108), (1.380, .108)], .045, ch=.004)
    m.slab('cast', [(1.400, .106), (1.410, .116), (2.060, .116), (2.080, .106)], .030, ch=.003); m.blk('iron', 1.440, 1.490, .114, .124, .018, ch=.002)       # top cover and latch
    for q in (1, -1): m.blk('iron', 1.495, 1.710, -.006, .070, .003, q*.046, ch=.002)
    m.rail('iron', 1.395, 2.095, .078, .090, .045); m.decal('black', 1.515, 1.690, .008, .056, .0496); m.decal('iron', 1.775, 2.065, -.026, .050, .0454); m.decal('black', 1.785, 2.055, -.018, .042, .0457); m.decal('iron', 1.800, 2.040, -.008, .032, .0460)      # feed opening, pressed panel
    m.rivets(span(1.420, 2.070, 8), .084, .0458); m.rivets(span(1.470, 1.730, 4), -.052, .045); m.rivets((1.420, 1.750), .020, .045, .009, .005)
    m.blk('iron', 2.105, 2.140, -.066, .104, .050, ch=.004); m.tube('steel', [(2.140, .022), (2.147, .018), (2.147, 0)], up=.020, v=(.1, .4)); m.bar('iron', 1.900, .052, .062, .008, .016, 6)

J = lambda x: .0225+(x-.045)/.59*.0065                  # .50 cal: the jacket tapers towards the muzzle
def muzzle50(m, x1, cut=True):
    m.barrel('steel', [(0, .0135), (.004, .0155), (.045, .0155)], .0066); m.tube('cast', [(.045, .0155), (.045, J(.045)-.002), (.048, J(.045)), (x1, J(x1))], v=(0, .8))
    if cut: slots(m, 0, x1, J, .078, .017, .046, .0082)
def body50(m):
    m.tube('cast', [(.632, J(.632)), (.632, .037), (.637, .040), (.770, .040), (.778, .036)], v=(0, .6), uo=.6); m.bar('iron', .745, 0, 0, .012, .046, 6)
    m.blk('black', .774, 1.362, -.064, .076, .034, ch=.003); m.blk('black', .775, .825, -.050, .049, .040, ch=.004)                                          # receiver, trunnion block
    m.slab('black', [(.820, .074), (.826, .089), (1.080, .089), (1.090, .074)], .038, ch=.003); m.blk('black', 1.094, 1.356, .074, .084, .030, ch=.002)       # feed cover, top plate
    m.bar('iron', .826, 0, .090, .006, .025, 6); m.blk('iron', 1.060, 1.090, .086, .097, .015, ch=.002)                                                      # hinge and latch
    m.decal('black', .862, .968, .024, .066, .0346)
    for q in (1, -1):
        m.blk('iron', .856, .974, .067, .073, .006, q*.039); m.blk('iron', .856, .974, .017, .023, .006, q*.039)      # feed opening
    m.rail('iron', .830, 1.358, -.063, -.047, .034); m.rail('iron', 1.105, 1.355, .060, .072, .034)                                                     # riveted rails
    m.rivets(span(.845, 1.345, 9), -.055, .0348); m.rivets(span(1.125, 1.335, 4), .066, .0348)
    m.decal('iron', 1.140, 1.310, .003, .017, .0346); m.decal('black', 1.146, 1.304, .007, .013, .0350); m.blk('iron', 1.142, 1.158, .003, .017, .006, .040); m.bar('iron', 1.150, .064, .010, .008, .020, 6)      # slot and charging handle
    m.blk('black', 1.360, 1.376, -.064, .072, .036, ch=.003); m.tube('steel', [(1.374, .022), (1.382, .022), (1.382, .019), (1.426, .019), (1.430, .015), (1.430, 0)], up=.025, v=(.1, .5))      # back plate, buffer

# frame = length used for the origin (the .50 cal keeps its first version's); front = where the barrel ends and the body starts; under = height of the receiver's underside; feet = x of the mounts, half width; bore side radius at the port
Look = namedtuple('Look', 'muzzle body front under feet wide r_port plate_r eject')
DRAW = dict(browning303=Look(muzzle303, body303, .53, -.070, (.86,), .023, .018, .064, None), mg151=Look(muzzle151, body151, .74, -.060, (1.02, 1.36), .045, .0200, .078, None), mk108=Look(muzzle108, body108, .42, -.080, (.62, .97), .070, .0235, .086, None),
            vya23=Look(muzzle23, body23, .83, -.040, (1.50, 1.98), .036, .0200, .084, None), anm2=Look(muzzle50, body50, .634, -.060, (.800, 1.290), .042, .0240, .097, (1.02, -.075)))

def fixed(g, out):
    k = DRAW[g.id]; L = g.length; root, mat = start(g.id); b, c = S(L), S(L); jacket = k.muzzle in (muzzle303, muzzle50)
    k.muzzle(b, k.front); k.body(b); feet(b, k.feet, k.wide, k.under, g.foot)
    if g.id == 'browning303': b.blk('steel', .555, .605, g.foot, -.080, .023)
    k.muzzle(c, g.plate, False) if jacket else k.muzzle(c, g.plate)
    c.collar(g.plate, k.r_port, k.plate_r); c.skin('paint', g.port)
    O = b.make('Bare', mat, root, GUN), c.make('Cowl', mat, root, GUN)
    T = lambda pts: [GUN@q for q in pts]
    tube = lambda x0, x1, r, n=8: T([V((r*math.cos(2*math.pi*j/n), r*math.sin(2*math.pi*j/n), L/2-x)) for x in (x0, x1) for j in range(n)])
    body_ = [q for q in b.v if L/2+q.y > k.front+.03]   # after the turn: forward = -Y, up = Z
    lo, hi = ([fn(q[i] for q in body_) for i in range(3)] for fn in (min, max))
    hull(O[0], 'BareHull1', tube(0, k.front+.05, .021), L); hull(O[0], 'BareHull2', [V((a, y, h)) for a in (lo[0], hi[0]) for y in (lo[1], hi[1]) for h in (lo[2], hi[2])], L)
    hull(O[1], 'CowlHull1', tube(max(0, g.plate-.045), g.plate, k.plate_r), L)
    hull(O[1], 'CowlHull2', T([V((i*w_, y, L/2-x)) for x, w_, t, d in g.port for i in (1, -1) for y in (t, -d)]), L)
    points(root, 0, L=L, eject=k.eject or (g.attach, g.foot))
    export(root, f'{out}/{g.id}.mu')

# Flexible mounts. H = height of the pitch axis, P = where the gun is held; R = foot radius, w = half width between the arms, back = end of the receiver; can = (x0, x1, y0, y1, half width, sideways); feed = (x, height) of the belt; case = cartridge radius, half length
Mount = namedtuple('Mount', 'gun H P R w back low can feed case eject')
MOUNTS = dict(browning303_turret=Mount('browning303', .42, .70, .150, .062, 1.043, -.077, (.600, .800, -.110, .040, .050, -.125), (.695, .044), (.0055, .034), (.85, -.095)),
              anm2_turret=Mount('anm2', .48, 1.00, .200, .078, 1.370, -.064, (.765, .995, -.115, .075, .060, -.165), (.915, .080), (.0095, .049), (1.02, -.075)))
def turret(g, out):
    """BDArmory turns yawTransform and pitchTransform, which must rest at zero rotation. Mesh names follow the recolor file: Core = foot, Bare = yoke, Cowl = gun."""
    k = MOUNTS[g.id]; H, P, R, w = k.H, k.P, k.R, k.w; root, mat = start(g.id); base = empty('turretBase', (0, 0, 0), 0, root); base.rotation_euler = (0, 0, math.pi)
    yaw = empty('yawTransform', (0, 0, 0), 0, base); pitch = empty('pitchTransform', (0, 0, H), 0, yaw)
    f = S(0); f.post('paint', [(.028, R*.55), (.028, R*.92), (.020, R*.98), (0, R)], seg=16, v=(.04, .2)); f.post('cast', [(.150, 0), (.150, .040), (.146, .044), (.075, .050), (.045, .072), (.028, R*.56)], seg=12, v=(0, .9))
    for j in range(8):
        t = math.radians(45*j+22.5); bx, bs = R*.76*math.cos(t), R*.76*math.sin(t); c = [f.p(bx+a*.009, bs+b*.009, .028) for a, b in ((-1, -1), (-1, 1), (1, 1), (1, -1))]; h = [(p-q)*.75+q+V((0, .007, 0)) for p in c for q in [f.p(bx, bs, .028)]]
        f.quad(h, f.dot('iron', 4)); [f.quad([c[i], c[(i+1) % 4], h[(i+1) % 4], h[i]], f.dot('iron', 4)) for i in range(4)]
    y = S(0); y.post('steel', [(.205, 0), (.205, .040), (.200, .046), (.150, .046)], seg=12, v=(0, .4)); y.cyl('red', -.050, 0, .178, .010, .016, 'along', 6, bev=.002); y.blk('steel', -.038, .038, .200, .226, w+.012, ch=.004)
    for q in (1, -1): y.slab('steel', [(-.030, .222), (.030, .222), (.022, H+.012), (.012, H+.024), (-.012, H+.024), (-.022, H+.012)], .007, q*w, ch=.002); y.bar('steel', 0, q*(w+.009), H, .020, .003, 10); y.bar('iron', 0, q*(w+.014), H, .012, .005, 6)
    L = 2*P; m = S(L); d = DRAW[k.gun]; d.muzzle(m, d.front); d.body(m); B, F = k.back, k.low
    m.blk('steel', P-.040, P+.200, F-.015, F, w-.016, ch=.003)
    for q in (1, -1): m.slab('steel', [(P-.040, F-.015), (P+.060, F-.015), (P+.022, .022), (P-.022, .022)], .005, q*(w-.013)); m.bar('iron', P, q*(w-.007), 0, .015, .005)
    for h in (.055, -.048): m.blk('iron', B, B+.105, h-.005, h+.005, .010); m.blk('iron', B+.090, B+.105, h-.005, h+.005, .064)                              # frame and spade grips
    for q in (1, -1): m.slab('black', [(B+.084, -.050), (B+.111, -.050), (B+.111, .057), (B+.084, .057)], .012, q*.058, ch=.006)
    m.blk('iron', B+.030, B+.042, -.018, -.004, .024)                                                                                                       # trigger
    x = d.front+.055; m.blk('iron', x, x+.006, .030, .062, .008); m.blk('iron', x+.001, x+.005, .060, .140, .0018); m.bar('brass', x+.003, 0, .140, .004, .004, 6)      # front sight
    x = B-.085; m.blk('iron', x-.004, x+.004, .050, .104, .004)
    for r, n in ((.038, 10), (.015, 6)): m.tube('steel', [(x-.002, r-.003), (x, r), (x+.002, r-.003), (x-.002, r-.003)], n, up=.140, v=(.5, .6))            # ring sight
    m.blk('iron', x-.001, x+.001, .139, .141, .036); m.blk('iron', x-.001, x+.001, .104, .176, .001)
    x0, x1, y0, y1, a, s_ = k.can; m.blk('paint', x0, x1, y0, y1, a, s_, .3, ch=.005); m.blk('steel', x0-.005, x1+.005, y1-.002, y1+.008, a+.004, s_, ch=.002); m.blk('iron', x0+.03, x1-.03, y1-.050, y1-.042, .003, s_-a); m.bar('iron', (x0+x1)/2, s_-a-.003, y1-.018, .008, .004, 6)
    m.blk('steel', (x0+x1)/2-.05, (x0+x1)/2+.05, F-.002, F+.010, (abs(s_)-a)/2, -(abs(s_)-a)/2)                                                               # can on the left, held by a bracket
    fx, fy = k.feed; cr, cl = k.case; e0, e1 = -abs(s_)+a*.5, -.036                                                                                         # belt from the can into the feed opening
    for j in range(5): t = j/4; h = fy+cr*2.6*math.sin(math.pi*min(1, t*1.15)); u = max(h, y1+.006 if t < .5 else 0); m.round(fx, e0+(e1-e0)*t, u, cr, cl)
    O = [q.make(n, mat, par, AIM) for q, n, par in ((f, 'Core', base), (y, 'Bare', yaw), (m, 'Cowl', pitch))]
    box = lambda l, x0, x1, a0, a1, y0, y1: [AIM@V((r, q, l/2-x)) for r in (a0, a1) for q in (y0, y1) for x in (x0, x1)]
    hull(O[0], 'CoreHull1', [AIM@V((r*math.cos(math.pi/6*j), q, r*math.sin(math.pi/6*j))) for q, r in ((0, R), (.028, R*.92), (.150, .042)) for j in range(12)], 0)
    hull(O[1], 'BareHull1', box(0, -.035, .035, -w-.010, w+.010, .15, H+.02), 0)
    hull(O[2], 'CowlHull1', box(L, 0, d.front+.04, -.024, .024, -.024, .024), L); hull(O[2], 'CowlHull2', box(L, d.front+.04, B+.07, -.040, .040, F-.015, .085), L); hull(O[2], 'CowlHull3', box(L, x0, x1, s_-a, s_+a, y0, y1+.008), L)
    points(pitch, 0, turn=0, L=L, eject=k.eject)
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
                     roundsPerMinute=g.rpm, maxDeviation=g.spread, maxEffectiveDistance=g.effective, maxTargetingRange=g.range, bulletType=g.shells, ammoName=g.ammo, shellScale=g.case, heatPerShot=g.heat, fireSoundPath=g.sound, tracerInterval=2 if g.sound == CANNON else 4).items(): put(k, v)
    return t.replace('kerbach_anm2_turret', 'kerbach_'+g.id).replace('kerbach_anm2', 'kerbach_'+g.id)

if __name__ == '__main__':                              # the .mu add-on can only be started once, so every gun gets its own run
    import subprocess
    if len(sys.argv) > 2:
        g = next(g for g in GUNS if g.id == sys.argv[2]); print('==', g.id); (fixed if g.port else turret)(g, sys.argv[1])
        if g.title: open(f'{sys.argv[1]}/{g.id}.cfg', 'w').write(config(g, os.path.dirname(os.path.abspath(__file__))))
    else: [subprocess.run([sys.executable, __file__, sys.argv[1], g.id], check=True) for g in GUNS]
