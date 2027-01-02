# Carriers' heavy guns: the guns work, the test is at fault

Built at `9736d13`, run on 2027-01-01, 11:42 to 11:55 PM Pacific, in a test copy of KSP 1.12.5. List: `toolkit/plugin/qa/run_carrier_guns.cfg`. Figures and notes: `report.json`. The report says 1 of 4; every failure line has one of the two causes below.

## 1. "Gun 1 fired 0 shells": a wrong demand of the test (proven)

- The target lies to starboard. Guns 1, 3, 5, 7 stand on the port edge (`ShipBuilder.Along`: odd index to starboard, and the list counts from 0). `CarrierPlan.DeckGuns`, run outside KSP at this commit, gives the turn they would need as 180 degrees and their limits as 40 to 106.
- All guns that can reach the target fired: Essex 2, 4, 5 to 8; Forrestal and Illustrious 2, 4, 6, 8. None fired or turned past its limit.
- `ShipTests.cs` holds the new check, which knows the limits and reported nothing (lines 846 to 851), and still the old one from the destroyers: every gun at least 3 shells (line 855). The old one is wrong here. It is in `e28ea4f` too, so the merge didn't bring it in.

## 2. Scatter over the limit: the first salvo (read in the code, the figures fit)

- BDArmory lets a gun fire as soon as it points within `FiringTolerance` (1) x the target's radius / distance, plus half its deviation (`ModuleWeapon.targetAdjustedMaxCosAngle`). That is a fixed number of metres at any range, so the first shells leave while the gun still turns or its barrel still rises.
- Essex: 8 of 162 shells, two each from the twins 5 to 8 that turn 90 degrees, pass 106 to 139 m to the side, at 2 km as at 4 km. The test leaves out what is over 10 x the limit: 50 m, 100 m, but 200 m at 8 km, so only there they count. Without 8 such shells 29.7 m become about 12.9 (allowed 20; estimate, the single paths aren't in the report).
- Forrestal and Illustrious: the starboard guns point abeam from the start and fire after 0 s, each as far to the side as it stands from her middle. For Illustrious that gives 15 m scatter and 2.7 m ahead on average; measured 13.2 and 2.0. For Forrestal at most 20; measured 13.5. Their height (18.2 and 9.4 m) fits barrels that were still rising; not proven.
- The mean was within the limits everywhere. The destroyers' guns showed the same strays at `7988cfd`.

## Asked and seen

| Asked | Seen |
| --- | --- |
| Hangar | 8, 8, 18, 8 guns, weight, price, save and load: passed |
| Hits | Essex 49, 39, 25 at 2, 4, 8 km (10, 6, 3 wanted); Forrestal 13, Illustrious 41 at 4 km (3 wanted) |
| Lean | 0.000 degrees at the shot and at any time, all joints locked in 6 directions |
| Burnt out, gun shot away | silent; 7 of 8 guns left, ship there. The three `Exploded!!` lines are these guns, shot away by the test |
| She hits herself | never |
| Barrels and houses | Essex's twins beside the island and Midway's singles stand clear of walls and deck (32, 44). Illustrious's and Forrestal's sponsons only from afar (22 to 24, 16 to 18), nothing odd |

Not seen: barrels at the moment of firing close up, and Midway's 18 guns firing (not in the list).

Besides: BDArmory wrote `staleTarget has null entry` 56,131 times in about 12 minutes, 14,659 times in the destroyers' run. Cause not looked into; it swells KSP.log.

## Suggestion

Take out line 855 or ask it only of guns that reach the target; leave out each gun's first salvo, or what passes more than a fixed 50 m beside. Both are in the test only. No part, plugin or design needs a change for this run.
