"""Aircraft cannons of 45 mm and up. Same builder and style as ww2_guns.py, but on a picture of their own, kerbach_guns2.png (big_sheet.py), because the guns' picture is full.
Usage: python big_guns.py OUTDIR [id]   writes <id>.mu and <id>.cfg. Budget: 400 triangles for each look.
New gun = one GUNS2 line, its MUZZLE outline, a body function and its VIEW; then paint the picture again. Ids start with big_, so the recolor files can tell the two pictures apart.
Never move plate, foot, attach or length of a finished gun: saved craft depend on them. Coordinates as in ww2_guns.py: metres behind the muzzle, sideways, up from the bore."""
from ww2_guns import *
import gun_bands
SIZE_2, SCALE = 2048, .45                               # receivers are painted at 450 px per metre
VIEW2 = dict(big_t13e1=(2.30, 2.82, -.145, .155, .140), big_molins=(1.35, 3.74, -.175, .625, .135), big_bk75=(1.96, 3.46, -.205, .245, .155), big_ns45=(1.99, 3.01, -.090, .225, .090), big_ho401=(.97, 2.11, -.095, .175, .090), big_ansaldo=(1.40, 3.46, -.225, .205, .185))
VIEW.update(VIEW2)                                      # slab() and the painter look guns up there
COPIED = ('skin', 'disc', 'jacket50', 't_steel', 't_dark', 't_cast', 't_iron', 'belt', 'cage', 'spring', 'drum')+gun_bands.MATS+('olive',)      # painted once, for the guns' picture, and copied over
RECT2, x_, y_, row_ = {}, 8, 8, 0
for n_, w_, h_ in [(n, *RECT[n][2:]) for n in COPIED]+[(g+'_'+k, round((v[1]-v[0])*1000*SCALE), round((v[3]-v[2] if k == 'side' else 2*v[4])*1000*SCALE)) for g, v in VIEW2.items() for k in ('side', 'top')]:
    if x_+w_+8 > SIZE_2: x_, y_, row_ = 8, y_+row_+12, 0
    assert y_+h_+8 <= SIZE_2, 'the picture is full'
    RECT2[n_] = (x_, y_, w_, h_); x_ += w_+12; row_ = max(row_, h_)
class S2(S):
    """S on the big guns' picture."""
    rects = RECT2
    @staticmethod
    def at(name, u, v): x, y, w, h = RECT2[name]; return (x+u*w)/SIZE_2, 1-(y+v*h)/SIZE_2

SMALL, LARGE = '57mmWW2Ammo', '75mmWW2Ammo'
AMMO2 = {SMALL: '40 to 57 mm', LARGE: '75 to 102 mm'}
# rounds = what the gun carries itself; fields as in ww2_guns.Gun
ROUNDS = dict(big_t13e1=21, big_molins=23, big_bk75=12, big_ns45=29, big_ho401=17, big_ansaldo=50)
GUNS2 = [
 Gun('big_t13e1', 'T13E1 75 mm Cannon', 'T13E1 75 mm', 3.05, .70, [(.70, .078, .078, .078), (1.10, .078, .078, .078), (1.35, .150, .150, .150), (2.95, .185, .190, .200), (3.10, .110, .120, .120)], -.215, 1.75, 186, 18, 15, .10, 2500, 5000,
  LARGE, '75x350RAPBullet; 75x350RHEBullet', 1.6, 200, 'big75', 900, 't13e1 m5 75mm cannon american b25 mitchell', "The tank gun in the nose of the B-25H Mitchell. One shell stops a ship's boiler or a tank, but it was loaded by hand, so make every shot count."),
 Gun('big_molins', 'Molins 57 mm Cannon', 'Molins 57 mm', 3.75, .90, [(.90, .078, .078, .078), (1.25, .085, .085, .110), (1.60, .125, .140, .210), (2.40, .170, .440, .210), (3.50, .180, .670, .210), (3.80, .100, .420, .120)], -.225, 1.95, 487, 30, 55, .08, 2800, 5500,
  SMALL, '57x441RAPBullet; 57x441RHEBullet', 1.5, 200, 'big57', 1400, 'molins 6pdr six pounder class m 57mm cannon british mosquito tsetse', "The six-pounder anti-tank gun that made the Mosquito into the Tsetse. The rack on top loads it by itself, about once a second."),
 Gun('big_bk75', 'Bordkanone BK 7,5', 'BK 7,5', 4.50, .95, [(.95, .088, .088, .088), (1.50, .095, .095, .095), (1.90, .190, .220, .235), (3.20, .220, .300, .260), (3.60, .290, .450, .240), (4.40, .290, .450, .240), (4.58, .160, .300, .120)], -.255, 2.55, 1000, 40, 30, .08, 3000, 6000,
  LARGE, '75x714RAPBullet; 75x714RHEBullet', 1.8, 200, 'big75', 1550, 'bordkanone bk75 rheinmetall 75mm cannon german hs129', "The anti-tank gun under the Hs 129 B-3. It goes through any tank of the war, and it nearly stops the aircraft that fires it."),
 Gun('big_ns45', 'NS-45 Cannon', 'NS-45', 3.30, .80, [(.80, .058, .058, .058), (1.70, .068, .068, .068), (2.10, .100, .130, .115), (2.35, .115, .260, .115), (2.75, .115, .250, .115), (3.22, .085, .100, .095), (3.36, .050, .060, .060)], -.125, 2.25, 153, 12, 250, .16, 2000, 4000,
  SMALL, '45x186APBullet; 45x186HEBullet', 1.0, 400, 'big57', 700, 'nudelman suranov ns45 45mm cannon soviet russian yak9k', "The cannon that fires through the propeller hub of the Yak-9K. A big shell at a high rate of fire, with a muzzle brake to keep the fighter in one piece."),
 Gun('big_ho401', 'Ho-401 57 mm Cannon', 'Ho-401', 2.15, .30, [(.30, .072, .072, .072), (.90, .080, .130, .080), (1.10, .140, .200, .300), (1.30, .205, .210, .490), (1.86, .205, .200, .490), (2.05, .140, .150, .230), (2.20, .090, .090, .110)], -.505, 1.43, 150, 14, 80, .18, 1300, 3000,
  SMALL, '57x121RHEATBullet; 57x121RHEBullet', .9, 200, 'big57', 650, 'ho401 57mm cannon japanese army ki102 randy', "The light 57 mm cannon of the Ki-102. It weighs less than some guns half its size, because its short shells leave slowly. Get close and aim high."),
 Gun('big_ansaldo', 'Ansaldo 102 mm Cannon', 'Ansaldo 102 mm', 3.95, .95, [(.95, .118, .118, .118), (1.30, .130, .150, .160), (1.60, .170, .280, .265), (2.80, .240, .300, .265), (3.88, .240, .270, .255), (4.02, .150, .170, .160)], -.275, 2.35, 1500, 60, 15, .10, 3000, 6000,
  LARGE, '102x649RAPBullet; 102x649RHEBullet', 2.4, 200, 'big75', 1850, 'ansaldo 102mm cannon italian piaggio p108a naval gun', "The naval gun in the nose of the Piaggio P.108A, the biggest gun any aircraft of the war carried. It is made for ships."),
]
# RECOIL = shell kg, m/s, muzzle brake: adds the aircraft's reinforcement to the kg above, by the gun designer's rule (GunDesign.Frame; User, 2026-12-30). A gun lighter than the designer's own
# of that caliber recoils as if it had that weight (last figure): the T13E1 slid far back in its mount, by its 186 kg alone it would need 2,800 kg of structure.
RECOIL = dict(big_t13e1=(6.79, 619, 0, 1000), big_molins=(3.2, 831, 0, 0), big_bk75=(6.8, 790, 1, 0), big_ns45=(1.065, 850, 1, 0), big_ho401=(1.5, 495, 0, 0), big_ansaldo=(13.75, 700, 0, 0))
def frame(g):
    """Kilograms of structure this gun's recoil needs."""
    shell, speed, brake, least = RECOIL[g.id]; return .06*max(0, (shell*speed)**2/(2*max(g.kg, least))*(.45 if brake else 1)-150)
GUNS2 = [g._replace(kg=round(g.kg+frame(g))) for g in GUNS2]
MUZZLE = dict(      # outline of the barrel back to where the body begins, (x, radius); bore
 big_t13e1=([(0, .052), (.060, .052), (.065, .047), (1.20, .060)], .0375), big_molins=([(0, .052), (.12, .052), (.125, .041), (1.50, .056)], .0285), big_bk75=([(0, .078), (.040, .078), (.045, .066), (.380, .066), (.385, .076), (.430, .076), (.435, .050), (1.60, .062)], .0375),
 big_ns45=([(0, .046), (.045, .046), (.050, .039), (.200, .039), (.205, .048), (.240, .048), (.245, .0285), (1.45, .035)], .0225), big_ho401=([(0, .054), (.060, .054), (.065, .044), (.96, .048)], .0285), big_ansaldo=([(0, .086), (.10, .086), (.11, .073), (1.10, .086), (1.11, .096), (2.00, .106)], .051))
def muzzle(id, m, x1):
    pts, bore = MUZZLE[id]; pts = cut(pts, x1)
    if id == 'big_bk75' and x1 > .5: m.barrel('t_dark', pts[:3], bore, 10); m.tube('jacket50', pts[2:4], 10); m.tube('t_dark', pts[3:], 10)      # slotted muzzle brake
    else: m.barrel('t_dark', pts, bore, 8 if bore < .025 else 10)

def body_t13e1(m):
    m.tube('t_cast', [(1.20, .060), (1.205, .096), (1.28, .102), (2.20, .102), (2.31, .112)], 10)                           # the recoil cylinder goes all the way round the barrel
    for x in (1.55, 2.02): m.tube('t_steel', [(x, .100), (x+.004, .111), (x+.056, .111), (x+.060, .100)], 10)
    m.bar('iron', 1.90, 0, 0, .030, .150, 5)                                                                               # trunnions
    m.slab('black', [(2.30, -.140), (2.78, -.140), (2.78, .125), (2.75, .150), (2.30, .150)], .135, end='castplate')
    m.rail('iron', 2.32, 2.76, -.132, -.100); m.rail('iron', 2.32, 2.76, .108, .134); m.rivets(span(2.35, 2.73, 6), -.116, .010); m.rivets(span(2.35, 2.73, 6), .121, .010); m.hole(2.56, 2.72, -.070, .078); m.rail('steel', 2.59, 2.70, -.050, .056); m.rail('iron', 2.34, 2.50, -.030, .030)
    m.plate('iron', 2.38, 2.52, .080); m.toprivets(span(2.35, 2.74, 6), .110, .008); m.blk('steel', 2.775, 2.812, -.085, .095, .085, end='steel', skip='f', own=True)
    m.slab('iron', [(2.80, -.130), (3.05, -.130), (3.05, -.112), (2.80, -.112)], .075, own=True); m.blk('iron', 2.58, 2.63, .060, .240, .012, -.152, own=True); m.bar('black', 2.605, -.185, .235, .016, .045)      # loading tray, breech lever
def body_molins(m):
    m.tube('t_dark', [(1.50, .056), (1.505, .072), (2.36, .078)], 12); m.cap('steel', 1.10, .032, 8, -.105, k=.44); m.tube('t_steel', [(1.10, .032), (1.36, .032)], 8, up=-.105)      # recoil cylinder under the barrel
    m.slab('black', [(1.355, -.165), (2.42, -.165), (2.42, -.060), (1.355, -.060)], .085, end='plate'); m.rail('iron', 1.37, 2.40, -.155, -.135); m.rivets(span(1.42, 2.36, 10), -.100, .010)      # cradle
    m.slab('black', [(2.36, -.130), (2.86, -.130), (2.86, .130), (2.36, .130)], .120, end='castplate'); m.hole(2.60, 2.80, -.060, .070); m.rail('steel', 2.64, 2.77, -.045, .055); m.rivets(span(2.40, 2.56, 3), .095, .011); m.rivets(span(2.40, 2.82, 5), -.105, .011)
    m.slab('cast', [(2.42, .130), (3.50, .130), (3.735, .300), (3.735, .560), (3.30, .620), (2.76, .400), (2.42, .310)], .130)      # the loader: rounds slide down the rack
    for i in range(5): m.hole(2.93+.03*i, 3.66, .205+.070*i, .262+.070*i); m.rail('brass', 3.18+.03*i, 3.64, .212+.070*i, .255+.070*i); m.rail('copper' if hasattr(m, 'S') else 'brass', 2.95+.03*i, 3.17+.03*i, .220+.070*i, .247+.070*i)
    m.rail('iron', 2.45, 2.80, .150, .180); m.rail('iron', 2.45, 2.72, .250, .285); m.rivets(span(2.48, 2.76, 4), .165, .010); m.rivets((2.50, 2.66), .215, .014); m.toprivets(span(2.50, 3.68, 10), .110, .008)
    m.blk('iron', 3.10, 3.16, .10, .60, .012, .142, own=True); m.blk('iron', 3.10, 3.16, .10, .60, .012, -.142, own=True); m.blk('iron', 2.855, 3.40, -.120, -.090, .075, own=True)
def body_bk75(m):
    m.tube('t_cast', [(1.60, .062), (1.605, .086), (1.98, .092)], 10)
    m.slab('black', [(1.97, -.200), (3.22, -.200), (3.22, -.020), (1.97, -.020)], .150, end='castplate'); m.rail('iron', 1.99, 3.20, -.190, -.160); m.rail('iron', 1.99, 3.20, -.055, -.030); m.rivets(span(2.03, 3.16, 12), -.175, .010); m.rivets(span(2.03, 3.16, 12), -.042, .008)
    m.slab('cast', [(2.05, -.020), (3.22, -.020), (3.22, .160), (2.95, .240), (2.22, .240), (2.05, .100)], .115)               # frame that carries the rammer
    for x in (2.14, 2.42, 2.70, 2.96): m.hole(x, x+.20, .015, .150)
    m.rail('steel', 2.10, 3.18, .070, .095); m.rail('iron', 2.24, 2.94, .180, .225); m.rivets(span(2.28, 2.90, 7), .202, .009); m.toprivets(span(2.28, 2.90, 6), .090, .009); m.plate('iron', 2.50, 2.66, .070)
    m.slab('black', [(3.21, -.130), (3.455, -.130), (3.455, .150), (3.21, .150)], .135, end='castplate'); m.rivets((3.26, 3.40), .110, .012); m.rivets((3.26, 3.40), -.095, .012); m.rail('steel', 3.28, 3.40, -.050, .060)
    m.cap('drum', 3.56, .255, 12, .165); m.tube('cage', [(3.56, .255), (4.40, .255)], 12, up=.165); m.cap('drum', 4.40, .255, 12, .165, front=False)      # twelve rounds in a drum
    m.blk('iron', 3.45, 4.50, -.140, -.095, .060, own=True); m.bar('steel', 4.44, 0, .165, .040, .040, 8)
def body_ns45(m):
    m.tube('t_steel', [(1.45, .035), (1.452, .044), (1.74, .046)], 8); m.tube('spring', [(1.74, .050), (1.94, .050)], 8); m.tube('t_dark', [(1.94, .050), (1.942, .058), (2.02, .060)], 8)
    m.slab('black', [(1.995, -.084), (2.95, -.084), (3.005, -.055), (3.005, .055), (2.97, .066), (1.995, .066)], .060, end='plate'); m.rail('iron', 2.01, 2.94, -.078, -.060); m.rail('iron', 2.70, 2.97, .040, .056); m.rivets(span(2.05, 2.90, 9), -.069, .008); m.hole(2.72, 2.90, -.030, .014); m.rail('steel', 2.02, 2.24, -.012, .012); m.rivets((2.05, 2.20), .045, .009)
    m.slab('cast', [(2.28, .064), (2.68, .064), (2.68, .195), (2.62, .220), (2.34, .220), (2.28, .180)], .085); m.hole(2.32, 2.64, .100, .160); m.rail('brass', 2.42, 2.62, .108, .152); m.rail('iron', 2.29, 2.67, .072, .088); m.rivets(span(2.31, 2.65, 5), .185, .009); m.toprivets(span(2.35, 2.61, 4), .060, .008); m.plate('iron', 2.44, 2.52, .070)
    m.blk('iron', 2.45, 2.52, .220, .245, .030, own=True); m.cap('steel', 2.10, .022, 6, -.094, k=.44); m.tube('t_steel', [(2.10, .022), (2.66, .022)], 6, up=-.094)
    m.tube('t_cast', [(3.00, .056), (3.05, .064), (3.28, .064)], 8); m.end('t_steel', 3.28, 3.30, .050, 8)
def body_ho401(m):
    m.cap('steel', .300, .021, 8, .088, k=.44); m.tube('t_steel', [(.300, .021), (.98, .021)], 8, up=.088); m.blk('iron', .40, .45, -.056, .114, .052, own=True); m.tube('t_dark', [(.96, .048), (.962, .056), (1.00, .058)], 10)      # recoil cylinder above the barrel, clamp
    m.slab('black', [(.975, -.088), (2.10, -.088), (2.10, .030), (1.90, .100), (1.72, .120), (.975, .120)], .084, end='plate'); m.rail('iron', .99, 2.08, -.080, -.058); m.rail('iron', .99, 1.70, .090, .110); m.rivets(span(1.03, 2.05, 11), -.069, .009); m.rivets(span(1.03, 1.68, 7), .100, .008)
    m.hole(1.52, 1.82, .000, .050); m.rail('steel', 1.10, 1.24, -.030, .060); m.rivets((1.40,), .030, .024); m.rail('iron', 1.88, 2.06, -.030, .010); m.toprivets(span(1.05, 1.65, 6), .068, .008)
    m.slab('cast', [(1.10, .118), (1.56, .118), (1.52, .170), (1.16, .170)], .050); m.rivets(span(1.18, 1.48, 4), .145, .010); m.plate('iron', 1.28, 1.36, .040)
    m.cap('drum', 1.24, .190, 14, -.285); m.tube('cage', [(1.24, .190), (1.64, .190)], 14, up=-.285); m.cap('drum', 1.64, .190, 14, -.285, front=False); m.blk('iron', 2.095, 2.15, -.060, -.010, .040, own=True)      # drum with the belt of 17 rounds
def body_ansaldo(m):
    m.tube('t_cast', [(2.00, .106), (2.005, .126), (2.87, .138)], 14)
    m.slab('black', [(1.41, -.215), (2.88, -.215), (2.88, -.100), (1.41, -.100)], .110, end='plate'); m.rail('iron', 1.43, 2.86, -.205, -.180); m.rivets(span(1.48, 2.82, 13), -.145, .012)      # cradle
    for q in (1, -1): m.cap('steel', 1.45, .050, 8, .180, q*.062, k=.44); m.tube('t_steel', [(1.45, .050), (2.88, .050)], 8, up=.180, side=q*.062)      # twin recuperators
    for x in (1.62, 2.52): m.blk('iron', x, x+.07, -.10, .200, .118, own=True)
    m.slab('black', [(2.86, -.200), (3.45, -.200), (3.45, .170), (3.41, .200), (2.86, .200)], .180, end='castplate'); m.rail('iron', 2.88, 3.43, -.190, -.150); m.rail('iron', 2.88, 3.40, .150, .185); m.rivets(span(2.93, 3.38, 6), -.170, .013); m.rivets(span(2.93, 3.38, 6), .168, .012); m.hole(3.14, 3.38, -.095, .105); m.rail('steel', 3.18, 3.35, -.070, .080); m.rivets((2.95, 3.05), 0, .018)
    m.toprivets(span(2.92, 3.38, 6), .150, .011); m.plate('iron', 3.00, 3.24, .110); m.blk('steel', 3.445, 3.485, -.110, .125, .110, end='steel', skip='f', own=True)
    m.slab('iron', [(3.47, -.175), (3.95, -.175), (3.95, -.150), (3.47, -.150)], .095, own=True); m.blk('iron', 3.18, 3.24, .080, .300, .014, -.196, own=True); m.bar('black', 3.21, -.235, .295, .020, .055)
BODY = {k: globals()['body_'+k[4:]] for k in VIEW2}
# mounts: where, half width, how far up they reach; collar = barrel radius where the gun port begins; eject = where the cases drop out
SIT = dict(big_t13e1=((1.45, 2.50), .10, -.095, .056, (2.90, -.18)), big_molins=((1.55, 2.30), .08, -.160, .050, (2.95, -.16)), big_bk75=((2.10, 3.10), .12, -.195, .056, (3.35, -.22)), big_ns45=((2.12, 2.80), .055, -.080, .032, (2.75, -.10)), big_ho401=(None, .08, 0, .045, (1.90, -.10)), big_ansaldo=((1.60, 2.75), .11, -.210, .083, (3.60, -.20)))

def fixed2(g, out):
    L = g.length; xs, w, up, collar, eject = SIT[g.id]; k0 = MUZZLE[g.id][0][-1][0]; root, mat = begin(g.id); mat.name = 'kerbach_guns2'
    for i in mat.mumatprop.texture.properties: i.tex = i.tex.replace('kerbach_guns', 'kerbach_guns2')
    b, c = S2(L, g.id), S2(L); muzzle(g.id, b, k0); BODY[g.id](b)
    if xs:
        for x in xs: b.slab('iron', [(x-.05, g.foot+.018), (x+.05, g.foot+.018), (x+.035, up), (x-.035, up)], w*.6, own=True, skip='tb'); b.blk('steel', x-.065, x+.065, g.foot, g.foot+.018, w, own=True)
    else: b.blk('steel', 1.36, 1.52, g.foot, -.470, .060, own=True)                                                         # hangs by its drum
    muzzle(g.id, c, g.plate); c.nose(g.port[0], collar); c.skin(g.port); O = b.make('Bare', mat, root, GUN), c.make('Cowl', mat, root, GUN); assert max(len(o.data.polygons) for o in O) <= 400
    T = lambda pts: [GUN@q for q in pts]; r = max(q[1] for q in MUZZLE[g.id][0]); tube = lambda x0, x1, r, n=8: T([V((r*math.cos(2*math.pi*j/n), r*math.sin(2*math.pi*j/n), L/2-x)) for x in (x0, x1) for j in range(n)])
    body = [q for q in b.v if L/2+q.y > k0+.03]; lo, hi = ([fn(q[i] for q in body) for i in range(3)] for fn in (min, max)); hull(O[0], 'BareHull1', tube(0, k0+.05, r), L); hull(O[0], 'BareHull2', [V((a, y, h)) for a in (lo[0], hi[0]) for y in (lo[1], hi[1]) for h in (lo[2], hi[2])], L)
    hull(O[1], 'CowlHull1', tube(max(0, g.plate-.10), g.plate, g.port[0][1]), L); hull(O[1], 'CowlHull2', T([V((i*w_, y, L/2-x)) for x, w_, t, d in g.port for i in (1, -1) for y in (t, -d)]), L)
    points(root, 0, L=L, eject=eject); export(root, f'{out}/{g.id}.mu')
def config2(g, here):
    t = config(g, here); a = AMMO2[g.ammo]; u = f'Needs a supply of {g.ammo[:2]} mm ammunition.'; assert u in t; i = t.rindex('}'); n = ROUNDS[g.id]
    t = t[:i]+f'\tRESOURCE\n\t{{\n\t\tname = {g.ammo}\n\t\tamount = {n}\n\t\tmaxAmount = {n}\n\t}}\n'+t[i:]
    if g.rpm <= 80: t = t.replace('\t\toneShotSound = true\n', '\t\toneShotSound = true\n\t\tshowReloadMeter = true\n'); assert 'showReloadMeter' in t       # BDArmory's grey reload bar; faster guns would only make it flicker
    return t.replace(u, f'It carries {n} rounds and also draws from other {a} ammunition boxes.')

if __name__ == '__main__':                              # the .mu add-on can only be started once per run
    import subprocess
    if len(sys.argv) > 2: g = next(g for g in GUNS2 if g.id == sys.argv[2]); print('==', g.id); fixed2(g, sys.argv[1]); open(f'{sys.argv[1]}/{g.id}.cfg', 'w').write(tagged(config2(g, os.path.dirname(os.path.abspath(__file__)))))
    else: [subprocess.run([sys.executable, __file__, sys.argv[1], g.id], check=True) for g in GUNS2]
