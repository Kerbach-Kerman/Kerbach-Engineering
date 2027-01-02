# Designed destroyers, first run in KSP, 2027-01-01

Pull request 13, run at `b6ad84b` with `run_destroyers.cfg`. KSP 1.12.5 with the full mod set, 100 pictures a second, game at full speed. Six of seven tests passed. The failed one is the test's fault, not the ship's.

| Test | Result |
| --- | --- |
| 1 Destroyers in the hangar | passed. Eleven ships, Essex, Fletcher; weight, price, size, undo, saving. A new design takes 33 to 81 ms |
| 2 Fletcher floats and turns | passed. Draft 4.29 m (4.29 asked), list 0, 17.7 m/s, 86 degrees to starboard in 40 s, list at most 4.0 |
| 3 Fletcher at full speed | passed. 17.72 m/s (17.9 asked, -1.0 %); full astern stops her in 56 s and 676 m |
| 4 V class at full speed | passed. 15.39 m/s (15.7 asked, -2.0 %); stops in 55 s and 574 m |
| 5 Bombs and fire on Fletcher | **failed**: "not burnt out after 120 s". The second bomb was never set off |
| 6 Fletcher is hit and sinks | passed. One Mark 13: 439 t of water, list 3.1, afloat. Five to port: back broken, under after 19 s |
| 7 V class is hit at the bow and sinks | passed. 201 t, list 2.1 to port, 1.3 by the bow, afloat. Then back broken, under after 21 s |

## Why test 5 fails

Proven by the code and arithmetic: `Burning` in `toolkit/plugin/qa/ShipTests.cs` sets 900 hit points and fire 1, then waits 120 s. At 30 times speed that is an hour of the fire. `Blaze.Step` takes `fire * full * .0045` a minute, a share of the ship's full hit points. Essex has 30,800, Fletcher 3,700.

| From 900 hit points, fire 1 | Essex | Fletcher |
| --- | --- | --- |
| Lost in the first minute of the fire | 139 | 17 |
| Result, `Blaze.Step` recalculated | burnt out after 14 s | about 460 left after 120 s, fire down to 0.13 |

Even a fire that stayed at 1 for the whole hour would take only 999. The recalculation, with a crew efficiency of 1, also gives the run's own small fire: 3,405 after 30 s and 3,401 at the end, KSP had 3,404 and 3,400. So the fire in KSP does what its code says. What was not recorded: Fletcher's hit points during those 120 s.

900 is 3 % of an Essex. 3 % of Fletcher, 108 hit points, burn out after about 15 s in the same calculation.

Proven in KSP by test 5: the first bomb was recognized, burst once, took 285 hit points and lit a small fire that went out; BDArmory's bar followed exactly.
Not tested: the second bomb (over the machinery), burning out, the engines stopping, and whether the part outlives a bomb on the wreck.

## Pictures

- `sheet_sea.jpg`, cut from the pictures at sea: both ships lie right in the water, nothing floats loose or is missing. Sinking looks right: V class goes down almost upright, Fletcher by the bow with her red bottom up.
- `sheet_hangar.jpg`, `hangar_close.jpg`: KSP's welcome message covers the ships in all thirteen pictures. Beside it one sees funnels, masts, rigging, tubes and railings, without an obvious fault. Thin light lines run along the edges of the funnel bands (cause unknown). The shapes as a whole can't be judged from these.
- `ship_window`: the row "Kind of ship" is there. The window was only photographed with a carrier, not with a destroyer.
- Two tests write the same file names, so the later ship replaced the earlier one: `ship_speed` and `ship_hit` and `ship_capsizing_1` show V class, `ship_capsizing_2` and `_3` Fletcher.
- `ship_sinking_1` can't exist here: the test takes it after 40 s, both ships were gone after 19 and 21 s.

No ship was lost by accident; "Exploded!!" stands in the log only for the bomb and the torpedoes that were set off. The errors come from other mods, and one from KSP's own hatch code while the game closed. `log_lines.txt` holds the ship's own lines.
