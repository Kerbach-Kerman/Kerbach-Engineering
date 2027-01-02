# A destroyer's main guns with a rigid joint, second run in KSP

**Result of the second guns run: the rigid joint works. The guns no longer lean or swing, and they hit at every range. The report says 1 of 3 tests passed, but every failure line is a fault of the test. Two small corrections in `ShipTests.cs`; no change to ships or guns.**

Built at `7988cfd`, all plugins from that commit. KSP 1.12.5, 2027-01-01, 10:29 to 10:38 PM Pacific, no crash. Report, pictures and the calculation used below: `docs/naval/tests/2027-01-01-ship-guns-rigid` on branch `claude/project-thread-jk1dql`.

| | Fletcher 2 km | Fletcher 4 km | Fletcher 8 km | Fubuki 4 km |
| --- | --- | --- | --- | --- |
| Lean at the shot, allowed .05 degrees | .000 | .000 | .000 | .000 |
| Largest lean at any time, allowed .2 | .000 | .000 | .000 | .000 |
| Largest shift of a mount | 1.8 mm | 1.9 mm | 1.6 mm | 1.9 mm |
| **Hits** (wanted) | **30** of 85 (10) | **25** of 85 (6) | **10** of 85 (3) | **13** of 42 (3) |
| Hits in the first run | 23 | 16 | 14 | 9 |
| Hits expected from BDArmory's spread alone | 24 | 18 | 11 | 8 |
| Mean height beside the aim point | +0.6 m | +0.3 m | -0.8 m | -0.9 m |
| Scatter in height (BDArmory's own) | 3.7 m (3.5) | 7.7 m (7) | 15.2 m (14) | 5.9 m (7) |
| Side, as the test reports it: mean, scatter | 0.4, 3.8 m | -40.0, 33.5 m **not valid** | 4.1, 53.6 m **not valid** | 16.1, 21.6 m **not valid** |
| Side of the real hits ("Shot" lines in KSP.log): mean, scatter | 2, 4 m | 6, 6 m | 0, 18 m | -4, 6 m |

**The joint (fact)**
- All eight guns: one joint to the hull, 6 of 6 directions locked. The line "joint to the deck locked" never came, so the tenth value of `node_attach` does it alone and `Fasten` found nothing left to lock. It does no harm as a safeguard.
- A gun can still be shot away: that one went, the others and the ship stayed, on both ships.
- The scatter in height is BDArmory's own, so nothing measurable is left for wobble to explain. That the hits went up at three ranges and down at one is within chance; please don't read it as a gain from the joint.

**1. Fault of the test: shells beyond 2 km are given up at the muzzle**
- **Fact, from the code:** `Follow` ends a shell's path when `now.z <= sea`, with z measured straight up from the target. Kerbin is round: seen from the target, the sea lies lower by distance² / (2 x 600 km), which is 3 m at 2 km, 13 m at 4 km and 53 m at 8 km. A destroyer's muzzles stand lower than 13 m above the water, so from 4 km on every shell counts as "in the sea" in its first step, and its whole flight is calculated from that one step.
- **Why only the side is wrong:** that first step is measured in the target's own axes. If the target yaws a little, a shell 4 km away seems to drift sideways. Your rule, fed with made-up perfect shells, gives a mean of 40 m to the side at 4 km for a yaw of .002 radians a second (0.1 degrees), with the height right; all 85 shells are given up in the first tenth of the way. At 2 km none are. (`far_shells.py`)
- **The real hits agree:** at 4 km they lie 6 m from the middle with a scatter of 6 m, on a hull more than 100 m long. A true mean of -40 m would show there.
- **Not measured:** how fast the target really yawed. That part is our explanation, not a reading.
- **Cure:** compare with `sea - (now.x * now.x + now.y * now.y) / (2 * radius)`, radius from `t_.mainBody.Radius`. With it the made-up shells come out right at all three ranges. Keeping the axes fixed from the shot on would be a second safeguard.
- This explains all side, scatter and "astray" lines at 4 and 8 km, the Fubuki's included.

**2. Fault of the test: the camera still stands on the wrong side (-160 to -167 degrees), and the correction can't work**
- **Fact, from KSP's code (`FlightCamera`):** `SetMode` starts a slow change of the camera's frame, `FoRlerp` from 0 to 1 at `orientationSharpness`, .05 a second in the code, so about 20 s. As long as it runs, `LateUpdate` calls `SetCamCoordsFromPosition` in every picture, which overwrites `camHdg` with the camera's present place. Whatever `Shot` sets is lost.
- **Cure:** `FlightCamera.SetModeImmediate(FlightCamera.Modes.FREE)` instead of `SetMode`. Read in the code, not tried. It probably explains the wrong side in #18 as well, and the looks run of #22 in this same build may suffer from it too; that one is judged separately.

**Seen in the pictures**
All guns on both ships are turned to the target and smoke at the muzzle, and they sit straight on deck. In the hangar both ships look right. Flicker from above is noted again (2.4 and 3.4 % of the pixels, view 4); nothing of it shows in the still picture.

**Left open, small**
- At 2 km 5 of 85 shells count as astray, just inside the limit. The report doesn't say which ones.
- `staleTarget has null entry` came 14,659 times in KSP.log. It is BDArmory's false alarm, and the test rightly leaves it out.

**Next:** the joint needs no further run. Please correct the two points; the side figures at 4 and 8 km can then be checked along with any other ship run.

Pictures: `ship_guns_2000_Fletcher.jpg`, `ship_guns_4000_Fletcher.jpg`, `ship_guns_8000_Fletcher.jpg`, `ship_guns_4000_Fubuki.jpg`.
