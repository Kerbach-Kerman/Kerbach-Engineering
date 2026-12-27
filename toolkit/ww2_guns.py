"""All the guns: Browning AN/M2 .50 cal and .303, MG 151/20, MK 108, VYa-23, and flexible mounts for the two Brownings.
Budget: about 300 triangles for a bare gun (400 for a complicated one) or a port, 700 for a flexible mount; details are painted. Each look is ONE mesh with one material on the guns' own picture (gun_bands.py, gun_sheet.py).
Usage: python ww2_guns.py OUTDIR [id]   writes <id>.mu, and <id>.cfg except for the .50 cal, whose .cfg files are the hand-written pattern for the rest.
New gun = one Gun line, a muzzle and a body function, a DRAW entry, its VIEW in gun_bands.py and its body in gun_sheet.paint(). Never move plate, foot, attach, length or a mount's H and P of a finished gun: saved craft depend on them.
Coordinates: x = metres behind the muzzle, then sideways, then up from the bore. Shapes measured off side photos."""
from gunkit import *
from gun_bands import SIZE, RECT, VIEW, SKIN
from collections import namedtuple
Gun = namedtuple('Gun', 'id title short length plate port foot attach kg port_kg rpm spread effective range ammo shells case heat sound cost tags text')
# plate = where the aircraft's skin meets the gun port; port = shroud stations (x, half width, top, bottom); foot = underside of the mounts; attach = x of the bare gun's attach point
# kg = real gun plus my estimate for its mounts; spread, effective range and heat (about 9 seconds of steady fire) are my choices
FIFTY = [('anm2', 1.70, .165, [(.165, .052, .052, .052), (.58, .052, .052, .052), (.78, .070, .108, .088), (1.40, .070, .108, .088), (1.50, .042, .070, .056)], -.110, 1.05), ('anm2_turret', 2.0, 0, None, 0, 0)]      # their .cfg files are written by hand
GUNS = [
 Gun('browning303', 'Browning .303 Mk II Machine Gun', 'Browning .303', 1.135, .075, [(.075, .036, .036, .036), (.50, .036, .036, .036), (.60, .046, .068, .095), (1.10, .046, .068, .095), (1.15, .030, .045, .060)], -.108, .74, 11, 3, 1150, .20, 1800, 4000,
  '303BritishAmmo', '303APBullet; 303IncBullet', .26, 62, 'browning303', 120, 'browning 303 7.7mm machinegun british', "The rifle caliber gun of the Spitfire and the Hurricane, which carried eight of them. Each one does little damage, so fit plenty."),
 Gun('mg151', 'Mauser MG 151/20 Cannon', 'MG 151/20', 1.766, .34, [(.34, .050, .050, .050), (.74, .050, .050, .050), (.86, .105, .115, .130), (1.70, .105, .115, .130), (1.79, .070, .075, .085)], -.150, 1.12, 44, 6, 720, .20, 2200, 4000,
  '20mmWW2Ammo', '20x82APIBullet; 20x82HEBullet; 20x82MineBullet', .38, 100, 'mg151', 300, 'mauser mg151 20mm cannon german', "The 20 mm cannon of the Bf 109 and the Fw 190. Its thin-walled mine shell carries far more explosive than an ordinary shell."),
 Gun('mk108', 'Rheinmetall-Borsig MK 108 Cannon', 'MK 108', 1.057, .11, [(.11, .058, .058, .058), (.34, .058, .058, .058), (.43, .122, .145, .115), (1.02, .122, .145, .115), (1.08, .085, .100, .080)], -.130, .72, 63, 6, 600, .26, 1000, 2500,
  '30x90Ammo', '30x90MineBullet', .50, 120, 'mk108', 400, 'rheinmetall borsig mk108 30mm cannon german me262 me163', "The short 30 mm cannon of the Me 262 and the Me 163B. A few hits bring down a bomber, but the slow shells drop quickly, so get close."),
 Gun('vya23', 'Volkov-Yartsev VYa-23 Cannon', 'VYa-23', 2.147, .55, [(.55, .056, .056, .056), (.68, .058, .130, .058), (1.24, .058, .150, .058), (1.36, .068, .150, .090), (2.13, .068, .130, .090), (2.17, .050, .095, .065)], -.112, 1.70, 71, 8, 600, .18, 2500, 4000,
  '23x152Ammo', '23x152APIBullet; 23x152HEBullet', .70, 126, 'vya23', 450, 'volkov yartsev vya23 23mm cannon soviet russian il2', "The long 23 mm cannon in the wings of the Il-2. Heavy, but its fast shells make it good against vehicles."),
 Gun('browning303_turret', 'Browning .303 Flexible Mount', '.303 Flexible', 1.135, 0, None, 0, 0, 35, 0, 1150, .28, 1500, 4000,
  '303BritishAmmo', '303APBullet; 303IncBullet', .26, 62, 'browning303', 240, 'browning 303 7.7mm machinegun british turret flexible', "A single .303 on a swivelling post for a gunner's window or a rear seat. The can beside the gun holds 200 rounds, and it also draws from other .303 ammunition boxes. Limit how far it swings in the editor so that it can not hit your own tail."),
]
GUNS += [Gun(i, None, None, l, p, s, f, a, *[None]*14) for i, l, p, s, f, a in FIFTY]

class S(G):
    """gunkit's G with cheap shapes on the guns' own picture (gun_bands.py, painted by gun_sheet.py).
    The body functions below are run twice: here they make the outline, in gun_sheet.py they paint. So rails, rivets,
    openings and slots cost no triangles. Every visible side face shows the gun's side view, every top face its top view."""
    def __init__(s, length, gun=None): super().__init__(length); s.gun = gun
    decal = rail = rivets = hole = toprivets = plate = rib = lambda s, *a, **k: None       # painted only
    @staticmethod
    def at(name, u, v):
        """Point of a picture, u and v from 0 to 1, v downwards."""
        x, y, w, h = RECT[name]; return (x+u*w)/SIZE, 1-(y+v*h)/SIZE
    def face(s, pts, uv, out):
        """Flat face that looks towards out."""
        n = V((0, 0, 0))
        for p, q in zip(pts, pts[1:]+pts[:1]): n += p.cross(q)
        s.quad(pts if n.dot(out) > 0 else pts[::-1], uv if n.dot(out) > 0 else uv[::-1])
    def spot(s, name, q):
        """Stretches a whole swatch over a face given by flat coordinates."""
        (x0, x1), (y0, y1) = ((min(p[i] for p in q), max(p[i] for p in q)) for i in (0, 1)); return [s.at(name, .06+.88*(x-x0)/(x1-x0), .94-.88*(y-y0)/(y1-y0)) for x, y in q]
    def slab(s, mat, pts, w, side=0, skip='', own=False, end=None, w2=None):
        """Side outline [(x, up), ...] pulled out to the half width w (w2 at the top). skip: t b f k (top, bottom, front, back) l r (sides).
        own = plain swatch instead of the gun's side and top views; end = swatch for the front and back."""
        if sum(p[0]*q[1]-q[0]*p[1] for p, q in zip(pts, pts[1:]+pts[:1])) < 0: pts = pts[::-1]
        own = own or not s.gun; lo, hi = min(y for _, y in pts), max(y for _, y in pts); half = lambda y: w if w2 is None else w+(w2-w)*(y-lo)/(hi-lo)
        if s.gun: X0, X1, Y0, Y1, W = VIEW[s.gun]; u = lambda x: (x-X0)/(X1-X0)
        for q, k in ((-1, 'l'), (1, 'r')):
            if k in skip: continue
            uv = s.spot(mat, pts) if own else [s.at(s.gun+'_side', u(x), (Y1-y)/(Y1-Y0)) for x, y in pts]; s.face([s.p(x, side+q*half(y), y) for x, y in pts], uv, V((q, 0, 0)))
        for (x0, y0), (x1, y1) in zip(pts, pts[1:]+pts[:1]):
            nx, ny = y1-y0, x0-x1; e = math.hypot(nx, ny); nx, ny = nx/e, ny/e; k = 't' if ny > .3 else 'b' if ny < -.3 else 'f' if nx < 0 else 'k'
            if k in skip: continue
            P = [(x0, -half(y0), y0), (x1, -half(y1), y1), (x1, half(y1), y1), (x0, half(y0), y0)]
            if k == 't' and not own: uv = [s.at(s.gun+'_top', u(x), .5+(side+q)/(2*W)) for x, q, y in P]
            else: uv = [s.at(end if end and k in 'fk' else mat, *q) for q in ((.06, .06), (.06, .94), (.94, .94), (.94, .06))]
            s.face([s.p(x, side+q, y) for x, q, y in P], uv, V((0, ny, -nx)))
    def blk(s, mat, x0, x1, y0, y1, w, side=0, **k): s.slab(mat, [(x0, y0), (x1, y0), (x1, y1), (x0, y1)], w, side, **k)
    def tube(s, strip, pts, seg=10, up=0, side=0, a0=0):
        """Round part along the gun, front to back. strip = t_steel, t_dark, ... at 1:1, or a whole picture such as a jacket."""
        X, Y, W, H = RECT[strip]; whole = strip[:2] != 't_'; x_, L_ = pts[0][0], pts[-1][0]-pts[0][0]; t = [math.radians(a0+360*j/seg) for j in range(seg+1)]; v = lambda j: (.02+.96*j/seg)
        for (x0, r0), (x1, r1) in zip(pts, pts[1:]):
            u0 = (x0-x_)/L_ if whole else min(.97, (x0-x_)*1000/W+.01); u1 = (x1-x_)/L_ if whole else min(.99, u0+max(.012, math.dist((x0, r0), (x1, r1))*1000/W))
            for j in range(seg):
                P = [(x0, r0, t[j]), (x1, r1, t[j]), (x1, r1, t[j+1]), (x0, r0, t[j+1])]; s.quad([s.p(x, side+r*math.cos(a), up+r*math.sin(a)) for x, r, a in P], [s.at(strip, u0, v(j)), s.at(strip, u1, v(j)), s.at(strip, u1, v(j+1)), s.at(strip, u0, v(j+1))])
    def cap(s, name, x, r, seg=10, up=0, side=0, front=True, k=.5, a0=0):
        """Round end. k = how much of the picture's half width it uses."""
        P = [(math.cos(math.radians(a0)+2*math.pi*j/seg), math.sin(math.radians(a0)+2*math.pi*j/seg)) for j in range(seg)]; s.face([s.p(x, side+r*a, up+r*b) for a, b in P], [s.at(name, .5+k*a, .5-k*b) for a, b in P], V((0, 0, 1 if front else -1)))
    def end(s, strip, x0, x1, r, seg=10, up=0, side=0): s.tube(strip, [(x0, r), (x1, r)], seg, up, side); s.cap(strip[2:], x1, r, seg, up, side, False, .44)
    def bar(s, mat, x, side, up, r, w, seg=6, caps='lr'):
        """Short round bar lying across the gun, w = half length."""
        s.slab(mat, [(x+r*math.cos(2*math.pi*(j+.5)/seg), up+r*math.sin(2*math.pi*(j+.5)/seg)) for j in range(seg)], w, side, own=True, skip=''.join(c for c in 'lr' if c not in caps))
    def barrel(s, strip, pts, bore, seg=10):
        """Painted muzzle (the hole in the picture is 21 of 100 px in radius) and the outside, front to back."""
        s.cap('disc', 0, pts[0][1], seg, k=.21*pts[0][1]/bore); s.tube(strip, pts, seg)
    def skin(s, st):
        """Eight-sided painted shroud through stations (x, half width, top, bottom)."""
        def ring(x, w, t, b): c = .62*min(w, t, b); return [s.p(x, a, y) for a, y in ((w, c-b), (w, t-c), (w-c, t), (c-w, t), (-w, t-c), (-w, c-b), (c-w, -b), (w-c, -b))]
        R_ = [ring(*q) for q in st]; d = SKIN; n = 8
        X0, X1 = st[0][0], st[-1][0]
        for A, B, qa, qb in zip(R_, R_[1:], st, st[1:]):
            ua, ub = ((q[0]-X0)/(X1-X0) for q in (qa, qb))
            for j in range(n): k = (j+1) % n; s.quad([A[j], B[j], B[k], A[k]], [s.at('skin', u, z) for u, z in ((ua, d[j]), (ub, d[j]), (ub, d[j+1]), (ua, d[j+1]))])
        s.quad(R_[-1][::-1], [s.at('paint', .5+.4*math.cos(2*math.pi*j/n), .5+.4*math.sin(2*math.pi*j/n)) for j in range(n)])
    def collar(s, x, r_barrel, r_plate, seg=12):
        """Gun port on the aircraft's skin: dark gap round the barrel, painted cone, steel flange with painted bolts. The lip never reaches past the muzzle."""
        a, d = r_barrel+.010, min(.045, x-.01); q = r_plate*.70
        s.tube('t_dark', [(x, r_barrel), (x-d+.002, a)], seg); s.tube('t_steel', [(x-d+.002, a), (x-d+.004, a+.007)], seg)
        t = [2*math.pi*j/seg for j in range(seg+1)]; ring = lambda y, r, w: s.p(y, r*math.cos(w), r*math.sin(w))
        for j in range(seg):
            c = t[j:j+2]; s.quad([ring(x-d+.004, a+.007, c[0]), ring(x-.008, q, c[0]), ring(x-.008, q, c[1]), ring(x-d+.004, a+.007, c[1])], [s.at('skin', u, .38+.10*z/seg) for u, z in ((.72, j), (.76, j), (.76, j+1), (.72, j+1))])
            s.quad([ring(x-.008, q, c[0]), ring(x-.008, r_plate, c[0]), ring(x-.008, r_plate, c[1]), ring(x-.008, q, c[1])], [s.at('flange', .5+.49*r*math.cos(w), .5-.49*r*math.sin(w)) for r, w in ((.70, c[0]), (1, c[0]), (1, c[1]), (.70, c[1]))])
        s.tube('t_steel', [(x-.008, r_plate), (x+.003, r_plate), (x+.004, r_barrel)], seg)
    def uv_faces(s):
        i = 0
        for f in s.f: yield s.uv[i:i+len(f)]; i += len(f)
    def make(s, name, mat, parent, turn):
        for uv in s.uv_faces(): assert abs(sum(uv[i-1][0]*uv[i][1]-uv[i][0]*uv[i-1][1] for i in range(len(uv)))) > 1e-9, 'face without texture area'       # the normal map would draw it black
        s.v = [turn@q for q in s.v]; o = s.obj(name, mat, parent); print(name, len(o.data.polygons), 'triangles'); return o

# Every gun: muzzle(m, x1) draws the barrel back to x1 (seen in both looks), body(m) the rest of the bare gun.
span = lambda a, b, n: [a+(b-a)*i/(n-1) for i in range(n)]
def muzzle303(m, x1):
    m.barrel('t_steel', [(0, .0085), (.018, .0085)], .0045, 8); m.tube('t_cast', [(.018, .0085), (.0185, .0175)])
    m.tube('jacket303' if x1 > .5 else 't_cast', [(.0185, .0178), (max(x1, .03), .0180)])
def body303(m):
    m.tube('t_steel', [(.505, .018), (.507, .0255), (.532, .030), (.592, .030)])                                                                       # collar
    m.blk('black', .560, .592, -.066, -.026, .014, own=True, skip='tbk'); m.bar('iron', .580, 0, -.070, .016, .032); m.blk('steel', .555, .605, -.108, -.080, .023, own=True)      # front lug
    m.blk('black', .590, 1.043, -.077, .052, .031, end='plate'); m.slab('iron', [(.632, .052), (.765, .052), (.754, .062), (.640, .062)], .026, skip='b', w2=.021)      # receiver, feed cover
    m.blk('black', .770, 1.020, .052, .058, .020, skip='bf'); m.blk('black', 1.020, 1.043, -.080, .055, .0335, end='plate')                                # top plate, back plate
    m.rail('iron', .625, 1.018, -.074, -.062); m.rail('iron', .790, 1.018, .034, .046); m.rivets(span(.640, 1.005, 8), -.068); m.rivets(span(.805, 1.005, 4), .040); m.rivets((.655, .700), -.035, .006)
    m.hole(.635, .755, 0, .037); m.rail('iron', .625, .765, -.008, 0); m.rail('iron', .625, .765, .037, .043); m.rail('iron', .800, .950, -.008, .006); m.hole(.806, .944, -.004, .002)      # feed opening, slot
    m.plate('iron', .800, .830, .010); m.toprivets(span(.850, 1.005, 4), .014); m.toprivets((.612,), .020)
    m.blk('iron', .882, .898, -.007, .005, .013, .043, own=True, skip='l'); m.end('t_steel', 1.043, 1.135, .0185)                                          # charging handle, buffer
def feet(m, xs, w, top, bottom):
    """Mounts under the bare gun: a block on a foot."""
    for x in xs: m.slab('iron', [(x-.026, bottom+.010), (x+.026, bottom+.010), (x+.018, top), (x-.018, top)], w*.55, own=True, skip='tb'); m.blk('steel', x-.032, x+.032, bottom, bottom+.010, w, own=True)

def muzzle151(m, x1): m.barrel('t_dark', [(0, .0185), (.056, .0185), (.058, .0172), (min(x1, .74), .0205)], .010)
def body151(m):
    m.tube('t_steel', [(.739, .0205), (.741, .036), (.775, .038), (.836, .040)]); m.tube('t_cast', [(.835, .036), (.838, .079), (.955, .079), (.985, .084)], 12, up=-.005)      # round front housing
    m.slab('black', [(.980, -.100), (1.400, -.100), (1.480, -.066), (1.720, -.066), (1.720, .040), (.980, .040)], .056, skip='t')
    m.blk('black', .980, 1.720, .040, .041, .056, skip='lrbfk')
    m.slab('black', [(.980, .041), (1.735, .041), (1.735, .076), (1.700, .092), (.980, .092)], .040, skip='b', end='plate')                                # raised top
    m.hole(1.260, 1.500, .054, .076); m.rail('iron', 1.530, 1.680, .056, .072); m.rail('iron', 1.225, 1.700, -.006, .010); m.rivets(span(1.250, 1.680, 6), .002); m.rivets(span(1.030, 1.370, 5), -.087); m.rivets((1.235, 1.700), .064)
    m.slab('iron', [(1.020, .092), (1.200, .092), (1.180, .106), (1.030, .106)], .032, skip='b', w2=.026); m.plate('iron', 1.206, 1.224, .026); m.toprivets(span(1.260, 1.680, 7), .034); m.toprivets(span(1.045, 1.165, 3), .018)
    m.blk('cast', 1.005, 1.205, -.016, .068, .092); m.hole(1.025, 1.185, -.002, .054)                                                                      # belt feed, straight through
    m.blk('cast', 1.300, 1.450, -.052, -.018, .010, .066, own=True, skip='l'); m.tube('t_steel', [(1.240, .011), (1.300, .011)], 6, up=-.035, side=.066); m.tube('t_steel', [(1.450, .008), (1.560, .008)], 6, up=-.035, side=.066)      # electric cocking gear
    m.cap('steel', 1.240, .011, 6, -.035, .066, True, .44); m.cap('steel', 1.560, .008, 6, -.035, .066, False, .44)
    m.blk('iron', 1.710, 1.728, -.070, .040, .058, end='plate'); m.end('t_steel', 1.728, 1.766, .033, up=-.010); m.slab('iron', [(1.440, -.066), (1.460, -.096), (1.490, -.096), (1.500, -.066)], .018, own=True, skip='t')

def muzzle108(m, x1): m.barrel('t_dark', [(0, .0235), (min(x1, .22), .0235)]+([(.225, .0320), (.345, .0340), (x1, .0330)] if x1 > .22 else []), .015)
def body108(m):
    m.tube('t_steel', [(.404, .033), (.406, .046), (.441, .047)]); m.blk('dark', .272, .288, .030, .044, .009, own=True, skip='b')
    m.tube('t_cast', [(.440, .047), (.443, .098), (.487, .100), (.522, .094), (.525, .101), (.577, .101)], 12)                 # ribbed drum
    m.slab('black', [(.570, -.088), (1.030, -.088), (1.030, .066), (.990, .078), (.570, .082)], .098, end='plate')
    m.rail('iron', .590, 1.020, -.080, -.064); m.rail('iron', .590, 1.020, .034, .048); m.rivets(span(.605, 1.005, 6), -.072); m.rivets(span(.605, 1.005, 6), .041); m.rail('cast', .650, .830, -.040, .022); m.hole(.665, .815, -.028, .010); m.rivets((.860,), -.020, .007)
    m.toprivets(span(.600, .980, 5), .088); m.slab('cast', [(.588, .081), (.868, .078), (.836, .122), (.616, .122), (.604, .114)], .082, skip='b', w2=.076)      # stamped feed cover, pressed ribs
    for q in (-.051, -.017, .017, .051): m.rib('cast', .630, .815, q-.009, q+.009)
    m.plate('iron', .870, .882, .070); m.slab('iron', [(.905, .080), (1.000, .076), (.990, .106), (.915, .106)], .045, skip='b')
    m.blk('steel', 1.028, 1.050, -.066, .054, .074, end='castplate', skip='f'); m.end('t_steel', 1.050, 1.057, .030, 8, side=-.034); m.end('t_steel', 1.050, 1.057, .030, 8, side=.034)      # twin spring caps
    m.bar('iron', .960, 0, -.020, .018, .108)

def muzzle23(m, x1): m.barrel('t_dark', [(0, .0190), (.09, .0190), (.10, .0175), (min(x1, .83), .0205)], .0115)
def body23(m):
    m.tube('t_steel', [(.829, .0205), (.831, .0245), (1.385, .0235)])
    m.cap('steel', .700, .014, 8, .104, k=.44); m.tube('t_steel', [(.700, .014), (1.080, .018)], 8, up=.104); m.cap('steel', 1.080, .018, 8, .104, 0, False, .44); m.tube('t_steel', [(1.080, .007), (1.385, .007)], 5, up=.104)      # gas cylinder and rod
    for a, b in ((.825, .885), (.967, 1.022)): m.blk('iron', a, b, -.030, .100, .026); m.rivets(((a+b)/2,), .055, .008); m.rivets(((a+b)/2,), -.018, .006)
    m.slab('cast', [(1.115, .018), (1.385, .018), (1.385, .076), (1.200, .076), (1.115, .060)], .030, skip='k'); m.hole(1.220, 1.360, .034, .056); m.slab('iron', [(1.275, .076), (1.340, .076), (1.330, .142), (1.283, .142)], .024, skip='b')
    m.slab('cast', [(1.380, -.040), (1.450, -.072), (1.740, -.072), (1.800, -.045), (2.110, -.060), (2.110, .108), (1.380, .108)], .045, end='castplate')
    m.rail('iron', 1.395, 2.095, .078, .090); m.rail('iron', 1.495, 1.710, -.006, .070); m.hole(1.515, 1.690, .008, .056); m.rail('cast', 1.775, 2.065, -.026, .050); m.rail('cast', 1.800, 2.040, -.008, .032)      # feed opening, pressed panel
    m.rivets(span(1.420, 2.070, 8), .084); m.rivets(span(1.470, 1.730, 4), -.052); m.rivets((1.420, 1.750), .020, .009)
    m.blk('cast', 1.400, 2.080, .108, .116, .030, skip='b'); m.toprivets(span(1.520, 2.050, 7), .022); m.blk('iron', 1.440, 1.490, .116, .124, .018, skip='b')      # top cover and latch
    m.blk('iron', 2.105, 2.140, -.066, .104, .050, end='castplate'); m.end('t_steel', 2.140, 2.147, .022, up=.020); m.blk('iron', 1.892, 1.908, .044, .060, .017, .062, own=True, skip='l')

J = lambda x: .0225+(x-.045)/.59*.0065                  # .50 cal: the jacket tapers towards the muzzle
def muzzle50(m, x1):
    m.barrel('t_steel', [(0, .0145), (.004, .0155), (.045, .0155)], .0066); m.tube('t_cast', [(.045, .0155), (.0455, J(.045))]); m.tube('jacket50' if x1 > .5 else 't_cast', [(.0455, J(.045)), (x1, J(x1))])
def body50(m):
    m.tube('t_cast', [(.632, J(.632)), (.635, .039), (.778, .040)]); m.bar('iron', .745, 0, 0, .012, .046)
    m.blk('black', .774, 1.362, -.064, .076, .034, end='plate'); m.blk('black', .775, .825, -.050, .049, .040, end='plate')                                # receiver, trunnion block
    m.hole(.862, .968, .024, .066); m.rail('iron', .856, .974, .066, .073); m.rail('iron', .856, .974, .017, .024); m.rail('iron', .830, 1.358, -.063, -.047); m.rail('iron', 1.105, 1.355, .060, .072)      # feed opening, riveted rails
    m.rivets(span(.845, 1.345, 9), -.055); m.rivets(span(1.125, 1.335, 4), .066); m.rail('iron', 1.140, 1.310, .001, .019); m.hole(1.146, 1.304, .006, .014)
    m.slab('black', [(.820, .076), (1.090, .076), (1.080, .089), (.826, .089)], .038, skip='b', w2=.033); m.toprivets(span(.845, 1.040, 4), .024); m.plate('iron', .828, .836, .025); m.blk('black', 1.094, 1.356, .076, .084, .030, skip='b'); m.toprivets(span(1.115, 1.340, 5), .022)
    m.blk('iron', 1.060, 1.090, .086, .097, .015, skip='b'); m.blk('iron', 1.142, 1.158, .002, .018, .024, .058, own=True, skip='l')                       # latch, charging handle
    m.blk('black', 1.360, 1.376, -.064, .072, .036, end='plate'); m.end('t_steel', 1.376, 1.430, .0205, up=.025)                                            # back plate, buffer

# frame = length used for the origin (the .50 cal keeps its first version's); front = where the barrel ends and the body starts; under = height of the receiver's underside; feet = x of the mounts, half width; bore side radius at the port
Look = namedtuple('Look', 'muzzle body front under feet wide r_port plate_r eject')
DRAW = dict(browning303=Look(muzzle303, body303, .53, -.070, (.86,), .023, .018, .064, None), mg151=Look(muzzle151, body151, .74, -.060, (1.02, 1.36), .045, .0200, .078, None), mk108=Look(muzzle108, body108, .42, -.080, (.62, .97), .070, .0235, .086, None),
            vya23=Look(muzzle23, body23, .83, -.040, (1.50, 1.98), .036, .0200, .084, None), anm2=Look(muzzle50, body50, .634, -.060, (.800, 1.290), .042, .0240, .097, (1.02, -.075)))

def begin(name):
    root, mat = start(name); mat.name = 'kerbach_guns'
    for i in mat.mumatprop.texture.properties: i.tex = i.tex.replace('kerbach', 'kerbach_guns')
    return root, mat

def fixed(g, out):
    k = DRAW[g.id]; L = g.length; root, mat = begin(g.id); b, c = S(L, g.id), S(L)
    k.muzzle(b, k.front); k.body(b); feet(b, k.feet, k.wide, k.under, g.foot); k.muzzle(c, g.plate); c.collar(g.plate, k.r_port, k.plate_r); c.skin(g.port)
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

# Flexible mounts. H = height of the pitch axis, P = where the gun is held; R = foot radius, w = half width between the arms, back = end of the receiver; can = (x0, x1, y0, y1, half width, sideways); feed = (x, height) of the belt; case = cartridge half length
Mount = namedtuple('Mount', 'gun H P R w back low can feed case eject')
MOUNTS = dict(browning303_turret=Mount('browning303', .42, .70, .150, .062, 1.043, -.077, (.600, .800, -.110, .040, .050, -.125), (.695, .044), .040, (.85, -.095)),
              anm2_turret=Mount('anm2', .48, 1.00, .200, .078, 1.370, -.064, (.765, .995, -.115, .075, .060, -.165), (.915, .080), .055, (1.02, -.075)))
def upright(s, strip, pts, seg=10):
    """Round part on an upright axis, [(height, radius), ...] from the top down."""
    n = len(s.v); s.tube(strip, [(-h, r) for h, r in pts], seg)
    for i in range(n, len(s.v)): x, y, z = s.v[i]; s.v[i] = V((x, z-s.L/2, -y))         # along the gun -> up
def turret(g, out):
    """BDArmory turns yawTransform and pitchTransform, which must rest at zero rotation. Mesh names follow the recolor file: Core = foot, Bare = yoke, Cowl = gun."""
    k = MOUNTS[g.id]; H, P, R, w = k.H, k.P, k.R, k.w; root, mat = begin(g.id); base = empty('turretBase', (0, 0, 0), 0, root); base.rotation_euler = (0, 0, math.pi)
    yaw = empty('yawTransform', (0, 0, 0), 0, base); pitch = empty('pitchTransform', (0, 0, H), 0, yaw); n = 16; ring = [(math.cos(2*math.pi*j/n), math.sin(2*math.pi*j/n)) for j in range(n)]
    f = S(0); f.face([f.p(R*.96*a, R*.96*b, .026) for a, b in ring], [f.at('foot', .5+.5*a, .5-.5*b) for a, b in ring], V((0, 1, 0)))                       # round plate, bolts painted
    for j in range(n):
        (a, b), (c, d) = ring[j], ring[(j+1) % n]; f.face([f.p(R*.96*a, R*.96*b, .026), f.p(R*.96*c, R*.96*d, .026), f.p(R*c, R*d, 0), f.p(R*a, R*b, 0)], [f.at('skin', u, .38+.1*v) for u, v in ((.30, 0), (.30, 1), (.33, 1), (.33, 0))], V((b+d, 0, -a-c)))
    upright(f, 't_cast', [(.150, .044), (.075, .050), (.045, .068), (.025, R*.56)])
    y = S(0); upright(y, 't_steel', [(.202, .044), (.148, .046)]); y.blk('red', -.066, -.042, .170, .186, .008, skip='k'); y.blk('steel', -.038, .038, .200, .226, w+.012)
    for q in (1, -1): y.slab('steel', [(-.030, .226), (.030, .226), (.020, H+.020), (-.020, H+.020)], .007, q*w, skip='b'); y.bar('iron', 0, q*(w+.013), H, .016, .007, 6, 'r' if q > 0 else 'l')
    L = 2*P; m = S(L, k.gun); d = DRAW[k.gun]; d.muzzle(m, d.front); d.body(m); B, F = k.back, k.low; m.gun = None                                          # from here on everything is plain
    m.blk('steel', P-.040, P+.200, F-.015, F, w-.016, skip='t')
    for q in (1, -1): m.slab('steel', [(P-.040, F-.015), (P+.060, F-.015), (P+.022, .022), (P-.022, .022)], .005, q*(w-.013), skip='b'+('l' if q > 0 else 'r'))
    for h in (.055, -.048): m.blk('iron', B, B+.105, h-.005, h+.005, .010, skip='fk'); m.blk('iron', B+.092, B+.104, h-.005, h+.005, .050, skip='lr')       # frame and spade grips
    for q in (1, -1): m.blk('black', B+.086, B+.110, -.054, .061, .012, q*.058)
    x = d.front+.060; m.blk('iron', x, x+.005, .030, .140, .0025, skip='b')                                                                                  # front sight
    x = B-.085; m.blk('iron', x-.003, x+.003, .050, .104, .003, skip='b')
    for r0, r1 in ((.033, .038), (.011, .015)):                                                                                                             # ring sight, flat and seen from both sides
        for j in range(8):
            c = [(r, math.radians(45*i+22.5)) for r, i in ((r0, j), (r1, j), (r1, j+1), (r0, j+1))]
            for z in (1, -1): m.face([m.p(x-z*.001, r*math.cos(a), .140+r*math.sin(a)) for r, a in c], [m.at('iron', *q) for q in ((.2, .2), (.8, .2), (.8, .8), (.2, .8))], V((0, 0, z)))
    for dx, dy in ((.036, .0012), (.0012, .036)):
        for z in (1, -1): m.face([m.p(x-z*.0005, a, .140+b) for a, b in ((-dx, -dy), (dx, -dy), (dx, dy), (-dx, dy))], [m.at('iron', *q) for q in ((.2, .2), (.8, .2), (.8, .8), (.2, .8))], V((0, 0, z)))
    x0, x1, y0, y1, a, s_ = k.can; tin = 'can50' if k.gun == 'anm2' else 'can303'; m.blk('paint', x0, x1, y0, y1, a, s_, skip='tlr')
    for q in (1, -1): m.face([m.p(x, s_+q*a, y) for x, y in ((x0, y0), (x1, y0), (x1, y1), (x0, y1))], [m.at(tin, 1-u if q < 0 else u, v) for u, v in ((0, 1), (1, 1), (1, 0), (0, 0))], V((q, 0, 0)))       # stencil reads right on both sides
    m.blk('steel', x0-.005, x1+.005, y1, y1+.008, a+.004, s_, skip='b')
    m.blk('steel', (x0+x1)/2-.05, (x0+x1)/2+.05, F-.002, F+.010, (abs(s_)-a)/2, -(abs(s_)-a)/2, skip='lr')                                                   # can on the left, held by a bracket
    fx, fy = k.feed; h = k.case; e0, e1 = -abs(s_)+a*.6, -.030; pts = [(e0+(e1-e0)*t, max(fy+.018*math.sin(math.pi*min(1, t*1.1)), y1+.010 if t < .5 else 0)) for t in span(0, 1, 5)]        # belt from the can into the feed opening, painted on a curved strip
    for i, ((q0, h0), (q1, h1)) in enumerate(zip(pts, pts[1:])):
        c = [(fx-h, q0, h0), (fx+h, q0, h0), (fx+h, q1, h1), (fx-h, q1, h1)]; uv = [m.at('belt', v, u) for u, v in ((i/4, 0), (i/4, 1), ((i+1)/4, 1), ((i+1)/4, 0))]
        for z in (0, 1): m.face([m.p(x, q, y-.008*z) for x, q, y in c], uv, V((0, 1-2*z, 0)))
        for z, x in ((1, fx-h), (-1, fx+h)): m.face([m.p(x, q0, h0), m.p(x, q1, h1), m.p(x, q1, h1-.008), m.p(x, q0, h0-.008)], [m.at('brass', *q) for q in ((.2, .2), (.8, .2), (.8, .8), (.2, .8))], V((0, 0, z)))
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
                     roundsPerMinute=g.rpm, maxDeviation=g.spread, maxEffectiveDistance=g.effective, maxTargetingRange=g.range, bulletType=g.shells, ammoName=g.ammo, shellScale=g.case, heatPerShot=g.heat, fireSoundPath=f'KerbachEngineering/Sounds/gun_{g.sound}_loop', overheatSoundPath=f'KerbachEngineering/Sounds/gun_{g.sound}_end', tracerInterval=4 if '303' in g.id else 2).items(): put(k, v)
    return t.replace('kerbach_anm2_turret', 'kerbach_'+g.id).replace('kerbach_anm2', 'kerbach_'+g.id)

if __name__ == '__main__':                              # the .mu add-on can only be started once, so every gun gets its own run
    import subprocess
    if len(sys.argv) > 2:
        g = next(g for g in GUNS if g.id == sys.argv[2]); print('==', g.id); (fixed if g.port else turret)(g, sys.argv[1])
        if g.title: open(f'{sys.argv[1]}/{g.id}.cfg', 'w').write(config(g, os.path.dirname(os.path.abspath(__file__))))
    else: [subprocess.run([sys.executable, __file__, sys.argv[1], g.id], check=True) for g in GUNS]
