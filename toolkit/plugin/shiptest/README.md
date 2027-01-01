# One part as a whole ship: trial in KSP (not part of the mod)
`GameData/KerbachShipTest` goes into the game's GameData together with KerbachShipTest.dll. To remove it, delete that one folder. Never put it in a release.

**Question:** can one part as large as a carrier (250 m, 36,960 t, sizes of the Essex class) float, drive, carry aircraft, take BDArmory's hits and sink in KSP? If not, the ship designer builds the hull from three to five sections.

| File | What |
|---|---|
| ShipForm.cs, Flooding.cs | The shape, and the water inside it. No calls into the game |
| TestShip.cs | The part's module. The water outside is the mod's own `KerbachWater`, from KerbachWater.dll |
| Drive.cs | Engines and propellers: power that builds up over a minute, astern turbines, less thrust when a propeller comes out of the water |
| ShipHits.cs | BDArmory's hits become holes; the part's hit points are filled up around every hit |
| parts.py | Writes ship.mu and ship330.mu from the shapes that tests/run.sh works out, and compares hull.cfg and hull330.cfg with them |
| tests/ | run.sh REPO: the ship on a simulated sea, without KSP, about a minute. compile.sh REPO: compiles everything against the empty stand-ins in stubs/; never use what comes out |
| ../qa/ShipTests.cs, ../qa/run_naval.cfg | Three tests for KerbachQA |
| ../qa/run_ship_speed.cfg | The propulsion trial |

## To run it
1. `build.sh MANAGED BDARMORY_DLL HARMONY_DLL OUTDIR`, then `../qa/build.sh MANAGED OUTDIR`.
2. Put GameData/KerbachShipTest with KerbachShipTest.dll into the game's GameData, and KerbachQA.dll where it always goes.
3. Set `craft` in ../qa/run_naval.cfg to a small aircraft with working wheels, run it as the QA README describes, and keep the pictures, the log and report.json.
4. Delete the folder KerbachShipTest from the game.

## What the three tests ask
- **ship floats**: lies still on its draft, no list, no jitter; pictures a second; full power for 4 minutes; rudder.
- **ship deck**: an aircraft stays put on the deck at rest and under way, and lands at 25 m/s over the deck with its brakes on.
- **ship hits**: two Mark 13 torpedo warheads, set off at the hull through BDArmory, open holes at the right place and the part survives; then five torpedoes to port must sink it. Outside KSP that takes about 150 s at 60 times flooding speed.

## Second question: real speed from real power
**Does a hull reach a real ship's speed with a real ship's power, also at 330 m?** `docs/PLAN.md` asks for 10 %. Two hulls: 250 m, 36,960 t, 150,000 hp as Essex, and 330 m, 97,000 t, 280,000 hp, which is no real ship; Forrestal made 34 knots with that power at 82,000 t.

To run it:
1. `../shapes/build.sh MANAGED OUT` now makes **KerbachWater.dll and KerbachShapes.dll**. Both go into GameData/KerbachEngineering/Plugins together. The old KerbachShapes.dll beside the new KerbachWater.dll would give KSP the same module twice.
2. `build.sh MANAGED BDARMORY_DLL HARMONY_DLL OUT`, with the same OUT; then the plugin and GameData/KerbachShipTest into the game, and `../qa/build.sh`.
3. In ../qa/run_ship_speed.cfg set the floats' craft as in the last run of that test, then run it.

| | Without KSP | Passed in KSP when |
| --- | --- | --- |
| Draft | 8.57 m and 11.94 m | within 0.1 m |
| 250 m, full power | 16.8 m/s, 32.7 knots | 16.0 to 17.6 m/s. Essex: 31.4 knots by the US Navy's tables, 33 in books |
| 330 m, full power | 16.5 m/s, 32.1 knots | 15.7 to 17.3 m/s. 33 knots are assumed for a real one |
| A quarter of the power | 11.4 and 11.7 m/s | not run |
| Full astern from full speed | stops after 176 s and 1,780 m; 223 s and 2,120 m | she stops within 500 s. No real figure found |
| Rudder hard over | circles of 1,900 and 2,800 m | turns to starboard. **Too wide**: the ship designer shows 750 m for Essex. Belongs to the stability trial |

What only KSP can show: that it loads the two plugins in the right order, that the floats still swim, KSP's own air drag on such a hull, and that 330 m and 97,000 t stay calm.

## Tested so far (1 January 2027)
**First run in KSP 1.12.5 with BDArmory Plus 1.13.1.0: one part works as a whole ship.** It floated level and still, drove at 15 m/s, turned, carried an aircraft that parked and landed on it, took two torpedo warheads and sank after five more. 99 pictures a second at full game speed; the ship's own code took 0.006 ms a step.
- `ship deck` and `ship hits` passed.
- `ship floats` failed on one point: she lay 1.35 m too deep, because BDArmory added 6,169 t of armor by the size of the part's box.

**Second run: passed.** 36,960 t exactly, holes beside the charges, 8,008 t of water and 3.3 degrees after two warheads, under 136 s after five more torpedoes. Parking and landing were not repeated. Flooding ran 30 and 60 times faster than real in both runs.

**Why she lay 0.14 m deeper than designed:** the sea on Kerbin seems to weigh 1.0 t/m3 (`oceanDensity`), the real one 1.025. With 1.0 the simulation gives 8.57 m (KSP 8.54) and sinks her in 135 s (KSP 136). The ship now works out its draft from the planet's own figure, and the speed test writes that figure down.

Outside KSP: floating, driving, turning and four kinds of damage on the simulated sea; the nearest point; the model file; that the sources compile against empty stand-ins for KSP and BDArmory.

## Look here first if a test fails
- If the floats or ships lie dead in the water, look in KSP.log for KerbachWater: both plugins name it in a KSPAssemblyDependency, which should make KSP load it first. That is read from how other mods do it, not tried.
- The collision shapes stand out past the drawn hull by up to 1 m near the ends, because KSP makes each of the ten pieces convex.
- The part's box for KSP's own water and air is 250 m long. KerbachWater takes KSP's water back; air drag was not looked at.
- Holes and water are not saved with the game.
- To change a hull: ShipForm.cs, then tests/run.sh, the figures it prints into hull.cfg or hull330.cfg, and parts.py.
