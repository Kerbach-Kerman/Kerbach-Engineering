# The designed ship: one part for KSP
`kerbachShipDesign_hull` is a whole carrier in one part, designed in a window. Rules, shapes and window come from [../shipdesign](../shipdesign/README.md); here is what makes them a part that floats, drives, carries aircraft, burns and sinks. It follows the five trials of [../shiptest](../shiptest/README.md).

| File | What |
|---|---|
| ShipPart.cs | The part's module `KerbachShip`: shape, weight and price from the design; in flight engines, rudder, water inside, fire, saving |
| ShipDesigner.cs | The window in the hangar, undo, own presets, the list of saved aircraft |
| ShipGuns.cs, GunAssembly.cs | The main guns as parts of their own: which stand on deck, their place, paint and limits, the hull's weight without them, the magazine. GunAssembly.cs writes them into the craft's text, without calls into the game |
| ShipAfloat.cs | What any kind of ship is at sea: the calls that ShipPart.cs makes. A kind inherits it and overrides what differs |
| ShipBody.cs | A design turned into what floats: hull, rooms, pumps, engines, hit points. No calls into the game |
| Flooding.cs, Drive.cs, Fire.cs, Stow.cs, Lashing.cs, CraftList.cs | Water in the rooms, engines and propellers, bombs and fire, an aircraft written down, lashings, a saved craft's size and weight. No calls into the game |
| ShipEffects.cs, Wake.cs | For the eye only: flames and smoke while she burns, smoke from a burnt-out wreck, foam along her sides and behind her. Wake.cs makes the foam's shape without calls into the game. The fire itself is [../fire](../fire/README.md) |
| ShipScars.cs | The holes that bombs and torpedoes leave on the skin, drawn by ../marks |
| Anchor.cs | Stops her and holds her on her place. No calls into the game |
| ShipHits.cs | BDArmory's explosions and shells become holes, fire and lost hit points |
| ShipHangar.cs, ShipParking.cs | Takes an aircraft below deck and brings it back; lashes down what stands on deck with its brakes on |
| ../../ship_designer_parts.py | Writes the model, its pictures and the .cfg |
| build.sh | KerbachShips.dll. Build ../water first: this needs its KerbachWater.dll, and BDArmory needs to be installed |
| ../qa/run_ship_looks.cfg | Three ships for the eye: lines on deck from near and far, foam, flames, smoke, and whether KSP calls her splashed |
| ../qa/run_ship_guns.cfg | Guns put on deck in the hangar, then fired by BDArmory at 2, 4 and 8 km |
| ../qa/run_ship_designed.cfg | Eight tests for KerbachQA: the window, floating, speed, aircraft on deck and below, bombs, torpedoes and sinking |

## Several kinds of ship
The part, its window and ShipPart.cs serve every kind. A saved design that begins with `kind:dd` or `kind:sub` belongs to that kind, one without is a carrier. A kind brings three classes, found by themselves when the plugin starts:
1. `ShipKind` (../shipdesign/Kinds.cs): key, title, the window's `DesignFamily` (first tab called "real"), the first design.
2. `ShipPlan` (../shipdesign/ShipPlan.cs): weight, centre of mass, cost, size and model of one design.
3. `ShipAfloat`, with a constructor that takes its plan and a `ShipModel`. `Flood`, `Weigh`, `Push`, `Write` and `Read` are where a kind adds water, forces and saved text of its own.

`build.sh` and `tests/compile.sh` take the folders destroyerdesign, destroyerpart, subdesign and subpart along when they exist. `../shipdesign/tests/kinds.sh` checks all kinds behind the one window.

Made so far: destroyers ([../destroyerdesign](../destroyerdesign/README.md)) and submarines ([../subdesign](../subdesign/README.md), [../subpart](../subpart/README.md)).

## Checks without KSP
- `tests/run.sh REPO`: the eleven ready-made ships on a simulated sea. They lie as deep, are as steady and run as fast as the window says; one torpedo doesn't sink any; enough of them do. `CASES="wake anchor"` checks the foam's shape and the anchor.
- `tests/mounts.sh MANAGED`: every destroyer's guns read by the real gun designer: same weight, price, shells and size, room to turn, right way round; guns put on a craft's text and taken off. With a file's name it writes ships for the picture script.
- `tests/compile.sh REPO UNITY HARMONY_DLL`: compiles against Unity's real interface and hand-written stand-ins for KSP and BDArmory. The real build can still find more.

## Torpedoes on one side, amidships first, that each ship survives
"Survives" means still afloat after 20 minutes of game time at 60 times flooding speed.

| Ship | Survives here | The window says | One more: gone after, at 60 times real speed |
|---|---|---|---|
| Casablanca | 1 | 0 | 121 s |
| Independence | 2 | 1 | 128 s |
| Ark Royal | 3 | 2 | 344 s |
| Yorktown | 4 | 3 | 634 s |
| Illustrious | 5 | 7 | 479 s |
| Shōkaku | 2 | 3 | 402 s |
| Essex | 4 | 4 | 789 s |
| Lexington | 7 | 5 | 1107 s |
| Shinano | 6 | 7 | 747 s |
| Midway | 5 | 7 | 881 s |
| Forrestal | 8 | 12 | 838 s |

Flooding is tuned by three numbers in ShipBody.cs: `leak`, `through` and the pumps, which grow with the ship's weight. The rule in the window is simpler. It still promises too much for Midway and Forrestal.

## Anchor and saving
KSP refuses to save a craft on the water above .3 m/s, rising and sinking included (read in its code 2027-01-01), and a large ship takes minutes to run out. "Anchor: down" in her menu (also an action for a key) stops her at no more than .6 m/s2, 34 s and some 220 m from 16 m/s, then holds her on her place and calms her rolling. The engines rest meanwhile. "Saving the game" says whether she lies still. The anchor is saved too. Hit marks are not: a loaded ship has clean skin, but her damage inside is kept.

## Lines on deck, foam and fire
- From a few hundred metres the white and dark stripes on a flight deck are thinner than a dot of the screen. Then only single dots hit them, and the deck sparkles. So stripes have surfaces of their own, `mark` and `wire`, whose color fades into the deck's between one dot and a quarter of a dot, and then they aren't drawn.
- The foam is one flat mesh of at most some 1,300 triangles, made anew ten times a second. It lies .2 m over the sea and a little higher from far away. Its shader knows no light, so the plugin darkens it at night. It fades 100 s after she has passed. A dived submarine leaves none.
- Flames and smoke are KSP's own emitters with the pictures of our bombs: one to three places, the newest bombs' first. Nothing burns under water.
- KSP calls a launched ship PRELAUNCH until she moves. After three seconds afloat at her own draft the plugin sets SPLASHED.
- Widths, sizes and times are guesses by eye.

## Not built yet
Guns fire only on destroyers (main guns) and carriers (100 to 133 mm), see `../../guide/ships.md`; the others are plain shapes. No crew seats; the engines use no fuel; no research locks. Three paints are plain color on two gray pictures; the arctic camouflage is a third picture, 128 m wide, that the part puts on by itself.
