# Aircraft gun and turret weights, 7.5 to 60 mm, 1914 to 1955

Real figures and tested formulas for the gun and turret designer in a Kerbal Space Program part mod. Written December 30, 2026. It stands alone: no other file is needed to use it.

## 1. The short answer

**The finished guns are mostly right. The designer's big guns, big turrets and turning speeds are not.**

| What the game uses | Real or best estimate | Verdict | Use instead |
|---|---|---|---|
| One 60 mm gun, 1,300 to 1,600 kg | High velocity about 540 kg E (400 to 720). Low velocity about 170 kg E (135 to 275) | **2.4 to 3 times too heavy** at high velocity, about 8 to 9 times at low velocity | `4.8 x sqrt(E) + 0.33 x E`, E = muzzle energy in kJ |
| Dome turret, two 60 mm guns, nearly 10,000 kg | High velocity about 4,100 kg E loaded (3,000 to 5,300). Low velocity about 1,900 kg E (1,300 to 2,800) | **about 2.5 times too heavy** at high velocity, about 5 times at low velocity | Section 6.3 plus guns, ammunition and gunner |
| Turret structure, 130 x D^2.5 | Real 1 m turrets weigh 125 to 460 kg without guns (section 4); the rule gives 119 to 153 kg | **Too light at 1 m (by 5 to 69%), and it grows too fast with size.** Two unbuilt designs above 2.4 m came to 660 and about 640 kg; the rule gives 2,100 and 1,200 | `70 D^2 + 1.5 x guns + 70 (gunner inside) + 180 x armor x D^2` |
| 60 mm dome turns at 3 deg/s electric, 7 hydraulic | A twin 57 mm armored turret of 1955 turned at [36 deg/s P][1]; twin 40 mm naval mounts of 6 tonnes at [30 P][2] | **Far too slow:** a third to a seventh of the formula at 4 kW, a quarter to a twelfth of the real mounts | 20 deg/s with 4 kW, 35 with 8 kW, either drive (section 6.4) |
| Hydraulic drive, 30% fewer hit points | One wartime statistic ([P][3]) supports a penalty, only for turrets fed by pipes from the engines | **Fair for one kind, too harsh for the other** | 30% for engine-fed, 10% for a turret with its own pump. Better: the drive stops |
| NS-45, 170 kg | [152 kg P][4]; Gustin gives [170 P][5] | Probably 11% too heavy; the sources disagree | 153 kg |
| Molins 57 mm, 816 kg | [487 kg P][6] gun, [635 kg P][6] with autoloader | 816 kg is the whole installation with ammunition and support beam | 487 kg if the other guns are bare guns |
| T13E1 75 mm, 300 kg | No weight found. The tank gun made from it weighs [186 kg P][7] | Not confirmed; 300 kg may include a mount | 186 kg bare, estimated |

**How far to trust it.** The gun formula was fitted to 83 guns up to 47 mm. 72% of them come out within 25%. It was then tried on six guns of 50 to 57 mm it had never seen: the errors were Molins 6-pdr 7 cwt Class M Mk I -6%, BK 5 -8%, MK 214 A -31%, MK 112 -46%, N-57 +36%, Ho-401 -16%. Real 60 mm automatic aircraft guns do not exist in the sources, so the 60 mm weights are extrapolated and need the ranges given. **The turret formula is much weaker:** it rests on 15 turrets, all between 0.8 and 1.2 m, so everything above 1.2 m is extrapolation, good to perhaps 50%.

**Biggest gaps:** no weight was found for the Scarff ring, for any German or Japanese turret, or for any Soviet turret except the Il-28 tail mount.

### How to read the tables

- Every figure is a link to its source. The letter after it says what it is: **M** measured (weighed or tested), **P** published (a manual, book or site states it), **E** estimated (worked out or judged, by the source or by me).
- Where sources disagree, both figures are shown, split by a slash. "not found" means that no source was found that states it.
- **Bare** is the gun with its barrel and built-in springs. **With** is the gun plus a feed, drum, mount, recoil gear or ammunition, and the cell says which. Many sources say only "weight"; those are under Bare unless the figure plainly holds more.
- Many P figures come from Wikipedia, enthusiast sites and forum posts that quote books, not from manuals. The link shows which. Such sites often copy each other, so two links are not always two witnesses.
- Era, operating principle and cartridge names were labeled from general knowledge and not checked one by one.

## 2. The mod's finished guns, checked like for like

| Gun | Game, kg | Bare, kg | With what, kg | Verdict |
|---|---|---|---|---|
| Browning .303 | 10 | [10 P][5] / [10.4 P][8] | not found | right |
| MG 131 | 17 | [17 P][5] / [16.6 P][9] / [18.1 P][10] | [19.5 P][11] gun WITH electric charger; [18.1 P][12] gun and feed (Chinn's table) | right; 19.5 kg with its electric charger |
| Berezin UBT | 21 | [21.4 P][13] | not found | right for the turret version |
| Ho-103 | 23 | [23.4 M][14] / [23 P][5] | not found | right; US testers weighed captured guns at 51.5 lb |
| Type 99 Model 1 | 24 | [26 P][5] / [23 P][15] | not found | within 1 to 2 kg, without drum |
| Breda-SAFAT 12.7 | 29 | [29 P][5] | not found | right; the 7.7 mm version is 12 to 12.5 kg |
| ShVAK | 40 | [42 P][5] / [40 P][16] / [44.5 P][16] | not found | right for the wing gun; turret 42, engine-mounted or synchronized 44.5 |
| MG 151/20 | 42 | [42 P][5] / [42.7 P][17] | [42.4 P][10] including electrical control | right |
| Hispano Mk II | 50 | [50 P][5] | not found | right without feed or recoil adapter; about 63 kg with both |
| MK 108 | 60 | [60 P][5] / [58 P][18] / [63 P][19] | [61.2 P][12] weight of gun and feed; [120 P][10] 'weight', contents not specified, far from the others | right |
| VYa-23 | 68 | [66 P][20] / [68 P][21] / [62.8 P][21] | not found | about 2 kg high; most sources say 66 |
| M4 37 mm | 96 | [97 P][22] / [142 P][23] | [184 P][23] early (1935) model WITH loaded 15-round magazine | right without magazine: 213 lb in two US handbooks. The empty 30-round magazine adds 15.9 kg |
| Ho-401 57 mm | 150 | [150 P][5] | not found | one source, says only "weight" |
| NS-45 | 170 | [152 P][4] / [170 P][5] | not found | sources disagree; use 153 |
| T13E1 75 mm | 300 | [186 E][7] | not found | no source; the related M6 tank gun is 186 kg |
| Molins 57 mm | 816 | [487 P][6] | [635 P][6] gun WITH autoloader, no ammo stated; [816 P][24] six-pounder WITH ammunition and supporting bar | whole installation, not the gun |
| BK 7,5 | 1000 | not found | [1,000 P][25] weight; content not stated; [1,200 P][26] gun plus feeder | contents not stated; 1,200 kg with feeder; barrel alone 450 kg |

The list mixes bare guns (nearly all) with complete installations (Molins, BK 7,5, perhaps T13E1). If the game adds feed and mount weight separately, those three are counted twice.

## 3. Part 1: guns

116 aircraft guns of up to 60 mm with at least one weight. "Formula" is the gun formula of section 6.1 against the weight in brackets, which is the one used for the fit where sources disagree.

### 7.5 to 9 mm

| Gun, country, era, principle | Cartridge | Cartridge kg | Shell kg | m/s | rounds/min | Bare kg | With what, kg | Barrel m | Barrel kg | Length m | Recoil kN | Formula kg (weight used), error |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| **Darne aircraft gun (Mle 1929/1933)**, France, interwar, gas | 7.5x54 | not found | [0.0092 P][5] | [830 P][5] | [1,100 P][5] / [1,200 P][5] | [7.8 P][5] | [8.39 P][12] gun and feed (Chinn's table) | not found | not found | not found | not found | 9.59 (7.8) **+23%** |
| **MAC 1934**, France, WWII, gas | 7.5x54 | not found | [0.0092 P][5] | [830 P][5] | [1,200 P][5] / [1,500 P][5] | [8.5 P][5] | not found | not found | not found | not found | not found | 9.59 (8.5) **+13%** |
| **Marlin M1917/18 aircraft**, USA, WWI, gas | .30-06 (7.62x63) | not found | 0.0097 E, assumed | [838 P][12] | [680 P][27] / [600 P][12] | [9.98 P][27] | [9.98 P][12] gun and feed (Chinn's table) | not found | not found | not found | not found | 9.99 (9.98) **+0%** |
| **Browning .30 aircraft Model 1918**, USA, interwar, recoil | .30-06 (7.62x63) | not found | 0.0097 E, assumed | [838 P][12] | [1,100 P][12] / [1,300 P][12] | not found | [13.8 P][12] gun and feed (Chinn's table) | not found | not found | not found | not found | no test: no bare weight |
| **Browning .30 AN-M2 aircraft, fixed**, USA, WWII, recoil | .30-06 (7.62x63) | not found | [0.0105 P][5] | [870 P][5] | [1,000 P][28] / [1,350 P][28] | [9.75 P][28] / [9.07 P][29] / [10.4 P][5] | not found | [0.607 P][28] | [1.73 P][28] | [1.01 P][28] | not found | 10.9 (9.75) **+12%** |
| **Browning .30 AN-M2 aircraft, flexible**, USA, WWII, recoil | .30-06 (7.62x63) | not found | 0.0105 E, assumed | not found | [1,000 P][28] / [1,350 P][28] | [10.4 P][28] | not found | [0.607 P][28] | [1.73 P][28] | [1.01 P][28] | not found | 10.2 (10.4) **-2%** |
| **ShKAS turret**, USSR, WWII, gas | 7.62x54R | not found | [0.0096 P][30] | [825 P][30] | [1,800 P][30] | [10.5 P][30] | not found | not found | not found | not found | not found | 9.75 (10.5) **-7%** |
| **ShKAS wing**, USSR, WWII, gas | 7.62x54R | not found | [0.0096 P][30] / [0.0109 P][5] | [825 P][30] / [870 P][5] | [1,800 P][5] | [9.8 P][30] / [10.6 P][5] | not found | not found | not found | not found | not found | 10.4 (10.2) **+2%** |
| **ShKAS synchronized**, USSR, WWII, gas | 7.62x54R | not found | 0.0096 E, assumed | [850 P][30] | [1,650 P][30] | [11.1 P][30] | not found | not found | not found | not found | not found | 10.1 (11.1) **-9%** |
| **Vickers .303 aircraft (air-cooled, louvred jacket)**, UK, WWI, recoil | .303 (7.7x56R) | [0.024 P][31] | 0.0106 E, assumed | [744 P][8] | [850 P][8] | [12.7 P][8] | not found | not found | not found | not found | not found | 9.19 (12.7) **-28%** |
| **Lewis aircraft gun, stripped (US handbook 1918 / Mk III)**, UK/USA, WWI, gas | .303 (7.7x56R) or .30-06 | [0.024 P][31] | 0.0106 E, assumed | [747 P][8] | [600 P][27] / [700 P][8] | [8.16 P][27] / [7.71 P][8] | [7.71 P][32] Lewis Mk III, source says WITH 97-round magazine | not found | not found | not found | not found | 9.23 (8.2) **+13%** |
| **Beardmore-Farquhar .303**, UK, interwar, gas | .303 (7.7x56R) | not found | not found | [740 P][12] | [500 P][12] | not found | [7.37 P][12] gun and feed (Chinn's table) | not found | not found | not found | not found | no test: no shell weight, bare weight |
| **Type 89 fixed 7.7 mm (Army, Vickers copy)**, Japan, WWII, recoil | 7.7x58SR | not found | [0.0105 P][5] | [810 P][5] | [900 P][5] | [12.7 P][5] | not found | not found | not found | not found | not found | 10 (12.7) **-21%** |
| **Type 89 flexible twin 7.7 mm (Army)**, Japan, WWII, gas | 7.7x58SR | not found | [0.0105 P][5] | [810 P][5] | [1,500 P][5] | [28 P][5] | not found | not found | not found | not found | not found | 10 (28) **-64%** not in fit: twin gun |
| **Type 92 flexible 7.7 mm (Navy, Lewis copy)**, Japan, WWII, gas | 7.7x56R | not found | [0.0106 P][5] | [750 P][5] | [600 P][5] | [8.5 P][5] | not found | [0.666 P][33] | not found | [0.98 P][33] | not found | 9.27 (8.5) **+9%** |
| **Vickers K (VGO / Class K)**, UK, WWII, gas | .303 (7.7x56R) | [0.024 P][31] | 0.0106 E, assumed | [732 P][8] / [760 P][34] | [950 P][8] / [1,200 P][34] | [9.5 P][35] / [9.07 P][8] | [13.4 P][34] 'weight'; probably with magazine; [14.3 P][12] gun and feed (Chinn's table) | [0.529 P][34] | not found | [1.02 P][35] / [0.94 P][34] | not found | 9.21 (9.3) **-1%** |
| **Breda-SAFAT 7.7**, Italy, WWII, recoil | .303 (7.7x56R) | [0.024 P][31] | [0.0106 P][5] | [730 P][5] | [800 P][5] / [900 P][5] | [12.5 P][5] / [12 P][36] | [12.7 P][12] gun and feed (Chinn's table) | [0.66 P][36] | not found | [1.08 P][36] | not found | 9 (12.2) **-27%** |
| **Browning .303 Mk II**, UK, WWII, recoil | .303 (7.7x56R) | [0.024 P][31] | [0.0106 P][5] | [750 P][5] | [1,150 P][5] | [10 P][5] / [10.4 P][8] | not found | not found | not found | not found | not found | 9.27 (10) **-7%** |
| **Type 97 fixed 7.7 mm (Navy, Vickers type)**, Japan, WWII, recoil | 7.7x56R | not found | [0.0106 P][5] | [750 P][5] | [900 P][5] | [11.8 P][5] | not found | not found | not found | not found | not found | 9.27 (11.8) **-21%** |
| **Parabellum MG 14**, Germany, WWI, recoil | 7.92x57 | not found | 0.0108 E, assumed | [900 P][12] | [700 P][12] | [9.5 P][37] | [9.98 P][12] gun and feed (Chinn's table) | [0.7 P][37] | not found | [1.22 P][37] | not found | 11.5 (9.5) **+21%** |
| **Gast twin-barrel Model 1918**, Germany, WWI, manual/other | 7.92x57 | not found | not found | [884 P][12] | [1,600 P][12] / [1,800 P][12] | not found | [27.2 P][12] gun and feed (Chinn's table) | not found | not found | not found | not found | no test: twin gun |
| **MG 15**, Germany, WWII, recoil | 7.92x57 | [0.024 P][31] | 0.0108 E, assumed | [914 P][10] | [1,000 P][10] | [7.14 P][10] | [12.5 P][12] gun and feed (Chinn's table) | not found | not found | [1.07 P][10] | not found | 11.7 (7.1) **+65%** |
| **MG 17**, Germany, WWII, recoil | 7.92x57 | [0.024 P][31] | [0.0108 P][5] | [775 P][5] / [865 P][31] | [1,100 P][10] / [1,000 P][10] | [12.6 P][5] / [12 P][31] | [12.6 P][12] gun and feed (Chinn's table) | not found | not found | [1.21 P][10] | not found | 10.3 (12.6) **-18%** |
| **Type 98 flexible 7.92 mm (Army, MG 15 copy)**, Japan, WWII, recoil | 7.92x57 | not found | [0.0108 P][5] | [775 P][5] | [1,000 P][5] | [7.2 P][5] | not found | not found | not found | not found | not found | 9.71 (7.2) **+35%** |
| **MG 81**, Germany, WWII, recoil | 7.92x57 | [0.024 P][31] | [0.0108 P][5] | [745 P][5] | [1,200 P][10] / [1,500 P][10] | [6.3 P][5] | [6.24 P][12] gun and feed (Chinn's table) | not found | not found | [0.889 P][10] | not found | 9.3 (6.3) **+48%** |
| **Type 100/Type 1 twin 7.92 mm (Army)**, Japan, WWII, gas | 7.92x57 | not found | [0.0108 P][5] | [775 P][5] | [2,200 P][5] | [16.7 P][5] | not found | not found | not found | not found | not found | 9.71 (16.7) **-42%** not in fit: twin gun |

### 11 to 15 mm

| Gun, country, era, principle | Cartridge | Cartridge kg | Shell kg | m/s | rounds/min | Bare kg | With what, kg | Barrel m | Barrel kg | Length m | Recoil kN | Formula kg (weight used), error |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| **Hotchkiss 11 mm balloon gun**, France, WWI, gas | 11x59R | not found | not found | [488 P][12] | [400 P][12] | not found | [29.9 P][12] gun and feed (Chinn's table) | not found | not found | not found | not found | no test: balloon gun, weight unclear |
| **Browning .50 "Heavy" (Dinger table), fast-firing**, not stated, WWII, recoil | 12.7x99 | not found | not found | [884 P][8] | [1,100 P][8] | [35.4 P][8] | not found | not found | not found | not found | not found | no test: no shell weight |
| **Vickers .50 aircraft**, UK, interwar, recoil | 12.7x81 | not found | 0.0376 E, assumed | [774 P][8] | [600 P][8] | [24 P][8] | not found | not found | not found | not found | not found | 19.8 (24) **-18%** |
| **Browning .50 AN-M2 aircraft, basic (fixed)**, USA, WWII, recoil | 12.7x99 | [0.112 P][31] / [0.116 P][38] | [0.0433 P][5] / [0.0485 P][38] | [866 P][38] | [750 P][39] / [850 P][39] | [27.7 P][38] / [28.4 P][29] / [29 P][39] / [27.2 P][40] | [27.7 P][12] gun and feed (Chinn's table) | [0.914 P][41] | [4.31 P][42] | [1.45 P][29] | not found | 25.8 (28) **-8%** |
| **Breda-SAFAT 12.7**, Italy, WWII, recoil | 12.7x81SR | [0.082 P][31] | [0.0342 P][5] | [765 P][5] | [700 P][5] / [575 P][36] | [29 P][5] | not found | [0.8 P][36] | not found | [1.39 P][36] | not found | 18.5 (29) **-36%** |
| **Scotti 12.7**, Italy, WWII, gas | 12.7x81SR | [0.082 P][31] | [0.0342 P][5] | [765 P][5] | [700 P][5] | [23 P][5] / [22 P][31] | not found | not found | not found | not found | not found | 18.5 (22.5) **-18%** |
| **Berezin UBT (turret)**, USSR, WWII, gas | 12.7x108 | [0.125 P][31] | [0.052 P][5] / [0.048 P][31] | [860 P][5] | [800 P][13] / [1,050 P][13] | [21.4 P][13] | not found | [0.89 P][43] | not found | [1.4 P][43] | not found | 26.4 (21.4) **+23%** |
| **Berezin UBK (wing)**, USSR, WWII, gas | 12.7x108 | [0.125 P][31] | [0.052 P][5] / [0.048 P][31] | [860 P][5] | [800 P][13] / [1,050 P][13] | [21.1 P][13] / [25 P][5] | not found | [0.89 P][43] | not found | [1.35 P][43] | not found | 26.4 (21.1) **+25%** |
| **Berezin UBS (synchronized)**, USSR, WWII, gas | 12.7x108 | [0.125 P][31] | [0.052 P][5] / [0.048 P][31] | [860 P][5] | [700 P][13] / [800 P][13] | [21.4 P][13] / [25 P][5] | not found | [0.89 P][43] | not found | [1.35 P][43] | not found | 26.4 (21.4) **+23%** |
| **Ho-103 / Type 1 12.7 mm**, Japan, WWII, recoil | 12.7x81SR | [0.082 P][31] | [0.0342 P][5] | [765 P][5] | [800 P][5] / [900 P][5] | [23.4 M][14] / [23 P][5] | not found | [0.8 M][14] | not found | [1.24 M][14] / [1.27 P][44] | not found | 18.5 (23) **-20%** |
| **MG 131**, Germany, WWII, recoil | 13x64B | [0.076 P][11] / [0.072 P][31] | [0.035 P][11] / [0.0362 P][5] | [750 P][11] | [900 P][5] | [17 P][5] / [16.6 P][9] / [18.1 P][10] | [19.5 P][11] gun WITH electric charger; [18.1 P][12] gun and feed (Chinn's table) | [0.55 P][11] | [3.6 P][11] | [1.19 P][11] | not found | 18.2 (17) **+7%** |
| **Type 2 13 mm flexible (Navy, MG 131 copy)**, Japan, WWII, recoil | 13x64B | not found | [0.0362 P][5] | [730 P][5] | [900 P][5] | [17 P][5] | not found | not found | not found | not found | not found | 18.1 (17) **+6%** |
| **Type 3 13.2 mm (Navy, Browning type)**, Japan, WWII, recoil | 13.2x99 | not found | [0.0495 P][5] | [795 P][5] | [800 P][5] | [31 P][5] / [27.5 P][45] | not found | [0.91 P][45] | not found | [1.53 P][45] | not found | 24.1 (29.2) **-17%** |
| **MG 151/15**, Germany, WWII, recoil | 15x96 | [0.166 P][31] / [0.151 P][31] | [0.072 P][31] / [0.057 P][31] | [850 P][31] / [960 P][31] | [750 P][10] / [680 P][10] | [42 P][5] / [38.1 P][10] | not found | not found | [10.8 P][46] | [1.92 P][10] | not found | 33.4 (42) **-21%** |

### 20 to 25 mm

| Gun, country, era, principle | Cartridge | Cartridge kg | Shell kg | m/s | rounds/min | Bare kg | With what, kg | Barrel m | Barrel kg | Length m | Recoil kN | Formula kg (weight used), error |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| **Becker 20 mm (Oerlikon Type F origin)**, Germany, WWI, API blowback | 20x70RB | not found | [0.13 P][47] | [562 P][23] / [490 P][47] | [450 P][23] / [325 P][47] | [30 P][23] | not found | [0.8 E][23] | not found | not found | [0.64 P][23] maker's recoil figure, average | 26.3 (30) **-12%** |
| **SEMAG / Oerlikon Type L 20 mm (1920s)**, Switzerland, interwar, API blowback | 20x100RB | not found | not found | [685 P][23] | [350 P][23] | [43 P][23] | not found | [1.2 E][23] | not found | not found | [1.15 P][23] maker's recoil figure, average | no test: no shell weight |
| **Oerlikon Type S 20 mm (1927)**, Switzerland, interwar, API blowback | 20x110RB | not found | not found | [852 P][23] | [280 P][23] | [62 P][23] | not found | [1.4 E][23] | not found | not found | [1.42 P][23] maker's recoil figure, average | no test: no shell weight |
| **Oerlikon FF F**, Switzerland, interwar, API blowback | 20x72RB | not found | [0.128 P][5] | [600 P][5] | [520 P][5] / [550 P][23] | [24 P][5] | [25 P][23] complete, including compressed-air charging mechanism ("FFF") | not found | not found | not found | not found | 30.6 (24) **+28%** |
| **Oerlikon FF L**, Switzerland, interwar, API blowback | 20x101RB | not found | [0.128 P][5] | [750 P][5] | [500 P][5] | [30 P][5] | not found | not found | not found | not found | not found | 40.7 (30) **+36%** |
| **Oerlikon FF S**, Switzerland, interwar, API blowback | 20x110RB | not found | [0.122 P][5] | [830 P][5] | [470 P][5] | [39 P][5] | not found | not found | not found | not found | not found | 45 (39) **+15%** |
| **Hispano-Suiza HS.9**, France, interwar, API blowback | 20x110RB | not found | [0.122 P][5] | [830 P][5] | [390 P][5] | [48 P][5] | not found | not found | not found | not found | not found | 45 (48) **-6%** |
| **MG C/30L (Rheinmetall)**, Germany, interwar, recoil | 20x138B | not found | [0.134 P][5] | [950 P][5] | [325 P][5] | [64 P][5] | not found | not found | not found | not found | not found | 57.3 (64) **-11%** |
| **Type 94 flexible (Oerlikon FF L type)**, Japan, interwar, API blowback | 20x99RB | not found | [0.127 P][5] | [675 P][5] | [380 P][5] | [43 P][5] | not found | not found | not found | not found | not found | 35.4 (43) **-18%** |
| **MG FF (fixed)**, Germany, interwar, API blowback | 20x80RB | [0.202 P][48] | [0.134 P][5] | [600 P][5] / [579 P][10] | [530 P][5] | [28 P][5] / [26.3 P][49] / [25.3 P][10] | [28 P][50] wing gun without magazine, with electrical equipment; [33.5 P][50] turret version without magazine, with electrical equipment; [27.2 P][10] with pneumatic cocking (contents not further specified) | [0.822 P][49] | not found | [1.34 P][49] / [1.37 P][50] | not found | 30.8 (26.3) **+17%** |
| **ShVAK 20 mm**, USSR, interwar, gas | 20x99R | not found | [0.095 P][5] | [760 P][5] | [800 P][5] / [750 P][16] | [42 P][5] / [40 P][16] / [44.5 P][16] | not found | [1.25 P][51] / [1.65 P][51] | not found | [1.68 P][16] / [1.73 P][16] | not found | 34.3 (42) **-18%** |
| **Hispano-Suiza HS.404 (drum fed)**, France, interwar, gas | 20x110 | [0.262 E][53] | [0.129 P][52] / [0.168 P][52] | [880 P][52] | [600 P][52] / [700 P][5] | [43 P][52] / [60 P][5] / [49 P][53] | [68.7 P][52] with 60-round magazine; [49.9 P][12] weight of gun and feed; [68.7 P][53] "complete", i.e. with loaded 60-round drum (my reading: 43 + about 10 empty drum + 60 rounds x about 0.26) | [1.6 P][52] / [1.7 P][53] | not found | [2.05 P][52] / [2.32 P][53] | [3.92 P][53] recoil force with muzzle brake, probably average | 55.4 (43) **+29%** |
| **Ho-1 (flexible)**, Japan, interwar, gas | 20x125 | [0.296 P][54] | [0.144 P][5] / [0.127 P][54] | [805 P][5] | [400 P][5] | [45 P][5] / [32.6 P][54] / [34 P][55] | not found | [1.2 P][54] | not found | [1.74 P][54] | not found | 48.8 (33.5) **+46%** |
| **Type 99 Mark 1 Model 1 (drum)**, Japan, WWII, API blowback | 20x72RB | [0.375 P][48] | [0.129 P][5] | [525 P][5] / [600 P][15] | [520 P][5] | [26 P][5] / [23 P][15] | not found | [0.81 P][15] | not found | [1.33 P][15] | not found | 27.6 (23) **+20%** |
| **Ho-3 (fixed)**, Japan, interwar, gas | 20x125 | [0.296 P][54] | [0.144 P][5] / [0.127 P][56] | [805 P][5] / [846 P][56] | [400 P][5] | [45 P][5] / [34 P][56] | not found | [1.2 P][56] | not found | [1.7 P][56] | not found | 47.9 (34) **+41%** |
| **MG FF/M**, Germany, WWII, API blowback | 20x80RB | not found | [0.104 P][5] / [0.092 P][50] | [640 P][5] / [700 P][49] | [530 P][5] | [28 P][5] | not found | [0.822 P][49] | not found | [1.34 P][49] | not found | 28.1 (28) **+0%** |
| **MG 151/20**, Germany, WWII, recoil | 20x82 | [0.198 P][48] | [0.105 P][5] / [0.115 P][57] | [725 P][5] / [805 P][17] | [725 P][5] | [42 P][5] / [42.7 P][17] | [42.4 P][10] including electrical control | [1.1 P][17] | [10.4 P][46] | [1.77 P][17] | not found | 34.3 (42.2) **-19%** |
| **Hispano Mk II (British, belt or drum)**, UK, WWII, gas | 20x110 | [0.283 P][48] | [0.13 P][5] | [880 P][5] | [600 P][5] | [50 P][5] | not found | [1.6 P][58] | not found | [2.36 P][58] | not found | 50.7 (50) **+1%** |
| **20 mm M1 / AN-M2 (US Hispano)**, USA, WWII, gas | 20x110 | not found | [0.132 P][29] / [0.168 P][29] | [869 P][59] / [899 P][59] | [650 P][59] | [46.3 P][59] | [50.8 P][60] M1 gun without magazine; [53.5 P][60] AN-M2 gun without magazine; [51 P][61] AN-M2 with M7 recoil adapter, muzzle brake and mounting parts | [1.72 P][59] | [21.5 P][59] | [2.38 P][59] / [2.56 P][60] | [13.4 M][62] peak trunnion reaction, recoil, Edgewater T6E1 adapter, no magazine (retest); [12.5 M][62] same, first test; [26.1 M][63] greatest recoil trunnion reaction, French front-spring adapter | 51.4 (46.3) **+11%** |
| **Type 99 Mark 2 Model 3 / 4**, Japan, WWII, API blowback | 20x101RB | not found | [0.128 P][5] / [0.142 P][64] | [750 P][5] | [490 P][5] | [34 P][5] / [37 P][15] | [38 P][15] belt-fed Model 4 | [1.25 P][15] / [1.05 P][64] | not found | [1.89 P][15] | not found | 42.1 (35.5) **+19%** |
| **Ho-5 (Type 2)**, Japan, WWII, recoil | 20x94 | not found | [0.096 P][5] / [0.112 P][65] | [715 P][5] | [800 P][5] / [500 P][66] | [37 P][5] / [39 P][65] | not found | [0.9 P][66] | not found | [1.44 P][66] / [1.62 P][65] | not found | 34.1 (37) **-8%** |
| **Type 99 Mark 1 Model 4 (belt)**, Japan, WWII, API blowback | 20x72RB | not found | not found | not found | [550 P][15] | not found | [27.2 P][15] gun with its belt feed (feed is built on; my reading) | not found | not found | not found | not found | no test: no shell weight, velocity, bare weight |
| **Berezin B-20**, USSR, WWII, gas | 20x99R | not found | [0.095 P][5] | [760 P][5] / [800 P][67] | [800 P][5] / [600 P][67] | [25 P][5] | not found | not found | not found | [1.24 P][68] | not found | 35.5 (25) **+42%** |
| **20 mm M3 (US)**, USA, WWII, gas | 20x110 | not found | [0.13 P][69] | [832 P][70] | [800 P][70] | [45 P][70] | not found | [1.33 P][71] | not found | [1.97 P][69] | not found | 47 (45) **+4%** |
| **Hispano Mk V**, UK, WWII, gas | 20x110 | not found | [0.13 P][5] | [840 P][5] | [750 P][5] | [42 P][5] / [36.1 P][72] | not found | not found | not found | [2.06 P][73] | not found | 47.6 (42) **+13%** |
| **Type 99 Mark 2 Model 5**, Japan, WWII, API blowback | 20x101RB | not found | not found | not found | [720 P][15] | not found | [38.5 P][15] belt-fed gun, 'weight' | not found | not found | not found | not found | no test: no shell weight, velocity, bare weight |
| **M39 (T160)**, USA, jet, revolver | 20x102 | not found | [0.101 P][74] | [1,030 P][75] | [1,500 P][75] / [1,700 P][74] | [80.9 P][75] | not found | not found | not found | [1.83 P][75] | not found | 52.8 (81) **-35%** |
| **Colt Mk 12**, USA, jet, gas | 20x110 USN | not found | [0.11 P][74] | [1,010 P][74] | [1,000 P][74] | [46 P][76] | not found | not found | not found | not found | not found | 54.5 (46) **+18%** |
| **Madsen 23 mm**, Denmark, interwar, recoil | 23x106 | not found | not found | [686 P][12] | [375 P][12] | not found | [52.2 P][12] weight of gun and feed | not found | not found | not found | not found | no test: no shell weight, bare weight |
| **Volkov-Yartsev VYa-23**, USSR, WWII, gas | 23x152B | not found | [0.2 P][20] / [0.197 P][21] | [905 P][21] | [600 P][20] | [66 P][20] / [68 P][21] / [62.8 P][21] | not found | [1.66 P][20] | not found | [2.15 P][20] | not found | 70.6 (66) **+7%** |
| **Nudelman-Suranov NS-23**, USSR, WWII, recoil | 23x115 | [0.47 P][77] | [0.196 P][77] / [0.199 P][77] | [700 P][78] / [677 P][77] | [600 P][78] / [550 P][77] | [37 P][78] | not found | [1.45 P][78] | not found | [1.99 P][78] | not found | 48.7 (37) **+32%** |
| **Nudelman-Rikhter NR-23**, USSR, jet, recoil | 23x115 | not found | [0.2 P][74] | [690 P][79] | [850 P][79] / [650 P][79] | [39 P][79] | not found | [1.45 P][79] | not found | [1.98 P][79] | not found | 48.8 (39) **+25%** |
| **Afanasev-Makarov AM-23**, USSR, jet, gas | 23x115 | not found | [0.2 P][74] | [690 P][80] | [1,200 P][80] / [1,300 P][80] | [43 P][80] / [39 P][74] | not found | [1 P][81] | not found | [1.47 P][80] | not found | 48.8 (43) **+14%** |

### 30 mm

| Gun, country, era, principle | Cartridge | Cartridge kg | Shell kg | m/s | rounds/min | Bare kg | With what, kg | Barrel m | Barrel kg | Length m | Recoil kN | Formula kg (weight used), error |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| **MK 101**, Germany, WWII, recoil | 30x184B | not found | [0.33 P][5] | [920 P][5] / [860 P][11] | [230 P][5] / [245 P][12] | [180 P][5] / [139 P][82] | [152 P][12] weight of gun and feed (30-round drum); [179 P][10] 'weight', contents not specified | [1.35 P][82] | not found | [2.59 P][82] / [2.44 P][10] | not found | 99.6 (139) **-28%** |
| **Type 2 30 mm (navy)**, Japan, WWII, API blowback | 30x92RB | not found | [0.264 P][5] | [710 P][5] | [400 P][5] | [51 P][5] | not found | [1.35 P][83] | not found | [2.09 P][83] | not found | 61.1 (51) **+20%** |
| **MK 103**, Germany, WWII, gas | 30x184B | [0.78 P][11] / [0.964 P][84] | [0.33 P][5] | [860 P][5] | [390 P][5] / [420 P][12] | [141 P][5] / [130 P][11] | [140 P][12] weight of gun and feed | [1.34 P][85] | [40 P][11] | [2.33 P][85] / [2.45 P][86] | [19.6 P][11] "Recoil force 2 tons"; impulse 42 kg.s | 93.3 (141) **-34%** |
| **MK 108**, Germany, WWII, API blowback | 30x90RB | [0.475 P][18] | [0.33 P][5] | [505 P][5] | [625 P][5] | [60 P][5] / [58 P][18] / [63 P][19] | [61.2 P][12] weight of gun and feed; [120 P][10] 'weight', contents not specified, far from the others | [0.545 P][18] | not found | [1.06 P][18] | not found | 45 (60) **-25%** |
| **Ho-155-I**, Japan, WWII, recoil | 30x114 | not found | [0.253 P][5] / [0.235 P][87] | [650 P][5] / [715 P][87] | [400 P][5] | [50 P][5] | not found | [1.14 P][87] | not found | [1.75 P][87] | not found | 54.9 (50) **+10%** |
| **Ho-155-II**, Japan, WWII, recoil | 30x114 | not found | [0.253 P][5] | [650 P][5] | [500 P][5] | [44 P][5] | not found | [0.98 P][87] | not found | [1.51 P][87] | not found | 52.7 (44) **+20%** |
| **Type 5 30 mm (navy)**, Japan, WWII, gas/blowback | 30x122 | not found | [0.345 P][5] / [0.378 P][88] | [760 P][5] | [500 P][5] / [450 P][88] | [70 P][5] | not found | [1.44 P][88] | not found | [2.1 P][88] | not found | 83.5 (70) **+19%** |
| **Mauser MG 213 C/20 and C/30 (prototypes)**, Germany, jet, revolver | 20x135 / 30x85 | not found | [0.112 P][74] / [0.33 P][74] | [1,050 P][74] / [530 P][74] | [1,400 P][74] / [1,200 P][74] | [75 P][74] / [60 E][11] | [96 P][89] "assembled", both versions; contents not stated | [1.39 P][89] / [1.29 P][89] | not found | [1.91 P][89] / [1.63 P][89] | not found | 86.9 (75) **+16%** |
| **ADEN 30 mm (Mk 4 data)**, UK, jet, revolver | 30x113B | [0.44 P][90] / [0.511 P][90] | [0.22 P][90] / [0.27 P][90] | [790 P][91] | [1,300 P][91] | [87 P][91] | [158 P][91] with 130 rounds; [196 P][90] with 200 rounds | [1.08 P][91] | [12.2 P][91] | [1.59 P][91] | [31.4 P][91] maximum; [22.4 P][91] mean | 62.4 (87) **-28%** |
| **DEFA 551 / 552**, France, jet, revolver | 30x113B | not found | not found | [790 P][92] | [1,300 P][92] | [80 P][92] | not found | [1.4 P][92] | not found | [1.66 P][92] | not found | no test: no shell weight |
| **Nudelman-Rikhter NR-30**, USSR, jet, recoil | 30x155B | [0.84 P][93] | [0.41 P][93] | [780 P][93] | [900 P][93] | [66 P][93] | not found | [1.6 P][93] | not found | [2.15 P][93] | not found | 94.8 (66) **+44%** |

### 37 to 60 mm

| Gun, country, era, principle | Cartridge | Cartridge kg | Shell kg | m/s | rounds/min | Bare kg | With what, kg | Barrel m | Barrel kg | Length m | Recoil kN | Formula kg (weight used), error |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| **Puteaux 37 mm automatic aircraft cannon**, France, WWI, recoil | 37 x 94R | not found | not found | [381 P][12] | [60 P][12] | [90 P][12] | not found | not found | not found | not found | not found | no test: no projectile weight found |
| **C.O.W. 37 mm (1½-pdr)**, UK, interwar, recoil | 37 x 190 | not found | [0.65 P][94] | [594 P][94] | [90 P][94] / [135 P][12] | [91 P][94] / [112 P][12] | not found | [1.91 P][94] | not found | [2.33 P][94] | not found | 91 (102) **-11%** |
| **Baldwin 37 mm aircraft cannon**, USA, WWI, recoil | 37 x 94R class | not found | not found | [411 P][23] | [120 P][23] | [63.5 P][23] | not found | not found | not found | not found | not found | no test: no projectile weight found |
| **Vickers-Armstrong 37 mm aircraft gun**, UK, interwar, recoil | not found | not found | not found | [610 P][12] | [150 P][12] | [68 P][12] | not found | not found | not found | not found | not found | no test: no projectile weight found |
| **American Armament Corp. 37 mm aircraft cannon**, USA, interwar, recoil | 37 x 87R (probable) | not found | not found | [366 P][12] | [55 P][12] | [113 P][12] | not found | not found | not found | not found | not found | no test: no projectile weight found |
| **37 mm M4 (Browning/Colt)**, USA, WWII, recoil | 37 x 145R | not found | [0.608 P][22] / [0.753 P][22] | [610 P][22] / [556 P][22] | [138 P][22] | [97 P][22] / [142 P][23] | [184 P][23] early (1935) model WITH loaded 15-round magazine | [1.65 P][23] | [25 P][23] | [2.27 P][95] | not found | 89.1 (96.6) **-8%** |
| **Shpitalny Sh-37 / ShFK-37**, USSR, WWII, gas | 37 x 195/198 | not found | not found | [894 P][96] | [169 P][96] / [184 P][96] | not found | [302 P][96] gun with assembly and magazine, Il-2 wing (ShFK-37); [302 P][97] gun; [208 P][96] gun plus magazine, LaGG-3 | [2.06 P][96] | not found | [3.1 P][96] / [3.7 P][97] | not found | no test: no shell weight, bare weight |
| **Ho-203 (37 mm)**, Japan, WWII, recoil | 37 x 112R | not found | [0.475 P][5] | [570 P][5] | [120 P][5] | [89 P][5] | not found | [0.8 P][98] | not found | [1.53 P][98] | not found | 67.6 (89) **-24%** |
| **BK 3,7 (from Flak 18)**, Germany, WWII, recoil | 37 x 263B | not found | [0.64 P][99] / [0.68 P][99] | [810 P][5] / [1,170 P][25] | [160 P][5] | [295 P][5] | not found | [2.11 P][99] | not found | [3.75 P][99] / [3.63 P][100] | not found | 139 (295) **-53%** |
| **Type 94 37 mm (tank gun in Ki-45)**, Japan, WWII, manual/other | 37 x 134R | not found | [0.644 P][5] | [580 P][5] | not found | [122 P][5] | not found | not found | not found | not found | not found | 85.7 (122) **-30%** not in fit: hand loaded |
| **37 mm M9 (aircraft version of 37 mm M1A2 AA gun)**, USA, WWII, recoil | 37 x 223SR | not found | [0.744 P][5] | [930 P][23] / [860 P][5] | [140 P][5] | [184 P][23] / [181 P][5] | not found | [1.98 P][95] | [54.4 P][95] | [2.77 P][101] | not found | 181 (182) **-1%** |
| **NS-37 (Nudelman-Suranov)**, USSR, WWII, recoil | 37 x 195/198 | [1.7 M][102] / [1.66 M][102] | [0.768 M][102] / [0.73 M][102] | [899 P][102] / [865 P][103] | [250 P][104] / [330 E][102] | [164 M][102] / [171 P][104] / [160 P][104] / [150 P][25] | [237 P][104] per gun WITH shells, two-seat Il-2 | [2.31 M][102] | [41.1 M][102] | [3.4 M][102] | [21.9 P][103] average recoil force 2,230 kgf; [73.6 P][103] peak at buffer stop 7,500 kgf; [20.5 E][102] max trunnion reaction, estimated '4600+ lb' | 177 (162) **+9%** |
| **37 mm M10 (belt-fed M4)**, USA, WWII, recoil | 37 x 145R | not found | [0.68 P][5] | [580 P][5] | [160 P][5] | [109 P][5] | not found | not found | not found | not found | not found | 89.1 (109) **-18%** |
| **Ho-204 (37 mm)**, Japan, WWII, recoil | 37 x 144 | not found | [0.475 P][5] | [710 P][5] | [350 P][5] | [130 P][5] | not found | [1.26 P][105] | not found | [2.39 P][105] | not found | 92 (130) **-29%** |
| **N-37**, USSR, jet, recoil | 37 x 155 | [1.27 M][102] / [1.23 M][102] | [0.768 M][102] / [0.735 P][106] | [690 P][106] / [713 P][102] | [400 P][106] | [103 P][106] / [136 E][102] | not found | [1.36 P][106] | [33 E][102] | [2.46 P][106] | [26.7 E][102] max trunnion '6000+ lb' | 126 (103) **+22%** |
| **Vickers 1.59-in Mk II 'Crayford rocket gun'**, UK, WWI, manual/other | 40 x 79R (1.59 in) | not found | [0.54 P][107] | [238 P][107] / [305 P][107] | not found | [21.3 P][107] | [41 P][107] gun with mounting stock and yoke-pintle | not found | not found | not found | not found | 28 (21.3) **+31%** not in fit: hand loaded |
| **Davis recoilless 2-pdr (1.57 in)**, USA, WWI, recoilless | Davis (double charge) | not found | [0.68 P][108] | [366 P][108] | not found | [34 P][108] | not found | not found | not found | [3.05 P][108] | [0 P][108] recoilless by design | 47.4 (34) **+39%** not in fit: recoilless |
| **Vickers 40 mm Class S**, UK, WWII, recoil | 40 x 158R | [1.8 P][109] | [1.13 P][25] / [1.36 P][109] | [615 P][25] / [570 P][109] | [100 P][25] | [134 P][25] / [145 P][109] | not found | [1.7 P][109] | not found | [2.97 P][109] | not found | 143 (134) **+7%** |
| **Ho-301 (40 mm caseless)**, Japan, WWII, API blowback | 40 mm caseless | [0.59 P][110] | [0.585 P][5] | [245 P][5] | [450 P][5] / [475 P][110] | [49 P][110] / [132 P][5] | not found | [0.78 P][110] | not found | [1.49 P][110] | not found | 25.9 (90.5) **-71%** not in fit: sources differ by a factor of 2.7 (49 and 132 kg), caseless round |
| **NS-45**, USSR, WWII, recoil | 45 x 185/186 | [1.93 P][4] | [1.06 P][4] | [780 P][4] / [850 P][5] | [270 P][4] / [250 P][5] | [152 P][4] / [170 P][5] | not found | [2.31 P][4] | not found | [3.63 P][4] | [38.3 M][111] max measured in static firing, 3,900 kgf; [68.7 P][4] 'seven tons' peak | 193 (153) **+26%** |
| **Vickers 47 mm Class P**, UK, WWII, recoil | 47 x 326R (approx.) | not found | [2.07 P][112] | [808 P][112] | [60 E][112] | [260 P][112] | not found | not found | not found | [4.6 P][112] | not found | 348 (260) **+34%** |
| **BK 5 (from KwK 39)**, Germany, WWII, recoil | 50 x 419R | [4.1 P][11] | [1.35 P][11] / [1.54 P][5] | [920 P][11] | [45 P][11] / [50 P][5] | [350 P][11] | [540 P][5] gun; source says only 'weight'; fits installed with drum; [340 P][11] 'weight of gun installed' as OCR reads it | [3.04 P][11] | [245 P][11] | [4.35 P][113] | not found | 321 (350) **-8%** held back |
| **MK 214 A (Mauser 50 mm)**, Germany, WWII, recoil | 50 x 419R | not found | [1.54 P][5] | [920 P][5] | [160 P][5] / [150 P][114] | [490 P][5] | [718 P][114] 'mass'; not defined | [2.83 P][114] | not found | [4.16 P][114] | not found | 338 (490) **-31%** held back |
| **MK 112 (Rheinmetall 55 mm)**, Germany, WWII, API blowback | 55 x 175RB | not found | [1.5 P][11] / [1.04 P][5] | [600 P][11] | [300 P][5] / [324 P][11] | [275 P][11] / [300 P][115] | not found | not found | [40 P][11] | not found | not found | 147 (275) **-46%** held back |
| **MK 115 (Rheinmetall 55 mm recoilless automatic)**, Germany, WWII, recoilless | 55 mm, combustible case | [3 P][11] | [1.48 P][11] | [600 P][11] | [300 P][11] | [190 P][11] / [180 P][116] | not found | [1.2 P][11] / [1.32 P][116] | [45 P][11] | [3.3 P][11] | [0 P][11] nominally recoil-free | 166 (185) **-10%** not in fit: recoilless |
| **MK 114 / heavy 55 mm (Geraet 58 cartridge)**, Germany, WWII, manual/other | Geraet 58 cartridge | not found | not found | [1,000 P][117] | not found | [700 P][117] | not found | not found | not found | not found | not found | no test: requirement figure only |
| **Davis recoilless 6-pdr (Mk XII)**, USA, WWI, recoilless | Davis (double charge) | not found | [2.7 P][118] | not found | not found | [57.2 M][119] / [59 P][108] | not found | not found | not found | [3.06 M][119] | [0 P][108] recoilless by design | no test: recoilless |
| **Molins 6-pdr 7 cwt Class M Mk I**, UK, WWII, recoil | 57 x 441R | [5.56 P][120] | [3.17 P][25] / [2.85 P][120] | [790 P][25] | [60 P][25] | [487 P][6] | [635 P][6] gun WITH autoloader, no ammo stated; [816 P][24] six-pounder WITH ammunition and supporting bar; [815 P][121] 'entire system' | [2.85 E][6] | not found | not found | [35.6 P][24] trunnion reaction, 'as high as' | 457 (487) **-6%** held back |
| **Ho-401 (57 mm)**, Japan, WWII, recoil | 57 x 121R | not found | [1.5 P][5] | [495 P][5] | [80 P][5] | [150 P][5] | not found | [0.8 P][122] | not found | [2 P][122] | not found | 126 (150) **-16%** held back |
| **Bofors 57 mm akan m/47 (Saab T 18B)**, Sweden, jet, recoil | 57 x 230R | [4 P][124] | [2.5 P][123] | [686 P][124] / [744 P][124] | [180 P][124] | not found | [550 P][124] 'empty' (gun with drum feed, no ammunition); [735 P][124] fully loaded with 41 rounds; [735 P][123] 'total' | [2.85 P][124] | not found | [5.3 P][123] | [58.8 P][123] up to 6 tonnes, with recoil brake | no test: no bare weight |
| **N-57 / OKB-16-57 (Nudelman 57 mm)**, USSR, jet, gas | 57 x 160 | not found | 2 E, assumed | [550 P][125] / [980 P][126] | [230 P][125] | [135 P][125] / [290 P][126] | not found | not found | not found | not found | not found | 183 (135) **+36%** held back |
| **RShR-57 (OKB-16, Tu-2 RShR)**, USSR, jet, recoil | 57 mm, squeeze bore to 45 mm | not found | not found | [1,000 P][126] | not found | not found | [760 P][126] weight; not defined | not found | not found | not found | not found | no test: no shell weight, rate of fire, bare weight |

### Comparison only: ground and naval guns, and aircraft guns over 60 mm

| Gun, country, era, principle | Shell kg | m/s | rounds/min | Bare kg | With what, kg | Barrel m | Barrel kg | Length m |
|---|---|---|---|---|---|---|---|---|
| **Browning .30 M1917A1 ground, water-cooled (comparison)**, USA, WWI, recoil | not found | not found | [600 P][28] | [14.8 P][28] | [18.6 P][28] gun WITH water, no tripod | [0.607 E][28] | [1.36 P][28] | [0.982 P][28] |
| **Browning .30 M1919A4 ground, heavy air-cooled barrel (comparison)**, USA, interwar, recoil | not found | not found | [550 P][28] | [13.8 P][28] / [14.1 P][28] | not found | [0.61 P][28] | [3.33 P][28] | [0.964 P][28] |
| **Lewis ground gun / early aircraft gun with radiator (comparison)**, UK/USA, WWI, gas | 0.0106 E, assumed | [838 P][12] | [600 P][12] | [11.5 P][127] | [11.3 P][12] gun and feed (Chinn's table) | not found | not found | not found |
| **Vickers .303 Mk I ground, water-cooled (comparison)**, UK, WWI, recoil | 0.0106 E, assumed | not found | [500 P][128] | [13.6 P][128] | [18.1 P][128] gun WITH water, no tripod | [0.71 P][128] | not found | [1.12 P][128] |
| **Schwarzlose M.7 ground (aircraft version weight not found)**, Austria-Hungary, WWI, blowback | not found | [572 P][12] | [425 P][12] | not found | [21.1 P][12] gun and feed (Chinn's table) | not found | not found | not found |
| **Browning .50 M2 water-cooled, 36 in barrel (ground/AA, comparison)**, USA, WWII, recoil | not found | not found | [500 P][129] / [650 P][129] | [42.6 P][129] | [49.9 P][129] WITH water, no mount | [0.914 P][129] | [6.58 P][129] | [1.45 P][129] |
| **Browning .50 M2 water-cooled, 45 in barrel (ground/AA, comparison)**, USA, WWII, recoil | not found | [893 P][38] | [500 P][129] / [650 P][129] | [45.6 P][129] | [55.1 P][129] WITH water, no mount | [1.14 P][129] | [7.75 P][129] | [1.67 P][129] |
| **Browning .50 M2HB ground, heavy barrel (comparison)**, USA, WWII, recoil | not found | [860 P][38] | [550 P][38] | [38.1 P][38] | [58.1 P][40] with tripod and T&E gear | [1.14 P][38] | [10.9 P][40] | [1.65 P][40] |
| **Maxim T.u.F. 13 mm (anti-tank and aircraft)**, Germany, WWI, recoil | not found | [838 P][12] | [425 P][12] | not found | [38.1 P][12] gun and feed (Chinn's table) | not found | not found | not found |
| **Polsten 20 mm Mk I (NOT an aircraft gun, comparison)**, UK, WWII, API blowback | not found | [829 P][12] | [450 P][12] | [54.9 P][23] / [69 P][23] | not found | [1.45 P][23] | [13.4 P][23] / [20.4 P][23] | [2.18 P][23] |
| **QF 6-pdr 7 cwt Mk IIA (naval, MTB)**, UK ground, WWII, recoil | [2.72 P][120] | [655 P][120] / [867 P][120] | [40 P][120] | [345 P][120] | [1,747 P][120] Mark VII single naval mount complete | [2.44 P][120] / [2.56 P][120] | not found | not found |
| **Bofors 57 mm L/60 (naval m/50)**, Sweden ground, jet, recoil | [2.67 P][130] | [890 P][130] | [120 P][130] | not found | [17,000 P][130] French Model 1948 TWIN naval mount complete; [24,000 P][130] Swedish Model 1950 TWIN mount complete | [3.42 P][130] | not found | not found |
| **BK 7,5 (from PaK 40)**, Germany, WWII, recoil | [6.5 P][11] / [3.3 P][25] | [730 P][11] / [933 P][25] | [30 P][11] | not found | [1,000 P][25] weight; content not stated; [1,200 P][26] gun plus feeder; [1,200 P][131] 'weighed' | [3.1 P][11] | [450 P][11] | not found |
| **Type 88 75 mm AA gun in Ki-109**, Japan, WWII, manual/other | [6.49 P][5] | [720 P][5] | not found | [480 P][5] | not found | not found | not found | not found |
| **75 mm M4 aircraft gun (B-25G)**, USA, WWII, manual/other | [6.8 P][121] | [619 P][132] | not found | [410 P][121] | not found | [3 P][133] | not found | [2.9 P][121] |
| **75 mm M10 / T15E1 (XA-38)**, USA, WWII, recoil | [6.8 P][134] | [618 P][135] | not found | not found | [816 P][134] first version of the 75 mm cannon installation; [516 P][134] final version of the installation (gun, feed and mount by my reading) | [2.13 P][134] | not found | [3.66 P][134] |
| **75 mm M6 (light tank gun developed from the T13E1/M5 aircraft gun)**, USA ground, WWII, manual/other | [6.79 P][7] / [6.67 P][7] | [619 P][7] | not found | [186 P][7] | not found | [2.81 P][7] / [2.96 P][7] | not found | not found |
| **75 mm M3 (tank gun)**, USA ground, WWII, manual/other | [6.79 P][7] | [619 P][7] | not found | [405 P][7] | not found | [2.81 P][7] / [3.01 P][7] | not found | not found |
| **75 mm T13E1 / M5 (B-25H)**, USA, WWII, manual/other | [6.79 E][7] | [619 E][7] | not found | [186 E][7] | not found | [2.81 E][7] | not found | not found |
| **Davis recoilless 12-pdr (3 in)**, USA, WWI, recoilless | [5.4 P][118] | [358 P][23] | not found | [95 P][108] / [82.6 P][136] | not found | not found | not found | not found |
| **V-0902 (Grabin 100 mm, Tu-4 project)**, USSR, jet, recoil | not found | [810 P][126] | [30.5 P][126] | [1,350 P][126] | not found | not found | not found | not found |

Also useful near 60 mm: the Soviet 57 mm/78 naval automatic gun weighs [620 P][137] kg for a [2.8 kg P][137] shell at [1,020 m/s P][137]. The gun formula gives 664 kg for it (+7%), although it was never used in the fit.

### What feeds, drums, cooling and muzzle devices add

| Item | kg | Detail |
|---|---|---|
| Water cooling, .30 Browning | [5.0 E][28] dry, [8.8 E][28] with water | ground M1917A1 less aircraft gun; includes other ground fittings |
| Water cooling, .50 Browning, same 36 in barrel length | [15.0 E][129] dry, [22.2 E][129] with water | 94 and 110 lb less the 61 lb aircraft gun |
| Water, Maxim MG 08/15 | [3 P][138] water, [3.3 E][138] jacket | jacket = water-cooled less air-cooled version |
| Water cooling, 40 mm Bofors | [51 E][139] | about 11% of the 470 kg gun; so the share falls with caliber |
| Heavy barrel, .30 Browning | [1.6 E][28] barrel, about 3.4 whole gun | 7.35 lb barrel against 3.81 lb |
| Heavy barrel, .50 Browning | [7.5 E][140] barrel, about 10.4 whole gun | 26 lb and 45 in long against [4.3 kg P][42] and 36 in |
| Muzzle brake, 20 mm Hispano | [2.1 P][59] | 4.5% of the gun |
| Muzzle brake, about 76 mm high-velocity gun | [68 P][141], [100 P][141], [136 P][141] | one, two, four baffles; cut recoil energy by 55, 73 and 82% |
| Synchronizer | not found | the synchronized ShKAS weighs [1.3 kg E][30] more than the wing gun, longer barrel included |
| Recoil adapter, 20 mm Hispano | [5.3 P][61] (AN-M1), [6.4 P][59] (M6), [3.4 P][59] (M7) | separate spring unit round the barrel |
| Recoil adapter, .50 | [2.5 P][142] | ring spring, type E-10 |
| Belt feed, 20 mm Hispano | [8.4 P][61] / [8.2 P][59] | driven by recoil and a spring, no motor |
| Belt feeder, NS-37 | [19.4 M][102] | 12% of the gun, already in its 164 kg |
| Autoloader, Molins 57 mm | [148 E][6] | 635 less 487 kg |
| Electric feed motor | not found | no booster motor weight in the handbooks opened |
| Drum, 60 rounds, 20 mm Hispano, empty | [9.4 P][61] / [10.0 P][59] | 20.75 and 22 lb |
| Drum, 60 rounds, MG FF | [8.2 P][48] empty, [20.3 P][48] full | forum table |
| Drum, 47 rounds, Lewis | [0.79 P][143] empty, [2.15 P][143] full |  |
| Magazine, 37 mm M4 gun, empty | [15.9 P][61] (30 rounds), [5.7 P][61] (15 rounds) |  |
| Belt links | .50 [0.017 M][144]; 13 mm [0.009 P][11]; 30 mm MK 108 [0.115 E][48]; NS-37 [0.136 E][102]; N-37 [0.113 P][102]; 55 mm MK 115 [0.35 P][11] | per link: 8 to 24% of the round, about 10% is a fair rule above 30 mm |
| Flexible feed chute, .50 | [1.1 P][142] per meter | 0.75 lb per foot, empty |
| Barrel as a share of the gun | MG 151/20 [24% E][46]; NS-37 [25% M][102]; BK 5 [70% E][11] | typical aircraft gun 15 to 30%; converted tank gun much more |

### Recoil force

Do not mix peaks with averages. The same 20 mm gun gave 9.5 to 26 kN rearward and up to 59 kN forward, only by changing its mount.

| Gun | kN | What |
|---|---|---|
| 20 mm Hispano, stiff mount | [14.5 to 26.1 M][63] rearward; [42 to 59 M][63] forward | peaks at the trunnion, five guns, 1942 US test |
| 20 mm Hispano, spring adapter | [9.5 to 13.4 M][62] rearward; [8.8 to 16.6 M][62] forward | same laboratory, one month later |
| 30 mm MK 103 | [19.6 P][11] | "recoil 2 tons"; peak or mean not said |
| 30 mm ADEN | [31.4 P][91] peak, [22.4 P][91] mean | maker's sheet |
| 37 mm NS-37 | [20.5 E][102] at least; [53.9 P][4] peak | US calculation from the springs; Soviet figure |
| 40 mm Bofors L/60 | [21.4 P][2] | recoil brake load per gun, 4,800 lb, US Navy catalog |
| 45 mm NS-45 | [38.3 M][111] / [68.7 P][4] | ground trial quoted on a forum; "seven tons" peak |
| 57 mm Molins | [35.6 P][24] | 8,000 lb reaction, long recoil |
| 57 mm Bofors akan m/47 | [58.8 P][123] | "up to 6 tonnes" |
| .50 M2, MG 151, MK 108, M4, M9, S gun, BK 5, 75 mm | not found |  |

## 4. Part 2: turrets and mounts

44 aircraft turrets and mounts have a weight. The US figures come from the Army-Navy Index of Aeronautical Equipment, 1944, which says "approximately" and ships the turrets "less guns and ammunition", so they are read as empty. Most "with guns" and "loaded" figures marked E are sums of published parts. The formula column is section 6.3.

### British

| Turret, country | Diameter m | Guns, rounds | Empty kg | With guns kg | Loaded kg, and what is in it | Armor kg | Drive, motor | Turn / elevate deg/s | Elevation deg | Gunner | Formula kg (empty kg used), error |
|---|---|---|---|---|---|---|---|---|---|---|---|
| **Frazer-Nash FN.20**, UK | [0.775 P][145] diameter of ring | 4 x 7.7 mm; [10,000 P][145] / [6,000 P][146] rounds | [147 P][145] / [168 P][146] | not found | [612 P][145] operational: incl. gunner 180 lb, guns 88 lb, ammo 480 lb, ammo boxes 33 lb, tracking 50 lb; [390 E][146] fixed 370 + removable 490 (guns and 6,000 rounds); no gunner, no boxes/tracks | not found | hydraulic, engine-driven pump, 300 psi; motor not found | not found / not found | [-45 P][145] to [60 P][145] | inside | 172 (158) **+9%** |
| **Frazer-Nash FN.5 / 5A**, UK | not found | 2 x 7.7 mm; [2,000 P][147] rounds | [118 P][146] / [108 P][147] | not found | [200 E][146] fixed 261 + removable 179 (guns and 2,000 rounds); no gunner | not found | hydraulic, engine-driven pump, 285 psi; motor not found | [90 P][147] / not found | [-45 P][147] to [60 P][147] | inside | no diameter: no test |
| **Frazer-Nash FN.7**, UK | not found | 2 x 7.7 mm; [2,000 P][146] rounds | [145 P][146] | not found | [226 E][146] fixed 320 + removable 179 (guns and 2,000 rounds); no gunner | not found | hydraulic, engine-driven pump; motor not found | not found / not found | not found | inside | no diameter: no test |
| **Boulton Paul Type A Mk IID**, UK | not found | 4 x 7.7 mm; [2,400 P][148] rounds | [164 P][148] | [204 E][148] | [268 E][148] 361 + guns 88 + ammunition 106 + oxygen and sights 35; no gunner | not found | electro-hydraulic, self-contained in turret; motor not found | not found / not found | not found | inside | no diameter: no test |
| **Boulton Paul Type D Mk II**, UK | not found | 2 x 12.7 mm; [3,030 P][145] rounds | [200 P][145] | [249 P][145] | [663 E][145] armed 548 + ammunition 914; no gunner | not found | electro-hydraulic, 24 V, hydraulic motors for both axes; motor not found | [35 P][145] / [35 P][145] | [-45 P][145] to [45 P][145] | inside | no diameter: no test |
| **Boulton Paul Type H Mk II**, UK | [1.12 P][145] dome diameter; [0.933 P][145] fuselage opening | 2 x 20 mm; [600 P][145] rounds | [227 P][145] | not found | [499 P][145] armed; the post's text says with guns and ammunition | not found | electro-hydraulic; motor [1,200 E][145] / [1,800 E][145] W | [35 P][145] / not found | [-9 P][145] to [50 P][145] | inside | 308 (227) **+36%** held back: design figure |
| **Bristol B.17 Mk I**, UK | [0.94 P][149] ring diameter | 2 x 20 mm; [700 P][149] rounds | not found | [655 P][149] | not found | not found | electric supply, full-load current 140 A (source does not say whether all-electric or electro-hydraulic); motor [3,360 E][149] W | [35 P][149] / [45 P][149] / [25 P][149] / [35 P][149] | [-10 P][149] to [45 P][149] | inside | 361 (352) **+3%** held back: 655 kg "armed" less 100 kg of guns and about 203 kg for 700 rounds; 555 kg if the ammunition is not in it |
| **Bristol B.I Mk IV**, UK | not found | 2 x 7.7 mm; [800 P][150] rounds | [177 P][150] | not found | not found | not found | hydraulic, 700 psi; motor not found | [50 P][150] / not found | [-32 P][150] to [60 P][150] | inside | no diameter: no test |
| **B.1/39 specification turret (four Hispano, dorsal and ventral)**, UK | [3.05 P][151] 'a diameter not exceeding 10 feet' | 4 x 20 mm; not found rounds | [662 P][151] | not found | not found | not found | powered; motor not found | not found / not found | not found | inside | 1021 (662) **+54%** held back: specification figure, never built |
| **Frazer-Nash FN.120**, UK | not found | 4 x 7.7 mm; not found rounds | [129 E][152] | not found | not found | not found | hydraulic, engine-driven pump; motor not found | not found / not found | not found | inside | no diameter: no test |
| **Parnall / Nash & Thompson turret for the Parnall Type 381**, UK | [2.29 P][153] lower of 'between 7 ft 6 in and 8 ft 6 in, depending on version'; page does not say diameter; [2.59 P][153] upper of same range | 2 x 40 mm; [200 P][153] rounds | not found | not found | [907 P][153] 'weighed over 2,000 lbs'; contents (guns, crew, 200 rounds) not stated - a lower bound | not found | powered; type not stated; motor not found | not found / not found | not found | inside | 889 (639) **+39%** held back: over 907 kg less 2 x 134 kg guns; design figure, a lower bound |

### American

| Turret, country | Diameter m | Guns, rounds | Empty kg | With guns kg | Loaded kg, and what is in it | Armor kg | Drive, motor | Turn / elevate deg/s | Elevation deg | Gunner | Formula kg (empty kg used), error |
|---|---|---|---|---|---|---|---|---|---|---|---|
| **Sperry A-1 upper**, USA | [1.02 P][154] turret diameter | 2 x 12.7 mm; not found rounds | [295 P][154] | [354 E][154] | not found | not found | electro-hydraulic (Vickers units); hand cranks on power loss; motor not found | not found / not found | not found to [85 P][154] | inside | 225 (295) **-24%** |
| **Sperry A-1A upper**, USA | [1.02 P][154] turret diameter | 2 x 12.7 mm; [800 P][155] / [1,400 P][155] rounds | [295 P][154] | [354 E][154] | not found | not found | electro-hydraulic (Vickers units); hand cranks on power loss; motor not found | [50 P][156] / not found | [-5 P][154] to [85 P][154] | inside | 225 (295) **-24%** same turret family as above |
| **Martin A-3 (250CE-2/3) upper**, USA | [1.04 P][154] turret diameter | 2 x 12.7 mm; [800 P][157] rounds | [210 P][154] | [269 E][154] | [389 E][154] computed: turret + 2 guns + ammunition, no gunner | not found | electric, 2 amplidyne drives; hand cranks on power loss; motor [373 P][142] W | not found / not found | not found to [85 P][154] | inside | 229 (210) **+9%** |
| **Martin A-3A (250CE-2A/6) upper**, USA | [1.04 P][154] turret diameter | 2 x 12.7 mm; [800 P][157] rounds | [211 P][154] | [270 E][154] | [390 E][154] computed: turret + 2 guns + ammunition, no gunner | not found | electric, 2 amplidyne drives; hand cranks on power loss; motor [373 P][142] W | not found / not found | not found to [85 P][154] | inside | 229 (210) **+9%** same turret family as above |
| **Martin A-3B (250CE-3A) upper**, USA | [1.04 P][154] turret diameter | 2 x 12.7 mm; [800 P][157] rounds | [211 P][154] | [270 E][154] | [390 E][154] computed: turret + 2 guns + ammunition, no gunner | not found | electric, 2 amplidyne drives; hand cranks on power loss; motor [373 P][142] W | not found / not found | not found to [85 P][154] | inside | 229 (210) **+9%** same turret family as above |
| **Martin A-3C (250CE) upper**, USA | [1.04 P][154] turret diameter | 2 x 12.7 mm; [800 P][157] rounds | [256 P][154] | [315 E][154] | [434 E][154] computed: turret + 2 guns + ammunition, no gunner | not found | electric, 2 amplidyne drives; hand cranks on power loss; motor [373 P][142] W | not found / not found | [-3 P][154] to [85 P][154] | inside | 229 (256) **-11%** |
| **Martin A-11 (250CE-8/10) upper**, USA | [1.04 P][154] turret diameter | 2 x 12.7 mm; not found rounds | [286 P][154] | [345 E][154] | not found | not found | electric, 2 amplidyne drives; hand cranks on power loss; motor not found | not found / not found | [-5 P][154] to [75 P][154] | inside | 229 (286) **-20%** |
| **Martin A-14 (250CE-1) upper, 12 V**, USA | [1.04 P][154] turret diameter | 2 x 12.7 mm; not found rounds | [204 P][154] | [263 E][154] | not found | not found | electric, 2 amplidyne drives; hand cranks on power loss; 12 V DC; motor not found | not found / not found | not found to [86 P][154] | inside | 229 (204) **+12%** |
| **Bendix A-4 upper**, USA | [1.01 P][154] turret diameter (39 13/16 in) | 2 x 12.7 mm; not found rounds | [238 P][154] | [297 E][154] | not found | not found | electric, 2 drive motors with slow/fast relays (no amplidynes); hand crank; motor not found | not found / not found | not found to [87 P][154] | inside | 224 (238) **-6%** same turret family as above |
| **Bendix A-9 / A-9A upper**, USA | [1.01 P][154] turret diameter (39 13/16 in) | 2 x 12.7 mm; [800 P][158] rounds | [238 P][154] | [297 E][154] | [417 E][154] computed: turret + 2 guns + ammunition, no gunner | not found | electric, 2 amplidyne drives; hand cranks on power loss; motor not found | not found / not found | [0 P][158] to [84 P][154] | inside | 224 (238) **-6%** |
| **Crocker-Wheeler A-8 training upper**, USA | [0.889 P][154] turret diameter | 2 x 7.62 mm; not found rounds | [152 P][154] | not found | not found | not found | electric, 2 Maxson drives; motor not found | not found / not found | not found to [90 P][154] | inside | 157 (152) **+3%** |
| **Bendix A-5 lower, retractable**, USA | [1 P][154] turret diameter | 2 x 12.7 mm; not found rounds | [225 P][154] | [284 E][154] | not found | not found | electric, 2 drive motors with relays; manual; motor not found | not found / not found | [-90 P][154] to not found | inside, periscope sight | 223 (225) **-1%** same turret family as above |
| **Bendix A-10 lower, retractable**, USA | [1 P][154] turret diameter | 2 x 12.7 mm; not found rounds | [225 P][154] | [284 E][154] | not found | not found | electric, 2 amplidyne drives; hand cranks on power losse's footnote contradicts text on amplidynes); motor not found | not found / not found | [-88 P][154] to not found | inside, periscope sight | 223 (225) **-1%** |
| **Sperry A-2 lower ball**, USA | [1.18 P][154] ring (Index 'about 46 1/2 in'); [1.12 P][159] ball outside diameter | 2 x 12.7 mm; [1,016 P][159] rounds | [386 P][154] / [357 P][160] | [444 E][154] | [544 P][161] '1200 pounds including the gunner'; guns and ammunition not mentioned; [596 E][154] computed: turret + 2 guns + 1,016 rounds, no gunner | not found | electro-hydraulic (Vickers units); hand cranks on power loss; motor [1,491 P][159] W | [45 P][159] / [50 P][156] / [30 P][159] | [-90 P][159] to [0 P][159] | inside | 376 (386) **-2%** |
| **Sperry/Briggs A-13 lower ball, retractable (Navy 250SH-1)**, USA | [1.21 P][154] ring | 2 x 12.7 mm; [1,000 P][158] rounds | [354 P][154] | [413 E][154] | [680 P][162] aircraft weight saved by removing the lower ball turret from a B-24 (AAF 147 memo, 21 May 1944); contents not itemized; [562 E][154] computed: turret + 2 guns + ammunition, no gunner | not found | electro-hydraulic (Vickers units); hand cranks on power loss; 28 in hydraulic retraction; motor [1,491 P][159] W | [45 P][159] / [30 P][159] | [-90 P][158] to [0 P][158] | inside | 386 (354) **+9%** |
| **Consolidated A-6 tail**, USA | [1.02 P][154] turret diameter | 2 x 12.7 mm; [800 P][163] / [2,150 P][164] rounds | [433 P][154] | [492 E][154] | [611 E][154] computed: turret + 2 guns + ammunition, no gunner | not found | hydraulic: drum and cables in azimuth, jack in elevation; electric-motor pump; hand; motor not found | not found / not found | [-40 P][154] to [71 P][154] | inside | 411 (433) **-5%** |
| **Emerson A-15 nose (Navy 250CE-1)**, USA | [1.07 P][154] turret diameter | 2 x 12.7 mm; not found rounds | [456 P][154] | [515 E][154] | not found | not found | electric, 2 amplidyne drives; hand cranks on power loss; motor [373 P][142] W | not found / not found | [-50 P][154] to [60 P][154] | inside | 438 (456) **-4%** |
| **Bendix A-16 chin**, USA | [1 P][154] turret diameter | 2 x 12.7 mm; [900 P][165] rounds | [187 P][154] / [199 P][165] | [258 E][165] | [392 E][165] computed: with guns and 900 rounds, no gunner (none in turret), no armor | not found | electric, 2 amplidyne drives; hand cranks on power loss; motor not found | [12 P][165] / [33 P][165] / [12 P][165] / [33 P][165] | [-55 P][154] to [30 P][154] | remote | 153 (193) **-20%** |
| **B-52G quad .50 tail turret (AN/ASG-15)**, USA | not found | 4 x 12.7 mm; not found rounds | [816 E][166] | not found | not found | not found | not found; motor not found | not found / not found | not found | remote | no diameter: no test |

### Handbook mounts read from the scan

| Turret, country | Diameter m | Guns, rounds | Empty kg | With guns kg | Loaded kg, and what is in it | Armor kg | Drive, motor | Turn / elevate deg/s | Elevation deg | Gunner | Formula kg (empty kg used), error |
|---|---|---|---|---|---|---|---|---|---|---|---|
| **General Electric 2CGD50L remote lower turret (A-26, B-29)**, USA | [1.03 P][61] dome diameter, about 40.6 in; [0.965 P][61] ring diameter, 38 in | 2 x 12.7 mm; [1,120 P][61] rounds | [125 P][61] | not found | not found | not found | electric (2 amplidyne sets, 2 half-horsepower motors); motor [373 P][61] W | [45 E][61] / [30 E][61] | [-95 P][61] to [0 P][61] | remote | 148 (125) **+19%** same turret family as above |
| **General Electric 2CGD50U remote upper turret (A-26, B-29)**, USA | [1.03 P][61] dome diameter, about 40.6 in; [0.965 P][61] ring diameter, 38 in | 2 x 12.7 mm; [1,120 P][61] rounds | [125 P][61] | not found | not found | not found | electric (2 amplidyne sets, 2 half-horsepower motors); motor [373 P][61] W | [45 E][61] / [30 E][61] | [-5 P][61] to [90 P][61] | remote | 148 (125) **+19%** |
| **United Shoe M-1 powered tail mount**, USA | not found | 2 x 12.7 mm; not found rounds | [65.8 P][61] | not found | not found | not found | electro-hydraulic, own pump; motor [2,610 P][61] W | [30 P][61] / [30 P][61] | not found | behind the mount | no diameter: no test |
| **United Shoe M-5 powered waist mount**, USA | not found | 2 x 12.7 mm; not found rounds | [40.8 P][61] | not found | not found | not found | electro-hydraulic, own pump; motor [1,864 P][61] W | [30 P][61] / [30 P][61] | not found | behind the mount | no diameter: no test |
| **Bell M-6 powered tail mount (B-26)**, USA | not found | 2 x 12.7 mm; not found rounds | [56.7 P][61] | not found | not found | not found | electro-hydraulic, own pump; motor [373 P][61] W | [35 P][61] / [35 P][61] | not found | behind the mount | no diameter: no test |
| **K-1 ball and socket mount with adapter**, USA | [0.146 P][61] socket | 1 x 7.62 mm; not found rounds | [1.93 P][61] | not found | not found | not found | hand | not found / not found | not found | standing | no test |
| **K-3 ball and socket mount**, USA | [0.146 P][61] socket | 1 x 7.62 mm; not found rounds | [2.04 P][61] | not found | not found | not found | hand | not found / not found | not found | standing | no test |
| **K-4 ball and socket mount**, USA | [0.149 P][61] socket | 1 x 12.7 mm; not found rounds | [1.59 P][61] | not found | not found | not found | hand | not found / not found | not found | standing | no test |
| **K-5 swivel mount**, USA | [0.152 P][61] socket | 1 x 12.7 mm; not found rounds | [2.27 P][61] | not found | not found | not found | hand | not found / not found | not found | standing | no test |
| **G-1A track mount**, USA | not found | 1 x 7.62 mm; not found rounds | [3.8 P][61] | not found | not found | not found | hand | not found / not found | not found | standing | no diameter: no test |
| **H-1 track mount**, USA | not found | 1 x 12.7 mm; not found rounds | [7.48 P][61] | not found | not found | not found | hand | not found / not found | not found | standing | no diameter: no test |

### Soviet

| Turret, country | Diameter m | Guns, rounds | Empty kg | With guns kg | Loaded kg, and what is in it | Armor kg | Drive, motor | Turn / elevate deg/s | Elevation deg | Gunner | Formula kg (empty kg used), error |
|---|---|---|---|---|---|---|---|---|---|---|---|
| **Ilyushin Il-K6 tail mount (1948)**, USSR | not found | 2 x 23 mm; [450 P][167] rounds | not found | [340 P][167] | not found | not found | electro-hydraulic (hydraulic drive from electrically driven swash pump unit AKP-4, potentiometer follow-up...; motor not found | [36 P][168] / not found | [-40 P][167] to [60 P][167] | inside | no diameter: no test |
| **Ilyushin Il-K6M / Il-K6-51 tail mount**, USSR | not found | 2 x 23 mm; [450 P][167] rounds | not found | [375 P][167] | not found | not found | electro-hydraulic; motor not found | not found / not found | [-40 P][167] to [60 P][167] | inside | no diameter: no test |
| **Ilyushin Il-K6-53 tail mount**, USSR | not found | 2 x 23 mm; [450 P][167] rounds | not found | [346 P][167] | not found | not found | electro-hydraulic (pump unit AKP-5); motor not found | not found / not found | [-40 P][167] to [60 P][167] | inside | no diameter: no test |

### Searched for, no weight found

| Turret | Guns, rounds | Diameter m | Drive | Turn deg/s |
|---|---|---|---|---|
| Boulton Paul Type L (P.92, F.11/37) | 4 x 20 mm; [480 P][169] / [960 P][169] | [3.96 P][151] | electro-hydraulic (maker's usual) | not found |
| Frazer-Nash FN.50 | 2 x 7.7 mm; [2,000 P][170] | not found | hydraulic, engine-driven pump, 300 psi | not found |
| Bristol B.16 | 1 x 40 mm; not found | not found | all-electric | not found |
| Vickers dorsal turret, Wellington II L4250 | 1 x 40 mm; not found | not found | powered | not found |
| Rose Type R Mk I (Rose-Rice) | 2 x 12.7 mm; [600 P][171] | not found | hydraulic | not found |
| Frazer-Nash FN.64 / FN.21A | 2 x 7.7 mm; not found | not found | hydraulic, engine-driven pump, 300 psi | not found |
| Scarff No. 2 ring | 1 x 7.7 mm; not found | not found | hand, bungee-balanced | not found |
| Boulton Paul Overstrand nose turret | 1 x 7.7 mm; not found | not found | compressed air rotation, bottles good for about 20 turns, engine-driven compressor | not found |
| Grumman 150SE-1/2 ball | 1 x 12.7 mm; [200 P][172] | not found | electric (G.E. amplidyne); hand elevation crank | not found |
| ERCO 250SH-2/3 bow ball | 2 x 12.7 mm; not found | not found | hydraulic, about 1,150 psi, electric-motor pump; hand pump | not found |
| ERCO 250TH-1/2 waist teardrop | 2 x 12.7 mm; not found | not found | hydraulic, electric-motor pump; hand cranks | not found |
| Martin 250SH-1A/2 bow ball | 2 x 12.7 mm; [800 P][157] | not found | hydraulic, electric-motor pump; hand pump | not found |
| Martin 250CH-1/3 upper deck | 2 x 12.7 mm; [1,200 P][163] | not found | hydraulic, electric-motor pump; hand azimuth only | not found |
| General Electric remote turrets (2CFR55 system), upper/lower 2 x .50 | 2 x 12.7 mm; not found | not found | electric, amplidyne remote control | not found |
| P-61 dorsal barbette, 4 x .50 (GE 2CFR12) | 4 x 12.7 mm; [2,240 P][173] | not found | electric (GE central fire control) | not found |
| B-36 retractable remote turret, 2 x 20 mm M24A1 | 2 x 20 mm; not found | not found | not found | not found |
| Douglas XB-19 nose and upper forward turrets, 1 x 37 mm + 1 x .30 each | 1 x 37 mm; not found | not found | 'powered', kind not stated | not found |
| Bell YFM-1 Airacuda nacelle gun, 37 mm M4 | 1 x 37 mm; [110 P][174] | not found | not found | not found |
| Ilyushin Il-K10 tail barbette | 1 x 23 mm; [200 P][175] | not found | not stated | [42 P][175] |
| Ilyushin Il-KU3 tail turret | 1 x 23 mm; not found | not found | electro-hydraulic | not found |
| Il-22 dorsal turret | 2 x 20 mm; [800 P][176] | not found | electric | not found |
| VT-2 dorsal turret | 2 x 20 mm; [450 P][177] | not found | electric (amplidyne) | not found |
| KG-2 tail mount | 2 x 20 mm; [700 P][177] | not found | hydraulic | not found |
| DT-V7 dorsal turret | 2 x 23 mm; [1,000 P][178] | not found | not stated by source | not found |
| DT-N7S ventral turret | 2 x 23 mm; [700 P][178] | not found | not stated by source | not found |
| DK-7 tail turret | 2 x 23 mm; [1,000 P][178] | not found | not stated by source | not found |
| DT-V8 dorsal turret | 2 x 23 mm; [525 P][179] | not found | not stated by source | not found |
| TUR-8 nose turret | 1 x 7.62 mm; [500 P][180] / [1,100 P][180] | not found | hand | not found |
| MV-3 dorsal turret | 1 x 7.62 mm; [1,000 P][180] / [1,100 P][180] | not found | not stated by source | not found |
| UTK-1 dorsal turret | 1 x 12.7 mm; [500 P][180] / [200 P][180] | not found | not stated by source | not found |
| VUB-68 dorsal mount | 1 x 12.7 mm; [250 P][181] | not found | hand | not found |
| FA 9 remote turret (MG 81 Z) | 2 x 7.92 mm; not found | not found | electric (AEG remote drive; drive type per article context) | not found |
| B-29 tail mount, drives only | 3 x 20 mm; not found | not found | electric (amplidyne) | [19 E][61] |

Also searched without finding any figure: other WWI rings (Eteve, TO 7, Schneider), Frazer-Nash FN.82, FN.121 and FN.150, Boulton Paul C, E, K, R and T, Bristol B.4 to B.12, the German DL 131, DL 151, EDL, HDL 131, HDL 151, FDL 131, FDSL 131 and HL 131V, the Tu-4 turrets, every Japanese powered turret, and the French SAMM and Italian Lanciani types.

### Was a 37 to 60 mm gun ever in a powered aircraft turret?

Hardly ever, and never in service as far as could be found. None has a published weight as built.

- **40 mm, flown:** a Vickers S gun in the dorsal turret of a Wellington, first flown and fired in autumn 1940 ([P][109]).
- **40 mm, trial:** a Vickers S gun in a Bristol nose turret for a Boeing Fortress, 1944 ([P][182]).
- **37 mm, one aircraft:** the Douglas XB-19 was designed with a powered nose and a powered upper turret, each with one 37 mm gun and one machine gun ([P][183]).
- **Twin 37 or 40 mm, drawing board:** the Parnall 381 turret of 1938, crew of two, 200 rounds, 2.3 to 2.6 m across, "over 2,000 lb" (907 kg) ([P, design figure][153]). It is the closest real parallel to a big dome turret.
- **45 to 60 mm:** nothing found.

### Nearest comparisons, not aircraft turrets

Naval mounts are steel, stand on a deck and need not fly. Treat them as upper limits.

| Mount | Guns | Weight kg (what the source says) | Ring m | Drive, motor | Turn / elevate deg/s |
|---|---|---|---|---|---|
| Maxson M45 quad .50 mount (GROUND comparison) | 4 x 12.7 mm | [1,087 P][184] source says only 'weight', 2,396 lb for the mount; contents not stated; [1,338 P][185] M55 = M45 mount on light two-wheel trailer; source says only weight | not found | electric, two 6 V batteries; motor not found | [60 P][186] / [60 P][186] |
| Maxson M33 twin .50 mount (GROUND comparison) | 2 x 12.7 mm | not found | not found | electric, own batteries and one-cylinder generator set; motor not found | [60 P][187] / [60 P][187] |
| 6-pdr 7 cwt Mk IIA (Molins autoloader) MTB power mounting | 1 x 57 mm | [1,747 P][188] mounting weight; gun, ammunition not said in or out | not found | powered training, manual elevation; motor not found | [40 P][188] / not found |
| US 40 mm Mk 3 single (hand) | 1 x 40 mm | [1,107 P][139] mount weight; source does not itemise guns/shield/ammunition unless noted | not found | hand | not found / not found |
| US 40 mm Mk 3 Mod 9 single (power, stabilised) | 1 x 40 mm | [1,905 P][139] mount weight; source does not itemise guns/shield/ammunition unless noted | not found | power; motor not found | not found / not found |
| US 40 mm Mk 1 twin | 2 x 40 mm | [5,171 P][139] mount weight; source does not itemise guns/shield/ammunition unless noted; [5,942 P][2] mount without shield, 13,000-13,200 lb | not found | electro-hydraulic (early: friction coupled); motor [2,983 P][139] / [3,730 P][2] W | [26 P][139] / [30 P][2] / [24 P][139] |
| British 40 mm Mk III (LS) single | 1 x 40 mm | [1,220 P][139] mount weight; source does not itemise guns/shield/ammunition unless noted | not found | hand | not found / not found |
| British 40 mm Mk VII single | 1 x 40 mm | [1,420 P][139] mount weight; source does not itemise guns/shield/ammunition unless noted | not found | not stated by source; motor not found | not found / not found |
| Japanese 40 mm Type 5 single | 1 x 40 mm | [850 P][139] mount weight; source does not itemise guns/shield/ammunition unless noted | not found | hand | not found / not found |
| British 40 mm Mk V (RP50) twin | 2 x 40 mm | [6,500 P][139] mount weight; source does not itemise guns/shield/ammunition unless noted | not found | power; motor not found | [35 P][139] / [28 P][139] |
| German 3.7 cm Flak LM/42 single, with shield | 1 x 37 mm | [1,350 P][189] mount weight; source does not itemise guns/shield/ammunition unless noted | not found | hand | not found / not found |
| German 3.7 cm Dop. LM/42 twin | 2 x 37 mm | [1,750 P][189] mount weight; source does not itemise guns/shield/ammunition unless noted | not found | hand | not found / not found |
| German 3.7 cm Flak LM43 single | 1 x 37 mm | [1,400 P][190] mount weight; source does not itemise guns/shield/ammunition unless noted | not found | hand | not found / not found |
| German 3.7 cm Dopp LC/30 twin | 2 x 37 mm | [3,670 P][191] mount weight; source does not itemise guns/shield/ammunition unless noted | not found | hand | not found / not found |
| German 3.7 cm Ubts LC/39 single | 1 x 37 mm | [1,450 P][191] mount weight; source does not itemise guns/shield/ammunition unless noted | not found | hand | not found / not found |
| Soviet 37 mm 70-K single | 1 x 37 mm | [1,350 P][192] mount weight; source does not itemise guns/shield/ammunition unless noted | not found | not stated by source; motor not found | [19.6 P][192] / [15 P][192] |
| Soviet 37 mm V-11 twin | 2 x 37 mm | [3,400 P][192] mount weight; source does not itemise guns/shield/ammunition unless noted | not found | not stated by source; motor not found | [16.7 P][192] / [12.6 P][192] |
| Soviet 37 mm 66-K twin | 2 x 37 mm | [7,320 P][192] mount weight; source does not itemise guns/shield/ammunition unless noted | not found | not stated by source; motor not found | [20 P][192] / [20 P][192] |
| Soviet 57 mm SM-24-ZIF twin (submarine) | 2 x 57 mm | [7,300 P][137] mount weight; source does not itemise guns/shield/ammunition unless noted | not found | not stated by source (rates imply power); motor not found | [27.5 P][137] / [20 P][137] |
| Soviet 57 mm ZIF-31B quad | 4 x 57 mm | [10,800 P][137] mount weight; source does not itemise guns/shield/ammunition unless noted | not found | not stated by source (rates imply power); motor not found | [30 P][137] / [25 P][137] |
| French 57 mm ACAD twin Model 1948/51 | 2 x 57 mm | [17,000 P][193] mount weight; source does not itemise guns/shield/ammunition unless noted | not found | not stated by source (rates imply power); motor not found | [25 P][193] / [25 P][193] |
| Bofors 57 mm SAK twin Model 1950 | 2 x 57 mm | [24,000 P][193] mount weight; source does not itemise guns/shield/ammunition unless noted | not found | not stated by source (rates imply power); motor not found | not found / not found |
| US 20 mm Mk 2/4 single | 1 x 20 mm | [769 P][194] mount weight; source does not itemise guns/shield/ammunition unless noted | not found | hand | not found / not found |
| US 20 mm Mk 10 single, lightweight | 1 x 20 mm | [465 P][194] mount weight; source does not itemise guns/shield/ammunition unless noted | not found | hand | not found / not found |
| US 20 mm Mk 24 twin | 2 x 20 mm | [635 P][194] mount weight; source does not itemise guns/shield/ammunition unless noted | not found | hand, free-swinging | not found / not found |
| British twin 20 mm Mk V power mounting | 2 x 20 mm | [1,248 P][194] mount weight; source does not itemise guns/shield/ammunition unless noted | not found | electro-hydraulic, power unit OFF the mounting; motor not found | not found / not found |
| British twin 20 mm Mk IX | 2 x 20 mm | [572 P][194] mount weight; source does not itemise guns/shield/ammunition unless noted | not found | hand | not found / not found |
| M8 Greyhound turret | 1 x 37 mm | not found | [1.37 P][195] | hand | not found / not found |
| T17E1 Staghound turret | 1 x 37 mm | not found | [1.37 P][196] | hydraulic + hand; motor not found | [18 P][196] / not found |
| M42 Duster twin 40 mm turret mount | 2 x 40 mm | not found | not found | hydraulic + hand; motor not found | [40 P][197] / [25 P][197] |
| ZSU-57-2 turret | 2 x 57 mm | [4,500 P][198] twin S-68 guns with their mounting, as listed; turret armour not said | [2.1 P][1] / [1.85 P][198] | hydraulic + hand; motor not found | [36 P][1] / [20 P][1] |
| Ostwind / Keksdose turret | 1 x 37 mm | not found | [1.68 P][199] | hand (gun traverse turns the turret) | not found / not found |

## 5. Part 3: drives and damage

### 5.1 Three kinds, not two

The sources split hydraulic turrets into two very different kinds. British Frazer-Nash turrets took oil through long pipes from pumps on the engines. Boulton Paul, Sperry and most US "hydraulic" turrets had an electric motor and a pump inside the turret. Weight, failure and fire risk follow that split more than they follow oil against wire.

|  | Electric (amplidyne) | Own pump (electro-hydraulic) | Fed from the engines |
|---|---|---|---|
| Examples | Martin, Bendix, Emerson, GE | Sperry, Boulton Paul, Bell M-6, Il-K6 | Frazer-Nash, early Bristol |
| Drive weight | [33.6 E][61] kg for 2 x 373 W: two [13.2 kg P][61] generators and two [3.6 kg P][61] motors | [24.0 P][61] kg for [1,490 W P][61]: Vickers unit, motor, both pumps and both hydraulic motors | about [36 E][146] kg per turret for pumps, pipes and oil outside it (109 kg for three) |
| kg per kW of motor | about 45 E | about 16 E | not found |
| Turning speed found | [33 P][165] (Bendix), 45 E (GE) | [30 P][61] and [35 P][61] (US tail and waist mounts), [35 P][145] (Boulton Paul), 45 (Sperry ball) | [50 P][150] (Bristol), [90 P][147] (FN.5) |
| When it fails | stops when the supply is cut; hand crank | stops when the supply is cut; most have a hand pump or crank | stops when "its" engine stops: on the Lancaster each turret hung on one engine ([wartime notes P][200]) |

**Weight:** the hydraulic unit is lighter for its power, in line with a 1944 engineering paper that found hydraulics lighter "particularly in the higher horsepowers" ([P, abstract only][201]). In a small turret the difference is about 10 kg, too little to notice.

**Reliability:** no failure rate by drive was found for any air force. The US Navy gunnery manual lists creep, sticking and popped reset buttons for an electric turret ([P][172]) and leaks, creep and air in the oil for hydraulic ones ([P][202]).

### Is 30% fewer hit points reasonable?

**For a turret fed from the engines, yes. For one with its own pump, no: use 10%.** The evidence is thin.

| Evidence | Points to | Strength |
|---|---|---|
| Harris's despatch after the war, from Bomber Command statistics: hydraulic turrets such as the FN.120 were "between seven and thirteen times more vulnerable to damage and fire" than electro-hydraulic Boulton Paul turrets ([P][3]) | a large penalty for engine-fed; the better turret also used oil, so the long pipes are the problem | the best found, but read only as a forum transcription; it compares Lancasters with Halifaxes |
| "A number of aircraft fires have resulted from the use of flammable hydraulic fluids"; a water-based fluid did not burn in any test ([M][203]) | a fire chance, and a late upgrade that removes it | official test, 1951, not gunfire |
| In transport aircraft, hydraulic fluid was first to burn in 3 flight fires, electrical insulation in 30 ([M][204]) | electric is not fire-free | accident records, no combat, whole aircraft |
| A 1945 paper on hydraulic vulnerability proposed keeping damage to one circuit ([P, abstract only][205]) | model "the drive stops", not "the turret is weaker" | indirect |

Seven to thirteen times more damage events is far more than 30%, but it counts burst pipes and fires, not how much metal it takes to destroy a turret. So a better model than fewer hit points is:

| Drive (my judgment, E) | Hit points | Chance per damaging hit that the drive stops | Chance per damaging hit of a fire | Also stops when |
|---|---|---|---|---|
| Electric | 100% | 10% | 1% | power is lost |
| Own pump | 90% (85 to 100) | 12% | 2% | power is lost |
| Fed from the engines | 70% (55 to 85) | 20% | 5% | its engine stops |
| Hand | 100% | 2% | 0% | never |

The last three columns are placeholders to tune in play. No source gives per-hit chances. After the drive stops, let the player turn the turret by hand at 4 deg/s, the real hand speed of the [ZSU-57-2][1].

## 6. Part 4: formulas

### 6.1 Gun weight

```
E  = 0.5 x shell_kg x velocity^2 / 1000        (muzzle energy, kJ)
gun_kg = 4.8 x sqrt(E) + 0.33 x E
```

Bare gun with barrel and built-in springs, no mount, no ammunition. Fitted to 83 guns from 7.5 to 47 mm; fitted constants 4.76 and 0.326, rounded. Some of the 83 are licensed copies of each other, so they are fewer than 83 independent designs.

| Test | Result |
|---|---|
| Median error (half the guns are closer) | 18% |
| Within 15% / within 25% | 37% / 72% of guns |
| Each gun predicted by a fit that left it out | typical spread 24% |
| Six guns of 50 to 57 mm never used in the fit | typical spread 33%: Molins 6-pdr 7 cwt Class M Mk I -6%, BK 5 -8%, MK 214 A -31%, MK 112 -46%, N-57 +36%, Ho-401 -16% |
| By caliber, 7.5 to 9 mm | 21 guns, median error 13%, average +5%, worst 65% |
| By caliber, 11 to 15 mm | 12 guns, median error 19%, average -4%, worst 36% |
| By caliber, 20 to 23 mm | 28 guns, median error 18%, average +10%, worst 46% |
| By caliber, 30 mm | 10 guns, median error 22%, average +1%, worst 44% |
| By caliber, 37 to 47 mm | 12 guns, median error 20%, average -4%, worst 53% |

The error of every gun is in the last column of the tables in section 3.

**What the player's choices should do**

- **Barrel length** acts through velocity. On the 52 guns with a known length, adding length to the formula left the spread at 25%, so do not charge for it twice. To swap a barrel on the same gun, use `barrel_kg = c x (caliber_mm/1000)^2 x length_m x 1000`: c = 12 for a light modern barrel (M4, ADEN, NS-37), 25 typical, 33 for a heavy one (MK 103, BK 5), and about 40 to 50 for rifle caliber.
- **Rate of fire** made no difference that could be told from chance (exponent -0.02, plus or minus 0.04). A faster gun is a better or later design, not a heavier one. Charge for it in cost.
- **Shell weight** if the player picks only a caliber: `shell_kg = k x (caliber_mm/100)^3`, with k = 9 for a thin-walled, low-velocity shell (MK 112), 14 typical, 17 for armor piercing (Molins).
- **Principle and era**, optional multipliers from what the main formula leaves over:

| Factor | Multiply by | Guns behind it | Worth using? |
|---|---|---|---|
| API blowback | 0.90 | 12 | weak: within chance |
| Gas operated | 0.90 | 27 | weak |
| Recoil operated (base) | 1.00 | 41 | base |
| Revolver | 1.48 | 3 | yes, but three guns only |
| WWI or 1920s and 1930s | 0.97 | 19 | no: within chance |
| Jet era | 0.80 | 8 | fair: 8 guns |

All of them together leave the typical spread at 24%, no better than the plain formula, so only the revolver one is worth building in. A revolver of the jet era gets both, about 1.2 together.

**Where it stops working:** below 2 kJ and above about 1,500 kJ; recoilless guns (not covered: it reads the 55 mm MK 115 10% light, but the two Davis guns 40 to 130% heavy); hand-loaded guns; and tank or anti-aircraft guns put in aircraft with little change, which can weigh twice what it says (BK 3,7: 295 kg against 139).

### 6.2 Extras for a gun

| Choice | Rule (E, from the table in section 3) | Rests on |
|---|---|---|
| Water jacket, up to 15 mm | +50% of gun weight dry, +80% filled | .30 and .50 Browning; ground guns, so rather high for aircraft |
| Water jacket, 40 mm and up | +11% dry; between 15 and 40 mm draw a line between the two | one gun, 40 mm Bofors |
| Heavy barrel | barrel weight x 2, or +35% of gun weight | .30 and .50 Browning |
| Muzzle brake | `2.1 x (caliber_mm/20)^2.6` kg, so about 37 kg at 60 mm; cuts recoil energy about 55% | two points only: 20 and 76 mm |
| Synchronizer | +1.3 kg per gun, flat | ShKAS only; no synchronizer was found weighed |
| Belt feed or autoloader | +18% at 20 mm, +12% at 37 mm (built in), +30% at 57 mm | Hispano, NS-37, Molins |
| Recoil gear and cradle | +9 to 12% of gun weight | .50 and 20 mm adapters |
| Drum | empty drum = 0.65 x the weight of the rounds it holds | Hispano, MG FF, Lewis |
| Complete fixed installation, no ammunition | bare gun x 1.35 at 20 mm, x 1.5 at 50 mm | Hispano 46 to 63 kg, BK 5 350 to 540 kg |
| One round | `cartridge_kg = shell_kg + 0.003 x E`, plus 10% for the link | 40 guns, most within 22%; it reads low for small calibers. Errors below |

Error of the cartridge rule, gun by gun: Lewis aircraft gun, stripped -19%; Vickers .303 aircraft -19%; Browning .303 Mk II -19%; Vickers K -19%; MG 15 +1%; MG 17 -10%; MG 81 -18%; Breda-SAFAT 7.7 -21%; Browning .50 AN-M2 aircraft, basic -14%; MG 131 -15%; MG 151/15 -9%; Berezin UBT -17%; Berezin UBK -17%; Berezin UBS -17%; Breda-SAFAT 12.7 -22%; Scotti 12.7 -22%; Ho-103 / Type 1 12.7 mm -22%; MG FF +1%; MG 151/20 -5%; Nudelman-Suranov NS-23 -27%; Nudelman-Rikhter NR-30 -7%; Hispano-Suiza HS.404 +23%; Hispano Mk II -1%; Type 99 Mark 1 Model 1 -50%; Ho-1 -3%; MK 103 -11%; MK 108 -4%; ADEN 30 mm -10%; Ho-3 -7%; Vickers 40 mm Class S +6%; Molins 6-pdr 7 cwt Class M Mk I +5%; QF 6-pdr 7 cwt Mk IIA -9%; Bofors 57 mm akan m/47 +10%; BK 5 -20%; BK 7,5 -14%; NS-37 -4%; NS-45 +6%; N-37 +5%; 75 mm M6 +18%; Bofors 57 mm L/60 -7%. The Type 99 error points to a doubtful source figure, not to the rule.

### 6.3 Turret weight

```
structure_kg = 70 x D^2  +  1.5 x guns_kg  +  70 (if the gunner sits inside)  +  180 x armor x D^2
loaded_kg    = structure_kg + guns_kg + rounds x cartridge_kg x 1.1 + 90 per crew member + armor beyond this
```

D is the ring or dome diameter in m, guns_kg the total bare weight of all guns. Armor is 0 for none, 0.5 for an armored seat or shield, 1 for an armored gunner's station with bullet-proof glass. The structure includes ring, dome, cradle, ammunition boxes, sight and a drive of about 1 kW.

Fitted to 15 turrets; fitted constants 69.9, 1.5, 72.4, 182.7, rounded. Predicting each turret from the other 14 gives a typical spread of 19%.

| Turret | D m | Guns kg | Armor | Real empty kg | New formula | Error | Game's 130 x D^2.5 | Error |
|---|---|---|---|---|---|---|---|---|
| Frazer-Nash FN.20 | 0.78 | 40 | 0 | 158 | 172 | +9% | 69 | -56% |
| Sperry A-1 upper | 1.02 | 55 | 0 | 295 | 225 | -24% | 135 | -54% |
| Martin A-3 (250CE-2/3) upper | 1.04 | 55 | 0 | 210 | 229 | +9% | 144 | -32% |
| Martin A-3C (250CE) upper | 1.04 | 55 | 0 | 256 | 229 | -11% | 144 | -44% |
| Martin A-11 (250CE-8/10) upper | 1.04 | 55 | 0 | 286 | 229 | -20% | 144 | -50% |
| Martin A-14 (250CE-1) upper, 12 V | 1.04 | 55 | 0 | 204 | 229 | +12% | 144 | -30% |
| Bendix A-9 / A-9A upper | 1.01 | 55 | 0 | 238 | 224 | -6% | 134 | -44% |
| Crocker-Wheeler A-8 training upper | 0.89 | 21 | 0 | 152 | 157 | +3% | 97 | -36% |
| Bendix A-10 lower, retractable | 1.00 | 55 | 0 | 225 | 223 | -1% | 131 | -42% |
| Sperry A-2 lower ball | 1.18 | 55 | 0.5 | 386 | 376 | -2% | 197 | -49% |
| Sperry/Briggs A-13 lower ball, retractable (Navy 250SH-1) | 1.21 | 55 | 0.5 | 354 | 386 | +9% | 208 | -41% |
| Consolidated A-6 tail | 1.02 | 55 | 1 | 433 | 411 | -5% | 135 | -69% |
| Emerson A-15 nose (Navy 250CE-1) | 1.07 | 55 | 1 | 456 | 438 | -4% | 153 | -66% |
| Bendix A-16 chin | 1.00 | 55 | 0 | 193 | 153 | -20% | 131 | -32% |
| General Electric 2CGD50U remote upper turret (A-26, B-29) | 0.96 | 55 | 0 | 125 | 148 | +19% | 119 | -5% |
| Boulton Paul Type H Mk II | 1.12 | 100 | 0 | 227 (held back) | 308 | +36% | 173 | -24% |
| Bristol B.17 Mk I | 0.94 | 100 | 0.5 | 352 (held back) | 361 | +3% | 111 | -68% |
| B.1/39 specification turret (four Hispano, dorsal and ventral) | 3.05 | 200 | 0 | 662 (held back) | 1021 | +54% | 2112 | +219% |
| Parnall / Nash & Thompson turret for the Parnall Type 381 | 2.44 | 268 | 0 | 639 (held back) | 889 | +39% | 1209 | +89% |

Notes on the four held back: Boulton Paul Type H Mk II: design figure. Bristol B.17 Mk I: 655 kg "armed" less 100 kg of guns and about 203 kg for 700 rounds; 555 kg if the ammunition is not in it. B.1/39 specification turret (four Hispano, dorsal and ventral): specification figure, never built. Parnall / Nash & Thompson turret for the Parnall Type 381: over 907 kg less 2 x 134 kg guns; design figure, a lower bound.

**Where it stops working:** the diameters used run only from 0.78 to 1.21 m and the guns only up to 12.7 mm. The two big designs suggest it reads 40 to 55% too heavy at 2.4 to 3 m, but they were never built, and paper weights are usually too low. Recoil has no term of its own, because no turret source gives it; the gun weight stands in for it. Low-recoil guns should therefore come out somewhat lighter than this.

**The other mounts**

| Mount | Rule | Rests on |
|---|---|---|
| Fixed | bare gun x 0.1 to 0.35 for brackets, recoil adapter and feed | 20 mm Hispano parts |
| Ball mount, hand-aimed | 0.3 x gun_kg | ball and socket [1.6 to 2.3 kg P][61], cradles [0.9 to 7.3 kg P][142], for .30 and .50 guns |
| Hand-aimed gun ring | 0.5 to 0.75 x gun_kg for carriage and cradle, plus the ring itself, say 8 kg per m of diameter (a guess) | carriages [3.8 P][61] and [7.5 kg P][61]; no ring was found weighed |
| Powered mount without a dome | 0.75 to 1.2 x guns_kg, drive included | [41 P][61], [57 P][61] and [66 kg P][61] for two .50 guns |
| Remote turret | leave out the 70 kg for the gunner, add sight and computer elsewhere | GE turret [125 kg P][61]; a B-29's whole system [1,134 kg P][61] for five gun positions |
| Ball turret | armor 0.5 (the seat and panels are plate) | Sperry A-2, Briggs A-13 |

**Drive weight** for motors above 1 kW: add 45 kg per extra kW for electric, 16 for a turret with its own pump, and 16 plus a flat 36 kg for engine-fed (E, from section 5.1). Big motors weigh less per kW, so this is on the high side.

### 6.4 Turning speed

```
Inertia     I  = loaded_kg x (0.45 x D)^2
Wind torque Tw = guns x 0.43 x v^2 x (1.6 x caliber_m) x L x (D/2 + L/2)     v = airspeed m/s, L = barrel outside the dome, m
Speed w (rad/s) solves:   0.7 x P = Tw x w + I x w^2        P = motor watts for turning
deg/s = 57.3 x w, never more than the cap:  electric 45, own pump 45, engine-fed 70, hand 20 (falling with airspeed)
```

This says that the motor can bring the turret to full speed in about one second against the wind. In every aircraft turret with known power, the motor was strong enough and the makers' chosen limit decided the speed, so the formula can only be tested on the caps there.

| Case | Watts | Turning kg | D m | Air m/s | Formula deg/s | After the cap | Real deg/s |
|---|---|---|---|---|---|---|---|
| US 40 mm twin Mk 1, 5 hp train motor | 3730 | 5942 | 3.05 | 0 | 28 | 28 | 30 |
| US 40 mm twin Mk 1, 3 hp train motor | 2237 | 5942 | 3.05 | 0 | 21 | 21 | 26 |
| Sperry A-2 ball, half of a 2 hp motor | 745 | 678 | 1.18 | 100 | 73 | 45 | 45 |
| Boulton Paul H, half of 1.8 kW input | 900 | 589 | 1.12 | 100 | 74 | 45 | 35 |
| Bristol B.17, half of 3.4 kW input | 1680 | 745 | 0.94 | 100 | 122 | 45 | 45 |
| Bendix chin, half of 2.2 kW input | 1100 | 392 | 1.0 | 100 | 133 | 45 | 33 |
| GE remote, one 1/2 hp motor | 373 | 325 | 1.03 | 100 | 65 | 45 | 45 |

The two naval lines are the only real tests of the power part, 8 and 18% low. The real speeds are linked in section 4. Turning weights and barrel lengths in the aircraft lines are estimates (E). **It stops working** for turrets above a few tonnes with heavy armor on one side, and it knows nothing about how smooth the aim is.

## 7. The 60 mm cases, worked through

**All of this is extrapolated.** No 60 mm automatic aircraft gun and no 60 mm aircraft turret was found. Every figure in the two tables is an estimate (E); the real guns named are linked in section 3.

| Step | Low velocity | High velocity |
|---|---|---|
| Assumed shell and speed | 1.8 kg at 550 m/s, like the N-57 and MK 112 | 3.0 kg at 875 m/s, a little above the Molins |
| Muzzle energy | 272 kJ | 1,148 kJ |
| Gun, formula | **169 kg** | **542 kg** |
| Gun, range to believe | 135 to 275 kg: N-57 135, Ho-401 150, MK 112 275 | 400 to 720 kg: formula spread of a third; Molins 487, Bofors 57 mm 550 with drum, Soviet naval 57 mm 620 |
| Game now | 1,300 to 1,600 kg: about 8 to 9 times too heavy | 1,300 to 1,600 kg: 2.4 to 3 times too heavy |
| One round | 2.6 kg | 6.4 kg |

Dome turret, D = 2.0 m (the slider's limit), two guns, 40 rounds each, one gunner:

| Step | Low velocity | High velocity |
|---|---|---|
| 70 x D^2 | 280 | 280 |
| 1.5 x guns_kg | 507 | 1,625 |
| Gunner's station | 70 | 70 |
| Armor at 0.5: 180 x 0.5 x D^2 | 360 | 360 |
| **Structure** | **1,217** | **2,335** |
| Two guns | 338 | 1,083 |
| 80 rounds with links | 230 | 567 |
| Gunner | 90 | 90 |
| **Loaded** | **1,875 kg** | **4,075 kg** |
| No armor / full armor | 1,515 / 2,235 | 3,715 / 4,435 |
| Lightest to heaviest, from the gun range and armor | 1,345 to 2,765 | 3,007 to 5,327 |
| Turning, 4 kW motor, 300 mph wind | 45 deg/s | 20 deg/s |
| Turning, 8 kW motor | 45 deg/s | 36 deg/s |

**Against the game:** nearly 10,000 kg is about 2.5 times the high-velocity figure and 5.3 times the low-velocity one. The game's own structure rule gives only 735 kg at 2 m, and two 1,600 kg guns make 3,200, so about 6,000 kg must come from somewhere else: a larger ring than 2 m, ammunition, armor, or guns counted twice. That is worth finding in the code first.

**A check from the ground:** the ZSU-57-2 of 1955 carried twin 57 mm guns listed at [4,500 kg P][198] on a [1.85 m P][198] ring and turned at [36 deg/s P][1]. A steel army mount for far more powerful guns weighs less than half of what the game gives an aircraft turret, and it turns 5 to 12 times faster.

## 8. What could not be checked

- **German turrets:** the site with scanned Luftwaffe turret manuals (deutscheluftwaffe.com) did not answer. The manuals exist: HD 151/2, FDSL-B 131 and FDL-B 131 are listed in the [manual index][206].
- **R. Wallace Clarke's turret tables:** a forum that seems to repost them (forum.axishistory.com, topics 20042 and 19275) refused both the page reader and the browser. A copy of "British Aircraft Armament", volume 1, is the best next step for British turrets.
- **Two US engineering papers** on drives sit behind a paywall (SAE), so only their abstracts were read. Some ordnance pages on lonesentry.com returned an error.
- **Anthony Williams' own articles** (quarryhs.co.uk) were blocked for the page reader. The Gustin and Williams tables were read on Gustin's site, and other quotes come from forums.
- **The 1945 US Navy report on German guns** (ADA953129) was read as scanned text with errors; the browser was refused. Its BK 5 line gives 350 kg for the gun and "340 kg installed", which cannot be right and may be a misread 540.
- **P-61 four-gun turret:** its handbook pages are missing from the scan. The GE two-gun page says "approximately 275 pounds" without saying whether guns are in it; two guns alone weigh 122 lb, so it is read as empty.
- **Harris's "seven to thirteen times"** should be checked in the printed despatch before anyone quotes it.
- **N-57:** 135 kg and 290 kg both circulate, and its shell weight is my assumption, so its test result means little.

## 9. Files beside this document

`data/01_merge_guns.py`, `02_merge_turrets.py`, `03_fit.py` and `04_build_document.py`, run in that order, rebuild every number here from `research/*.json`. `data/guns.json` and `data/turrets.json` hold every figure with its source; `data/results.json` holds the fits. Only Python and numpy are needed.

## Sources

1. http://pvo.guns.ru/book/uvz/index.htm
2. https://www.eugeneleeslover.com/ENGINEERING/OP1112/OP-1112_Gun_Mount.pdf
3. https://archive.warbirdinformationexchange.org/archives/post29711.html
4. https://en.wikipedia.org/wiki/Nudelman-Suranov_NS-45
5. https://www.geocities.ws/gustin_e/fgun/fgun-pe.html
6. https://ww2aircraft.net/forum/threads/awesome-mosquito-with-57mm-autocannon.9457/
7. https://www.theshermantank.com/wp-content/uploads/M3-gun-Data.pdf
8. https://dingeraviation.net/machineguns/aircraftmguns.htm
9. https://en.wikipedia.org/wiki/MG_131_machine_gun
10. https://lonesentry.com/manuals/tme30/ch7sec9sub3.html
11. https://apps.dtic.mil/sti/trecms/pdf/ADA953129.pdf
12. https://ibiblio.org/hyperwar/USN/ref/MG/I/MG-B.html
13. https://airpages.ru/eng/ru/ub127.shtml
14. https://lonesentry.com/articles/ttt34/japanese-12-7-mm-aircraft-machine-gun.html
15. https://en.wikipedia.org/wiki/Type_99_cannon
16. https://airpages.ru/eng/ru/shvak20.shtml
17. https://warbirdsresourcegroup.org/LRG/mg151.html
18. https://www.armedconflicts.com/MK-108-t10848
19. https://airpages.ru/eng/lw/mk108.shtml
20. https://airpages.ru/eng/ru/vya23.shtml
21. https://en.wikipedia.org/wiki/Volkov-Yartsev_VYa-23
22. https://www.navweaps.com/Weapons/WNUS_37mm-56_m4.php
23. https://ibiblio.org/hyperwar/USN/ref/MG/I/MG-5.html
24. https://www.pprune.org/military-aviation/586169-tsetse-mosquito-fb-mk-xvi.html
25. https://www.oocities.org/CapeCanaveral/Hangar/8217/fgun/fgun-bi.html
26. https://ww2aircraft.net/forum/threads/luftwaffe-cannons-and-machineguns-topic.6368/page-7
27. https://www.bulletpicker.com/pdf/Handbook-of-Aircraft%20Armament.pdf
28. https://www.koreanwaronline.com/history/BrowningMG/T1205S1.HTM
29. https://ibiblio.org/hyperwar/USN/ref/AircraftArmament/index.html
30. https://airpages.ru/eng/ru/shkas.shtml
31. https://forum.il2sturmovik.com/topic/70201-world-war-2-fighter-armament-effectiveness/
32. https://www.britishempire.co.uk/forces/rafarmaments/machineguns/rafmachinegunlewis3.htm
33. https://en.wikipedia.org/wiki/Type_92_machine_gun
34. https://en.wikipedia.org/wiki/Vickers_K_machine_gun
35. https://modernfirearms.net/en/machineguns/great-britain-machineguns/vickers-g-o-eng/
36. https://en.wikipedia.org/wiki/Breda-SAFAT_machine_gun
37. https://en.wikipedia.org/wiki/Parabellum_MG_14
38. https://navweaps.com/Weapons/WNUS_50cal-M2_MG.php
39. https://www.ibiblio.org/hyperwar/USN/ref/AirGunnery/GUNS.html
40. https://en.wikipedia.org/wiki/M2_Browning
41. https://www.americanrifleman.org/articles/2021/1/4/unsung-the-anm2-50-cal-machine-gun-in-world-war-ii
42. https://smallarmsreview.com/?p=4717
43. https://en.wikipedia.org/wiki/Berezin_UB
44. https://en.wikipedia.org/wiki/Ho-103_machine_gun
45. https://en.wikipedia.org/wiki/Type_3_aircraft_machine_gun
46. https://lonesentry.com/articles/ttt/mg151-aircraft-weapon-ww2.html
47. https://en.wikipedia.org/wiki/Becker_Type_M2_20_mm_cannon
48. https://ww2aircraft.net/forum/threads/ammunition-link-and-complete-round-weights.28513/
49. https://en.wikipedia.org/wiki/MG_FF_cannon
50. https://airpages.ru/eng/lw/mgff.shtml
51. https://en.wikipedia.org/wiki/ShVAK_cannon
52. https://www.armedconflicts.com/-t41902
53. https://en.wikipedia.org/wiki/Hispano-Suiza_HS.404
54. https://www.armedconflicts.com/12507-19968-35430-35069-20108-21313-31885-26059-22238-27231-38306-30770-t34295
55. https://en.wikipedia.org/wiki/Ho-1_cannon
56. https://www.armedconflicts.com/12507-3-35430-35069-20108-21313-31885-22266-23450-27231-38306-30770-t93703
57. https://airpages.ru/eng/lw/mg151.shtml
58. https://www.armedconflicts.com/GBR-Hispano-Mk-II-t179385
59. https://www.ibiblio.org/hyperwar/USA/ref/TM/pdfs/TM9-227.pdf
60. https://www.govinfo.gov/content/pkg/GOVPUB-W-d2c69b1ebff44252aebc72ca4a734b79/html/GOVPUB-W-d2c69b1ebff44252aebc72ca4a734b79.htm
61. https://bulletpicker.com/pdf/Index-of-Aeronautical-Equipment-Volume-5-Armament.pdf
62. https://apps.dtic.mil/sti/pdfs/AD0702567.pdf
63. https://apps.dtic.mil/sti/pdfs/AD0702566.pdf
64. https://www.armedconflicts.com/-t34296
65. https://www.armedconflicts.com/5-t31309
66. https://en.wikipedia.org/wiki/Ho-5_cannon
67. https://airpages.ru/eng/ru/b20.shtml
68. https://www.armedconflicts.com/B-20-t33537
69. https://navweaps.com/Weapons/WNUS_20mm_mk16.php
70. https://eugeneleeslover.com/USNAVY/CHAPTER-9-B.html
71. https://apps.dtic.mil/sti/pdfs/ADA955368.pdf
72. https://mail.saairforce.co.za/the-airforce/weapons/44/mk-5-20mm-hispano-cannon
73. https://www.armedconflicts.com/Hispano-Mk-V-cal-0-79in-t179405
74. https://www.oocities.org/CapeCanaveral/Hangar/8217/fgun/fgun-po.html
75. https://en.wikipedia.org/wiki/M39_cannon
76. https://en.wikipedia.org/wiki/Colt_Mk_12_cannon
77. https://www.armedconflicts.com/NS-23-t33539
78. https://airpages.ru/eng/ru/ns23.shtml
79. https://en.wikipedia.org/wiki/Nudelman-Rikhter_NR-23
80. https://www.armedconflicts.com/-t10870
81. https://en.wikipedia.org/wiki/Afanasev_Makarov_AM-23
82. https://www.armedconflicts.com/-t179754
83. https://www.armedconflicts.com/-t34352
84. https://www.armedconflicts.com/-t16316
85. https://en.wikipedia.org/wiki/MK_103_cannon
86. https://airpages.ru/eng/lw/mk103.shtml
87. https://en.wikipedia.org/wiki/Ho-155_cannon
88. https://www.armedconflicts.com/-t34353
89. https://en.wikipedia.org/wiki/Mauser_MG_213
90. https://en.wikipedia.org/wiki/30_mm_Aden
91. https://www.militarysystems-tech.com/sites/militarysystems/files/supplier_docs/ADEN%2030.pdf
92. https://en.wikipedia.org/wiki/DEFA_552
93. https://en.wikipedia.org/wiki/Nudelman-Rikhter_NR-30
94. https://en.wikipedia.org/wiki/COW_37_mm_gun
95. https://en.wikipedia.org/wiki/M4_autocannon
96. https://en.wikipedia.org/wiki/Shpitalny_Sh-37
97. https://ww2aircraft.net/forum/threads/ussr-aircraft-weapons.13780/page-2
98. https://en.wikipedia.org/wiki/Ho-203_cannon
99. https://en.wikipedia.org/wiki/BK_3,7
100. https://warbirdsresourcegroup.org/LRG/luftwaffe_barrel_armaments_bk37.html
101. https://ww2aircraft.net/forum/threads/usaaf-us-navy-guns-since-1930.17022/latest
102. https://apps.dtic.mil/sti/tr/pdf/AD0004232.pdf
103. https://forum.warthunder.com/t/ns-37/236174
104. https://airpages.ru/eng/ru/ns37.shtml
105. https://en.wikipedia.org/wiki/Ho-204_cannon
106. https://en.wikipedia.org/wiki/Nudelman_N-37
107. https://www.wikiwand.com/en/1.59-inch_Breech-Loading_Vickers_Q.F._Gun,_Mk_II
108. https://www.usni.org/magazines/naval-history/1989/april/technical-report-davis-gun-u-s-navy-first
109. https://en.wikipedia.org/wiki/Vickers_S
110. https://en.wikipedia.org/wiki/Ho-301_cannon
111. https://discuss.ww2incolor.com/t/soviet-aircraft-weapons/2729?page=4
112. https://old-wiki.warthunder.com/Vickers_P_(47_mm)
113. https://en.wikipedia.org/wiki/Rheinmetall_BK-5
114. https://en.wikipedia.org/wiki/MK_214A_cannon
115. https://guns.fandom.com/wiki/MK_112
116. https://en.wikipedia.org/wiki/MK_115_cannon
117. https://discuss.ww2incolor.com/t/luftwaffe-cannons-machineguns/1953?page=10
118. https://en.wikipedia.org/wiki/Davis_gun
119. https://www.airandspace.si.edu/collection-objects/recoilless-gun-davis-25-aero-6-pdr-mk-xii-felixstowe-f5l/nasm_A19240007013
120. https://navweaps.com/Weapons/WNBR_6pounder_m2a.php
121. https://aerospaceweb.org/question/weapons/q0174.shtml
122. https://en.wikipedia.org/wiki/Ho-401_cannon
123. https://forum.warthunder.com/t/saab-b-18-with-57mm/293763
124. https://en.wikipedia.org/wiki/Bofors_57_mm_m/47_aircraft_gun
125. https://en.wikipedia.org/wiki/N-57/OKB-16-57
126. https://ww2aircraft.net/forum/threads/ussr-aircraft-weapons.13780/page-5
127. https://ibiblio.org/hyperwar/USN/ref/MG/I/MG-4.html
128. https://en.wikipedia.org/wiki/Vickers_machine_gun
129. https://www.govinfo.gov/content/pkg/GOVPUB-W-e5eb1c280dd523b546308e31c086ad52/html/GOVPUB-W-e5eb1c280dd523b546308e31c086ad52.htm
130. https://navweaps.com/Weapons/WNFR_57-60_m1951.php
131. https://en.wikipedia.org/wiki/Henschel_Hs_129
132. https://ww2aircraft.net/forum/threads/alternative-airborne-guns.54672/page-2?amp=1
133. https://en.wikipedia.org/wiki/75_mm_Gun_(US)
134. https://oldmachinepress.com/2013/05/12/beech-aircraft-company-xa-38-grizzly/
135. https://old-wiki.warthunder.com/M10_(75_mm)
136. https://www.usni.org/magazines/naval-history/2018/april/armaments-innovation-davis-gun
137. https://www.navweaps.com/Weapons/WNRussian_57mm-78_zif-31.php
138. https://modernfirearms.net/en/machineguns/germany-machineguns/mg-08-mg-0815-mg-0818-eng/
139. https://www.navweaps.com/Weapons/WNUS_4cm-56_mk12.php
140. https://docs.bartonccc.edu/infoserv/Tanner/Laptop%20Files/Unit%20Armorer%20Course/SMALL%20ARMS%20TMs/M2/M2-10.pdf
141. https://apps.dtic.mil/sti/pdfs/AD0838748.pdf
142. https://cdn.shopify.com/s/files/1/1343/9895/files/Pages_from_Army-Navy_Index_of_Aeronautical_Equipment_-_Volume_5_-_Armament_Section_2.1_Gunnery.pdf
143. https://www.forgottenweapons.com/wp-content/uploads/Lewis/Lewis%20Gun%20Mechanism%20Made%20Easy.pdf
144. https://ww2aircraft.net/forum/threads/ww2-aircraft-gun-specifications.16005/?amp=1
145. https://ww2aircraft.net/forum/threads/lancaster-turret.4834/
146. https://ww2aircraft.net/forum/threads/tare-weight-data-lancaster-x-kb-721.56134/
147. https://canadianmuseumofflight.ca/2022/05/11/frazer-nash-fn5-gun-turret/
148. https://www.warbirdinformationexchange.org/phpBB3/viewtopic.php?p=649296
149. https://ww2aircraft.net/forum/threads/raf-aircraft-gun-turret-bristol-b17-info-manual-needed.40033/
150. https://canadianmuseumofflight.ca/2022/05/09/bristol-mk-iv-upper-gun-turret/
151. https://www.pprune.org/aviation-history-nostalgia/631457-10-foot-diameter-turrets.html
152. https://en.wikipedia.org/wiki/Nash_%26_Thompson
153. https://secretprojects.co.uk/threads/parnall-type-381-project.20030
154. https://cdn.shopify.com/s/files/1/1343/9895/files/Pages_from_Army-Navy_Index_of_Aeronautical_Equipment_-_Volume_5_-_Armament_Section_2.2_Gunnery-Turrets.pdf
155. https://hangarthirteen.org/?p=11153
156. https://www.twz.com/air/this-is-what-it-took-to-defend-a-b-17-bomber.md
157. https://ibiblio.org/hyperwar/USN/ref/AirGunnery/TURRETS3.html
158. https://ibiblio.org/hyperwar/USN/ref/AirGunnery/TURRETS5.html
159. http://hangarthirteen.org/wp-content/uploads/2020/08/11-45G-1-Handbook-for-Sperry-Lower-Ball-Turrets-A-2-A-2A-A-13.pdf
160. https://groups.google.com/g/soc.history.war.world-war-ii/c/iJMYiKoGJJo
161. https://freepages.rootsweb.com/~josephkennedy/military/sperry_ball_turret.htm
162. https://www.alternatehistory.com/forum/threads/can-the-xb-19-produced-in-quantity.476626/page-3
163. https://ibiblio.org/hyperwar/USN/ref/AirGunnery/TURRETS4.html
164. https://www.wingsmuseum.co.uk/2024/03/a-rare-b-24-liberator-rear-gun-turret/
165. https://www.lonesentry.com/blog/?p=5654
166. https://ordnance.com/asg-15-b-52g-bomber-quad-50cal-tail-gun-turret.html
167. https://wunderwaffe.narod.ru/Magazine/AK/2006_06/02.htm
168. https://modelist-konstruktor.com/aviacziya/odin-iz-luchshix-v-mire-frontovoj-reaktivnyj-bombardirovshhik-il-28
169. https://dingeraviation.net/bpp100/bpp92.html
170. https://bombercommandmuseumarchives.ca/airgunners3.html
171. https://cairdpublications.com/scrap/Rose/Rose.htm
172. https://ibiblio.org/hyperwar/USN/ref/AirGunnery/TURRETS.html
173. https://nuke.fas.org/guide/usa/airdef/p-61.htm
174. https://en.wikipedia.org/wiki/Bell_YFM-1_Airacuda
175. https://en.wikipedia.org/wiki/Ilyushin_Il-40
176. https://en.wikipedia.org/wiki/Ilyushin_Il-22
177. https://military.wikireading.ru/h1GhEUXy3M
178. https://aviadejavu.ru/Site/Crafts/Craft20372.htm
179. https://aviadejavu.ru/Site/Crafts/Craft20759.htm
180. https://coollib.net/b/297450/read
181. https://airpages.ru/ru/tu2_02.shtml
182. https://www.iwm.org.uk/collections/item/object/205049247
183. https://www.historyofwar.org/articles/weapons_douglas_XB-19.html
184. https://en.wikipedia.org/wiki/M45_quad_mount
185. https://www.quartermastersection.com/american/artillery/9/50calQuad
186. https://www.afvdatabase.com/usa/mgmcm16.html
187. https://afvdatabase.com/usa/mgmcm14.html
188. https://www.navweaps.com/Weapons/WNBR_6pounder_m2a.php
189. https://www.navweaps.com/Weapons/WNGER_37mm-69_mk42.php
190. https://www.navweaps.com/Weapons/WNGER_37mm-57_mk43.php
191. https://www.navweaps.com/Weapons/WNGER_37mm-83_skc30.php
192. https://www.navweaps.com/Weapons/WNRussian_37mm-67_70-K.php
193. https://www.navweaps.com/Weapons/WNFR_57-60_m1951.php
194. https://www.navweaps.com/Weapons/WNUS_2cm-70_mk234.php
195. https://afvdatabase.com/usa/lacm8.html
196. https://afvdatabase.com/usa/t17e1.html
197. https://afvdatabase.com/usa/m42duster.html
198. https://en.wikipedia.org/wiki/ZSU-57-2
199. https://tanks-encyclopedia.com/3-7-cm-flak-43-in-keksdose-turm-auf-pz-kpfw-iii-fahrgestell/
200. https://ibccdigitalarchive.lincoln.ac.uk/collections/document/18211
201. https://saemobilus.sae.org/papers/comparison-hydraulic-electrical-accessory-systems-aircraft-440154
202. https://www.ibiblio.org/hyperwar/USN/ref/AirGunnery/TURRETS3.html
203. https://rosap.ntl.bts.gov/view/dot/81350/dot_81350_DS1.pdf
204. https://ntrs.nasa.gov/api/citations/19930086114/downloads/19930086114.pdf
205. https://saemobilus.sae.org/papers/reduction-vulnerability-aircraft-hydraulic-systems-450074
206. https://superborg.de/dluftt6250.htm

[1]: http://pvo.guns.ru/book/uvz/index.htm
[2]: https://www.eugeneleeslover.com/ENGINEERING/OP1112/OP-1112_Gun_Mount.pdf
[3]: https://archive.warbirdinformationexchange.org/archives/post29711.html
[4]: https://en.wikipedia.org/wiki/Nudelman-Suranov_NS-45
[5]: https://www.geocities.ws/gustin_e/fgun/fgun-pe.html
[6]: https://ww2aircraft.net/forum/threads/awesome-mosquito-with-57mm-autocannon.9457/
[7]: https://www.theshermantank.com/wp-content/uploads/M3-gun-Data.pdf
[8]: https://dingeraviation.net/machineguns/aircraftmguns.htm
[9]: https://en.wikipedia.org/wiki/MG_131_machine_gun
[10]: https://lonesentry.com/manuals/tme30/ch7sec9sub3.html
[11]: https://apps.dtic.mil/sti/trecms/pdf/ADA953129.pdf
[12]: https://ibiblio.org/hyperwar/USN/ref/MG/I/MG-B.html
[13]: https://airpages.ru/eng/ru/ub127.shtml
[14]: https://lonesentry.com/articles/ttt34/japanese-12-7-mm-aircraft-machine-gun.html
[15]: https://en.wikipedia.org/wiki/Type_99_cannon
[16]: https://airpages.ru/eng/ru/shvak20.shtml
[17]: https://warbirdsresourcegroup.org/LRG/mg151.html
[18]: https://www.armedconflicts.com/MK-108-t10848
[19]: https://airpages.ru/eng/lw/mk108.shtml
[20]: https://airpages.ru/eng/ru/vya23.shtml
[21]: https://en.wikipedia.org/wiki/Volkov-Yartsev_VYa-23
[22]: https://www.navweaps.com/Weapons/WNUS_37mm-56_m4.php
[23]: https://ibiblio.org/hyperwar/USN/ref/MG/I/MG-5.html
[24]: https://www.pprune.org/military-aviation/586169-tsetse-mosquito-fb-mk-xvi.html
[25]: https://www.oocities.org/CapeCanaveral/Hangar/8217/fgun/fgun-bi.html
[26]: https://ww2aircraft.net/forum/threads/luftwaffe-cannons-and-machineguns-topic.6368/page-7
[27]: https://www.bulletpicker.com/pdf/Handbook-of-Aircraft%20Armament.pdf
[28]: https://www.koreanwaronline.com/history/BrowningMG/T1205S1.HTM
[29]: https://ibiblio.org/hyperwar/USN/ref/AircraftArmament/index.html
[30]: https://airpages.ru/eng/ru/shkas.shtml
[31]: https://forum.il2sturmovik.com/topic/70201-world-war-2-fighter-armament-effectiveness/
[32]: https://www.britishempire.co.uk/forces/rafarmaments/machineguns/rafmachinegunlewis3.htm
[33]: https://en.wikipedia.org/wiki/Type_92_machine_gun
[34]: https://en.wikipedia.org/wiki/Vickers_K_machine_gun
[35]: https://modernfirearms.net/en/machineguns/great-britain-machineguns/vickers-g-o-eng/
[36]: https://en.wikipedia.org/wiki/Breda-SAFAT_machine_gun
[37]: https://en.wikipedia.org/wiki/Parabellum_MG_14
[38]: https://navweaps.com/Weapons/WNUS_50cal-M2_MG.php
[39]: https://www.ibiblio.org/hyperwar/USN/ref/AirGunnery/GUNS.html
[40]: https://en.wikipedia.org/wiki/M2_Browning
[41]: https://www.americanrifleman.org/articles/2021/1/4/unsung-the-anm2-50-cal-machine-gun-in-world-war-ii
[42]: https://smallarmsreview.com/?p=4717
[43]: https://en.wikipedia.org/wiki/Berezin_UB
[44]: https://en.wikipedia.org/wiki/Ho-103_machine_gun
[45]: https://en.wikipedia.org/wiki/Type_3_aircraft_machine_gun
[46]: https://lonesentry.com/articles/ttt/mg151-aircraft-weapon-ww2.html
[47]: https://en.wikipedia.org/wiki/Becker_Type_M2_20_mm_cannon
[48]: https://ww2aircraft.net/forum/threads/ammunition-link-and-complete-round-weights.28513/
[49]: https://en.wikipedia.org/wiki/MG_FF_cannon
[50]: https://airpages.ru/eng/lw/mgff.shtml
[51]: https://en.wikipedia.org/wiki/ShVAK_cannon
[52]: https://www.armedconflicts.com/-t41902
[53]: https://en.wikipedia.org/wiki/Hispano-Suiza_HS.404
[54]: https://www.armedconflicts.com/12507-19968-35430-35069-20108-21313-31885-26059-22238-27231-38306-30770-t34295
[55]: https://en.wikipedia.org/wiki/Ho-1_cannon
[56]: https://www.armedconflicts.com/12507-3-35430-35069-20108-21313-31885-22266-23450-27231-38306-30770-t93703
[57]: https://airpages.ru/eng/lw/mg151.shtml
[58]: https://www.armedconflicts.com/GBR-Hispano-Mk-II-t179385
[59]: https://www.ibiblio.org/hyperwar/USA/ref/TM/pdfs/TM9-227.pdf
[60]: https://www.govinfo.gov/content/pkg/GOVPUB-W-d2c69b1ebff44252aebc72ca4a734b79/html/GOVPUB-W-d2c69b1ebff44252aebc72ca4a734b79.htm
[61]: https://bulletpicker.com/pdf/Index-of-Aeronautical-Equipment-Volume-5-Armament.pdf
[62]: https://apps.dtic.mil/sti/pdfs/AD0702567.pdf
[63]: https://apps.dtic.mil/sti/pdfs/AD0702566.pdf
[64]: https://www.armedconflicts.com/-t34296
[65]: https://www.armedconflicts.com/5-t31309
[66]: https://en.wikipedia.org/wiki/Ho-5_cannon
[67]: https://airpages.ru/eng/ru/b20.shtml
[68]: https://www.armedconflicts.com/B-20-t33537
[69]: https://navweaps.com/Weapons/WNUS_20mm_mk16.php
[70]: https://eugeneleeslover.com/USNAVY/CHAPTER-9-B.html
[71]: https://apps.dtic.mil/sti/pdfs/ADA955368.pdf
[72]: https://mail.saairforce.co.za/the-airforce/weapons/44/mk-5-20mm-hispano-cannon
[73]: https://www.armedconflicts.com/Hispano-Mk-V-cal-0-79in-t179405
[74]: https://www.oocities.org/CapeCanaveral/Hangar/8217/fgun/fgun-po.html
[75]: https://en.wikipedia.org/wiki/M39_cannon
[76]: https://en.wikipedia.org/wiki/Colt_Mk_12_cannon
[77]: https://www.armedconflicts.com/NS-23-t33539
[78]: https://airpages.ru/eng/ru/ns23.shtml
[79]: https://en.wikipedia.org/wiki/Nudelman-Rikhter_NR-23
[80]: https://www.armedconflicts.com/-t10870
[81]: https://en.wikipedia.org/wiki/Afanasev_Makarov_AM-23
[82]: https://www.armedconflicts.com/-t179754
[83]: https://www.armedconflicts.com/-t34352
[84]: https://www.armedconflicts.com/-t16316
[85]: https://en.wikipedia.org/wiki/MK_103_cannon
[86]: https://airpages.ru/eng/lw/mk103.shtml
[87]: https://en.wikipedia.org/wiki/Ho-155_cannon
[88]: https://www.armedconflicts.com/-t34353
[89]: https://en.wikipedia.org/wiki/Mauser_MG_213
[90]: https://en.wikipedia.org/wiki/30_mm_Aden
[91]: https://www.militarysystems-tech.com/sites/militarysystems/files/supplier_docs/ADEN%2030.pdf
[92]: https://en.wikipedia.org/wiki/DEFA_552
[93]: https://en.wikipedia.org/wiki/Nudelman-Rikhter_NR-30
[94]: https://en.wikipedia.org/wiki/COW_37_mm_gun
[95]: https://en.wikipedia.org/wiki/M4_autocannon
[96]: https://en.wikipedia.org/wiki/Shpitalny_Sh-37
[97]: https://ww2aircraft.net/forum/threads/ussr-aircraft-weapons.13780/page-2
[98]: https://en.wikipedia.org/wiki/Ho-203_cannon
[99]: https://en.wikipedia.org/wiki/BK_3,7
[100]: https://warbirdsresourcegroup.org/LRG/luftwaffe_barrel_armaments_bk37.html
[101]: https://ww2aircraft.net/forum/threads/usaaf-us-navy-guns-since-1930.17022/latest
[102]: https://apps.dtic.mil/sti/tr/pdf/AD0004232.pdf
[103]: https://forum.warthunder.com/t/ns-37/236174
[104]: https://airpages.ru/eng/ru/ns37.shtml
[105]: https://en.wikipedia.org/wiki/Ho-204_cannon
[106]: https://en.wikipedia.org/wiki/Nudelman_N-37
[107]: https://www.wikiwand.com/en/1.59-inch_Breech-Loading_Vickers_Q.F._Gun,_Mk_II
[108]: https://www.usni.org/magazines/naval-history/1989/april/technical-report-davis-gun-u-s-navy-first
[109]: https://en.wikipedia.org/wiki/Vickers_S
[110]: https://en.wikipedia.org/wiki/Ho-301_cannon
[111]: https://discuss.ww2incolor.com/t/soviet-aircraft-weapons/2729?page=4
[112]: https://old-wiki.warthunder.com/Vickers_P_%2847_mm%29
[113]: https://en.wikipedia.org/wiki/Rheinmetall_BK-5
[114]: https://en.wikipedia.org/wiki/MK_214A_cannon
[115]: https://guns.fandom.com/wiki/MK_112
[116]: https://en.wikipedia.org/wiki/MK_115_cannon
[117]: https://discuss.ww2incolor.com/t/luftwaffe-cannons-machineguns/1953?page=10
[118]: https://en.wikipedia.org/wiki/Davis_gun
[119]: https://www.airandspace.si.edu/collection-objects/recoilless-gun-davis-25-aero-6-pdr-mk-xii-felixstowe-f5l/nasm_A19240007013
[120]: https://navweaps.com/Weapons/WNBR_6pounder_m2a.php
[121]: https://aerospaceweb.org/question/weapons/q0174.shtml
[122]: https://en.wikipedia.org/wiki/Ho-401_cannon
[123]: https://forum.warthunder.com/t/saab-b-18-with-57mm/293763
[124]: https://en.wikipedia.org/wiki/Bofors_57_mm_m/47_aircraft_gun
[125]: https://en.wikipedia.org/wiki/N-57/OKB-16-57
[126]: https://ww2aircraft.net/forum/threads/ussr-aircraft-weapons.13780/page-5
[127]: https://ibiblio.org/hyperwar/USN/ref/MG/I/MG-4.html
[128]: https://en.wikipedia.org/wiki/Vickers_machine_gun
[129]: https://www.govinfo.gov/content/pkg/GOVPUB-W-e5eb1c280dd523b546308e31c086ad52/html/GOVPUB-W-e5eb1c280dd523b546308e31c086ad52.htm
[130]: https://navweaps.com/Weapons/WNFR_57-60_m1951.php
[131]: https://en.wikipedia.org/wiki/Henschel_Hs_129
[132]: https://ww2aircraft.net/forum/threads/alternative-airborne-guns.54672/page-2?amp=1
[133]: https://en.wikipedia.org/wiki/75_mm_Gun_%28US%29
[134]: https://oldmachinepress.com/2013/05/12/beech-aircraft-company-xa-38-grizzly/
[135]: https://old-wiki.warthunder.com/M10_%2875_mm%29
[136]: https://www.usni.org/magazines/naval-history/2018/april/armaments-innovation-davis-gun
[137]: https://www.navweaps.com/Weapons/WNRussian_57mm-78_zif-31.php
[138]: https://modernfirearms.net/en/machineguns/germany-machineguns/mg-08-mg-0815-mg-0818-eng/
[139]: https://www.navweaps.com/Weapons/WNUS_4cm-56_mk12.php
[140]: https://docs.bartonccc.edu/infoserv/Tanner/Laptop%20Files/Unit%20Armorer%20Course/SMALL%20ARMS%20TMs/M2/M2-10.pdf
[141]: https://apps.dtic.mil/sti/pdfs/AD0838748.pdf
[142]: https://cdn.shopify.com/s/files/1/1343/9895/files/Pages_from_Army-Navy_Index_of_Aeronautical_Equipment_-_Volume_5_-_Armament_Section_2.1_Gunnery.pdf
[143]: https://www.forgottenweapons.com/wp-content/uploads/Lewis/Lewis%20Gun%20Mechanism%20Made%20Easy.pdf
[144]: https://ww2aircraft.net/forum/threads/ww2-aircraft-gun-specifications.16005/?amp=1
[145]: https://ww2aircraft.net/forum/threads/lancaster-turret.4834/
[146]: https://ww2aircraft.net/forum/threads/tare-weight-data-lancaster-x-kb-721.56134/
[147]: https://canadianmuseumofflight.ca/2022/05/11/frazer-nash-fn5-gun-turret/
[148]: https://www.warbirdinformationexchange.org/phpBB3/viewtopic.php?p=649296
[149]: https://ww2aircraft.net/forum/threads/raf-aircraft-gun-turret-bristol-b17-info-manual-needed.40033/
[150]: https://canadianmuseumofflight.ca/2022/05/09/bristol-mk-iv-upper-gun-turret/
[151]: https://www.pprune.org/aviation-history-nostalgia/631457-10-foot-diameter-turrets.html
[152]: https://en.wikipedia.org/wiki/Nash_%26_Thompson
[153]: https://secretprojects.co.uk/threads/parnall-type-381-project.20030
[154]: https://cdn.shopify.com/s/files/1/1343/9895/files/Pages_from_Army-Navy_Index_of_Aeronautical_Equipment_-_Volume_5_-_Armament_Section_2.2_Gunnery-Turrets.pdf
[155]: https://hangarthirteen.org/?p=11153
[156]: https://www.twz.com/air/this-is-what-it-took-to-defend-a-b-17-bomber.md
[157]: https://ibiblio.org/hyperwar/USN/ref/AirGunnery/TURRETS3.html
[158]: https://ibiblio.org/hyperwar/USN/ref/AirGunnery/TURRETS5.html
[159]: http://hangarthirteen.org/wp-content/uploads/2020/08/11-45G-1-Handbook-for-Sperry-Lower-Ball-Turrets-A-2-A-2A-A-13.pdf
[160]: https://groups.google.com/g/soc.history.war.world-war-ii/c/iJMYiKoGJJo
[161]: https://freepages.rootsweb.com/~josephkennedy/military/sperry_ball_turret.htm
[162]: https://www.alternatehistory.com/forum/threads/can-the-xb-19-produced-in-quantity.476626/page-3
[163]: https://ibiblio.org/hyperwar/USN/ref/AirGunnery/TURRETS4.html
[164]: https://www.wingsmuseum.co.uk/2024/03/a-rare-b-24-liberator-rear-gun-turret/
[165]: https://www.lonesentry.com/blog/?p=5654
[166]: https://ordnance.com/asg-15-b-52g-bomber-quad-50cal-tail-gun-turret.html
[167]: https://wunderwaffe.narod.ru/Magazine/AK/2006_06/02.htm
[168]: https://modelist-konstruktor.com/aviacziya/odin-iz-luchshix-v-mire-frontovoj-reaktivnyj-bombardirovshhik-il-28
[169]: https://dingeraviation.net/bpp100/bpp92.html
[170]: https://bombercommandmuseumarchives.ca/airgunners3.html
[171]: https://cairdpublications.com/scrap/Rose/Rose.htm
[172]: https://ibiblio.org/hyperwar/USN/ref/AirGunnery/TURRETS.html
[173]: https://nuke.fas.org/guide/usa/airdef/p-61.htm
[174]: https://en.wikipedia.org/wiki/Bell_YFM-1_Airacuda
[175]: https://en.wikipedia.org/wiki/Ilyushin_Il-40
[176]: https://en.wikipedia.org/wiki/Ilyushin_Il-22
[177]: https://military.wikireading.ru/h1GhEUXy3M
[178]: https://aviadejavu.ru/Site/Crafts/Craft20372.htm
[179]: https://aviadejavu.ru/Site/Crafts/Craft20759.htm
[180]: https://coollib.net/b/297450/read
[181]: https://airpages.ru/ru/tu2_02.shtml
[182]: https://www.iwm.org.uk/collections/item/object/205049247
[183]: https://www.historyofwar.org/articles/weapons_douglas_XB-19.html
[184]: https://en.wikipedia.org/wiki/M45_quad_mount
[185]: https://www.quartermastersection.com/american/artillery/9/50calQuad
[186]: https://www.afvdatabase.com/usa/mgmcm16.html
[187]: https://afvdatabase.com/usa/mgmcm14.html
[188]: https://www.navweaps.com/Weapons/WNBR_6pounder_m2a.php
[189]: https://www.navweaps.com/Weapons/WNGER_37mm-69_mk42.php
[190]: https://www.navweaps.com/Weapons/WNGER_37mm-57_mk43.php
[191]: https://www.navweaps.com/Weapons/WNGER_37mm-83_skc30.php
[192]: https://www.navweaps.com/Weapons/WNRussian_37mm-67_70-K.php
[193]: https://www.navweaps.com/Weapons/WNFR_57-60_m1951.php
[194]: https://www.navweaps.com/Weapons/WNUS_2cm-70_mk234.php
[195]: https://afvdatabase.com/usa/lacm8.html
[196]: https://afvdatabase.com/usa/t17e1.html
[197]: https://afvdatabase.com/usa/m42duster.html
[198]: https://en.wikipedia.org/wiki/ZSU-57-2
[199]: https://tanks-encyclopedia.com/3-7-cm-flak-43-in-keksdose-turm-auf-pz-kpfw-iii-fahrgestell/
[200]: https://ibccdigitalarchive.lincoln.ac.uk/collections/document/18211
[201]: https://saemobilus.sae.org/papers/comparison-hydraulic-electrical-accessory-systems-aircraft-440154
[202]: https://www.ibiblio.org/hyperwar/USN/ref/AirGunnery/TURRETS3.html
[203]: https://rosap.ntl.bts.gov/view/dot/81350/dot_81350_DS1.pdf
[204]: https://ntrs.nasa.gov/api/citations/19930086114/downloads/19930086114.pdf
[205]: https://saemobilus.sae.org/papers/reduction-vulnerability-aircraft-hydraulic-systems-450074
[206]: https://superborg.de/dluftt6250.htm
