"""Everything about the ammunition in one place. Cartridge and shell figures: Tony Williams, 'WWII Fighter Armament Effectiveness'.
Entries marked 'estimate' are not in that table. Rounds per box: every box has the same size, 200 rounds of .50 cal set the scale."""
from collections import namedtuple
Box = namedtuple('Box', 'id ammo title grams rounds big small stripe cost guns shells')      # grams = one complete cartridge; None = BDArmory's own ammo type
Shell = namedtuple('Shell', 'name label caliber speed mass tnt fire ap')                      # m/s, kg, kg of explosive, incendiary, penetration factor
BOXES = [
 Box('50cal', '50CalAmmo', '.50 cal', None, 200, 'KAL .50', '200 CARTRIDGES', (178, 52, 40), 80, 'every .50 cal and 12.7 mm gun: Browning AN/M2, MG 131, Berezin UBS and UBT, Ho-103 and Breda-SAFAT', [      # one box for all of them (User)
  Shell('50M8Bullet', '.50 M8 API', 12.7, 899, .042, 0, True, 1.1), Shell('50M2APBullet', '.50 M2 AP', 12.7, 866, .0459, 0, False, 1.2), Shell('50M1IncBullet', '.50 M1 Incendiary', 12.7, 911, .041, 0, True, .7),      # AN/M2: speeds from TM 9-225 (36 inch barrel), weights from the bullet drawings; penetration factors: estimate
  Shell('12.7x81APBullet', '12.7x81 AP', 12.7, 760, .0354, 0, False, 1), Shell('12.7x81HEBullet', '12.7x81 HE', 12.7, 770, .033, .00073, True, .6),      # Ho-103 and Breda
  Shell('13x64APBullet', '13x64B AP', 13, 710, .0385, 0, False, 1), Shell('13x64HEBullet', '13x64B HE', 13, 750, .034, .0012, True, .5), Shell('12.7x108APIBullet', '12.7x108 API', 12.7, 840, .048, 0, True, 1.1)]),      # MG 131; Berezin UBT
 Box('303', '303BritishAmmo', '.303 / 7.92 mm', 24, 800, 'KAL .303', '800 CARTRIDGES', (60, 104, 168), 60, 'every rifle caliber gun: Browning .303, Vickers, Lewis, LMG 08/15, Parabellum, MG 15, MG 17 and ShKAS', [      # one box for .303 and 7.92 mm; 24 g = .303 (7.92 mm: about 2 g more)
  Shell('303BallBullet', '.303 Mk VII Ball', 7.7, 744, .0113, 0, False, .8), Shell('303BuckinghamBullet', '.303 Buckingham Incendiary', 7.7, 744, .0097, 0, True, .5),      # Vickers and Lewis. Buckingham weight and speed, all four penetration factors: estimate
  Shell('7.92x57BallBullet', '7.92x57 S Ball', 7.92, 860, .010, 0, False, .8), Shell('7.92x57APBullet', '7.92x57 S.m.K. AP', 7.92, 800, .0115, 0, False, 1.1),      # LMG 08/15 (speed: The Vintage Aviator) and Parabellum. S.m.K. speed: estimate
  Shell('7.92x57IncBullet', '7.92x57 B Incendiary', 7.92, 885, .0101, 0, True, .6),      # MG 15 and MG 17. Speed: Wikipedia; weight: estimate
  Shell('7.62x54BallBullet', '7.62x54R Ball', 7.62, 825, .0096, 0, False, .8), Shell('7.62x54APIBullet', '7.62x54R B-32 API', 7.62, 815, .0100, 0, True, 1.1),      # ShKAS. Weights and speeds: estimate
  Shell('303APBullet', '.303 AP', 7.7, 762, .0113, 0, False, 1), Shell('303IncBullet', '.303 Incendiary', 7.7, 747, .0098, 0, True, .7)]),
 Box('20mm', '20mmWW2Ammo', '20 mm', 210, 120, 'KAL 20MM', '120 SHELLS', (226, 190, 44), 120, 'all our 20 mm guns: Hispano, MG 151/20, ShVAK, Type 99, M39 and the M24 of the B-36 turret', [      # one ammo for every 20 mm gun (User); 210 g = average of their real cartridges (257, 205, 183, 200)
  Shell('20x110APBullet', '20x110 AP', 20, 860, .130, 0, False, 1), Shell('20x110HEBullet', '20x110 HE-I', 20, 860, .130, .0104, True, .5),              # Hispano. AP: estimate, weight of the HE shell
  Shell('20x82APIBullet', '20x82 API', 20, 705, .117, 0, True, 1), Shell('20x82HEBullet', '20x82 HE', 20, 705, .115, .0037, False, .5), Shell('20x82MineBullet', '20x82 Mine Shell', 20, 805, .092, .0202, False, .3),      # MG 151/20
  Shell('20x99APIBullet', '20x99R API', 20, 750, .096, 0, True, 1), Shell('20x99HEBullet', '20x99R HE-I', 20, 790, .095, .0057, True, .5),              # ShVAK
  Shell('20x102APIBullet', '20x102 M53 API', 20, 1030, .101, 0, True, 1.1), Shell('20x102HEBullet', '20x102 M56 HE-I', 20, 1030, .102, .0107, True, .5),      # M39: 101 g and 1030 m/s from Gustin's tables; filling: estimate
  Shell('20x72APBullet', '20x72 AP', 20, 600, .128, 0, False, 1), Shell('20x72HEBullet', '20x72 HE', 20, 600, .128, .0077, False, .5)]),                 # Type 99. AP: estimate, weight of the HE shell
 Box('23x152', '23x152Ammo', '23x152 mm', None, 45, 'KAL 23MM', '45 SHELLS', (92, 150, 66), 140, 'the VYa-23', [
  Shell('23x152APIBullet', '23x152 API', 23, 905, .200, 0, True, 1), Shell('23x152HEBullet', '23x152 HE-I', 23, 905, .200, .014, True, .5)]),
 Box('30x90', '30x90Ammo', '30 mm', 480, 55, 'KAL 30MM', '55 SHELLS', (28, 28, 28), 160, 'every 30 mm gun: MK 108, ADEN and NR-30', [      # one ammo for all of them, like the 20 mm box
  Shell('30x113APBullet', '30x113B AP', 30, 790, .220, 0, False, 1.1), Shell('30x113HEBullet', '30x113B HE', 30, 790, .220, .045, True, .4),      # ADEN: 220 g and 790 m/s from Gustin's tables; filling: estimate
  Shell('30x155APBullet', '30x155B AP', 30, 780, .410, 0, False, 1.1), Shell('30x155HEBullet', '30x155B HE-I', 30, 780, .410, .040, True, .5),      # NR-30: speed from Wikipedia; weight and filling: estimate
  Shell('30x90MineBullet', '30x90 Mine Shell', 30, 505, .330, .0825, False, .3)]),
 Box('37x145', '37x145Ammo', '37x145 mm', 900, 20, 'KAL 37MM', '20 SHELLS', (122, 74, 160), 180, 'the M4 cannon and the 37 mm M1916, M6 and Pak 36', [
  Shell('37x145APBullet', '37x145 AP', 37, 556, .753, 0, False, 1), Shell('37x145HEBullet', '37x145 HE', 37, 610, .608, .045, False, .5),                 # M4. AP (M80 shot): estimate
  Shell('37x94RAPBullet', '37x94R AP', 37, 401, .45, 0, False, 1), Shell('37x94RHEBullet', '37x94R HE', 37, 389, .56, .027, False, .5),                   # M1916: FM 23-75 (HE speed), Wikipedia and War Thunder wiki (weights)
  Shell('37x223RAPBullet', '37x223R AP', 37, 884, .87, 0, False, 1), Shell('37x223RHEBullet', '37x223R HE', 37, 792, .73, .039, False, .5),               # M6: M74 shot, M63 shell
  Shell('37x249RAPBullet', '37x249R AP', 37, 745, .685, 0, False, 1), Shell('37x249RHEBullet', '37x249R HE', 37, 745, .625, .044, False, .5)]),            # Pak 36. HE: estimate
 Box('57mm', '57mmWW2Ammo', '40-57 mm', 3400, 8, 'KAL 57MM', '8 SHELLS', (62, 150, 150), 190, 'the Vickers S 40 mm, Molins 57 mm, NS-45 and Ho-401 cannons and the 2-pounder, 3-pounder, 45 mm 20-K and 5 cm KwK 38', [      # one ammo for every big gun below 75 mm; 3.4 kg = average of the complete rounds, estimate
  Shell('57x441RAPBullet', '57x441R AP', 57, 831, 3.2, 0, False, 1.1), Shell('57x441RHEBullet', '57x441R HE', 57, 820, 2.72, .45, False, .5),            # Molins (six-pounder). HE speed and filling: estimate
  Shell('40x158RAPBullet', '40x158R AP', 40, 570, 1.36, 0, False, 1.1), Shell('40x158RHEBullet', '40x158R HE', 40, 600, 1.13, .070, False, .5),      # Vickers S: the 3 lb shot at 570 m/s. HE shell: estimate
  Shell('45x186APBullet', '45x186 AP', 45, 850, 1.065, 0, False, 1), Shell('45x186HEBullet', '45x186 HE', 45, 850, 1.065, .052, True, .5),              # NS-45. AP: estimate, weight and speed of the HE shell; filling: estimate
  Shell('57x121RHEATBullet', '57x121R HEAT', 57, 495, 1.5, .16, False, 1), Shell('57x121RHEBullet', '57x121R HE', 57, 495, 1.5, .16, False, .5),       # Ho-401. Filling: estimate
  Shell('40x304RAPBullet', '2-pounder AP', 40, 792, 1.08, 0, False, 1), Shell('40x304RHEBullet', '2-pounder HE', 40, 792, .86, .085, False, .5),          # QF 2-pounder (Wikipedia)
  Shell('47x351RAPBullet', '3-pounder AP', 47, 560, 1.47, 0, False, 1), Shell('47x351RHEBullet', '3-pounder HE', 47, 560, 1.47, .10, False, .5),          # QF 3-pounder Mk II. HE: estimate, weight and speed of the AP shell
  Shell('45x310RAPBullet', '45x310R AP', 45, 760, 1.43, 0, False, 1), Shell('45x310RHEBullet', '45x310R HE', 45, 335, 2.14, .118, False, .5),              # 20-K: BR-240, O-240
  Shell('50x289RAPBullet', '50x289R AP', 50, 685, 2.06, 0, False, 1), Shell('50x289RHEBullet', '50x289R HE', 50, 550, 1.82, .17, False, .5)]),            # KwK 38: Pzgr. 39, Sprgr. 38 (HE: estimate)
 Box('75mm', '75mmWW2Ammo', '75-102 mm', 13000, 4, 'KAL 75MM', '4 SHELLS', (236, 236, 230), 220, 'the T13E1 75 mm, BK 7,5 and Ansaldo 102 mm cannons and the 76 mm F-34, 20-pounder, 85 mm ZiS-S-53, 8.8 cm KwK 36 and 90 mm M3', [      # 13 kg = average of the complete rounds, estimate
  Shell('75x350RAPBullet', '75x350R AP', 75, 619, 6.79, 0, False, 1), Shell('75x350RHEBullet', '75x350R HE', 75, 588, 6.67, .67, False, .4),            # T13E1: the M61 and M48 shells of the Sherman's 75 mm
  Shell('75x714RAPBullet', '75x714R AP', 75, 790, 6.8, 0, False, 1.1), Shell('75x714RHEBullet', '75x714R HE', 75, 550, 5.74, .68, False, .4),           # BK 7,5: Pzgr. 39 and Sprgr. 34 of the Pak 40
  Shell('102x649RAPBullet', '102 mm AP', 102, 700, 13.75, 0, False, 1), Shell('102x649RHEBullet', '102 mm HE', 102, 700, 13.75, 1.1, False, .4),      # Ansaldo naval gun. Speed and filling: estimate
  Shell('76x385RAPBullet', '76x385R AP', 76.2, 655, 6.3, 0, False, 1), Shell('76x385RHEBullet', '76x385R HE', 76.2, 680, 6.2, .621, False, .4),           # F-34: BR-350A, OF-350
  Shell('85x629RAPBullet', '85x629R AP', 85, 792, 9.2, 0, False, 1), Shell('85x629RHEBullet', '85x629R HE', 85, 785, 9.54, .741, False, .4),               # ZiS-S-53: BR-365, O-365K
  Shell('88x571RAPBullet', '88x571R AP', 88, 773, 10.2, 0, False, 1.1), Shell('88x571RHEBullet', '88x571R HE', 88, 820, 9.0, .87, False, .4),              # KwK 36: Pzgr. 39; Sprgr.: estimate
  Shell('90x600RAPBullet', '90x600R AP', 90, 814, 10.94, 0, False, 1), Shell('90x600RHEBullet', '90x600R HE', 90, 823, 10.55, 1.21, False, .4),            # M3: M82, M71
  Shell('84x618RAPBullet', '20-pounder AP', 84, 1020, 9.1, 0, False, 1), Shell('84x618RAPDSBullet', '20-pounder APDS', 50, 1430, 3.22, 0, False, 1), Shell('84x618RHEBullet', '20-pounder HE', 84, 600, 7.5, 1.13, False, .4)]),      # APDS: caliber of the core, estimate
 Box('120mm', '120mmTankAmmo', '120-122 mm', 38000, 2, 'KAL 120MM', '2 SHELLS', (214, 118, 38), 280, 'the 120 mm L1 and 122 mm D-25TA tank guns', [      # 38 kg = average of shell and charge, estimate
  Shell('120x864RAPDSBullet', '120 mm APDS', 65, 1493, 6.37, 0, False, 1), Shell('120x864RHESHBullet', '120 mm HESH', 120, 792, 15.87, 3.97, False, .6),   # L1. War Thunder wiki; APDS: caliber of the core, estimate
  Shell('122x785RAPBullet', '122x785R AP', 122, 795, 25, 0, False, 1), Shell('122x785RHEBullet', '122x785R HE', 122, 795, 25, 3.6, False, .4)]),            # D-25TA: BR-471, OF-471
]
