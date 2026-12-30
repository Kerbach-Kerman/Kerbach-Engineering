# Armor by side and tracks (two trials for the tank designer, not part of the mod)
`GameData/KerbachTankTest` here goes into the game's GameData together with KerbachTankTest.dll (from build.sh). To remove it, delete that one folder. Never put it in a release.

- `kerbachTest_platebox`: 2 m box, six sides with six plates (front red 200 mm, rear blue 20, right green 40, left yellow 80, top white 10, bottom black 120). `FaceArmor.cs`: before BDArmory works out a hit, the thickness and weight of the plate that was hit stand in its HitpointTracker; afterwards what is left goes back to that plate. The side is found from the direction of the surface. "Armor by side" in the part's menu switches it off.
- `kerbachTest_hull` (14 t) and `kerbachTest_track` (2 t each, a mirrored pair at the hull's sides): W, S, A, D and the brakes. `TrackDrive.cs` holds the sums, `TestTrack.cs` the rays and forces, `parts.py` writes the models.
- The tests: `type = tank armor` and `type = tank tracks` in ../qa, ready in ../qa/run_tanks.cfg.
- `build.sh MANAGED BDARMORY_DLL HARMONY_DLL OUTDIR` first drives a 20 t block outside KSP and checks that the wrapped methods exist in BDArmory with the parameters used.

Read in the code of KSP 1.12.5 and BDArmory 1.13.1.0, confirmed in KSP for the tracks and for the thickness by side (the ground pilot stood with the brakes on for some 15 s before it set off; probably BDArmory brakes at the smallest speed backwards and the track then holds its spot):
- KSP ties a craft that stands still to the ground (Vessel.AddRBAnchor), except one that touches it with a module named in Vessel.VesselAnchorExceptions. Each new vessel makes that list anew, so the track adds its name whenever it is missing.
- "Landed" is Part.GroundContact plus Vessel.GroundContacts and checkLanded(); a hull that touches and leaves the ground clears it, so the track looks every step.
- Gravity grows over some 16 steps after loading (Vessel.gravityMultiplier); springs must grow with it or the craft jumps.
- A shell that leaves a part again is a second hit, on the far side: with armor by side it meets that side's plate.
- A part's weight of armor (totalArmorQty) must be that of the plate too, or a plate wears down by the wrong share.
- NEVER put "armor" in a part's name: BDArmory (ProjectileUtils.IsArmorPart) then takes it for a plain armor panel, whose hit points are only what is left of its armor (100 at most), and shells that go through cost it nothing. Seen in KSP: the box was first called kerbachTest_armorbox.
- Not covered: a blast that reaches another part through the box (ExplosionFx.IsInLineOfSight), lasers and EMP take the mean of all plates.
