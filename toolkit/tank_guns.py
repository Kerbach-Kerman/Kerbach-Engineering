"""Tank and anti-tank guns on open mounts that turn and elevate. ONE model for all: a line in GUNS4 gives the barrel's outline, breech, recoil cylinders, trunnions and shield, and build() does the rest.
Usage: python tank_guns.py OUTDIR [id]   writes <id>.mu and <id>.cfg; python tank_sheet.py OUTDIR paints kerbach_tankguns.png and writes the recolor file.
Budget: 700 triangles with the shield on. Two looks on one part: with the shield, or bare. Part names start with kerbachTank_, so the other guns' and engines' recolor files skip them.
New gun = one GUNS4 line, its shells in ammo_data.py and a line in strategy_tags.py. No new paint needed: all guns share the painted breech, cradle, cheeks and shield.
Never move P, H, lift or the muzzle of a finished gun: saved craft depend on them. Coordinates as in ww2_guns.py: metres behind the muzzle (or behind the pivot for the mount), sideways, up from the bore."""
from ww2_guns import *
import re
from tank_shields import size, mantlet, layout, SIZE_5
SIZE_4 = 1024
COPIED = ('disc', 't_steel', 't_cast')+('steel', 'iron', 'black', 'cast', 'dark', 'paint', 'brass', 'red', 'plate', 'castplate')      # painted for the guns' picture, copied over
OWN = dict(barrel=(470, 96), brake=(256, 192), breech=(300, 200), breechtop=(300, 160), breechback=(160, 200), cradle=(420, 100), cheek=(200, 260), shield=(300, 400), cylinder=(300, 96))
RECT4, x_, y_, row_ = {}, 8, 8, 0
for n_ in ('shield', 'cheek', 'breech', 'breechback', 'brake', 'breechtop', 'cradle', 'disc', 't_steel', 'cylinder', 't_cast', 'barrel')+COPIED[3:]:      # shelves, fullest first
    w_, h_ = OWN.get(n_) or RECT[n_][2:]
    if x_+w_+8 > SIZE_4: x_, y_, row_ = 8, y_+row_+12, 0
    assert y_+h_+8 <= SIZE_4, 'the picture is full'
    RECT4[n_] = (x_, y_, w_, h_); x_ += w_+12; row_ = max(row_, h_)
class S4(S):
    rects = RECT4
    @staticmethod
    def at(name, u, v): x, y, w, h = RECT4[name]; return (x+u*w)/SIZE_4, 1-(y+v*h)/SIZE_4
    def crate(s, side, top, back, x0, x1, y0, y1, w, front='castplate', z=0):
        """Box with a painted picture on its sides, top and back."""
        s.blk(side, x0, x1, y0, y1, w, z, own=True, end=back, skip='tf'); s.face([s.p(x, z+q, y1) for x, q in ((x0, -w), (x1, -w), (x1, w), (x0, w))], [s.at(top, *q) for q in ((.02, .02), (.98, .02), (.98, .98), (.02, .98))], V((0, 1, 0)))
        s.face([s.p(x0, z+q, y) for q, y in ((-w, y0), (w, y0), (w, y1), (-w, y1))], [s.at(front, *q) for q in ((.06, .94), (.94, .94), (.94, .06), (.06, .06))], V((0, 0, 1)))
    def brake(s, pts, seg=10):
        """Muzzle brake with two real openings on each side, one behind the other, so one can see through. They lie in its straight piece, pts[1] to pts[2]."""
        (x1, r1), (x2, r2) = pts[1:3]; L = pts[-1][0]; web = .17*(x2-x1); a, b = (x1+x2-web)/2, (x1+x2+web)/2; r = lambda x: r1+(r2-r1)*(x-x1)/(x2-x1); t = [2*math.pi*j/seg for j in range(seg+1)]
        P = lambda x, r_, j: s.p(x, r_*math.cos(t[j]), r_*math.sin(t[j])); uv = lambda x, j: s.at('brake', x/L, .02+.96*j/seg); side = [j for j in range(seg) if abs(math.cos(t[j]+math.pi/seg)) > .8]     # these faces are open
        def ring(x0, r0, x3, r3, js):
            for j in js: s.quad([P(x0, r0, j), P(x3, r3, j), P(x3, r3, j+1), P(x0, r0, j+1)], [uv(x0, j), uv(x3, j), uv(x3, j+1), uv(x0, j+1)])
        for (x0, r0), (x3, r3) in zip(pts, pts[1:]):
            if x0 != x1: ring(x0, r0, x3, r3, range(seg))
        ring(x1, r1, x2, r2, [j for j in range(seg) if j not in side]); ring(a, r(a), b, r(b), side)
        e = min(j for j in range(seg) if j not in side); h, w = math.sin(t[e]), math.cos(t[e])                        # corner of the opening, as shares of the radius
        for q in (1, -1): s.face([s.p(x, z*w*r(x), q*h*r(x)) for x, z in ((x1, -1), (x1, 1), (x2, 1), (x2, -1))], [s.at('castplate', *c) for c in ((.1, .1), (.1, .9), (.9, .9), (.9, .1))], V((0, -q, 0)))
        for x, out in ((x1, -1), (a, 1), (b, -1), (x2, 1)): s.face([s.p(x, z*r(x), y*r(x)) for z, y in ((1, 0), (w, h), (-w, h), (-1, 0), (-w, -h), (w, -h))], [s.at('disc', .5+.48*z, .5-.48*y) for z, y in ((1, 0), (w, h), (-w, h), (-1, 0), (-w, -h), (w, -h))], V((0, 0, out)))      # walls with the hole for the shell

# kg = gun with its cradle, mount = my estimate for what carries it, shield = my estimate; low, high = elevation limits; turn = degrees a second; ready = rounds at the gun
# barrel = [(x, radius)], first point the muzzle, last where the breech starts; brake = where the muzzle brake ends or None; swell = (x0, x1, radius) of a bore evacuator
# breech = (x0, x1, top, bottom, half width); cradle = (x0, x1, top, bottom, half width) or None; cyl = [(x0, x1, radius, up, sideways)] recoil cylinders
# P = trunnions, lift = how far the bore lies above them; H = height of the trunnions; plate = (half width, top, bottom, lean in degrees, wing width, chamfer) of the shield, heights from the trunnions
Tank = namedtuple('Tank', 'id title short kg mount shield low high turn rpm spread effective range ammo shells ready case sound cost barrel bore brake swell breech cradle cyl P lift H plate tags text')
S37, S57, S75, S120 = '37x145Ammo', '57mmWW2Ammo', '75mmWW2Ammo', '120mmTankAmmo'
GUNS4 = [
 # US manual FM 23-75: lengths, weight, cradle and trunnions measured off its figures 2 to 4
 Tank('m1916', '37 mm Infantry Gun M1916', '37 mm M1916', 108, 0, 25, -8, 17, 30, 25, .25, 1000, 2400, S37, '37x94RAPBullet; 37x94RHEBullet', 16, .5, 'big57', 200,
  [(0, .029), (.210, .033), (.212, .037), (.268, .037), (.270, .034), (.390, .036), (.392, .043), (.676, .048)], .0185, None, None, (.676, .800, .058, -.118, .052), None, [(.022, .680, .034, -.083, 0)], .434, .083, .52, (.42, .36, -.30, 0, .0, .10),
  '37mm trp puteaux french infantry gun american british renault', "The French trench gun that every ally borrowed. Two soldiers carried it forward to knock out machine gun nests, and it ended up in some of the first light tanks. Small and slow, but it weighs next to nothing."),
 Tank('qf3pdr', 'Ordnance QF 3-pounder Mk II', '3-pounder', 270, 130, 90, -5, 20, 20, 15, .16, 1500, 3500, S57, '47x351RAPBullet; 47x351RHEBullet', 20, .9, 'big57', 780,
  [(0, .040), (.050, .040), (.056, .034), (1.140, .047), (1.143, .064), (1.700, .068)], .0235, None, None, (1.700, 1.990, .095, -.110, .085), (1.250, 1.760, -.055, -.165, .070), [(1.120, 1.700, .042, -.120, 0)], 1.42, 0, .62, (.52, .42, -.38, 0, .16, .12),
  '47mm three pounder vickers medium tank british', "The gun of the Vickers Medium, the tank that taught everyone else how a turret should work. It was built to fight other tanks at a time when there were hardly any."),
 # overall length, weight and shells: Wikipedia; Panzer III turret mount
 Tank('kwk38', '5 cm KwK 38 L/42', '5 cm KwK 38', 400, 150, 120, -10, 20, 20, 15, .13, 1800, 4000, S57, '50x289RAPBullet; 50x289RHEBullet', 18, .9, 'big57', 980,
  [(0, .040), (.060, .040), (.066, .036), (.900, .044), (.903, .054), (1.760, .066)], .025, None, None, (1.760, 2.103, .105, -.120, .095), (1.120, 1.800, -.050, -.150, .085), [(.960, 1.780, .038, .105, .048), (.960, 1.780, .038, .105, -.048)], 1.42, 0, .66, (.60, .44, -.36, 14, .20, .14),
  '50mm rheinmetall panzer iii german tank', "The short gun of the Panzer III. It arrived in 1940 to replace the 37 mm door knocker, and by the next summer it was already looking for a bigger replacement of its own."),
 # FM 23-81: 78 inch barrel, 700 lb with mount, elevation, trunnions; lengths and shells: Wikipedia
 Tank('m6', '37 mm Gun M6', '37 mm M6', 318, 90, 80, -10, 20, 24, 25, .14, 1600, 3500, S37, '37x223RAPBullet; 37x223RHEBullet', 24, .7, 'big57', 880,
  [(0, .029), (.030, .029), (.034, .026), (1.020, .039), (1.023, .050), (1.910, .058)], .0185, None, None, (1.910, 2.100, .085, -.130, .075), (1.220, 1.760, -.045, -.075, .055), [(.900, 1.880, .040, -.105, 0)], 1.49, 0, .62, (.50, .40, -.34, 0, .16, .18),
  '37mm american stuart m3 m5 lee greyhound light tank', "The quick little gun of the Stuart light tank. It is no match for a heavy tank, but it loads itself open again after every shot, so a good crew keeps it very busy."),
 Tank('qf2pdr', 'Ordnance QF 2-pounder', '2-pounder', 130, 130, 90, -13, 15, 24, 22, .12, 1800, 4000, S57, '40x304RAPBullet; 40x304RHEBullet', 24, .8, 'big57', 700,
  [(0, .034), (.045, .034), (.050, .028), (1.080, .040), (1.083, .052), (1.780, .060)], .020, None, None, (1.780, 2.080, .090, -.105, .078), (1.180, 1.800, -.048, -.140, .062), [(1.040, 1.800, .036, -.100, 0)], 1.45, 0, .62, (.54, .42, -.36, 8, .14, .12),
  '40mm two pounder vickers matilda crusader valentine british tank', "The gun of the Matilda and the Crusader. In 1940 it went through any tank it met. Its explosive shell existed, but crews hardly ever got to see one. Here you do."),
 # L/45 length, combat weight, elevation and rate: Wikipedia; shield and cradle after Lone Sentry's drawings
 Tank('pak36', '3.7 cm Pak 36', '3.7 cm Pak 36', 180, 87, 60, -5, 25, 30, 13, .14, 1600, 3500, S37, '37x249RAPBullet; 37x249RHEBullet', 18, .7, 'big57', 730,
  [(0, .031), (.040, .031), (.044, .026), (.620, .033), (1.420, .044)], .0185, None, None, (1.420, 1.665, .075, -.085, .070), (.640, 1.480, -.030, -.135, .062), [], 1.10, 0, .60, (.62, .46, -.40, 25, .20, .22),
  '37mm rheinmetall door knocker german anti-tank antitank', "The towed anti-tank gun that nearly every army copied. When thicker tanks showed up in 1941, its own crews began to call it the door knocker. Here it has left its wheels behind and sits on a fixed post."),
 # 46 calibers, 313 kg: losthistory.net; shells: War Thunder wiki
 Tank('k20', '45 mm 20-K Tank Gun', '45 mm 20-K', 313, 120, 90, -8, 25, 20, 12, .15, 1500, 3500, S57, '45x310RAPBullet; 45x310RHEBullet', 20, .9, 'big57', 860,
  [(0, .034), (.900, .044), (.903, .052), (1.760, .064)], .0225, None, None, (1.760, 2.070, .100, -.110, .088), (1.080, 1.800, -.050, -.185, .080), [(1.020, 1.780, .044, -.130, 0)], 1.44, 0, .66, (.54, .42, -.38, 0, .18, .10),
  '45mm soviet russian t26 bt7 ba10 tank', "The gun of the T-26 and the BT-7, and in the 1930s probably the best tank gun there was. The high-explosive shell weighs twice as much as the armor-piercing one, and drops like it."),
 # length, shells: Wikipedia and War Thunder wiki; the armored trough under the barrel is the mark of the T-34
 Tank('f34', '76.2 mm F-34 Tank Gun', '76 mm F-34', 1155, 300, 200, -5, 30, 25, 8, .12, 2200, 4500, S75, '76x385RAPBullet; 76x385RHEBullet', 12, 1.3, 'big75', 1750,
  [(0, .062), (.070, .062), (.078, .053), (1.700, .076), (1.703, .092), (2.700, .104)], .0381, None, None, (2.700, 3.200, .165, -.175, .150), (1.650, 2.800, -.060, -.290, .115), [(1.560, 2.720, .055, -.200, .060), (1.560, 2.720, .055, -.200, -.060)], 2.10, 0, .92, (.72, .54, -.50, 20, .24, .20),
  '76mm soviet russian t34 kv1 zis5 grabin tank', "The gun of the T-34. Grabin's team designed it without being asked, and the factory built it before anyone had signed the papers. The crews liked it, so the papers were signed afterwards."),
 # outline measured off the gun drawing on tiger1.info; lengths 4.93 m, 5.32 m with the brake; shells: Wikipedia
 Tank('kwk36', '8.8 cm KwK 36 L/56', '8.8 cm KwK 36', 1310, 450, 300, -8, 15, 6, 8, .08, 3000, 6000, S75, '88x571RAPBullet; 88x571RHEBullet', 10, 1.7, 'big75', 1900,
  [(0, .105), (.090, .150), (.400, .150), (.500, .100), (.590, .072), (1.990, .086), (2.070, .116), (4.740, .130)], .044, .500, None, (4.740, 5.316, .170, -.165, .165), (3.000, 4.700, -.090, -.235, .150), [(2.950, 4.660, .058, .185, .120), (2.950, 4.660, .058, .185, -.120)], 3.75, 0, .95, (.84, .56, -.52, 0, .26, .16),
  '88mm eighty eight krupp tiger german tank', "The gun of the Tiger I, and a close relative of the famous 88 flak. Nothing on the battlefield of 1942 wanted to be in front of it."),
 # 4.645 m overall, elevation: T-34-85 manual; 1150 kg, rate: losthistory.net
 Tank('zis53', '85 mm ZiS-S-53 Tank Gun', '85 mm ZiS-S-53', 1150, 350, 250, -5, 22, 25, 8, .10, 2600, 5000, S75, '85x629RAPBullet; 85x629RHEBullet', 12, 1.6, 'big75', 1800,
  [(0, .070), (.090, .070), (.098, .060), (2.300, .086), (2.800, .094), (2.803, .128), (4.080, .134)], .0425, None, None, (4.080, 4.645, .185, -.175, .165), (3.300, 4.150, -.110, -.230, .130), [(3.180, 4.500, .058, .190, .075), (3.180, 4.500, .058, .190, -.075)], 3.42, 0, .92, (.78, .56, -.52, 18, .24, .22),
  '85mm soviet russian t34 t3485 su85 grabin tank', "The gun that gave the T-34 its reach back in 1944. It started life as an anti-aircraft gun, moved into a new, bigger turret and stayed in service somewhere for the next sixty years."),
 # 15.5 feet without the brake: Wikipedia; brake and outline after the M26's section drawing (TM 9-735); elevation, turning: afvdatabase.com
 Tank('m3_90', '90 mm Gun M3', '90 mm M3', 1100, 450, 280, -10, 20, 24, 8, .08, 2900, 6000, S75, '90x600RAPBullet; 90x600RHEBullet', 10, 1.7, 'big75', 1780,
  [(0, .110), (.050, .130), (.340, .130), (.424, .070), (3.000, .100), (3.003, .125), (4.600, .140)], .045, .340, None, (4.600, 5.130, .180, -.185, .170), (3.200, 4.560, -.110, -.250, .150), [(3.000, 4.560, .060, .190, .090), (3.000, 4.560, .060, .190, -.090)], 3.60, 0, .95, (.80, .56, -.52, 12, .26, .24),
  '90mm american pershing m26 m36 jackson tank', "The gun of the Pershing, made from an anti-aircraft gun like nearly all the good ones. It came to Europe in time for the last few weeks and had the last word there."),
 # 66.7 calibers, 5.75 m overall, elevation of the Centurion: Wikipedia; early barrel without a bore evacuator
 Tank('qf20pdr', 'Ordnance QF 20-pounder', '20-pounder', 1300, 450, 280, -10, 18, 24, 8, .07, 3200, 6000, S75, '84x618RAPBullet; 84x618RAPDSBullet; 84x618RHEBullet', 10, 1.7, 'big75', 1920,
  [(0, .082), (.180, .082), (.190, .062), (3.300, .092), (3.600, .110), (3.603, .125), (5.220, .138)], .042, None, None, (5.220, 5.750, .175, -.180, .165), (3.900, 5.180, -.110, -.245, .145), [(3.700, 5.180, .056, -.200, .120), (3.700, 5.180, .056, -.200, -.120)], 4.20, 0, .95, (.80, .56, -.52, 14, .26, .18),
  '84mm twenty pounder centurion charioteer british tank', "The gun of the Centurion that went to Korea. Its sabot shot leaves the barrel at four times the speed of sound, which was a very rude surprise in 1950."),
 # shape after the Conqueror photo at tankmuseum.org. Not found: overall length and weight; both from the M58's 60 calibers, so estimates
 Tank('l1', '120 mm Gun L1', '120 mm L1', 2900, 900, 500, -8, 15, 24, 4, .06, 3800, 8000, S120, '120x864RAPDSBullet; 120x864RHESHBullet', 6, 2.2, 'big75', 2900,
  [(0, .122), (.170, .122), (.180, .094), (4.900, .160), (6.700, .205)], .060, None, (2.350, 3.150, .178), (6.700, 7.400, .270, -.270, .250), (5.000, 6.720, -.170, -.340, .210), [(4.850, 6.700, .075, .275, .130), (4.850, 6.700, .075, .275, -.130)], 5.55, 0, 1.15, (1.00, .70, -.66, 12, .32, .26),
  '120mm m58 conqueror m103 british american heavy tank royal ordnance', "The gun of the Conqueror, made from the American M58 of the M103. The shell and its charge are loaded separately, because nobody could lift both at once. It outranged everything on tracks in 1955."),
 # outline and trunnions measured off the drawing on weaponsystems.net, scaled to its 5.9 m barrel; 2588 kg, rate: losthistory.net
 Tank('d25ta', '122 mm D-25TA Tank Gun', '122 mm D-25TA', 2590, 850, 480, -5, 17, 15, 3, .08, 3200, 7000, S120, '122x785RAPBullet; 122x785RHEBullet', 6, 2.2, 'big75', 2750,
  [(0, .135), (.060, .155), (.400, .150), (.545, .092), (3.550, .120), (4.200, .150), (4.203, .180), (5.050, .185)], .061, .400, None, (5.050, 5.930, .230, -.225, .220), (4.300, 5.120, -.150, -.300, .180), [(4.150, 5.300, .070, .250, .110), (4.150, 5.300, .070, .250, -.110)], 4.62, 0, 1.10, (.96, .66, -.62, 20, .30, .30),
  '122mm soviet russian t10 is2 is3 petrov heavy tank', "The gun of the T-10, a close relative of the one that rode to Berlin on the IS-2. It fires slowly, but a 25 kg shell does not need to be right twice."),
]

RECT5, PPM5 = layout(GUNS4)
class S5(S4):                                           # shields and mantlets, on their own picture
    rects = RECT5
    @staticmethod
    def at(name, u, v): x, y, w, h = RECT5[name]; return (x+u*w)/SIZE_5, 1-(y+v*h)/SIZE_5

def build(g, out, empty_mount=None):
    """empty_mount: only the foot and the cheeks, under this name.
    turretBase > yawTransform (Bare: cheeks; Shield: the plates) > pitchTransform (Cowl: the gun; Mantlet: the plate that moves with it)."""
    H, P, n = g.H, g.P, 10; P_ = P; BX0, BX1, BT, BB, BW = g.breech; r_p = max(r for x, r in g.barrel if x <= P); thick = BW+.02; k = BW/.09                 # k = size of the gun's hardware
    root, mat = begin(empty_mount or g.id); mat.name = 'kerbach_tankguns'
    for i in mat.mumatprop.texture.properties: i.tex = i.tex.replace('kerbach_guns', 'kerbach_tankguns')
    shields = mat.copy(); shields.name = 'kerbach_tankshields'
    for i in shields.mumatprop.texture.properties: i.tex = i.tex.replace('kerbach_tankguns', 'kerbach_tankshields')
    SH, D_, Z = size(g)
    base = empty('turretBase', (0, 0, 0), 0, root); base.rotation_euler = (0, 0, math.pi); yaw = empty('yawTransform', (0, 0, 0), 0, base); pitch = empty('pitchTransform', (0, 0, H), 0, yaw)
    w_in = max(BW, max([abs(c[4])+c[2] for c in g.cyl]+[g.cradle[4] if g.cradle else 0]))+.012; cw = .010+.012*k; R = max(.17, w_in*1.75)                                              # inside of the cheeks, their half thickness, foot
    sweep = max(math.sin(math.radians(a))*(BX1-P) for a in (g.high,))+max(-BB, .1); floor = H-g.lift*0-min(H*.62, sweep+.02); post = max(.10, floor-.05)
    f = S4(0); upright(f, 't_cast', [(post, R*.62), (post*.3, R*.74), (0, R)], 10)
    rim = sorted({(round(q.x, 5), round(q.z, 5)) for q in f.v if abs(q.y) < 1e-5}, key=lambda q: math.atan2(q[1], q[0])); f.face([V((x, 0, z)) for x, z in rim], [f.at('black', .5+.45*x/R, .5+.45*z/R) for x, z in rim], V((0, -1, 0)))
    # what turns: a round table, two cheeks with the trunnions between them, handwheel and gunner's sight
    y = S4(0); W = w_in+2*cw; upright(y, 't_steel', [(post+.045, max(W*1.05, R*.8)), (post-.002, max(W*1.05, R*.8))], 10); top = post+.045; r_t = max(W*1.05, R*.8)
    y.face([V((r_t*math.cos(2*math.pi*j/10), top, r_t*math.sin(2*math.pi*j/10))) for j in range(10)], [y.at('castplate', .5+.45*math.cos(2*math.pi*j/10), .5+.45*math.sin(2*math.pi*j/10)) for j in range(10)], V((0, 1, 0)))
    c = min(r_t*.92, .20*H+.10*k)
    for q in (1, -1):
        E_ = [(-c, top), (c, top), (c*.55, H+.055*k), (-c*.55, H+.055*k)]; y.slab('paint', E_, cw, q*(w_in+cw), skip='blr', own=True)
        for z in (1, -1): y.face([y.p(x, q*(w_in+cw)+z*cw, u) for x, u in E_], [y.at('cheek', .5+z*.47*x/c, .98-.96*(u-top)/(H+.055*k-top)) for x, u in E_], V((z, 0, 0)))      # lettering reads right on both faces
        y.bar('iron', 0, q*(w_in+2*cw+.012*k), H, .042*k, .014*k, 8, 'r' if q > 0 else 'l')
    wx, wy, ws = c*.45, H-.16*k-.03, -(w_in+2*cw+.045); y.cap('castplate', wx, .075+.02*k, 8, wy, ws, False, .46); y.cap('castplate', wx-.012, .075+.02*k, 8, wy, ws, True, .46); y.tube('t_steel', [(wx-.012, .075+.02*k), (wx, .075+.02*k)], 8, wy, ws)      # handwheel
    y.bar('iron', wx-.03, ws+.022, wy, .016, .024, 6, '')
    # where the mantlet sits: as close as it can be without touching the shield at any elevation
    M_, v_ = mantlet(SH, Z); X = lambda up: -D_+SH.lean(up)
    def chord(u):
        """How far the shield leans back at this height from the bore, straight between the mantlet's rows as its plates are."""
        p, q = next((p, q) for p, q in zip(M_, M_[1:]) if u <= q[0]+1e-6); l0, l1 = SH.lean(p[0]+g.lift), SH.lean(q[0]+g.lift); return l0+(l1-l0)*(u-p[0])/(q[0]-p[0])
    def gap(F):
        """How far in front of the shield a mantlet that leans F times as much has to sit, and the widest gap that leaves."""
        n_ = -1.
        for a in span(math.radians(g.low), math.radians(g.high), 25):
            for u in span(Z.bot, Z.top, 61):
                x_, u_ = -D_+F*chord(u), u+g.lift; X_, U_ = x_*math.cos(a)+u_*math.sin(a), u_*math.cos(a)-x_*math.sin(a)
                if SH.sb < U_ < SH.st: n_ = max(n_, X_-X(U_))
        return n_+max((1-F)*chord(u) for u in span(Z.bot, Z.top, 13)), n_, F
    _, near, F_ = min(gap(q/10) for q in range(11)); lean = lambda u: F_*chord(u)
    mx = P_-D_-near-.016
    def behind(x0, u0, u1): return max([x0]+[mx+lean(u)+.010 for u in span(max(u0, Z.bot), min(u1, Z.top), 9)])        # cylinders and cradle end behind the mantlet
    # the gun
    m = S4(2*P); pts = g.barrel; b = g.brake
    if b:
        i = max(j for j, (x, _) in enumerate(pts) if x <= b); m.cap('disc', 0, pts[0][1], n, k=.21*pts[0][1]/g.bore); m.brake(pts[:i+1], n); m.tube('barrel', pts[i:], n)
    else: m.cap('disc', 0, pts[0][1], n, k=min(.5, .21*pts[0][1]/g.bore)); m.tube('barrel', pts, n)
    if g.swell: a, e, r = g.swell; r0 = next(q0[1] for q0, q1 in zip(pts, pts[1:]) if q0[0] <= a <= q1[0]); m.tube('cylinder', [(a-.05, r0*.98), (a, r), (e, r), (e+.05, r0*1.08)], n)
    m.crate('breech', 'breechtop', 'breechback', BX0, BX1, BB, BT, BW)
    if g.cradle: x0, x1, t, d, w = g.cradle; x0 = behind(x0, d, t); m.crate('cradle', 'castplate', 'castplate', x0, x1, d, t, w)
    for x0, x1, r, u, s_ in g.cyl:
        if x0 > .1: x0 = behind(x0, u-r, u+r)
        else: m.tube('cylinder', [(mx-.055, r*1.03), (mx-.02, r*1.35)], 8, u, s_)                                                                                                      # one that runs to the muzzle goes through, with a collar like the barrel's
        m.cap('steel', x0, r, 8, u, s_, k=.44); m.tube('cylinder', [(x0, r), (x1, r)], 8, u, s_); x1 < BX0-.01 and m.cap('steel', x1, r, 8, u, s_, False, .44)
    m.bar('steel', P, 0, -g.lift, .034*k, w_in, 8, '')                                                                                                                              # trunnions
    ring = .5*(BT-BB); gx = BX1+min(.30, .8*ring+.12)                                                                                                                                 # guard that keeps the crew clear of the recoil, breech lever, sight
    for q in (1, -1): m.blk('iron', BX1-.02, gx, -.018*k, .018*k, .006, q*(BW+.004), own=True)
    m.blk('iron', gx-.012, gx, -.018*k, .018*k, BW+.010, own=True); m.blk('black', BX1-.10*k, BX1-.07*k, BT-.01, BT+.075*k, .010, BW*.72, own=True, skip='b')
    sx = -(w_in+2*cw+.055); x0 = P-D_+.10+SH.bend(Z.half, sx)+max(0, SH.lean(.11+.02*k)); m.tube('barrel', [(x0, .020), (P+.10, .020), (P+.102, .028), (P+.26, .028)], 8, .11+.02*k-g.lift, sx); m.cap('steel', x0, .020, 8, .11+.02*k-g.lift, sx, k=.44); m.cap('black', P+.26, .028, 8, .11+.02*k-g.lift, sx, False, .44)
    m.blk('iron', P-.05, P-.02, .110+.02*k-g.lift, .125+.02*k-g.lift, (abs(sx)-BW*.5)/2, -(abs(sx)+BW*.5)/2, own=True)                                                                 # sight and its bracket
    # shield: fixed plates with an opening for the gun, and a mantlet that covers it at every elevation. The shapes are in tank_shields.py
    h = S5(0); X = lambda up: -D_+SH.lean(up); e_ = .006+.004*k; F, U = SH.pts(Z.half), SH.flat(Z.half); vt, um = max(q[1] for r in U for q in r), max(q[0] for r in U for q in r)
    uvs = lambda a, u: h.at(g.id, .5+.5*a/um, (vt-u)/(vt-min(q[1] for r in U for q in r))); inside = lambda q, u: h.at('inside', .5+.48*q/SH.w, .02+.96*(SH.st-u)/(SH.st-SH.sb)); edge = [h.at('edge', *q) for q in ((.02, .1), (.02, .9), (.5, .9), (.5, .1))]
    f_ = lambda P: h.p(-D_+P[2], P[0], H+P[1]); b_ = lambda P: h.p(-D_+P[2]+2*e_, P[0], H+P[1]); back = V((0, 0, -1)); front = V((0, 0, 1))
    def rim(P, Q, out): h.face([f_(P), b_(P), b_(Q), f_(Q)], edge, out)
    nr, nc = len(F), len(SH.cols); mir = lambda P, q: (q*P[0], P[1], P[2])
    for q in (1, -1):
        for i in range(nr-1):
            for j in range(nc-1):
                c4 = ((i, j), (i, j+1), (i+1, j+1), (i+1, j)); P = [mir(F[a_][b2], q) for a_, b2 in c4]; h.face([f_(p_) for p_ in P], [uvs(q*U[a_][b2][0], U[a_][b2][1]) for a_, b2 in c4], front); h.face([b_(p_) for p_ in P], [inside(p_[0], p_[1]) for p_ in P], back)
            rim(mir(F[i][-1], q), mir(F[i+1][-1], q), V((q, 0, 0)))
        for j in range(nc-1): rim(mir(F[-1][j], q), mir(F[-1][j+1], q), V((q*.3, 1, 0))); rim(mir(F[0][j], q), mir(F[0][j+1], q), V((q*.3, -1, 0)))
    hf = Z.half
    for lo, hi in ((SH.sb, Z.ob), (Z.ot, SH.st)):     # below and above the opening
        c5 = [lo]+[r[0] for r in SH.rows if lo < r[0] < hi]+[hi]
        for u0, u1 in zip(c5, c5[1:]):
            P = [(-hf, u0, SH.lean(u0)), (hf, u0, SH.lean(u0)), (hf, u1, SH.lean(u1)), (-hf, u1, SH.lean(u1))]; h.face([f_(p_) for p_ in P], [uvs(p_[0], SH.up(p_[1])) for p_ in P], front); h.face([b_(p_) for p_ in P], [inside(p_[0], p_[1]) for p_ in P], back)
        for u, o_ in ((lo, -1), (hi, 1)): rim((-hf, u, SH.lean(u)), (hf, u, SH.lean(u)), V((0, o_, 0)))
    for q in (1, -1): h.blk('edge', X(0)+SH.bend(hf, w_in+cw)+2*e_, -c*.4, H-.02*k, H+.02*k, .012*k, q*(w_in+cw), own=True, skip='fk')                                              # stays to the cheeks
    low_ = [(p_, D_-p_[2]) for r in F for p_ in r if H+p_[1] < top+.01]; assert all(math.hypot(p_[0], y_) > r_t+.005 or p_[0] > r_t for p_, y_ in low_), (g.id, 'the shield cuts into the table', low_, r_t)
    t = S5(2*P_);                                                                                                      # as close as it can be without touching the shield at any elevation
    bv, inn = SH.m['bevel'], SH.m['inner']; uvm = lambda q, v: t.at(g.id+'_m', .5+.5*q/Z.ho, (v_[-1]-v)/(v_[-1]-v_[0])); cs = ((-1, bv), (-inn, 0), (inn, 0), (1, bv)) if bv else ((-1, 0), (1, 0)); e4 = [t.at('edge', *q) for q in ((.02, .1), (.5, .1), (.5, .9), (.02, .9))]
    fr = lambda i, c_: t.p(mx+lean(M_[i][0])-M_[i][1]+min(c_[1], M_[i][1]-.015), c_[0]*M_[i][2], M_[i][0]); bk = lambda i, q: t.p(mx+lean(M_[i][0]), q*M_[i][2], M_[i][0])
    for i in range(len(M_)-1):
        for c0, c1 in zip(cs, cs[1:]): t.face([fr(i, c0), fr(i, c1), fr(i+1, c1), fr(i+1, c0)], [uvm(c_[0]*M_[a_][2], v_[a_]) for a_, c_ in ((i, c0), (i, c1), (i+1, c1), (i+1, c0))], front)
        t.face([bk(i, -1), bk(i, 1), bk(i+1, 1), bk(i+1, -1)], [t.at('inside', *q) for q in ((.55, .9), (.95, .9), (.95, .1), (.55, .1))], back)
        for q in (cs[0], cs[-1]): t.face([fr(i, q), bk(i, q[0]), bk(i+1, q[0]), fr(i+1, q)], e4, V((q[0], 0, 0)))
    for i, o_ in ((0, -1), (len(M_)-1, 1)): t.face([fr(i, c_) for c_ in cs]+[bk(i, 1), bk(i, -1)], [t.at('edge', .05+.4*(c_[0]+1)/2, .1) for c_ in cs]+[t.at('edge', .45, .9), t.at('edge', .05, .9)], V((0, o_, 0)))
    if SH.m['collar']:                                  # sleeve round the barrel
        i = next(i for i in range(1, len(M_)) if M_[i][0] >= 0); a = -M_[i-1][0]/(M_[i][0]-M_[i-1][0]); xf = mx+lean(0)-(M_[i-1][1]+(M_[i][1]-M_[i-1][1])*a); rb = next(q0[1]+(q1[1]-q0[1])*(xf-q0[0])/(q1[0]-q0[0]) for q0, q1 in zip(pts, pts[1:]) if q0[0] <= xf <= q1[0]); t.tube('edge', [(xf-.9*rb, rb*1.06), (xf+.01, rb*SH.m['collar'])], 8)
    P = P_
    O = []
    for s in (m, t): s.v = [q+V((0, g.lift, 0)) for q in s.v]
    for q, name, par in ((f, 'Core', base), (y, 'Bare', yaw), (m, 'Cowl', pitch), (h, 'Shield', yaw), (t, 'Mantlet', pitch)): O.append(q.make(name, shields if name in ('Shield', 'Mantlet') else mat, par, AIM))
    total = sum(len(o.data.polygons) for o in O); print('TOTAL', g.id, total); assert total <= 700, total
    box = lambda l, x0, x1, a0, a1, y0, y1: [AIM@V((r, q, l/2-x)) for r in (a0, a1) for q in (y0, y1) for x in (x0, x1)]; L = 2*P; l_ = g.lift
    hull(O[0], 'CoreHull1', [AIM@V((r*math.cos(math.pi/6*j), q, r*math.sin(math.pi/6*j))) for q, r in ((0, R), (post, R*.62)) for j in range(12)], 0); hull(O[1], 'BareHull1', box(0, -c, c, -W, W, post, H+.05*k), 0)
    r0 = max(r for x, r in pts[:-1]); hull(O[2], 'CowlHull1', box(L, 0, pts[-1][0]*.55, -r_p*.8, r_p*.8, l_-r_p*.8, l_+r_p*.8), L); hull(O[2], 'CowlHull2', box(L, pts[-1][0]*.55, BX1, -BW, BW, BB+l_, BT+l_), L)
    hull(O[3], 'ShieldHull1', box(0, -D_, -D_+.03, -SH.w*.75, SH.w*.75, H+SH.sb, H+SH.st*.8), 0)
    points(pitch, 0, y=l_, turn=0, L=L, eject=(BX1+.05, BB-.02))
    if empty_mount:
        for q in [pitch]+list(pitch.children_recursive)+[O[3]]+list(O[3].children_recursive): bpy.data.objects.remove(q)
        bpy.context.view_layer.update(); bpy.context.view_layer.objects.active = root; bpy.ops.export_object.ksp_mu(filepath=f'{out}/{empty_mount}.mu'); return      # no muzzle, so no flash
    export(root, f'{out}/{g.id}.mu')

NAMES = {S37: '37 mm', S57: '40-57 mm', S75: '75-102 mm', S120: '120-122 mm'}
def config4(g, here):
    t = open(f'{here}/anm2_turret.cfg').read()
    def put(key, v, n=1): nonlocal t; t, c = re.subn(rf'(?m)^(\s*{key} = ).*$', lambda m: m[1]+str(v), t); assert c == n, (g.id, key, c)
    t = t.replace('name = 50CalAmmo', 'name = '+g.ammo)
    for key, v in dict(mass=f'{(g.kg+g.mount)/1000:g}', model='KerbachEngineering/Parts/'+g.id, title=g.title, cost=g.cost, shortName=g.short, yawSpeedDPS=g.turn, pitchSpeedDPS=min(g.turn, 12), minPitch=g.low, maxPitch=g.high, roundsPerMinute=g.rpm, maxDeviation=g.spread,
        maxEffectiveDistance=g.effective, maxTargetingRange=g.range, bulletType=g.shells, ammoName=g.ammo, shellScale=g.case, heatPerShot=200, tracerInterval=1, fireSoundPath=f'KerbachEngineering/Sounds/gun_{g.sound}_shot', overheatSoundPath='BDArmory/Parts/50CalTurret/sounds/turretOverheat',
        oneShotSound='true\n\t\tshowReloadMeter = true', amount=g.ready, maxAmount=g.ready, tags=f'{g.tags} gun cannon turret weapon kerbach',
        description=f'{g.text} It turns all the way round, tips from {g.low} to {g.high} degrees, keeps {g.ready} rounds beside the gun and also draws from {NAMES[g.ammo]} ammunition boxes. Choose it with or without its shield.').items(): put(key, v)
    t = t.replace('kerbach_anm2_turret', 'kerbachTank_'+g.id); look = lambda name, shown, on, mass, colors: f"""		VARIANT
		{{
			name = {name}
			displayName = {shown}
			primaryColor = {colors[0]}
			secondaryColor = {colors[1]}
			mass = {mass}
			GAMEOBJECTS
			{{
				Shield = {on}
				Mantlet = {on}
			}}
		}}
"""
    v = '\tMODULE\n\t{\n\t\tname = ModulePartVariants\n\t\tbaseVariant = shield\n\t\tuseMultipleDragCubes = false\n'+look('shield', 'Gun Shield', 'true', g.shield/1000, ('#e8e8ea', '#26303a'))+look('bare', 'Bare', 'false', 0, ('#26303a', '#e8e8ea'))+'\t}\n'
    i = t.rindex('}'); return t[:i]+v+member(caliber=f'{g.bore*2000:g}', shells=', '.join(k for q in g.shells.split('; ') for k in [re.search(r'(HESH|APDS|HE|AP)Bullet', q)[1]]), boxes=NAMES[g.ammo], picture=GUNS4.index(g))+t[i:]

# The window that puts a gun on the mount (plugin/guns): the empty mount is the only one of these parts in the parts list, the guns are chosen on it.
MOUNT_LIKE = 'zis53'                                    # its size
def member(**values):
    return '\tMODULE\n\t{\n\t\tname = KerbachGunMount\n\t\tfamily = tank\n'+''.join(f'\t\t{k} = {v}\n' for k, v in values.items())+'\t\tpictures = KerbachEngineering/Parts/kerbach_tankmenu\n\t}\n'
def config_mount():
    t = config4(next(g for g in GUNS4 if g.id == MOUNT_LIKE), os.path.dirname(os.path.abspath(__file__))); t = t[:t.index('\tMODULE')]+member(empty='true').replace('\t\tpictures = KerbachEngineering/Parts/kerbach_tankmenu\n', '')+'}\n'
    words = sorted({w for g in GUNS4 for w in g.tags.split()})
    for key, v in dict(name='kerbachTank_mount', model='KerbachEngineering/Parts/tank_mount', title='Tank Gun Mount', mass=.25, cost=100, tags=' '.join(words)+' mount gun cannon turret weapon kerbach', description=f'One mount for {len(GUNS4)} tank and anti-tank guns, from the 37 mm of 1916 to the 122 mm of the T-10. Put it on your craft and its window asks which gun it should carry. To change the gun later, right-click it and press Choose gun, or use the gun button on the toolbar. Empty, it is a very sturdy place to rest your elbows.').items():
        t, c = re.subn(rf'(?m)^(\t+{key} = ).*$', lambda m: m[1]+str(v), t, count=1); assert c == 1, key
    return t

if __name__ == '__main__':                              # the .mu add-on can only be started once per run
    import subprocess
    if sys.argv[2:] == ['mount']: build(next(g for g in GUNS4 if g.id == MOUNT_LIKE), sys.argv[1], 'tank_mount'); open(f'{sys.argv[1]}/tank_mount.cfg', 'w').write(tagged(config_mount()))
    elif len(sys.argv) > 2: g = next(g for g in GUNS4 if g.id == sys.argv[2]); print('==', g.id); build(g, sys.argv[1]); open(f'{sys.argv[1]}/{g.id}.cfg', 'w').write(tagged(config4(g, os.path.dirname(os.path.abspath(__file__)))))
    else: [subprocess.run([sys.executable, __file__, sys.argv[1], i], check=True) for i in [g.id for g in GUNS4]+['mount']]
