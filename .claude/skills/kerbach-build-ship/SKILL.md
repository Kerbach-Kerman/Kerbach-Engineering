---
name: kerbach-build-ship
description: Use when adding or changing a ship type in the Kerbach Engineering KSP mod (carrier, destroyer, submarine, cruiser, battleship), its designer, its 3D shapes and paint, or the real part that floats, fights and sinks in the game.
---
# Building a ship type

Every ship is ONE part, `kerbachShipDesign_hull`, designed in ONE window. A ship type is a set of files behind that window: rules, drawing, 3D shapes, and how it behaves at sea. Carriers were the first; copy how they are built, not their figures.

Paths are under `toolkit/plugin/`. Also use the skills `kerbach-designer-window` (what every window must do), `kerbach-build-part` (tags, cost, pushing) and `kerbach-ksp-test`.

## Read first
1. `docs/naval/README.md` and `water/README.md`: how things float here.
2. `shipdesign/README.md` and `shippart/README.md`: the finished carrier, its checks and what each file does.
3. `docs/research/ship-designer-scope.md` and `carrier-figures.md`: how a type is researched and scoped.

Look for open pull requests on ships first. Until they are merged, the newest shared code is on a branch, not in main.

## How a type plugs in
- The saved design is one line of text. It begins with the kind, `kind:dd` or `kind:sub`; a line without a kind is a carrier. Words in it are never renamed, because saved craft hold them.
- Each kind has a folder of its own for rules, window family, sketch and builder (`shipdesign/`, `destroyerdesign/`, `subdesign/`), and one for its behavior at sea if the carrier's doesn't fit. It brings three classes, `ShipKind`, `ShipPlan` and `ShipAfloat`, that the part finds by itself: see "Several kinds of ship" in `shippart/README.md`.
- Shared, and changed only in a small pull request of its own: `ShipKit.cs` (drawing tools), `HullForm.cs`, `designer/`, `water/`, and in `shippart/` the part module, flooding, fire and drive. Reuse them unchanged; if something is missing, add it there for everyone instead of copying the file.

## Order of work
Each step is cheap to put right before the next one.

1. **Figures.** Six to twelve real ships across eras and countries, small to large: displacement, length, beam, draft, power, speed, range, arms, armor, crew. Two sources for what matters. Write them down with their sources, and mark every guess as a guess.
2. **Scope.** What the player decides, tab by tab, and what each choice costs. An option that is always better is not a choice. Show a clickable mock-up or a picture sheet to the person before building a new kind.
3. **The uncertain thing first.** Each type has one thing nobody has proven. For carriers it was sinking as one part; for submarines it is diving. Simulate it without KSP before building on it, then try it in KSP with a crude hull.
4. **Rules** (`XDesign.cs`, `XDamage.cs`), plain C#, no calls into the game. `Parse` and `ToString` give the same line back. `Tidy()` makes any nonsense a possible ship. `Figures()` works out weight, draft, steadiness, speed and cost. `Faults()` lists what is wrong, each with a cure that one click applies.
5. **Presets** are the real ships. The formulas must give each one its real displacement, draft and speed within a few percent, without a correction for that ship alone. Where one is off, say so in the README.
6. **3D shapes** (`XBuilder.cs`, inherits `ShipKit`), see below.
7. **Window** (`XFamily.cs`, `XSketch.cs`): tabs, sketch from the side, from above and across, dials, warnings. Few words.
8. **Behavior at sea**: rooms, pumps, engines and hit points from the same design (`ShipBody.cs` is the pattern). What is drawn, what floats and what a torpedo meets is one shape, `HullForm`.
9. **The real part**: model frame, paint, .cfg, plugin. See below.
10. **Checks without KSP**, pictures, then one request for a KSP run.

## 3D shapes
Axes while building: x starboard, y up from the keel, z ahead of amidships, in metres. `ShipKit.Ready` turns a place into the part's axes (x starboard, y ahead, z down).

- Eleven surfaces, each with its own paint: `bottom`, `band` (waterline, funnel tops), `side`, `house` (superstructure), `deck`, `dark` (openings, glass), `steel` (bare decks, masts, railings), `line` (lamps, white bands), `mark` and `wire` (white and dark stripes flat on a flight deck), `bronze` (screws). Don't add another for one detail.
- Stripes under a metre wide on a large flat face belong to `mark` or `wire`. From a few hundred metres they are thinner than a dot of the screen and sparkle; the part fades these two with distance (`Fade` in ShipPart.cs).
- Start with the silhouette. At 2 km only that tells a ship, so get length, height, funnels and masts right against real proportions. Never exaggerate to tell two countries apart.
- Then the small things, from `ShipKit`: windows with posts between the panes, doors 2 m high, portholes, ladders, railings 1 m high, rafts, searchlights, rangefinders, aerials, pipes and a walk on each funnel. They give the eye the scale. A bare box looks like a toy.
- Look up what the real ship carried and where. Write into the README what was found and what is your own guess.
- Countries differ in looks only. They don't change figures.
- Leave room: nothing stands on a lift, in a gun's way or through a deck. Write a test that says so, for all presets and all styles.
- Two faces in one place share their shading and turn black; keep them 5 cm apart. Markings lie 6 cm over the deck, or they flicker.
- A carrier has 10,000 to 21,000 triangles. Small ships are seen from nearer, so they may use as many.
- Collision shapes are separate, convex and few, with 255 faces at most.

## Paint
- `toolkit/ship_designer_parts.py` writes the model frame (`ship_hull.mu`, one empty object for each surface), the pictures and the .cfg. The plugin fills the objects with meshes while the game runs.
- Corners carry their place on the picture in metres, so plates keep their size on any ship. Plain paints are a color over gray pictures. A camouflage is a picture with its own colors, 128 m wide, that the plugin puts on.
- Paint names are saved in craft: never rename one that has been released.
- No pure white, it glares. Use real paints; the darkest field of a camouflage shouldn't cover the whole side.

## The real part
- One module of ours on the part; a second one only for a job of its own (water, hangar). BDArmory's `HitpointTracker` shows our hit points, it doesn't count them.
- `buoyancy = 0` in the .cfg: `KerbachWater` floats her, not KSP.
- Weight and centre of mass come from the rules, and the hull pushes aside that much water at the draft they give. The plugin sets both, and the part's origin stands at the centre of mass.
- Never "armor" in a part's name, never `=` in a saved value, at most 255 faces in a collision shape.
- Copies share the last coat of paint and the last mesh, so set every picture, color and mesh again on each copy.
- Real draft and weight, on a sea of 1.000 t/m³.

## Checks without KSP
Run all that fit before asking for a run, and give the numbers in the pull request.

| Check | Carrier's script |
| --- | --- |
| Same figures as the mock-up, text there and back, nonsense designs | `shipdesign/tests/rules.sh` |
| Each ship displaces her weight within 1 %, is as steady as the rules say, no face turned inwards, styles clear of lifts and guns | `shipdesign/tests/ships.sh - test` |
| Every button pressed, hundreds of mixed designs | `shipdesign/tests/window.sh FOLDER - test ""` after `designer/tests/stand_in.sh FOLDER` |
| One window for all kinds, and carriers unchanged | `shipdesign/tests/kinds.sh` |
| Floats, steams, turns, burns and sinks as the window says | `shippart/tests/run.sh REPO` |
| Compiles against Unity's real interface | `shippart/tests/compile.sh REPO UNITY HARMONY_DLL` |
| Pictures in the part's own paint | `shipdesign/tests/ship_preview.py` with `COAT="Haze gray"` |

**Look at the pictures yourself**, whole ship and from close by, before you show them: black patches, things that float, a deck without a railing, a part twice the size of a man's door. Compare them with real photos on the web, but never put those in the repository. Label a picture by what differs in it.

Passing outside KSP proves nothing about KSP. Say in every report what ran in the game and what didn't.

## Asking for the KSP run
One request for everything that needs KSP, as a review on the pull request: commit, what it contains, pass marks in numbers, minutes, what was tested without KSP, what only KSP can show, and the files that go into the game. Put the quickest test that could fail first. Don't push to that branch while it runs; go on upon another branch.

## Traps already paid for
- The same hull is heavier in the rules than in the water when two files each work out its shape. Use `HullForm` for both.
- Ships with long, undivided rooms barely list and take an hour to go down. Once half her weight in water is aboard, bulkheads give way; that sinks her in minutes.
- Closed hangar or house sides add buoyancy high up; without them large ships turn over too early.
- BDArmory adds armor weight by the part's box, thousands of tonnes on a ship. Take it off again.
- A part's first collision shape is a trigger until its modules have started.
- Deck aircraft slide on a rolling ship. Lash them when their brakes are on.
- The window's short rule for torpedoes and the flooding simulation drift apart on the largest ships. Compare both for every preset.
