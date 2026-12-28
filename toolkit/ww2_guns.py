"""All the guns: Browning AN/M2 .50 cal and .303, MG 151/20, MK 108, VYa-23, and flexible mounts for the Brownings, MG 131, Berezin UBT, Ho-103 and Breda.
Budget: about 300 triangles for a bare gun (400 for a complicated one) or a port, 700 for a flexible mount; details are painted. Each look is ONE mesh with one material on the guns' own picture (gun_bands.py, gun_sheet.py).
Usage: python ww2_guns.py OUTDIR [id]   writes <id>.mu, and <id>.cfg except for the .50 cal, whose .cfg files are the hand-written pattern for the rest.
New gun = one Gun line, a muzzle and a body function, a DRAW entry, its VIEW in gun_bands.py and its body in gun_sheet.paint(). Never move plate, foot, attach, length or a mount's H and P of a finished gun: saved craft depend on them.
Coordinates: x = metres behind the muzzle, then sideways, then up from the bore. Shapes measured off side photos."""
from gunkit import *
from strategy_tags import tagged
from gun_bands import SIZE, RECT, VIEW, SKIN
from collections import namedtuple
def snap(t):
    """A turret or flexible mount also snaps onto the empty turret spot of a cockpit: a node at the same point as its surface attachment."""
    a, b = 'node_attach = 0.0, 0.0, 0.0, 0.0, -1.0, 0.0, 0\n', 'attachRules = 0,1,0,0,1'; assert t.count(a) == t.count(b) == 1; return t.replace(a, a+'\tnode_stack_bottom = 0.0, 0.0, 0.0, 0.0, -1.0, 0.0, 1\n').replace(b, 'attachRules = 1,1,0,0,1')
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
 Gun('hispano', 'Hispano Mk II Cannon', 'Hispano Mk II', 2.50, .70, [(.70, .052, .052, .052), (1.72, .054, .062, .054), (1.86, .092, .200, .082), (2.12, .092, .200, .082), (2.44, .066, .062, .082), (2.52, .045, .045, .055)], -.115, 2.00, 52, 6, 600, .18, 2300, 4000,
  '20mmWW2Ammo', '20x110APBullet; 20x110HEBullet', .52, 120, 'hispano', 350, 'hispano suiza hs404 mk2 20mm cannon british spitfire typhoon', "The long 20 mm cannon of the Spitfire and the Typhoon. Its heavy, fast shells hit hard and fly flat, but it is a big gun to fit in a wing."),
 Gun('shvak', 'ShVAK 20 mm Cannon', 'ShVAK', 1.679, .36, [(.36, .048, .048, .048), (.50, .048, .048, .068), (.94, .052, .050, .072), (1.10, .084, .088, .104), (1.45, .084, .088, .104), (1.70, .056, .056, .082)], -.112, 1.30, 42, 5, 780, .20, 2100, 4000,
  '20mmWW2Ammo', '20x99APIBullet; 20x99HEBullet', .47, 92, 'shvak', 320, 'shpitalny vladimirov shvak 20mm cannon soviet russian yak lavochkin', "The 20 mm cannon of the Yak and Lavochkin fighters. Light shells, but it fires faster than most cannons."),
 Gun('type99', 'Type 99 Model 1 Cannon', 'Type 99-1', 1.331, .16, [(.16, .042, .042, .042), (.28, .042, .042, .042), (.40, .056, .060, .060), (.68, .060, .090, .088), (1.29, .060, .090, .088), (1.35, .042, .056, .056)], -.105, .90, 25, 4, 480, .24, 1200, 3000,
  '20mmWW2Ammo', '20x72APBullet; 20x72HEBullet', .35, 150, 'type99', 220, 'type99 20mm cannon oerlikon japanese navy zero a6m', "The short 20 mm cannon in the wings of the early Zero. It weighs little more than a machine gun, but it fires slowly and its shells drop quickly, so get close."),
 Gun('ho103', 'Ho-103 12.7 mm Machine Gun', 'Ho-103', 1.267, .30, [(.30, .040, .040, .040), (.60, .040, .040, .040), (.72, .056, .094, .092), (1.22, .056, .094, .092), (1.28, .036, .060, .060)], -.122, .90, 24.5, 3, 900, .22, 1700, 4000,
  '50CalAmmo', '12.7x81APBullet; 12.7x81HEBullet', .38, 80, 'ho103', 160, 'ho103 type1 12.7mm machinegun japanese army ki43 ki61 ki84', "The heavy machine gun of the Ki-43 and the Ki-61. A light, quick relative of the American .50 cal with a weaker cartridge."),
 Gun('breda', 'Breda-SAFAT 12.7 mm Machine Gun', 'Breda 12.7', 1.385, .20, [(.20, .044, .044, .044), (.56, .044, .044, .044), (.66, .068, .092, .096), (1.28, .062, .082, .092), (1.395, .042, .050, .055)], -.122, .92, 31, 4, 700, .22, 1700, 4000,
  '50CalAmmo', '12.7x81APBullet; 12.7x81HEBullet', .38, 103, 'breda', 160, 'breda safat 12.7mm machinegun italian macchi fiat', "The heavy machine gun of the Italian Macchi and Fiat fighters. Reliable, but heavy for the punch it packs."),
 Gun('m4', '37 mm Automatic Gun M4', 'M4 37 mm', 2.273, .40, [(.40, .062, .062, .062), (.88, .062, .062, .062), (1.00, .068, .068, .122), (1.40, .070, .070, .124), (1.50, .082, .092, .132), (2.24, .082, .092, .132), (2.30, .055, .060, .090)], -.160, 1.80, 100, 9, 150, .22, 1400, 3000,
  '37x145Ammo', '37x145APBullet; 37x145HEBullet', .80, 480, 'm4', 550, 'm4 37mm autocannon american p39 airacobra p63', "The big gun that fires through the propeller hub of the P-39 Airacobra. One hit is often enough, but it fires slowly and its shells drop quickly."),
 Gun('mg131', 'MG 131 Machine Gun', 'MG 131', 1.185, .16, [(.16, .040, .040, .040), (.42, .042, .042, .042), (.62, .052, .066, .072), (1.10, .052, .066, .072), (1.20, .034, .044, .050)], -.092, .80, 20, 3, 900, .20, 1800, 4000,
  '50CalAmmo', '13x64APBullet; 13x64HEBullet', .33, 81, 'ho103', 170, 'rheinmetall borsig mg131 13mm machinegun german bf109 fw190', "The 13 mm gun in the cowling of the later Bf 109 and Fw 190. Hardly heavier than a rifle caliber gun, with small explosive shells."),
 Gun('ubs', 'Berezin UBS Machine Gun', 'Berezin UBS', 1.397, .15, [(.15, .040, .062, .036), (.58, .042, .066, .038), (.70, .060, .082, .072), (1.28, .060, .086, .072), (1.41, .038, .058, .044)], -.095, .95, 25, 4, 1000, .20, 2300, 4000,
  '50CalAmmo', '12.7x108APIBullet', .50, 73, 'ubt', 190, 'berezin ub ubs 12.7mm machinegun soviet russian yak9 lagg3 mig3 synchronized', "The gun that fires through the propeller of the Yak-9, the LaGG-3 and the MiG-3. It hits as hard as the American .50 cal and fires faster."),
 Gun('browning303_turret', 'Browning .303 Flexible Mount', '.303 Flexible', 1.135, 0, None, 0, 0, 35, 0, 1150, .28, 1500, 4000,
  '303BritishAmmo', '303APBullet; 303IncBullet', .26, 62, 'browning303', 240, 'browning 303 7.7mm machinegun british turret flexible', "A single .303 on a swivelling post for a gunner's window or a rear seat. The can beside the gun holds 200 rounds, and it also draws from other .303 ammunition boxes. Limit how far it swings in the editor so that it can not hit your own tail."),
 Gun('mg131_turret', 'MG 131 Flexible Mount', 'MG 131 Flexible', 1.185, 0, None, 0, 0, 52, 0, 900, .25, 1900, 4000,
  '50CalAmmo', '13x64APBullet; 13x64HEBullet', .33, 81, 'ho103', 300, 'rheinmetall borsig mg131 13mm machinegun german turret flexible ju88 he111', "The 13 mm gun that German bomber crews fired from the Ju 88 and the He 111. Very light for its caliber, with small explosive shells. The can beside the gun holds 100 rounds, and it also draws from other .50 cal ammunition boxes. Limit how far it swings in the editor so that it can not hit your own tail."),
 Gun('ubt_turret', 'Berezin UBT Flexible Mount', 'UBT Flexible', 1.397, 0, None, 0, 0, 57, 0, 1000, .25, 2300, 4000,
  '50CalAmmo', '12.7x108APIBullet', .50, 73, 'ubt', 330, 'berezin ub ubt 12.7mm machinegun soviet russian turret flexible il2 pe2', "The gun behind the pilot of the Il-2 and the Pe-2. It hits as hard as the American .50 cal and fires faster. The can beside the gun holds 100 rounds, and it also draws from other .50 cal ammunition boxes. Limit how far it swings in the editor so that it can not hit your own tail."),
 Gun('ho103_turret', 'Ho-103 Flexible Mount', 'Ho-103 Flexible', 1.267, 0, None, 0, 0, 58, 0, 900, .25, 1900, 4000,
  '50CalAmmo', '12.7x81APBullet; 12.7x81HEBullet', .38, 80, 'ho103', 290, 'ho103 type1 12.7mm machinegun japanese army turret flexible ki67', "The defensive gun of Japanese army bombers such as the Ki-67. A light, quick relative of the American .50 cal with a weaker cartridge. The can beside the gun holds 100 rounds, and it also draws from other .50 cal ammunition boxes. Limit how far it swings in the editor so that it can not hit your own tail."),
 Gun('breda_turret', 'Breda-SAFAT 12.7 Flexible Mount', 'Breda Flexible', 1.385, 0, None, 0, 0, 64, 0, 700, .25, 1900, 4000,
  '50CalAmmo', '12.7x81APBullet; 12.7x81HEBullet', .38, 103, 'breda', 290, 'breda safat 12.7mm machinegun italian turret flexible sm79', "The gun on the hump of the Italian SM.79 bomber. Reliable, but slow and heavy for the punch it packs. The can beside the gun holds 100 rounds, and it also draws from other .50 cal ammunition boxes. Limit how far it swings in the editor so that it can not hit your own tail."),
]
SHARES = dict(ubs='ubt')                                # guns drawn like another one
GUNS += [Gun(i, None, None, l, p, s, f, a, *[None]*14) for i, l, p, s, f, a in FIFTY]

class S(G):
    """gunkit's G with cheap shapes on the guns' own picture (gun_bands.py, painted by gun_sheet.py).
    The body functions below are run twice: here they make the outline, in gun_sheet.py they paint. So rails, rivets,
    openings and slots cost no triangles. Every visible side face shows the gun's side view, every top face its top view."""
    rects = RECT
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
        X, Y, W, H = s.rects[strip]; whole = strip[:2] != 't_'; x_, L_ = pts[0][0], pts[-1][0]-pts[0][0]; t = [math.radians(a0+360*j/seg) for j in range(seg+1)]; v = lambda j: (.02+.96*j/seg)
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
        R_ = [[s.p(x, *q) for q in s.outline(w, t, b)] for x, w, t, b in st]; d = SKIN; n = 8
        X0, X1 = st[0][0], st[-1][0]
        for A, B, qa, qb in zip(R_, R_[1:], st, st[1:]):
            ua, ub = ((q[0]-X0)/(X1-X0) for q in (qa, qb))
            for j in range(n): k = (j+1) % n; s.quad([A[j], B[j], B[k], A[k]], [s.at('skin', u, z) for u, z in ((ua, d[j]), (ub, d[j]), (ub, d[j+1]), (ua, d[j+1]))])
        s.quad(R_[-1][::-1], [s.at('paint', .5+.4*math.cos(2*math.pi*j/n), .5+.4*math.sin(2*math.pi*j/n)) for j in range(n)])
    @staticmethod
    def outline(w, t, b): c = .62*min(w, t, b); return [(w, c-b), (w, t-c), (w-c, t), (c-w, t), (-w, t-c), (-w, c-b), (c-w, -b), (w-c, -b)]
    def nose(s, st, r_barrel, m=12):
        """Front of the gun port: a round painted dome, a little wider than the shroud's first station, with a thin steel lip and a dark gap round the barrel.
        No plate and no bolts (User's choice). The lip never reaches past the muzzle."""
        x, *size = st; a, r, d = r_barrel+.007, 1.10*max(size), min(.050, x-.01); lip = a+.004; c = [(math.cos(2*math.pi*j/m), math.sin(2*math.pi*j/m)) for j in range(m+1)]
        P = [(x+.012, r*.86)]+[(x-.002-(d-.002)*math.sin(q), lip+(r-lip)*math.cos(q)) for q in map(math.radians, (0, 32, 62, 90))]; U = (.70, .715, .74, .765, .79)      # a stretch of skin without seams or rivets
        for (y0, r0), (y1, r1), u0, u1 in zip(P, P[1:], U, U[1:]):
            for (p0, q0), (p1, q1), j in zip(c, c[1:], range(m)): s.quad([s.p(y1, r1*p0, r1*q0), s.p(y0, r0*p0, r0*q0), s.p(y0, r0*p1, r0*q1), s.p(y1, r1*p1, r1*q1)], [s.at('skin', u, .39+.08*v/m) for u, v in ((u1, j), (u0, j), (u0, j+1), (u1, j+1))])
        for y0, r0, y1, r1, n in ((x-d, lip, x-d, a, 'steel'), (x-d, a, x-d+.030, r_barrel-.001, 'dark')):
            for (p0, q0), (p1, q1) in zip(c, c[1:]): s.face([s.p(y0, r0*p0, r0*q0), s.p(y1, r1*p0, r1*q0), s.p(y1, r1*p1, r1*q1), s.p(y0, r0*p1, r0*q1)], [s.at(n, *q) for q in ((.1, .1), (.9, .1), (.9, .9), (.1, .9))], V((0, 0, 1)))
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

def cut(pts, x1):
    """The part of an outline in front of x1."""
    a = [p for p in pts if p[0] < x1]
    if len(a) < len(pts): (x0, r0), (x2, r2) = a[-1], pts[len(a)]; a.append((x1, r0+(r2-r0)*(x1-x0)/(x2-x0)))
    return a
def jacket(m, name, x0, x1, r, seg=10): m.tube(name if x1 > .5 else 't_cast', [(x0, r), (max(x1, x0+.012), r)], seg)

def muzzle20(m, x1):
    m.barrel('t_dark', [(0, .0195), (.085, .0195), (.088, .0155), (.430, .0160)], .010, 8); m.tube('t_steel', [(.430, .0160), (.432, .0255)], 8); m.tube('spring', [(.432, .0255), (.640, .0265)], 8); m.tube('t_steel', [(.640, .0265), (.642, .0320), (x1, .0320)])
def body20(m):
    m.tube('t_dark', [(.785, .0320), (.788, .0225), (1.210, .0290), (1.790, .0300)]); m.blk('iron', 1.205, 1.262, -.010, .060, .024, own=True)          # tapered barrel, gas block
    for q in (1, -1): m.tube('t_steel', [(1.262, .0085), (1.835, .0085)], 6, up=.047, side=q*.013)                                                       # gas cylinders
    m.blk('black', 1.785, 2.415, -.060, .026, .046, end='plate'); m.blk('black', 2.095, 2.400, .026, .034, .032, skip='b'); m.toprivets(span(2.120, 2.380, 6), .024)
    m.rail('iron', 1.795, 2.405, -.058, -.042); m.rail('iron', 2.080, 2.405, .010, .023); m.rivets(span(1.810, 2.390, 11), -.050); m.hole(2.130, 2.230, -.028, -.004); m.rail('iron', 2.260, 2.390, -.026, -.006); m.rivets((1.800, 1.850), -.018, .007)
    m.slab('cast', [(1.830, .026), (2.080, .026), (2.080, .140), (2.035, .180), (1.875, .180), (1.830, .140)], .072)                                     # belt feed on top
    m.rail('iron', 1.838, 2.072, .030, .044); m.hole(1.860, 2.050, .072, .108); m.rail('iron', 1.850, 2.060, .118, .128); m.rivets(span(1.850, 2.060, 6), .037); m.rivets((1.900, 1.955, 2.010), .152); m.plate('iron', 1.945, 1.965, .060); m.toprivets((1.890, 1.920, 1.990, 2.020), .050)
    m.blk('iron', 2.300, 2.330, -.022, -.006, .012, .056, own=True, skip='l'); m.end('t_steel', 2.415, 2.500, .0265, up=-.012)                           # cocking lug, buffer

def muzzleS(m, x1): m.barrel('t_dark', cut([(0, .0145), (.50, .0168), (.51, .0168)], x1), .010, 8)
def bodyS(m):                                           # wing gun, measured off a drawing in the Soviet manual (Fig. 1, scaled to 1.679 m): everything behind the barrel is round
    m.tube('t_dark', [(.500, .0168), (.985, .0185)], 8); m.tube('t_steel', [(.519, .0140), (.985, .0140)], 6, up=-.037); m.cap('steel', .519, .0140, 6, -.037, k=.44)      # gas cylinder under the barrel
    m.blk('iron', .521, .584, -.060, .024, .023, own=True); m.blk('iron', .740, .780, -.059, .025, .023, own=True)                       # clamps
    m.cap('cast', .985, .0475, 10, -.019); m.tube('t_steel', [(.985, .0475), (1.026, .0475)], up=-.019); m.tube('t_dark', [(1.026, .0470), (1.200, .0490)], up=-.019)      # collar, neck
    m.cap('cast', 1.198, .0790, 12, -.020); m.tube('cage', [(1.198, .0790), (1.423, .0790)], 12, up=-.020); m.cap('cast', 1.423, .0790, 12, -.020, front=False)      # the drum that turns the rounds into the gun
    m.slab('black', [(1.141, .020), (1.233, .020), (1.233, .083), (1.150, .083), (1.141, .074)], .040, end='plate', skip='b'); m.rail('iron', 1.148, 1.226, .066, .076); m.rivets(span(1.155, 1.220, 3), .048, .006); m.plate('iron', 1.165, 1.220, .026)      # housing in front of the drum
    m.slab('black', [(1.265, .010), (1.376, .010), (1.376, .062), (1.366, .073), (1.265, .073)], .042, end='plate', skip='b'); m.rail('steel', 1.268, 1.373, .030, .052); m.rivets(span(1.280, 1.362, 4), .041, .005); m.plate('iron', 1.280, 1.360, .024); m.toprivets(span(1.285, 1.355, 3), .034)      # feed cover with its riveted plate
    m.tube('t_dark', [(1.423, .0610), (1.476, .0610), (1.477, .0555), (1.658, .0535)], up=-.019); m.cap('cast', 1.658, .0530, 10, -.019, front=False); m.end('t_steel', 1.658, 1.679, .0190, 6, up=-.036)      # receiver, cap, plug of the electric trigger
    m.blk('black', 1.430, 1.474, .020, .056, .026, end='plate', skip='bf'); m.hole(1.440, 1.464, .034, .050); m.blk('steel', 1.480, 1.578, .015, .040, .030, end='steel', skip='b'); m.toprivets(span(1.492, 1.566, 4), .022)      # hatch and plate on top

def muzzle99(m, x1): m.barrel('t_dark', cut([(0, .0215), (.030, .0150), (.320, .0190)], x1), .0105)
def body99(m):
    m.tube('t_cast', [(.319, .0190), (.322, .0365)]); m.tube('jacket99', [(.322, .0365), (.682, .0365)]); m.tube('t_dark', [(.710, .0370), (1.295, .0390)]); m.end('t_steel', 1.290, 1.331, .0430)      # slotted spring housing, receiver
    m.blk('black', .714, 1.142, -.048, .004, .044); m.rail('iron', .725, 1.130, -.044, -.030); m.rail('iron', .725, 1.130, -.010, .001); m.rivets(span(.740, 1.120, 8), -.037); m.hole(.880, 1.040, -.026, -.014)
    for x in (.680, 1.140): m.blk('iron', x, x+.036, -.074, .078, .046); m.rivets((x+.018,), .062, .007); m.rivets((x+.018,), -.058, .007)               # mounting brackets
    m.blk('iron', 1.174, 1.300, .034, .074, .024); m.rivets((1.190, 1.285), .056)
    m.blk('cast', .795, .950, .028, .060, .032, skip='tb', own=True); m.cap('drum', .800, .122, 14, .165); m.tube('t_cast', [(.800, .122), (.945, .122)], 14, up=.165); m.cap('drum', .945, .122, 14, .165, 0, False)      # 60 round drum

def muzzle103(m, x1):
    m.barrel('t_dark', [(0, .0280), (.135, .0170), (.150, .0195), (.220, .0205)], .0140); jacket(m, 'jacket103', .220, x1, .0210)
def body103(m):
    m.blk('black', .655, .728, -.042, .038, .037, end='plate'); m.slab('black', [(.720, -.076), (1.228, -.076), (1.228, .066), (.785, .066), (.720, .038)], .035, end='plate')
    m.hole(.795, .905, .014, .050); m.rail('iron', .788, .914, .051, .059); m.rail('iron', .788, .914, .004, .012); m.rail('iron', .735, 1.224, -.074, -.056); m.rail('iron', .960, 1.222, .050, .063)
    m.rivets(span(.750, 1.210, 9), -.065); m.rivets(span(.975, 1.210, 6), .056); m.rail('iron', 1.000, 1.170, -.010, .008); m.hole(1.006, 1.164, -.005, .003); m.rivets((.690,), 0, .009); m.rivets((.930,), -.020, .008)
    m.slab('black', [(.795, .066), (1.000, .066), (.990, .078), (.803, .078)], .037, skip='b', w2=.031); m.blk('black', 1.006, 1.222, .066, .073, .029, skip='b'); m.toprivets(span(.820, .975, 4), .022); m.toprivets(span(1.025, 1.205, 5), .021); m.plate('iron', .880, .892, .026)
    m.blk('iron', 1.020, 1.036, -.012, .004, .020, .055, own=True, skip='l'); m.end('t_steel', 1.228, 1.267, .0220, up=.020)

def muzzleB(m, x1):
    m.barrel('t_steel', [(0, .0150), (.090, .0170), (.092, .0260), (.140, .0260)], .0072); jacket(m, 'jacketbreda', .140, x1, .0245)
def bodyB(m):
    m.tube('t_steel', [(.578, .0245), (.580, .0300), (.645, .0310)]); m.slab('black', [(.640, -.080), (1.004, -.080), (1.004, .056), (.700, .056), (.682, .072), (.655, .072), (.640, .058)], .044)      # front plates
    m.blk('black', .998, 1.298, -.072, .056, .036, end='plate'); m.blk('iron', .784, .900, -.046, .006, .056); m.hole(.800, .884, -.036, -.006)           # receiver, belt opening
    m.rail('cast', .846, 1.000, .012, .054); m.rivets((.866, .980), .033, .008); m.rail('iron', .905, 1.000, -.076, -.060); m.rivets((.670,), .055, .008); m.rivets((.665, .725), -.062, .006)
    m.rail('iron', 1.010, 1.290, -.068, -.052); m.rail('iron', 1.010, 1.290, .004, .012); m.rail('iron', 1.010, 1.290, .040, .052); m.hole(1.060, 1.200, -.030, -.016); m.rivets(span(1.025, 1.280, 6), -.060); m.rivets(span(1.025, 1.280, 6), .046)
    m.blk('iron', 1.020, 1.270, .056, .063, .022, skip='b'); m.toprivets(span(1.030, 1.280, 6), .029); m.toprivets(span(.740, .980, 5), .034); m.plate('iron', .850, .990, .030); m.blk('iron', 1.236, 1.250, .062, .098, .006, own=True, skip='b')
    m.tube('t_steel', [(1.298, .0220), (1.331, .0220), (1.334, .0320), (1.385, .0320)]); m.cap('steel', 1.385, .0320, 10, front=False, k=.44)              # buffer with its big cap

def muzzle37(m, x1): m.barrel('t_dark', cut([(0, .0290), (.060, .0290), (.063, .0265), (1.36, .0330)], x1), .0185)
def body37(m):
    m.tube('t_steel', [(1.359, .0330), (1.362, .0450), (1.455, .0460)]); m.cap('steel', .950, .0280, 10, -.078, k=.44); m.tube('t_cast', [(.950, .0280), (1.455, .0280)], up=-.078); m.blk('iron', .985, 1.015, -.112, .038, .038, own=True)      # recoil cylinder under the barrel
    m.slab('black', [(1.450, -.105), (2.250, -.105), (2.250, .030), (2.200, .046), (1.450, .046)], .052, end='plate')
    m.rail('iron', 1.460, 2.240, -.102, -.082); m.rail('iron', 1.460, 2.190, .024, .040); m.rivets(span(1.480, 2.220, 12), -.092); m.rivets(span(1.480, 2.170, 10), .032); m.hole(1.620, 1.700, -.050, .006); m.rail('cast', 1.730, 1.990, -.060, .012); m.rail('iron', 2.020, 2.220, -.040, -.018); m.hole(2.030, 2.210, -.033, -.025); m.rivets((1.750, 1.970), -.024, .009)
    m.toprivets(span(1.480, 1.690, 5), .038); m.toprivets(span(2.030, 2.170, 4), .038); m.plate('iron', 1.560, 1.580, .046); m.blk('iron', 2.120, 2.150, -.040, -.018, .018, .068, own=True, skip='l'); m.end('t_steel', 2.250, 2.273, .0260, 8, up=-.030)
    r, q, n = .255, .165, 16; a = [(math.cos(2*math.pi*(j+.5)/n), math.sin(2*math.pi*(j+.5)/n)) for j in range(n+1)]; p = lambda x, r, j: m.p(x, r*a[j][0], .235+r*a[j][1])      # 30 round ring magazine
    m.tube('t_cast', [(1.720, r), (1.995, r)], n, up=.235, a0=180/n)
    for j in range(n):
        m.face([p(1.720, q, j), p(1.995, q, j), p(1.995, q, j+1), p(1.720, q, j+1)], [m.at('cast', *c) for c in ((.1, .1), (.9, .1), (.9, .9), (.1, .9))], V((-a[j][0]-a[j+1][0], -a[j][1]-a[j+1][1], 0)))
        for x, z in ((1.720, 1), (1.995, -1)): m.face([p(x, w, i) for w, i in ((q, j), (r, j), (r, j+1), (q, j+1))], [m.at('drum', .5+.5*w/r*a[i][0], .5-.5*w/r*a[i][1]) for w, i in ((q, j), (r, j), (r, j+1), (q, j+1))], V((0, 0, z)))

def muzzle131(m, x1):
    m.barrel('t_dark', [(0, .0170), (.044, .0115), (.046, .0190), (.106, .0190), (.110, .0155), (.164, .0155)], .0080, 8)
    if x1 < .2: return                                  # gun port: the rest is inside
    m.tube('jacket131', [(.165, .0175), (.347, .0175)], 8)
    m.tube('t_dark', [(.347, .0178), (.404, .0182), (.408, .0320)], 8); m.tube('jacket131b', [(.408, .0320), (.491, .0320)], 8); m.tube('t_steel', [(.491, .0300), (.534, .0300)], 8); m.tube('t_dark', [(.534, .0330), (.616, .0330), (.618, .0345), (x1, .0345)], 8)
def body131(m):
    m.blk('black', .663, 1.110, -.057, -.012, .024, end='plate', skip='f'); m.slab('black', [(.660, -.050), (.955, -.050), (.955, .030), (.940, .040), (.660, .040)], .034, end='plate')      # rail with the grip, receiver
    m.blk('iron', .672, .706, -.060, .046, .038); m.slab('black', [(.722, .040), (.838, .040), (.832, .054), (.728, .054)], .036, skip='b', w2=.028)                                             # mounting lug, feed cover
    m.hole(.745, .822, -.008, .026); m.rail('iron', .738, .830, .027, .035); m.rail('iron', .738, .830, -.017, -.009); m.rail('iron', .845, .950, -.004, .010); m.rivets((.862, .935), .024, .005); m.rivets((.689,), .030, .006); m.rivets((.689,), -.044, .006)
    m.rail('iron', .720, 1.100, -.034, -.018); [m.hole(x, x+.008, -.030, -.022) for x in span(.845, 1.075, 13)]; m.rivets(span(.730, 1.095, 9), -.049, .0035)      # slide with its teeth
    m.blk('iron', .850, .945, .040, .047, .022, skip='b'); m.toprivets((.740, .820), .018); m.toprivets(span(.860, .935, 3), .015); m.plate('iron', .765, .795, .026)
    m.tube('t_dark', [(.955, .0225), (1.136, .0225), (1.138, .0310), (1.185, .0310)], 8); m.cap('black', 1.185, .0310, 8, front=False, k=.44)      # rear tube and buffer cap

def muzzleUB(m, x1): m.barrel('t_dark', [(0, .0115), (.170, .0125), (x1, .0145)], .0066)
def bodyUB(m):
    m.cap('steel', .160, .0125, 8, .042, k=.44); m.tube('t_dark', [(.160, .0125), (.574, .0125)], 8, up=.042); m.tube('t_steel', [(.574, .0145), (.698, .0145)], 8, up=.042)      # gas cylinder above the barrel
    m.blk('iron', .165, .222, -.018, .056, .018, own=True); m.blk('iron', .446, .478, -.018, .057, .018, own=True)                                  # clamps
    m.blk('black', .695, .850, -.022, .059, .034, end='plate'); m.blk('black', .840, 1.036, -.056, .044, .050, end='plate'); m.blk('black', 1.030, 1.262, -.040, .064, .035, end='plate', skip='f'); m.blk('black', 1.250, 1.346, -.040, .068, .040, end='plate')      # front block, feed, receiver, back
    m.rail('iron', .705, .835, .042, .054); m.rivets((.790,), .012, .010); m.rivets((.715, .745), -.010, .005); m.hole(.862, 1.014, -.026, .020); m.rail('iron', .855, 1.022, .022, .032); m.rail('iron', .855, 1.022, -.048, -.030); m.rivets(span(.870, 1.005, 4), -.039)
    m.rail('iron', 1.045, 1.240, .044, .058); m.rail('cast', 1.060, 1.225, -.018, .022); m.hole(1.075, 1.165, -.004, .008); m.rivets(span(1.055, 1.235, 6), -.031); m.rivets((1.205,), .002, .007); m.rail('iron', 1.262, 1.336, -.026, .040); m.rivets((1.275, 1.323), .055, .006); m.rivets((1.275, 1.323), -.033, .005)
    m.blk('iron', .720, 1.030, .059, .066, .020); m.toprivets(span(.715, .830, 4), .027); m.toprivets(span(1.060, 1.240, 5), .026); m.toprivets((1.270, 1.325), .030); m.plate('iron', 1.080, 1.220, .018)
    m.blk('iron', .862, .882, .050, .064, .012, .030, own=True); m.slab('cast', [(.862, .064), (.882, .064), (.885, .128), (.859, .128)], .012, .036, own=True, skip='b')                # upright charging handle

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
Look = namedtuple('Look', 'muzzle body front under feet wide r_port eject')
DRAW = dict(browning303=Look(muzzle303, body303, .53, -.070, (.86,), .023, .018, None), mg151=Look(muzzle151, body151, .74, -.060, (1.02, 1.36), .045, .0200, None), mk108=Look(muzzle108, body108, .42, -.080, (.62, .97), .070, .0235, None),
            vya23=Look(muzzle23, body23, .83, -.040, (1.50, 1.98), .036, .0200, None), hispano=Look(muzzle20, body20, .785, -.050, (1.84, 2.34), .036, .0325, None), shvak=Look(muzzleS, bodyS, .50, -.070, (1.24, 1.53), .034, .0168, None), type99=Look(muzzle99, body99, .32, -.040, (.79, 1.07), .036, .0175, None),
            ho103=Look(muzzle103, body103, .66, -.066, (.77, 1.17), .028, .0212, None), breda=Look(muzzleB, bodyB, .58, -.066, (.72, 1.22), .030, .0247, None), m4=Look(muzzle37, body37, 1.36, -.095, (1.54, 2.16), .044, .0290, None),
            mg131=Look(muzzle131, body131, .663, -.055, (.76, 1.03), .026, .0182, None), ubt=Look(muzzleUB, bodyUB, .700, -.038, (.80, 1.20), .034, .0130, None),
            anm2=Look(muzzle50, body50, .634, -.060, (.800, 1.290), .042, .0240, (1.02, -.075)))

def begin(name):
    root, mat = start(name); mat.name = 'kerbach_guns'
    for i in mat.mumatprop.texture.properties: i.tex = i.tex.replace('kerbach', 'kerbach_guns')
    return root, mat

def fixed(g, out):
    q_ = SHARES.get(g.id, g.id); k = DRAW[q_]; L = g.length; root, mat = begin(g.id); b, c = S(L, q_), S(L)
    k.muzzle(b, k.front); k.body(b); feet(b, k.feet, k.wide, k.under, g.foot); k.muzzle(c, g.plate); c.nose(g.port[0], k.r_port); c.skin(g.port)
    O = b.make('Bare', mat, root, GUN), c.make('Cowl', mat, root, GUN)
    T = lambda pts: [GUN@q for q in pts]
    tube = lambda x0, x1, r, n=8: T([V((r*math.cos(2*math.pi*j/n), r*math.sin(2*math.pi*j/n), L/2-x)) for x in (x0, x1) for j in range(n)])
    body_ = [q for q in b.v if L/2+q.y > k.front+.03 and (g.id not in ('type99', 'm4') or abs(q.x) < .10 and q.z < .12)]   # magazines on top stay outside the collider; after the turn: forward = -Y, up = Z
    lo, hi = ([fn(q[i] for q in body_) for i in range(3)] for fn in (min, max))
    hull(O[0], 'BareHull1', tube(0, k.front+.05, .021), L); hull(O[0], 'BareHull2', [V((a, y, h)) for a in (lo[0], hi[0]) for y in (lo[1], hi[1]) for h in (lo[2], hi[2])], L)
    hull(O[1], 'CowlHull1', tube(max(0, g.plate-.045), g.plate, g.port[0][1]), L)
    hull(O[1], 'CowlHull2', T([V((i*w_, y, L/2-x)) for x, w_, t, d in g.port for i in (1, -1) for y in (t, -d)]), L)
    points(root, 0, L=L, eject=k.eject or (g.attach, g.foot))
    export(root, f'{out}/{g.id}.mu')

# Flexible mounts. H = height of the pitch axis, P = where the gun is held; R = foot size (the post is 0.56 R wide at the bottom), w = half width between the arms, back = end of the receiver; can = (x0, x1, y0, y1, half width, sideways); feed = (x, height) of the belt; case = cartridge half length
# hold = length of the cradle; bead = (x, height it stands on) of the front sight, or None for just behind the barrel; grip = x of a pistol grip instead of the spade grips
Mount = namedtuple('Mount', 'gun H P R w back low can feed case eject hold bead grip', defaults=(.200, None, None))
MOUNTS = dict(browning303_turret=Mount('browning303', .42, .70, .150, .062, 1.043, -.077, (.600, .800, -.110, .040, .050, -.125), (.695, .044), .040, (.85, -.095)),
              anm2_turret=Mount('anm2', .48, 1.00, .200, .078, 1.370, -.064, (.765, .995, -.115, .075, .060, -.165), (.915, .080), .055, (1.02, -.075)),
              mg131_turret=Mount('mg131', .48, .770, .190, .070, .955, -.057, (.650, .860, -.165, -.005, .058, -.165), (.784, .012), .042, (.80, -.075), .110, (.360, .016), .900),
              ubt_turret=Mount('ubt', .48, 1.090, .200, .074, 1.346, -.040, (.825, 1.050, -.180, -.010, .060, -.170), (.938, .002), .060, (.94, -.075), bead=(.460, .056)),
              ho103_turret=Mount('ho103', .48, .965, .190, .072, 1.228, -.076, (.745, .955, -.140, .020, .058, -.165), (.850, .034), .044, (.93, -.090)),
              breda_turret=Mount('breda', .48, 1.070, .200, .074, 1.298, -.072, (.735, .950, -.200, -.036, .058, -.170), (.842, -.020), .044, (.98, -.090)))
def upright(s, strip, pts, seg=10):
    """Round part on an upright axis, [(height, radius), ...] from the top down."""
    n = len(s.v); s.tube(strip, [(-h, r) for h, r in pts], seg)
    for i in range(n, len(s.v)): x, y, z = s.v[i]; s.v[i] = V((x, z-s.L/2, -y))         # along the gun -> up
def turret(g, out):
    """BDArmory turns yawTransform and pitchTransform, which must rest at zero rotation. Mesh names follow the recolor file: Core = foot, Bare = yoke, Cowl = gun."""
    k = MOUNTS[g.id]; H, P, R, w = k.H, k.P, k.R, k.w; root, mat = begin(g.id); base = empty('turretBase', (0, 0, 0), 0, root); base.rotation_euler = (0, 0, math.pi)
    yaw = empty('yawTransform', (0, 0, 0), 0, base); pitch = empty('pitchTransform', (0, 0, H), 0, yaw)
    f = S(0)                                            # only the flared post stands on the aircraft: no light disk under it (User's choice)
    upright(f, 't_cast', [(.150, .044), (.075, .050), (.045, .068), (0, R*.56)])
    rim = sorted({(round(q.x, 5), round(q.z, 5)) for q in f.v if abs(q.y) < 1e-5}, key=lambda q: math.atan2(q[1], q[0]))       # closed underneath, in dark metal: seen through glass or a cargo bay without it one looks into the turret
    f.face([V((x, 0, z)) for x, z in rim], [f.at('black', .5+.4*x/R/.56, .5+.4*z/R/.56) for x, z in rim], V((0, -1, 0)))
    y = S(0); upright(y, 't_steel', [(.202, .044), (.148, .046)]); y.blk('red', -.066, -.042, .170, .186, .008, skip='k'); y.blk('steel', -.038, .038, .200, .226, w+.012)
    for q in (1, -1): y.slab('steel', [(-.030, .226), (.030, .226), (.020, H+.020), (-.020, H+.020)], .007, q*w, skip='b'); y.bar('iron', 0, q*(w+.013), H, .016, .007, 6, 'r' if q > 0 else 'l')
    L = 2*P; m = S(L, k.gun); d = DRAW[k.gun]; d.muzzle(m, d.front); d.body(m); B, F = k.back, k.low; m.gun = None                                          # from here on everything is plain
    m.blk('steel', P-.040, P+k.hold, F-.015, F, w-.016, skip='t')
    for q in (1, -1): m.slab('steel', [(P-.040, F-.015), (P+.060, F-.015), (P+.022, .022), (P-.022, .022)], .005, q*(w-.013), skip='b'+('l' if q > 0 else 'r'))
    if k.grip:
        q = k.grip; m.slab('black', [(q, F+.004), (q+.055, F+.004), (q+.100, F-.112), (q+.056, F-.120), (q+.018, F-.050)], .014, skip='t'); m.blk('iron', q-.042, q+.020, F-.040, F-.034, .006); m.blk('iron', q-.048, q-.042, F-.040, F+.002, .006, skip='t')      # pistol grip, trigger guard
    for h in () if k.grip else (.055, -.048): m.blk('iron', B, B+.105, h-.005, h+.005, .010, skip='fk'); m.blk('iron', B+.092, B+.104, h-.005, h+.005, .050, skip='lr')       # frame and spade grips
    for q in () if k.grip else (1, -1): m.blk('black', B+.086, B+.110, -.054, .061, .012, q*.058)
    x, y_ = k.bead or (d.front+.060, .030); m.blk('iron', x, x+.005, y_, .140, .0025, skip='b')                                                                                  # front sight
    x = B-.085; m.blk('iron', x-.003, x+.003, .050, .104, .003, skip='b')
    for r0, r1 in ((.033, .038), (.011, .015)):                                                                                                             # ring sight, flat and seen from both sides
        for j in range(8):
            c = [(r, math.radians(45*i+22.5)) for r, i in ((r0, j), (r1, j), (r1, j+1), (r0, j+1))]
            for z in (1, -1): m.face([m.p(x-z*.001, r*math.cos(a), .140+r*math.sin(a)) for r, a in c], [m.at('iron', *q) for q in ((.2, .2), (.8, .2), (.8, .8), (.2, .8))], V((0, 0, z)))
    for dx, dy in ((.036, .0012), (.0012, .036)):
        for z in (1, -1): m.face([m.p(x-z*.0005, a, .140+b) for a, b in ((-dx, -dy), (dx, -dy), (dx, dy), (-dx, dy))], [m.at('iron', *q) for q in ((.2, .2), (.8, .2), (.8, .8), (.2, .8))], V((0, 0, z)))
    x0, x1, y0, y1, a, s_ = k.can; tin = 'can303' if k.gun in ('browning303', 'shkas') else 'can50'; m.blk('olive', x0, x1, y0, y1, a, s_, skip='tlr')
    for q in (1, -1): m.face([m.p(x, s_+q*a, y) for x, y in ((x0, y0), (x1, y0), (x1, y1), (x0, y1))], [m.at(tin, 1-u if q < 0 else u, v) for u, v in ((0, 1), (1, 1), (1, 0), (0, 0))], V((q, 0, 0)))       # stencil reads right on both sides
    m.blk('olive', x0-.005, x1+.005, y1, y1+.008, a+.004, s_, skip='b')
    m.blk('steel', (x0+x1)/2-.05, (x0+x1)/2+.05, F-.002, F+.010, (abs(s_)-a)/2, -(abs(s_)-a)/2, skip='lr')                                                   # can on the left, held by a bracket
    fx, fy = k.feed; h = k.case; e0, e1 = -abs(s_)+a*.6, -.030; pts = [(e0+(e1-e0)*t, max(fy+.018*math.sin(math.pi*min(1, t*1.1)), y1+.010 if t < .5 else 0)) for t in span(0, 1, 5)]        # belt from the can into the feed opening, painted on a curved strip
    for i, ((q0, h0), (q1, h1)) in enumerate(zip(pts, pts[1:])):
        c = [(fx-h, q0, h0), (fx+h, q0, h0), (fx+h, q1, h1), (fx-h, q1, h1)]; uv = [m.at('belt', v, u) for u, v in ((i/4, 0), (i/4, 1), ((i+1)/4, 1), ((i+1)/4, 0))]
        for z in (0, 1): m.face([m.p(x, q, y-.008*z) for x, q, y in c], uv, V((0, 1-2*z, 0)))
        for z, x in ((1, fx-h), (-1, fx+h)): m.face([m.p(x, q0, h0), m.p(x, q1, h1), m.p(x, q1, h1-.008), m.p(x, q0, h0-.008)], [m.at('brass', *q) for q in ((.2, .2), (.8, .2), (.8, .8), (.2, .8))], V((0, 0, z)))
    O = [q.make(n, mat, par, AIM) for q, n, par in ((f, 'Core', base), (y, 'Bare', yaw), (m, 'Cowl', pitch))]
    box = lambda l, x0, x1, a0, a1, y0, y1: [AIM@V((r, q, l/2-x)) for r in (a0, a1) for q in (y0, y1) for x in (x0, x1)]
    hull(O[0], 'CoreHull1', [AIM@V((r*math.cos(math.pi/6*j), q, r*math.sin(math.pi/6*j))) for q, r in ((0, R*.56), (.045, .068), (.150, .042)) for j in range(12)], 0)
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
        put('mass', f'{g.kg/1000:g}'); text = g.text; t = t.replace('name = 50CalAmmo', 'name = '+g.ammo); n = 200 if '303' in g.id else 100; put('amount', n); put('maxAmount', n)
    for k, v in dict(model='KerbachEngineering/Parts/'+g.id, title=g.title, description=text+f" Needs a supply of {'.303' if '303' in g.id else '.50 cal' if g.ammo == '50CalAmmo' else g.ammo.split('x')[0].split('mm')[0]+' mm'} ammunition.", tags=f'{g.tags} gun fixed weapon ww2 kerbach'.replace('fixed ', '' if g.port is None else 'fixed '), cost=g.cost, shortName=g.short,
                     roundsPerMinute=g.rpm, maxDeviation=g.spread, maxEffectiveDistance=g.effective, maxTargetingRange=g.range, bulletType=g.shells, ammoName=g.ammo, shellScale=g.case, heatPerShot=g.heat, fireSoundPath=f'KerbachEngineering/Sounds/gun_{g.sound}_'+('loop' if g.rpm > 300 else 'shot'), overheatSoundPath=f'KerbachEngineering/Sounds/gun_{g.sound}_end' if g.rpm > 300 else 'BDArmory/Parts/50CalTurret/sounds/turretOverheat', oneShotSound='false' if g.rpm > 300 else 'true', tracerInterval=4 if g.ammo[:3] in ('303', '50C') else 2).items(): put(k, v)
    return t.replace('kerbach_anm2_turret', 'kerbach_'+g.id).replace('kerbach_anm2', 'kerbach_'+g.id)

if __name__ == '__main__':                              # the .mu add-on can only be started once, so every gun gets its own run
    import subprocess
    if len(sys.argv) > 2:
        g = next(g for g in GUNS if g.id == sys.argv[2]); print('==', g.id); (fixed if g.port else turret)(g, sys.argv[1])
        if g.title: open(f'{sys.argv[1]}/{g.id}.cfg', 'w').write(tagged((snap if g.id.endswith('_turret') else str)(config(g, os.path.dirname(os.path.abspath(__file__))))))
    else: [subprocess.run([sys.executable, __file__, sys.argv[1], g.id], check=True) for g in GUNS]
