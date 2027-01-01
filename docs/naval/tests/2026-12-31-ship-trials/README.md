# Ship trials in KSP, 31 December 2026
One build of all four trials from commit 1bccc11 (propulsion, stability, hangar, fire). KSP 1.12.5, BDArmory Plus 1.13.1.0, at full game speed: 100 pictures a second in all measured phases.

The `*_report.json` files are the test plugin's own reports; the pictures are cut out around the ship.

| Trial | Result |
|---|---|
| Propulsion | passed, 7 of 7: 250 m 16.76 m/s (16.8 outside KSP), 330 m 16.45 (16.5); floats unchanged |
| Stability | passed, 2 of 2: metacentric height within 0.01 m of her shape's; lean in the turn within 0.3 degrees of the simulation |
| Hangar | failed: the parked Spitfire slid 30.2 m while the ship worked up to 16.1 m/s, so going below was not reached |
| Fire | failed: two dropped bombs did not burst (the test's fault), the two on deck counted as 1 kg of TNT |

## Second run of hangar and fire, 11:22 to 11:35 PM Pacific, commit 06cbf94
The ship is still the one of 1bccc11 (no lashings); only the tests were corrected.

| Trial | Result |
|---|---|
| Hangar | failed: slid 30.23 m again, then taken below and brought back in a turn with 5.9 degrees of list; all as it was but one damaged engine, which came back repaired. The count of craft was spoiled by asteroids that KSP found meanwhile (the test's fault) |
| Fire | failed on the last bomb only: all five bombs known by name and kind and counted once, fire took 4,100 hit points in two minutes, burnt out, still there 90 s later; the bomb on the wreck then destroyed the part |

Both causes are corrected in 5551885.

## Third run of hangar and fire, 1 January 2027, 12:11 to 12:31 AM Pacific, commit 5551885
The ship is 0bc5a99 (parked aircraft are lashed down) with the three corrections.

| Trial | Result |
|---|---|
| Hangar | failed on one limit: lashed, it slid 0.34 m while the ship went to 16.1 m/s (0.30 allowed). Everything else passed: five times below and back in a turn, and once after a quickload, all 45 figures as they were |
| Fire | passed: all five bombs known by name and kind and counted once, burnt out, and the part is still there after the last bomb |

Loose at full speed the Spitfire slid 13.1 m astern in 60 s. The 0.34 m is close to the way the ship makes in one physics step (16.1 m/s x 0.02 s = 0.32 m), and it is all astern, so it is probably a matter of reading the two positions one step apart, not of the lashings. Not proven.
