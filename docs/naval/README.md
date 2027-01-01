# Naval assets: starter brief

For anyone starting on ships, and their Claude. It covers naval work only; for every other kind of part start with `toolkit/README.md` and the skill `kerbach-build-part`. The mod's rules, decisions and lessons are in `docs/PRIMER.md`. Where ships stand in the whole mod is in `docs/PLAN.md`.

Built so far: seaplane floats, small boat hulls, and a ship designer for carriers, destroyers and submarines (`toolkit/guide/ships.md`), checked outside KSP. What comes first, how large ships get and how they should sink was decided on 31 December 2026, see below.

## Start
The repository brings four skills along in `.claude/skills/`: `kerbach-build-ship` (start with it for any ship), `kerbach-build-part`, `kerbach-designer-window`, `kerbach-ksp-test`. If Claude doesn't list them, tell it to read the `SKILL.md` files there.
Read this page, `toolkit/plugin/water/README.md` and the scope page `docs/research/ship-designer-scope.md` and `toolkit/guide/ships.md`. Show a design before building a new kind of ship.

## The direction (decided by the mod's owner)
- One base part with a designer window, real examples as presets, not a long list of single parts. Naval systems use the same window and drawing as engines, guns and tanks.
- The seaplane float was the first work with water, meant to prepare for boats and submarines.
- Real sizes, weights and speeds.
- Everything fits the strategy mod Kerbals of Iron: fixed names, tags, costs in proportion, options that research can lock.
- **Carriers come first.**
- **Sizes go up to super battleships and early supercarriers**, at real size.
- **Realistic sinking is the goal.** One hull part, if it can do that; find this out first. Otherwise a hull in resizable sections, generated from one base part as the tank designer adds its turret and tracks.
- **The role tag for ships is `ke_ship`.** No script knows it yet.
- Weapons end at the level of the Azon guided bomb. Of surface-to-air missiles only the earliest, such as Wasserfall and Lark; the Bloodhound is too modern.

## What exists already
| Need | Have | Where |
| --- | --- | --- |
| Floating, planing, drag, a rudder | Water physics for any closed hull shape | `toolkit/plugin/water/README.md` |
| A hull | Procedural float with boat hulls, up to 30 m long and 6 m wide | "How floats work" in `toolkit/plugin/shapes/README.md` |
| Whole ships in one part | Carriers, destroyers and submarines | `toolkit/guide/ships.md` |
| The designer window | Shared window, drawing, undo, research locks | `toolkit/plugin/designer/`, skill `kerbach-designer-window` |
| Several parts from one design, armor by side | The tank designer | `toolkit/guide/tanks.md` |
| Guns and turrets | Gun and turret designer, for aircraft and tanks; no naval guns | `toolkit/guide/guns.md` |
| Torpedoes | Three dropped from aircraft; none from a tube | `toolkit/guide/stores.md` |
| Radars | Ground and aircraft sets | `toolkit/guide/stores.md` |

The floats passed one automatic run in KSP on 31 December 2026: afloat at the right depth, steering, takeoff, landing. Frame time wasn't measured.

## Not there yet
- Waves on the sea, spray, a wake to see.
- Propellers that turn and can be heard. The thrust is there and worked in KSP.
- Diving in KSP: submarines dive only in the simulation so far. Flooding and sinking worked in KSP with a plain hull.
- Hulls longer than 30 m. One part of 250 m has floated, driven, carried aircraft and sunk in KSP, and one of 330 m has steamed at full game speed (`toolkit/plugin/shiptest/README.md`).
- Getting onto the water: KSP launches only from the runway and the pad. Vessel Mover or KSP's own set-position cheat does it.
- The role `ke_ship` in the code. `strategy_tags.py` doesn't know it yet, and the parts tab would list a hull as an airframe.

## Traps to know before writing code
- `KerbachWater` and `IWaterHull` live in a plugin of their own, KerbachWater.dll. Compile a ship plugin against it and name it in a `KSPAssemblyDependency`; never compile the water sources into a second plugin, or KSP has two modules of the same name. (Not yet run in KSP.)
- Only parts with `KerbachWater` get the real physics. Every other part of the craft keeps KSP's own water, so turrets and superstructure that dip in behave differently.
- KSP breaks a part when it hits the water too hard: when the larger of its sinking speed and a tenth of its speed is over 1.2 times its `crashTolerance`.
- Some water figures are estimates, marked ESTIMATE in `WaterFigures.cs` and `ShipFigures.cs`. A hull with `ship = true` gets a real ship's wave drag, checked against twelve figures for real carriers.
- BDArmory's surface pilot (`bdShipAI`) is the one that drives our tanks. It is also meant for boats; that hasn't been tried with our hulls.

## Suggested first steps (Claude's suggestion, not a decision)
1. Research and scope page `docs/research/ship-designer-scope.md`, modelled on `tank-designer-scope.md`. It starts with the question that decides the rest: can ONE hull part flood compartment by compartment, list, trim and sink believably, and take damage where it is hit?
2. Two small trials in KSP with crude shapes: one carrier-sized hull afloat (steady, no jitter, frame time, aircraft standing on its deck), and one driven by a propeller to a real ship's speed at its real power.
3. The hull designer with a few carriers as presets, then turrets, then the rest.

## Working side by side
Naval work gets files of its own: `toolkit/plugin/shipdesign/`, `toolkit/plugin/shippart/`, `toolkit/guide/ships.md`, `toolkit/plugin/qa/run_naval.cfg`, a plugin `KerbachShips.dll`, and part names that start with `kerbachShip_` (suggested names; none exists yet). Work goes on your own branch and reaches the mod by pull request. Ships will also need changes to guns, engines or shared code. Before one, pull main and check the open pull requests and recent commits for the same files; if work overlaps, ask the person you work for. The rest is under "Sharing the repository" in the skill `kerbach-build-part`.
