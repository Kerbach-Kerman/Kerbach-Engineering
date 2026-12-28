"""Aircraft machine guns of the First World War: Vickers and LMG 08/15 (fixed), Lewis and Parabellum (flexible mounts). Same builder and style as ww2_guns.py, on a picture of their own, kerbach_guns3.png (ww1_sheet.py).
Usage: python ww1_guns.py OUTDIR [id]   writes <id>.mu and <id>.cfg. Budget: 400 triangles for each look of a fixed gun, 700 for a flexible mount.
New gun = one GUNS3 line, a muzzle and a body function, its VIEW3 (at the end) and a LOOK3 or MOUNT3 entry; then paint the picture again. Ids start with ww1_, so the recolor files can tell the pictures apart.
Never move foot, attach, length, or a mount's H and P of a finished gun: saved craft depend on them. Coordinates as in ww2_guns.py: metres behind the muzzle, sideways (+ is the gun's right), up from the bore.
Shapes are measured off side photos (imfdb.org): the Vickers and the LMG 08/15 as aircraft guns, the Lewis Mk III, the Parabellum MG 14 with the wide jacket."""
from ww2_guns import *
import re, gun_bands
SIZE_3 = 2048                                           # receivers are painted at 1000 px per metre
VIEW3 = dict(ww1_vickers=(.584, 1.012, -.046, .072, .062), ww1_lmg0815=(.714, 1.126, -.086, .076, .070), ww1_lewis=(.560, .982, -.064, .064, .034), ww1_parabellum=(.676, 1.060, -.034, .074, .044))
VIEW.update(VIEW3)                                      # slab() and the painter look guns up there
COPIED = ('skin', 'disc', 't_steel', 't_dark', 't_cast', 't_iron', 'belt', 'cage', 'drum')+gun_bands.MATS+('olive',)      # painted once, for the guns' picture, and copied over
OWN = dict(louvres=(530, 330), slots08=(573, 280), slots14=(618, 226), panrim=(60, 700), pantop=(230, 230), wood=(180, 100))      # jackets unrolled, ammunition pan, stock
RECT3, x_, y_, row_ = {}, 8, 8, 0
for n_, w_, h_ in [(n, *RECT[n][2:]) for n in COPIED]+[(n, *q) for n, q in OWN.items()]+[(g+'_'+k, round((v[1]-v[0])*1000), round((v[3]-v[2] if k == 'side' else 2*v[4])*1000)) for g, v in VIEW3.items() for k in ('side', 'top')]:
    if x_+w_+8 > SIZE_3: x_, y_, row_ = 8, y_+row_+12, 0
    assert y_+h_+8 <= SIZE_3, 'the picture is full'
    RECT3[n_] = (x_, y_, w_, h_); x_ += w_+12; row_ = max(row_, h_)
class S3(S):
    """S on the old guns' picture."""
    rects = RECT3
    @staticmethod
    def at(name, u, v): x, y, w, h = RECT3[name]; return (x+u*w)/SIZE_3, 1-(y+v*h)/SIZE_3

BALL = '303BallBullet; 303BuckinghamBullet'; GERMAN = '7.92x57BallBullet; 7.92x57APBullet'
SWING = ' Limit how far it swings in the editor so that it can not hit your own tail or propeller.'
# rates of fire: free firing, without the synchronizer. Vickers 450 to 600 (Wikipedia), LMG 08/15 400 to 500 (The Vintage Aviator), Lewis Mk III 700 (britishempire.co.uk), Parabellum 700 (Wikipedia)
# kg: Vickers 11 to 14, LMG 26 lb, Lewis 17 lb, Parabellum 9.5, plus my estimate for mounts; spread, effective range and heat (about 9 seconds of steady fire) are my choices
GUNS3 = [
 Gun('ww1_vickers', 'Vickers .303 Aircraft Machine Gun', 'Vickers .303', 1.080, .100, [(.100, .036, .036, .036), (.190, .040, .046, .038), (.300, .062, .092, .056), (.980, .056, .088, .060), (1.090, .030, .045, .040)], -.095, .78, 14, 3, 500, .25, 1500, 3500,
  '303BritishAmmo', BALL, .26, 143, 'vickers', 60, 'vickers 303 7.7mm machinegun british sopwith camel se5a spad', "The gun of the Sopwith Camel, which carried two of them in the hump that gave it its name. The big jacket held water on the ground; in the air, slots let the wind do the cooling."),
 Gun('ww1_lmg0815', 'LMG 08/15 "Spandau" Machine Gun', 'LMG 08/15', 1.168, .160, [(.160, .036, .036, .036), (.240, .040, .050, .038), (.350, .056, .090, .050), (.720, .056, .092, .062), (.840, .062, .092, .096), (1.090, .058, .086, .096), (1.180, .032, .045, .050)], -.125, .92, 15, 3, 450, .25, 1500, 3500,
  '303BritishAmmo', GERMAN, .27, 158, 'lmg0815', 60, 'lmg 0815 08/15 spandau maxim 7.92mm machinegun german fokker albatros dr1 d7', "The gun of the Red Baron. Pilots on the other side named it after the Spandau arsenal stamped on it. Two of them sat in front of the pilot of the Fokker Dr.I and the Albatros."),
 Gun('ww1_lewis_turret', 'Lewis Mk III Flexible Mount', 'Lewis Flexible', 1.060, 0, None, 0, 0, 24, 0, 700, .30, 1400, 3500,
  '303BritishAmmo', BALL, .26, 102, 'lewis', 110, 'lewis 303 7.7mm machinegun british turret flexible gunner bristol fighter dh4', "The gunner's weapon of the Bristol Fighter and nearly every other Allied two-seater. The pan on top holds 97 rounds, and it also draws from ammunition boxes."+SWING),
 Gun('ww1_parabellum_turret', 'Parabellum MG 14 Flexible Mount', 'Parabellum Flexible', 1.220, 0, None, 0, 0, 27, 0, 700, .30, 1500, 3500,
  '303BritishAmmo', GERMAN, .27, 102, 'parabellum', 120, 'parabellum mg14 7.92mm machinegun german turret flexible gunner gotha zeppelin rumpler', "The gun of German observers, Gotha crews and Zeppelin lookouts: a Maxim turned upside down inside and put on a diet. The drum on its side holds a belt of 100 rounds, and it also draws from ammunition boxes."+SWING),
]
ROUNDS3 = dict(ww1_lewis_turret=97, ww1_parabellum_turret=100)

def muzzle_vickers(m, x1):
    m.barrel('t_steel', [(0, .0260), (.006, .0300), (.044, .0300)], .0112, 10); m.cap('dark', .044, .0300, 10, front=False, k=.44); m.tube('t_dark', [(.044, .0130), (x1, .0130)], 8)      # muzzle cup
def body_vickers(m):
    u = .029; m.cap('cast', .056, .0500, 14, u); m.tube('t_cast', [(.056, .0500), (.062, .0525), (.100, .0525)], 14, up=u); m.tube('louvres', [(.100, .0515), (.584, .0515)], 14, up=u)      # the bore lies low in the jacket
    m.cap('cast', .584, .0515, 14, u, front=False)
    m.slab('black', [(.584, -.030), (.700, -.030), (.700, -.040), (1.006, -.040), (1.006, .066), (.584, .066)], .036, end='castplate')
    m.blk('cast', .640, .750, .010, .050, .058); m.hole(.656, .738, .020, .044); m.rail('iron', .660, .735, -.012, .006)                                    # feed block, belt goes straight through
    m.rail('iron', .592, 1.002, -.040, -.030); m.rivets(span(.602, .995, 14), -.0345, .0028); m.rivets(span(.602, .995, 7), .060, .0028); m.rail('iron', .592, .628, -.026, .060); m.rivets((.610,), .045, .004); m.rivets((.610,), -.010, .004)
    m.rail('iron', .815, .925, -.024, .010); m.rivets((.846, .925, .985), 0, .011, 'steel'); m.rivets((.985,), -.028, .006)                                 # crank and its plate
    m.slab('steel', [(.835, .006), (.850, .020), (.930, .012), (.990, .008), (.990, -.006), (.925, -.012), (.840, -.012)], .005, .043, own=True, skip='l')
    m.plate('iron', .760, .775, .030); m.plate('iron', .990, 1.002, .030); m.toprivets(span(.600, .990, 8), .029); m.bar('steel', .880, 0, .070, .006, .034, 5)
    m.end('t_dark', 1.006, 1.080, .0150, 8)
def muzzle_lmg(m, x1):
    m.barrel('t_steel', [(0, .0210), (.072, .0115)], .0090, 10); m.tube('t_dark', [(.072, .0115), (.076, .0210), (.090, .0250), (.135, .0250)], 10); m.cap('dark', .135, .0250, 10, front=False, k=.44); m.tube('t_dark', [(.135, .0120), (x1, .0120)], 8)      # booster with its funnel
def body_lmg(m):
    u = .031; m.cap('cast', .143, .0445, 14, u); m.tube('slots08', [(.143, .0450), (.716, .0450)], 14, up=u); m.cap('cast', .716, .0450, 14, u, front=False)
    m.slab('black', [(.716, -.017), (.850, -.017), (.850, .073), (.716, .073)], .034, end='plate'); m.blk('cast', .745, .840, .016, .058, .060); m.hole(.758, .828, .026, .050); m.rail('iron', .720, .742, -.012, .068)      # front part with the feed block
    m.slab('black', [(.845, -.082), (1.120, -.082), (1.120, .053), (1.010, .055), (.990, .069), (.845, .069)], .036, end='plate')                         # receiver
    m.rail('iron', .850, .866, -.080, .066); m.rail('iron', .870, 1.116, -.082, -.074); m.rivets((.915, .940), -.034, .005); m.rivets((.915, .940), -.052, .005); m.rivets((1.112,), .010, .010, 'steel'); m.rivets((1.105,), -.070, .006); m.rail('iron', .900, .955, -.060, -.026)
    m.rivets((1.062, 1.018), .010, .014, 'steel'); m.toprivets(span(.860, 1.105, 6), .029); m.plate('iron', .990, 1.004, .030); m.plate('iron', .725, .738, .028)
    m.slab('steel', [(1.120, .002), (1.120, .018), (1.050, .024), (.975, .024), (.975, .000), (1.050, -.004)], .005, .043, own=True, skip='l'); m.bar('iron', 1.140, .046, .046, .013, .013)      # crank and its knob
    m.slab('iron', [(1.010, .018), (.990, .040), (.850, .108), (.838, .098), (.965, .026), (.985, .010)], .005, .054, own=True)                             # long cocking lever
    m.slab('iron', [(.700, .000), (.738, .000), (.732, -.064), (.712, -.064)], .012, own=True, skip='t'); m.bar('steel', .722, 0, -.060, .010, .024, 6)
def muzzle_lewis(m, x1):
    m.barrel('t_steel', [(0, .0120), (.042, .0120), (.043, .0098), (x1, .0105)], .0050, 8)
def body_lewis(m):
    g = -.030; m.cap('steel', .100, .0110, 8, g, k=.44); m.tube('t_dark', [(.100, .0110), (.168, .0120), (.170, .0100), (.612, .0105)], 8, up=g); m.blk('iron', .090, .110, -.046, .012, .012, own=True)      # gas cylinder under the barrel, band
    m.slab('black', [(.606, -.056), (.975, -.056), (.975, .004), (.920, .013), (.606, .013)], .025, end='plate'); m.blk('iron', .592, .608, -.066, .018, .028, own=True)
    m.rail('iron', .640, .955, -.050, -.040); m.hole(.650, .860, -.034, -.028); m.rail('cast', .680, .780, -.018, .008); m.hole(.700, .765, -.010, .000); m.rivets((.722,), -.006, .008, 'steel'); m.rivets(span(.630, .960, 6), -.045, .003); m.rail('iron', .880, .965, -.022, -.004)
    m.bar('cast', .720, 0, -.076, .034, .014, 10)                                            # housing of the clock spring
    pan(m, .700, .016, .046, .113)
    m.slab('wood', [(.850, -.054), (.900, -.054), (.918, -.168), (.866, -.176)], .015, own=True, skip='t', w2=.013); m.blk('iron', .796, .852, -.086, -.081, .005); m.blk('iron', .793, .798, -.086, -.056, .005, skip='t'); m.blk('steel', .822, .827, -.078, -.056, .003, skip='t')      # pistol grip, trigger and guard
    for y in (.030, -.076): m.slab('iron', [(.970, -.012 if y > 0 else -.046), (1.040, y), (1.040, y+.012), (.970, .002 if y > 0 else -.032)], .006, own=True, skip='fk')      # frame of the spade grip
    m.blk('wood', 1.034, 1.060, -.092, .046, .014, own=True)
def pan(m, x, y0, h, r, n=18):
    """The ammunition pan, lying flat on the gun: ribbed rim, dished top."""
    if not isinstance(m, Mesh): return
    c = [(math.cos(2*math.pi*j/n), math.sin(2*math.pi*j/n)) for j in range(n+1)]; q = lambda r, j, y: m.p(x+r*c[j][0], r*c[j][1], y)
    for j in range(n): m.face([q(r, j, y0), q(r, j+1, y0), q(r, j+1, y0+h), q(r, j, y0+h)], [m.at('panrim', *k) for k in ((1, j/n), (1, (j+1)/n), (0, (j+1)/n), (0, j/n))], V((c[j][1]+c[j+1][1], 0, -c[j][0]-c[j+1][0])))
    for y, up, name in ((y0+h, 1, 'pantop'), (y0, -1, 'dark')): m.face([q(r, j, y) for j in range(n)], [m.at(name, .5+.49*c[j][0], .5+.49*c[j][1]) for j in range(n)], V((0, up, 0)))
def muzzle_parabellum(m, x1):
    m.barrel('t_steel', [(0, .0085), (x1, .0095)], .0045, 8)
def body_parabellum(m):
    u = .016; m.cap('cast', .062, .0360, 12, u); m.tube('slots14', [(.062, .0360), (.680, .0360)], 12, up=u)
    m.slab('black', [(.678, -.028), (.780, -.028), (.780, -.022), (1.055, -.022), (1.055, .040), (1.020, .064), (.678, .068)], .030, end='castplate')
    m.hole(.712, .782, .020, .046); m.rail('iron', .702, .792, .048, .056); m.rail('iron', .702, .792, .010, .016); m.rail('iron', .682, 1.050, -.028, -.016); m.rivets(span(.692, 1.045, 9), -.021, .0028); m.rail('iron', .682, .696, -.012, .066); m.rail('iron', .810, 1.010, .052, .060); m.rivets((.835, .855), .034, .003)
    m.rail('cast', .900, 1.040, -.010, .030); m.rivets((.985,), .010, .013, 'steel'); m.rivets((.925,), .006, .008, 'steel'); m.toprivets(span(.700, 1.030, 7), .023); m.plate('iron', .800, .815, .026)
    m.bar('steel', .925, .036, .006, .008, .010, 6, 'r')
    m.slab('wood', [(1.052, -.014), (1.100, -.010), (1.220, -.046), (1.220, .044), (1.110, .030), (1.052, .034)], .016, own=True)                            # stock
    m.slab('black', [(1.020, -.020), (1.058, -.020), (1.084, -.098), (1.050, -.108), (1.030, -.062)], .014, own=True, skip='t'); m.blk('iron', .962, 1.022, -.058, -.053, .005); m.blk('iron', .958, .963, -.058, -.020, .005, skip='t'); m.blk('steel', .992, .997, -.050, -.020, .003, skip='t')
BODY3 = dict(ww1_vickers=body_vickers, ww1_lmg0815=body_lmg, ww1_lewis=body_lewis, ww1_parabellum=body_parabellum)

# fixed guns. front = where the barrel ends inside the jacket; feet = (x, height they reach); wide = their half width; box = the receiver's collider (x0, x1, half width, y0, y1); jacket = (x0, x1, up, radius)
Look3 = namedtuple('Look3', 'muzzle front feet wide r_port eject box jacket')
LOOK3 = dict(ww1_vickers=Look3(muzzle_vickers, .060, ((.625, -.028), (.900, -.038)), .026, .0130, (.72, -.05), (.584, 1.070, .040, -.045, .070), (.050, .600, .029, .052)),
             ww1_lmg0815=Look3(muzzle_lmg, .150, ((.880, -.080), (1.070, -.080)), .028, .0120, (.80, -.03), (.716, 1.130, .045, -.082, .072), (.140, .720, .031, .045)))
def base(name):
    root, mat = begin(name); mat.name = 'kerbach_guns3'
    for i in mat.mumatprop.texture.properties: i.tex = i.tex.replace('kerbach_guns', 'kerbach_guns3')
    return root, mat
def fixed3(g, out):
    k = LOOK3[g.id]; L = g.length; root, mat = base(g.id); b, c = S3(L, g.id), S3(L); k.muzzle(b, k.front); BODY3[g.id](b)
    for x, top in k.feet: feet(b, (x,), k.wide, top, g.foot)
    k.muzzle(c, g.plate); c.nose(g.port[0], k.r_port); c.skin(g.port); O = b.make('Bare', mat, root, GUN), c.make('Cowl', mat, root, GUN); assert max(len(o.data.polygons) for o in O) <= 420
    T = lambda pts: [GUN@q for q in pts]; tube = lambda x0, x1, r, up=0, n=8: T([V((r*math.cos(2*math.pi*j/n), up+r*math.sin(2*math.pi*j/n), L/2-x)) for x in (x0, x1) for j in range(n)])
    x0, x1, up, r = k.jacket; hull(O[0], 'BareHull1', tube(0, x1, r, up), L); x0, x1, w, y0, y1 = k.box; hull(O[0], 'BareHull2', T([V((i*w, y, L/2-x)) for i in (1, -1) for y in (y0, y1) for x in (x0, x1)]), L)
    hull(O[1], 'CowlHull1', tube(max(0, g.plate-.045), g.plate, g.port[0][1]), L); hull(O[1], 'CowlHull2', T([V((i*w_, y, L/2-x)) for x, w_, t, d in g.port for i in (1, -1) for y in (t, -d)]), L)
    points(root, 0, L=L, eject=k.eject); export(root, f'{out}/{g.id}.mu')

# flexible mounts: H = height of the pitch axis, P = where the gun is held, R = foot size, w = half width between the arms, low = underside of the gun there, cradle = its ends, sights = (bead x, height it stands on, ring x, height it stands on), eye = height of the line of sight
Mount3 = namedtuple('Mount3', 'gun muzzle front H P R w low cradle sights eye boxes eject')
MOUNT3 = dict(ww1_lewis_turret=Mount3('ww1_lewis', muzzle_lewis, .612, .42, .545, .150, .046, -.042, (.505, .600), (.030, .010, .940, .010), .092, ((0, .60, .020, -.045, .015), (.59, .82, .110, -.060, .062), (.82, 1.06, .026, -.17, .046)), (.72, -.110)),
              ww1_parabellum_turret=Mount3('ww1_parabellum', muzzle_parabellum, .066, .42, .630, .150, .058, -.022, (.590, .720), (.075, .050, 1.010, .062), .110, ((0, .68, .036, -.020, .052), (.68, 1.22, .032, -.045, .068), (.735, .835, .175, -.150, .050)), (.88, -.040)))
def flexible3(g, out):
    k = MOUNT3[g.id]; H, P, R, w = k.H, k.P, k.R, k.w; root, mat = base(g.id); stand = empty('turretBase', (0, 0, 0), 0, root); stand.rotation_euler = (0, 0, math.pi)
    yaw = empty('yawTransform', (0, 0, 0), 0, stand); pitch = empty('pitchTransform', (0, 0, H), 0, yaw)
    f = S3(0); upright(f, 't_cast', [(.150, .044), (.075, .050), (.045, .068), (0, R*.56)])                                 # flared post, closed underneath in dark metal
    rim = sorted({(round(q.x, 5), round(q.z, 5)) for q in f.v if abs(q.y) < 1e-5}, key=lambda q: math.atan2(q[1], q[0])); f.face([V((x, 0, z)) for x, z in rim], [f.at('black', .5+.4*x/R/.56, .5+.4*z/R/.56) for x, z in rim], V((0, -1, 0)))
    y = S3(0); upright(y, 't_steel', [(.202, .040), (.148, .046)]); y.blk('steel', -.034, .034, .200, .222, w+.012)
    for q in (1, -1): y.slab('steel', [(-.028, .222), (.028, .222), (.017, H+.018), (-.017, H+.018)], .006, q*w, skip='b'); y.bar('iron', 0, q*(w+.012), H, .014, .007, 6, 'r' if q > 0 else 'l')
    L = 2*P; m = S3(L, k.gun); k.muzzle(m, k.front); BODY3[k.gun](m); m.gun = None; F = k.low; a, b = k.cradle                # from here on everything is plain
    m.blk('steel', a, b, F-.012, F, w-.014, skip='t')
    for q in (1, -1): m.slab('steel', [(P-.036, F-.012), (P+.036, F-.012), (P+.018, .018), (P-.018, .018)], .004, q*(w-.012), skip='b')
    x0, h0, x1, h1 = k.sights; e = k.eye; m.blk('iron', x0, x0+.005, h0, e, .0025, skip='b'); m.blk('iron', x1-.003, x1+.003, h1, e-.034, .003, skip='b')
    for r0, r1 in ((.031, .036), (.010, .014)):          # ring sight, flat and seen from both sides
        for j in range(8):
            c = [(r, math.radians(45*i+22.5)) for r, i in ((r0, j), (r1, j), (r1, j+1), (r0, j+1))]
            for z in (1, -1): m.face([m.p(x1-z*.001, r*math.cos(t), e+r*math.sin(t)) for r, t in c], [m.at('iron', *q) for q in ((.2, .2), (.8, .2), (.8, .8), (.2, .8))], V((0, 0, z)))
    for dx, dy in ((.034, .0012), (.0012, .034)):
        for z in (1, -1): m.face([m.p(x1-z*.0005, a_, e+b_) for a_, b_ in ((-dx, -dy), (dx, -dy), (dx, dy), (-dx, dy))], [m.at('iron', *q) for q in ((.2, .2), (.8, .2), (.8, .8), (.2, .8))], V((0, 0, z)))
    if k.gun == 'ww1_parabellum': belt_drum(m)
    O = [q.make(n, mat, par, AIM) for q, n, par in ((f, 'Core', stand), (y, 'Bare', yaw), (m, 'Cowl', pitch))]; assert sum(len(o.data.polygons) for o in O) <= 700
    hull(O[0], 'CoreHull1', [AIM@V((r*math.cos(math.pi/6*j), q, r*math.sin(math.pi/6*j))) for q, r in ((0, R*.56), (.045, .068), (.150, .042)) for j in range(12)], 0)
    box = lambda l, x0, x1, a0, a1, y0, y1: [AIM@V((r, q, l/2-x)) for r in (a0, a1) for q in (y0, y1) for x in (x0, x1)]
    hull(O[1], 'BareHull1', box(0, -.034, .034, -w-.010, w+.010, .15, H+.02), 0)
    for i, (x0, x1, a, y0, y1) in enumerate(k.boxes): hull(O[2], f'CowlHull{i+1}', box(L, x0, x1, .032 if a > .15 else -a, a, y0, y1), L)      # the drum hangs on one side only
    points(pitch, 0, turn=0, L=L, eject=k.eject); export(root, f'{out}/{g.id}.mu')
def belt_drum(m):
    """The Parabellum's drum: 100 rounds rolled up in their belt, hung on the right side."""
    s, u, r, x0, x1 = .108, -.055, .085, .745, .825; m.cap('drum', x0, r, 14, u, s); m.tube('t_cast', [(x0, r), (x1, r)], 14, up=u, side=s); m.cap('drum', x1, r, 14, u, s, front=False)
    m.blk('iron', .770, .800, -.024, -.010, .010, .036); pts = [(.096, .028), (.070, .044), (.030, .034)]                     # bracket, belt from the drum into the feed opening
    for i, ((q0, h0), (q1, h1)) in enumerate(zip(pts, pts[1:])):
        for z in (0, 1): m.face([m.p(x, q, h-.008*z) for x, q, h in ((.712, q0, h0), (.782, q0, h0), (.782, q1, h1), (.712, q1, h1))], [m.at('belt', *k) for k in ((0, i/2), (1, i/2), (1, (i+1)/2), (0, (i+1)/2))], V((0, 1-2*z, 0)))

def config3(g, here):
    """ww2_guns.config with this era's tags, ammunition and rounds."""
    t = config(g, here); one = lambda k, v: re.sub(rf'(?m)^(\t{k} = ).*$', lambda m: m[1]+v, t, count=1)
    port = ' Mount it bare in front of the pilot, or switch to the gun port and bury it so that only the muzzle shows.' if g.port else ''
    t = one('description', g.text+port+' Needs a supply of .303 / 7.92 mm ammunition.'); t = one('tags', g.tags+(' gun fixed weapon' if g.port else ' gun weapon')+' ww1 wwi kerbach')
    if not g.port:
        for k in ('amount', 'maxAmount'): t, c = re.subn(rf'(?m)^(\s*{k} = ).*$', rf'\g<1>{ROUNDS3[g.id]}', t); assert c == 1
    return t

if __name__ == '__main__':                              # the .mu add-on can only be started once per run
    import subprocess
    if len(sys.argv) > 2: g = next(g for g in GUNS3 if g.id == sys.argv[2]); print('==', g.id); (fixed3 if g.port else flexible3)(g, sys.argv[1]); open(f'{sys.argv[1]}/{g.id}.cfg', 'w').write(tagged((snap if g.id.endswith('_turret') else str)(config3(g, os.path.dirname(os.path.abspath(__file__))))))
    else: [subprocess.run([sys.executable, __file__, sys.argv[1], g.id], check=True) for g in GUNS3]
