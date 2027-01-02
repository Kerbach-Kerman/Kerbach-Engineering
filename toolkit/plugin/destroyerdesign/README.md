# Ship designer: destroyers

**State, 2 January 2027: passed in KSP, first run at `b6ad84b` (6 of 7, the seventh was the test's own fault), rest at `9c41adf` (2 of 2): eleven ships in the hangar, the window with a destroyer's tabs, Fletcher and V class afloat, at full speed, hit and sunk, Fletcher bombed and burnt out. Not tested in KSP: a second bomb on a ship still alive, armor-piercing bombs in the machinery, the other ships at sea.** A destroyer is a design of the one ship part (../shippart), its line begins with `kind:dd`. How a kind of ship joins: [../shippart/README.md](../shippart/README.md). Real figures and sources: [destroyer-figures.md](../../../docs/research/destroyer-figures.md).

| File | What it does |
| --- | --- |
| DestroyerDesign.cs | A destroyer as one line of text, twelve ready-made ships, all figures, faults with their cures |
| DestroyerPlan.cs | Where guns, tubes, funnels, bridge and houses stand along her deck |
| Antisub.cs | Depth charges, throwers, Hedgehog and listening gear, and how likely an attack sinks a submarine. Made to be used for submarines too |
| DestroyerBuilder.cs | Meshes in nine surfaces and convex collision shapes |
| DestroyerTrial.cs | The damage test, and the rules for rooms, fire and a broken back that the ship at sea shares |
| DestroyerFamily.cs, DestroyerSketch.cs | The window's tabs and its drawing |
| DestroyerShipPlan.cs | What the part needs to know of a design |
| ../destroyerpart/DestroyerBody.cs | The ship at sea: floats, drives, floods, burns, breaks |

Pictures: [from ahead](../../../previews/destroyers_bow.jpg), [from the side, one scale](../../../previews/destroyers_side.jpg), [from astern](../../../previews/destroyers_stern.jpg), [four from nearer](../../../previews/destroyers_close.jpg), [the window](../../../previews/destroyer_window.png). Guns and tubes in them are plain shapes.

## Checks without KSP (Mono; pictures need `pip install bpy numpy pillow`)
- `tests/rules.sh`: nine gun mounts within 17 % of real ones; the twelve ships against real figures; 3,000 random designs; faults and cures.
- `tests/ships.sh - test`: every ship displaces her weight and is as steady as the rules say; no face turned inwards; nothing on deck stands in anything else. At most 30,000 triangles.
- `tests/trial.sh`: the window's damage test. `tests/window.sh MANAGED - test ""`: 556 choices and 250 mixed designs in the real window code; changing a design takes 3 ms.
- `../destroyerpart/tests/run.sh`: all twelve sailed, bombed and sunk on the simulated sea. `CASES` and `SHIPS` split it; all of it takes some five minutes.

| Ship | Weight, real | Knots loaded / on trials, real | Torpedoes to one side: window, simulated sea |
|---|---|---|---|
| V class | 1,478 t, 1,490 | 31.1 / 34.5, 34 | 0, 0: her back breaks |
| Clemson | 1,451 t, 1,329 | 31.3 / 34.9, 35.5 | 0, 0: her back breaks |
| Fubuki | 2,446 t, 2,097 as designed | 34.9 / 38.0, 38 | 1, 1 |
| Le Fantasque | 3,474 t, 3,417 | 37.8 / 40.5, 37 | 1, 1 |
| Gnevny | 2,266 t, 2,039 | 36.7 / 39.9, 37 | 1, 0: sinks after 7 hours without power |
| Soldati | 2,409 t, 2,460 | 33.1 / 36.6, 35 | 1, 1 |
| Tribal | 2,530 t, 2,560 | 32.7 / 35.4, 36 | 1, 1 |
| Hunt II | 1,467 t, 1,605 | 25.8 / 27.4, 27 | 1, 0: sinks after 7 hours without power |
| Z23 | 3,528 t, 3,605 | 35.0 / 38.6, 36 | 1, 1 |
| Fletcher | 2,951 t, 2,965 | 34.0 / 36.7, 36.5 | 2, 2 |
| Akizuki | 3,636 t, 3,700 | 31.8 / 35.7, 33 | 1, 1 |
| Gearing | 3,414 t, 3,520 | 32.4 / 35.3, 36.8 | 1, 1 |

## Known to be off
- Fubuki (+17 %), Gnevny (+11 %) and Clemson (+9 %) weigh more than the books say, the Hunt less (−9 %). Fubuki's book figure is the design's: the real ships came out heavier, were too weak, and were rebuilt.
- Range is the weakest rule: from about a third short (Akizuki 5,500 nm instead of 8,300, Fletcher 4,600 instead of 6,500) to half too long (Le Fantasque 4,400 instead of 3,000).
- The raised forecastle is drawn, but as hull it is not watertight: she floats and floods up to her main deck.
- The rudder's area at sea is about half a real one's. That is a correction of the water model, which was made for full hulls and lets slender ones turn too easily; with it she turns in the window's circle.

## Not built yet
Light guns, torpedo tubes, depth charges and mines are shapes and weight only. The main guns are built as parts that fire (../../guide/ships.md) but haven't been run in KSP. No crew seats, no fuel use, no research locks but the guns'; the same as on the carriers.
