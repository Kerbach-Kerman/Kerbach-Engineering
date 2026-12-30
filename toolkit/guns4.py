"""Guns asked for by Kerbals of Iron: MG 17, ShKAS, Vickers S, ADEN, M39 and NR-30 (fixed), MG 15 and ShKAS on flexible mounts, and the B-36's remote turret. Same builders and style as ww2_guns.py and ww1_guns.py, on a picture of their own, kerbach_guns4.png (guns4_sheet.py).
Usage: python guns4.py OUTDIR [id]   writes <id>.mu and <id>.cfg. Budget: 400 triangles for each look of a fixed gun, 700 for a mount or turret.
New gun = one GUNS4 line, a muzzle and a body function, its VIEW4 (at the end), a DRAW4 entry, and its name in GUNS4 of gun_sheet.py (recolor files); then paint the picture again.
Never move plate, foot, attach, length, or a mount's H and P of a finished gun: saved craft depend on them. Coordinates as in ww2_guns.py: metres behind the muzzle, sideways, up from the bore.
Shapes: MG 17, MG 15, ShKAS and ADEN are measured off side photos (imfdb.org, Wikimedia); the NR-30 off a slanted photo and its published size; the B-36 turret off one photo, scaled by its barrels; the Vickers S off a drawing of its pod and photos of the barrel; the M39's receiver is seen in an open F-5 nose, its proportions are my estimate."""
import ww2_guns as w2, ww1_guns as w1
from ww2_guns import *
import re, gun_bands
SIZE_4 = 2048
VIEW4 = dict(mg17=(.500, 1.180, -.046, .070, .040), shkas=(.590, .900, -.056, .074, .052), mg15=(.735, 1.080, -.034, .034, .030), vickers_s=(1.690, 2.980, -.155, .100, .100), aden=(.860, 1.600, -.185, .085, .125), m39=(1.270, 1.840, -.105, .095, .105), nr30=(1.110, 2.130, -.075, .120, .080))
SCALE4 = dict(vickers_s=.5, aden=.8, m39=.8, nr30=.64)  # painted at 1000 px per metre times this
VIEW.update(VIEW4)                                      # slab() and the painter look guns up there
COPIED = ('skin', 'disc', 'foot', 'can303', 't_steel', 't_dark', 't_cast', 't_iron', 'belt', 'cage', 'spring', 'drum')+gun_bands.MATS+('olive',)      # painted once, for the guns' picture, and copied over
OWN = dict(holes17=(355, 110), slots15=(430, 92), flutes=(330, 150), saddle=(90, 380), grip=(100, 100), cheek=(400, 330), roll=(330, 500))      # jackets unrolled, saddle drum, pistol grip, the B-36 turret's sides and gun housing
RECT4, x_, y_, row_ = {}, 8, 8, 0
for n_, w_, h_ in [(n, *RECT[n][2:]) for n in COPIED]+[(n, *q) for n, q in OWN.items()]+[(g+'_'+k, round((v[1]-v[0])*1000*SCALE4.get(g, 1)), round((v[3]-v[2] if k == 'side' else 2*v[4])*1000*SCALE4.get(g, 1))) for g, v in VIEW4.items() for k in ('side', 'top')]:
    if x_+w_+8 > SIZE_4: x_, y_, row_ = 8, y_+row_+12, 0
    assert y_+h_+8 <= SIZE_4, 'the picture is full'
    RECT4[n_] = (x_, y_, w_, h_); x_ += w_+12; row_ = max(row_, h_)
class S4(S):
    """S on the fourth picture."""
    rects = RECT4
    @staticmethod
    def at(name, u, v): x, y, w, h = RECT4[name]; return (x+u*w)/SIZE_4, 1-(y+v*h)/SIZE_4

GERMAN = '7.92x57APBullet; 7.92x57IncBullet; 7.92x57BallBullet'; RUSSIAN = '7.62x54APIBullet; 7.62x54BallBullet'
SWING = ' Limit how far it swings in the editor so that it can not hit your own tail.'
# rates of fire: free firing, without the synchronizer (Wikipedia; ADEN, M39: Gustin's gun tables, geocities.ws/gustin_e/fgun). kg = real gun plus my estimate for its mounts; spread, effective range and heat (about 9 seconds of steady fire) are my choices
GUNS4 = [
 Gun('mg17', 'MG 17 Machine Gun', 'MG 17', 1.175, .150, [(.150, .034, .034, .034), (.490, .036, .036, .036), (.600, .046, .074, .056), (1.120, .046, .060, .056), (1.190, .030, .036, .042)], -.095, .885, 14, 3, 1200, .20, 1800, 4000,
  '303BritishAmmo', GERMAN, .27, 59, 'browning303', 125, 'mg17 rheinmetall borsig 7.92mm machinegun german bf109 fw190 ju87', "The rifle caliber gun of the early Bf 109, on top of the engine and in the wings. Quick and light, but it needs a long burst to hurt anything bigger than a fighter."),
 Gun('shkas', 'ShKAS 7.62 mm Machine Gun', 'ShKAS', .935, .060, [(.060, .032, .042, .028), (.440, .034, .046, .030), (.580, .060, .080, .068), (.880, .058, .080, .066), (.945, .034, .048, .042)], -.090, .700, 12, 3, 1800, .22, 1700, 4000,
  '303BritishAmmo', RUSSIAN, .27, 39, 'shkas', 140, 'shkas shpitalny komaritski 7.62mm machinegun soviet russian i16 i153 fast', "No other rifle caliber gun of its day fired this fast: 1,800 rounds a minute. The I-16 carried up to four. It empties an ammunition box before you know it."),
 Gun('vickers_s', 'Vickers S 40 mm Cannon', 'Vickers S', 2.970, 1.300, [(1.300, .066, .066, .066), (1.420, .120, .140, .130), (1.700, .185, .270, .180), (2.150, .205, .350, .195), (2.600, .165, .260, .175), (2.950, .090, .110, .120), (3.080, .030, .040, .050)], -.215, 2.05, 150, 14, 100, .10, 2300, 4500,
  '57mmWW2Ammo', '40x158RAPBullet; 40x158RHEBullet', 1.0, 200, 'big57', 650, 'vickers class s 40mm cannon british hurricane iid mk4 anti tank tankbuster', "The tank buster of the Hurricane IID, one under each wing. Every shot shoves the aircraft's nose down, so fire one at a time and aim again. Switch to the gun port for the teardrop pod."),
 Gun('aden', '30 mm ADEN Cannon', 'ADEN 30 mm', 1.615, .400, [(.400, .054, .054, .054), (.720, .058, .058, .058), (.860, .125, .080, .150), (1.050, .140, .110, .205), (1.520, .140, .110, .190), (1.640, .080, .055, .100)], -.225, 1.13, 95, 9, 1300, .16, 2800, 5000,
  '30x90Ammo', '30x113HEBullet; 30x113APBullet', .60, 54, 'aden', 600, 'aden mk4 30mm revolver cannon british hunter lightning gnat', "The revolver cannon of the Hawker Hunter, which carried four in one pack. Five chambers turn behind one barrel, so it fires twice as fast as the wartime 30 mm guns."),
 Gun('m39', '20 mm M39 Cannon', 'M39', 1.830, .550, [(.550, .050, .050, .050), (.950, .054, .054, .054), (1.150, .090, .090, .090), (1.300, .120, .110, .125), (1.760, .115, .105, .120), (1.860, .060, .060, .070)], -.150, 1.42, 88, 7, 1500, .16, 2800, 5000,
  '20mmWW2Ammo', '20x102HEBullet; 20x102APIBullet', .52, 48, 'm39', 560, 'm39 t160 20mm revolver cannon american f86h f100 super sabre f101 f5', "The revolver cannon of the F-100 Super Sabre: 1,500 rounds a minute from a single barrel. Its small shells leave faster than those of any wartime gun, so you need less lead."),
 Gun('nr30', 'NR-30 Cannon', 'NR-30', 2.153, .620, [(.620, .052, .052, .052), (1.050, .056, .056, .056), (1.250, .090, .135, .090), (1.820, .090, .135, .090), (2.080, .080, .080, .080), (2.170, .045, .045, .050)], -.115, 1.62, 72, 8, 900, .18, 2700, 5000,
  '30x90Ammo', '30x155HEBullet; 30x155APBullet', .80, 78, 'nr30', 580, 'nudelman rikhter nr30 30mm cannon soviet russian mig19 su7', "The 30 mm cannon of the MiG-19. It fires more slowly than the revolver cannons of the West, but each shell weighs almost twice as much."),
 Gun('mg15_turret', 'MG 15 Flexible Mount', 'MG 15 Flexible', 1.078, 0, None, 0, 0, 22, 0, 1000, .28, 1500, 4000,
  '303BritishAmmo', GERMAN, .27, 71, 'browning303', 230, 'mg15 rheinmetall borsig 7.92mm machinegun german turret flexible gunner ju52 he111 ju87 do17', "The hand-held gun of the early German bombers and of the Ju 87's rear seat. The saddle drum on top holds 75 rounds, four seconds of fire, and it also draws from ammunition boxes."+SWING),
 Gun('shkas_turret', 'ShKAS Flexible Mount', 'ShKAS Flexible', .955, 0, None, 0, 0, 34, 0, 1800, .30, 1500, 4000,
  '303BritishAmmo', RUSSIAN, .27, 39, 'shkas', 260, 'shkas shpitalny komaritski 7.62mm machinegun soviet russian turret flexible gunner sb2 il4 tb3', "The gunner's weapon of the SB and the TB-3, and by far the fastest one of the 1930s. The can beside the gun holds 200 rounds, less than seven seconds of fire, and it also draws from ammunition boxes."+SWING),
 Gun('b36_turret', 'B-36 Remote Twin 20 mm Turret', 'B-36 Turret', 2.300, 0, None, 0, 0, 480, 0, 1500, .20, 2500, 5000,
  '20mmWW2Ammo', '20x110HEBullet; 20x110APBullet', .52, 48, 'hispano', 1250, 'convair b36 peacemaker general electric m24 m24a1 20mm cannon american turret remote bomber', "One of the B-36 Peacemaker's remote turrets, with two M24 cannons. Nobody sits inside: the gunner aimed it from a window elsewhere in the bomber. It holds 1,200 rounds and also draws from other 20 mm ammunition boxes."),
]
ROUNDS4 = dict(vickers_s=15, mg15_turret=75, shkas_turret=200, b36_turret=1200)

def muzzle17(m, x1):
    m.barrel('t_dark', [(0, .0165), (.042, .0110), (.050, .0205), (.096, .0215), (.100, .0145), (.108, .0145)], .0050, 8); m.tube('t_dark', [(.108, .0205), (.149, .0205)], 8); m.tube('holes17', [(.149, .0178), (max(x1, .165), .0180)], 8)      # flash cone, booster, jacket
def body17(m):
    m.blk('iron', .505, .541, -.028, .024, .026, own=True); m.tube('t_dark', [(.541, .0230), (.805, .0235)], 10); m.blk('iron', .628, .752, -.010, .010, .031, own=True)      # clamp, receiver, belt opening
    m.slab('black', [(.606, .018), (.784, .018), (.784, .046), (.766, .050), (.606, .050)], .030, end='plate', skip='b'); m.hole(.676, .776, .024, .042); m.rail('iron', .612, .664, .024, .046); m.rivets((.622, .654), .035, .004); m.toprivets(span(.620, .770, 5), .023)      # feed cover
    m.slab('iron', [(.682, .050), (.780, .050), (.776, .064), (.688, .064)], .017, skip='b', w2=.013)
    m.tube('t_dark', [(.805, .0290), (.832, .0290), (.834, .0265), (1.150, .0265)], 10); m.cap('cast', 1.150, .0265, 10, front=False)                     # rear tube
    m.slab('black', [(.512, -.041), (1.172, -.041), (1.172, .015), (1.146, .015), (1.146, -.026), (.512, -.026)], .020, end='plate'); m.rail('iron', .520, 1.140, -.040, -.036); m.rivets(span(.56, 1.13, 10), -.033, .003)      # rail underneath with its end plate
    m.blk('iron', .890, .950, -.004, .006, .007, .031, own=True, skip='l')                                                   # cocking slide

def muzzleSh(m, x1): m.barrel('t_steel', cut([(0, .0100), (.604, .0112)], x1), .0045, 8)
def bodySh(m, grip=False):
    m.blk('iron', .150, .158, -.012, .036, .014, own=True); m.slab('black', [(.155, -.013), (.480, -.013), (.480, .035), (.155, .035)], .017, own=True); m.blk('iron', .230, .425, .012, .023, .0185, own=True)      # shroud round barrel and gas cylinder, its fluted panel
    m.cap('cast', .478, .0300, 10, .014); m.tube('t_dark', [(.478, .0300), (.575, .0290), (.602, .0240)], 10, up=.014); m.cap('cast', .600, .0470, 12, .011); m.tube('flutes', [(.600, .0470), (.712, .0470)], 12, up=.011)      # collar, the drum that turns the rounds into the gun
    m.slab('black', [(.700, -.050), (.835, -.050), (.875, -.026), (.875, .051), (.700, .051)], .038, end='plate'); m.rail('iron', .735, .815, .024, .040); m.rail('iron', .725, .865, -.004, .004); m.hole(.725, .765, .020, .030); m.rivets(span(.715, .860, 6), -.018, .003); m.rail('iron', .708, .830, -.047, -.036)
    m.slab('black', [(.685, .050), (.815, .050), (.815, .069), (.692, .069)], .034, skip='b', w2=.028); m.toprivets(span(.700, .800, 4), .022); m.plate('iron', .738, .752, .025)      # cover
    if grip:                                            # frame and wooden handle behind the flexible gun
        for y in (.068, -.032): m.blk('iron', .870, .940, y, y+.010, .010, own=True, skip='fk')
        m.blk('grip', .922, .950, -.034, .080, .013, own=True)
    else: m.end('t_steel', .875, .935, .0200, 8, up=.012)

def muzzle15(m, x1):
    m.barrel('t_dark', [(0, .0140), (.040, .0150)], .0050, 8); m.tube('slots15', [(.040, .0145), (max(x1, .06), .0148)], 8)
def body15(m):
    m.tube('t_dark', [(.466, .0180), (.540, .0185), (.545, .0215), (.650, .0225)], 10); m.blk('iron', .536, .556, -.027, .027, .010, own=True)
    for q in (1, -1): m.cap('drum', .645, .062, 14, -.018, q*.060); m.tube('saddle', [(.645, .062), (.737, .062)], 14, up=-.018, side=q*.060); m.cap('drum', .737, .062, 14, -.018, q*.060, False)      # saddle drum: one half on each side of the gun
    m.blk('iron', .650, .732, .022, .048, .050, own=True)
    m.tube('t_dark', [(.735, .0270), (.830, .0275), (.832, .0300), (.846, .0300), (.848, .0275), (1.072, .0275)], 10); m.cap('black', 1.072, .0275, 10, front=False, k=.44); m.bar('steel', .808, .030, .004, .007, .010, 6, 'r')
    m.slab('grip', [(.975, -.024), (1.016, -.024), (1.026, -.120), (1.012, -.133), (.984, -.128)], .013, own=True, skip='t'); m.blk('iron', .914, .976, -.070, -.065, .005, own=True); m.blk('iron', .910, .915, -.070, -.024, .005, own=True, skip='t'); m.blk('steel', .946, .951, -.058, -.024, .003, own=True, skip='t')      # pistol grip, guard, trigger

def muzzleVS(m, x1): m.barrel('t_dark', cut([(0, .0430), (.055, .0430), (.075, .0330), (1.10, .0360), (1.105, .0480), (1.70, .0500)], x1), .0200, 10)
def bodyVS(m):
    m.cap('steel', 1.300, .0270, 8, -.092, k=.44); m.tube('t_steel', [(1.300, .0270), (1.720, .0270)], 8, up=-.092); m.blk('iron', 1.480, 1.520, -.122, .054, .040, own=True)      # recoil cylinder under the barrel, clamp
    m.slab('black', [(1.700, -.140), (2.900, -.140), (2.900, -.060), (1.700, -.060)], .070, end='plate'); m.rail('iron', 1.715, 2.885, -.134, -.116); m.rail('iron', 1.715, 2.885, -.080, -.066); m.rivets(span(1.76, 2.84, 12), -.098, .009)      # cradle
    m.tube('t_cast', [(1.700, .0600), (1.705, .0780), (2.300, .0800)], 12); m.slab('black', [(2.290, -.060), (2.840, -.060), (2.840, .070), (2.800, .090), (2.290, .090)], .080, end='castplate')      # jacket, breech housing
    m.rail('iron', 2.300, 2.820, .058, .080); m.hole(2.420, 2.640, -.030, .030); m.rail('steel', 2.450, 2.610, -.018, .018); m.rivets(span(2.33, 2.78, 6), .069, .008); m.rivets((2.720, 2.790), .000, .012); m.toprivets(span(2.33, 2.78, 6), .062, .008); m.plate('iron', 2.560, 2.680, .050)
    m.cap('drum', 2.000, .150, 14, .195); m.tube('cage', [(2.000, .150), (2.360, .150)], 14, up=.195); m.cap('drum', 2.360, .150, 14, .195, front=False)      # drum of 15 rounds
    m.end('t_steel', 2.840, 2.970, .0420, 10)

def muzzleAd(m, x1): m.barrel('t_dark', cut([(0, .0215), (.355, .0222), (.358, .0240), (.835, .0245)], x1), .0150, 10)
def bodyAd(m):
    m.tube('t_dark', [(.770, .0250), (.775, .0330), (.806, .0330), (.808, .0520), (.836, .0520), (.870, .0460)], 10)      # barrel nut
    m.slab('steel', [(.866, .046), (1.060, .046), (1.060, -.060), (1.330, -.072), (1.330, -.170), (.890, -.178), (.866, -.080)], .100, end='castplate')      # cast cradle
    m.rail('cast', .900, 1.040, -.150, -.070); m.rail('iron', 1.080, 1.300, -.160, -.140); m.rivets((.945,), -.160, .012); m.rivets((1.185,), -.092, .014); m.rivets((1.030,), -.128, .013); m.rivets(span(.885, 1.045, 4), .030, .005); m.toprivets(span(.890, 1.030, 3), .075, .006)
    m.cap('cast', 1.035, .0840, 12, -.004); m.tube('t_dark', [(1.035, .0840), (1.330, .0840)], 12, up=-.004); m.cap('cast', 1.330, .0840, 12, -.004, front=False)      # the revolver under its cover
    m.tube('t_dark', [(1.330, .0420), (1.552, .0420), (1.555, .0250), (1.612, .0250)], 8, up=-.030); m.cap('steel', 1.612, .0250, 8, -.030, front=False, k=.44)      # breech, rear buffer
    m.slab('steel', [(1.340, .012), (1.545, .012), (1.545, .048), (1.340, .058)], .070, end='castplate'); m.rail('iron', 1.350, 1.535, .020, .032); m.rivets(span(1.360, 1.525, 5), .043, .005); m.toprivets(span(1.365, 1.520, 4), .050, .005); m.plate('iron', 1.420, 1.470, .060)      # feed on top
    m.slab('steel', [(1.300, -.072), (1.560, -.072), (1.560, -.150), (1.300, -.160)], .070, end='castplate'); m.hole(1.345, 1.500, -.142, -.088); m.rail('brass', 1.360, 1.485, -.132, -.098); m.rivets((1.540,), -.090, .006); m.rivets((1.540,), -.132, .006); m.bar('iron', 1.440, .080, .030, .012, .020, 6)

def muzzleM39(m, x1): m.barrel('t_dark', cut([(0, .0160), (.030, .0160), (.032, .0145), (1.030, .0240)], x1), .0100, 10)
def bodyM39(m):
    m.tube('t_dark', [(.980, .0240), (.984, .0360), (1.010, .0360), (1.012, .0480), (1.260, .0520)], 12); m.blk('iron', 1.060, 1.095, -.070, .058, .040, own=True)      # recoil adapter and gas ring
    m.cap('cast', 1.255, .0880, 14); m.tube('cage', [(1.255, .0880), (1.480, .0880)], 14); m.cap('cast', 1.480, .0880, 14, front=False)      # the revolver
    m.slab('black', [(1.475, -.062), (1.770, -.062), (1.800, -.040), (1.800, .044), (1.475, .054)], .060, end='castplate'); m.rail('iron', 1.485, 1.780, -.058, -.044); m.rail('iron', 1.485, 1.790, .030, .042); m.hole(1.520, 1.660, -.020, .016); m.rail('steel', 1.690, 1.760, -.026, .014); m.rivets(span(1.500, 1.765, 6), -.051, .005); m.rivets(span(1.500, 1.765, 6), .036, .005)
    m.slab('steel', [(1.300, -.095), (1.760, -.095), (1.760, -.060), (1.300, -.060)], .050, end='castplate'); m.rivets(span(1.330, 1.730, 6), -.078, .006)      # cradle
    m.slab('cast', [(1.500, .052), (1.700, .050), (1.690, .088), (1.512, .088)], .085, skip='b', w2=.074); m.rail('iron', 1.515, 1.685, .070, .080); m.toprivets(span(1.525, 1.675, 4), .060, .006); m.plate('iron', 1.585, 1.620, .070)      # feeder: the belt runs across
    m.end('t_steel', 1.800, 1.830, .0300, 8)

def muzzleNR(m, x1): m.barrel('t_dark', cut([(0, .0200), (.500, .0235), (.502, .0300), (.560, .0300), (.562, .0370), (1.125, .0380)], x1), .0150, 10)
def bodyNR(m):
    m.tube('t_iron', [(.498, .0310), (.562, .0315)], 10); m.tube('t_dark', [(1.090, .0385), (1.092, .0430), (1.130, .0430)], 10)
    m.slab('black', [(1.120, -.058), (2.120, -.058), (2.120, .044), (1.120, .044)], .054, end='plate'); m.rail('iron', 1.135, 2.105, -.054, -.036); m.rail('iron', 1.135, 1.280, .000, .036); m.rivets(span(1.17, 2.08, 11), -.045, .006); m.hole(1.540, 1.680, -.022, .004); m.rail('steel', 1.560, 1.640, -.016, -.002); m.rail('iron', 1.840, 2.100, -.010, .030); m.rivets((1.880, 2.060), .010, .008)
    m.slab('steel', [(1.190, .044), (1.290, .044), (1.275, .076), (1.225, .070)], .032, own=True, skip='b')                 # bright lever
    m.slab('black', [(1.270, .044), (1.740, .044), (1.740, .114), (1.300, .114), (1.270, .078)], .072, end='castplate', skip='b'); m.rail('iron', 1.300, 1.720, .084, .106); m.hole(1.420, 1.660, .052, .076); m.rail('iron', 1.310, 1.390, .050, .072); m.rivets(span(1.320, 1.700, 7), .095, .006); m.toprivets(span(1.330, 1.700, 6), .058, .007); m.plate('iron', 1.480, 1.540, .066)      # feed cover
    m.slab('iron', [(1.750, .044), (1.860, .044), (1.860, .092), (1.750, .092)], .046, skip='b'); m.rivets((1.780, 1.830), .068, .008); m.slab('black', [(1.860, .044), (2.090, .044), (2.090, .058), (1.860, .066)], .040, skip='b'); m.toprivets(span(1.890, 2.060, 4), .028, .006)
    m.blk('iron', 1.700, 1.770, -.070, -.056, .040, own=True); m.end('t_steel', 2.120, 2.153, .0260, 8)

DRAW4 = dict(mg17=Look(muzzle17, body17, .506, -.041, (.822, .940), .026, .0180, None), shkas=Look(muzzleSh, bodySh, .604, -.030, (.655, .800), .028, .0112, None), vickers_s=Look(muzzleVS, bodyVS, 1.70, -.139, (1.85, 2.70), .060, .0500, None),
             aden=Look(muzzleAd, bodyAd, .800, -.168, (.960, 1.270), .075, .0240, None), m39=Look(muzzleM39, bodyM39, 1.000, -.094, (1.360, 1.690), .055, .0185, None), nr30=Look(muzzleNR, bodyNR, 1.120, -.057, (1.300, 1.960), .048, .0370, None))
w1.BODY3['mg15'] = body15
MOUNT4 = dict(mg15_turret=w1.Mount3('mg15', muzzle15, .467, .42, .600, .150, .046, -.022, (.555, .640), (.090, .012, .860, .020), .110, ((0, .64, .024, -.028, .030), (.645, .737, .122, -.080, .050), (.737, 1.075, .030, -.130, .032)), (.70, -.085)))
SHKAS = Mount('shkas', .42, .560, .150, .062, .870, -.050, (.560, .760, -.130, .020, .050, -.125), (.655, .040), .040, (.74, -.060), .150, None, .800)

def picture(name):
    root, mat = start(name); mat.name = 'kerbach_guns4'
    for i in mat.mumatprop.texture.properties: i.tex = i.tex.replace('kerbach', 'kerbach_guns4')
    return root, mat
w2.S = S4; w1.S3 = S4; w2.begin = picture; w1.base = picture; w2.DRAW.update(DRAW4); w1.MOUNT3.update(MOUNT4); w2.MOUNTS['shkas_turret'] = SHKAS      # the builders of the older guns, on this picture

# The B-36's turret: H = height of the guns' axis, P = axis to muzzles; the round housing between the two cheeks tilts with the guns
B36 = dict(H=.30, P=1.15, ring=.50, inner=.185, guns=.12)
CHEEK = [(.36*math.cos(math.radians(a)), .10+.42*math.sin(math.radians(a))) for a in range(0, 181, 18)]      # side view of a cheek: (ahead, up)
def b36(g, out):
    H, P, R_, w, q_ = B36.values(); root, mat = picture(g.id); stand = empty('turretBase', (0, 0, 0), 0, root); stand.rotation_euler = (0, 0, math.pi); yaw = empty('yawTransform', (0, 0, 0), 0, stand); pitch = empty('pitchTransform', (0, 0, H), 0, yaw)
    f = S4(0); upright(f, 't_steel', [(.030, R_-.03), (.016, R_), (-.012, R_), (-.016, R_-.03), (-.170, .72*R_)], 20)      # a low ring and a cup that draws in below it, like the dome turrets'
    for h, r, n_, d in ((.030, R_-.03, 'cast', 1), (-.170, .72*R_, 'black', -1)): f.face([V((r*math.cos(2*math.pi*j/20), h, r*math.sin(2*math.pi*j/20))) for j in range(20)], [f.at(n_, .5+.4*math.cos(2*math.pi*j/20), .5+.4*math.sin(2*math.pi*j/20)) for j in range(20)], V((0, d, 0)))
    y = S4(0); uv = lambda z, h: y.at('cheek', .5-z/.76, 1-h/.54)
    def cheek(s):                                       # shrinks outwards: a bulge that holds the ammunition
        rows = [(w, 1), (.30, .96), (.385, .80), (.430, .52)]; foot = [(.36, .03)]; C = foot+CHEEK+[(-.36, .03)]; at = lambda x, k, z, h: V((s*x, .03+(h-.03)*(.35+.65*k), z*k))
        for (x0, k0), (x1, k1) in zip(rows, rows[1:]):
            for a, b in zip(C, C[1:]): c = [at(x0, k0, *a), at(x1, k1, *a), at(x1, k1, *b), at(x0, k0, *b)]; y.face(c, [uv(p.z, p.y) for p in c] if abs(a[0]-b[0]) > .03 or x1 > .31 else [y.at('paint', *t) for t in ((.1, .1), (.9, .1), (.9, .9), (.1, .9))], sum(c, V((0, 0, 0)))/4-V((s*w, .10, 0)))
        for (x, k), d in ((rows[-1], s), (rows[0], -s)): c = [at(x, k, *p) for p in C]; y.face(c, [uv(p.z, p.y) for p in c] if d == s else [y.at('cast', .5+p.z, .9-1.4*p.y) for p in c], V((d, 0, 0)))
    cheek(1); cheek(-1)
    for z, d in ((.17, 1), (-.17, -1)): y.face([V((a, h, z)) for a, h in ((-w, .03), (w, .03), (w, .16), (-w, .16))], [y.at('black', *t) for t in ((.1, .9), (.9, .9), (.9, .1), (.1, .1))], V((0, 0, d)))      # dark plates below the guns
    L = 2*P; m = S4(L); r, n = .215, 14; c = [(r*math.cos(2*math.pi*j/n), r*math.sin(2*math.pi*j/n)) for j in range(n+1)]; e = w-.004
    for j in range(n): (z0, h0), (z1, h1) = c[j], c[j+1]; m.face([V((-e, h0, z0)), V((e, h0, z0)), V((e, h1, z1)), V((-e, h1, z1))], [m.at('roll', *t) for t in ((0, j/n), (1, j/n), (1, (j+1)/n), (0, (j+1)/n))], V((0, h0+h1, z0+z1)))
    for s in (1, -1): m.face([V((s*e, h, z)) for z, h in c[:-1]], [m.at('cast', .5+2*z, .5+2*h) for z, h in c[:-1]], V((s, 0, 0)))
    for s in (1, -1):
        i = len(m.v); m.barrel('t_dark', [(0, .0195), (.085, .0195), (.088, .0155), (.520, .0165)], .010, 8); m.tube('spring', [(.520, .0265), (.730, .0265)], 8); m.cap('steel', .520, .0265, 8, k=.44); m.tube('t_steel', [(.730, .0440), (.800, .0440)], 8); m.cap('steel', .730, .0440, 8, k=.44); m.blk('iron', .800, P-.17, -.045, .045, .045, own=True, skip='k')      # M24: barrel, recoil spring, collar, sleeve
        for a in range(i, len(m.v)): m.v[a] = m.v[a]+V((s*q_, 0, 0))
    O = f.make('Core', mat, yaw, AIM), y.make('Bare', mat, yaw, AIM), m.make('Cowl', mat, pitch, AIM); total = sum(len(o.data.polygons) for o in O); print(g.id, 'total', total, 'triangles'); assert total <= 700
    circle = [(math.cos(math.pi/6*j), math.sin(math.pi/6*j)) for j in range(12)]; hull(O[0], 'CoreHull1', [AIM@V((r*a, h, r*b)) for h, r in ((-.10, .8*R_), (-.012, R_), (.02, R_)) for a, b in circle], 0)
    for i, s in enumerate((1, -1)): hull(O[1], f'BareHull{i+1}', [AIM@V((s*x, h, z)) for x, k in ((w, 1), (.40, .7)) for z, h in ((.36*k, .03), (.33*k, .28*k+.03), (.12*k, .51*k), (-.12*k, .51*k), (-.33*k, .28*k+.03), (-.36*k, .03))], 0); hull(O[2], f'CowlHull{i+1}', [AIM@V((s*q_+.028*a, .028*b, P-x)) for x in (0, P-.20) for a, b in circle[::2]], L)
    for s in (1, -1):
        for n_, x in (('fireTransform', 0), ('muzzleTransform', -.16), ('muzzleTransform', -.30)): empty(n_, (s*q_, P-x, 0), 0, pitch)
    e = empty('shellEject', (0, -.22, -.05), 0, pitch); e.rotation_euler = (math.radians(-90), 0, 0); export(root, f'{out}/{g.id}.mu', 2)

WAITING = {}      # gun sound -> stand-in, for sounds User has not approved yet; empty an entry and rebuild the .cfg after a yes
KIND = {'303BritishAmmo': '.303 / 7.92 mm', '20mmWW2Ammo': '20 mm', '30x90Ammo': '30 mm', '57mmWW2Ammo': '40 to 57 mm'}
def config4(g, here):
    """ww2_guns.config with this list's ammunition, rounds and tags."""
    t = config(g._replace(sound=WAITING.get(g.sound, g.sound)), here); n = ROUNDS4.get(g.id); fixed = bool(g.port); from_ww2 = g.id not in ('aden', 'm39', 'nr30', 'b36_turret')
    def one(k, v): nonlocal t; t, c = re.subn(rf'(?m)^(\t{k} = ).*$', lambda m: m[1]+v, t, count=1); assert c == 1
    text = g.text+(' Mount it bare, or switch to the gun port and set it into a leading edge or nose so that only the barrel shows.' if fixed and g.id != 'vickers_s' else '')
    one('description', text+('' if g.id == 'b36_turret' else f' It carries {n} rounds and also draws from other {KIND[g.ammo]} ammunition boxes.' if fixed and n else f' Needs a supply of {KIND[g.ammo]} ammunition.' if fixed else ''))
    one('tags', g.tags+(' gun fixed weapon ' if fixed else ' gun weapon ')+('ww2' if from_ww2 else 'cold war jet')+' kerbach')
    if fixed and n: i = t.rindex('}'); t = t[:i]+f'\tRESOURCE\n\t{{\n\t\tname = {g.ammo}\n\t\tamount = {n}\n\t\tmaxAmount = {n}\n\t}}\n'+t[i:]
    if n and not fixed: t, c = re.subn(r'(?m)^(\t\t(?:amount|maxAmount) = ).*$', rf'\g<1>{n}', t); assert c == 2
    if g.id == 'b36_turret':
        for a, b in (('yawSpeedDPS = 90', 'yawSpeedDPS = 60'), ('pitchSpeedDPS = 70', 'pitchSpeedDPS = 60'), ('minPitch = -22', 'minPitch = -5'), ('maxPitch = 50', 'maxPitch = 85')): assert t.count(a) == 1; t = t.replace(a, b)      # my estimates
        import turret_fairing; t = turret_fairing.added(t, 'other', turret_fairing.b36())
    return t

if __name__ == '__main__':                              # the .mu add-on can only be started once per run
    import subprocess
    if len(sys.argv) > 2:
        g = next(g for g in GUNS4 if g.id == sys.argv[2]); print('==', g.id); out = sys.argv[1]
        if g.id == 'b36_turret': b36(g, out)
        elif g.id == 'mg15_turret': w1.flexible3(g, out)
        elif g.id == 'shkas_turret': w2.DRAW['shkas'] = DRAW4['shkas']._replace(body=lambda m: bodySh(m, True)); turret(g, out)      # with the frame and wooden handle
        else: fixed(g, out)
        open(f'{out}/{g.id}.cfg', 'w').write(tagged((snap if g.id.endswith('_turret') else str)(config4(g, os.path.dirname(os.path.abspath(__file__))))))
    else: [subprocess.run([sys.executable, __file__, sys.argv[1], g.id], check=True) for g in GUNS4]
