# Procedural parts: map of the plugin

Everything in this folder becomes ONE plugin, `GameData/KerbachEngineering/Plugins/KerbachShapes.dll`: fuselage, wing, control surface, landing gear, seaplane floats and the engines' fitted cowls. Several threads work on it, so **merge origin/main before building**, or the other thread's code is missing from the plugin. Line numbers go stale; search for the names below.

## Files

| Files | What |
|---|---|
| ShapeBuilder.cs | The fuselage's mathematics: outlines to skin, end plates, collision shapes, hollow, area, volume. No calls into the running game, so it can be tested without KSP |
| ProceduralFuselage.cs, FuselageTank.cs | The part's module `KerbachProceduralFuselage` (one class in two files): saved fields, rebuild, attached parts, match, weight, cost; hollow settings and fuel |
| BayBuilder.cs, BayDoors.cs | Cargo and bomb bays: BayBuilder is the mathematics (the opening, the doors and their hinges, a second part of `ShapeBuilder`), BayDoors the module `KerbachBayDoors` (settings, movement), on the same part as the fuselage's module |
| ProfileEditor.cs, ShapeHandles.cs | The Shape window (one class in two files): the window, and the arrows, rings and balls on the part |
| Fittings.cs, FuselageFittings.cs, FittingEditor.cs | Windows, bubbles and turret spots: the mathematics (a third part of `ShapeBuilder`), what is saved and the attachment points (`KerbachProceduralFuselage`), their tab and handles in the Shape window (`ProfileEditor`). See "How windows and turret spots work" |
| FuelMix.cs | SHARED by fuselage and wing: the fuels (`Fuel.All`), the shares they get of a tank, the part's resources, filling for the craft's engines |
| SolidHandles.cs | SHARED: draws KSP-like arrows, double arrows and balls. Knows nothing about fuselages |
| PointKeys.cs | SHARED by the fuselage's and wing's windows: the keys G, S, R, arrows, Delete, Ctrl+A, Esc for picked points, and the box. Knows only places on a plane |
| ShapeTools.cs, ShapeButton.cs | SHARED: list of windows (a new kind of part adds its ShapeTool here), toolbar button |
| Airfoil.cs, WingBuilder.cs, ControlBuilder.cs | Mathematics of wing and control surface, testable without KSP: airfoils (nodes, NACA four and five digit, .dat files); ribs to skin, tip, collision shapes, area, sweep; the surface that fills a notch in the wing. See "How wings work" |
| ProceduralWing.cs, ProceduralControl.cs | The modules `KerbachProceduralWing` and `KerbachProceduralControl`: saved fields, rebuild, copies, attached parts, lift, weight, cost, Ferram |
| RootFit.cs, WingRoot.cs | "Conform to fuselage": RootFit is the mathematics (testable without KSP), WingRoot the part of `KerbachProceduralWing` that finds the neighbour's meshes when the button is pressed |
| RingFit.cs, TurretFairing.cs | The fairing under a turret on any part: RingFit is the mathematics (testable without KSP), TurretFairing the module `KerbachTurretFairing` on the turrets. See "Turret fairings on any part" |
| WingEditor.cs, WingHandles.cs, ControlEditor.cs | The wing's window and its balls and arrows on the part (one class in two files); the control surface's window and balls |
| GearShape, GearPresets, LandingGear, GearEditor | Landing gear: see "Procedural landing gear" there |
| FloatShape, ProceduralFloat, FloatEditor, FloatCraft | Seaplane floats and boat hulls: see "How floats work" |
| CowlFit, FittedCowl | Engine cowls that fit the part behind: see "Cowls that fit" there |
| ReadyShapes.cs, ReadyWindow.cs | SHARED by the fuselage's and wing's windows: the "Ready-made" list of whole wings, tails and fuselage sections. ReadyShapes is one shape (reading, search, picture; testable without KSP), ReadyWindow the list with search and the parts tab's filters (../catalog/Catalog.cs, Choices.cs). See "Ready-made shapes" |
| Camouflage.cs, CamouflagePicture.cs, SkinPaint.cs | SHARED by fuselage, bays, wing and control surface: camouflage that doesn't repeat. Camouflage is the mathematics, CamouflagePicture paints it (both testable without KSP), SkinPaint puts it on the part. See "How the camouflage works" |
| ../ui/Resize.cs | SHARED: the three lines in every window's lower right corner; sizes are kept in PluginData/windows.cfg |
| ../ui/PartsList.cs | SHARED: windows open beside the editor's part list unless the player has dragged them |
| ../ui/Scaled.cs | SHARED: windows and handles grow with the screen; GUI, Event and Screen in this mod are the classes in it |
| ../undo/UndoStep.cs | SHARED with the gun mount plugin: Ctrl+Z, see "Undo" |
| ../ui/WindowStyle.cs | SHARED with the gun mount and parts filter plugins: the look of every window (colors, buttons, lamps, sliders, fonts) |
| tests/ | ShapeTests (fuselage and cowls), CamouflageTests, FittingTests, BayTests, WingTests, GearTests, ReadyTests; window/ draws the fuselage's and (WING=1) the wing's window without KSP, and KeyTests.cs there works them with mouse and keys |

The wing, gear and cowls also use `Outline`, `MeshData` and `Body` from ShapeBuilder.cs and the drawing helpers `Button`, `Number`, `Line`, `Distance` of ProfileEditor.cs: changing those changes their parts too, and `build.sh` tests all of them.

Part: `GameData/KerbachEngineering/Shapes/fuselage.cfg`. Its model and skins come from `shape_part.py default.json Shapes/fuselage.mu` (objects Skin, Ends, Hull, Inside, Glass, which the plugin refills; default.json from build.sh) and `shape_sheet.py Shapes` (table SKINS; also writes the recolor file). No Blender. The small skins (SKINS, 1 m) are painted there, the large ones (LARGE, 4 m) in `skin_paint.py`; then run the last part of `gear_part.py`, which copies the recolor file for the landing gear. A large skin's set says `textureScale = 0.25,0.25`; `LateUpdate` in ProceduralFuselage.cs nudges that so the picture goes a whole number of times round. The end caps: `IsOpen` and `WatchEnds` in FuselageTank.cs (off while a part is attached, unless put back); `Shorten` in ShapeBuilder.cs keeps a cap's inside 2 cm out of the joint, where it flickered.

## Where to change what in the fuselage

| To change | Look at |
|---|---|
| A ready-made outline of one end | `Presets` in ProfileEditor.cs |
| A ready-made section, wing or tail | see "Ready-made shapes" |
| Layout, a slider or its limits | ProfileEditor.cs: `Window` (both sizes; constants Wide, High, SmallHigh, InsideHigh), `DrawNumbers`, `DrawStations`, `DrawSide` (side view), `DrawCanvas` (outline) |
| Handles | ShapeHandles.cs: `Place` (where), `Pull` (what a pull does), `Under` (what the pointer is on), `ColorOf`, `Label`, `Paint`. Their look: SolidHandles.cs |
| A new saved setting | `[KSPField(isPersistant = true)]` in the module; also copy it to the symmetry twins in `Edited`, pass it on in `Wanted`, and add it to tests/window/Stub.cs if the window uses it. New fields need defaults that leave saved craft as they were |
| Match to the neighbour | module `Match`, `AutoMatch` (an end shaped by hand, field `shaped`, is left alone); mathematics `Outline.Cut`, `AtJoint`, `Fit`, `Outside` |
| Picked corners and keys | ProfileEditor.cs: `picked` (all), `selected` (the last one; setting it picks only that one), `Keys` (what a key does), `Put` (moves the picked ones from where they were in `held`), `Pointer` (window or part) |
| Skin between outlines | `Outline.Matched` (which point goes to which), `ShapeBuilder.Section`; `SectionSize.LimitRake` keeps leaning ends apart |
| Collision and surface attach | `ShapeBuilder.Hulls`, `Pieces`, `Sinks`, `Depth`; how fine: `Fine` |
| Hollow | `ShapeBuilder.Inset` (inner outline), `Hollow`, `Rim`, `Walls`, `Lid`; window `DrawInside` |
| Doors at the rear end | EndDoorBuilder.cs: `EndDoors` (which doors, by `EndKind`), `EndDoor` (thickness, slant, frame), `Ribs`; window `DrawEndDoors`; `atEnd` in rear_door.cfg |
| Bays | BayBuilder.cs: `Open` (cuts skin, lining and collision walls), `MakeDoor` (thickness, frame, ribs, hinge), `Fold` (folding doors), constants Gap, Post, Rib; window `DrawBay`; module `KerbachBayDoors` |
| Fuel | FuelMix.cs: table `Fuel.All`, `Fill`, `ForEngines`; `tankUse`, `tankMass`, `tankCost` in fuselage.cfg |
| Weight, cost, drag, undo | `Mass`, `GetModuleCost`, `DragCube`, `Settle` (runs once a change has come to rest) |

## How the fuselage works

- Axes: +Y forward, X sideways, +Z belly. An `Outline` is the right half of a shape, corners from top to bottom middle, each `x,y,rounding`; the left is its mirror. A `Station` is an outline with place, width, height, rake (top forward or back, degrees) and offset (`up`, `side`). A part is two ends plus up to 8 cuts, saved as the end fields and the text `cuts`.
- Corners are shares of half the width and height and may lie beyond 1, up to 7.5 m out: width and height are the measure all corners scale with, not a wall. Anything that needs the real size asks `Station.Reach`, `Tall` or `Wide`, never `height / 2`.
- While keys move points no mouse button is held: `IsMoving` keeps `Settle` from ending the undo step, and `PointKeys.Swallows` keeps the click that ends it from doing anything else.
- The tests' random shapes are a fixed set. With other seeds a few extreme ones out of thousands fail (a face inwards, volume of the collision shapes), older than corners beyond the width: the `Beyond` test shows those build the same as a larger outline.
- Finished outlines (`Profile`) start at the belly middle, go up the +x side and down the other; the last point repeats the first.
- While a handle or slider moves, the shape is built `coarse` (simple, filled collision shapes); `Settle` then builds it fully and ends the undo step.
- Undo: plain KSP keeps the craft AFTER a change; KSPCommunityFixes' patch BetterEditorUndoRedo keeps it BEFORE one, and once more when undo is pressed. `EditorUndo.KeepsBefore` asks Harmony which it is. So a module's `Edited` calls `Undo.Begin()` first of all (keeps the craft with the settings that `Undo.Remember()` noted at the last rebuild or when the window was last drawn) and `Settle` calls `Undo.End()`. Never call `EditorLogic.SetBackup` directly. A new kind of part needs the same three calls and a line in `ShapeTools.Draw`. Changes that follow from KSP's own step (attach, move tool) run with `UndoStep.Joined` on and get no step of their own. Tests: ../undo/tests, run by build.sh; with HARMONY=path to 0Harmony.dll also with the patch. With that mod the first undo right after a redo does nothing, for every part: its own habit.
- KSP makes every collision shape convex, which closes hollows, so a hollow stretch gets several shapes (at most 8 per slice, 64 per part; walls 96). Without that, attached parts float above a hollow side.
- KSP makes a part's first collider a trigger when the part wakes, runs the modules' `OnStart`, and only then makes it solid again. A collider copied from it in `OnStart` stays a trigger: other parts pass through it, though the editor and bullets still hit it. So every copy gets `isTrigger = false` (fuselage, bay, wing and control surface; bombs fell through the front of a solid fuselage behind a bomb bay).
- Ferram measures the collision meshes when they are as big as the skin, so every one must be closed and face outward. After a change the part is sent `GeometryPartModuleRebuildMeshData`.
- A hollow part weighs what its outer skin does. The tank uses the real fuel's kg per litre, not KSP's 5 litres per unit. `GetModuleCost` includes the price of a full tank, because KSP subtracts it.
- Match reads the neighbour's skin 1 cm beyond the joint and follows those edges back to it (a plain cut was 1 cm too high on the Mk1 Inline Cockpit), or 3 cm in if there is a narrow rim. Two procedural fuselages hand over the outline exactly.
- An input lock holds the click back from the craft while the pointer is on a handle. Saved shapes are in PluginData/profiles.cfg.

## How the camouflage works

- The skins' pictures repeat every 4 m. That is fine for panels, but showed in the patches of `disruptive` and `mottle` (User, 2026-12-29). So each part in one of these paints gets a color picture of its own, made in the game: the patches over the panels, rivets and dirt of `kerbach_skin_worn`. The mod's download doesn't grow.
- The part keeps one material and stays in one piece. The material is KSP's own `KSP/Bumped Specular`, set like the plain camouflage's texture set, with our picture laid once over the whole part (`_MainTex`) and the relief still repeating every 4 m at full sharpness (`_BumpMap`; that shader places the two separately).
- DEAD END, on the PC for an hour on 2026-12-29: the skin cut into a submesh and a material for each 4 m, each with a mask, in Textures Unlimited's shader TU/Metallic. In KSP it shone pure white in the hangar, was one plain brown in flight, and the editor stopped while the masks were made. The white and the brown fit pieces drawn over each other, but the cause was never proven. TU/Metallic also reads all its pictures at the same place, so it can't lay one picture over the part and repeat another.
- A patch depends only on the place on the craft (`Blots`: 64 waves with random directions and lengths), so it runs on over joints, round the part and onto the wings, and keeps its real size on thin parts. The mottles' grain repeats after about 200 m along the part, and where they crowd follows the place too.
- The place is saved as `paintPlace` (metres and turn from the root part). It follows the part in the editor once it lies still. Flight only reads it, so staging and docking move nothing. A craft without it takes its place from KSP.
- A wing's two sides share their place on the skin's picture. `CamouflagePicture.Unwrap` moves one of them along by whole metres while a camouflage is on, and `SkinPaint.Meet` puts the mesh back for another paint.
- `SkinPaint.Tend` runs every frame. A material it doesn't know means that Textures Unlimited put on another set; the set's name says whether it is a camouflage (`Meet`). Until the picture is ready the repeating camouflage shows. `Paint` hands the work to a background thread, at most three parts at once, only after a change has come to rest; `PutOn` hands the result to the graphics card. On the recolorable sets the picked colors, shine and detail are painted in, and changed again when the User picks others; "metallic" does nothing there.
- Cost: about 0.3 s a part in the background outside KSP. 256 pixels a metre, 2.7 MB of graphics memory for an 8 m tail section, at most 5.6 MB.
- Left as they are: lozenge (the real cloth was printed in a repeat), all plain finishes, the end plates, landing gear.
- Another camouflage: a kind in Camouflage.cs (`Mask`), the start of its set's name in `Meet`, its colors in `Colors` (SkinPaint.cs) and the picture's brightness in CamouflagePicture.cs. Tests: tests/CamouflageTests.cs, with the tail section of the User's report; with a folder name it writes the finished pictures (.rgba, the lowest row first; put a 1024 px `worn.rgba` there for the real panels) and samples that `toolkit/camouflage_preview.py` draws before and after.

## How a bay works

- A bay is a fuselage part with the module `KerbachBayDoors` as well: `Wanted` then hands a `Bay` to the shape builder and the part is always hollow. Places on the skin are two shares, round (0 belly, .5 top) and along, so the opening and doors follow outline, cuts, rake and offsets. `Open` adds lines to the grid of skin points at the opening's edges and leaves out what is between. A door is the same grid again, 4 mm smaller all round, as thick as 3/4 of the wall, thin between frame and ribs.
- A door turns about one straight line, moved out to the outermost point of its edge, so that it never cuts into the skin. On a part that curves along its length several short doors (`rows`) fit better than one.
- Folding doors (`Bay.IsFolding`): each door is an upper and a lower half on two real pins. Kind 5, `FoldOut`: the edge pin lies on the skin, the middle pin on the inside of the door; the upper half swings out and up, the lower half folds flat against its inside. Kind 6, `FoldIn`: the edge pin lies on the lining, the middle pin on the outside of the door; the pair folds up into the bay. `Fold` in BayBuilder.cs places the pins (`Hinge`) and sets `Door.on` (the lower half hangs on the upper), `Door.links` (inwards only: the lower half turns fast enough that the free edges of both sides don't meet) and `Door.furthest`: `Furthest` turns a half in 2.5 degree steps over five flat slices until it is `Clear` of what lies behind it. `Door.Moved` gives the pose for any moment. body.doors holds upper, lower, upper, lower. They want `opens` = 170; the window sets that when one picks them. `Plate` and `Bar` draw the hinges, one about every 80 cm; their colour is one spot on the seam of the skin's picture. An earlier version of kind 5 slid the upper half up outside, as on the Handley Page Halifax; it had nothing to hang from and was dropped.
- Limits of folding doors: outwards leaves the whole opening free, but the folded doors stand out beside the body (on a flat belly they hang up to 20 cm below it). Inwards leaves about half of the opening free and sweeps through the bay's lower corners, so bombs must hang near the middle. `Bay.Widest` is the largest opening. A door's collision shape is flat across a hollow inside, so the shapes of two folded halves may overlap by 2 cm where the doors themselves don't. On a strongly tapered or curved part use several in line; their ends may touch the opening's end by a millimetre.
- KSP's ModuleAnimateGeneric opens and closes. Its animation (`kerbachBay`, made by the plugin, moves nothing) is only a clock; `KerbachBayDoors` turns the doors by it. Stay with that module and the words Open and Close: BDArmory opens a bay only through it, by those words, waits 2 seconds and then fires, so doors should take less. It knows a bay by ModuleCargoBay, whose DeployModuleIndex must stay the animation module's place in the .cfg. It also wants the weapon's switch "In cargo bay" on, which it sets too early in a flight (KSP shields half a second later): `TellWeapons` in BayDoors.cs switches it on, once for each weapon the bay shields.
- ModuleCargoBay shields what is inside from the wind. An end that is open counts as closed only with something attached to it (`nodeOuterForeID`, set at start). When the doors stop, the part is measured again for Ferram and for KSP's drag.
- Doors at the rear end (`atEnd` in the .cfg, `EndDoorBuilder.cs`): the end shows the wall's edge, and every door is a piece of the lining's outline between straight cuts, flat in the end's plane whatever its rake, 4 mm smaller, hinged on its outside at its outermost point. Seen square to the plane its inside is nowhere larger than its outside, so it can't rub on the way. `Narrows` makes the inside smaller where a rake or a part that widens to the rear leans the lining into it. Outline, inside and frame keep their corners in step, so the sides close; knots in outlines moved inwards are taken out (`Untangle`), and a door too narrow for frame and ribs gets thinner, at last a plain board. `kind` is an `EndKind` there, `width` the share of the end's height that opens. The rear node stays for a tail, but does not close the bay; the front node links it to a cargo bay in front (stock KSP then wants the doors of both closed).
- Doors wear the skin's material (`Paint`), so the recolor file doesn't list them. They weigh and cost 1.5 times plain skin (`doorWeight`).

## How windows and turret spots work

- One `Fitting` is a window (or a row), a blister (glass or metal, with or without a gun's plate) or a turret spot. Saved as the text `fittings`, 15 numbers each; more may be added at the end, never in between. Its place is two shares, round and along, like a bay's. Not on a part with doors (`CanFit`).
- `Fit` lays it out flat on the plane that touches the skin and finds every edge point on the skin (`Flat2.Find`). `Furnish` cuts a rectangle out of the skin's grid, `Patch` closes the skin up to the edge, `Build` and `Turret` make the rest. What finds no room, or meets another, is left out and its `Spot.fits` is false. Without fittings the part is built exactly as before (tested).
- Frames, bars, plates and fairings are in the object Skin, so they take its paint. Glass, and the room or the wall's edge behind it, are the objects Glass and Inside, which the recolor file leaves alone (`fitting_sheet.py` paints their pictures).
- Attachment points: `mount1` to `mount8` in fuselage.cfg, because KSP finds what hangs on them by name. `Fitting.Number` gives them out and never changes one in use; `SetMount` puts them in place, moves what hangs there and hides the rest (type Dock, tiny radius). Never rename them.
- A turret spot takes the width of the turret on it: `FitTurrets` in FuselageFittings.cs reads the ring's radius from the mesh TurretRing, SperryRing or Core of a part whose name ends in `turret` (0.3 m at least; TweakScale counts) and sets the spot to match (`SpotFor`: the fairing ends 4 mm inside the ring's edge). In the editor only, at once when a turret is put on or a craft is loaded, without an undo step of its own; a craft launched without having been opened in the editor keeps the old width. A new turret needs one of those mesh names, or an empty transform SpotRing standing the wanted radius away from the middle (the Sperry ball, which has no ring; round it the fairing's own edge and floor show, so the floor's edge wears the skin's paint).
- The fairing is NEVER wider than the turret's ring (User 2026-12-29, more important than realism): straight down from under the ring, and where the fuselage is narrower than the ring in along a quarter of an ellipse. The turrets have a low ring (2 to 4 cm) and under it a cup that draws in, no straight collar: on a mount without a fairing, such as a bomber cockpit's chin, that cup is what shows. FittingTests.cs knows rings and cups of all turrets; change both together.
- Turrets (`*_turret`) belong on turret spots, ball mounts (`*_ball`) on gun plates (radius .15 m, `Collar`).
- ON THE ENDS (`Fitting.end`, the 16th number, written only if it is not 0): 1 the rear end, 2 the front. `place` then runs from one side to the other and `at` from the belly to the top, as shares of the end's outline; `length` is the width, `height` the height, a row runs sideways. An end gets a grid of its own of four points (`EndGrid`), four times as large as the end, so `Fit`, `Build` and `Turret` work there unchanged; `OnEnd` asks for room, `FurnishEnds` cuts the holes: every plate is remembered as a `Cap`, and `Bridged` joins its outline and the holes to one line for `Plate`. Frames go into the mesh Ends, whose paint they wear.
- An end that is open, or has another part attached to its node, has no plate: what is on it is left out until the end is closed and free (`CloseEnd`, `joinedRear`). While a gun or turret point stands on an end, the end's own node hides (`HideEndNode`), or guns would snap to it and take the cap off.
- `Aim` finds the place under the pointer, on the skin or an end, for dragging. Beside an end it stays on it. Tests: tests/FittingTests.cs; with a folder name it writes samples for `fitting_preview.py`, which draws them with real guns in Blender. The window: `SHELF` 4 (ONEND=1: a gun bubble on the rear end) in preview.sh, or SHELF=4 with `- drag`.

## Turret fairings on any part

- `KerbachTurretFairing` is on the ten enclosed turrets (`turret_fairing.py` writes it into their .cfg). It reads the skin of the part the turret sits on (and of parts joined to that one's ends) with the wing's `Gather`, five looks a second in the editor, and fits anew when `Surroundings`, one number for all it depends on, changes. The switch "Fairing to the skin" is in the right-click menu, on by default. Saved as `fairing`; flight only builds what was saved.
- `RingFit.To`: at 64 places round the ring it looks straight down for the skin and takes the outermost place that is no steep side (`Steep`); the line is then smoothed, only inwards. `Build` goes straight down there, or in along a quarter of an ellipse where the part is narrower. Never wider than the ring. No skin under most of the ring: no fairing.
- A look that falls into a seam between two panes finds nothing: `Height` then looks 4 mm to each side (`Seam`). Across the edge of a part only the higher end of the foot comes down, and `Notch` allows no place to stand up out of its neighbours. Without these the B-17G's chin got two spikes and a notch (2026-12-31).
- On a procedural fuselage's own turret spot (`mount1` to `mount8`) it stays out of the way, because the spot has a fairing.
- The Sperry (`skirt = true`) also gets a floor and `RingFit.Skirt`, which turns with the turret and rises to the ball, on turret spots too. Its inner edge leaves room for the ball at every elevation and ahead for the round window's frame, so with the guns raised a small opening with the floor behind it shows there. Tested against both shapes.
- It wears the material of the turret's own ring (`ring`, `strip`), shared, so paints and recoloring follow. Looks only: no weight, drag or collision.
- Tests: tests/RingTests.cs; with a folder name it writes samples for `fitting_preview.py`.

## Where to change what in wings and control surfaces

| To change | Look at |
|---|---|
| Ready-made airfoils, aircraft, outlines | WingEditor.cs: `Naca`, the aircraft list below it, `Outlines` with `TakeOutline`; number to shape: `Airfoil.Naca`, file: `Airfoil.FromFile` |
| The wing window | WingEditor.cs: `Window` (sizes Wide, High, SmallHigh), `DrawNumbers`, `DrawPlan` (from above), `DrawFront`, `DrawFoil`, `DrawShelves` (the tabs of airfoils) |
| Handles on the wing | WingHandles.cs: `Place`, `Pull`, `Under`, `ColorOf`, `Label`, `Paint`; look: SolidHandles.cs |
| Picked nodes and keys | WingEditor.cs: `Area` (which picture), `picked`, `Keys`, `Hold`, `Put`; mathematics `WingShape.Moved`, `Airfoil.Moved` (nothing passes its neighbour) |
| Limits | ProceduralWing.cs: `MostSpan`, `MostChord`, `MostOffset`, `MostTwist` |
| Shape between ribs, tip, trailing edge | WingBuilder.cs: `Rib` (a rib anywhere), `Point`, `Build`, `Skin`, `Tip`, `Tail`; collision `Tube`; area, sweep, centre of lift `Measure` |
| Lift, weight, cost | `Rebuild` in both modules; `skinMass`, `skinCost` in wing.cfg and control.cfg; Ferram: `TellFerram` and KerbachEngineering_Ferram.cfg |
| Fuel in the wing | room between the spars: `Tank`, `TankRear`, `FrontSpar`, `RearSpar` in WingBuilder.cs; `Balance` (centre of mass, moves as fuel burns) in ProceduralWing.cs; window `DrawFuel`; `tankUse`, `tankMass`, `tankCost` in wing.cfg; the fuels: FuelMix.cs |
| Where a surface sits and how it follows its wing | ProceduralControl.cs: `Land` (put on), `Follow` (wing resized), `Refit` and `Pose` (shape and place), `Room` and `Limit` (space next to others), `Slide` |
| Shape of a surface, gap, nose | ControlBuilder.cs: `Build`, `Axis`, `Ring`, constants Gap, Nose |
| The surface's window | ControlEditor.cs: `Window`, `DrawPlan`, `DrawHandles`; pitch, yaw, roll `Steer`, flap `Flap` in ProceduralControl.cs |

A new saved setting: `[KSPField(isPersistant = true)]`, and copy it to the symmetry twins (`Edited`; for a surface also `Take`).

## How wings work

- Wing axes: root middle at the origin, span +X, forward +Y, top -Z. A `WingStation` is a rib: place (share of span), chord, back, up, twist, thickness, airfoil; saved as the text `ribs`.
- `mirrorRefAxis = 0, 0, -1` in wing.cfg keeps the camber the right way up on the other side of the craft: KSP then flips the model itself, so leave it in. The control surface must NOT have it, or it would turn the wrong way: on a mirrored wing the plugin builds its mirror image (`flipped`).
- Flaps: KSP's `mirrorDeploy` turns the left one of a pair the other way, wrong for ours, which stand the same way up on both sides. `SameWay` in ProceduralControl.cs keeps `partDeployInvert` equal to it, so both open towards the wing's underside. Ferram has its own flap code; not looked at.
- SAS: its strength goes from 1 to 10 times as the parts' `GetPotentialTorque` nears zero. KSP's module reports the torque of "turned the positive way", so a pair that stands the same way up on both sides cancelled out and SAS rocked the craft. `KerbachProceduralControl.GetPotentialTorque` adds what is missing to the true figure (`ControlBuilder.Authority`). `tests/sas/roll.py` copies SAS and the lift code for roll alone and shows a craft rocking or settling. Any other part with a ModuleControlSurface that stands the same way up on both sides needs the same.
- Pulling the tip changes the span and leaves the other ribs as many metres out as they were; the Span slider stretches them all. The front and rear node of a rib always share their place along the span.
- A control surface's numbers are shares of the wing it sits on (from, to, inner, outer). The wing asks its children for the room they need and leaves it out of its own skin (`WingNotch`, `MakeRoom`). Every frame in the editor the surface checks that it still fits, so symmetry, undo and picking the wing up need no special care.
- The surface's axes: x along the hinge, z square to the WING, not to the line from hinge to tail. KSP takes lift along the part's z, and its lift marker flies at only 1 degree: when z followed a cambered airfoil's tail, the rudder of a cambered fin at rest tilted the arrow by 4.6 degrees.
- The tank lies between 15 and 65 % of the chord, from the root out to `tankReach` of the span, and ends in front of control surfaces. Its size follows every change to the wing; a tank that was half full stays half full.
- Conform to fuselage (`rootFit`): every point of the root rib slides along the wing's own surface until it lies 1 cm under the skin of the part it is on (what the player sees, not its collision shapes), or of parts joined to that one's ends. A button since 2026-12-30: it fits once (`Conform`), and the root keeps that shape until it is pressed again or "Flat root". Before, a switch looked five times a second and fitted anew after every change; both wings of a B-17 did so all the time its bomb bay doors moved, and the hangar fell to 1 to 2 frames a second. Craft saved with that switch keep their fit. A bay's doors count as shut, wherever they stand (`PlaceOf`), here and for the turret fairings, which do still watch (`Surroundings`): a new procedural part that turrets sit on needs a `version` counter there, as the fuselage has. Each wing fits itself, so mirrored pairs need nothing. Flight only reads `rootFit`. With `rootFit` empty the wing is built exactly as before.
- The fit is looks (and the weight of the skin): area, lift, Ferram's numbers and the tank stay those of the plain wing. A point that passes above or below the body goes on to its middle, where the other half meets it; one past the body's end does as its neighbour. A control surface that begins right at the root stays where it is and the wing goes on inwards beside it (`Stub`). A mesh KSP can't read is skipped: the root then stays plain.
- The hinge is a straight line, so a surface across a bend in height rubs when it turns: one on each side of the bend. Everything that moves is under obj_ctrlSrf.
- Neither KSP's own lift nor Ferram's uses the airfoil, the twist or bends in height; they are looks only. KSP: `deflectionLiftCoeff` = area / 3.52. Ferram: the .cfg patch swaps the lift module (NEEDS[ferramGraph], because an empty Ferram folder already counts as Ferram), the plugin fills in span, chord, taper and sweep by reflection and starts it again; a surface is a plain rectangle hung from its front edge (nonSideAttach = 1).
- Models: `shape_part.py wing.json Shapes/wing.mu` and the same for control; the .json files come from build.sh. Saved airfoils: PluginData/airfoils.cfg; coordinate files are read from PluginData/airfoils/*.dat.
- Tests: tests/WingTests.cs (closed, outward, mirrored, inside the notch, lift direction). The wing window: tests/window with WING=1.

## Ready-made shapes

- The list is data: `GameData/KerbachEngineering/Shapes/ready_shapes.cfg`, one KERBACH_READY_SHAPE each, with the same texts for ribs and stations as a craft file. `toolkit/craft/ready_shapes.py CRAFTFOLDER` writes it out of finished craft files (the samples of toolkit/craft); a new aircraft is a few lines in its table and no new plugin. `ReadyShape.WingKinds` and `BodyKinds` are the kinds.
- A click hands the shape to `Take` in ProceduralWing.cs or ProceduralFuselage.cs. Outline, size, ribs or cuts change; fuel, strength, windows, doors and control surfaces stay; a fitted wing root becomes plain, so press "Conform to fuselage" again. Control surfaces are parts of their own and don't come with a wing.
- A wing that the craft tilts up as a whole gets that slope in its ribs (`tilt` in the table), because the player's wing starts out level. Its nose-up angle is not in it. The span is that of the sample's wing part, whose root lies inside the fuselage.
- At most 8 cuts or ribs between the ends: the script leaves out the ribs that matter least, ReadyTests checks the rest.
- Preview: READY=1 with preview.sh, for the wing with WING=1 too (the list isn't clipped there).

## Fixed rules

Part names start with `kerbachShape_` (keeps the engines' recolor file off them) and contain "procedural" in lower case (BDArmory then works out hit points after a resize). No TweakScale. Never rename the part or a saved field, and never move the attach points of saved craft. Copy no code from Ferram, Procedural Parts or Real Fuels. KSP's libraries and stock models are for compiling and testing only and never go into the repository.

## Build, test, install

1. Merge origin/main. Mono: `apt-get update && apt-get install -y mono-mcs mono-runtime`. MANAGED = the game's `KSP_x64_Data/Managed`; a folder with the .dll files that build.sh names plus UnityEngine.SharedInternalsModule.dll (12 in all) is enough.
2. `build.sh MANAGED OUTDIR` runs all tests (about a minute, in parallel; prints "all checks passed" for each group), then compiles the plugin into OUTDIR. A failed check stops it.
   For the fuselage tests alone compile ShapeBuilder.cs, CowlFit.cs and tests/ShapeTests.cs as build.sh does; `SHAPE_PART=1` to `4` runs a quarter of the random shapes, `SHAPE_DEBUG=1` prints more. A geometry change needs a check there: `Hollows` (collision), `Tubes` (hollow), `Sound` (any shape: closed, outward, no crossing).
3. Window or handles changed: `tests/window/preview.sh MANAGED out.png small 1 2` draws it with the real style and names texts that are too wide, `preview.sh MANAGED - drag` pulls every handle, `preview.sh MANAGED - keys` picks and moves points in both windows and must say that all checks passed. 9999 px for a Ring is normal.
4. Copy KerbachShapes.dll to GameData/KerbachEngineering/Plugins, commit source and plugin together, push.
5. Install on the PC, read the file back and compare checksums, and check first that the PC's plugin is the one on main. The game must be restarted. The game itself can't be run by the build: say what is untested.

## How floats work

One part, `kerbachShape_procedural_float` (Shapes/float.cfg, model from `shape_part.py float.json Shapes/float.mu`; build.sh writes float.json). Two modules: `KerbachProceduralFloat` (shape, folding, rudder) and `KerbachWater` (../water: what the water does to it; see its README.md).

- **FloatShape.cs** is plain mathematics, testable without KSP: `FloatSize` (everything the player sets), `FloatShape` (skin from ShapeBuilder like a fuselage's, struts, rudder, two collision shapes, the water hull), `FloatPreset.All` (ready-made ones: add one = one line; sizes are estimates). Axes: y forward, z down, x sideways, the hull's middle is the origin.
- **Held at the top of its struts** (`FloatShape.node`, `nodeWay`). When a size changes, `Hang` moves the part so that this point stays where it is on the craft. "Hangs level" keeps it straight on the craft on sloping surfaces; KSP's rotate tool switches that off.
- **Mounting**: On the belly (a boat hull, `sunk` metres into the craft), struts, pylon, or at the side (a sponson). **Folding**: `Fold(far)` gives the pose of the whole model; `ProceduralFloat.Pose` turns the model with its collision shapes, and the water follows because `HullFrame` is that model. Gear key; it won't fold while it is in the water.
- **FloatEditor.cs** is the window; `Drawing` has the squares to pull (`Grab`, `Pull`). **FloatCraft.cs** looks at the craft: lift, how deep it lies, centre of mass against the step.
- **Tests**: tests/FloatTests.cs (shapes, folding, 300 odd sizes, takeoffs on simulated water; `TELL="Fighter, pair"` prints one takeoff), tests/window/FloatWindow.cs (`FLOAT=0 PRESET="Boat hull, small" preview.sh MANAGED OUT.png`; `preview.sh MANAGED - keys` pulls every square). Pictures of all: ../../float_preview.py.
