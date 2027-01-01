# One part as a whole ship: trial in KSP (not part of the mod)
`GameData/KerbachShipTest` goes into the game's GameData together with KerbachShipTest.dll. To remove it, delete that one folder. Never put it in a release.

**Question:** can one part as large as a carrier (250 m, 36,960 t, sizes of the Essex class) float, drive, carry aircraft, take BDArmory's hits and sink in KSP? If not, the ship designer builds the hull from three to five sections.

| File | What |
|---|---|
| ShipForm.cs, Flooding.cs | The shape, and the water inside it. No calls into the game |
| TestShip.cs | The part's module. The water outside is the mod's own `KerbachWater`, unchanged, from KerbachShapes.dll |
| ShipHits.cs | BDArmory's hits become holes; the part's hit points are filled up around every hit |
| parts.py | Writes ship.mu from the shape that tests/run.sh works out, and compares hull.cfg with it |
| tests/ | run.sh REPO: the ship on a simulated sea, without KSP, under half a minute. stubs/ only lets a compiler read the sources where KSP's libraries are missing; never build the real .dll with it |
| ../qa/ShipTests.cs, ../qa/run_naval.cfg | Three tests for KerbachQA |

## To run it
1. `build.sh MANAGED BDARMORY_DLL HARMONY_DLL OUTDIR`, then `../qa/build.sh MANAGED OUTDIR`.
2. Put GameData/KerbachShipTest with KerbachShipTest.dll into the game's GameData, and KerbachQA.dll where it always goes.
3. Set `craft` in ../qa/run_naval.cfg to a small aircraft with working wheels, run it as the QA README describes, and keep the pictures, the log and report.json.
4. Delete the folder KerbachShipTest from the game.

## What the three tests ask
- **ship floats**: lies still on its draft, no list, no jitter; pictures a second; full power for 4 minutes; rudder.
- **ship deck**: an aircraft stays put on the deck at rest and under way, and lands at 25 m/s over the deck with its brakes on.
- **ship hits**: two Mark 13 torpedo warheads, set off at the hull through BDArmory, open holes at the right place and the part survives; then five torpedoes to port must sink it. Outside KSP that takes about 150 s at 60 times flooding speed.

## Tested so far (1 January 2027), all outside KSP
Floating, driving (15.6 m/s at full power), turning and four kinds of damage on the simulated sea; the model file; that the sources compile against empty stand-ins for KSP and BDArmory; that Harmony accepts the wrappers. **Nothing has run in KSP.**

## Not certain, look here first if a test fails
- Names read from BDArmory without having seen its code: `Power` and `Position` of ExplosionFx, and the method that sets off BDExplosivePart (`DetonateIfPossible`). The log and the report say so if one is missing.
- KSP loads plugins by folder name, so KerbachEngineering comes before KerbachShipTest, which needs its KerbachShapes.dll.
- The collision shapes stand out past the drawn hull by up to 1 m near the ends, because KSP makes each of the ten pieces convex.
- The part's box for KSP's own water and air is 250 m long. KerbachWater takes KSP's water back; air drag was not looked at.
- The real ship made 17 m/s. Ours is slower because the wave drag in WaterFigures.cs is an estimate for short hulls.
- Holes and water are not saved with the game.
- The hull is 250 m long. docs/PLAN.md asks for about 330 m: if this one passes, lengthen it in ShipForm.cs, run tests/run.sh and parts.py, and run the tests again.
