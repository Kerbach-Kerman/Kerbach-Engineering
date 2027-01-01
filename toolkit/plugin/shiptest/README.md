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

## Tested so far (1 January 2027)
**First run in KSP 1.12.5 with BDArmory Plus 1.13.1.0: one part works as a whole ship.** It floated level and still, drove at 15 m/s, turned, carried an aircraft that parked and landed on it, took two torpedo warheads and sank after five more. 99 pictures a second at full game speed; the ship's own code took 0.006 ms a step.
- `ship deck` and `ship hits` passed.
- `ship floats` failed on one point: she lay 1.35 m too deep, because BDArmory added 6,169 t of armor by the size of the part's box.

**Corrected since, not yet run in KSP:** that armor weight is taken off again in `GetModuleMass`; a hole now lies at the nearest point of the hull to the explosion, not on BDArmory's line to the part's middle; the tests check the weight and take pictures of the capsizing. Flooding ran 30 and 60 times faster than real in that run.

Outside KSP: floating, driving, turning and four kinds of damage on the simulated sea; the nearest point; the model file; that the sources compile against empty stand-ins for KSP and BDArmory.

## Look here first if a test fails
- KSP loads plugins by folder name, so KerbachEngineering comes before KerbachShipTest, which needs its KerbachShapes.dll.
- The collision shapes stand out past the drawn hull by up to 1 m near the ends, because KSP makes each of the ten pieces convex.
- The part's box for KSP's own water and air is 250 m long. KerbachWater takes KSP's water back; air drag was not looked at.
- The real ship made 17 m/s. Ours is slower because the wave drag in WaterFigures.cs is an estimate for short hulls.
- Holes and water are not saved with the game.
- The hull is 250 m long. docs/PLAN.md asks for about 330 m: if this one passes, lengthen it in ShipForm.cs, run tests/run.sh and parts.py, and run the tests again.
