# Ships' guns of 102 to 150 mm: real figures

For the ship mount of the gun designer (toolkit/plugin/gundesign/ShipMount.cs). All from the gun pages of navweaps.com, opened 2027-01-02: WNUS_5-38_mk12, WNJAP_5-50_3ns, WNBR_47-45_mk9, WNBR_4-45_mk16, WNGER_59-48_skc36. Weights of mounts are for the whole mount with its guns.

| Gun | Shell | Muzzle speed | Shots a minute | Longest range | Gun | Mount |
| --- | --- | --- | --- | --- | --- | --- |
| American 127 mm L/38 Mk 12 | 25.0 kg, 3.3 kg filling | 792 m/s | 12 to 15, with hoists 15 to 22 | 16,642 m at 43.3° | 1,810 kg | closed single Mk 30 18.55 t, -15 to +85°, rises 15 to 18°/s, turns 28.75 to 34°/s; twin Mk 38 43.4 t, 15°/s, 25°/s |
| Japanese 127 mm L/50 Type 3 | 23.0 kg | 915 m/s | 5 to 10 | 18,380 m at 45° | 4,245 kg | twin: A 25.8 t, -7 to +40°; B 33 t, +75°; C 34 t, +55°; D 34 t, +75°; rises 6 to 12°/s, turns 4 to 6°/s |
| British 120 mm L/45 Mk IX, XII | 22.68 kg | 808 m/s | 10 to 12, in twins rather 7 to 8 | 15,545 m at 40° | 3,020 to 3,290 kg | twin CP Mk XIX 25.5 t, -10 to +40°, 10°/s both ways |
| British 102 mm L/45 Mk XVI | 15.88 kg (HE), 17.35 kg (SAP) | 811 m/s | 15 to 20 | 18,150 m at 45° | 2,040 kg | twin Mk XIX 16.8 t, -10 to +80°, 15 to 20°/s with a motor |
| German 150 mm L/48 C/36 | 45.3 kg, 3 to 4 kg filling | 835 m/s | 8 | 21,950 m at 30° | 7,200 kg | single 16.1 t by hand, 19.5 t with a motor, -10 to +30°, 8°/s |

Whole rounds: 102 mm 28.8 kg (given). Added up from shell and cartridge: 120 mm 36.5 kg, 127 mm 37.7 kg (shell 25.0, case 5.6, charge 7), 150 mm 68.8 kg.

## What the designer makes of them

- Between these calibers it interpolates. Speed follows the square root of the barrel's length: that turns the American 792 m/s at 38 calibers into 908 at 50 (real Japanese: 915). The longest barrel offered is 65 calibers, as on the Japanese 100 mm Type 98; the rule gives it 974 m/s, real 1,000 to 1,030.
- Weight, and shots a minute, follow the rules of the destroyer designer, so that a ship weighs the same with real mounts on her deck. Weight: within 15 % of all six mounts.
- `guns.sh MANAGED - shiptest` compares the designer with this table: speed within 3 %, weight within 15 %, the rest inside the real range or close to it.
- Guesses: filling of 102 mm (1.6 kg) and 120 mm (2.3 kg) shells, which the source doesn't give; hit points; spread (.2°, 8 of 10 shots within 22 m at 5 km, tighter than real ones so that a fight ends); price.

## How far BDArmory has to look

BDArmory slows its shells by air and lets them live for `maxTargetingRange / muzzle speed * 1.1` seconds. Worked out outside the game, with its formula for air, for a target 8 km away at sea level:

| Gun | Aims up by | Flies for | Needs `maxTargetingRange` of |
| --- | --- | --- | --- |
| American 127 mm | 7.3° | 16.6 s | 14,500 m |
| Japanese 127 mm | 5.8° | 14.8 s | 15,000 m |
| British 120 mm | 7.7° | 17.2 s | 15,500 m |
| British 102 mm | 6.6° | 15.6 s | 14,000 m |
| German 150 mm | 4.9° | 13.0 s | 12,000 m |

The last column has a fifth to spare. The mounts use 16,000 m, and open fire up to 9,000 m. ESTIMATE until it has been fired in KSP.
