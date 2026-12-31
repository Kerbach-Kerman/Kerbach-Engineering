# How much airframe reinforcement big aircraft guns needed, 20 to 105 mm, 1914 to 1955

For the aircraft gun designer in a Kerbal Space Program part mod. Written December 30, 2026. It stands alone: no other file is needed to use it.

## 1. The short answer

**Your rule is too light at 20 and 30 mm, about right from 37 to 45 mm, and too heavy from 57 mm up. The shape of the rule is wrong, not only its factor:** real extra weight followed the gun's weight, not its recoil energy.

**Use this instead**

```
fixed gun:             extra_kg = 0.40 x bare gun_kg        (believe 0.25 to 0.60)
gun in a powered turret: extra_kg = 0.10 x (guns_kg + turret structure_kg), no doubling
simple turning mount:  extra_kg = 1.0 x gun_kg              (hand pivot, waist or side mount, no dome)
```

"Extra" is everything beyond the bare gun except ammunition and armor: feed or drum, mount, cradle, separate recoil gear, beams, fairing and stronger frames. About 0.35 of the 0.40 is that hardware. The other 0.05 is for the airframe itself and is an estimate, because **no source was found that weighs the strengthened spars, frames or skin of any wartime aircraft.**

| Size | Gun used for the comparison | Bare kg | Your total kg | New total kg | Your rule is | Real installation, no ammunition |
|---|---|---|---|---|---|---|
| 20 mm | Hispano Mk II | 50 | 50 | 70 | **too light by 29%** | ×1.36 on the Vampire: [52.6 for a 38.8 kg gun E][1]; ×1.9 in Bf 109 gondolas: [78.5 for 42 E*][2] |
| 30 mm | MK 103, with brake | 141 | 141 | 197 | **too light by 29%** | [160 P*][3] |
| 37 mm | NS-37 | 160 | 235 | 224 | about right (+5%) | [204 to 230 E][4] |
| 45 mm | NS-45, your figure | 153 | 216 | 214 | about right (+1%) | not found |
| 57 mm | Molins, your figure | 487 | 914 | 682 | **too heavy by 34%** | [654 to 700 E*][5], autoloader included |
| 60 mm | your designer gun | 576 | 1,057 | 806 | **too heavy by 31%** | none existed |
| 75 mm | your designer gun † | 943 | 1,862 | 1,321 | **too heavy by 41%** | for lighter guns: [588 for a 405 kg gun P][6] (B-25G), [740 for 490 M][7] (Ki-109) |
| 102 mm | your designer gun † | 1,589 | 3,349 | 2,224 | **too heavy by 51%** | [about 1,500 P][8] (P.108A, gun with recoil gear) |
| 120 mm | your designer gun † | 2,416 | 5,318 | 3,382 | **too heavy by 57%** | none found; extrapolated |

All new totals are estimates. **Above 75 mm they are extrapolated**, and at 60 mm no aircraft gun existed. The new totals are good to about -25% and +30% for the eleven installations tested (section 5.3).

† You gave only the totals, so I worked back to the bare gun with the mod's own rules and the 807 m/s that reproduces your 60 mm gun: shells of 6.7, 12 and 19 kg. If your bare guns differ, use 1.4 x your own figure.

**Your named guns**

| Gun | Bare, yours | Yours with reinforcement | Use instead | Why |
|---|---|---|---|---|
| NS-45 | 153 | 216 | **214** (190 to 245) | Right, by luck of the brake term. But the gun itself failed to reach service in the Yak-9K |
| Molins 57 mm | 487 | 914 | **680** (610 to 780) | Real parts add up to about 677 kg without ammunition: [635 P*][9] with its autoloader and about [42 E*][5] for the bar |
| BK 7,5 | 1,000 | 1,381 | **1,200** | [1,200 P][10] is the published figure for pod, recoil gear and autoloader together. It damaged the airframe in long use, so do not go lower |
| Ansaldo 102 mm | 1,500 | 3,344 | **1,575 to 1,650** | [1,500 P][8] already holds the recoil system. Add only 5 to 10% for the airframe |
| Dome turret, two 60 mm | 1,152 (guns) | 5,176 | **about 3,550** empty | Your figure counts the cradle twice, see section 4.3 |

**How much this rests on.** Eleven working installations have a real figure for part of the extra weight. Only two of the eleven are big hand-loaded guns with a figure for the cradle, four (these two among them) are lower limits because the fixed parts were never listed, and four come from flight-simulator data sheets. None weighs the airframe's own strengthening. Treat 0.40 as good to a factor of about two for a single gun's extra weight, but much better for the total.

### How to read the tables

- Every figure is a link to its source. **M** is measured (weighed or tested), **P** published (a manual, book or site states it), **E** estimated (worked out or judged; the text says from what). An asterisk, as in P*, marks a weak source: a forum, a game or a flight simulator.
- Weights are for **one gun** unless the text says otherwise. Two figures with a slash mean that sources disagree.
- "not found" means searched for and not found. It does not mean zero.
- Many sites copy the same few books, so two links are not always two witnesses.
- "Why there" is often my reading of the layout, not a sourced statement. Year fields of German aircraft are approximate.

## 2. What the game does now, checked

**The rule can be reproduced.** Your four finished guns and the 60 mm gun fit it exactly with this method:

```
E_recoil = (shell_kg x velocity)^2 / (2 x bare gun_kg)      no powder gas, x 0.45 with a muzzle brake
```

| Gun | Your extra kg | Recoil energy it implies, J | Shell momentum it implies, N s | Matches |
|---|---|---|---|---|
| NS-45 | 63 | 1,200 | 903 with a brake | 1.06 kg at 850 m/s |
| Molins | 427 | 7,267 | 2,660, no brake | about 3.2 kg at 840 m/s |
| BK 7,5 | 381 | 6,500 | 5,375 with a brake | 6.8 kg at 790 m/s |
| Ansaldo 102 mm | 1,844 | 30,883 | 9,625, no brake | 13.75 kg at 700 m/s |
| Your 60 mm | 481 | 8,167 | 3,067, no brake | 3.8 kg at 807 m/s, and the 576 kg fits `4.8 x sqrt(E) + 0.33 x E` |

(All calculated. [13 kg at over 600 m/s P][8] is what was found for the real 102 mm gun, less than the game assumes.)

What is wrong with it:

1. **It divides by the bare gun's weight.** A light gun of the same power gets a huge penalty. The real B-25G gun ([405 P][11] kg, [6.67 P][11] kg at [600 P][11] m/s) would get +1,180 kg. Its real cradle and recoil gear weighed [183 E][6] kg.
2. **It leaves out the powder gas.** The US Army's design handbook adds charge weight x [1,433 m/s P][12]. That is about 20% of the kick at low velocity and up to half at high velocity.
3. **The 150 J threshold drops 20 and 30 mm guns to zero.** Every real 20 and 30 mm installation needed something, 7 to 37 kg a gun. Remove it.
4. **Force, not energy, loads the structure,** and force falls as the recoil stroke gets longer: F = E / stroke ([handbook P][12]). Big guns simply recoiled farther.

## 3. Part 1: real installations

113 installations and trials, 72 of them with enough evidence for a verdict. AC-130 and CH-47 are later than 1955 and are here only for comparison.

### 3.1 The gun and its recoil

Peak and mean forces are mixed in the sources; the source's own wording is in the text where it matters. Never compare a ground-stand peak with a mean.


**United States**

| Aircraft and gun | Year, built | Where, and why there | Bare gun kg | Shell kg | m/s | Rounds/min | Recoil kN | Stroke m | Brake |
|---|---|---|---|---|---|---|---|---|---|
| **North American B-25G**, 75 mm M4 on airplane mount M6, hand loaded | 1942, 400 ordered new + 58 to 63 or 65 rebuilt B-25C (sources differ: b-25history.org prints both 63 and 65) | nose, lower left, cradle running back under the pilot's seat; The bombardier's crawl tunnel gave room for recoil (https://b-25history.org/hangar/25g.htm) | [405 P][11] 75-mm gun assembly = tube 628 lb + breech ring 176 lb + breechblock 41 lb + small parts; NO cradle or recoil cylinders; [411 P][13] cannon, source says only 'weight' | [6.67 P][11] / [6.8 P][13] | [600 P][11] / [588 P][14] | not found | [61.5 E][11] MEAN force over the 21 in stroke, my calculation | [0.533 P][11] | not found |
| **North American B-25H / PBJ-1H**, 75 mm T13E1 (M5), concentric recoil gear, hand loaded | 1943, 1,000 ordered (https://airpages.ru/eng/us/b25h.shtml); built number not checked | nose, lower left, under the cockpit; As B-25G | [186 E*][15] INFERRED from the M6 tank gun, which was developed from the T13E1 | [6.67 P][11] / [6.8 P][13] | not found | not found | not found | not found | not found |
| **Beech XA-38 Grizzly**, 75 mm T9E2 gun, T13 feed, T15E1 mount (T15E1 / M10) | 1944, 2 | nose, fixed, barrel 0.61 m out of the nose; Aircraft was designed around the gun; nose swings open for service | not found | [6.8 P][16] | not found | not found | not found | not found | not found |
| **Douglas XA-26B / A-26B with 75 mm nose**, 75 mm T7, or 75 mm + 37 mm, or two 37 mm | 1943, 1 prototype; '35 built' is a forum claim | solid nose, 75 mm on the right (starboard) side; All-purpose exchangeable nose | not found | not found | not found | not found | not found | not found | not found |
| **Douglas B-18 with 75 mm field gun (Wright Field)**, 75 mm field gun ('M1898' in a photo caption, snippet only) | 1939, 1 | belly; First attempt to put a 75 mm gun in an aeroplane | not found | not found | not found | not found | not found | not found | not found |
| **Lockheed XP-58**, 75 mm M5 plus 2x.50, or 4x37 mm (proposed noses) | 1944, 1 | nose; Interchangeable heavy noses | not found | not found | not found | not found | not found | not found | not found |
| **Bell P-39D/K/L/M/N/Q**, 37 mm M4 (30-round endless belt) | 1941, not found | nose, firing through the propeller shaft; Engine behind the pilot leaves the nose free; on the centre line, so recoil goes straight into the fuselage beams | [96.6 P][17] gun AN-M4; [142 P][18] early (1935) model without feeder | [0.608 P][19] / [0.753 P][19] | [610 P][17] / [556 P][17] | [150 P][17] | not found | [0.238 P][17] | not found |
| **Bell P-39D-1 / D-2 / P-400**, 20 mm M1 or Hispano, 60-round drum | 1941, not found | nose, through the propeller shaft; As P-39D | [46.3 P][20] basic gun, no adapter, feed, charger or trigger | not found | not found | not found | not found | not found | not found |
| **Bell P-63A/C**, 37 mm M4, later M10 | 1943, not found | nose, through the propeller shaft; as P-39 | [105 P][17] gun M10; [96.6 P][17] gun AN-M4 | not found | [610 P][17] | [165 P][17] | not found | [0.248 P][17] | not found |
| **Bell YFM-1 Airacuda**, 37 mm M4 in each engine nacelle, flexible, with a gunner; can be locked forward | 1937, 13 | front of each wing nacelle, flexible in a 25 degree cone; Bomber destroyer; pusher propellers leave the front of the nacelle free | [96.6 P][17] later production gun AN-M4 | not found | not found | not found | not found | not found | not found |
| **Bell P-63D**, 37 mm M9E1, high velocity, 48 rounds | 1945, 1 | nose, through the propeller shaft; as P-39 | [184 P][18] gun M9 | not found | [930 P*][21] | not found | not found | [0.273 P][18] | not found |
| **Lockheed YP-38 (37 mm) and P-38E on (20 mm)**, 37 mm M4 (15 rounds in three clips), then 20 mm Hispano (150 rounds) | 1940, not found | nose of the central pod; No propeller in the way; all guns together | [96.6 P][17] later 37 mm gun AN-M4 | not found | not found | not found | not found | not found | not found |
| **Vought F4U-1C**, 4x20 mm AN-M2 (US Hispano) | 1944, about 200 | wings; replaces six .50s | [46.3 P][20] basic gun, per gun | not found | not found | not found | [13.4 M][22] peak trunnion reaction, recoil, Edgewater T6E1 adapter, no magazine (retest); [12.5 M][22] same, first test; [26.1 M][23] greatest recoil trunnion reaction, French front-spring adapter; [59.5 M][23] greatest COUNTER-recoil trunnion reaction, French front-spring adapter | not found | [optional P][20] |
| **North American F-86F-2 GunVal**, 4x20 mm T-160 (M39) | 1952, 10 | nose, beside the air intake; replaces six .50s | [81 P][24] gun, per gun | not found | not found | [1,500 P][25] | not found | not found | not found |
| **Lockheed AC-130E PAVE AEGIS**, 105 mm M102 howitzer, modified, on a pallet and adapter plate (later comparison) | 1972, first aircraft of the later AC-130E/H fleet | left rear door, fires sideways; Paratroop door already an opening; took the place of the 40 mm gun and beacon radar | [665 P][26] 'gun recoiling weight' of the M102 as in the AC-130, i.e. barrel, breech and the parts that slide; [1,361 P][13] 'weighing around', whole M102 howitzer | not found | [488 P][27] | [3 P][27] / [8 P][13] | [48.5 P][26] 'Recoil load: ~10,900 lbs', 105 mm in the AC-130 | [1.14 P][27] / [1.32 P][27] | not found |
| **Lockheed AC-130 with 40 mm Bofors L/60**, 40 mm Bofors (later comparison) | 1970, several | left side, rear; side-firing gunship | not found | not found | not found | not found | not found | not found | not found |
| **Boeing CH-47C with two XM204 howitzers (DESIGN STUDY, never built)**, 105 mm XM204 soft-recoil howitzer | 1972, 0 | outside, one on each side, on retractable beams; Aerial artillery that can also fire from the ground | [1,701 P][28] left howitzer, complete as carried; [1,451 P][28] right howitzer, modified | not found | not found | not found | [22.2 P][28] mean firing load, rectangular pulse about 0.4 s; [162 P][28] LIMIT design load per gun, malfunction case; [130 P][28] misfire load | not found | not found |

**Britain**

| Aircraft and gun | Year, built | Where, and why there | Bare gun kg | Shell kg | m/s | Rounds/min | Recoil kN | Stroke m | Brake |
|---|---|---|---|---|---|---|---|---|---|
| **de Havilland Mosquito FB Mk XVIII 'Tsetse'**, Molins 6-pdr 7 cwt Class M Mk I | 1943, 18 (1 converted FB VI, HJ732, plus 17) | nose/belly: under the cockpit floor in the former cannon bay, 4 in to starboard of the centre line, pointing 3.75 deg down (Simons); it took the space of the four 20 mm cannon, so no spar had to be cut | [487 P*][9] gun without autoloader | [3.17 P][29] / [2.85 P][30] | [790 P][29] / [890 P*][9] / [900 P][31] | [55 P*][9] / [40 P*][32] | [35.6 P*][5] 'trunnion reaction as high as' 8,000 lb, i.e. peak at the trunnion | not found | not found |
| **de Havilland Mosquito with 32-pdr (3.7 in)**, 32-pdr / 3.7 in with Galliot muzzle brake | 1945, 1 airframe | nose/belly, in place of the Molins gun; feasibility trial | not found | [14.5 P][34] | [930 P][34] | not found | not found | not found | [yes P*][33] |
| **Hawker Hurricane Mk IID (and Mk IV)**, Vickers 40 mm Class S | 1942, not found | one in a pod under each wing; big, long gun with 15-round drum/belt would not fit in the wing; pods hang on wing pick-ups | [134 P][29] bare gun; [145 P][35] gun ('Mass 320 lb') | [1.13 P][29] / [1.36 P][35] | [615 P][29] / [570 P][35] | [100 P][35] | not found | not found | not found |
| **Hawker Hurricane II trial**, Rolls-Royce 40 mm BF/BH | 1941, trial | pod under each wing; as Vickers S | not found | not found | not found | not found | not found | not found | not found |
| **Bristol Beaufighter I R2055 (4th prototype)**, Vickers S (starboard) and Rolls-Royce BH (port) | 1941, 1 | belly, side by side, in the 20 mm cannon position; cannon bay already there | [134 P][29] bare gun; [145 P][35] gun ('Mass 320 lb') | [1.13 P][29] / [1.36 P][35] | [615 P][29] / [570 P][35] | [100 P][35] | not found | not found | not found |
| **North American Mustang I AM106**, Vickers S | 1942, 1 | pod under each wing; as Hurricane | [134 P][29] bare gun; [145 P][35] gun ('Mass 320 lb') | not found | not found | not found | not found | not found | not found |
| **Hawker Tempest V SN354**, Vickers Class P | 1945, 1 | streamlined pod under each wing on the bomb racks; the 20 mm guns removed; used existing bomb pick-ups | [260 P*][36] bare gun | [2.07 P*][36] | [808 P*][36] | not found | not found | not found | not found |
| **Vickers Wellington II prototype L4250**, Vickers S | 1940, 1 | turret, dorsal, one-man powered; heavy defensive gun for bombers | [134 P][29] bare gun; [145 P][35] gun ('Mass 320 lb') | [1.13 P][29] / [1.36 P][35] | [615 P][29] / [570 P][35] | [100 P][35] | not found | not found | not found |
| **Boeing Fortress IIA FK185**, Vickers S | 1944, 1 | turret, nose, all-electric Bristol B.16 mounting; forward fire against U-boats | [134 P][29] bare gun; [145 P][35] gun ('Mass 320 lb') | not found | not found | not found | not found | not found | not found |
| **Westland C.O.W. Gun Fighter (F.29/27)**, C.O.W. 1.5-pdr | 1930, 1 | fuselage beside the cockpit, fixed, firing steeply up; attack on bombers from below | [91 P][37] 'cradle, gun and breech', so a cradle may be INCLUDED; [112 P][38] weight | [0.65 P][37] | [594 P][37] | [90 P][37] / [135 P][38] | not found | not found | not found |
| **Vickers Type 161 (F.29/27)**, C.O.W. 1.5-pdr | 1931, 1 | nose of a pusher, fixed, firing steeply up; as above | [91 P][37] 'cradle, gun and breech', so a cradle may be INCLUDED; [112 P][38] weight | [0.65 P][37] | [594 P][37] | [90 P][37] / [135 P][38] | not found | not found | not found |
| **Westland Westbury (4/24)**, C.O.W. 1.5-pdr | 1927, not found | one trainable mount in the nose, one near-fixed mount aft of the wing firing up past it; bomber destroyer | [91 P][37] 'cradle, gun and breech', so a cradle may be INCLUDED; [112 P][38] weight | [0.65 P][37] | [594 P][37] | [90 P][37] / [135 P][38] | not found | not found | not found |
| **Royal Aircraft Factory F.E.3 / A.E.1**, C.O.W. 1.5-pdr | 1913, not found | nose, firing through the cooling intake; pusher | [91 P][37] 'cradle, gun and breech', so a cradle may be INCLUDED; [112 P][38] weight | not found | not found | not found | not found | not found | not found |
| **R.A.F. F.E.2b, Nos. 100 and 102 Squadrons**, Vickers 1.59 in Mk II 'Crayford' | 1917, not found | nose, flexible; pusher with clear front | [21.3 P][39] gun alone | [0.54 P][39] | [238 P][39] | not found | not found | [0.18 P][39] | [yes P][39] |
| **Boulton Paul P.92 (F.11/37)**, Hispano 20 mm | 1940, 0 (half-scale aircraft flew without the turret) | turret, 13 ft dome in a thickened centre wing; all-round fire | not found | not found | not found | not found | not found | not found | not found |
| **Supermarine Spitfire Mk IB / VB**, Hispano Mk I/II | 1940, not found | one in each wing, drum fed; existing thin wing, so the gun lay on its side with the drum buried | [50 P][41] Mk II gun | not found | [880 P][41] | [600 P][41] | [4.89 P*][40] 'maximum recoil force' | not found | not found |
| **de Havilland Vampire T Mk 11 (and Sea Vampire T.22)**, Hispano Mk 5 | 1952, not checked | belly, gun bay under the cockpit floor; strong floor beam near the centre line, short nose | [38.8 P][1] gun Mk 5 No. 2 | not found | not found | not found | not found | not found | not found |
| **Hawker Hunter F.4 (A.P.4347D)**, ADEN 30 mm | 1955, not checked | belly, removable pack behind the cockpit; quick re-arming; close to centre of gravity; held on six spigots to the bottom longerons | [87 P][42] gun | not found | [790 P][42] | [1,300 P][42] | [31.4 P][42] maximum; [22.4 P][42] mean | not found | not found |
| **Hawker Hunter F.6 family (A.P.4347F)**, ADEN 30 mm Mk 4 | 1957, not checked | belly, removable pack; as F.4 | [87 P][42] gun | not found | not found | not found | [31.4 P][42] maximum; [22.4 P][42] mean | not found | not found |
| **Handley Page O/100, F.E.2h, DH.4 and others**, Davis recoilless 6-pdr | 1917, several trials | nose or cockpit, flexible; no recoil, so no reinforcement asked for | [57.2 M][44] gun | not found | not found | not found | [0 P][43] recoilless by design | not found | not found |

**Germany**

| Aircraft and gun | Year, built | Where, and why there | Bare gun kg | Shell kg | m/s | Rounds/min | Recoil kN | Stroke m | Brake |
|---|---|---|---|---|---|---|---|---|---|
| **Hs 129 B-1/R2, B-2/R2**, MK 101 | 1942-43, not found | belly pod | [180 P][41] gun weight; [139 P][46] gun weight; [152 P][38] weight of gun and feed (30-round drum) | [0.33 P][41] | [920 P][41] / [860 P][45] | [230 P][41] | not found | not found | [yes P][45] |
| **Hs 129 B-2/R2**, MK 103 | 1943-44, not found | belly pod | [141 P][41] gun weight; [130 P][45] weight of gun | [0.33 P][41] | [860 P][41] | [390 P][41] / [420 P][38] | [19.6 P][45] 'Recoil force 2 tons' and 'Impulse 42 kg.s' (412 N.s); peak or mean not said | not found | [yes P][47] |
| **Hs 129 B-2/R3**, BK 3,7 | 1943-44, few | belly pod | [295 P][41] mass of gun | [0.64 P][48] / [0.68 P][48] / [0.405 P][48] | [810 P][41] / [1,170 P][29] | [160 P][41] | not found | not found | [yes P][47] |
| **Hs 129 B-3**, BK 7,5 | 1944, about 25 | belly gondola; magazine inside the fuselage behind the cockpit; The only space big enough for the drum was behind the cockpit; the gun and recoil gear hung in the pod below | [1,000 P][29] weight, content not stated; [450 P][45] BARREL only | [6.5 P][45] / [3.3 P][29] | [730 P][45] / [933 P][29] | [30 P][45] | not found | not found | [yes P][45] |
| **Ju 88 P-1**, 7.5 cm PaK 40 / BK 7,5 | 1943, about 40 | large belly gondola; Needed the undernose gondola removed for clearance | [1,000 P][29] weight, content not stated; [450 P][45] BARREL only | [6.5 P][45] / [3.3 P][29] | [730 P][45] / [933 P][29] | [30 P][45] | not found | not found | [yes P][45] |
| **Ju 88 P-2, P-3**, 2 x BK 3,7 | 1943-44, not found | belly gondola, side by side; lighter recoil than one 75 mm | [295 P][41] mass of gun | [0.64 P][48] / [0.68 P][48] / [0.405 P][48] | [810 P][41] / [1,170 P][29] | [160 P][41] | not found | not found | [yes P][47] |
| **Ju 88 P-4**, BK 5 | 1944, small number | smaller belly gondola | [350 P][45] 'Weight of gun'; [540 P][49] 'mass' without definition; equals the installed figure, so treat it as gun with drum and mount, not bare | [1.35 P][45] / [1.54 P][41] | [920 P][45] | [45 P][45] / [50 P][41] | not found | [0.335 P][45] | not found |
| **Me 410 A-1/U4, A-2/U4, B-2/U4**, BK 5 | 1944, about 300 guns made; at least 53 aircraft claimed in II./ZG 26 | bomb bay under the nose, barrel past the nose; The bomb bay was the one large space near the center of gravity (my reading); the doors were replaced by a fairing | [350 P][45] 'Weight of gun'; [540 P][49] 'mass' without definition; equals the installed figure, so treat it as gun with drum and mount, not bare | [1.35 P][45] / [1.54 P][41] | [920 P][45] | [45 P][45] / [50 P][41] | not found | [0.335 P][45] | not found |
| **Me 410 B-2/U1 (label as in the source)**, 2 x MK 103 | 1944, not found | bomb bay | [141 P][41] gun weight; [130 P][45] weight of gun | [0.33 P][41] | [860 P][41] | [390 P][41] / [420 P][38] | [19.6 P][45] 'Recoil force 2 tons' and 'Impulse 42 kg.s' (412 N.s); peak or mean not said | not found | [yes P][47] |
| **Me 410 A-1/U2, B-2/U2**, 2 x MG 151/20 in WB 151 pack | 1943-44, not found | bomb bay | [42 P][41] gun weight | [0.105 P][41] | [725 P][41] | [725 P][41] | not found | not found | not found |
| **Ju 87 G-1, G-2 (weights from the Ju 87 D-3 and D-5 with the same pods)**, 2 x BK 3,7 | 1943-45, 208 G-2 built, at least 22 converted | one pod under each wing | [295 P][41] mass of gun | [0.64 P][48] / [0.68 P][48] / [0.405 P][48] | [810 P][41] / [1,170 P][29] | [160 P][41] | not found | not found | [yes P][47] |
| **Bf 110 G-2/R1**, BK 3,7 | 1943, not found | belly pack | [295 P][41] mass of gun | [0.64 P][48] / [0.68 P][48] / [0.405 P][48] | [810 P][41] / [1,170 P][29] | [160 P][41] | not found | not found | [yes P][47] |
| **Bf 110 G-2 belly pack (M-1)**, 2 x MG 151/20 | 1943, not found | belly pack | [42 P][41] gun weight | [0.105 P][41] | [725 P][41] | [725 P][41] | not found | not found | not found |
| **Bf 109 G-6/R6 (also F-4)**, 2 x MG 151/20 | 1942-45, not found | one gondola under each wing; No room inside the thin wing (my reading) | [42 P][41] gun weight | [0.105 P][41] | [725 P][41] | [725 P][41] | not found | not found | not found |
| **Bf 109 G-6/U4 with MK 108 gondolas**, 2 x MK 108 | 1944, test aircraft only, as far as found | one gondola under each wing | [60 P][41] gun weight; [58 P][50] gun weight | [0.33 P][41] | [505 P][41] | [625 P][41] | not found | not found | not found |
| **Bf 109 G-6/U4 engine cannon**, MK 108 | 1944, not found | behind the engine, firing through the shaft; on the center line, no harmonization and no wing load (my reading) | [60 P][41] gun weight; [58 P][50] gun weight | [0.33 P][41] | [505 P][41] | [625 P][41] | not found | not found | not found |
| **Fw 190 A-8/R2**, 2 x MK 108 | 1944, not found | outer wing, inside; in place of the outer MG 151/20 | [60 P][41] gun weight; [58 P][50] gun weight | [0.33 P][41] | [505 P][41] | [625 P][41] | not found | not found | not found |
| **Fw 190 A-5/U11, A-8/R3**, 2 x MK 103 | 1943-44, 1 A-5/U11 and 4 A-8/R3 in this source | one pod under each wing | [141 P][41] gun weight; [130 P][45] weight of gun | [0.33 P][41] | [860 P][41] | [390 P][41] / [420 P][38] | [19.6 P][45] 'Recoil force 2 tons' and 'Impulse 42 kg.s' (412 N.s); peak or mean not said | not found | [yes P][47] |
| **Fw 190 A-5 wing pods**, 2 x MG 151/20 | 1943, not found | one pod under each wing | [42 P][41] gun weight | [0.105 P][41] | [725 P][41] | [725 P][41] | not found | not found | not found |
| **Fw 190 A-5 outer wing**, 2 x MG FF/M | 1942-43, not found | outer wing, inside | [28 P][41] gun weight | [0.104 P][41] | [640 P][41] | [530 P][41] | not found | not found | not found |
| **Me 262 A-1a/U4**, MK 214 A (BK 5 first) | 1945, 2 | nose; The four MK 108 were in the nose (my reading) | [490 P][41] gun weight; [718 P][51] 'mass', not defined | [1.54 P][41] | [920 P][41] | [160 P][41] | not found | not found | not found |
| **He 177 A-3/R5**, BK 7,5 | 1943-44, sources disagree: 'never built' or a small number | undernose gondola | [1,000 P][29] weight, content not stated; [450 P][45] BARREL only | [6.5 P][45] / [3.3 P][29] | [730 P][45] / [933 P][29] | [30 P][45] | not found | not found | [yes P][45] |
| **He 177 A 'Stalingradtyp'**, BK 5 | 1942-43, a handful, field conversions | undernose gondola | [350 P][45] 'Weight of gun'; [540 P][49] 'mass' without definition; equals the installed figure, so treat it as gun with drum and mount, not bare | [1.35 P][45] / [1.54 P][41] | [920 P][45] | [45 P][45] / [50 P][41] | not found | [0.335 P][45] | not found |
| **He 177 A-1/U2 Zerstoerer**, 2 x MK 101 | 1942-43, 12 | enlarged undernose gondola, limited traverse | [180 P][41] gun weight; [139 P][46] gun weight; [152 P][38] weight of gun and feed (30-round drum) | [0.33 P][41] | [920 P][41] / [860 P][45] | [230 P][41] | not found | not found | [yes P][45] |

**Soviet Union**

| Aircraft and gun | Year, built | Where, and why there | Bare gun kg | Shell kg | m/s | Rounds/min | Recoil kN | Stroke m | Brake |
|---|---|---|---|---|---|---|---|---|---|
| **Yak-9T**, NS-37 (11P-37) | 1943, 2,748 (March 1943 to June 1945) | engine shaft (in the V of the VK-105PF, firing through the reduction gear shaft); replaces the engine-mounted 20 mm ShVAK of the Yak-9; recoil on the centerline | [150 P][4] weight of gun as given for Yak-9T; [171 P][52] engine-mounted version; [160 P][52] wing version | [0.735 P][52] / [0.76 P][52] / [0.768 M][55] | [900 P][52] / [880 P][52] | [250 P][52] | [24.5 P][52] mean recoil force, about 2,500 kgf; [21.9 P][53] mean recoil force, about 2,230 kgf; [53.9 P*][54] maximum recoil force about 5,500 kgf on ground stand, lasting about 0.03 s; [73.6 P][53] peak when bolt strikes buffer, about 7,500 kgf | [0.196 E][55] | not found |
| **Yak-9K**, NS-45 (111P-45) with muzzle brake | 1944, 44 in army trials (http://www.airwar.ru/enc/fww2/yak9k.html); 60 by a forum page | engine shaft; 45 mm barrel thinned to pass the shaft bored for the 37 mm (radial clearance 0.75 mm) | [152 P][59] gun, not defined; [153 P*][58] gun unloaded; [170 P][41] gun | [1.06 P*][57] | [780 P][59] / [850 P][41] | [270 P][59] | [68.4 P][56] recoil force 6,975 kgf, 1,475 more than the 37 mm; peak; [68.6 P*][57] peak 7,000 kgf on ground stand; [38.2 P*][58] maximum 3,900 kgf for about 0.03 s (ground trial quoted on a forum) | not found | [yes P][56] |
| **Yak-9TK**, interchangeable ShVAK 20, VYa-23, NS-37 or NS-45 | 1943, 1 (prototype) | engine shaft; one airframe, four guns | not found | not found | not found | not found | not found | not found | not found |
| **Yak-9UT**, N-37 (prototype) | 1945, 282 (production had NS-23 instead of N-37) | engine shaft; as Yak-9T | [103 P][52] N-37D | [0.735 P][52] | [690 P][52] | [400 P][52] | [26.7 E][55] max trunnion '6000+ lb', reconstruction | [0.134 E][55] | not found |
| **Yak-7-37**, MPSh-37 (Shpitalny Sh-37) | 1942, 22 | engine shaft; replaces the 20 mm ShVAK | [208 P][60] gun TOGETHER WITH its magazine (LaGG-3 engine version); [315 P*][61] Sh-37 gun, version not clear; [375 P][60] infobox mass | not found | [894 P*][62] | [169 P*][62] / [184 P][60] | not found | not found | not found |
| **LaGG-3 series 34 (K-37)**, Sh-37 / MPSh-37, later NS-37 | 1941, 20 (1941) and 85 of series 34 with Sh-37; about 15 or more with NS-37 (type 33) | engine shaft; replaces the 20 mm ShVAK | [208 P][60] gun together with its magazine, LaGG-3; [315 P*][61] Sh-37 | not found | [894 P*][62] | [184 P][60] | [53.9 P][64] 'strong recoil forces (5500 kg)', which gun is not clear | not found | [no P][63] |
| **Il-2 with ShFK-37**, ShFK-37 (Shpitalny) | 1942, 8 in army trials at Stalingrad (https://airpages.ru/ru/il2.shtml) | wing, in large fairings under each wing; armored attack aircraft; the 40 round magazine did not fit inside the wing | [208 P][60] gun with 21 round magazine, LaGG-3 version; [302 P*][61] called gun mass by a forum, really the installation | not found | [894 P*][62] | [169 P*][62] | not found | not found | not found |
| **Il-2 with NS-37**, NS-37 | 1943, about 1,000 | wing, in small fairings directly under the wing surface | [150 P][4] weight of gun as given for Yak-9T; [171 P][52] engine-mounted version; [160 P][52] wing version | [0.735 P][52] / [0.76 P][52] / [0.768 M][55] | [900 P][52] / [880 P][52] | [250 P][52] | [24.5 P][52] mean recoil force, about 2,500 kgf; [21.9 P][53] mean recoil force, about 2,230 kgf; [53.9 P*][54] maximum recoil force about 5,500 kgf on ground stand, lasting about 0.03 s; [73.6 P][53] peak when bolt strikes buffer, about 7,500 kgf | [0.196 E][55] | [no P][52] |
| **Il-2 with NS-45**, NS-45 | 1943, 1 (trial) | wing; as the NS-37 aircraft | [152 P][59] gun, not defined; [153 P*][58] gun unloaded; [170 P][41] gun | [1.06 P*][57] | [780 P][59] / [850 P][41] | [270 P][59] | [68.6 P*][57] peak 7,000 kgf, ground stand, no brake; [39.2 P*][57] REQUIRED upper limit, 4,000 kgf | not found | [no P*][57] |
| **Il-2 with VYa-23**, VYa-23 | not found, not found | wing; baseline | [66 P][66] gun | [0.2 P][66] | [905 P][67] | [600 P][66] | [53.9 P*][65] rigid ground stand, up to 5,500 kgf; [29.4 P*][65] installed, lower figure 3,000 kgf; [39.2 P*][65] installed, upper figure 4,000 kgf | not found | not found |
| **I-16 type 17**, ShVAK 20 mm wing | 1938, not found | wing (center section); outside the propeller | [40 P][68] wing gun | [0.096 P][69] | [760 P][41] | [800 P][41] | not found | not found | not found |
| **Tu-2 with RShR-57**, RShR-57/45 squeeze bore, OKB-16 | 1946, 1 | bomb bay, fixed, barrel about 0.5 m out of the nose, slightly left of center; breech and rounds near the center of gravity; loaded by a crew member | [760 P*][70] weight, not defined (gun or gun with mount) | not found | [1,000 P*][70] | not found | not found | [0.1 P*][70] | not found |
| **Tu-2 with 76.2 mm gun**, 76.2 mm gun, type not stated | 1944, 1, ground firing only | fuselage centerline; against trains; navigator loads | not found | not found | not found | not found | not found | not found | not found |
| **Tu-2Sh (1946, 2 x NS-37 + 2 x NS-45)**, NS-37 and NS-45 | 1946, 1 | nose, lower part; ground attack | not found | not found | not found | not found | not found | not found | not found |
| **Su-8**, 4 x NS-37, from Feb 1944 4 x NS-45 | 1943, not found (page describes one prototype) | belly battery under the fuselage; guns together near the centerline and center of gravity | not found | not found | not found | not found | not found | not found | not found |
| **MiG-9 with N-57**, N-57 (100P) | 1946, dummy or trial only | in the wall dividing the engine intake; centerline of a twin-jet nose intake | [290 P*][70] weight, not defined; [135 P][71] mass | [2.78 P*][70] | [550 P*][70] | not found | not found | not found | not found |
| **MiG-9 (N-37 + 2 x NS-23)**, N-37 | 1947, not found | in the wall dividing the engine intake | [103 P][52] N-37D | [0.735 P][52] | [690 P][52] | [400 P][52] | not found | not found | gas deflector |
| **MiG-15bis (also MiG-15, MiG-17)**, N-37D + 2 x NR-23 on one lowering carriage | not found, not found | nose, below, on a carriage lowered by a winch; reloading and service in minutes | [103 P][52] N-37D; [39 P][72] NR-23, each | [0.735 P][52] | [690 P][52] | [400 P][52] | not found | not found | [yes P][52] |
| **Il-28 tail turret Il-K6**, 2 x NR-23 | 1948, not found | tail turret, remote hydraulic drive from the gunner's seat; rear defense | [39 P][72] NR-23, each | not found | not found | not found | not found | not found | not found |
| **Grigorovich I-Z**, APK-4 recoilless 76.2 mm (Kurchevsky) | 1933, not found | wing; no recoil, so carried by a light fighter | not found | [3 P][73] | [347 P][73] | not found | not found | not found | no |
| **Grigorovich IP-1**, APK-4 recoilless, 76.2 mm | 1935, not found | wing | not found | [3 P][73] | [347 P][73] | not found | not found | not found | no |
| **Tupolev I-12 (ANT-23)**, APK-4 recoilless, 76.2 mm | 1931, 1 | tail booms: the 170 mm steel tubes hold the barrels; the tube carries gun and tail together | not found | [3 P][73] | [347 P][73] | not found | not found | not found | no |
| **Tupolev DIP (ANT-29)**, APK-8 recoilless, 102 mm | 1935, 1 | fuselage length, nozzle at the tail; gun as long as the aircraft | not found | not found | not found | not found | not found | not found | no |
| **Tu-4 with V-0902 (project)**, V-0902, 100 mm, Grabin TsNII-58 | 1949, gun only, bench fired | bomber, project | [1,350 P*][70] gun without ammunition box | [15.6 P*][70] / [27 P*][70] | [810 P*][70] | [30.5 P*][70] | [49 P*][70] recoil force 5 t with long recoil and muzzle brake; peak or mean not stated | not found | [yes P*][70] |
| **Tu-1 (63P)**, 2 x NS-45 (nose) + 2 x NS-23 (wing roots) | 1947, 1 | nose; night fighter | [152 P][59] gun, not defined; [153 P*][58] gun unloaded; [170 P][41] gun | [1.06 P*][57] | [780 P][59] / [850 P][41] | [270 P][59] | not found | not found | not found |
| **Gudkov Gu-1**, 37 mm (Sh-37 by the table, 81 rounds; text says 23 mm) | 1943, 1 | engine shaft, engine behind the pilot; copy of the P-39 layout | not found | not found | not found | not found | not found | not found | not found |
| **Il-20**, 4 x 23 mm (45 mm in the design stage) | 1948, 1 | wing, two could be set 23 deg down | not found | not found | not found | not found | not found | not found | not found |

**Italy, Japan, Sweden, France and early guns**

| Aircraft and gun | Year, built | Where, and why there | Bare gun kg | Shell kg | m/s | Rounds/min | Recoil kN | Stroke m | Brake |
|---|---|---|---|---|---|---|---|---|---|
| **Mitsubishi Ki-109**, Type 88 75 mm AA gun, new aircraft cradle, hand loaded | 1944, 22 in all | nose, on the fuselage centerline, barrel about 1 m out of the nose; Out-range B-29 defensive guns; on the centerline so the existing bomber fuselage could take the recoil with little strengthening (note.com article). | [490 M][7] barrel WITH breech mechanism, no cradle; [740 M][7] complete gun as fitted ('砲の全備重量'), = 490 barrel and breech + 250 cradle body with recoil gear; [480 P][41] 'weight' in the Gustin/Williams table | [6.54 M][7] / [6.49 P][41] | [720 M][7] / [750 M][7] / [712 M][7] | [20 P][74] | [47.1 M][7] recoil resistance (後座抗力) at 720 m/s, after the recoil gear; [51 M][7] same at 750 m/s; [52.1 P][7] design recoil resistance; [39.2 P][7] 'about 4 t or more', general figure | [1.32 P][7] / [1.39 M][7] | not found |
| **Piaggio P.108A Artigliere**, Ansaldo 102 mm, a 90/53 bored out | 1943, 1 converted (MM.24318); plans for more dropped | nose/fuselage centerline, pointing slightly down; Long gun with a strong recoil had to lie along the fuselage; pointed down for firing at ships. | [1,500 P][8] gun TOGETHER WITH its recoil system, not a bare gun | [13 P*][75] | [600 P*][75] | not found | not found | not found | not found |
| **Saab T 18B**, Bofors 57 mm akan m/47, 40-round drum | 1947, 52 (Wikipedia) or 62 (avrosys) T 18B; only 'a number' carried the gun | hung in the torpedo or mine bay under the nose, on the centerline; The bay was already stressed for a torpedo or 1,500 kg of bombs; the gun could be swapped for bombs in about two hours. | [550 P][76] 'empty': gun with its drum, no ammunition; NOT a bare gun | [2.5 P*][77] | [686 P][76] / [744 P][76] | [180 P][76] | [58.8 P*][77] 'up to 6 tons', with recoil brake; so a peak | not found | [yes P][76] |
| **Saab T 18B, trial 1949**, two Bofors 40 mm L/70 | 1949, trial only | nose/bay in place of the 57 mm; Trial of a faster-firing pair | not found | not found | not found | not found | not found | not found | not found |
| **Kawasaki Ki-102b (otsu)**, Ho-401 57 mm, 16-round drum | 1944, not found | nose, centerline; Twin-engined aircraft with a free nose; ground attack and ship targets | [150 P][78] weight; [150 P*][79] weight, Sayama 'Japanese Army Air Weapons' p. 616, quoted in a forum; [150 P][41] table | [1.5 P*][79] | [500 P*][79] / [495 P][41] | [80 P][41] | [9.8 P*][79] 'recoil 1,000 kg'; peak or mean not said | not found | [yes P][78] |
| **Kawasaki Ki-45 kai hei (c) and tei (d)**, Ho-203 37 mm, 16-round drum (15 loaded) | 1943, 65 ko converted by Oct 1943, plus new ones | nose, centerline; Free nose of a twin; replaced two 12.7 mm | [80 P][80] weight; [89 P][41] table | [0.475 P][41] / [0.4 P][80] | [570 P][41] | [120 P][41] | [6.9 P][80] 'recoil when firing is 700 kg'; peak or mean not said | not found | not found |
| **Kawasaki Ki-45 kai otsu (b)**, Type 94 37 mm tank gun, hand loaded | 1942, few | belly tunnel, offset right, in place of a 20 mm; Existing cannon tunnel | [122 P][41] table | [0.644 P][41] | [580 P][41] | [2 P][81] | not found | not found | not found |
| **Mitsubishi Ki-46-III otsu + hei**, Ho-204 37 mm firing obliquely up, plus two Ho-5 20 mm in the nose | 1944, 15 with the 37 mm (75 more with nose 20 mm only) | on top of the fuselage behind the pilot, fixed upward; Shoot into bombers from below | [130 P][41] Ho-204, table | [0.475 P][41] | [710 P][41] | [350 P][41] | not found | not found | not found |
| **Kawasaki Ki-61-I tei (d)**, Ho-5 20 mm | 1944, not looked up | upper nose, firing through the propeller; Wing too thin for the Ho-5 without a redesign | [37 P][41] one gun, table | [0.096 P][41] | [715 P][41] | [800 P][41] | not found | not found | not found |
| **Nakajima Ki-44-II otsu (b), wing 40 mm**, Ho-301 40 mm, caseless rounds, 8 per gun | 1943, small number | one in each wing; Low-velocity gun light enough for a fighter's wing | [40 P][82] one gun; [49 P][83] copied from the earlier report; [132 P][41] table; out of line with the other two | [0.585 P][41] | [245 P][41] | [400 P][82] / [450 P][41] | [7.8 P][82] 'recoil about 800 kg', one gun; peak or mean not said | not found | not found |
| **Rikugun Ki-93**, Ho-402 57 mm, 20 rounds | 1945, 1 flown once (Apr 8, 1945) | belly gondola; Heavy anti-bomber and ground-attack gun | not found | [2.7 P*][84] | [700 P*][84] | [80 P*][84] | not found | not found | not found |
| **Mitsubishi A6M3 with 30 mm (trial)**, Type 2 30 mm | 1943, a handful sent to Rabaul | wings, in place of the 20 mm; Its 42-round drum was nearly the size of the 100-round 20 mm drum | [51 P][41] one gun, table | [0.264 P][41] | [710 P][41] | [400 P][41] | not found | not found | not found |
| **Yokosuka D4Y and Nakajima C6N, oblique 30 mm (trials)**, Type 5 30 mm | 1945, trials | behind the crew, firing up at an angle; Night fighting from below | [70 P][85] one gun; [70 P][41] table | [0.35 P][85] | [750 P][85] | [500 P][41] | not found | not found | not found |
| **Savoia-Marchetti SM.89**, Breda 37/54 37 mm | 1941, 1 | nose; New nose built around the guns (Wikipedia: 'totally redesigned nose'). | not found | not found | not found | not found | not found | not found | not found |
| **Sud-Ouest Vautour IIA/IIN**, DEFA 552 30 mm, 100 rounds each | not found, not looked up | removable pack under the nose; Pack changed in about 15 minutes | [80 P][86] one gun, copied from the earlier report | not found | [790 P][86] | [1,200 P][87] | not found | not found | not found |
| **SPAD S.XII Ca.1**, 37 mm Puteaux SAMC, single shot, short barrel | 1917, about 20 to 30 (300 ordered) | between the cylinder banks of a geared V-8, firing through the propeller shaft; No synchronizing, recoil on the centerline | [90 P][38] gun PLUS feed: 198.5 lb, for an automatic Puteaux with a 5-round magazine; may not be the hand-loaded gun really fitted | not found | [381 P][38] | not found | not found | not found | not found |
| **Voisin 10 LBR Ca.2**, 37 mm Hotchkiss, hand loaded | 1918, LBR part of about 900 LAR/LBR | front cockpit, on a flexible tripod or pillar; Pusher: free field of fire forward | [46.7 P*][88] short Hotchkiss, 103 lb (Woodman, quoted in a forum); which barrel the LBR had is not said | [0.454 P*][88] | [366 P*][89] | not found | [13.3 P*][88] '1 1/2 tons'; short or long ton not said (14.9 if long) | [0.127 P*][88] | not found |
| **Voisin 8 LBP Ca.2**, 37 mm Hotchkiss, hand loaded | 1916, part of about 1,100 LAP and LBP; 33 LBP at the front Aug 1917 | front cockpit, flexible mount; pilot sat behind; Pusher | [147 P*][88] long Hotchkiss 325 lb; [46.7 P*][88] short Hotchkiss 103 lb; [100 P*][88] pilot Frantz's memory of the 1915 gun | [0.68 P*][88] | [869 P*][89] | not found | [13.3 P*][88] long gun '1 1/2 tons'; ton not defined (14.9 if long tons) | [0.61 P*][88] / [0.127 P*][88] | not found |
| **Voisin 4 LB/LBS**, 37 mm Hotchkiss on a metal tripod | 1915, small number (Davilla) or 200 (Wikipedia) | front cockpit, flexible; Pusher | [100 P*][88] Frantz's memory | not found | not found | not found | not found | not found | not found |
| **Tellier 200 hp 'canon' (T.3 type)**, 47 mm Hotchkiss on a movable Voisin mount | 1918, 110 ordered from Dubonnet, 'all in service before the armistice' | bow cockpit, flexible; Submarine hunting; bow of a flying boat is free | not found | not found | not found | not found | not found | not found | not found |
| **Tellier 1,100 hp flying boat**, 75 mm gun | 1918, 1 | bow; Submarine and ship targets | not found | not found | not found | not found | [29.4 P][90] 'an effort of three tonnes that the mount and above all the hull must take' | [1 P][90] | not found |
| **FBA flying boat, gun trial**, 37 mm | 1915, 1 | bow, fired sideways; Naval trial | not found | not found | not found | not found | not found | not found | not found |
| **Breguet-Michelin BrM.5 Ca.2**, 37 mm Hotchkiss | 1915, not looked up | front cockpit, flexible; Pusher escort | not found | not found | not found | not found | not found | not found | not found |
| **Friedrichshafen G.IIIa and A.E.G. G.IVk**, Becker 20 mm | 1918, several G.IIIa; 5 G.IVk ordered, 4 survived | nose ring mount (G.IIIa); dorsal ring and armored nose turret (G.IVk, two guns); Could not be synchronized, so big twins only | [30 P][91] gun | [0.13 P][91] | [490 P][91] / [562 P][18] | [325 P][91] / [450 P][18] | [0.64 P][18] maker's average, copied from the earlier report | not found | not found |
| **US Model 1918 37 mm aircraft cannon trials**, 37 mm M1918, single shot, swivel mount | 1918, trials | swivel | not found | not found | not found | not found | not found | not found | not found |

### 3.2 What was added, part by part

Only installations with at least one figure are listed. Every "airframe" figure is a remainder after subtraction, not a weighing. **For all others, no weight of any part was found.** Mount, loader and beams are kept apart where a source allows it; the text says what each figure holds.

| Aircraft and gun | Loader, feed | Mount, cradle, recoil gear | Ammunition | Support beams | Airframe changes | Armor | Whole installation as published |
|---|---|---|---|---|---|---|---|
| **North American B-25G**, 75 mm M4 on airplane mount M6, hand loaded | not found | [183 E][6] cradle, recoil mechanism, firing and ejector mechanism, loading tray and muzzle cover: mount M6 complete (1,297 lb) less the M4 gun (893 lb) | [188 E][11] 21 rounds of 19 lb 12.14 oz, no rack | not found | not found | not found | [588 P][6] mount M6 complete WITH the M4 gun, 'approximately 1297 pounds'; no ammunition, rack, nose structure or armor |
| **North American B-25H / PBJ-1H**, 75 mm T13E1 (M5), concentric recoil gear, hand loaded | not found | not found | [188 E][11] 21 rounds, no rack | not found | not found | not found | not found |
| **Beech XA-38 Grizzly**, 75 mm T9E2 gun, T13 feed, T15E1 mount (T15E1 / M10) | not found | [330 E][16] feed AND mount together, if the bare gun weighed as much as the 410 lb M6 | not found | not found | not found | not found | [816 P][16] first version of 'the cannon'; the page names gun T9E2 + feed T13 + mount T15E1 as its parts, so I read it as gun + feed + mount, no ammunition stated, NO airframe; [516 P][16] final version, same contents by my reading |
| **Bell P-39D/K/L/M/N/Q**, 37 mm M4 (30-round endless belt) | not found | not found | [27.2 P*][92] 30 rounds | not found | not found | [119 P*][92] all armor in the P-39D (sum); [32.2 P*][93] gearbox armor P-39L and M | not found |
| **Bell P-39D-1 / D-2 / P-400**, 20 mm M1 or Hispano, 60-round drum | [9.98 P][20] 60-round drum, empty | [5.13 P][20] recoil adapter AN-M1 only, not the mount | not found | not found | not found | not found | not found |
| **Vought F4U-1C**, 4x20 mm AN-M2 (US Hispano) | [8.16 P][20] belt feed mechanism AN-M1, per gun | [5.13 P][20] recoil adapter AN-M1, per gun; brackets not included; [6.35 P][20] recoil adapter M6, per gun; [3.4 P][20] recoil adapter M7 with thread protector, per gun | not found | not found | not found | not found | not found |
| **Lockheed AC-130E PAVE AEGIS**, 105 mm M102 howitzer, modified, on a pallet and adapter plate (later comparison) | not found | [818 E][27] everything added that is neither ammunition nor recoiling gun: cradle, recoil gear, mount, adapter plate, racks, blast deflector, safety cage, baffle | [1,829 E][27] 96 rounds of 42 lb, no racks; [1,905 P][26] 100 rounds | not found | not found | not found | [3,311 P][27] gun + recoil and snubber gear + mount + adapter plate + racks + blast deflector + 'assorted equipment' + ammunition; 'over 7,300 pounds'; [1,482 E][27] the same WITHOUT 96 rounds = gun, mount and all fittings; [2,155 P][27] NET growth of aircraft gross weight after taking out the 40 mm gun, 300 rounds of 40 mm and the APQ-150 radar (2,550 lb) |
| **Lockheed AC-130 with 40 mm Bofors L/60**, 40 mm Bofors (later comparison) | not found | not found | not found | not found | not found | not found | [1,157 P][27] UPPER limit: 40 mm gun + 300 rounds + APQ-150 radar together, taken out |
| **Boeing CH-47C with two XM204 howitzers (DESIGN STUDY, never built)**, 105 mm XM204 soft-recoil howitzer | [90.7 E][28] ammo feed system, half of 400 lb | [376 E][28] retractable beams, latches, drive motors, bearings and attachments, HALF of the total for two guns | [1,733 P][28] 96 rounds, both guns | [88.5 E][28] box beams (2) and longitudinal support beams (4), HALF of the 390 lb for two guns | [46.5 E][28] HALF of the fuselage changes for two guns: 8 attachment forgings 25 lb, reinforcement of 6 frames 60 lb, muzzle blast doublers and hatches 110 lb, brackets 10 lb | not found | [4,849 P][28] weapons kit for BOTH guns: howitzers 6,951, beams 390, retractable beams 1,577, bearings 80, hoists 192, platform 155, fuel tank 600, feed 400, racks 280, sight 50, other 15; no ammunition; [116 P][28] hardpoints kit in the airframe, both guns |
| **de Havilland Mosquito FB Mk XVIII 'Tsetse'**, Molins 6-pdr 7 cwt Class M Mk I | [148 E*][9] autoloader without ammunition | [82 E][31] cradle + mount + bar IF the 717 kg 'entire installation' has no ammunition in it | [139 E][30] 25 rounds; [159 E*][94] 25 rounds | [42 E*][5] supporting bar plus anything else that is not gun, autoloader or ammunition | not found | [408 P][31] extra armor round engines, nose and cockpit floor | [816 P*][5] six-pounder WITH ammunition and supporting bar; [717 P][31] 'entire installation', 25 rounds carried |
| **de Havilland Mosquito with 32-pdr (3.7 in)**, 32-pdr / 3.7 in with Galliot muzzle brake | not found | not found | not found | not found | not found | not found | [1,814 P*][5] 'The installation weighed'; contents not stated |
| **Hawker Hurricane Mk IID (and Mk IV)**, Vickers 40 mm Class S | not found | [16.5 E*][95] gun mass above bare 145 kg, meaning unclear (pod?) | [27 E][35] 15 rounds of 1.8 kg; [42 E*][95] ammunition per gun | not found | not found | [159 P][96] Mk IV extra armor on radiator housing, cockpit, tanks (whole aircraft); [148 E*][95] armor option of the IID (whole aircraft) | [121 E*][95] NET added mass per gun after the removed guns, no armor |
| **R.A.F. F.E.2b, Nos. 100 and 102 Squadrons**, Vickers 1.59 in Mk II 'Crayford' | not found | [19.7 E][39] mounting stock and yoke pintle | not found | not found | not found | not found | [41 P][39] gun with mounting stock and yoke pintle, no ammunition |
| **de Havilland Vampire T Mk 11 (and Sea Vampire T.22)**, Hispano Mk 5 | [6.1 P][1] belt feed mechanism Mk 5 | [5.9 P][1] 'Accessories, guns' (set per gun; contents not listed); [1.9 P][1] firing unit | [42.6 P][1] 150 rounds | not found | not found | not found | [52.6 E][1] ALL removable weight one gun adds, no ammunition |
| **Hawker Hunter F.4 (A.P.4347D)**, ADEN 30 mm | not found | not found | [66 P][97] ammunition per gun, 135 rounds (540 links for four) | not found | [6.9 E][97] sum of 17 gun-related modifications per gun: blast deflectors 18, link collectors 19.75, pack ventilation 6.25, case chutes 6.5, blast tubes, seals, steady, nose frame and frame 3 stiffening; [8.2 P][97] blast deflectors (Mod 647) alone, whole aircraft; [0.5 P][97] nose strengthening frame (Mod 484, 0.75 lb) and frame 3 reinforcing (Mod 462, 0.25 lb), whole aircraft | not found | [90.8 P][97] 'Guns and accessories', no ammunition, no pack structure mentioned |
| **Hawker Hunter F.6 family (A.P.4347F)**, ADEN 30 mm Mk 4 | not found | [6.8 E][98] everything in that list except the gun | [76.7 P][98] ammunition per gun; about 150 rounds from 600 links for four | not found | not found | not found | [93.8 P][98] guns with barrels, firing and cocking units, feed necks, link chutes, case chute extensions, link collector tanks, and the REMOVABLE part of the rear mountings; no ammunition |
| **Hs 129 B-1/R2, B-2/R2**, MK 101 | not found | [16 E*][3] pod less bare gun | [24 P*][3] 30 rounds | not found | not found | not found | [155 P*][3] 'Guns mass' of the pod: gun, mount and fairing, no ammunition; [179 P*][3] 'Additional mass': pod plus 30 rounds |
| **Hs 129 B-2/R2**, MK 103 | not found | [18.5 E*][3] pod less bare gun | [74.7 P*][3] 80 rounds | not found | not found | not found | [160 P*][3] 'Guns mass' of the pod: gun, mount and fairing, no ammunition; [234 P*][3] 'Additional mass': pod plus 80 rounds |
| **Hs 129 B-3**, BK 7,5 | not found | [200 E][29] installation less the 1,000 kg weight | [139 E][45] 12 rounds | not found | not found | not found | [1,200 P][10] BK 7,5 pod, recoil gear and autoloader; [1,200 P*][99] 'total weight of the BK 7,5 and his feeder'; [1,200 P][100] 'it weighed 1,200 kg', said of the gun |
| **Me 410 A-1/U4, A-2/U4, B-2/U4**, BK 5 | not found | [190 E][45] drum feed, cradle and recoil gear together | [53 P*][101] 22 rounds; [90 E][45] 22 rounds | not found | [57 E*][101] UPPER LIMIT for fairing, sight and airframe changes; bomb doors came off | not found | [540 P*][101] 'Guns mass': gun with drum and mount, no ammunition (my reading); [650 P*][101] 'Additional mass' of the U4 change: gun, 22 rounds, ZFR 4a sight and what else is not listed; [340 P][45] 'Weight of gun installed' |
| **Me 410 B-2/U1 (label as in the source)**, 2 x MK 103 | not found | [43.5 E*][101] mount, feed and other per gun | [207 E*][101] 225 rounds for both guns | not found | not found | not found | [631 P*][101] 'Additional mass', TWO MK 103, 225 rounds, two MG 131 for MG 17, sight; [584 E*][101] the same without the machine gun change, for TWO guns; [145 E*][101] per gun, guns mass |
| **Me 410 A-1/U2, B-2/U2**, 2 x MG 151/20 in WB 151 pack | not found | [41.5 E*][101] pack structure per gun | [123 P*][101] 500 rounds, both guns | not found | not found | not found | [290 P*][101] 'Additional mass' of the pack for TWO guns with 500 rounds |
| **Ju 87 G-1, G-2 (weights from the Ju 87 D-3 and D-5 with the same pods)**, 2 x BK 3,7 | not found | [125 E*][102] pod shell, mount and magazine per gun | [15.5 P*][102] 12 rounds per gun | not found | not found | not found | [840 P*][102] 'Guns mass' of BOTH pods without ammunition; [420 E*][102] one pod without ammunition; [793 P*][102] 'Additional mass' of both pods with 24 rounds, net of something taken off that the page does not name; [272 P][103] 'each pod weighed 600 pounds' |
| **Bf 110 G-2/R1**, BK 3,7 | not found | [124 E*][104] pack, mount and clips | [95 P*][104] 66 rounds | not found | not found | not found | [419 P*][104] 'Guns mass': pack without ammunition; [251 P*][104] 'Additional mass' NET, with 66 rounds; about 263 kg came off, not named |
| **Bf 110 G-2 belly pack (M-1)**, 2 x MG 151/20 | not found | [53 E*][104] pack structure per gun | [84 P*][104] 400 rounds, both guns | not found | not found | not found | [190 P*][104] 'Guns mass' for TWO guns, no ammunition; [274 P*][104] 'Additional mass' with 400 rounds, two guns |
| **Bf 109 G-6/R6 (also F-4)**, 2 x MG 151/20 | not found | [36.5 E*][2] fairing, mount and feed per gun | [27.5 P*][2] 135 rounds per gun | not found | not found | not found | [212 P*][2] 'Additional mass' for BOTH with 270 rounds; [157 P*][2] 'Guns mass' for BOTH, no ammunition; [140 M][105] test weight 3,100 kg with and 2,960 kg without both gondolas |
| **Bf 109 G-6/U4 engine cannon**, MK 108 | not found | not found | [38 P*][2] 65 rounds | not found | not found | not found | [58 P*][2] 'Guns mass', the bare gun; [4 P*][2] 'Additional mass' NET in place of the MG 151/20 |
| **Fw 190 A-8/R2**, 2 x MK 108 | not found | not found | [32 P*][106] 55 rounds per gun | not found | not found | not found | [116 P*][106] 'Guns mass' for BOTH; equals two bare guns, so no mount is in it; [63 P*][106] 'Additional mass' NET for both, in place of two MG 151/20 |
| **Fw 190 A-5 wing pods**, 2 x MG 151/20 | not found | [29 E*][107] per gun | [105 P*][107] 250 rounds, both guns | not found | not found | not found | [142 P*][107] 'Guns mass' for BOTH, no ammunition; [247 P*][107] 'Additional mass' with 250 rounds, both |
| **Fw 190 A-5 outer wing**, 2 x MG FF/M | not found | [19 E*][107] mount and drum per gun | [18.5 P*][107] 90 rounds per gun | not found | not found | not found | [94 P*][107] 'Guns mass' for BOTH, no ammunition; [131 P*][107] with 180 rounds, both |
| **Yak-9T**, NS-37 (11P-37) | not found | [43.6 E][4] UPPER LIMIT, low case: all armament (315.5) minus NS-37 at 171, 30 rounds with links (30 x (1.68+0.136)=54.5), UBS 21.45, 200 rounds 12.7 mm at 0.125 = 25; what is left holds mounts, boxes, chargers, 12.7 mm links for BOTH guns; [64.6 E][4] UPPER LIMIT, high case: same with NS-37 at 150 kg | [54.5 E][55] 30 rounds with links | not found | [5 E][4] RESIDUAL, about zero: rise in loaded weight minus rise in armament weight; 5 kg before, -5 kg after allowing for 10 kg more fuel; [78 E][108] UPPER LIMIT: Yak-9M minus Yak-9D empty. The 9M put the Yak-9T type fuselage (cockpit 400 mm back) under a 20 mm gun with the 9D fuel; it also got thicker wing skin, bakelite plywood, jettisonable canopy and other equipment | not found | [316 P][4] 'total weight of armament' of Yak-9T: NS-37, UBS 12.7 mm and, by its size, their ammunition and mounts; [168 P][4] FOR COMPARISON: the same figure for the two-tank Yak-9 with 1 ShVAK 20 mm + 1 UBS; [147 E][4] extra for the 37 mm instead of the 20 mm |
| **Yak-7-37**, MPSh-37 (Shpitalny Sh-37) | not found | not found | not found | not found | [43 E][109] UPPER LIMIT, mount + airframe + everything else: rise in empty weight minus the gun swap; [29 E][109] same on loaded weight | not found | not found |
| **Il-2 with ShFK-37**, ShFK-37 (Shpitalny) | not found | [94.1 E*][110] UPPER LIMIT: wing installation minus engine gun with magazine; holds bigger magazine, mount, fairing and perhaps 40 rounds | not found | not found | not found | not found | [302 P*][110] one gun with its installation on the Il-2 (assembly and magazine) |
| **Il-2 with NS-37**, NS-37 | not found | not found | [90.8 E][55] 50 rounds with links | not found | [38 E*][54] WEAK, per gun, mount+fairing+airframe: Il-2 NS-37 minus Il-2 KSS (VYa-23) empty, minus gun swap, divided by 2 | not found | [256 P*][54] one gun with its ammunition load (state tests: 60 rounds); no mount; [237 P][53] one gun with shells |
| **Il-2 with NS-45**, NS-45 | not found | not found | not found | not found | [31.5 E*][57] WEAK, per gun, extra over the NS-37 installation | not found | not found |
| **I-16 type 17**, ShVAK 20 mm wing | not found | not found | not found | not found | [19.1 E][111] per gun: mount, feed chutes, belt box and reinforced center section together (skis may be in it, so UPPER LIMIT) | not found | not found |
| **Su-8**, 4 x NS-37, from Feb 1944 4 x NS-45 | not found | not found | not found | not found | not found | [1,680 P][112] whole aircraft armor | not found |
| **MiG-15bis (also MiG-15, MiG-17)**, N-37D + 2 x NR-23 on one lowering carriage | not found | not found | [54.4 E][55] 40 rounds of 37 mm with links | not found | not found | not found | not found |
| **Il-28 tail turret Il-K6**, 2 x NR-23 | not found | [262 E*][113] mount, drive, boxes and cover for BOTH guns: turret weight minus two bare guns | not found | not found | not found | not found | [340 P*][113] turret Il-K6 (both guns, ammunition not stated) |
| **Il-20**, 4 x 23 mm (45 mm in the design stage) | not found | not found | not found | not found | not found | [1,840 P*][114] metal armor of the MF-45sh design | not found |
| **Mitsubishi Ki-109**, Type 88 75 mm AA gun, new aircraft cradle, hand loaded | not found | [250 M][7] cradle body (揺架体), chrome-molybdenum steel plate, with recoil gear on it; REAL FIGURE | [135 P][115] 15 rounds, about | not found | not found | not found | [876 P][115] complete gun with cradle and 15 rounds; NOT the fittings to the fuselage, frames or nose; [740 M][7] same without ammunition |
| **Piaggio P.108A Artigliere**, Ansaldo 102 mm, a 90/53 bored out | not found | not found | not found | not found | not found | not found | [1,500 P][8] gun + recoil system. Not in it: ammunition, loader, sight computer, nose structure |
| **Saab T 18B**, Bofors 57 mm akan m/47, 40-round drum | not found | not found | [185 E][76] 41 rounds | not found | not found | not found | [735 P][76] fully loaded gun with drum and 41 rounds; whether the hanger in the bay is in it is not said; [550 P][76] same without ammunition |
| **Kawasaki Ki-102b (otsu)**, Ho-401 57 mm, 16-round drum | not found | not found | [33.6 E*][79] 16 rounds at 2.1 kg | not found | not found | not found | not found |
| **Kawasaki Ki-45 kai hei (c) and tei (d)**, Ho-203 37 mm, 16-round drum (15 loaded) | not found | not found | [12.6 E][80] 15 rounds at 0.838 kg | not found | not found | not found | not found |
| **Kawasaki Ki-61-I tei (d)**, Ho-5 20 mm | not found | not found | not found | not found | [250 P][116] UPPER LIMIT for BOTH guns: rise in EMPTY weight from moving to nose 20 mm guns, 'about 250 kg' | not found | not found |
| **Nakajima Ki-44-II otsu (b), wing 40 mm**, Ho-301 40 mm, caseless rounds, 8 per gun | not found | not found | [4.6 E][82] 8 rounds at 0.58 kg, one gun | not found | not found | not found | not found |
| **Savoia-Marchetti SM.89**, Breda 37/54 37 mm | not found | not found | not found | not found | not found | [680 P*][117] steel armor: front 300 + engines 300 + rear 80; for the whole aircraft | not found |
| **Sud-Ouest Vautour IIA/IIN**, DEFA 552 30 mm, 100 rounds each | not found | not found | not found | not found | not found | not found | [650 E][87] FOUR guns + 400 rounds + pack, 'around' |
| **SPAD S.XII Ca.1**, 37 mm Puteaux SAMC, single shot, short barrel | not found | not found | not found | not found | [87 E][118] UPPER LIMIT, and it still HOLDS the gun: whole rise in empty weight over the SPAD VII | not found | not found |
| **Friedrichshafen G.IIIa and A.E.G. G.IVk**, Becker 20 mm | not found | not found | [5 P][91] full 15-round box, box included | not found | not found | not found | not found |

No weight of any added part found for: Douglas XA-26B / A-26B with 75 mm nose; Douglas B-18 with 75 mm field gun (Wright Field); Lockheed XP-58; Bell P-63A/C; Bell YFM-1 Airacuda; Bell P-63D; Lockheed YP-38 (37 mm) and P-38E on (20 mm); North American F-86F-2 GunVal; Hawker Hurricane II trial; Bristol Beaufighter I R2055 (4th prototype); North American Mustang I AM106; Hawker Tempest V SN354; Vickers Wellington II prototype L4250; Boeing Fortress IIA FK185; Westland C.O.W. Gun Fighter (F.29/27); Vickers Type 161 (F.29/27); Westland Westbury (4/24); Royal Aircraft Factory F.E.3 / A.E.1; Boulton Paul P.92 (F.11/37); Supermarine Spitfire Mk IB / VB; Handley Page O/100, F.E.2h, DH.4 and others; Hs 129 B-2/R3; Ju 88 P-1; Ju 88 P-2, P-3; Ju 88 P-4; Bf 109 G-6/U4 with MK 108 gondolas; Fw 190 A-5/U11, A-8/R3; Me 262 A-1a/U4; He 177 A-3/R5; He 177 A 'Stalingradtyp'; He 177 A-1/U2 Zerstoerer; Yak-9K; Yak-9TK; Yak-9UT; LaGG-3 series 34 (K-37); Il-2 with VYa-23; Tu-2 with RShR-57; Tu-2 with 76.2 mm gun; Tu-2Sh (1946, 2 x NS-37 + 2 x NS-45); MiG-9 with N-57; MiG-9 (N-37 + 2 x NS-23); Grigorovich I-Z; Grigorovich IP-1; Tupolev I-12 (ANT-23); Tupolev DIP (ANT-29); Tu-4 with V-0902 (project); Tu-1 (63P); Gudkov Gu-1; Saab T 18B, trial 1949; Kawasaki Ki-45 kai otsu (b); Mitsubishi Ki-46-III otsu + hei; Rikugun Ki-93; Mitsubishi A6M3 with 30 mm (trial); Yokosuka D4Y and Nakajima C6N, oblique 30 mm (trials); Voisin 10 LBR Ca.2; Voisin 8 LBP Ca.2; Voisin 4 LB/LBS; Tellier 200 hp 'canon' (T.3 type); Tellier 1,100 hp flying boat; FBA flying boat, gun trial; Breguet-Michelin BrM.5 Ca.2; US Model 1918 37 mm aircraft cannon trials.

### 3.3 Weight of the aircraft with and without the gun

**Do not fit a rule to these differences.** Turrets, crew stations, engines, fuel and armor changed at the same time, and several published pairs contradict the weight of the gun itself. They are listed because you asked for them.

| Aircraft and gun | Empty with kg | Empty without kg | Loaded with kg | Loaded without kg | What else changed |
|---|---|---|---|---|---|
| **North American B-25G**, 75 mm M4 on airplane mount M6, hand loaded | [8,709 P][14] B-25G empty; [9,061 P*][119] B-25G empty | [9,072 P][120] B-25C/D empty, rounded | [15,876 P][14] maximum | [14,969 P][120] B-25C/D 'weight loaded' | G against C/D: glazed nose replaced by a solid armored nose, fuselage shortened 26 in, bombardier and his station out, two .50 fixed nose guns with 400 rounds each, ammunition rack with armor on three sides, 3/8 in armor behind the pilots, more plates. Lower turret kept at first, later left off. The published empty weights put the G at 0 to 360 kg BELOW the C/D, so the empty-weight difference cannot give the reinforcement. |
| **North American B-25H / PBJ-1H**, 75 mm T13E1 (M5), concentric recoil gear, hand loaded | [9,061 P*][121] B-25H empty; [8,618 P][122] B-25H/PBJ-1H empty | [8,836 P][123] B-25, variant not clear (Wikipedia table) | [15,195 P*][121] maximum takeoff; [15,876 P][122] gross | not found | H against G: lighter cannon, four .50 in nose instead of two, four blister guns, top turret moved forward, waist and tail guns added, copilot station removed. The two H figures differ by 442 kg, more than the gun weighs. |
| **Beech XA-38 Grizzly**, 75 mm T9E2 gun, T13 feed, T15E1 mount (T15E1 / M10) | [10,197 P][16] empty | not found | [15,996 P][16] maximum takeoff | not found | No version without the gun existed. |
| **Douglas XA-26B / A-26B with 75 mm nose**, 75 mm T7, or 75 mm + 37 mm, or two 37 mm | not found | [9,593 P][124] XA-26 (glazed, no cannon) empty | not found | not found | not found |
| **Lockheed XP-58**, 75 mm M5 plus 2x.50, or 4x37 mm (proposed noses) | [14,344 P][125] empty; whether a cannon was fitted is not stated | not found | not found | not found | not found |
| **Bell P-39D/K/L/M/N/Q**, 37 mm M4 (30-round endless belt) | [2,505 P*][126] P-39D empty, no guns, armor or oxygen; [2,478 P][127] P-39D empty | [2,517 P*][126] P-400 (20 mm gun) empty, no guns, armor or oxygen; [2,478 P][127] P-400 empty | [2,853 P*][128] P-39D BASIC weight: with guns, armor, oxygen, radio; no fuel, oil, ammunition, pilot | [2,871 P*][126] P-400 basic weight (20 mm); [2,917 P*][126] P-39D-2 basic weight (20 mm) | P-400: British equipment, extra nose armor plates of 35 and 37 lb, .303 or .30 wing guns. D-2: other engine and nose armor. |
| **Bell P-39D-1 / D-2 / P-400**, 20 mm M1 or Hispano, 60-round drum | [2,517 P*][126] P-400 empty, no guns, armor, oxygen; [2,566 P*][126] P-39D-2 empty, same definition | not found | [2,871 P*][126] P-400 basic weight; [2,917 P*][126] P-39D-2 basic weight | not found | see P-39D |
| **Bell P-63A/C**, 37 mm M4, later M10 | not found | not found | [3,758 P*][129] P-63A test weight | not found | not found |
| **Bell YFM-1 Airacuda**, 37 mm M4 in each engine nacelle, flexible, with a gunner; can be locked forward | [6,067 P][130] empty; [6,182 P*][131] empty | not found | [7,862 P][130] gross; [8,165 P*][131] gross | not found | no version without the guns |
| **Bell P-63D**, 37 mm M9E1, high velocity, 48 rounds | [3,210 P*][21] empty | not found | not found | not found | wider wing (+10 in), bubble canopy, other engine: no use for a weight difference |
| **de Havilland Mosquito FB Mk XVIII 'Tsetse'**, Molins 6-pdr 7 cwt Class M Mk I | not found | [6,676 E*][94] FB VI empty | not found | [10,115 P][31] FB VI maximum take-off | Out: four 20 mm Hispano with ammunition; on many aircraft two of the four .303 Brownings. In: Molins gun, 900 lb armor, 65 gal fuselage fuel tank, larger .303 ammunition boxes, second sight graticule. An empty-weight difference would therefore NOT be gun reinforcement. |
| **Hawker Hurricane Mk IID (and Mk IV)**, Vickers 40 mm Class S | not found | [2,983 P][132] Mk IIC empty; guns in or out not stated | not found | not found | IID: Hispanos/most Brownings out, two .303 left for sighting; extra armor for pilot, radiator, engine. IV: 350 lb armor. |
| **Westland C.O.W. Gun Fighter (F.29/27)**, C.O.W. 1.5-pdr | [1,186 P][133] empty | not found | [1,762 P][133] gross | not found | not found |
| **Vickers Type 161 (F.29/27)**, C.O.W. 1.5-pdr | [1,051 P*][134] empty | not found | [1,520 P*][134] gross | not found | not found |
| **Westland Westbury (4/24)**, C.O.W. 1.5-pdr | [2,202 P][135] empty | not found | [3,573 P][135] loaded | not found | not found |
| **Royal Aircraft Factory F.E.3 / A.E.1**, C.O.W. 1.5-pdr | [635 P][136] empty | not found | [944 P][136] maximum take-off | not found | not found |
| **Boulton Paul P.92 (F.11/37)**, Hispano 20 mm | not found | not found | [9,979 E][137] estimated loaded weight | not found | not found |
| **Supermarine Spitfire Mk IB / VB**, Hispano Mk I/II | [2,082 M*][40] TARE, L1007 with two Hispano only, weighed 16 June 1940 at Eastleigh; [2,219 P*][40] TARE with B wing, two Hispano + four .303; [2,251 P][138] empty Mk Vb W3134 | [2,060 P][138] empty Mk IIa P7280, eight .303 | [2,684 M*][40] L1007 all up; [2,896 P*][40] B wing at take-off | not found | Between L1007 and the B-wing aircraft: four Brownings and their bays, armor and other service equipment; difference 304 lb is not reinforcement. |
| **de Havilland Vampire T Mk 11 (and Sea Vampire T.22)**, Hispano Mk 5 | [3,610 P][1] basic weight, four guns, no ammunition | [3,504 P][1] basic weight, two guns; [3,316 E][1] tare without removable gun parts | not found | not found | Nothing but two guns, feeds, firing units and accessories. |
| **Hawker Hunter F.4 (A.P.4347D)**, ADEN 30 mm | [5,840 P][97] basic weight, typical | not found | not found | not found | not found |
| **Hawker Hunter F.6 family (A.P.4347F)**, ADEN 30 mm Mk 4 | [5,786 P][98] tare, typical; does NOT include the guns | not found | not found | not found | not found |
| **Hs 129 B-1/R2, B-2/R2**, MK 101 | not found | [3,992 P*][3] empty weight, no pod | not found | [4,756 P*][3] standard weight | not found |
| **Hs 129 B-2/R2**, MK 103 | not found | [3,992 P*][3] empty weight, no pod | not found | [4,756 P*][3] standard weight | not found |
| **Hs 129 B-3**, BK 7,5 | [4,063 P][10] empty weight of the B-3 | [3,992 P*][3] B-2 empty; [4,020 P*][139] B-2 empty; [3,702 P][140] B-2 empty, 8,162 lb | [5,230 P][10] maximum take-off, B-3 | [5,250 P*][139] maximum take-off, B-2 | nose machine guns: sources disagree whether MG 17 or MG 131 troughs were faired over; 20 mm guns kept or not is also disputed |
| **Ju 88 P-1**, 7.5 cm PaK 40 / BK 7,5 | [8,600 P][141] empty weight in a P-1 table (headed 'Ju 86P-1') | not found | [11,000 P][141] loaded weight, same table | not found | solid nose, undernose gondola removed, dive gear differences not listed |
| **Me 410 A-1/U4, A-2/U4, B-2/U4**, BK 5 | not found | [7,861 P*][101] empty weight, base A-1 | not found | [10,244 P*][101] standard weight, base A-1 | bomb bay doors replaced by a fairing, telescopic sight added |
| **Ju 87 G-1, G-2 (weights from the Ju 87 D-3 and D-5 with the same pods)**, 2 x BK 3,7 | not found | [4,105 P*][102] empty weight, Ju 87 D-5; [3,930 P*][142] empty weight, Ju 87 D-3 | not found | [4,835 P*][142] standard weight, D-3 | dive brakes removed; crew armor added on the G; D-5 wing on the G-2 |
| **Bf 110 G-2/R1**, BK 3,7 | not found | [5,905 P*][104] empty weight, G-2 | not found | [7,514 P*][104] standard weight, G-2 | something of about 263 kg removed (419 + 95 - 251), probably the two MG 151/20 and their rounds |
| **Bf 109 G-6/R6 (also F-4)**, 2 x MG 151/20 | not found | [2,583 P*][2] empty weight, G-6 | [3,100 M][105] take-off weight in the test | [2,960 M][105] take-off weight in the test | none named between the two test rows |
| **Fw 190 A-8/R2**, 2 x MK 108 | not found | [3,504 P*][106] empty weight, A-8 | not found | not found | two MG 151/20 removed |
| **Fw 190 A-5 wing pods**, 2 x MG 151/20 | not found | [3,219 P*][107] empty weight, A-5 | not found | not found | not found |
| **Fw 190 A-5 outer wing**, 2 x MG FF/M | not found | [3,219 P*][107] empty weight, A-5 | not found | not found | not found |
| **Me 262 A-1a/U4**, MK 214 A (BK 5 first) | not found | [4,146 P*][143] empty weight, A-1a | not found | not found | four MK 108 removed; the inner pair and its 200 rounds weighed 244 kg |
| **Yak-9T**, NS-37 (11P-37) | [2,298 P][4] Yak-9T | [2,277 P][144] Yak-9, ShVAK 20 mm; [2,350 P][145] Yak-9D, ShVAK, 480 kg fuel, 4 tanks; [2,428 P][108] Yak-9M, ShVAK, Yak-9T type fuselage, 4 tanks | [3,025 P][4] Yak-9T normal | [2,873 P][144] Yak-9 normal; [3,117 P][145] Yak-9D; [3,095 P][108] Yak-9M | Cockpit moved back 400 mm; forward fuselage frame strengthened; length 8.66 against 8.50 m; armament otherwise the same (1 UBS); fuel 330 against 320 kg |
| **Yak-9K**, NS-45 (111P-45) with muzzle brake | [2,291 P][56] Yak-9K | [2,298 P][4] Yak-9T, 37 mm; [2,350 P][145] Yak-9D, 20 mm, four tanks | [3,028 P][56] Yak-9K normal | [3,025 P][4] Yak-9T; [3,117 P][145] Yak-9D | Against Yak-9T: fuel 475 against 322 kg (four tanks), bulletproof windshield and rear glass, radio, muzzle brake sticks out; 29 rounds |
| **Yak-9TK**, interchangeable ShVAK 20, VYa-23, NS-37 or NS-45 | [2,348 P][146] Yak-9TK, gun not stated in table | [2,350 P][145] Yak-9D, 20 mm | [3,246 P][146] normal | [3,117 P][145] Yak-9D | gun attachment units, gas pipes and feed changed with each gun |
| **Yak-9UT**, N-37 (prototype) | [2,487 P][147] Yak-9UT | [2,512 P][148] Yak-9U | [3,260 P][147]  | [3,204 P][148] Yak-9U | VK-107A engine, all-metal, 2 x B-20S 20 mm as well |
| **Yak-7-37**, MPSh-37 (Shpitalny Sh-37) | [2,697 P][109] Yak-7-37 | [2,490 P][149] Yak-7B, ShVAK + 2 UBS | [3,235 P][109]  | [3,042 P][109] Yak-7B as compared on the Yak-7-37 page; [3,010 P][149] Yak-7B | cockpit moved back 400 mm, rear cockpit deleted, 450 rather than 400 rounds of 12.7 mm; prototype with slats |
| **LaGG-3 series 34 (K-37)**, Sh-37 / MPSh-37, later NS-37 | [2,511 P][150] first anti-tank version with Sh-37, text; [2,650 P][150] series 34, table | [2,430 P][151] series 35, 20 mm + 1 BS, M-105PF; [2,610 P][152] series 4, 20 mm, M-105PA | [3,318 P][150] Sh-37, full fuel and oil 402 kg; [3,363 P][150] table | [3,160 P][151] series 35; [3,280 P][152] series 4 | slats, balanced rudder and elevator, bomb racks, five tanks, generator removed and a battery added, 20-21 rounds, one UBS/BS |
| **Il-2 with ShFK-37**, ShFK-37 (Shpitalny) | [4,560 P*][110] 2 guns | [4,525 P*][153] two-seat Il-2, AM-38, 20/23 mm; [3,990 P*][65] single-seat Il-2 | [5,864 P*][110] normal, 2 guns | [6,060 P*][153] two-seat, 400 kg bombs; [5,310 P*][65] single-seat | 20/23 mm guns out, rockets reduced to 4 RO-82, bombs 100 kg (200 overload) instead of 400; the table gives a crew of 2; the two-seater was only recommended for production in October 1942, so check which version was weighed |
| **Il-2 with NS-37**, NS-37 | [4,625 P*][54] 2 guns | [4,525 P*][153] two-seat Il-2; [4,360 P*][154] Il-2 KSS, swept outer wing, VYa-23 | [6,160 P*][54] series, 50 rounds per gun, 100 kg bombs; [6,277 P*][54] state tests, 60 rounds per gun, 200 kg bombs | [6,060 P*][153] two-seat, 400 kg bombs; [6,160 P*][154] KSS, 400 kg bombs | 20/23 mm guns and rockets out; bombs 100 kg (200 overload) instead of 400; 50 rounds per gun (60 in state tests) |
| **Il-2 with NS-45**, NS-45 | [4,680 P*][57] 2 guns | [4,625 P*][54] Il-2 NS-37; [4,525 P*][153] two-seat Il-2 | [6,280 P*][57]  | [6,160 P*][54] Il-2 NS-37 | as Il-2 NS-37; 50 rounds per gun |
| **Il-2 with VYa-23**, VYa-23 | [4,360 P*][154] Il-2 KSS | not found | not found | not found | baseline |
| **I-16 type 17**, ShVAK 20 mm wing | [1,426 P][111] type 17, 2 ShVAK + 2 ShKAS | [1,327 P][111] type 10, 4 ShKAS | [1,810 P][111]  | [1,716 P][111]  | same M-25V engine; 2 wing ShKAS replaced by 2 ShVAK; upper hatch 744 against 650 mm; retractable skis from this type on |
| **Tu-2Sh (1946, 2 x NS-37 + 2 x NS-45)**, NS-37 and NS-45 | [8,800 P][155] Tu-2Sh, version unclear | not found | [11,780 P][155]  | not found | two-seat attack version, armor |
| **Su-8**, 4 x NS-37, from Feb 1944 4 x NS-45 | [9,168 P][112] M-71F | not found | [12,213 P][112] text; [12,410 P][112] table | not found | new aircraft, no version without guns |
| **MiG-15bis (also MiG-15, MiG-17)**, N-37D + 2 x NR-23 on one lowering carriage | [3,582 P][156] MiG-15bis; [3,149 P][157] MiG-15 S-3 | not found | [4,960 P][156] MiG-15bis normal; [4,806 P][157] MiG-15 S-3 | not found | not found |
| **Il-28 tail turret Il-K6**, 2 x NR-23 | [12,890 P*][113] Il-28 | not found | [18,400 P*][113]  | not found | none |
| **Grigorovich I-Z**, APK-4 recoilless 76.2 mm (Kurchevsky) | [1,320 P][73] ; [1,180 P][158]  | [943 P][159] I-5, 2-4 machine guns, biplane: different aircraft | [1,648 P][73]  | [1,335 P][159] I-5 | I-5's M-22 engine and center fuselage; new metal rear fuselage, monoplane wing instead of biplane |
| **Grigorovich IP-1**, APK-4 recoilless, 76.2 mm | [1,200 P][160] version not stated | not found | [1,880 P][160]  | not found | not found |
| **Tupolev I-12 (ANT-23)**, APK-4 recoilless, 76.2 mm | [1,540 P][161]  | not found | [2,400 P][161]  | not found | not found |
| **Tupolev DIP (ANT-29)**, APK-8 recoilless, 102 mm | [3,142 P][162] ; [3,876 P*][163] forum | not found | [5,300 P][162]  | not found | not found |
| **Gudkov Gu-1**, 37 mm (Sh-37 by the table, 81 rounds; text says 23 mm) | [3,742 P][164]  | not found | [4,620 P][164]  | not found | not found |
| **Il-20**, 4 x 23 mm (45 mm in the design stage) | [7,535 P*][114]  | not found | [9,500 P*][114]  | not found | not found |
| **Mitsubishi Ki-109**, Type 88 75 mm AA gun, new aircraft cradle, hand loaded | [7,424 P][165] Ki-109; [7,620 P*][166] Ki-109 | [8,649 P][167] Ki-67-Ib bomber | [10,800 P][165] Ki-109; [10,980 P*][166] Ki-109 | [13,765 P][167] Ki-67-Ib, page misprints it as 1,3765 | Ki-109 is about 1,225 kg LIGHTER empty than the bomber: dorsal and side gun positions gone, bomb bay closed, fuel cut from 5,116 to 2,152 liters, left co-pilot station removed, only a 12.7 mm tail gun kept. The difference says nothing about reinforcement. |
| **Piaggio P.108A Artigliere**, Ansaldo 102 mm, a 90/53 bored out | [18,820 P][168] P.108A empty | [17,325 P][8] P.108B empty; [17,320 P][169] P.108 empty | [26,885 P][168] P.108A take-off weight; [29,700 P][168] P.108A maximum; [27,000 P][8] '27 tonne airframe' | [29,885 P][8] P.108B maximum; [29,500 P][169] P.108 gross | Empty weight up 1,495 kg (18,820 - 17,325), two figures from DIFFERENT sites. That already holds the 1,500 kg gun and recoil system, the new solid nose, magazine, and less the old glazed nose, bomb aimer's gear and nose turret. So everything beyond gun and recoil system nets to about zero, which cannot be read as 'no reinforcement'. Torpedo racks and wing turrets stayed. |
| **Saab T 18B**, Bofors 57 mm akan m/47, 40-round drum | not found | [6,093 P][170] Saab 18 empty, Fpl 18 manual 1949, version not named | [9,272 P][171] T 18B maximum take-off | [8,793 P][172] B 18B maximum take-off | T 18B maximum weight is 479 kg above the B 18B, but that is a limit for all loads (torpedo bay, two 20 mm nose guns, crew cut to two), not the gun. No empty weight of the T 18B was found. |
| **Kawasaki Ki-102b (otsu)**, Ho-401 57 mm, 16-round drum | [4,950 P][173] Ki-102 otsu (57 mm) | [4,950 P][173] Ki-102 ko (37 mm Ho-204, turbochargers) | not found | not found | Ko version has 37 mm Ho-204 AND turbochargers. |
| **Kawasaki Ki-45 kai hei (c) and tei (d)**, Ho-203 37 mm, 16-round drum (15 loaded) | [4,000 P][174] Ki-45 kai, version not named; [4,000 P][81] same | not found | not found | not found | not found |
| **Rikugun Ki-93**, Ho-402 57 mm, 20 rounds | [7,686 P][175] ; [7,508 P*][84]  | not found | [11,440 P][175] gross; [10,525 P*][84] normal load | not found | not found |
| **Savoia-Marchetti SM.89**, Breda 37/54 37 mm | [8,800 P][176] SM.89 | [8,846 P][177] SM.84 | [12,634 P][176] maximum | [13,228 P][177] gross | Crew halved, one crew station and bomber gun positions gone, 680 kg of armor and two 37 mm guns added, new nose; engine changes were not checked. Empty weights are nearly equal, so the difference proves nothing. |
| **SPAD S.XII Ca.1**, 37 mm Puteaux SAMC, single shot, short barrel | [587 P][178] SPAD XII | [500 P][118] SPAD VII | [883 P][178]  | not found | Also in the 87 kg: a geared 220 hp engine, longer fuselage and larger wing (Wikipedia); the SPAD VII's engine weight was not checked. So the gun (if 90 kg) cannot fully be in the 'empty' weight, or is much lighter. |
| **Voisin 10 LBR Ca.2**, 37 mm Hotchkiss, hand loaded | [1,450 P][179] LBR cannon version | [1,400 P][179] LAR bomber | [2,200 P][179]  | [2,200 P][179]  | CLEANEST PAIR in this file: same book, same loaded weight, both Voisin 10 (whether engines matched was not checked). +50 kg empty holds gun, mount and any strengthening, less bomb racks and bomb gear. Rounded to 50 kg, so good to about 25 kg. |
| **Voisin 8 LBP Ca.2**, 37 mm Hotchkiss, hand loaded | [1,310 P][179] LBP | [1,310 P][179] LAP | [1,860 P][179]  | [1,860 P][179]  | not found |
| **Voisin 4 LB/LBS**, 37 mm Hotchkiss on a metal tripod | [1,050 P][180] LB and LBS; [1,122 P][181]  | not found | [1,550 P][180]  | not found | Upper wing or whole wing moved back 40 cm 'to compensate for the weapon's recoil and weight', nacelle slightly longer: the cost was balance, not beams. |
| **Tellier 200 hp 'canon' (T.3 type)**, 47 mm Hotchkiss on a movable Voisin mount | not found | [1,150 P][90] standard Tellier 200 hp | not found | [1,795 P][90] standard | not found |
| **Tellier 1,100 hp flying boat**, 75 mm gun | [4,250 P][90]  | not found | [7,500 P][90]  | not found | not found |
| **FBA flying boat, gun trial**, 37 mm | [760 P][182] without fuel or crew | not found | [1,200 P][182] about | not found | not found |
| **Breguet-Michelin BrM.5 Ca.2**, 37 mm Hotchkiss | [1,350 P][183]  | not found | [1,890 P][183]  | not found | not found |

What the cleaner pairs show:

- **I-16 type 17 less type 10** (same engine, two 20 mm guns for two machine guns): +[19 E][111] kg a gun for mounts, feed and a stronger center section, about half the gun's weight.
- **Yak-9T less Yak-9**: loaded weight rose 152 kg, armament weight [147 E][4] kg and fuel 10 kg. Nothing measurable is left for the strengthened nose frame.
- **P-39D less P-400**: the airframes for the 37 mm and the 20 mm gun weigh the same within 12 kg.
- **P.108A less P.108B**: +1,495 kg, almost exactly the 1,500 kg gun with its recoil gear. The figures come from different sites, and a nose turret went out, so this is no proof that reinforcement was zero.

## 4. Parts 2 and 3: did it work, and what turrets needed

### 4.1 What decided success

**The feed failed far more often than the structure.** Three things separate the working installations from the failures:

1. **Where the gun sat.** Guns on the centerline and close to strong structure needed little: a torpedo bay (Saab T 18B), a cannon bay under the wing spar (Mosquito), the propeller shaft (P-39, Yak-9T). Guns far out in a wing yawed the aircraft (Il-2) or twisted it (Spitfire IB).
2. **A long enough recoil.** Working 75 to 105 mm guns moved back [0.53 P][11] m (B-25G), [1.32 P][7] m (Ki-109) and [1.14 to 1.32 P][27] m (AC-130). That kept the force near 50 kN. German armorers accepted [5 to 6 tons P][45]; the Il-2 wing took about [39 kN P*][57] a gun.
3. **Blast.** Muzzle blast on thin skin did as much damage as recoil: Westbury, Ki-109 glazing, FBA hull, Mosquito flaps. The cure was light: blast plates, ribs, tie-rods, rubber buffers.

Rounds per stoppage are almost never published. The exceptions found: the F-86F-2's 20 mm guns had [2.2 stoppages per 1,000 rounds M][184], one in about 450; the Il-2 with ShFK-37 fired on average only 54% of its load before a failure.

### 4.2 The verdicts


**Worked well (12)**

| Aircraft and gun | Why | What the sources say | What fixed it |
|---|---|---|---|
| **Lockheed AC-130E PAVE AEGIS**, 105 mm M102 howitzer, modified, on a pallet and adapter plate (later comparison) | In service from 1972 to today on the same principle: long recoil (1.14 to 1.32 m) and a very big aircraft. | Planned growth was about 2,000 lb; the real growth was 4,750 lb ([source P][27])<br>Test firings with strain gauges at 150 to 160 knots, 8,000 ft; 'stress analysis compared favorably with predicted results' ([source P][27])<br>'Several shells misfired' in the first missions; case crimping changed ([source P][27])<br>96 rounds fired in one sortie on 6 May 1972 ([source P][27])<br>A three-foot blast deflector was needed to keep muzzle blast off the left wing ([source P][27])<br>Gun could be trained 0 to 20 degrees aft and 0 to -40 degrees, so it is a limited flexible mount ([source P][27]) | Blast deflector on the muzzle; crimped cases; wire cage behind the breech ([source P][27]) |
| **Lockheed AC-130 with 40 mm Bofors L/60**, 40 mm Bofors (later comparison) | In service for decades (Wikipedia); no stoppage counts found. | nothing found | not found |
| **de Havilland Mosquito FB Mk XVIII 'Tsetse'**, Molins 6-pdr 7 cwt Class M Mk I | Used in action 1943-45, 'trouble-free', no difficulty with recoil or blast once the flap skin, nose tie-rods and muzzle blast tube were fixed. Limits: feed failed above 2.5 g in the first trials; barrel worn after 300-500 rounds. | 'The gun was found to be trouble-free'; 'No difficulties were encountered with either recoil or blast' ([source P*][32])<br>22 rounds fired in one burst, mean point of impact 10 in off at 400 yd ([source P*][32])<br>rounds failed to reach position when the feed was loaded over 2.5 g ([source P*][32])<br>US observers: violent evasive action and 2.5 g did not cause stoppages (Williams via forum) ([source P*][9])<br>about 450 rounds damaged the underside of the inner flaps, chiefly starboard ([source P*][32])<br>cracks appeared in the nose between the 6-pdr and the .303 guns ([source P*][32])<br>first ground firing dented the underside of the nose; none on the second round ([source P][186])<br>flame 15-30 ft long; rifling worn after 300-500 rounds ([source P*][32])<br>Gun hung from the lower boom of the front spar with two steel struts; loads went straight into the spar center section; recoil buffer under the gun; 'movement was noted on the fuselage side panels' in trials and accepted ([source P][185])<br>Feed failed above 2.5 g at first; after strengthening 'quite reliable' if sideslip was avoided while firing ([source P][187]) | flaps: heavier skin and stronger longitudinal ribs ([source P*][32])<br>nose: tie-rods between gun mounts and nose cone; outer pair of .303 removed ([source P*][32])<br>blast tube with sprung muzzle cap against blow-back; flash eliminator ([source P*][32])<br>feed modified after about 100 rounds in the first week ([source P*][32])<br>Blast plate over the nose cap, stiffening ribs under the inboard flaps, nose stiffened with tie-rods, fuselage bulkhead 2 partly cut away for the barrel (weights not given) ([source P][185]) |
| **de Havilland Vampire T Mk 11 (and Sea Vampire T.22)**, Hispano Mk 5 | Standard service installation with normal loading rules; no trouble noted in the manual. (No separate reliability figure found.) | guns hang on a gun beam with a swinging rear bracket; ball and socket front mount ([source P][188]) | not found |
| **Hawker Hunter F.6 family (A.P.4347F)**, ADEN 30 mm Mk 4 | Mark 6 complied with all requirements, no engine stoppage. | the engine fault 'did not affect Marks 2, 5 and 6' ([source P][189]) | not found |
| **Bf 109 G-6/R6 (also F-4)**, 2 x MG 151/20 | My reading: offered from the F-4 to the G-6 and flown in a measured test, with no structural failure in any source opened. One pilot's complaint about belts under high g. No stoppage count found. | Measured speed loss 12 km/h for the pair ([source M][105])<br>Guenther Rall is said to have claimed that belts snapped under high g ([source P*][190])<br>Loss of maneuverability ([source P*][191]) | not found |
| **Il-2 with VYa-23**, VYa-23 | Production armament; no structural complaint found on the page, reliability not searched further. | Recoil 5,500 kgf on a ground stand, 3,000 to 4,000 kgf when installed in the aircraft where the gun may recoil ([source P*][65]) | not found |
| **I-16 type 17**, ShVAK 20 mm wing | Built in series; only gun gas in cockpit and carburetor is complained of in the related cannon version. | Center section reinforced because of the guns ([source P][192])<br>Wing structure reinforced where the guns were installed ([source P][193])<br>Synchronized cannon I-16PS: powder gas entered cockpit and carburetor ([source P][193]) | not found |
| **Tu-2 with RShR-57**, RShR-57/45 squeeze bore, OKB-16 | Passed factory (Dec 1946 to Feb 1947) and state tests (Apr to May 1947): mounting strong enough, aircraft steady at all speeds, no yaw; recommended for interceptors. Dropped because large guns hit too rarely, not for structural reasons. | Central fuselage strengthened at the attachments; firing in factory tests showed the installation strong enough ([source P][155])<br>Firing in all regimes: aircraft steady, no pull off target; piloting not harder ([source P][155])<br>State tests passed, recommended for fighter-interceptors ([source P][155])<br>Not adopted: combat firing showed low effect of large caliber aircraft guns ([source P][194]) | not found |
| **MiG-15bis (also MiG-15, MiG-17)**, N-37D + 2 x NR-23 on one lowering carriage | Production armament; salvo and single fire at all heights did not affect the engine. | Salvo or separate fire at any height and speed had no effect on the engine ([source P][156])<br>Winch and two pulleys are fixed to frame 5a; carriage with guns and boxes lowers ([source P][156])<br>One H-37D and two NR-23 on the same welded carriage (MiG-17) ([source P][195])<br>Long bursts of the N-37D need 6 s pauses, NR-23 5.3 s ([source P][156]) | not found |
| **Il-28 tail turret Il-K6**, 2 x NR-23 | Production fitting of the Il-28; page reports no structural trouble, reliability not searched further. | 340 kg, 225 rounds per gun, 70 deg each side, 40 down, 60 up; hydraulic drive; largest outside moment 170 kgf m ([source P*][113]) | not found |
| **Saab T 18B**, Bofors 57 mm akan m/47, 40-round drum | In service 1947-1958, full drum could be fired in one burst, accurate to 2,000 m, recoil 'did not have a particularly great effect on the aircraft'. No stoppage count found. | Recoil 'up to 6 tons but did not have a particularly great effect on the aircraft' thanks to 'an excellent recoil-brake design' ([source P*][77])<br>Could fire a full drum smoothly; recoil could be felt by the pilot but did not spoil the aim ([source P][76])<br>Accurate to 2,000 m; drum could not be reloaded in the air ([source P*][77]) | not found |

**Worked with limits (37)**

| Aircraft and gun | Why | What the sources say | What fixed it |
|---|---|---|---|
| **North American B-25G**, 75 mm M4 on airplane mount M6, hand loaded | Gun and structure held; limits were hand loading (3 to 4 rounds a run) and little effect on targets. Usable as a structurally sound installation, but it has no weight split. | 'Structure was strengthened until it could withstand prolonged firing of over-charged rounds' ([source P][196])<br>A complete forward fuselage was built and fired as a ground test piece; it was 'progressively strengthened' until it could stand prolonged 75 mm firing ([source P][14])<br>Firing trials reportedly showed that it could be fired repeatedly without damaging the airframe ([source P*][119])<br>1,253 rounds fired in the 36-day New Britain campaign ([source P][14])<br>At most 3 or 4 rounds per attack run; aircraft must fly straight ([source P][14])<br>The skin fractures reported on the G came from the field-added nose and blister .50s, not from the cannon; fuselage reinforced afterwards ([source P][14])<br>Firing could throw the compass off by up to 15 degrees ([source P][196])<br>Squadron reports named 'increased airframe stress' among the drawbacks (popular site, no source given) ([source P][197])<br>Fifth Air Force use judged a tactical failure (slow loading, small effect), not a structural one ([source P][198])<br>Ordnance manual lists only ordinary faults: broken extractor or recoil spring, oil leak, air in recoil cylinders ([source P][11]) | Repeated strengthening of a ground-fired fuselage section before the first air firing (23 Oct 1942) ([source P][14]) |
| **North American B-25H / PBJ-1H**, 75 mm T13E1 (M5), concentric recoil gear, hand loaded | Same limits as the G. No report of structural damage found, but no test report found either. | Cannon often removed in the field and replaced by two .50s, because of slow fire and small effect ([source P][122]) | not found |
| **Bell P-39D/K/L/M/N/Q**, 37 mm M4 (30-round endless belt) | Mass-produced and used until 1945 with no structural trouble found in any source; the gun's stoppages were disputed. No count of rounds per stoppage found. | Chinn: performance reliable, but the gun was cumbersome and the velocity too low ([source P][18])<br>Reader comment: 'unreliable and prone to jam' ([source P][127])<br>Average accuracy life 1,950 rounds ([source P][17])<br>As the nose ammunition was used up the balance moved aft and the P-39Q became more prone to flat spin ([source P*][199]) | not found |
| **Bell P-39D-1 / D-2 / P-400**, 20 mm M1 or Hispano, 60-round drum | Used in combat; US Hispano known for stoppages; no counts found. | Reader comment: US M1 'much less reliable than the RAF Mk II' ([source P][127]) | not found |
| **Bell YFM-1 Airacuda**, 37 mm M4 in each engine nacelle, flexible, with a gunner; can be locked forward | Fired in flight from a flexible mount, but smoke filled the nacelle; 13 built, never in combat. | Forum post, from reading: when the 37 mm fired the original airframe 'shook'; the side .50s popped rivets and wrinkled the skin, cured by a hydraulic shock-absorbing machine-gun mount ([source P*][200])<br>Firing filled the nacelles with smoke ([source P][130])<br>110 rounds per gun in five-round clips, loaded by the gunner ([source P*][131]) | not found |
| **Lockheed YP-38 (37 mm) and P-38E on (20 mm)**, 37 mm M4 (15 rounds in three clips), then 20 mm Hispano (150 rounds) | 37 mm fit replaced because of ammunition feed, not structure; the 20 mm became standard. | 37 mm arrangement called 'unsatisfactory' by the project officer; 20 mm chosen after tests March to June 1941 ([source P][201]) | not found |
| **Vought F4U-1C**, 4x20 mm AN-M2 (US Hispano) | Structure not reported as a problem; the gun froze and jammed at first. | Navy history: the 20 mm installation 'was also heavier' than the .50 one, no figure ([source P][203])<br>F4U-4 kept six .50s 'primarily due to ongoing reliability problems' of the US Hispano; corrected later, leading to F4U-4B and F4U-5 ([source P][203])<br>Early 1C jammed at high altitude until better gun heaters were fitted (game wiki) ([source P][202]) | Improved gun de-icers / heaters ([source P][202]) |
| **North American F-86F-2 GunVal**, 4x20 mm T-160 (M39) | Worked after the gas fix. The trouble was gas, not strength. No weight found. | Gun gas vented into the intake put out the engine; at least two aircraft lost; grounded for a while ([source P][204])<br>Combat evaluation ended May 1953 'with generally satisfactory results once the fix was in place' ([source P][204]) | Horseshoe-shaped clip in the muzzle troughs threw the gas away from the nose; intake ports welded shut; two-or-four-gun switch ([source P][204]) |
| **Hawker Hurricane Mk IID (and Mk IV)**, Vickers 40 mm Class S | Gun and installation reliable in the desert ('almost flawlessly'), but recoil below the centre of gravity pushed the nose down hard, it slowed the aircraft and low speed made it vulnerable. | guns and installation worked 'almost flawlessly' in the Western Desert; troubles came from ammunition short of propellant ([source P][206])<br>first air firing: ejected cartridges misfed; accepted once cured (Caygill, from A&AEE reports) ([source P][205])<br>recoil from guns well below the centre of gravity gave a severe nose-down trim change ([source P][205])<br>firing slowed or the installation cost 40 mph: article text 'slowed the aircraft by a significant 40 mph', linked to guns, ammunition and dust filters ([source P][35])<br>Mk IV top speed about 290 mph with the guns ([source P][207])<br>Boscombe Down tests on Z2326 in September 1941 successful ([source P][206]) | case ejection corrected before service ([source P][205]) |
| **Vickers Type 161 (F.29/27)**, C.O.W. 1.5-pdr | Firing had no unusual effect on the aircraft; only one prototype and few rounds known. | 'firing the gun produced no unusual effects on the aircraft or its performance' (forum text) ([source P*][134]) | not found |
| **R.A.F. F.E.2b, Nos. 100 and 102 Squadrons**, Vickers 1.59 in Mk II 'Crayford' | Fired in action (50 aimed rounds in 30 minutes); trouble was hang-fires and triggers, not structure. | No. 102: train stopped after about 30 rounds; enthusiastic report ([source P][39])<br>No. 100: hang-fires, five-minute wait after a misfire, weak trigger springs ([source P][39]) | not found |
| **Hawker Hunter F.4 (A.P.4347D)**, ADEN 30 mm | Blast and gas put out Avon engines at height, links battered the belly, a string of small modifications followed; good after that. | engines liable to stop when guns fired, first reported September 1954; Marks 1 and 4 only, not 2, 5, 6 ([source P][189])<br>firing held to low altitude; spent links damaged the lower fuselage ([source P][208]) | modified engines from February 1957 cleared firing at any altitude ([source P][189])<br>external link collectors (Mod 302, 19.75 lb), blast deflectors (Mod 647, 18 lb) ([source P][97]) |
| **Hs 129 B-2/R2**, MK 103 | The main service version, but the gun jammed often at first. No airframe damage reported. | The MK 103 'had a disappointing debut, suffering from frequent jams'; trouble with the reloading mechanism in front line conditions ([source P][140])<br>Speed loss with the pod 6 km/h ([source P*][3]) | not found |
| **Hs 129 B-3**, BK 7,5 | Fired and fought, but was cleared only for limited use, and long use damaged the airframe. Do not use as a 'worked' point without that note. | Prolonged use of the BK 7,5 caused damage to the airframe ([source P][140])<br>Problems with shell case ejection meant the gun was only cleared for limited operational use ([source P][140])<br>Severe muzzle blast and recoil; the weight made the aircraft 'almost unmanageable' ([source P][209])<br>Recoil could throw the aircraft into attitudes it could not recover from with the gun still attached; the pod could be dropped ([source P][10]) | New hydraulic recoil damper and new muzzle brake compared with the PaK 40 ([source P][100]) |
| **Ju 88 P-2, P-3**, 2 x BK 3,7 | Replaced the P-1 because the recoil was lower; no stoppage or damage figures found. | The 37 mm guns recoiled less and fired fast enough to be used against heavy bombers ([source P][210]) | not found |
| **Me 410 A-1/U4, A-2/U4, B-2/U4**, BK 5 | The STRUCTURE worked: blast and recoil did no damage. The FEED did not: often one shot, then a jam. Usable as a point for weight of mount. | Recoil was taken by two hydro-pneumatic cylinders above the gun cradle ([source P][211])<br>Muzzle blast was 'so distributed over the airframe that no damage was caused' ([source P][211])<br>Rare for more than one shell to be fired without the weapon jamming; broken belt links in the magazine feed ([source P][211])<br>Often malfunctioned in bursts over five rounds, so bursts were limited to three ([source P*][212])<br>Speed loss 15 km/h ([source P*][101]) | An improvised clearing device helped to some extent ([source P][211])<br>Burst limiter of three rounds ([source P*][212]) |
| **Ju 87 G-1, G-2 (weights from the Ju 87 D-3 and D-5 with the same pods)**, 2 x BK 3,7 | Used in numbers to 1945 and no structural damage was found in the sources, but the aircraft was slow, clumsy and held to under 3 g. | Speed fell to 259 km/h because of the drag; less agile than the D ([source P][213])<br>Limited to maneuvers of less than 3 g ([source P][103])<br>An RLM officer noted that the experiments were not successful ([source P][213])<br>Speed loss 33 km/h ([source P*][102]) | not found |
| **Yak-9T**, NS-37 (11P-37) | The only mass-produced Soviet 37 mm fighter: army trials called it needed by the air force. But firing opened pipe joints, cracked some parts and only the first 1 to 3 shots were aimed. | Large recoil (about 5,500 kgf) broke pipe joints and led to cracks and destruction of separate parts; better assembly quality was required ([source P][4])<br>Recoil threw the aim off after 2-3 shots; short bursts recommended ([source P][4])<br>Army trials July-Aug 1943, 34 aircraft: 49 of 110 victories by Yak-9T, 12 lost; the conclusion said the air force needed it ([source P][4])<br>Fired at 300-350 km/h indicated, the first shot was accurate, later ones scattered, burst pitches nose up (tested on Yak-9TK) ([source P][146])<br>Only 1-2, at most 3 aimed shots ([source P][148]) | Front fuselage frame strengthened; higher assembly quality of pipework demanded ([source P][4])<br>Later N-37 (lower velocity, lower recoil) on Yak-9UT: 4-5 shot bursts almost without losing aim ([source P][147]) |
| **Yak-9UT**, N-37 (prototype) | State tests recommended it for production; 4-5 shot bursts almost keep the aim. Production aircraft got the NS-23. | Recoil of N-37 lower than NS-37, so fire is steadier; a 4-5 shot burst hardly disturbs aim ([source P][147])<br>State tests March to July 1945: armament needed by the air force, recommended for series ([source P][147]) | not found |
| **Yak-7-37**, MPSh-37 (Shpitalny Sh-37) | Fought with success (10 victories for 7 of its own lost or damaged) and recoil was borne 'on the whole painlessly', but the gun failed in tests (ring crack in the barrel) and only 22 were built. | Recoil was borne by pilot and aircraft on the whole painlessly ([source P][109])<br>Oil leaked from the rear reduction gear shaft seal after 200-300 rounds ([source P][109])<br>Ring crack in the barrel of the MPSh-37; the gun did not fire in the air in the state tests ([source P][109])<br>Army trials: 10 shot down, 2 damaged; 4 own lost, 3 damaged ([source P][109]) | Oil leak cured by opening the leather cuffs and a conical bush with spiral grooves ([source P][109]) |
| **Il-2 with NS-37**, NS-37 | Series built (about 1,000) and structure held, but the guns off the centerline yawed the aircraft: bursts of 2-3 rounds, 2.98% hits, production stopped 12 Nov 1943. | Hits on tanks 43% of sorties, 2.98% of rounds fired ([source P*][54])<br>Bursts limited to 2-3 shots; heavy scatter from recoil and unsynchronized guns ([source P*][62])<br>Production stopped by decree 4154 of 12 Nov 1943 ([source P][52])<br>Aircraft became more inert in turns because of mass spread and fairings; longitudinally unstable ([source P*][62]) | State tests recommended an urgent muzzle brake; the NS-37M (1944) absorbed about 40% of recoil energy but was never fitted to series aircraft ([source P][52]) |
| **MiG-9 (N-37 + 2 x NS-23)**, N-37 | Structure held, but gun gas stopped the RD-20 engines above 7,000 m: N-37 forbidden above 3,000 m; the gas deflector broke after 813 rounds. | Salvo from all guns stops the engines above 7,000 m ([source P][214])<br>From July 1948 the N-37 was allowed only below 3,000 m ([source P][214])<br>The 'butterfly' gas deflector fell apart after 813 rounds ([source P][214]) | not found |
| **Mitsubishi Ki-109**, Type 88 75 mm AA gun, new aircraft cradle, hand loaded | Gun and mount passed bench, low temperature and depression tests with 86+ rounds and air firing followed, then production; but first ground shot on the aircraft blew out the nose glazing, shots were single and hand loaded, 20 a minute claimed at best, and it never succeeded in combat. | Bench firing Apr 24-28, 1944: results good; 86 rounds fired in the acceptance test ([source M][7])<br>Low temperature tests to about -40 C passed; electric firing worked over 60 times in a row at 0 to -19 degrees depression, run-out 'comparatively good' ([source M][7])<br>PLAN Sept 1944: 24 rounds on the ground, 39 in the air, to check mount and airframe strength, vibration and accuracy; the article does not give the results ([source P][7])<br>First shot on the ground blew out the nose windshield; charge cut, strong rubber cushioning added, then worked back up to full charge ([source P][115])<br>Ground and air firing at Tachikawa 'successful, and an order for 44 aircraft followed'; fuselage 'strengthened' ([source P][165])<br>One B-29 hit with the first round at about 9,000 m, no second shot ([source P][115]) | Reduced charge, rubber buffering of the glazing, stepwise return to full charge ([source P][115]) |
| **Piaggio P.108A Artigliere**, Ansaldo 102 mm, a 90/53 bored out | Over 280 rounds fired and most accounts call the tests satisfactory, but one Italian account reports cracked nose skin, strong shaking, yaw and poor accuracy; one prototype, never in combat. | Tests 'satisfactory'; over 280 rounds fired in 24 h 40 min of flying (Bignozzi, Sgarlato by way of Wikipedia) ([source P][8])<br>Recoil 'very strong' but the 27 tonne airframe 'was able to absorb it' ([source P][8])<br>Nose duralumin skin cracked in several places when firing; aircraft shook dangerously, yawed, gained or lost height, surfaces damaged, fire inaccurate; 'judged dangerous for the crew' ([source P][215])<br>Ground firing at Furbara; needed new firing tables because the gun pointed down; 50-round magazine offset to port; gun was first shot on a test rig ([source P][216]) | not found |
| **Kawasaki Ki-102b (otsu)**, Ho-401 57 mm, 16-round drum | Airframe took the recoil without damage, but the gun could almost never fire its full 16 rounds, and muzzle flash blinded the pilot at night. | Recoil of 1 t carried without damaging the airframe ([source P][78])<br>Bad feeding: could hardly ever fire all 16 rounds; stopped after 2-3 rounds at the show before the Emperor ([source P][78])<br>Night firing: flash blinded the pilot for about 10 seconds ([source P][78]) | not found |
| **Kawasaki Ki-45 kai otsu (b)**, Type 94 37 mm tank gun, hand loaded | Structure not reported as a problem; one shot about every 30 seconds, two rounds a pass. | Reloaded by hand by the rear man: about one shot in 30 seconds; poor ballistics ([source P][81])<br>Usually only two rounds on each pass ([source P][174]) | not found |
| **Kawasaki Ki-61-I tei (d)**, Ho-5 20 mm | Built as a production version; the reported cost was weight and speed. No firing reliability figures found. | Top speed fell from 590 to 560 km/h (580 in another source), climb worse ([source P][116]) | not found |
| **Nakajima Ki-44-II otsu (b), wing 40 mm**, Ho-301 40 mm, caseless rounds, 8 per gun | Fired in combat, but rivets had to be checked every 100 rounds and range was very short. | After every 100 rounds fired the airframe had to be checked for loosened rivets ([source P][82])<br>Pilots had to get very close because of the low velocity ([source P][82]) | not found |
| **Sud-Ouest Vautour IIA/IIN**, DEFA 552 30 mm, 100 rounds each | Standard armament; firing all four at height could put out the engines or harm the radome. | First model DEFA 551 had 'many malfunctions' ([source P][87])<br>All four guns together caused engine flame-outs at high altitude or radome damage ([source P][87]) | not found |
| **SPAD S.XII Ca.1**, 37 mm Puteaux SAMC, single shot, short barrel | Eight at the front in 1918; hand loading, fumes, engine shaking and poor aim. No structural failure found. | 'The weight of the cannon severely limited the aircraft's performance'; engine vibration and cannon gases made it extremely difficult to fly in combat (Davilla/Soltan) ([source P][178])<br>Recoil taken by a brake adapted for aircraft use; single shot, reloaded after every round; slow, smoke ([source P][182])<br>The engine's gearbox and vibration troubles, not the gun, held it back ([source P][182]) | Later cannon engine got wider main bearings (38 to 42 mm) and a stiffer front crankshaft ([source P][182]) |
| **Voisin 10 LBR Ca.2**, 37 mm Hotchkiss, hand loaded | Structure held, used against ground targets at night; hard to aim, not widely used. | Cannons 'were not widely used' on the Voisin 10; cannon versions did not spread because of the trouble of aiming at night ([source P][179]) | not found |
| **Voisin 8 LBP Ca.2**, 37 mm Hotchkiss, hand loaded | Some success against ground targets, useless in air combat; many guns taken out in service. | Cannon version was unworkable in air combat, had some success against ground targets, many guns removed ([source P][217]) | not found |
| **Voisin 4 LB/LBS**, 37 mm Hotchkiss on a metal tripod | Good against fixed ground targets, too slow and hard to aim in the air. | Gun weight 'suddenly changed' the balance and made the first trial aircraft hard to control (Frantz) ([source P*][88])<br>1913 ground trial: about 70% hits on a sheet at 500 m ([source P*][88]) | not found |
| **Tellier 200 hp 'canon' (T.3 type)**, 47 mm Hotchkiss on a movable Voisin mount | Trials at Saint-Raphael 'showed the idea was sound'; bow cockpit had to be strengthened. No firing numbers. | Trials at Saint-Raphael prove the solution good; bow cockpit 'being reinforced' ([source P][90]) | not found |
| **Tellier 1,100 hp flying boat**, 75 mm gun | Firing trials went on for two years on one prototype; no damage reported in the source, but it was never put in service. | Structure tested on the ground by the naval artillery service; fired for two years; throwing out cases in flight was a problem ([source P][90]) | not found |
| **Breguet-Michelin BrM.5 Ca.2**, 37 mm Hotchkiss | One LVG broke up from a direct hit in March 1916, but little use in air combat. | Flown without the gun it needed ballast in the nose ([source P*][88]) | not found |
| **Friedrichshafen G.IIIa and A.E.G. G.IVk**, Becker 20 mm | G.IIIa used it for strafing on the way home and G.IVk tests were a success; Gotha G.I tests were unsatisfactory and tests in small aircraft 'not so successful'. | G.IIIa had a Becker in the nose and strafed on return flights; G.IVk 'successfully tested in April' (Williams, Flying Guns, quoted in the forum) ([source P*][218])<br>Gotha G.I tests unsatisfactory; small aircraft 'not so successful' ([source P][91]) | not found |

**Failed (23)**

| Aircraft and gun | Why | What the sources say | What fixed it |
|---|---|---|---|
| **Douglas B-18 with 75 mm field gun (Wright Field)**, 75 mm field gun ('M1898' in a photo caption, snippet only) | Trial only, results below expectation; no weights. | Fired in flight in 1939; results 'less favorable than expected' ([source P][219]) | not found |
| **Hawker Hurricane II trial**, Rolls-Royce 40 mm BF/BH | Two breech explosions; rejected and order cancelled. Gun fault, not structure. | rejected after two breech explosions and malfunctions with temperature and pressure change ([source P][205])<br>'overly sensitive during air firing trials' ([source P][206]) | not found |
| **Westland C.O.W. Gun Fighter (F.29/27)**, C.O.W. 1.5-pdr | 'Trials did not give satisfactory results'; no detail on why. | trials did not give satisfactory results; 39 rounds carried ([source P][220]) | not found |
| **Westland Westbury (4/24)**, C.O.W. 1.5-pdr | Blast and recoil problems never solved: 13 reports of structural damage 1927-30. | first firing broke several wing ribs ([source P][135])<br>thirteen reports of structural damage 1927-1930; problems absorbing blast and recoil ([source P][135])<br>fired successfully in the air, also when trained to the side ([source P][221]) | rubber-sprung shield over the upper wing; damage went on ([source P][135]) |
| **Royal Aircraft Factory F.E.3 / A.E.1**, C.O.W. 1.5-pdr | Recoil itself 'not excessive' hung from a roof; the single tail boom was too weak for flying at all. | test-fired hanging from the hangar roof: recoil not excessive ([source P][136])<br>tail boom not strong enough for safe flying ([source P][136]) | not found |
| **Boulton Paul P.92 (F.11/37)**, Hispano 20 mm | Never completed, but its ring test is the only British evidence on turret structure: the first ring support failed for lack of stiffness. | the big ring sat where the airframe flexes, so it could jam; it was made as rigid as possible; 'The first attempt failed under testing leading to a redesign' ([source P][137]) | redesigned ring support; weight not given ([source P][137]) |
| **Supermarine Spitfire Mk IB / VB**, Hispano Mk I/II | As first fitted (IB) guns jammed after a few rounds; the later B-wing installation with better mounts was accepted and used in quantity (VB). | 41 rounds fired before both guns jammed, 13 January 1940 ([source P*][40])<br>only 2 of 12 aircraft could fire all their ammunition in one fight ([source P][222])<br>wing twisted in tight turns and the drum touched the skin and jammed; cold; bad ejector deflector plates ([source P*][40]) | new case deflector plates; gun heating; R6770 tried modified spars; stop-gap B wing with two Hispano and four .303 ([source P*][40])<br>improved cannon mounts ([source P][222]) |
| **Ju 88 P-1**, 7.5 cm PaK 40 / BK 7,5 | Its first 75 mm gun damaged the aircraft and the PaK 40 was only 'slightly less destructive'; two shots per pass; soon replaced by the 37 mm version. | The first 75 mm KwK 39 gun 'tended to damage the aircraft when fired', so the slightly less destructive PaK 40 was used ([source P][210])<br>Could only fire twice in one pass ([source P][210])<br>Slow and vulnerable, about 40 built, soon replaced by the P-2 ([source P*][223]) | not found |
| **Fw 190 A-5/U11, A-8/R3**, 2 x MK 103 | Too heavy and draggy in flight tests, only limited use. Failure was performance, not breakage. | Poor performance in the flying tests due to excessive weight and drag of the nacelles ([source P*][224])<br>Fairings were added to cut drag and absorb firing vibration ([source P*][224]) | not found |
| **He 177 A-3/R5**, BK 7,5 | Dropped because the recoil caused structural problems. | Abandoned because of structural problems caused by the recoil; one source says planned and never built ([source P][225])<br>A small number built; structural problems from the recoil ([source P][226]) | not found |
| **Yak-9K**, NS-45 (111P-45) with muzzle brake | Not mass-produced because the gun was not reliable enough; recoil opened oil and water seals, pipes and radiators. Tactically good: 10 rounds per kill. | Recoil led to oil and water leaks through seals, pipes and radiators and to cracks in pipes and radiators ([source P][56])<br>Below 350 km/h the aircraft was swung sharply; aimed fire only above 350 km/h and in bursts of 2-3 shots ([source P][56])<br>Army trials on 44 aircraft, 340 sorties, 12 victories, 1 loss, 10 rounds per kill ([source P][56])<br>Not put in mass production: gun insufficiently reliable ([source P][56])<br>Forum claim: cylinder banks of the VK-105 cracked, climb down about 20%, 60 built, production halted ([source P*][58])<br>On Yak-9TK single shots only, near maximum speed ([source P][146]) | Muzzle brake said to absorb up to 85% of recoil energy; still not enough for series use ([source P][56]) |
| **LaGG-3 series 34 (K-37)**, Sh-37 / MPSh-37, later NS-37 | Sh-37: many design and production defects of the gun installation, short bursts of 1-2, damage to the fuselage; replaced by the NS-37 in the same airframe, which passed. | The gun's power could not be fully used because of many design and production defects of the installation ([source P][150])<br>Recoil about 5,500 kgf damaged the fuselage; nose dropped, aim lost at low speed; bursts of 1-2 rounds ([source P][64])<br>In long bursts the aircraft lost speed ([source P][150])<br>Only 21 of 50 required rounds fit ([source P][150])<br>NS-37 more reliable than Sh-37; NS-37 adopted 30 Dec 1942 after repeated state tests on LaGG-3 ([source P][64]) | Sh-37 replaced by the NS-37, about 100 kg lighter and more reliable ([source P][63]) |
| **Il-2 with ShFK-37**, ShFK-37 (Shpitalny) | Nearly every second sortie had at least one gun fail; the mounting was not stiff enough; accuracy about 4 times worse. | Weight fired per failure averaged only 54% of the ammunition load; almost every second sortie had a gun failure ([source P*][110])<br>Insufficient stiffness of the gun mounting, strong recoil and no synchronizing reduced accuracy about 4 times ([source P*][110])<br>Because of the large magazine the lower structure of the wing had to be reinforced ([source P*][62])<br>Most service pilots did not support it ([source P][63]) | Replaced by the lighter belt-fed NS-37 ([source P*][54]) |
| **Il-2 with NS-45**, NS-45 | Firing at small targets in the air unsatisfactory; peak recoil 7,000 kgf against 4,000 kgf the wing mounting could take. | Maximum recoil on the ground stand 7,000 kgf; it had to come down to at least 4,000 kgf ([source P*][57])<br>Range tests: unsatisfactory effect of fire from the air on small targets; not put in series ([source P*][227])<br>Tests dragged on to 8 Feb 1944 because of the gun's mechanism ([source P*][57])<br>Recoil almost twice what the wings could safely handle (about 4,000 kgf) ([source P][59]) | NS-45M muzzle brake absorbing up to 85% of recoil energy was developed as a result ([source P*][57]) |
| **Tu-2 with 76.2 mm gun**, 76.2 mm gun, type not stated | Recoil on the structure could not be brought down; tested in a firing butt only, never flew with it. | Because of the large recoil, whose effect on the airframe could not be reduced, tests stopped at the firing butt ([source P][155]) | not found |
| **Grigorovich I-Z**, APK-4 recoilless 76.2 mm (Kurchevsky) | Life when firing no more than 400 rounds (air force wanted 1,000): the rear blast opened rivet seams, cracked tail brackets and burst fabric. | After about 240 rounds per gun: rivet seams opened, tail brackets cracked, fabric burst; inspection after every 100-150 rounds ([source P][73])<br>Service life when firing not more than 400 rounds; one aircraft stood 340-360 ([source P][73])<br>Exhaust nozzle of one gun torn off in air firing ([source P][73]) | Tail stiffened with outside beads; metal rear fuselage ([source P][73]) |
| **Grigorovich IP-1**, APK-4 recoilless, 76.2 mm | Gun mounting not stiff enough; recoilless guns given up in 1936 for normal 20 mm guns. | Insufficient stiffness of the APK mounting ([source P][160]) | not found |
| **Tupolev I-12 (ANT-23)**, APK-4 recoilless, 76.2 mm | A gun diffuser burst in flight on 21 March 1932 (year not certain) and cut the tail controls; the boom broke on landing. | Over 100 good rounds on the ground, then the diffuser burst at 1,000 m; the boom broke on landing ([source P][161]) | Diffuser wall to be thickened and ribbed ([source P][161]) |
| **Saab T 18B, trial 1949**, two Bofors 40 mm L/70 | Recoil shattered the nose glass and ended the tests. | Tested in 1949 with twin 40 mm L70 instead of the 57 mm; recoil shattered the nose glass and ended the tests ([source P][170]) | not found |
| **Mitsubishi A6M3 with 30 mm (trial)**, Type 2 30 mm | Sources conflict: fitted 'with a simple change' and fired well in tests, but one aircraft is said to have come apart in the air when firing, and the navy judged the Zero too fragile. | Ground firing Dec 8, 1942: 3 single and 5 rapid shots; fired in the air in May 1943 ([source P][228])<br>One A6M3 broke up in the air 'due to the large recoil' in its first attack on a B-17; navy found the A6M too fragile ([source P*][229]) | not found |
| **Yokosuka D4Y and Nakajima C6N, oblique 30 mm (trials)**, Type 5 30 mm | Strong recoil and shaking; dropped. | Violent recoil and vibration when fired as an oblique gun in Suisei and Saiun; not adopted ([source P][85]) | not found |
| **FBA flying boat, gun trial**, 37 mm | Hull side tore away when firing sideways. | On a sideways shot at 300 m the front left side of the hull tore off and the trials ended ([source P][182]) | not found |
| **US Model 1918 37 mm aircraft cannon trials**, 37 mm M1918, single shot, swivel mount | Too much recoil, and the blast could damage fabric covering. | Recoil excessive; blast could damage the fabric-covered aircraft; single shot took too much attention ([source P][230]) | not found |

**Not enough evidence to judge (41)**

| Aircraft and gun | Why | What the sources say | What fixed it |
|---|---|---|---|
| **Beech XA-38 Grizzly**, 75 mm T9E2 gun, T13 feed, T15E1 mount (T15E1 / M10) | Flew and fired, but no reliability data found; only two built. | Ground fired at Tulsa, air fired over Great Bend, Kansas, July 1944; no round count or stoppages given ([source P][16]) | not found |
| **Douglas XA-26B / A-26B with 75 mm nose**, 75 mm T7, or 75 mm + 37 mm, or two 37 mm | No weights, no test result found. | AAF told Douglas on 18 July 1942 to fit 75 mm guns in all 500 aircraft on order; the plan was later dropped (forum post quoting McDonnell Douglas Aircraft since 1920, vol. I) ([source P][231])<br>Nose options: 75+37 mm, 75 mm+2x.50, 2x37 mm, 37 mm+4x.50, 37 mm+2x.50; crew of 3 with the 75 ([source P][232]) | not found |
| **Lockheed XP-58**, 75 mm M5 plus 2x.50, or 4x37 mm (proposed noses) | No gun weights and no firing results found. | nothing found | not found |
| **Bell P-63A/C**, 37 mm M4, later M10 | No P-63 firing report or weight split opened. | nothing found | not found |
| **Bell P-63D**, 37 mm M9E1, high velocity, 48 rounds | One aircraft, lost in a dive test; no firing report found. | nothing found | not found |
| **Boeing CH-47C with two XM204 howitzers (DESIGN STUDY, never built)**, 105 mm XM204 soft-recoil howitzer | Paper design by Boeing Vertol; do not fit to it as a working installation. | nothing found | not found |
| **de Havilland Mosquito with 32-pdr (3.7 in)**, 32-pdr / 3.7 in with Galliot muzzle brake | Sources contradict each other on whether it was ever fired in the air. Do not fit to it. | 'some successful air firings were made before the aircraft was scrapped' (Hardy) ([source P*][5])<br>Wikipedia, citing C. Henry: flew and fired without problems ([source P][34])<br>forum review of the evidence: static tests proven, no evidence that a real gun was flown and fired ([source P*][33])<br>stress calculations had been done for the 32-pdr (Clarke, relayed by forum) ([source P*][33]) | not found |
| **Bristol Beaufighter I R2055 (4th prototype)**, Vickers S (starboard) and Rolls-Royce BH (port) | Comparison test bed; led to the S gun on the Hurricane IID. No weights or structural notes found. | Vickers S recommended for any future use ([source P][35])<br>trials led to the Vickers gun on the Hurricane IID; not fitted to production Beaufighters ([source P][233]) | not found |
| **North American Mustang I AM106**, Vickers S | Only a game forum names it. | two 40 mm S guns under the wings of AM106 (WEAK, game forum) ([source P*][234]) | not found |
| **Hawker Tempest V SN354**, Vickers Class P | 'Showed promise', war ended. | testing showed promise; never produced; 38 rounds a gun ([source P][235]) | not found |
| **Vickers Wellington II prototype L4250**, Vickers S | Flown and fired in autumn 1940, not adopted. Tail changed to twin fins for lateral stability with the big turret, so the cost was aerodynamic. No weights. | converted with gun and gunsight in a dorsal turret ([source P][35])<br>oversized dorsal turret; 'eventually fitted with twin tailfins, to deal with lateral stability problems' ([source P][236])<br>tested, but not adopted for bombers ([source P][206]) | twin fins ([source P][236]) |
| **Boeing Fortress IIA FK185**, Vickers S | Trial only, AP firing June 1944. | B.16 mounting by Bristol in the nose; AP tested June 1944 ([source P][35]) | not found |
| **Handley Page O/100, F.E.2h, DH.4 and others**, Davis recoilless 6-pdr | Used experimentally only; no result found. | tested on various aircraft, experimental use only ([source P][43])<br>three F.E.2h fitted with it to fire downward ([source P][237]) | not found |
| **Hs 129 B-1/R2, B-2/R2**, MK 101 | Used in service, but no stoppage or structural figures found; reports complained of armor penetration, not of the mount. | Reports came in about the MK 101 being ineffective against newer T-34s (penetration, not reliability) ([source P][100])<br>Speed loss with the pod 6 km/h ([source P*][3]) | not found |
| **Hs 129 B-2/R3**, BK 3,7 | Few made and no test result found. | Carried a BK 3,7 with 12 rounds in the belly; the two machine guns were removed ([source P*][238])<br>Relatively few were converted, in favour of the 75 mm versions ([source P][100]) | not found |
| **Ju 88 P-4**, BK 5 | Only a small number built; no test result found. | Smaller ventral pod with the self-loading BK 5 ([source P*][223]) | not found |
| **Me 410 B-2/U1 (label as in the source)**, 2 x MK 103 | Weights only. | Speed loss 1 km/h ([source P*][101]) | not found |
| **Me 410 A-1/U2, B-2/U2**, 2 x MG 151/20 in WB 151 pack | Weights only. | nothing found | not found |
| **Bf 110 G-2/R1**, BK 3,7 | No test or service result found. | Speed loss 54 km/h ([source P*][104]) | not found |
| **Bf 110 G-2 belly pack (M-1)**, 2 x MG 151/20 | Weights only. | Speed loss 40 km/h ([source P*][104]) | not found |
| **Bf 109 G-6/U4 with MK 108 gondolas**, 2 x MK 108 | No evidence of front line use; no weight found. | A poster says the photo shows a Rechlin test aircraft; another that there is no evidence of operational use ([source P*][239]) | not found |
| **Bf 109 G-6/U4 engine cannon**, MK 108 | A captured note says it 'had not been very successful'. | British intelligence note on a captured document: the MK 108 in the Me 109 had not been very successful ([source P*][239]) | not found |
| **Fw 190 A-8/R2**, 2 x MK 108 | Ordinary service fit with no trouble reported in the sources opened, but no test report either. | Speed loss 0 km/h ([source P*][106]) | not found |
| **Fw 190 A-5 wing pods**, 2 x MG 151/20 | Weights only. | Speed loss 39 km/h ([source P*][107]) | not found |
| **Fw 190 A-5 outer wing**, 2 x MG FF/M | Ordinary service fit with no trouble reported in the sources opened, but no test report either. | Speed loss 6 km/h ([source P*][107]) | not found |
| **Me 262 A-1a/U4**, MK 214 A (BK 5 first) | Two prototypes, not accepted for production. The BK 5 jammed often in it. | With the BK 5 the cannon was 'prone to jamming' on the Me 262, and the flash blinded at night ([source P][49])<br>The first MK 214 was over-complicated ([source P][51])<br>The airframe had to be changed to take the recoil (no weight given) ([source P*][240]) | not found |
| **He 177 A 'Stalingradtyp'**, BK 5 | Used in combat in a few aircraft; no result found. The date is before the usual date of the BK 5, so the gun's name is doubtful. | Field units fitted a BK 5 with 21 rounds in the gondola in winter 1942 ([source P][225]) | not found |
| **He 177 A-1/U2 Zerstoerer**, 2 x MK 101 | Twelve test aircraft; no result and no weight found. | Twelve converted, pair of MK 101 with limited movement in an enlarged gondola ([source P][225]) | not found |
| **Yak-9TK**, interchangeable ShVAK 20, VYa-23, NS-37 or NS-45 | Single test aircraft: ShVAK and VYa-23 no aiming trouble, NS-37 first shot only, NS-45 single shots only. | At 250-260 km/h ShVAK and VYa-23 gave little recoil that did not disturb aim; at 400 km/h long bursts possible ([source P][146])<br>NS-37 at 300-350 km/h rocked the aircraft strongly; each further shot of the burst went higher ([source P][146])<br>NS-45: single shots only, near maximum speed; not reliable enough ([source P][146])<br>Gun change possible in the field with a set of attachment units ([source P][146]) | not found |
| **Tu-2Sh (1946, 2 x NS-37 + 2 x NS-45)**, NS-37 and NS-45 | No firing results found. | nothing found | not found |
| **Su-8**, 4 x NS-37, from Feb 1944 4 x NS-45 | No firing results on the page; war ended the program. | After tests the rear fuselage was strengthened (not said to be due to firing) ([source P][112]) | not found |
| **MiG-9 with N-57**, N-57 (100P) | The gun was replaced by a dummy, then by the N-37 so that firing would not stop the engines. Never served. | Dummy fitted in place of the N-57; first 49 aircraft had mock armament for it ([source P][214])<br>A Yak-9 trial of the N-57 found recoil too heavy even with a large muzzle brake (forum) ([source P*][70]) | not found |
| **Tupolev DIP (ANT-29)**, APK-8 recoilless, 102 mm | Aircraft unstable; work stopped with the gun in 1936. | Stopped 28 March 1936 after work on the APK-8 ended ([source P][162]) | not found |
| **Tu-4 with V-0902 (project)**, V-0902, 100 mm, Grabin TsNII-58 | Gun made 1948, bench firing 1949; no flight test papers found. | Experimental gun made 1948, bench firing 1949; flight papers not found ([source P*][70]) | not found |
| **Tu-1 (63P)**, 2 x NS-45 (nose) + 2 x NS-23 (wing roots) | Dropped for its engines; no firing results found. | Abandoned because of its unreliable engines ([source P][59]) | not found |
| **Gudkov Gu-1**, 37 mm (Sh-37 by the table, 81 rounds; text says 23 mm) | Crashed on its first flight, not caused by the gun. | nothing found | not found |
| **Il-20**, 4 x 23 mm (45 mm in the design stage) | Guns not the reason for cancelling. | nothing found | not found |
| **Kawasaki Ki-45 kai hei (c) and tei (d)**, Ho-203 37 mm, 16-round drum (15 loaded) | Standard armament of two production versions and no airframe trouble mentioned, but no source read says how reliably it fired. | No firing faults or damage mentioned in either article ([source P][80]) | not found |
| **Mitsubishi Ki-46-III otsu + hei**, Ho-204 37 mm firing obliquely up, plus two Ho-5 20 mm in the nose | Built and issued in small numbers; no firing results found. | Engineer Ikeda, who did the conversion: 'apart from reinforcing the part of the oblique gun's mount, the airframe was not specially strengthened' (Ikari, Shin-shitei, 1997, note 12) ([source P][241]) | not found |
| **Rikugun Ki-93**, Ho-402 57 mm, 20 rounds | One 20-minute flight; the gun is not reported as fired from the aircraft. | Ho-402 'failed to achieve adequate performance in testing' ([source P][175]) | not found |
| **Savoia-Marchetti SM.89**, Breda 37/54 37 mm | Fired at Guidonia with results called 'quite good', but one aircraft, nose-heavy and seldom flown; no firing data. | Firepower tests 'quite good'; hard to fly, nose-heavy, difficult to land ([source P][176]) | not found |

Searched for without finding that they were built and fired, or without any usable figure: Dewoitine D.510 and Morane-Saulnier MS.406 mounts, Arsenal VB 10, Saab J 21, French aircraft with 25 or 37 mm guns of the 1930s, Capronis with 25 or 65 mm guns, a Fiat G.55 with a 75 mm gun, and Japanese naval bombers with 57 or 75 mm guns. For a 6-pounder in a Beaufighter nothing was found.

### 4.3 Turrets and flexible mounts

**Is doubling the reinforcement reasonable? No, not on top of a turret formula.** Your 5,176 kg can be rebuilt almost to the kilogram:

| Part of your dome turret | kg |
|---|---|
| Two 60 mm guns | 1,152 |
| Structure, `70 x D^2 + 1.5 x guns + 70` with D = 2 m | 2,078 |
| Reinforcement, 481 x 2 guns x 2 | 1,924 |
| **Sum** | **5,154** (you have 5,176) |

The `1.5 x guns` term was fitted to complete real turrets, and those weights already hold ring, cradle, drive and ammunition boxes. So the cradle is counted there, again in the reinforcement, and then doubled.

**What the evidence says about the structure around a turret**

- No separate weight for ring frames, floor beams or doublers was found for any turret.
- **B-29:** leaving off four turrets with their sights and some armor and radar made it [1,215 E][242] kg lighter ([32,432 M][243] against [31,217 M][242]). The whole gun system weighed [1,134 P][6] kg. At most about 7% of the turrets' weight is left for structure, though the ring frames probably stayed in.
- **Lancaster:** every fuselage former in the aircraft together weighed [225 P*][244] kg, and the aircraft had three turrets. That is an upper limit.
- **Boulton Paul P.92:** its 4 m turret ring sat where the airframe flexes, and the first ring support failed its test. Big rings need stiffness, so the extra is not zero.

**My suggestion: 10% of the turret with its guns (range 5 to 20%, estimated).** For your dome: 0.10 x (1,152 + 2,078) = 323 kg, so **about 3,550 kg empty** instead of 5,176. Your figure is 46% too heavy.

**Simple turning mounts are different.** Without a dome their own weight is close to the weight of the guns:

| Mount | Mount kg | Guns kg | Ratio |
|---|---|---|---|
| M-5 powered waist mount, two .50 | [40.8 P][6] | 55 | 0.74 |
| Vickers 1.59 in on its pintle, 1917 | [19.7 E][39] | [21.3 P][39] | 0.92 |
| M-6 powered tail mount, two .50 | [56.7 P][6] | 55 | 1.03 |
| 30 mm chin mount study for the AH-1G, 1979 (scan doubtful) | [167 E][245] | [163 M][245] | 1.03 |
| M-1 powered tail mount, two .50 | [65.8 P][6] | 55 | 1.20 |
| AC-130E, 105 mm side mount with racks and blast deflector, 1972 | [818 E][27] | [665 P][26] | 1.23 |

(Two .50 guns are taken as 55 kg, as in the turret fit.) The average is 1.0, against 0.4 for a fixed gun. So a factor of **2.5 is fair for a gun on a pivot that has no weight of its own in the game**, and the factor is about zero where the turret is already weighed.

**The largest gun that worked while turning**

- **In a turret by 1955: 40 mm.** One Vickers S gun in the dorsal turret of a Wellington was [flown and fired in autumn 1940 P][246]. About half the shells fell within 1.2 m of the aiming point. It was not adopted. The trouble named is the size of the turret: the aircraft needed [twin fins for stability P][236]. No recoil damage is reported.
- **In service in a turret: 20 mm and 23 mm** (B-36, Il-28). B-36 gunnery [shook wiring loose P][247] and broke radio valves.
- **On a flexible mount: 37 mm** in the nacelles of the Bell YFM-1, and 37 and 47 mm on pushers and flying boats of the First World War.
- **Later: 105 mm** in the AC-130 from 1972, trained through only 20 degrees sideways and 40 down.
- **What set the limit:** drag and buffet of a large dome, aiming, and the kick far from the center of gravity, before the strength of the ring.

## 5. Part 4: a rule for the game

### 5.1 What predicts the extra weight best

Eleven fixed installations that worked, or whose structure worked. The extra weight is everything beyond the bare gun without ammunition or armor.

| Installation | Bare gun kg | Extra kg, used | What the figure holds | Shell kg, m/s | Charge kg | Momentum N s | Free recoil energy J | Mean force in a burst kN | Peak force kN | Sources |
|---|---|---|---|---|---|---|---|---|---|---|
| Vampire T.11, Hispano Mk 5 | 38.8 | 13.8 E | feed, firing unit, accessories; gun beam NOT in it **(lower limit)** | 0.13, 840 | 0.035 E | 160 | 329 | 2.0 | 13.4 | [1][1] [2][41] |
| I-16 type 17, ShVAK | 40 | 19.1 E | mount, feed chutes, boxes, stronger center section **(upper limit)** | 0.096, 760 | 0.021 E | 104 | 134 | 1.4 | not found | [1][111] [2][68] [3][41] |
| Bf 109 G gondola, MG 151/20 | 42 | 36.5 E (28 to 36.5) | fairing, mount, feed | 0.105, 725 | 0.021 E | 107 | 135 | 1.3 | not found | [1*][2] [2][105] [3][41] |
| Hunter F.6, ADEN | 87 | 6.8 E (6.8 to 13.7) | removable fittings only; pack and mounting beams NOT in it **(lower limit)** | 0.22, 790 | 0.053 E | 249 | 358 | 5.4 | 31.4 | [1][98] [2][42] [3][248] |
| Hs 129 B-2, MK 103 pod | 141 | 18.5 E (18.5 to 29.5) | mount and fairing | 0.33, 860 | 0.106 P | 305 after brake | 330 | 2.0 | 19.6 | [1*][3] [2][41] [3][45] |
| Yak-9T, NS-37 | 160 | 56.5 E (43.6 to 69.6) | mounts, boxes, chargers of the 37 mm AND the 12.7 mm gun, plus 0 to 5 kg of airframe **(upper limit)** | 0.75, 890 | 0.210 P | 968 | 2,931 | 4.0 | 53.9 | [1][4] [2][52] |
| Ju 87 G pod, BK 3,7 | 295 | 125 E | pod shell, mount, magazine | 0.66, 810 | 0.167 E | 541 after brake | 497 | 1.4 | not found | [1*][102] [2][41] |
| Me 410 A-1/U4, BK 5 | 350 | 190 E (190 to 247) | drum feed, cradle, recoil gear; up to 57 kg more for fairing, sight and airframe | 1.35, 920 | 0.900 P | 1,772 after brake | 4,487 | 1.3 | not found | [1*][101] [2][45] |
| Mosquito FB XVIII, Molins | 487 | 190 E (167 to 213) | autoloader 148, supporting bar and the rest 42 (19 to 65); skins, ribs, tie-rods NOT in it | 3.17, 790 | 1.236 E | 4,276 | 18,774 | 4.3 | 35.6 | [1*][5] [2*][9] [3][29] |
| B-25G, 75 mm M4 on mount M6 | 405 | 183 E | cradle, recoil, firing and ejector gear, loading tray; hand loaded; fuselage strengthening NOT in it **(lower limit)** | 6.67, 600 | 0.923 P | 5,325 | 35,002 | 0.9 | not found | [1][6] [2][11] |
| Ki-109, Type 88 75 mm | 490 | 250 E | cradle with recoil gear; hand loaded; fuselage fittings NOT in it **(lower limit)** | 6.54, 720 | 1.390 P | 6,701 | 45,815 | 2.2 | 47.1 | [1][7] |
| **Checks, not used in the fit** | | | | | | | | | | |
| Hs 129 B-3, BK 7,5 | 1000 | 200 E | recoil gear and autoloader if the 1,000 kg is a bare gun (check: airframe damaged) | 6.5, 730 | 2.450 P | 5,779 after brake | 16,699 | 2.9 | not found | [1][10] [2][29] [3][45] |
| Saab T 18B, Bofors m/47 | 354 | 196 E | drum and mount; bare gun is itself a formula estimate (check: bare gun estimated) | 2.5, 744 | 0.865 E | 2,170 after brake | 6,648 | 6.5 | 58.8 | [1][76] [2*][77] |
| AC-130E, M102 105 mm (1972) | 665 | 818 E | cradle, trainable mount, pallet plate, racks, blast deflector, cage (check: later, trainable) | 14.97, 488 | 1.247 P | 9,092 | 62,158 | 1.2 | 48.5 | [1][27] [2][26] [3][249] |
| XA-38, 75 mm T15E1 | 186 | 330 E | feed and mount; bare gun is inferred (check: bare gun inferred, reliability unknown) | 6.8, 618 | 0.923 P | 5,525 | 82,060 | 3.7 | not found | [1][16] |
| Bf 110 G-2/R1, BK 3,7 | 295 | 124 E | belly pack, mount, clips (check: no test result found) | 0.66, 810 | 0.167 E | 541 after brake | 497 | 1.4 | not found | [1*][104] [2][41] |
| Me 410 B-2/U1, MK 103 | 141 | 43.5 E | mount, feed, sight share (check: no test result found) | 0.33, 860 | 0.106 P | 305 after brake | 330 | 2.0 | 19.6 | [1*][101] [2][41] |
| Fw 190 A-5, MG FF/M in the wing | 28 | 19 E | mount and drum (check: no test result found) | 0.104, 640 | 0.016 E | 90 | 145 | 0.8 | not found | [1*][107] [2][41] |

How it was calculated (all results are estimates):

- Momentum = shell x velocity + charge x 1,433 m/s ([handbook formula P][12]). For the MK 103 this gives 436 N s without a brake against a published [412 P][45].
- A muzzle brake is taken as 30% off momentum (section 5.4).
- Free recoil energy = momentum^2 / (2 x bare gun). Mean force in a burst = momentum x rounds per second.
- Missing charges (E) are filled in from muzzle energy, 1.3 MJ per kg up to 45 mm and 0.8 above. That can be 40% off, which moves momentum by about 10 to 20%.
- Peak forces are published figures with different mounts, so they compare poorly.

**Results**

| Predictor | Installations | Straight-line rule | Typical error | Error when each one is left out in turn | Best curve | Typical error of the curve |
|---|---|---|---|---|---|---|
| **gun weight** | 11 | 0.354 x gun kg | x1.9 | x2.0 | 0.264 x X^1.06 | x1.9 |
| recoil momentum | 11 | 0.079 x N s | x2.2 | x2.4 | 0.612 x X^0.69 | x1.9 |
| free recoil energy | 11 | 0.0352 x J | x3.8 | x4.4 | 1.8 x X^0.47 | x2.0 |
| average force in a burst | 11 | 27 x kN | x4.4 | x5.0 | 86.5 x X^-0.64 | x3.2 |
| peak force at the mount | 6 | 1.36 x kN | x3.0 | x3.8 | 0.124 x X^1.70 | x2.9 |

"x1.9" means that a typical prediction is off by a factor of 1.9 either way.

- **Gun weight is the best simple predictor**, and its curve is a straight line (exponent 1.06). So the share does not grow with caliber.
- **Recoil momentum is as good with a curve** (exponent 0.69). It is even better on the six installations with a published peak force (x1.4 against x2.0 for gun weight), but those are only six.
- **Recoil energy, your present choice, is among the worst** as a straight line (x3.8). Its best curve has an exponent of 0.47: real weight grew with about the square root of the energy.
- **Mean and peak force predict badly.** Force is something the designer chose with the recoil stroke, not a property of the gun.
- **No predictor is precise.** Only five of the eleven are rated "worked well"; on those alone gun weight gives 0.34 with an error of x2.2.

**Error of each installation for the extra weight**, straight-line rules

| Installation | Real extra kg | Gun weight | Momentum | Energy | Mean force | Your present rule, kg |
|---|---|---|---|---|---|---|
| Vampire T.11, Hispano Mk 5 | 13.8 | -0% | -9% | -16% | +291% | 0 |
| I-16 type 17, ShVAK | 19.1 | -26% | -57% | -75% | +95% | 0 |
| Bf 109 G gondola, MG 151/20 | 36.5 | -59% | -77% | -87% | -5% | 0 |
| Hunter F.6, ADEN | 6.8 | +353% | +190% | +85% | +2050% | 1 |
| Hs 129 B-2, MK 103 pod | 18.5 | +170% | +30% | -37% | +190% | 0 |
| Yak-9T, NS-37 | 56.5 | +0% | +35% | +82% | +93% | 75 |
| Ju 87 G pod, BK 3,7 | 125 | -16% | -66% | -86% | -69% | 4 |
| Me 410 A-1/U4, BK 5 | 190 | -35% | -26% | -17% | -81% | 50 |
| Mosquito FB XVIII, Molins | 190 | -9% | +78% | +248% | -39% | 377 |
| B-25G, 75 mm M4 on mount M6 | 183 | -22% | +130% | +573% | -87% | 1177 |
| Ki-109, Type 88 75 mm | 250 | -31% | +112% | +545% | -76% | 1349 |

Peak force, the six installations that have one:

| Installation | Peak force | Gun weight, same six | Momentum, same six |
|---|---|---|---|
| Vampire T.11, Hispano Mk 5 | +32% | -29% | -43% |
| Hunter F.6, ADEN | +527% | +222% | +80% |
| Hs 129 B-2, MK 103 pod | +44% | +92% | -19% |
| Yak-9T, NS-37 | +29% | -29% | -16% |
| Mosquito FB XVIII, Molins | -75% | -35% | +10% |
| Ki-109, Type 88 75 mm | -74% | -51% | +31% |

### 5.2 The formulas

```
FIXED GUN
extra_kg = 0.40 x gun_kg                      feed or drum, mount, recoil gear, beams, fairing, frames
           0.25 x gun_kg                      if the mod already weighs feed and drum separately (weaker)
           0.05 to 0.10 x gun_kg              if gun_kg already includes cradle and recoil gear

GUN IN A POWERED TURRET
extra_kg = 0.10 x (guns_kg + structure_kg)    structure_kg = 70 x D^2 + 1.5 x guns_kg + 70 (gunner inside)

SIMPLE TURNING MOUNT, no dome
extra_kg = 1.0 x gun_kg                       replaces the 0.40, does not add to it
```

**Where 0.40 comes from.** All eleven give 0.35. Leaving out the four lower limits gives 0.40. Hardware at 0.35 plus an allowance of 0.05 for the airframe is 0.40.

**Where the 0.05 for the airframe comes from.** It is the thinnest part. A Hunter's later blast, link and nose fixes add up to about [6.9 E][97] kg a gun, 8% of the gun. A 1972 Boeing study for 105 mm howitzers on a CH-47 has [46 E][28] kg of fuselage changes per gun, 3%, half of it blast plates. The Yak-9T leaves 0 to 5 kg. The engineer of the Ki-46 said that only the gun's mount was reinforced.

**Other people's rules of the period.** A 1951 US study assumed an installation weight of [0.5 x the launcher P][250] for a low-recoil weapon. No handbook rule was found in the books that could be opened.

**Do not add this to another mount rule.** If the mod already adds 0.1 to 0.35 of the gun's weight for a fixed mount and feed, 0.40 replaces it.

**Range of trust:** fixed guns of 20 to 75 mm, 39 to 490 kg bare. Turrets: no fitted range at all, a judgement. Above 75 mm: extrapolated.

### 5.3 The new rule against the old one, on total weight

Total is the gun with everything but ammunition and armor.

| Installation | Real total kg | New rule, 1.4 x gun | Error | Your rule | Error |
|---|---|---|---|---|---|
| Vampire T.11, Hispano Mk 5 | 53 E | 54 | +3% | 39 | -26% |
| I-16 type 17, ShVAK | 59 E | 56 | -5% | 40 | -32% |
| Bf 109 G gondola, MG 151/20 | 78 E | 59 | -25% | 42 | -46% |
| Hunter F.6, ADEN | 94 E | 122 | +30% | 88 | -6% |
| Hs 129 B-2, MK 103 pod | 160 E | 197 | +24% | 141 | -12% |
| Yak-9T, NS-37 | 216 E | 224 | +3% | 235 | +8% |
| Ju 87 G pod, BK 3,7 | 420 E | 413 | -2% | 299 | -29% |
| Me 410 A-1/U4, BK 5 | 540 E | 490 | -9% | 400 | -26% |
| Mosquito FB XVIII, Molins | 677 E | 682 | +1% | 864 | +28% |
| B-25G, 75 mm M4 on mount M6 | 588 E | 567 | -4% | 1,582 | +169% |
| Ki-109, Type 88 75 mm | 740 E | 686 | -7% | 1,839 | +148% |
| **Checks, not used in the fit** | | | | | |
| Hs 129 B-3, BK 7,5 | 1,200 E | 1,400 | +17% | 1,295 | +8% |
| Saab T 18B, Bofors m/47 | 550 E | 496 | -10% | 477 | -13% |
| AC-130E, M102 105 mm (1972) | 1,483 E | 931 | -37% | 3,064 | +107% |
| XA-38, 75 mm T15E1 | 516 E | 260 | -50% | 3,025 | +486% |
| Bf 110 G-2/R1, BK 3,7 | 419 E | 413 | -1% | 299 | -29% |
| Me 410 B-2/U1, MK 103 | 184 E | 197 | +7% | 141 | -24% |
| Fw 190 A-5, MG FF/M in the wing | 47 E | 39 | -17% | 28 | -40% |

Your rule stays within 30% from 37 to 57 mm but fails badly on real 75 mm guns, which were light for their power. The checks are weaker data: the XA-38's bare gun is inferred, and the AC-130's gun turns, so the 1.0 rule applies to it (1,330 kg against 1,482, -10%).

### 5.4 What a muzzle brake and a longer stroke really saved

| | Saved | Source |
|---|---|---|
| One-baffle brake, about 78 mm gun | 55% of recoil **energy**, 30% of **momentum**; force 125.7 to 56.8 kN at the same stroke | [US handbook example P][251] |
| Two baffles | 72% of energy, 45% of momentum | [same P][251] |
| Four baffles | 82% of energy, 54% of momentum | [same P][251] |
| .50 test gun, 1944 | 55 to 75% of energy | [measured M][252] |
| NS-37M | about 40% of energy | [published P][52] |
| NS-45 on the Yak-9K | up to 85% of energy claimed, and still not enough for series use | [published P][56] |
| 30 mm on the AH-1G, 1979 | about 20% of recoil load | [estimated by the maker E][245] |
| Letting the 23 mm VYa recoil in its mount | 53.9 kN on a rigid stand, 29 to 39 kN in the aircraft: 27 to 45% less | [published P*][65] |
| 20 mm M197, rigid against ideal | 111 kN peak on a rigid mount, 1.9 kN mean at 750 rounds a minute | [published P][253] |

- **Your 55% is right, but only for energy.** If the rule uses momentum or mean force, a simple brake is worth about 30%.
- **A brake is not free.** The handbook's brakes weigh 8, 11 and 15% of the recoiling parts. With the momentum curve, 30% less momentum saves about 22% of the extra weight, roughly 9% of the gun. **So the saving and the brake's own weight cancel.** Give a brake +8% gun weight and -22% extra weight if you want both effects.
- **What a brake costs besides:** blast thrown back at the skin. German trials needed [stronger fuselage skin near the brake P][45].
- **A longer stroke cuts force in proportion:** twice the stroke, half the force of a single shot. In a burst the mean force cannot fall below momentum x rounds per second.
- **No source gives the weight a longer stroke saved.** The two 75 mm guns with cradle weights had strokes of 0.53 and 1.32 m and shares of 0.45 and 0.51, so none shows. Better to let stroke lower the kick on the aircraft than its weight.

### 5.5 All nine sizes with the new rule

| Caliber | Bare gun kg | Extra, fixed: 0.40 (0.25 to 0.60) | Total fixed | Total on a simple turning mount, 2.0 x | Your extra | Status |
|---|---|---|---|---|---|---|
| 20 mm, Hispano Mk II | 50 | 20 (12 to 30) | 70 | 100 | 0 | within the data |
| 30 mm, MK 103 | 141 | 56 (35 to 85) | 197 | 282 | 0 | within the data |
| 37 mm, NS-37 | 160 | 64 (40 to 96) | 224 | 320 | 75 | within the data |
| 45 mm, NS-45 | 153 | 61 (38 to 92) | 214 | 306 | 63 | within the range, no installation at 45 mm |
| 57 mm, Molins | 487 | 195 (122 to 292) | 682 | 974 | 427 | within the data |
| 60 mm, yours | 576 | 230 (144 to 346) | 806 | 1,152 | 481 | extrapolated: no 60 mm aircraft gun |
| 75 mm, yours † | 943 | 377 (236 to 566) | 1,321 | 1,886 | 919 | extrapolated: heavier than the real 75s fitted (405 and 490 kg) |
| 102 mm, yours † | 1,589 | 636 (397 to 953) | 2,224 | 3,178 | 1,760 | extrapolated: one aircraft, no split of its 1,500 kg |
| 120 mm, yours † | 2,416 | 966 (604 to 1,450) | 3,382 | 4,832 | 2,902 | extrapolated: nothing real |

All results are estimated. † Bare weight worked back from your total, see section 1.

**A second check on your bare guns.** Your gun formula gives 757 kg for the Ki-109's 6.54 kg at 720 m/s. The real barrel and breech weighed [490 M][7] kg, or [740 M][7] with cradle and recoil gear. For the B-25G it gives 562 kg against 405, or [588 P][6] with the mount. **So for hand-loaded guns of 75 mm and more, the formula already lands at gun plus cradle.** A hand-loaded gun can then take 0.05 to 0.10 instead of 0.40.

## 6. What could not be confirmed

- **The weight of strengthened frames, spars, skin or turret rings: not found for any aircraft of the period.** Books and papers likely to hold it: R. Wallace Clarke's "British Aircraft Armament", the Society of Allied Weight Engineers' paper 67 "Turret Weight Problems" (1951) and 1104 on the A-10's gun (abstracts only), and Boscombe Down reports in the British National Archives.
- **German kit weights** come mostly from one unsourced flight-simulator data sheet. It agrees with the published 540 kg for the BK 5. Its Bf 109 gondola figures are near, but above, the one measured difference.
- **Hurricane IID, Beaufighter and Mustang:** no pod, beam or wing weight found.
- **P.108A:** accounts conflict. One says 280 rounds were fired with satisfactory results, another that the nose skin cracked and it was judged dangerous.
- **BK 7,5:** whether 1,000 kg is a bare gun is not stated.
- **Mosquito with the 32-pounder:** sources disagree on whether it ever fired in flight.
- **Molins:** whether the 487 kg includes its recoil buffer is not stated.
- **Numbers read from scans** can carry reading errors. The B-25G mount page was read by eye; the Vampire, Mosquito, Ki-109, Me 410, Ju 87, I-16 and AC-130 figures were opened twice.

**Corrections to the earlier report on bare guns:** the 75 mm M4 is [405 P][11] kg without cradle and fires at [600 P][11] m/s (it had 410 and 619). The Ho-301 is listed by one more source at 40 kg. The 302 kg given once as the bare Sh-37 is the whole wing installation of the Il-2.

**Pages that would not open or were unreadable**

| Page | What happened |
|---|---|
| https://apps.dtic.mil/sti/tr/pdf/AD0031528.pdf | Operational suitability test of the T-160 20 mm (GunVal F-86): site error. Would have rounds per stoppage |
| https://www.joebaugher.com/usaf_bombers/b25_15.html | site error (B-25H page) |
| https://ia601902.us.archive.org/9/items/PilotTrainingManualForTheMitchellBomber/PilotTrainingManualForTheMitchellBomber_text.pdf | site error |
| https://aircorpslibrary.com/basic-weight-and-loading-data-for-the-p-63a-1/ | only the shop page is public; the 16-page weight table is paid |
| https://webarchive.library.unt.edu/web/20121010045806/http:/usacac.army.mil/cac2/cgsc/carl/wwIItms/TM9_1311_1943.pdf | no text returned; read at ibiblio instead (found by a later search) |
| https://image-ppubs.uspto.gov/dirsearch-public/print/downloadPdf/12139273 | no text (patent, gun mount for ground attack aircraft) |
| http://www.quarryhs.co.uk/tankbusters.htm | site error; Anthony Williams' articles therefore only second hand |
| https://www.secretprojects.co.uk/threads/mosquito-with-a-32-pounder.33413/post-5661 | site error; the same thread opened through a link in the search results (goto/post?id=451953) |
| https://www.key.aero/es/node/41164 | robots disallowed |
| https://www.tapatalk.com/groups/kurfurst/spit-cannon-t444.html | site error |
| https://forum.axishistory.com/viewtopic.php?t=17075 | site error |
| https://collections.rafmuseum.org.uk/collection/object/object-53117/ | bot check page (Molins gun) |
| https://collections.rafmuseum.org.uk/collection/object/object-53646 | bot check page (C.O.W. gun) |
| https://hawkertempest.se/index.php/thetempest/armament-drop-tanks | redirects to another site; not followed |
| http://kurfurst.org/Performance_tests/109G1-6_datasheet/109G_perftable_EN.html | robots.txt could not be read |
| http://kurfurst.org/Performance_tests/109G6_U2/109G6U2_MW_en.html | robots.txt could not be read |
| https://forum.axishistory.com/viewtopic.php?t=28105 | client error |
| https://apps.dtic.mil/sti/trecms/pdf/ADA953129.pdf | opened, but the scan is noisy; gun weight and recoil lines for MK 101, MK 108 and BK 7,5 are not readable |
| https://www.cia.gov/readingroom/node/1541025 | 'Technical report on MiG-15 bis': shows only the reading room home page; print version says maintenance |
| https://cia.gov/readingroom/document/cia-rdp80t00246a062100070001-4 | shows only the home page |
| https://www.globalsecurity.org/military//world/russia/76mm-drp.htm | client error |
| https://ru.ruwiki.ru/wiki/%D0%AF%D0%BA-9 | server error; the I-16 and IP-1 pages there failed too |
| https://www.airwar.ru/enc/bomber/tu4.html | opened, but text encoding destroyed; same for tu1, yak9td, yak9p |
| https://archive.org/download/krylya-rodiny-1957-2010/1993%2C%20N05/kr1993_05.pdf | redirected to another host, not followed; the 2002 No 6 issue opened but held only LaGG-3 Sh-37 text |
| http://www.airwar.ru/weapon/guns/ns45.html | guessed addresses for gun pages (ns45, sh37, n37), no such page |
| https://forum.pages14-18.com/viewtopic.php?t=71776 | site error; French thread on 37, 47 and 75 mm guns on aircraft and seaplanes, likely valuable |
| https://irsem.fr/data/files/irsem/documents/document/file/1613/08. COMAERO_Tugaye_Armements.pdf | site error; French history of aircraft armament after 1945 |
| https://irsem.fr/storage/file_manager_files/2025/03/082-bailly-moyen-calibrebat.pdf | opened, but the reader stops before the chapter on the DEFA 30 mm |
| https://sv.wikipedia.org/wiki/57_mm_automatkanon_m/45 | not found |
| https://linen.miraheze.org/wiki/Voisin_8 | site error |
| https://www.secretprojects.co.uk/goto/post?id=369888 | site error; WWI aircraft weapons |
| https://ja.wikipedia.org/wiki/キ93 | not found |
| https://bibliotheques-numeriques.defense.gouv.fr/document/460865f9-877a-4aa7-aeff-cbe9c72af7ea | only the catalog card opens: Voisin VIII L.B.P. (canon) handbook, 51 pages |
| https://www.bulletpicker.com/pdf/TM-9-1901-1950.pdf | client error |
| https://archive.org/download/ldv400010munitionsvorschriftfuerfliegerbordwaffenteil101944/L-Dv-4000-10%20Munitionsvorschrift%20fuer%20Fliegerbordwaffen%20Teil%2010%201944_text.pdf | client error; German ammunition handbook with powder charges |
| https://apps.dtic.mil/sti/trecms/pdf/AD0310049.pdf | client error |
| https://forum.dcs.world/applications/core/interface/file/attachment.php?id=83382 | client error |
| https://www.secretprojects.co.uk/threads/p-61-without-turret.26304/latest | client error |
| https://www.secretprojects.co.uk/goto/post?id=494005 | client error |
| https://www.ibiblio.org/hyperwar/USA/ref/TM/pdfs/TM9-1904.pdf | client error; US ammunition guide with charge weights |
| https://man.fas.org/dod-101/sys/land/docs/p700_3_3.pdf | no text layer |
| https://www.lonesentry.com/ordnance/?p=2447 | WordPress error; PaK 40 page |
| https://apps.dtic.mil/sti/pdfs/ADA002007.pdf | AMCP 706-201: only the contents pages come through; wanted pp. 4-39 to 4-42 and 6-52 to 6-54 |
| https://apps.dtic.mil/sti/pdfs/ADA033216.pdf | AMCP 706-202: only the contents pages come through; wanted pp. 14-2 to 14-5 |
| https://apps.dtic.mil/sti/tr/pdf/ADC054926.pdf | opened, but the standard-gun installation formula on pp. 20-21 is illegible in the text layer |
| https://www.rand.org/pubs/research_memoranda/RM590.html | page only, no text of the 1951 fighter weight formulas |
| https://sawe.org/?p=2242 | abstract only |

Two of these showed a bot check (RAF Museum) and were left alone. No page was reached through a copy or mirror after it refused.

## 7. Files beside this document

- `data/fit_set.json`, `data/fit.py`, `data/fit_results.json`: the inputs, the test of every predictor and all errors, also for the guns of 30 mm and up and for the strict "worked well" set.
- `data/build_document.py`: builds this document.
- `research/*.json`: every figure with source, wording and notes, by country.

## Sources

[1]: https://scottbouch.com/rtfm/volume/ap/4099/j/v1/al86/ap4099j-v1-al86-s2-c3.pdf
[2]: https://aergistal.github.io/il2/planes/bf109g6.html
[3]: https://aergistal.github.io/il2/planes/hs129b2.html
[4]: http://www.airwar.ru/enc/fww2/yak9t.html
[5]: https://www.pprune.org/military-aviation/586169-tsetse-mosquito-fb-mk-xvi.html
[6]: https://bulletpicker.com/pdf/Index-of-Aeronautical-Equipment-Volume-5-Armament.pdf
[7]: https://ja.wikipedia.org/wiki/%E3%82%AD109_%28%E8%88%AA%E7%A9%BA%E6%A9%9F%29
[8]: https://en.wikipedia.org/wiki/Piaggio_P.108
[9]: https://ww2aircraft.net/forum/threads/awesome-mosquito-with-57mm-autocannon.9457/
[10]: https://migflug.com/aircraft/henschel-hs-129/
[11]: https://www.ibiblio.org/hyperwar/USA/ref/TM/pdfs/TM9-1311.pdf
[12]: https://apps.dtic.mil/sti/pdfs/AD0830281.pdf
[13]: https://aerospaceweb.org/question/weapons/q0174.shtml
[14]: https://www.joebaugher.com/usaf_bombers/b25_13.html
[15]: https://old-wiki.warthunder.com/M6_%2875_mm%29
[16]: https://oldmachinepress.com/2013/05/12/beech-aircraft-company-xa-38-grizzly/
[17]: https://www.bulletpicker.com/pdf/TM-9-240-1945.pdf
[18]: https://ibiblio.org/hyperwar/USN/ref/MG/I/MG-5.html
[19]: https://www.navweaps.com/Weapons/WNUS_37mm-56_m4.php
[20]: https://www.ibiblio.org/hyperwar/USA/ref/TM/pdfs/TM9-227.pdf
[21]: https://forum.warthunder.com/t/bell-p-63d-kingcobra-delivering-a-bigger-punch/146604
[22]: https://apps.dtic.mil/sti/pdfs/AD0702567.pdf
[23]: https://apps.dtic.mil/sti/pdfs/AD0702566.pdf
[24]: https://www.oocities.org/CapeCanaveral/Hangar/8217/fgun/fgun-po.html
[25]: https://en.wikipedia.org/wiki/M39_cannon
[26]: https://ndia.dtic.mil/wp-content/uploads/2005/garm/wednesday/canaday.pdf
[27]: https://apps.dtic.mil/sti/pdfs/ADA487279.pdf
[28]: https://apps.dtic.mil/sti/pdfs/AD0750150.pdf
[29]: https://www.oocities.org/CapeCanaveral/Hangar/8217/fgun/fgun-bi.html
[30]: https://navweaps.com/Weapons/WNBR_6pounder_m2a.php
[31]: https://en.wikipedia.org/wiki/De_Havilland_Mosquito
[32]: https://forum.il2sturmovik.com/topic/73725-the-big-gun-mosquito/
[33]: https://www.secretprojects.co.uk/goto/post?id=451953
[34]: https://en.wikipedia.org/wiki/Ordnance_QF_32-pounder
[35]: https://en.wikipedia.org/wiki/Vickers_40_mm_Class_S_gun
[36]: https://old-wiki.warthunder.com/Vickers_P_%2847_mm%29
[37]: https://en.wikipedia.org/wiki/COW_37_mm_gun
[38]: https://ibiblio.org/hyperwar/USN/ref/MG/I/MG-B.html
[39]: https://en.wikipedia.org/wiki/1.59-inch_breech-loading_Vickers_Q.F._gun,_Mk_II
[40]: https://www.pprune.org/10546439-post74.html
[41]: https://www.geocities.ws/gustin_e/fgun/fgun-pe.html
[42]: https://www.militarysystems-tech.com/sites/militarysystems/files/supplier_docs/ADEN%2030.pdf
[43]: https://en.wikipedia.org/wiki/Davis_gun
[44]: https://www.airandspace.si.edu/collection-objects/recoilless-gun-davis-25-aero-6-pdr-mk-xii-felixstowe-f5l/nasm_A19240007013
[45]: https://apps.dtic.mil/sti/trecms/pdf/ADA953129.pdf
[46]: https://www.armedconflicts.com/-t179754
[47]: https://aviadejavu.ru/Site/Crafts/Craft20204.htm
[48]: https://en.wikipedia.org/wiki/BK_3,7
[49]: https://en.wikipedia.org/wiki/Rheinmetall_BK-5
[50]: https://www.armedconflicts.com/MK-108-t10848
[51]: https://en.wikipedia.org/wiki/MK_214A_cannon
[52]: http://www.airwar.ru/weapon/guns/ns37.html
[53]: https://airpages.ru/ru/ns37.shtml
[54]: https://www.airwar.ru/enc/aww2/il2-ns37.html
[55]: https://apps.dtic.mil/sti/tr/pdf/AD0004232.pdf
[56]: http://www.airwar.ru/enc/fww2/yak9k.html
[57]: https://www.airwar.ru/enc/aww2/il2-ns45.html
[58]: https://discuss.ww2incolor.com/t/soviet-aircraft-weapons/2729?page=4
[59]: https://en.wikipedia.org/wiki/Nudelman-Suranov_NS-45
[60]: https://en.wikipedia.org/wiki/Shpitalny_Sh-37
[61]: https://ww2aircraft.net/forum/threads/ussr-aircraft-weapons.13780/page-2
[62]: https://discuss.ww2incolor.com/t/ilyushin-il-2-sturmovik-the-russian-attacker/2930
[63]: https://airpages.ru/ru/sh37.shtml
[64]: https://massimotessitori.altervista.org/sovietwarplanes/pages/lagg3/lagg3-37/lagg3-37.htm
[65]: http://www.airwar.ru/enc/aww2/il2.html
[66]: https://airpages.ru/eng/ru/vya23.shtml
[67]: https://en.wikipedia.org/wiki/Volkov-Yartsev_VYa-23
[68]: https://airpages.ru/eng/ru/shvak20.shtml
[69]: https://en.wikipedia.org/wiki/ShVAK_cannon
[70]: https://ww2aircraft.net/forum/threads/ussr-aircraft-weapons.13780/page-5
[71]: https://en.wikipedia.org/wiki/N-57/OKB-16-57
[72]: https://en.wikipedia.org/wiki/Nudelman-Rikhter_NR-23
[73]: https://www.airwar.ru/enc/fww1/iz.html
[74]: https://houzankaitachibana.hatenablog.com/entry/53573409
[75]: https://aeronewsline.forumactif.com/t1342p25-piaggio-p-108-bombardiere
[76]: https://en.wikipedia.org/wiki/Bofors_57_mm_m/47_aircraft_gun
[77]: https://forum.warthunder.com/t/saab-b-18-with-57mm/293763
[78]: https://ja.wikipedia.org/wiki/%E3%83%9B401
[79]: https://forum.warthunder.com/t/the-ki-102-otsu/32160?page=6
[80]: https://ja.wikipedia.org/wiki/%E3%83%9B203
[81]: https://ja.wikipedia.org/wiki/%E4%BA%8C%E5%BC%8F%E8%A4%87%E5%BA%A7%E6%88%A6%E9%97%98%E6%A9%9F
[82]: https://ja.wikipedia.org/wiki/%E3%83%9B301
[83]: https://en.wikipedia.org/wiki/Ho-301_cannon
[84]: https://forum.warthunder.com/t/rikugun-ki-93-ia-flying-anti-tank-gun/50370
[85]: https://pedia.3rd-in.co.jp/wiki/%E4%BA%94%E5%BC%8F%E4%B8%89%E5%8D%81%E7%B2%8D%E5%9B%BA%E5%AE%9A%E6%A9%9F%E9%8A%83
[86]: https://en.wikipedia.org/wiki/DEFA_552
[87]: https://www.oocities.org/CapeCanaveral/Launchpad/1467/arms.htm
[88]: https://theaerodrome.com/forum/archive/index.php/t-67367.html
[89]: https://combatace.com/forums/topic/40419-spad-was-not-the-only-one/
[90]: https://www.hydroretro.net/etudegh/tellier.pdf
[91]: https://en.wikipedia.org/wiki/Becker_Type_M2_20_mm_cannon
[92]: https://ww2aircraft.net/forum/threads/ebay-bell-p-39-airacobra.42296/page-12?amp=1
[93]: https://ww2aircraft.net/forum/threads/xp-39-ii-the-groundhog-day-thread.54531/page-21?amp=1
[94]: https://aergistal.github.io/il2/planes/mosquitofbmkvis2.html
[95]: https://aergistal.github.io/il2/planes/hurricanemkii.html
[96]: https://en.wikipedia.org/wiki/Hawker_Hurricane_variants
[97]: https://scottbouch.com/rtfm/volume/ap/4347/d/v1/al59/ap4347d-v1-al59-s2-c3.pdf
[98]: https://scottbouch.com/rtfm/volume/ap/4347/f/v1/draft/ap4347f-v1-draft-s2-c3.pdf
[99]: https://ww2aircraft.net/forum/threads/luftwaffe-cannons-and-machineguns-topic.6368/page-7
[100]: https://en.wikipedia.org/wiki/Henschel_Hs_129
[101]: https://aergistal.github.io/il2/planes/me410a1.html
[102]: https://aergistal.github.io/il2/planes/ju87d5.html
[103]: https://www.thearmorylife.com/tank-busting-stuka-the-ju-87g-kanonenvogel/
[104]: https://aergistal.github.io/il2/planes/bf110g2.html
[105]: https://www.wwiiaircraftperformance.org/me109/me109g-16476german.html
[106]: https://aergistal.github.io/il2/planes/fw190a8.html
[107]: https://aergistal.github.io/il2/planes/fw190a5.html
[108]: https://www.airwar.ru/enc/fww2/yak9m.html
[109]: http://www.airwar.ru/enc/fww2/yak7-37.html
[110]: https://www.airwar.ru/enc/aww2/il2-shfk37.html
[111]: https://airpages.ru/eng/ru/i16_17.shtml
[112]: http://www.airwar.ru/enc/aww2/su8.html
[113]: https://www.airwar.ru/enc/bomber/il28.html
[114]: https://www.airwar.ru/enc/attack/il20.html
[115]: https://note.com/onemore1152/n/n3295c211eb9b
[116]: https://ja.wikipedia.org/wiki/%E4%B8%89%E5%BC%8F%E6%88%A6%E9%97%98%E6%A9%9F
[117]: https://forum.warthunder.com/t/savoia-marchetti-s-m-89-the-the-most-heavly-armed/49873
[118]: https://en.wikipedia.org/wiki/SPAD_S.XII
[119]: https://forum.warthunder.com/t/north-american-b-25g-mitchell-the-fearsome-flying-artillery-in-the-pacific/276386/1
[120]: https://skytamer.com/North_American_Mitchell_II.html
[121]: https://forum.warthunder.com/t/north-american-b-25h-mitchell-the-ultimate-flying-artillery/276387
[122]: https://www.skytamer.com/North_American_PBJ-1H.html
[123]: https://en.wikipedia.org/wiki/B-25
[124]: https://www.thisdayinaviation.com/10-july-1942/
[125]: https://en.wikipedia.org/wiki/Lockheed_XP-58_Chain_Lightning
[126]: https://ww2aircraft.net/forum/threads/should-the-p39-have-been-able-to-handle-the-zero-was-it-training-or-performance.36984/page-6
[127]: https://pacificeagles.net/bell-p-39-airacobra/
[128]: https://ww2aircraft.net/forum/threads/should-the-p39-have-been-able-to-handle-the-zero-was-it-training-or-performance.36984/page-29
[129]: https://ww2aircraft.net/forum/threads/should-the-p39-have-been-able-to-handle-the-zero-was-it-training-or-performance.36984/page-40?amp=1
[130]: https://en.wikipedia.org/wiki/Bell_YFM-1_Airacuda
[131]: https://forum.warthunder.com/t/bell-yfm-1-airacuda-americas-bomber-destroyer/239371
[132]: https://airpages.ru/eng/uk/hurr2.shtml
[133]: https://en.wikipedia.org/wiki/Westland_C.O.W._Gun_Fighter
[134]: https://ww2aircraft.net/forum/threads/vickers-type-161-cow-gun-fighter.54116
[135]: https://www.yeovilhistory.info/westland-westbury.htm
[136]: https://en.wikipedia.org/wiki/Royal_Aircraft_Factory_F.E.3
[137]: https://dingeraviation.net/bpp100/bpp92.html
[138]: https://en.wikipedia.org/wiki/Comparison_of_Supermarine_Spitfire_variants
[139]: https://axis-and-allies-paintworks.com/e107_plugins/forum/forum_viewtopic.php?id=18770
[140]: https://www.historyofwar.org/articles/weapons_henschel_hs_129.html
[141]: https://airpages.ru/eng/lw/ju88p.shtml
[142]: https://aergistal.github.io/il2/planes/ju87d3.html
[143]: https://aergistal.github.io/il2/planes/me262a.html
[144]: http://www.airwar.ru/enc/fww2/yak9.html
[145]: https://www.airwar.ru/enc/fww2/yak9d.html
[146]: http://www.airwar.ru/enc/fww2/yak9tk.html
[147]: http://www.airwar.ru/enc/fww2/yak9ut.html
[148]: https://airpages.ru/eng/ru/yak9t.shtml
[149]: https://www.airwar.ru/enc/fww2/yak7b.html
[150]: https://www.airwar.ru/enc/fww2/lagg3-34.html
[151]: https://www.airwar.ru/enc/fww2/lagg3-23.html
[152]: https://www.airwar.ru/enc/fww2/lagg3-4.html
[153]: https://www.airwar.ru/enc/aww2/il2m.html
[154]: https://www.airwar.ru/enc/aww2/il2m2.html
[155]: https://www.airwar.ru/enc/aww2/tu2sh.html
[156]: https://www.airwar.ru/enc/fighter/mig15bis.html
[157]: http://www.airwar.ru/enc/fighter/mig15.html
[158]: https://en.wikipedia.org/wiki/Grigorovich_I-Z
[159]: https://www.airwar.ru/enc/fww1/i5.html
[160]: https://www.airwar.ru/enc/fww1/ip1.html
[161]: https://www.airwar.ru/enc/fww1/i12.html
[162]: https://www.airwar.ru/enc/fww1/dip.html
[163]: https://forum.warthunder.com/t/tupolev-dip-ant-29/111193
[164]: https://www.airwar.ru/enc/fww2/gu1.html
[165]: https://airpages.ru/eng/jp/ki109.shtml
[166]: https://forum.warthunder.com/t/mitsubishi-ki-109-prototype-no-1/169667
[167]: https://airpages.ru/eng/jp/ki67.shtml
[168]: https://www.armedconflicts.com/Piaggio-P-108A-Artigliere-t106786
[169]: https://airpages.ru/eng/ot/p108.shtml
[170]: https://en.wikipedia.org/wiki/Saab_18
[171]: https://avrosys.nu/aircraft/Torped/195t18/195T18.htm
[172]: https://avrosys.nu/aircraft/Bomb/158-b18/158B18.htm
[173]: https://japanese-warship.com/army/aircraft-land/102-ko/
[174]: https://en.wikipedia.org/wiki/Ki-45
[175]: https://en.wikipedia.org/wiki/Rikugun_Ki-93
[176]: https://en.wikipedia.org/wiki/Savoia-Marchetti_SM.89
[177]: https://en.wikipedia.org/wiki/Savoia-Marchetti_SM.84
[178]: https://flyingmachines.ru/Site2/Crafts/Craft25467.htm
[179]: https://flyingmachines.ru/Site2/Crafts/Craft25557.htm
[180]: https://flyingmachines.ru/Site2/Crafts/Craft28289.htm
[181]: https://en.wikipedia.org/wiki/Voisin_IV
[182]: https://www.hydroretro.net/etudegh/moteur-canonv8_hispano-suiza.pdf
[183]: https://all-aero.com/2024/01/08/breguet-br-5-br2-5-ca2-bre-12-grahame-white-type-xix-g-w-19-breguet-michelin-5
[184]: https://apps.dtic.mil/sti/tr/pdf/AD0019725.pdf
[185]: https://wingleader.co.uk/wp-content/uploads/2026/08/MosquitoFBVIPART2sample-pages.pdf
[186]: https://www.peoplesmosquito.org.uk/2014/09/24/the-wartime-diary-of-a-de-havilland-engineer-part-7/
[187]: https://britainatwar.keypublishing.com/2019/06/27/feature-extract-mosquito-with-added-bite/
[188]: https://scottbouch.com/rtfm/volume/ap/4099/j/v1/al86/ap4099j-v1-al86-s7-c3.pdf
[189]: https://api.parliament.uk/historic-hansard/commons/1957/mar/25/hunter-aircraft
[190]: https://forum.dcs.world/topic/113290-wing-mounted-gun-pods/page/2
[191]: https://il2sturmovik.com/museum/fighters/bf-109-g-6/
[192]: https://www.airwar.ru/enc/fww2/i16-17.html
[193]: https://airpages.ru/eng/ru/gun_i16.shtml
[194]: https://airpages.ru/eng/ru/tu2p.shtml
[195]: https://www.globalsecurity.org/military/world/russia/mig-17-design.htm
[196]: https://b-25history.org/hangar/25g.htm
[197]: https://worldwarwings.com/75mm-failure
[198]: https://apps.dtic.mil/sti/trecms/pdf/AD1147798.pdf
[199]: https://www.yarchive.net/mil/p39.html
[200]: https://ww2aircraft.net/forum/threads/usaaf-us-navy-guns-since-1930.17022/page-2
[201]: https://en.wikipedia.org/wiki/P-38
[202]: https://www.hitechcreations.com/wiki/index.php/F4U-1C
[203]: https://thanlont.blogspot.com/2013/07/cannon-vs-machine-guns.html
[204]: http://www.faqs.org/docs/air/avf862.html
[205]: https://erenow.org/ww/flying-limit-testing-world-war-ii-single-engined-fighter-aircraft/1.php
[206]: https://warhistory.org/2017/04/13/hurricanes-with-vickers-class-s-40mm-gun/
[207]: https://erenow.org/ww/flying-limit-testing-world-war-ii-single-engined-fighter-aircraft/7.php
[208]: https://www.thunder-and-lightnings.co.uk/hunter/history.php
[209]: https://warhistory.org/de/article/henschel-hs-129-tank-buster?amp=0
[210]: https://www.historyofwar.org/articles/weapons_ju88P.html
[211]: https://theaviationgeekclub.com/the-me-410-and-the-colossal-five-centimetre-bk-5-cannon-the-story-of-the-backbone-of-reich-defence/
[212]: https://old-wiki.warthunder.com/Me_410_A-1/U4
[213]: https://en.wikipedia.org/wiki/Junkers_Ju_87
[214]: http://www.airwar.ru/enc/fighter/mig9.html
[215]: https://svppbellum.blogspot.com/2018/12/p_99.html
[216]: https://aviadejavu.ru/Site/Arts/Art8706.htm
[217]: https://en.wikipedia.org/wiki/Voisin_VIII
[218]: https://theaerodrome.com/forum/threads/becker-cannon-on-german-bombers.17881/
[219]: https://www.nationalmuseum.af.mil/Visit/Museum-Exhibits/Fact-Sheets/Display/Article/196925/aircraft-cannons
[220]: https://www.yeovilhistory.info/westland-cow-gun-fighter.htm
[221]: https://en.wikipedia.org/wiki/Westland_Westbury
[222]: https://en.wikipedia.org/wiki/Supermarine_Spitfire_%28early_Merlin-powered_variants%29
[223]: https://aircraft.fandom.com/wiki/Junkers_Ju_88
[224]: https://secretprojects.co.uk/goto/post?id=350353
[225]: https://en.wikipedia.org/wiki/He_177
[226]: https://warbirdsresourcegroup.org/LRG/he177-armament.html
[227]: https://airpages.ru/ru/il2.shtml
[228]: https://ja.wikipedia.org/wiki/%E4%BA%8C%E5%BC%8F%E4%B8%89%E5%8D%81%E7%B2%8D%E5%9B%BA%E5%AE%9A%E6%A9%9F%E9%8A%83
[229]: https://forum.warthunder.com/t/experimental-mitsubishi-a6m3-with-30mm-type-2-cannons/199256
[230]: https://www.nationalmuseum.af.mil/Visit/Museum-Exhibits/Fact-Sheets/Display/Article/196938/37mm-aircraft-cannon/
[231]: https://warbirdinformationexchange.org/phpBB3/viewtopic.php?p=627108
[232]: https://www.lonesentry.com/blog/a-26-invader-noses.html
[233]: https://www.destinationsjourney.com/?p=56923
[234]: https://forum.warthunder.com/t/north-american-mustang-mk-i-40mm-the-anti-tank-mustang/118180/11
[235]: https://www.destinationsjourney.com/?p=39047
[236]: https://airvectors.net/avwimpy.html
[237]: https://en.wikipedia.org/wiki/Royal_Aircraft_Factory_F.E.2
[238]: https://il2sturmovik.com/museum/sturmoviks/hs-129-b-2
[239]: https://forum.il2sturmovik.com/topic/41778-bf-109-g6u4-mk-108-gondolas-planned-for-bobp
[240]: https://wiki.warthunder.com/unit/me-262a-1a_u4
[241]: https://ja.wikipedia.org/wiki/%E4%B8%80%E3%80%87%E3%80%87%E5%BC%8F%E5%8F%B8%E4%BB%A4%E9%83%A8%E5%81%B5%E5%AF%9F%E6%A9%9F
[242]: https://nuclearcompanion.com/data/boeing-b-29b-superfortress-specifications-1950/
[243]: https://nuclearcompanion.com/?p=11620
[244]: https://ww2aircraft.net/forum/threads/tare-weight-data-lancaster-x-kb-721.56134/
[245]: https://apps.dtic.mil/sti/pdfs/ADA081867.pdf
[246]: https://en.wikipedia.org/wiki/Vickers_S
[247]: https://en.wikipedia.org/wiki/Convair_B-36_Peacemaker
[248]: https://en.wikipedia.org/wiki/30_mm_Aden
[249]: https://www.bulletpicker.com/pdf/complete-round-charts-artillery-1961.pdf
[250]: https://apps.dtic.mil/sti/tr/pdf/ADC054926.pdf
[251]: https://apps.dtic.mil/sti/pdfs/AD0838748.pdf
[252]: https://apps.dtic.mil/sti/pdfs/ADB279163.pdf
[253]: https://apps.dtic.mil/sti/tr/pdf/ADA049313.pdf

1. <https://scottbouch.com/rtfm/volume/ap/4099/j/v1/al86/ap4099j-v1-al86-s2-c3.pdf>
2. <https://aergistal.github.io/il2/planes/bf109g6.html>
3. <https://aergistal.github.io/il2/planes/hs129b2.html>
4. <http://www.airwar.ru/enc/fww2/yak9t.html>
5. <https://www.pprune.org/military-aviation/586169-tsetse-mosquito-fb-mk-xvi.html>
6. <https://bulletpicker.com/pdf/Index-of-Aeronautical-Equipment-Volume-5-Armament.pdf>
7. <https://ja.wikipedia.org/wiki/%E3%82%AD109_%28%E8%88%AA%E7%A9%BA%E6%A9%9F%29>
8. <https://en.wikipedia.org/wiki/Piaggio_P.108>
9. <https://ww2aircraft.net/forum/threads/awesome-mosquito-with-57mm-autocannon.9457/>
10. <https://migflug.com/aircraft/henschel-hs-129/>
11. <https://www.ibiblio.org/hyperwar/USA/ref/TM/pdfs/TM9-1311.pdf>
12. <https://apps.dtic.mil/sti/pdfs/AD0830281.pdf>
13. <https://aerospaceweb.org/question/weapons/q0174.shtml>
14. <https://www.joebaugher.com/usaf_bombers/b25_13.html>
15. <https://old-wiki.warthunder.com/M6_%2875_mm%29>
16. <https://oldmachinepress.com/2013/05/12/beech-aircraft-company-xa-38-grizzly/>
17. <https://www.bulletpicker.com/pdf/TM-9-240-1945.pdf>
18. <https://ibiblio.org/hyperwar/USN/ref/MG/I/MG-5.html>
19. <https://www.navweaps.com/Weapons/WNUS_37mm-56_m4.php>
20. <https://www.ibiblio.org/hyperwar/USA/ref/TM/pdfs/TM9-227.pdf>
21. <https://forum.warthunder.com/t/bell-p-63d-kingcobra-delivering-a-bigger-punch/146604>
22. <https://apps.dtic.mil/sti/pdfs/AD0702567.pdf>
23. <https://apps.dtic.mil/sti/pdfs/AD0702566.pdf>
24. <https://www.oocities.org/CapeCanaveral/Hangar/8217/fgun/fgun-po.html>
25. <https://en.wikipedia.org/wiki/M39_cannon>
26. <https://ndia.dtic.mil/wp-content/uploads/2005/garm/wednesday/canaday.pdf>
27. <https://apps.dtic.mil/sti/pdfs/ADA487279.pdf>
28. <https://apps.dtic.mil/sti/pdfs/AD0750150.pdf>
29. <https://www.oocities.org/CapeCanaveral/Hangar/8217/fgun/fgun-bi.html>
30. <https://navweaps.com/Weapons/WNBR_6pounder_m2a.php>
31. <https://en.wikipedia.org/wiki/De_Havilland_Mosquito>
32. <https://forum.il2sturmovik.com/topic/73725-the-big-gun-mosquito/>
33. <https://www.secretprojects.co.uk/goto/post?id=451953>
34. <https://en.wikipedia.org/wiki/Ordnance_QF_32-pounder>
35. <https://en.wikipedia.org/wiki/Vickers_40_mm_Class_S_gun>
36. <https://old-wiki.warthunder.com/Vickers_P_%2847_mm%29>
37. <https://en.wikipedia.org/wiki/COW_37_mm_gun>
38. <https://ibiblio.org/hyperwar/USN/ref/MG/I/MG-B.html>
39. <https://en.wikipedia.org/wiki/1.59-inch_breech-loading_Vickers_Q.F._gun,_Mk_II>
40. <https://www.pprune.org/10546439-post74.html>
41. <https://www.geocities.ws/gustin_e/fgun/fgun-pe.html>
42. <https://www.militarysystems-tech.com/sites/militarysystems/files/supplier_docs/ADEN%2030.pdf>
43. <https://en.wikipedia.org/wiki/Davis_gun>
44. <https://www.airandspace.si.edu/collection-objects/recoilless-gun-davis-25-aero-6-pdr-mk-xii-felixstowe-f5l/nasm_A19240007013>
45. <https://apps.dtic.mil/sti/trecms/pdf/ADA953129.pdf>
46. <https://www.armedconflicts.com/-t179754>
47. <https://aviadejavu.ru/Site/Crafts/Craft20204.htm>
48. <https://en.wikipedia.org/wiki/BK_3,7>
49. <https://en.wikipedia.org/wiki/Rheinmetall_BK-5>
50. <https://www.armedconflicts.com/MK-108-t10848>
51. <https://en.wikipedia.org/wiki/MK_214A_cannon>
52. <http://www.airwar.ru/weapon/guns/ns37.html>
53. <https://airpages.ru/ru/ns37.shtml>
54. <https://www.airwar.ru/enc/aww2/il2-ns37.html>
55. <https://apps.dtic.mil/sti/tr/pdf/AD0004232.pdf>
56. <http://www.airwar.ru/enc/fww2/yak9k.html>
57. <https://www.airwar.ru/enc/aww2/il2-ns45.html>
58. <https://discuss.ww2incolor.com/t/soviet-aircraft-weapons/2729?page=4>
59. <https://en.wikipedia.org/wiki/Nudelman-Suranov_NS-45>
60. <https://en.wikipedia.org/wiki/Shpitalny_Sh-37>
61. <https://ww2aircraft.net/forum/threads/ussr-aircraft-weapons.13780/page-2>
62. <https://discuss.ww2incolor.com/t/ilyushin-il-2-sturmovik-the-russian-attacker/2930>
63. <https://airpages.ru/ru/sh37.shtml>
64. <https://massimotessitori.altervista.org/sovietwarplanes/pages/lagg3/lagg3-37/lagg3-37.htm>
65. <http://www.airwar.ru/enc/aww2/il2.html>
66. <https://airpages.ru/eng/ru/vya23.shtml>
67. <https://en.wikipedia.org/wiki/Volkov-Yartsev_VYa-23>
68. <https://airpages.ru/eng/ru/shvak20.shtml>
69. <https://en.wikipedia.org/wiki/ShVAK_cannon>
70. <https://ww2aircraft.net/forum/threads/ussr-aircraft-weapons.13780/page-5>
71. <https://en.wikipedia.org/wiki/N-57/OKB-16-57>
72. <https://en.wikipedia.org/wiki/Nudelman-Rikhter_NR-23>
73. <https://www.airwar.ru/enc/fww1/iz.html>
74. <https://houzankaitachibana.hatenablog.com/entry/53573409>
75. <https://aeronewsline.forumactif.com/t1342p25-piaggio-p-108-bombardiere>
76. <https://en.wikipedia.org/wiki/Bofors_57_mm_m/47_aircraft_gun>
77. <https://forum.warthunder.com/t/saab-b-18-with-57mm/293763>
78. <https://ja.wikipedia.org/wiki/%E3%83%9B401>
79. <https://forum.warthunder.com/t/the-ki-102-otsu/32160?page=6>
80. <https://ja.wikipedia.org/wiki/%E3%83%9B203>
81. <https://ja.wikipedia.org/wiki/%E4%BA%8C%E5%BC%8F%E8%A4%87%E5%BA%A7%E6%88%A6%E9%97%98%E6%A9%9F>
82. <https://ja.wikipedia.org/wiki/%E3%83%9B301>
83. <https://en.wikipedia.org/wiki/Ho-301_cannon>
84. <https://forum.warthunder.com/t/rikugun-ki-93-ia-flying-anti-tank-gun/50370>
85. <https://pedia.3rd-in.co.jp/wiki/%E4%BA%94%E5%BC%8F%E4%B8%89%E5%8D%81%E7%B2%8D%E5%9B%BA%E5%AE%9A%E6%A9%9F%E9%8A%83>
86. <https://en.wikipedia.org/wiki/DEFA_552>
87. <https://www.oocities.org/CapeCanaveral/Launchpad/1467/arms.htm>
88. <https://theaerodrome.com/forum/archive/index.php/t-67367.html>
89. <https://combatace.com/forums/topic/40419-spad-was-not-the-only-one/>
90. <https://www.hydroretro.net/etudegh/tellier.pdf>
91. <https://en.wikipedia.org/wiki/Becker_Type_M2_20_mm_cannon>
92. <https://ww2aircraft.net/forum/threads/ebay-bell-p-39-airacobra.42296/page-12?amp=1>
93. <https://ww2aircraft.net/forum/threads/xp-39-ii-the-groundhog-day-thread.54531/page-21?amp=1>
94. <https://aergistal.github.io/il2/planes/mosquitofbmkvis2.html>
95. <https://aergistal.github.io/il2/planes/hurricanemkii.html>
96. <https://en.wikipedia.org/wiki/Hawker_Hurricane_variants>
97. <https://scottbouch.com/rtfm/volume/ap/4347/d/v1/al59/ap4347d-v1-al59-s2-c3.pdf>
98. <https://scottbouch.com/rtfm/volume/ap/4347/f/v1/draft/ap4347f-v1-draft-s2-c3.pdf>
99. <https://ww2aircraft.net/forum/threads/luftwaffe-cannons-and-machineguns-topic.6368/page-7>
100. <https://en.wikipedia.org/wiki/Henschel_Hs_129>
101. <https://aergistal.github.io/il2/planes/me410a1.html>
102. <https://aergistal.github.io/il2/planes/ju87d5.html>
103. <https://www.thearmorylife.com/tank-busting-stuka-the-ju-87g-kanonenvogel/>
104. <https://aergistal.github.io/il2/planes/bf110g2.html>
105. <https://www.wwiiaircraftperformance.org/me109/me109g-16476german.html>
106. <https://aergistal.github.io/il2/planes/fw190a8.html>
107. <https://aergistal.github.io/il2/planes/fw190a5.html>
108. <https://www.airwar.ru/enc/fww2/yak9m.html>
109. <http://www.airwar.ru/enc/fww2/yak7-37.html>
110. <https://www.airwar.ru/enc/aww2/il2-shfk37.html>
111. <https://airpages.ru/eng/ru/i16_17.shtml>
112. <http://www.airwar.ru/enc/aww2/su8.html>
113. <https://www.airwar.ru/enc/bomber/il28.html>
114. <https://www.airwar.ru/enc/attack/il20.html>
115. <https://note.com/onemore1152/n/n3295c211eb9b>
116. <https://ja.wikipedia.org/wiki/%E4%B8%89%E5%BC%8F%E6%88%A6%E9%97%98%E6%A9%9F>
117. <https://forum.warthunder.com/t/savoia-marchetti-s-m-89-the-the-most-heavly-armed/49873>
118. <https://en.wikipedia.org/wiki/SPAD_S.XII>
119. <https://forum.warthunder.com/t/north-american-b-25g-mitchell-the-fearsome-flying-artillery-in-the-pacific/276386/1>
120. <https://skytamer.com/North_American_Mitchell_II.html>
121. <https://forum.warthunder.com/t/north-american-b-25h-mitchell-the-ultimate-flying-artillery/276387>
122. <https://www.skytamer.com/North_American_PBJ-1H.html>
123. <https://en.wikipedia.org/wiki/B-25>
124. <https://www.thisdayinaviation.com/10-july-1942/>
125. <https://en.wikipedia.org/wiki/Lockheed_XP-58_Chain_Lightning>
126. <https://ww2aircraft.net/forum/threads/should-the-p39-have-been-able-to-handle-the-zero-was-it-training-or-performance.36984/page-6>
127. <https://pacificeagles.net/bell-p-39-airacobra/>
128. <https://ww2aircraft.net/forum/threads/should-the-p39-have-been-able-to-handle-the-zero-was-it-training-or-performance.36984/page-29>
129. <https://ww2aircraft.net/forum/threads/should-the-p39-have-been-able-to-handle-the-zero-was-it-training-or-performance.36984/page-40?amp=1>
130. <https://en.wikipedia.org/wiki/Bell_YFM-1_Airacuda>
131. <https://forum.warthunder.com/t/bell-yfm-1-airacuda-americas-bomber-destroyer/239371>
132. <https://airpages.ru/eng/uk/hurr2.shtml>
133. <https://en.wikipedia.org/wiki/Westland_C.O.W._Gun_Fighter>
134. <https://ww2aircraft.net/forum/threads/vickers-type-161-cow-gun-fighter.54116>
135. <https://www.yeovilhistory.info/westland-westbury.htm>
136. <https://en.wikipedia.org/wiki/Royal_Aircraft_Factory_F.E.3>
137. <https://dingeraviation.net/bpp100/bpp92.html>
138. <https://en.wikipedia.org/wiki/Comparison_of_Supermarine_Spitfire_variants>
139. <https://axis-and-allies-paintworks.com/e107_plugins/forum/forum_viewtopic.php?id=18770>
140. <https://www.historyofwar.org/articles/weapons_henschel_hs_129.html>
141. <https://airpages.ru/eng/lw/ju88p.shtml>
142. <https://aergistal.github.io/il2/planes/ju87d3.html>
143. <https://aergistal.github.io/il2/planes/me262a.html>
144. <http://www.airwar.ru/enc/fww2/yak9.html>
145. <https://www.airwar.ru/enc/fww2/yak9d.html>
146. <http://www.airwar.ru/enc/fww2/yak9tk.html>
147. <http://www.airwar.ru/enc/fww2/yak9ut.html>
148. <https://airpages.ru/eng/ru/yak9t.shtml>
149. <https://www.airwar.ru/enc/fww2/yak7b.html>
150. <https://www.airwar.ru/enc/fww2/lagg3-34.html>
151. <https://www.airwar.ru/enc/fww2/lagg3-23.html>
152. <https://www.airwar.ru/enc/fww2/lagg3-4.html>
153. <https://www.airwar.ru/enc/aww2/il2m.html>
154. <https://www.airwar.ru/enc/aww2/il2m2.html>
155. <https://www.airwar.ru/enc/aww2/tu2sh.html>
156. <https://www.airwar.ru/enc/fighter/mig15bis.html>
157. <http://www.airwar.ru/enc/fighter/mig15.html>
158. <https://en.wikipedia.org/wiki/Grigorovich_I-Z>
159. <https://www.airwar.ru/enc/fww1/i5.html>
160. <https://www.airwar.ru/enc/fww1/ip1.html>
161. <https://www.airwar.ru/enc/fww1/i12.html>
162. <https://www.airwar.ru/enc/fww1/dip.html>
163. <https://forum.warthunder.com/t/tupolev-dip-ant-29/111193>
164. <https://www.airwar.ru/enc/fww2/gu1.html>
165. <https://airpages.ru/eng/jp/ki109.shtml>
166. <https://forum.warthunder.com/t/mitsubishi-ki-109-prototype-no-1/169667>
167. <https://airpages.ru/eng/jp/ki67.shtml>
168. <https://www.armedconflicts.com/Piaggio-P-108A-Artigliere-t106786>
169. <https://airpages.ru/eng/ot/p108.shtml>
170. <https://en.wikipedia.org/wiki/Saab_18>
171. <https://avrosys.nu/aircraft/Torped/195t18/195T18.htm>
172. <https://avrosys.nu/aircraft/Bomb/158-b18/158B18.htm>
173. <https://japanese-warship.com/army/aircraft-land/102-ko/>
174. <https://en.wikipedia.org/wiki/Ki-45>
175. <https://en.wikipedia.org/wiki/Rikugun_Ki-93>
176. <https://en.wikipedia.org/wiki/Savoia-Marchetti_SM.89>
177. <https://en.wikipedia.org/wiki/Savoia-Marchetti_SM.84>
178. <https://flyingmachines.ru/Site2/Crafts/Craft25467.htm>
179. <https://flyingmachines.ru/Site2/Crafts/Craft25557.htm>
180. <https://flyingmachines.ru/Site2/Crafts/Craft28289.htm>
181. <https://en.wikipedia.org/wiki/Voisin_IV>
182. <https://www.hydroretro.net/etudegh/moteur-canonv8_hispano-suiza.pdf>
183. <https://all-aero.com/2024/01/08/breguet-br-5-br2-5-ca2-bre-12-grahame-white-type-xix-g-w-19-breguet-michelin-5>
184. <https://apps.dtic.mil/sti/tr/pdf/AD0019725.pdf>
185. <https://wingleader.co.uk/wp-content/uploads/2026/08/MosquitoFBVIPART2sample-pages.pdf>
186. <https://www.peoplesmosquito.org.uk/2014/09/24/the-wartime-diary-of-a-de-havilland-engineer-part-7/>
187. <https://britainatwar.keypublishing.com/2019/06/27/feature-extract-mosquito-with-added-bite/>
188. <https://scottbouch.com/rtfm/volume/ap/4099/j/v1/al86/ap4099j-v1-al86-s7-c3.pdf>
189. <https://api.parliament.uk/historic-hansard/commons/1957/mar/25/hunter-aircraft>
190. <https://forum.dcs.world/topic/113290-wing-mounted-gun-pods/page/2>
191. <https://il2sturmovik.com/museum/fighters/bf-109-g-6/>
192. <https://www.airwar.ru/enc/fww2/i16-17.html>
193. <https://airpages.ru/eng/ru/gun_i16.shtml>
194. <https://airpages.ru/eng/ru/tu2p.shtml>
195. <https://www.globalsecurity.org/military/world/russia/mig-17-design.htm>
196. <https://b-25history.org/hangar/25g.htm>
197. <https://worldwarwings.com/75mm-failure>
198. <https://apps.dtic.mil/sti/trecms/pdf/AD1147798.pdf>
199. <https://www.yarchive.net/mil/p39.html>
200. <https://ww2aircraft.net/forum/threads/usaaf-us-navy-guns-since-1930.17022/page-2>
201. <https://en.wikipedia.org/wiki/P-38>
202. <https://www.hitechcreations.com/wiki/index.php/F4U-1C>
203. <https://thanlont.blogspot.com/2013/07/cannon-vs-machine-guns.html>
204. <http://www.faqs.org/docs/air/avf862.html>
205. <https://erenow.org/ww/flying-limit-testing-world-war-ii-single-engined-fighter-aircraft/1.php>
206. <https://warhistory.org/2017/04/13/hurricanes-with-vickers-class-s-40mm-gun/>
207. <https://erenow.org/ww/flying-limit-testing-world-war-ii-single-engined-fighter-aircraft/7.php>
208. <https://www.thunder-and-lightnings.co.uk/hunter/history.php>
209. <https://warhistory.org/de/article/henschel-hs-129-tank-buster?amp=0>
210. <https://www.historyofwar.org/articles/weapons_ju88P.html>
211. <https://theaviationgeekclub.com/the-me-410-and-the-colossal-five-centimetre-bk-5-cannon-the-story-of-the-backbone-of-reich-defence/>
212. <https://old-wiki.warthunder.com/Me_410_A-1/U4>
213. <https://en.wikipedia.org/wiki/Junkers_Ju_87>
214. <http://www.airwar.ru/enc/fighter/mig9.html>
215. <https://svppbellum.blogspot.com/2018/12/p_99.html>
216. <https://aviadejavu.ru/Site/Arts/Art8706.htm>
217. <https://en.wikipedia.org/wiki/Voisin_VIII>
218. <https://theaerodrome.com/forum/threads/becker-cannon-on-german-bombers.17881/>
219. <https://www.nationalmuseum.af.mil/Visit/Museum-Exhibits/Fact-Sheets/Display/Article/196925/aircraft-cannons>
220. <https://www.yeovilhistory.info/westland-cow-gun-fighter.htm>
221. <https://en.wikipedia.org/wiki/Westland_Westbury>
222. <https://en.wikipedia.org/wiki/Supermarine_Spitfire_%28early_Merlin-powered_variants%29>
223. <https://aircraft.fandom.com/wiki/Junkers_Ju_88>
224. <https://secretprojects.co.uk/goto/post?id=350353>
225. <https://en.wikipedia.org/wiki/He_177>
226. <https://warbirdsresourcegroup.org/LRG/he177-armament.html>
227. <https://airpages.ru/ru/il2.shtml>
228. <https://ja.wikipedia.org/wiki/%E4%BA%8C%E5%BC%8F%E4%B8%89%E5%8D%81%E7%B2%8D%E5%9B%BA%E5%AE%9A%E6%A9%9F%E9%8A%83>
229. <https://forum.warthunder.com/t/experimental-mitsubishi-a6m3-with-30mm-type-2-cannons/199256>
230. <https://www.nationalmuseum.af.mil/Visit/Museum-Exhibits/Fact-Sheets/Display/Article/196938/37mm-aircraft-cannon/>
231. <https://warbirdinformationexchange.org/phpBB3/viewtopic.php?p=627108>
232. <https://www.lonesentry.com/blog/a-26-invader-noses.html>
233. <https://www.destinationsjourney.com/?p=56923>
234. <https://forum.warthunder.com/t/north-american-mustang-mk-i-40mm-the-anti-tank-mustang/118180/11>
235. <https://www.destinationsjourney.com/?p=39047>
236. <https://airvectors.net/avwimpy.html>
237. <https://en.wikipedia.org/wiki/Royal_Aircraft_Factory_F.E.2>
238. <https://il2sturmovik.com/museum/sturmoviks/hs-129-b-2>
239. <https://forum.il2sturmovik.com/topic/41778-bf-109-g6u4-mk-108-gondolas-planned-for-bobp>
240. <https://wiki.warthunder.com/unit/me-262a-1a_u4>
241. <https://ja.wikipedia.org/wiki/%E4%B8%80%E3%80%87%E3%80%87%E5%BC%8F%E5%8F%B8%E4%BB%A4%E9%83%A8%E5%81%B5%E5%AF%9F%E6%A9%9F>
242. <https://nuclearcompanion.com/data/boeing-b-29b-superfortress-specifications-1950/>
243. <https://nuclearcompanion.com/?p=11620>
244. <https://ww2aircraft.net/forum/threads/tare-weight-data-lancaster-x-kb-721.56134/>
245. <https://apps.dtic.mil/sti/pdfs/ADA081867.pdf>
246. <https://en.wikipedia.org/wiki/Vickers_S>
247. <https://en.wikipedia.org/wiki/Convair_B-36_Peacemaker>
248. <https://en.wikipedia.org/wiki/30_mm_Aden>
249. <https://www.bulletpicker.com/pdf/complete-round-charts-artillery-1961.pdf>
250. <https://apps.dtic.mil/sti/tr/pdf/ADC054926.pdf>
251. <https://apps.dtic.mil/sti/pdfs/AD0838748.pdf>
252. <https://apps.dtic.mil/sti/pdfs/ADB279163.pdf>
253. <https://apps.dtic.mil/sti/tr/pdf/ADA049313.pdf>