# Figures of the engine designer: where they come from
Values: class `Numbers` in plugin/engines/EngineDesign.cs. Effect: `python3 plugin/engines/tests/figures.py MANAGED` compares 16 real engines with their finished parts, then changes one choice at a time. Finished engines never use these figures.

Read in the original for this: AAF Statistical Digest 1946 table 68 (engine prices), Model Designations of USAF Aircraft Engines pages 39 and 51 (weights, ratings), Neal's The Packard Merlin (prices), General Electric's turbo chart, the P-47 weight table, NACA report 640 (blades), RG18 aircraft costs (a transcription). The rest is second-hand from a research document of December 2026.

| Figure | Used | Real | Trust |
| --- | --- | --- | --- |
| Horsepower per litre | 24, 38, 44, 50 from Interwar to Postwar | 1936: 30 to 34; 1941-43: 38 to 44; 1945: 38 to 45; 1948: 49 | good; WWI (11) and Interwar (24, middle of the period) are guesses |
| Liquid cooling, power | 1.2 | V-12 against radial 1.06 to 1.33 | medium |
| Engine weight | 13.5 kg per litre + .16 kg per horsepower, then rows and supercharger | seven American engines within 6 % | good |
| Two or more rows | weight 1.1, cost 1.1 to 1.15 | 1.05 to 1.14; .96 to 1.26 | good; four rows' cost low |
| Two speeds | weight 1.02, cost 1.03 | weight 1.00 to 1.05; no price | good, cost guess |
| Two stages | weight 1.11, cost 1.10 | 1.09 to 1.14; 1.02 to 1.24 (Packard Merlin) | good |
| Turbo with ducts | weight 1.18, cost 1.20; second one +.10, +.15 | weight 1.14 (no ducts) to 1.29 (P-47, ducts through the fuselage), unit alone 1.10; cost 1.13 to 1.24 | medium; second one a guess |
| Power kept at 7.6 km | 53, 61, 82, 95 % | one speed 46-62, two speeds 56-66, two stages 79-88, turbo 91-97 | good |
| One turbo has air for | 2,000 horsepower | GE type C | good |
| Cooling system | weight +22 %, ring +30 % | +21 to 23 % (P-39, P-40, P-63, Lancaster); ring: one test | good; ring weak |
| Liquid-cooled engine's price | +13 % for the same power, radiator +3 to 9 % | V-12 1.13 | medium; radiator a guess |
| Propeller weight | 1.4 kg * blades * root of horsepower * (diameter / 3.5)^.7 | 71 kg (450 hp) to 251 kg (2,500 hp) | medium |
| Propeller price against three blades | 4: 1.6, 5: 2.2, contra 3.5 | 1.3 to 1.9; none; 2.3 to 5.3 | low |
| Power a propeller can use | 225 * diameter^2 for three blades, times .4, .72, 1, 1.31, 1.6, 1.88, thinner air less | ratios: NACA 640. The 225 puts B-17, P-38, P-47 and P-51 just within their propellers at their best heights | good |
| One blade | 150 horsepower at most, 5 % more thrust | largest tried 145; no efficiency was ever measured, a test in 2018 found less thrust than two blades | the thrust is a game choice |
| Contra | thrust 1.03, power 2, gear +4 % weight | 0 to 6 %; about 2.07; 1.6 to 4.8 % | medium |
| Shaft | +3.3 % and 1.15 % a metre; cost 5 % and 3.3 % a metre | 3 m: 4.5 to 8.3 %; P-39 +15 % (-3 to +63) | weight good, cost low |
| Fuel | .55 lb per horsepower and hour at any throttle, turbo .95 | cruise .43 to .47, full power .7 to .78; turbo .93 to 1.05, disputed | a compromise |
| Hit points, liquid against air, per kg | .5 | "more than twice as vulnerable", seen only on a forum; whole aircraft .82 | low |

**Cost scale.** One fund is about 29 dollars of 1943: then real prices with a propeller give 449 for the R-1830 (part: 450) and about 510 for the R-1820 with turbo (part: 500). Real extras are small, so `Stretch` multiplies every extra. `Engine` must follow it (see the comment there), or all engines get dearer.

**Rejected.** British and German prices beside American ones (the lists cover different things; a Merlin differs 3.6 times). The R-4360's price (fewer than 600 built). 0.82 for toughness together with 0.5. The maker's claim of 25 % more thrust for one blade. The turbo's 25 % weight: the P-47's long ducts don't exist in the designer. Raw comparison of rotaries with later engines.

**Nothing found.** Prices of superchargers, turbos, radiators, cowlings, shafts alone; efficiency of one blade; least power for a propeller; running time after losing coolant; whether turbos, rows or shafts make an engine more fragile.

## V engines
Weight has its own line in Numbers: .009 t a litre and .00028 t a horsepower (PerLitreV, PerHorsepowerV), both banks included, WWI 15 % more. Fitted to dry weights from memory, not looked up ( Merlin 61 about 745 kg, DB 605 756, V-1710 594, VK-105 620, AM-38 860, BMW VI 510, Liberty 383, Hispano 8Be about 200) and to our finished engines. Cost: nothing extra for the V itself, because liquid cooling already counts.
The 14 V presets miss our finished engines by about 14 % in weight and 9 % in cost on average. Worst: BMW VI 37 % too heavy (a slow, very light engine for its size); Merlin 61 43 % too expensive, because its second supercharger stage counts three times like every extra.
