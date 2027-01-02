# One part as a whole ship: trial in KSP (not part of the mod)
`GameData/KerbachShipTest` goes into the game's GameData together with KerbachShipTest.dll. To remove it, delete that one folder. Never put it in a release.

**Question:** can one part as large as a carrier (250 m, 36,960 t, sizes of the Essex class) float, drive, carry aircraft, take BDArmory's hits and sink in KSP? If not, the ship designer builds the hull from three to five sections.

| File | What |
|---|---|
| ShipForm.cs, Flooding.cs | The shape, and the water inside it. No calls into the game |
| TestShip.cs | The part's module. The water outside is the mod's own `KerbachWater`, from KerbachWater.dll |
| Drive.cs | Engines and propellers: power that builds up over a minute, astern turbines, less thrust when a propeller comes out of the water |
| ShipHits.cs | BDArmory's hits become holes; the part's hit points are filled up around every hit |
| Loads.cs | The stability trial: weight and centre of mass of five loads as the ship designer gives them, and what it says of each |
| Parking.cs, Lashing.cs | Lashes down what stands on deck with its brakes on. Lashing.cs is the part without calls into the game |
| Hangar.cs, Stow.cs | The hangar trial: takes an aircraft below deck and brings it back. Stow.cs is the part without calls into the game |
| Burning.cs, Fire.cs | The fire trial: which bomb struck, the ship's own hit points, and a fire that takes them. Fire.cs is the part without calls into the game |
| parts.py | Writes the four models from the shapes that tests/run.sh works out, and compares the four hull .cfg files with them |
| tests/ | run.sh REPO: the ship on a simulated sea, without KSP, about two minutes. compile.sh REPO: compiles everything against the empty stand-ins in stubs/; never use what comes out |
| ../qa/ShipTests.cs, ../qa/run_naval.cfg | Three tests for KerbachQA |
| ../qa/run_ship_speed.cfg, ../qa/run_ship_stability.cfg, ../qa/run_ship_stowing.cfg, ../qa/run_ship_burning.cfg | The propulsion, stability, hangar and fire trials |

## To run it
1. `build.sh MANAGED BDARMORY_DLL HARMONY_DLL OUTDIR`, then `../qa/build.sh MANAGED OUTDIR`.
2. Put GameData/KerbachShipTest with KerbachShipTest.dll into the game's GameData, and KerbachQA.dll where it always goes.
3. Set `craft` in ../qa/run_naval.cfg to a small aircraft with working wheels, run it as the QA README describes, and keep the pictures, the log and report.json.
4. Delete the folder KerbachShipTest from the game.

## What the three tests ask
- **ship floats**: lies still on its draft, no list, no jitter; pictures a second; full power for 4 minutes; rudder.
- **ship deck**: an aircraft stays put on the deck at rest and under way, and lands at 25 m/s over the deck with its brakes on.
- **ship hits**: two Mark 13 torpedo warheads, set off at the hull through BDArmory, open holes at the right place and the part survives; then five torpedoes to port must sink it. Outside KSP that takes 135 s at 60 times flooding speed.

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
| Rudder hard over | turned about after 700 and 1,040 m. In the version of this trial's own pull request circles of 1,900 and 2,800 m, far too wide | turns to starboard |

**Passed in KSP (1 January 2027), 7 of 7.** Top speed 16.76 and 16.45 m/s, stopped after 176 s and 1,770 m, 223 s and 2,110 m, draft 8.53 and 11.89 m. The sea weighs 1.000 t/m3. Air takes about 1 % of the thrust. 100 pictures a second, trim within 0.01 degrees. An aircraft landed on the 330 m hull; the floats swim as before.

What only KSP could show: that it loads the two plugins in the right order, that the floats still swim, KSP's own air drag on such a hull, and that 330 m and 97,000 t stay calm.

## Third question: steadiness from the editor
**Does the same hull with more beam, ballast or heavy turrets lean and roll as the ship designer's window says?** Two hulls, 28.3 and 32.3 m wide, 250 m long, watertight up to the hangar deck 19 m over the keel. One part each; a load changes its weight and its centre of mass (`part.CoMOffset`), as the designer will do it. Weights and centres of mass are copied from the window into Loads.cs.

To run it: build as for the second question, then run ../qa/run_ship_stability.cfg (about an hour). The test leans her 2 degrees by a known moment, lets go and times the rolls, does that for every load, then turns hard to starboard at full speed with every load, and last gives her the load that should roll her over.

| Load | Metacentric height: window | her shape, without KSP | Most lean in a turn: window | without KSP | Roll, there and back |
| --- | --- | --- | --- | --- | --- |
| Essex, 42,003 t | 1.10 m | 1.08 m | 11.2° | 7.1° | 26 s |
| 4 m wider, 47,257 t | 3.23 m | 3.07 m | 4.0° | 2.8° | 17 s |
| Ballast, 47,282 t | 1.92 m | 1.88 m | 4.6° | 2.9° | 19 s |
| 4 twin 203 mm beside the island, 43,462 t | 0.46 m | 0.45 m | 26.7° | 13.2° | 44 s |
| 2 triple 356 mm beside the island, 49,833 t | -0.97 m | -1.03 m | rolls over | rolls over | |

Passed in KSP when the metacentric height is within 0.25 m of the window, the most lean in the turn within 20 % (or 1 degree) of the column "without KSP", the Essex turns about in 700 m within 15 %, and the last load rolls her over. Roll times are written down only: the window gives none, and KSP works out the turning inertia from the collision shapes.

**What this already shows**
- The window's metacentric height holds: five loads, all within 0.2 m. The hull needed V-shaped ends for it (`vee` in ShipForm.cs, 1.74, chosen so that the Essex gets the window's 1.10 m; the other four loads then follow by themselves).
- **The window's lean in a turn is too much**, by a third to a half. It takes 70 % of full speed on the steady circle; here she slows to half. With 56 % the window would give 7.2, 2.6, 2.9 and 17.8 degrees. To be changed there when KSP agrees.
- Turning: a hull is pushed harder at the bow than at the stern and wants to turn broadside. That was missing and is in `ShipFigures.Steering` now, with the propellers' jet on the rudder (`Wash`). Three figures are set so that the Essex turns about in the 700 m at 30 knots that are given for her: `SideDrag`, `RudderMost`, `Straight`. The 330 m hull has no real figure to compare with.

**Passed in KSP (1 January 2027).** One build with the other trials, KSP 1.12.5, BDArmory Plus 1.13.1.0:

| Load | Metacentric height | Most lean in a turn | Roll | Turned about after |
| --- | --- | --- | --- | --- |
| Essex | 1.08 m | 6.9° | 23 s | 759 m |
| 4 m wider | 3.07 m | 2.8° | 13 s | 715 m |
| Ballast | 1.88 m | 2.9° | 16 s | 779 m |
| 4 twin 203 mm | 0.46 m | 12.9° | 40 s | 785 m |
| 2 triple 356 mm | | past 45° after 81 s | | |

The window's lean is corrected accordingly in pull request 4: 56 % of full speed on the circle, and sides that push back harder the further she leans. It now gives 6.9, 2.6, 2.9 and 12.9 degrees. Rolls are 10 to 25 % quicker than in the simulation, so KSP gives her less turning inertia than the 0.44 of the beam assumed there. The test read that inertia as 0.00, probably because it asked while she was still held; it asks later now, and that was not run again.

What only KSP could show: that a moved centre of mass and a changed weight reach KSP's physics, its turning inertia, and that she rolls over without the game breaking.

## Fourth question: an aircraft below deck and back
**Can an aircraft be taken out of the world and come back whole onto a deck that moves, turns and leans?** Below deck it is then only lines in the ship's saved data, which cost no parts and no physics.

How it works (`KerbachTestHangar` on the 28.3 m stability hull):
1. **Take.** The aircraft stands still on deck and fits the lift and the hangar. KSP writes it down as for a saved game. The kerbals leave their seats and stay marked as on duty, so that they don't count as killed and can't board another craft. Then it goes, and the ship gets its weight.
2. **Bring.** KSP makes the craft 60 m above the deck, where nothing is in the way. Once KSP has hold of it, it is set on its place as it stood before, 3 cm up, at the speed and turn of the deck there, held for half a second, and let go with its brakes on. If anything goes wrong before that, it stays below.

To run it: build as for the third question, set `craft` in ../qa/run_ship_stowing.cfg, run it (about 15 minutes). The aircraft first loses a third of its fuel and shells, and one part 40 % of its hit points. It goes below and comes back five times while she turns hard, then once over a quicksave and quickload.

Passed in KSP when, every time
- parts, fuel, shells, hit points, team and crew are as before (within a thousandth)
- it rises or sinks less than 0.3 m when let go, then slides less than 0.3 m in 20 s, and loses no part
- while it is below, the ship weighs more by its weight, the world holds one craft less, and its pilot counts as on duty
- after the quickload it is still below and comes back

**First run in KSP (1 January 2027): failed before the hangar was reached.** At rest the Spitfire didn't move, but with its brakes on it slid 30 m in five minutes while the ship went to 16 m/s. Why is not known for sure: probably a wheel's grip in the game grows with its slip, so any steady push makes it creep. Real carriers chock and lash their aircraft, and now ours does: `KerbachTestParking` holds every craft that has stood still on deck for a second with its brakes on. Brakes off frees it; a push of more than 6 m/s2 tears it loose. Outside KSP a lashed aircraft moves 3 cm where a loose one creeps 34 m. In the next run more than 0.3 m of sliding while lashed fails, but only at the end, so that the hangar is tried in any case. The test also leaves it loose for a minute and writes down where it creeps.

**Third run (1 January 2027): the question is answered with yes.** Five times below and back while she turned with up to 6.8 degrees of list, and once after a quickload: on the deck it sank 0.05 m at most, and all 45 figures were as before, damage included. Lashed it moved 0.02 m at steady speed, loose 13 m in a minute. The test still counts as failed: while she gained speed it read 0.34 m, over the limit of 0.3. Of that, 0.32 m is what she runs in one physics step, and the test read the two positions one step apart, probably. It now takes both from physics at the same moment. That correction hasn't run in KSP.

Without KSP: what is written down reads back the same, also on a PC that writes 1,5 for 1.5; a tail-wheel aircraft that stood askew on a leaning deck comes back at the same height and tilt, nose ahead; what is too large, tall or heavy is refused; the comparison finds changes. In the hard turn the deck's slope and the turn together pull at a parked aircraft like a slope of about 10 degrees.

**The rest of it, making and removing craft, is KSP's own and was not run at all.** Look here first if it fails:
- `teamString` (BDArmory's weapon manager) and `skipGroundPositioning` (KSP's saved craft) are the right names, checked in the real libraries; what they do here was not run.
- The aircraft's weight sits at the ship's centre of mass, not in the hangar. At 3 t in 42,000 that can't be seen; with 90 aircraft it will matter.
- Lift and hangar sizes are those of an Essex, about, and estimates. Folded wings don't exist in KSP craft.
- Not tried: a craft with docking ports or BDArmory bombs on racks, two aircraft at once, a full hangar.

## Fifth question: two kinds of bomb, and a fire
**Does the ship know an armor-piercing bomb from a high-explosive one, and can a fire take her hit points bit by bit without BDArmory destroying the one part?**

- **Which bomb.** BDArmory keeps the exploding part, or the weapon's name, with each explosion. From either the ship finds the bomb's .cfg. A line `kerbachPierces = mm` there decides; none of our bombs has one yet. Without it the weight does: a bomb of 100 kg or more with less than 23 % explosive in its own .cfg was made to pierce armor. Anything unknown counts as high-explosive.
- **Hit points.** The ship has her own, 30,800 as the designer's Essex. BDArmory's are filled up before each hit and set to the same share after it, never under 1 %, so the part can't be destroyed. At nothing she is burnt out: no engines, no pumps, a drifting wreck.
- **Fire.** The window's rule: fuel and aircraft feed it, crew and pumps fight it. It runs at the speed of the flooding, 30 times real. Flames and smoke are not drawn yet, and stored aircraft are only counted as lost, not taken from the hangar.

To run it: build as for the third question, then run ../qa/run_ship_burning.cfg (about 10 minutes). Two bombs are dropped from 40 m, two set off on deck, two minutes of fire, she burns out, and one more bomb hits the wreck.

| Bomb | Taken for | Bursts in the | Hit points | Fire |
| --- | --- | --- | --- | --- |
| 500 lb GP, dropped 80 m ahead | high-explosive | hangar | 444 | .19 |
| Type 99 No. 80, dropped 80 m astern | armor-piercing | hull | 737 | .04 |
| AN-M65 on deck 30 m ahead | high-explosive | hangar | 1,231 | .52 |
| Type 99 No. 80 on deck 30 m astern | armor-piercing | hull | 737 | .04 |

Passed in KSP when each bomb is recognized by name and kind and counted once, the fire takes hit points all the time, BDArmory's bar follows within half a percent, and the part is still there 90 s after burning out and after one more bomb. The figures in the table are to compare, not to pass.

**First run in KSP (1 January 2027): failed, mostly through the test.** Recognizing a bomb by its part works, and BDArmory's bar followed her hit points. The two dropped bombs never burst: without a weapon manager BDArmory gives them no team, and the warhead fails on its name. The two set off on deck burst with 1 kg of TNT, the default of BDArmory's spawner, instead of their own charge. So the AN-M65 was taken for armor-piercing and no fire started. Now the test gives dropped bombs a team and puts the charge right, and the ship goes by the charge in the bomb's .cfg, not by the size of the blast.

**Third run (1 January 2027): passed.** All five bombs known by name and kind and counted once. With a fire of .71 after four bombs she lost 4,127 hit points in two minutes, and BDArmory's bar followed. Burnt out, and hit by one more bomb, the part was still there. The second run had lost the wreck to that bomb: the bar was set back to 1 % before BDArmory took its own damage; now it is set after. Still open: bombs made by BDArmory's spawner carry 1 kg, and the test sets them right.

Without KSP: all 21 bombs of the mod are told apart by weight. That caught two small fragmentation bombs taken for armor-piercing, which is why there is a limit of 100 kg. Four fires run as in the window within 0.2 % of the hit points after four hours.

Look here first if it fails:
- `ExplosivePart` and `SourceWeaponName` were read in BDArmory's published source, which may differ from the installed version. The report says how each bomb was known; "nothing" gives the name BDArmory used.
- `FireMissile` is called without a weapon manager. If the bomb doesn't fall or doesn't burst, that is the test's fault, not the ship's.
- All bomb figures are guesses, here and in the window. The window knows only 500 kg; other sizes follow from the charge.

## Tested so far (1 January 2027)
**First run in KSP 1.12.5 with BDArmory Plus 1.13.1.0: one part works as a whole ship.** It floated level and still, drove at 15 m/s, turned, carried an aircraft that parked and landed on it, took two torpedo warheads and sank after five more. 99 pictures a second at full game speed; the ship's own code took 0.006 ms a step.
- `ship deck` and `ship hits` passed.
- `ship floats` failed on one point: she lay 1.35 m too deep, because BDArmory added 6,169 t of armor by the size of the part's box.

**Second run: passed.** 36,960 t exactly, holes beside the charges, 8,008 t of water and 3.3 degrees after two warheads, under 136 s after five more torpedoes. Parking and landing were not repeated. Flooding ran 30 and 60 times faster than real in both runs.

**Why she lay 0.14 m deeper than designed:** the sea on Kerbin seems to weigh 1.0 t/m3 (`oceanDensity`), the real one 1.025. With 1.0 the simulation gives 8.57 m (KSP 8.54) and sinks her in 135 s (KSP 136). The ship now works out its draft from the planet's own figure, and the speed test writes that figure down.

Outside KSP: floating, driving, turning and four kinds of damage on the simulated sea; the nearest point; the model file; that the sources compile against empty stand-ins for KSP and BDArmory.

## Look here first if a test fails
- If the floats or ships lie dead in the water, look in KSP.log for KerbachWater: both plugins name it in a KSPAssemblyDependency, which should make KSP load it first. That is read from how other mods do it, not tried.
- The collision shapes stand out past the drawn hull by up to 1 m near the ends, 2.4 m on the two stability hulls, because KSP makes each of the ten pieces convex.
- The part's box for KSP's own water and air is 250 m long. KerbachWater takes KSP's water back; air drag was not looked at.
- Holes and water are not saved with the game.
- To change a hull: ShipForm.cs, then tests/run.sh, the figures it prints into hull.cfg or hull330.cfg, and parts.py.
