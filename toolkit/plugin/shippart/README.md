# The designed ship: one part for KSP
`kerbachShipDesign_hull` is a whole carrier in one part, designed in a window. Rules, shapes and window come from [../shipdesign](../shipdesign/README.md); here is what makes them a part that floats, drives, carries aircraft, burns and sinks. It follows the five trials of [../shiptest](../shiptest/README.md).

| File | What |
|---|---|
| ShipPart.cs | The part's module `KerbachShip`: shape, weight and price from the design; in flight engines, rudder, water inside, fire, saving |
| ShipDesigner.cs | The window in the hangar, undo, own presets, the list of saved aircraft |
| ShipBody.cs | A design turned into what floats: hull, rooms, pumps, engines, hit points. No calls into the game |
| Flooding.cs, Drive.cs, Fire.cs, Stow.cs, Lashing.cs, CraftList.cs | Water in the rooms, engines and propellers, bombs and fire, an aircraft written down, lashings, a saved craft's size and weight. No calls into the game |
| ShipHits.cs | BDArmory's explosions and shells become holes, fire and lost hit points |
| ShipHangar.cs, ShipParking.cs | Takes an aircraft below deck and brings it back; lashes down what stands on deck with its brakes on |
| ../../ship_designer_parts.py | Writes the model, its two gray pictures and the .cfg |
| build.sh | KerbachShips.dll. Build ../water first: this needs its KerbachWater.dll, and BDArmory needs to be installed |
| ../qa/run_ship_designed.cfg | Eight tests for KerbachQA: the window, floating, speed, aircraft on deck and below, bombs, torpedoes and sinking |

## Checks without KSP
- `tests/run.sh REPO`: the eleven ready-made ships on a simulated sea. They lie as deep, are as steady and run as fast as the window says; one torpedo doesn't sink any; enough of them do.
- `tests/compile.sh REPO UNITY HARMONY_DLL`: compiles against Unity's real interface and hand-written stand-ins for KSP and BDArmory. The real build can still find more.

## Torpedoes on one side, amidships first, that each ship survives
"Survives" means still afloat after 20 minutes of game time at 60 times flooding speed.

| Ship | Survives here | The window says | One more: gone after, at 60 times real speed |
|---|---|---|---|
| Casablanca | 2 | 0 | 31 s |
| Independence | 2 | 1 | 259 s |
| Ark Royal | 3 | 2 | 362 s |
| Yorktown | 4 | 3 | 906 s |
| Illustrious | 5 | 7 | 1022 s |
| Shōkaku | 2 | 3 | 360 s |
| Essex | 4 | 4 | 571 s |
| Lexington | 7 | 5 | 752 s |
| Shinano | 6 | 7 | 725 s |
| Midway | 3 | 7 | 979 s |
| Forrestal | 5 | 12 | 796 s |

Flooding is tuned by two numbers in ShipBody.cs, `leak` and `through`. The rule in the window is simpler. It promises too much for Midway and Forrestal; still to be brought together.

## Not built yet
Guns are plain shapes and don't fire; no crew seats; the engines use no fuel; no research locks. Three paints are plain color on two gray pictures; the arctic camouflage is a third picture, 128 m wide, that the part puts on by itself.
