# A destroyer's main guns fire, first run in KSP

**Result of the guns run: 1 of 3 tests passed. The guns work and hit. Two of the six failure lines are faults of the test and two are a false alarm of BDArmory's; the other two are real misses, mostly explained by where BDArmory aims. The mounts also wobble: the joint between ship and gun must become rigid.**

Built at `eb6a5b5`, all plugins from that commit. KSP 1.12.5, 2027-01-01, 8:44 to 8:53 PM Pacific. Report, pictures and the estimate used below: `docs/naval/tests/2027-01-01-ship-guns` on branch `claude/project-thread-fsqd2t`.

| | Fletcher 2 km | Fletcher 4 km | Fletcher 8 km | Fubuki 4 km |
| --- | --- | --- | --- | --- |
| First shot after | 3 s | 3 s | 3 s | 17 s |
| Shells from the magazine | 85 | 85 | 85 | 42 |
| Shells seen by the test | 85 | 125 | 566 | 42 |
| "Struck" in the report | 52 | 37 | 35 | 18 |
| **Shells that really hit** ("Shot" lines in KSP.log) | **23** | **16** | **14** | **9** |
| Middle shell off her hull (allowed) | 67 m (30) | 58 m (60), not valid | 1674 m (120), not valid | 88 m (60) |

**Passed (fact):** guns on deck in the hangar, one gun less, weights, prices, undo, save and load; every gun fires, none hits her own ship, none passes its limits; she floats as designed; burnt out she falls silent; nothing exploded or broke off. Seen in the pictures: the right number of guns on each ship, all turned to the target, smoke at the muzzles, Arctic camouflage on the guns too. `gunRange`, `guardRange` and all four pilot names exist in BDArmory; the 9,000 and 16,000 m arrived.

**1. Required by the User: an extremely rigid joint between ship and gun**
- **Fact:** the User watched the run and saw the mounts wobble. The test doesn't measure it: it checks the lean only in the hangar.
- **Fact, from KSP's code (`PartJoint`):** a part on the surface gets an angular spring of 1500 x 0.8 x (node size + 1), with a damper of 0. Your `node_attach` has size 0, so 1,200 for a mount of 18 or 34 t. BDArmory pushes at the muzzle with speed x shell weight x 1.4 x 0.75 (its default `RECOIL_FACTOR`), about 21 kN s a shot. Our rough estimate is a swing of several degrees, and firing abeam it goes straight into the elevation.
- **Our reading:** wobble can be part of the misses, but is probably not the main cause at the moment of firing. The hits match BDArmory's own spread without any wobble (23, 16, 14, 9 against 24, 18, 11, 8 expected). More than about 0.1 degrees of extra scatter would have cost clearly more hits. What it may explain is the rest in point 2.
- **Suggestion:** KSP reads a tenth value of `node_attach` as "rigid", which locks all six directions: `0.0, 0.0, 0.0, 0.0, -1.0, 0.0, 0, 1, 1, 1` (the 1 in eighth place is what a surface node has by default). Not tried. A larger node size alone only stiffens the spring and leaves it undamped. Please check that a gun can still be shot away.
- **Please measure it in the test:** the gun's lean against the hull in every physics step, its largest value and its value at each shot. Suggested pass mark: 0.05 degrees at the shot (1.7 m at 2 km).

**2. The middle shell, 67 m at 2 km and 88 m at 4 km: real, but a poor measure of aim**
- **Fact, from the code:** BDArmory aims at the target's centre of mass. On your V class that is 3.09 m over the keel, and she draws 3.3 to 3.4 m: **it aims about 0.3 m under water.** Shells have no air resistance on their way, in the aim or in flight, so that isn't a cause. `maxDeviation` 0.2 means 0.1 degrees of scatter each way, 3.5 m at 2 km.
- **Estimate:** at 2 km a shell falls at about 1 degree, so one that is 1 m low drops into the sea nearly 60 m short. About half of all shells must fall short, however good the gun is. With BDArmory's spread alone we get a middle of 13 m at 2 km (3 to 52 m in nine of ten runs) and 16 m for the Fubuki (6 to 95 m). The Fubuki's 88 m is still within chance. The Fletcher's 67 m is not quite: it fits a mean aim about 1 m lower, 0.03 degrees. Wobble could do that; not proven.
- **Suggestion:** judge height and side separately where the shell's path crosses the upright plane through the target, and take the mean and the scatter of each. Distance to the hull punishes flat fire.

**3. Faults of the test**
- **Shells counted again:** BDArmory sets the age of every bullet older than 5 s back by 1 s, for its smoke trail. `age < f.age` takes that for a new shell. It fits all four numbers: no flight over 5 s at 2 km and for the Fubuki, some at 4 km, about six or seven counts a shell at 8 km. The 1674 m is simply how far a shell still has to go after 8 s. The Fletcher's middle at 4 and 8 km is therefore unknown, her pass at 4 km included. Cure, as in `TurretDesignTests.Fresh`: new only if `age < before && age < .5f`.
- **Hits counted about twice:** `Strikes` holds the shot and its explosion, and also bursts in the sea up to 42 m away. Count `Kind == "Shot"`. The marks of 3, 1, 0 and 1 hits are met all the same.

**4. `staleTarget has null entry`: a false alarm of BDArmory's**
`ModuleWeapon.CheckAIAutofire` writes this error whenever a gun on land or water is about to fire at a target on land or water that it sees *well*; only a stale target takes the other branch. It doesn't stop the gun. It came 14,547 times here. Please leave this one line out in `LogProblems`.

**Smaller things**
- The ship's damage code takes each shell's burst for an unknown bomb ("known by nothing", 97 hit points, in the machinery). If shells should count by caliber, they need a case of their own.
- The test notes flicker from above on all four ships (0.7 to 3.4 % of the pixels). Nothing of it can be seen in the still pictures.

**Next run (who: you build, we run):** rigid joint, lean measured, shells and hits counted right, height and side judged apart. The hangar test needn't be repeated in full, only one ship, because the joint changes. The hit marks left over from #18 can go along.

Result also as a review on pull request 20. `report.json` is the test plugin's own report. `shell_scatter.py` is the estimate. Pictures are cut out and made smaller.
