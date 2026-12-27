"""Everything about the ammunition in one place. Cartridge and shell figures: Tony Williams, 'WWII Fighter Armament Effectiveness'.
Entries marked 'estimate' are not in that table. Rounds per box: every box has the same size, 200 rounds of .50 cal set the scale."""
from collections import namedtuple
Box = namedtuple('Box', 'id ammo title grams rounds big small stripe cost guns shells')      # grams = one complete cartridge; None = BDArmory's own ammo type
Shell = namedtuple('Shell', 'name label caliber speed mass tnt fire ap')                      # m/s, kg, kg of explosive, incendiary, penetration factor
BOXES = [
 Box('50cal', '50CalAmmo', '.50 cal', None, 200, 'KAL .50', '200 CARTRIDGES', (178, 52, 40), 80, 'the Browning AN/M2 and every other .50 cal gun', []),        # shells: BDArmory's 12.7mm ones
 Box('303', '303BritishAmmo', '.303 British', 24, 800, 'KAL .303', '800 CARTRIDGES', (60, 104, 168), 60, 'the Browning .303', [
  Shell('303APBullet', '.303 AP', 7.7, 762, .0113, 0, False, 1), Shell('303IncBullet', '.303 Incendiary', 7.7, 747, .0098, 0, True, .7)]),
 Box('127x81', '12.7x81Ammo', '12.7x81 mm', 82, 250, 'KAL 12.7MM', '250 CARTRIDGES', (214, 120, 36), 80, 'the Ho-103 and the Breda-SAFAT', [
  Shell('12.7x81APBullet', '12.7x81 AP', 12.7, 760, .0354, 0, False, 1), Shell('12.7x81HEBullet', '12.7x81 HE', 12.7, 770, .033, .00073, True, .6)]),
 Box('20x110', '20x110Ammo', '20x110 mm Hispano', 257, 100, 'KAL 20MM', 'HISPANO  100 SHELLS', (214, 206, 190), 120, 'the Hispano Mk II', [
  Shell('20x110APBullet', '20x110 AP', 20, 860, .130, 0, False, 1), Shell('20x110HEBullet', '20x110 HE-I', 20, 860, .130, .0104, True, .5)]),              # AP: estimate, weight of the HE shell
 Box('20x82', '20x82Ammo', '20x82 mm Mauser', 205, 120, 'KAL 20MM', 'MG 151  120 SHELLS', (226, 190, 44), 120, 'the MG 151/20', [
  Shell('20x82APIBullet', '20x82 API', 20, 720, .117, 0, True, 1), Shell('20x82HEBullet', '20x82 HE', 20, 720, .115, .0037, False, .5), Shell('20x82MineBullet', '20x82 Mine Shell', 20, 800, .092, .0202, False, .3)]),
 Box('20x99', '20x99Ammo', '20x99R mm ShVAK', 183, 120, 'KAL 20MM', 'SHVAK  120 SHELLS', (136, 40, 92), 120, 'the ShVAK', [
  Shell('20x99APIBullet', '20x99R API', 20, 750, .096, 0, True, 1), Shell('20x99HEBullet', '20x99R HE-I', 20, 790, .095, .0057, True, .5)]),
 Box('20x72', '20x72Ammo', '20x72 mm Type 99', 200, 160, 'KAL 20MM', 'TYPE 99  160 SHELLS', (72, 150, 146), 120, 'the Type 99 Model 1', [
  Shell('20x72APBullet', '20x72 AP', 20, 600, .128, 0, False, 1), Shell('20x72HEBullet', '20x72 HE', 20, 600, .128, .0077, False, .5)]),                     # AP: estimate, weight of the HE shell
 Box('23x152', '23x152Ammo', '23x152 mm', None, 45, 'KAL 23MM', '45 SHELLS', (92, 150, 66), 140, 'the VYa-23', [
  Shell('23x152APIBullet', '23x152 API', 23, 880, .200, 0, True, 1), Shell('23x152HEBullet', '23x152 HE-I', 23, 880, .200, .014, True, .5)]),
 Box('30x90', '30x90Ammo', '30x90 mm', 480, 55, 'KAL 30MM', '55 SHELLS', (28, 28, 28), 160, 'the MK 108', [
  Shell('30x90MineBullet', '30x90 Mine Shell', 30, 505, .330, .0825, False, .3)]),
 Box('37x145', '37x145Ammo', '37x145 mm', 900, 20, 'KAL 37MM', '20 SHELLS', (122, 74, 160), 180, 'the M4 cannon', [
  Shell('37x145APBullet', '37x145 AP', 37, 556, .753, 0, False, 1), Shell('37x145HEBullet', '37x145 HE', 37, 610, .608, .045, False, .5)]),                 # AP (M80 shot): estimate
]
