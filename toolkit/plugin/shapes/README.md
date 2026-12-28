# Procedural parts: map of the plugin

Everything in this folder becomes ONE plugin, `GameData/KerbachEngineering/Plugins/KerbachShapes.dll`: fuselage, wing, control surface, landing gear and the engines' fitted cowls. Several threads work on it, so **merge origin/main before building**, or the other thread's code is missing from the plugin. Line numbers go stale; search for the names below.

## Files

| Files | What |
|---|---|
| ShapeBuilder.cs | The fuselage's mathematics: outlines to skin, end plates, collision shapes, hollow, area, volume. No calls into the running game, so it can be tested without KSP |
| ProceduralFuselage.cs, FuselageTank.cs | The part's module `KerbachProceduralFuselage` (one class in two files): saved fields, rebuild, attached parts, match, weight, cost; hollow settings and fuel |
| BayBuilder.cs, BayDoors.cs | Cargo and bomb bays: BayBuilder is the mathematics (the opening, the doors and their hinges, a second part of `ShapeBuilder`), BayDoors the module `KerbachBayDoors` (settings, movement), on the same part as the fuselage's module |
| ProfileEditor.cs, ShapeHandles.cs | The Shape window (one class in two files): the window, and the arrows, rings and balls on the part |
| SolidHandles.cs | SHARED: draws KSP-like arrows, double arrows and balls. Knows nothing about fuselages |
| ShapeTools.cs, ShapeButton.cs | SHARED: list of windows (a new kind of part adds its ShapeTool here), toolbar button |
| Airfoil, WingBuilder, ProceduralWing, WingEditor, WingHandles, ControlBuilder, ProceduralControl, ControlEditor | Wing and control surface: see "Procedural wing" and "Control surface" in ../../README.md |
| GearShape, GearPresets, LandingGear, GearEditor | Landing gear: see "Procedural landing gear" there |
| CowlFit, FittedCowl | Engine cowls that fit the part behind: see "Cowls that fit" there |
| tests/ | ShapeTests (fuselage and cowls), BayTests, WingTests, GearTests; window/ draws the fuselage's window without KSP |

The wing, gear and cowls also use `Outline`, `MeshData` and `Body` from ShapeBuilder.cs and the drawing helpers `Button`, `Number`, `Line`, `Distance` of ProfileEditor.cs: changing those changes their parts too, and `build.sh` tests all of them.

Part: `GameData/KerbachEngineering/Shapes/fuselage.cfg`. Its model and skins come from `shape_part.py default.json Shapes/fuselage.mu` (objects Skin, Ends, Hull, which the plugin refills; default.json from build.sh) and `shape_sheet.py Shapes` (table SKINS; also writes the recolor file). No Blender. The small skins (SKINS, 1 m) are painted there, the large ones (LARGE, 4 m) in `skin_paint.py`; then run the last part of `gear_part.py`, which copies the recolor file for the landing gear. A large skin's set says `textureScale = 0.25,0.25`; `LateUpdate` in ProceduralFuselage.cs nudges that so the picture goes a whole number of times round. The end caps: `IsOpen` and `WatchEnds` in FuselageTank.cs (off while a part is attached, unless put back); `Shorten` in ShapeBuilder.cs keeps a cap's inside 2 cm out of the joint, where it flickered.

## Where to change what in the fuselage

| To change | Look at |
|---|---|
| A ready-made shape | `Presets` in ProfileEditor.cs |
| Layout, a slider or its limits | ProfileEditor.cs: `Window` (both sizes; constants Wide, High, SmallHigh, InsideHigh), `DrawNumbers`, `DrawStations`, `DrawSide` (side view), `DrawCanvas` (outline) |
| Handles | ShapeHandles.cs: `Place` (where), `Pull` (what a pull does), `Under` (what the pointer is on), `ColorOf`, `Label`, `Paint`. Their look: SolidHandles.cs |
| A new saved setting | `[KSPField(isPersistant = true)]` in the module; also copy it to the symmetry twins in `Edited`, pass it on in `Wanted`, and add it to tests/window/Stub.cs if the window uses it. New fields need defaults that leave saved craft as they were |
| Match to the neighbour | module `Match`, `AutoMatch` (an end shaped by hand, field `shaped`, is left alone); mathematics `Outline.Cut`, `AtJoint`, `Fit`, `Outside` |
| Skin between outlines | `Outline.Matched` (which point goes to which), `ShapeBuilder.Section`; `SectionSize.LimitRake` keeps leaning ends apart |
| Collision and surface attach | `ShapeBuilder.Hulls`, `Pieces`, `Sinks`, `Depth`; how fine: `Fine` |
| Hollow | `ShapeBuilder.Inset` (inner outline), `Hollow`, `Rim`, `Walls`, `Lid`; window `DrawInside` |
| Bays | BayBuilder.cs: `Open` (cuts skin, lining and collision walls), `MakeDoor` (thickness, frame, ribs, hinge), constants Gap, Post, Rib; window `DrawBay`; module `KerbachBayDoors` |
| Fuel | FuselageTank.cs: table `Fuels`, `FillTank`, `FillForEngines`; `tankUse`, `tankMass`, `tankCost` in fuselage.cfg |
| Weight, cost, drag, undo | `Mass`, `GetModuleCost`, `DragCube`, `Settle` (runs once a change has come to rest) |

## How the fuselage works

- Axes: +Y forward, X sideways, +Z belly. An `Outline` is the right half of a shape, corners from top to bottom middle, each `x,y,rounding`; the left is its mirror. A `Station` is an outline with place, width, height, rake (top forward or back, degrees) and offset (`up`, `side`). A part is two ends plus up to 8 cuts, saved as the end fields and the text `cuts`.
- Finished outlines (`Profile`) start at the belly middle, go up the +x side and down the other; the last point repeats the first.
- While a handle or slider moves, the shape is built `coarse` (simple, filled collision shapes); `Settle` then builds it fully and saves the undo step.
- KSP makes every collision shape convex, which closes hollows, so a hollow stretch gets several shapes (at most 8 per slice, 64 per part; walls 96). Without that, attached parts float above a hollow side.
- Ferram measures the collision meshes when they are as big as the skin, so every one must be closed and face outward. After a change the part is sent `GeometryPartModuleRebuildMeshData`.
- A hollow part weighs what its outer skin does. The tank uses the real fuel's kg per litre, not KSP's 5 litres per unit. `GetModuleCost` includes the price of a full tank, because KSP subtracts it.
- Match reads the neighbour's skin 1 cm beyond the joint and follows those edges back to it (a plain cut was 1 cm too high on the Mk1 Inline Cockpit), or 3 cm in if there is a narrow rim. Two procedural fuselages hand over the outline exactly.
- An input lock holds the click back from the craft while the pointer is on a handle. Saved shapes are in PluginData/profiles.cfg.

## How a bay works

- A bay is a fuselage part with the module `KerbachBayDoors` as well: `Wanted` then hands a `Bay` to the shape builder and the part is always hollow. Places on the skin are two shares, round (0 belly, .5 top) and along, so the opening and doors follow outline, cuts, rake and offsets. `Open` adds lines to the grid of skin points at the opening's edges and leaves out what is between. A door is the same grid again, 4 mm smaller all round, as thick as 3/4 of the wall, thin between frame and ribs.
- A door turns about one straight line, moved out to the outermost point of its edge, so that it never cuts into the skin. On a part that curves along its length several short doors (`rows`) fit better than one.
- KSP's ModuleAnimateGeneric opens and closes. Its animation (`kerbachBay`, made by the plugin, moves nothing) is only a clock; `KerbachBayDoors` turns the doors by it. Stay with that module and the words Open and Close: BDArmory opens a bay only through it, by those words, waits 2 seconds and then fires, so doors should take less. It knows a bay by ModuleCargoBay, whose DeployModuleIndex must stay the animation module's place in the .cfg.
- ModuleCargoBay shields what is inside from the wind. An end that is open counts as closed only with something attached to it (`nodeOuterForeID`, set at start). When the doors stop, the part is measured again for Ferram and for KSP's drag.
- Doors wear the skin's material (`Paint`), so the recolor file doesn't list them. They weigh and cost 1.5 times plain skin (`doorWeight`).

## Fixed rules

Part names start with `kerbachShape_` (keeps the engines' recolor file off them) and contain "procedural" in lower case (BDArmory then works out hit points after a resize). No TweakScale. Never rename the part or a saved field, and never move the attach points of saved craft. Copy no code from Ferram, Procedural Parts or Real Fuels. KSP's libraries and stock models are for compiling and testing only and never go into the repository.

## Build, test, install

1. Merge origin/main. Mono: `apt-get update && apt-get install -y mono-mcs mono-runtime`. MANAGED = the game's `KSP_x64_Data/Managed`; a folder with the .dll files that build.sh names plus UnityEngine.SharedInternalsModule.dll (12 in all) is enough.
2. `build.sh MANAGED OUTDIR` runs all tests (about a minute, in parallel; prints "all checks passed" for each group), then compiles the plugin into OUTDIR. A failed check stops it.
   For the fuselage tests alone compile ShapeBuilder.cs, CowlFit.cs and tests/ShapeTests.cs as build.sh does; `SHAPE_PART=1` to `4` runs a quarter of the random shapes, `SHAPE_DEBUG=1` prints more. A geometry change needs a check there: `Hollows` (collision), `Tubes` (hollow), `Sound` (any shape: closed, outward, no crossing).
3. Window or handles changed: `tests/window/preview.sh MANAGED out.png small 1 2` draws it, `preview.sh MANAGED - drag` pulls every handle. 9999 px for a Ring is normal.
4. Copy KerbachShapes.dll to GameData/KerbachEngineering/Plugins, commit source and plugin together, push.
5. Install on the PC, read the file back and compare checksums, and check first that the PC's plugin is the one on main. The game must be restarted. The game itself can't be run by the build: say what is untested.
