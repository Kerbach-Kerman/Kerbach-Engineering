# Ship designer: submarines

**State, 2 January 2027: all thirteen boats passed the hangar test in KSP (weight, price, size, undo, saving). Their looks are right in the pictures of the second run, except the bows, which the camera cut off. The boat at sea: see ../subpart.** A submarine is a design of the one ship part (../shippart), its line begins with `kind:sub`. How a kind of ship joins: [../shippart/README.md](../shippart/README.md). How she dives: [../subpart/README.md](../subpart/README.md). Real figures and sources: [submarine-figures.md](../../../docs/research/submarine-figures.md).

| File | What it does |
| --- | --- |
| SubDesign.cs | A submarine as one line of text, thirteen ready-made boats from 1914 to 1951, all figures, faults with their cures |
| Torpedoes.cs | Thirteen real torpedoes. Made to be used by other ships too |
| SubForm.cs, SubPlan.cs | The body's shape; what the part needs to know of a design |
| SubBuilder.cs | Meshes: body, casing, tower or sail, guns, hangar, planes, rudders, screws; and seven convex collision shapes |
| SubTrial.cs | The damage test: depth charges, Hedgehog or a homing torpedo, and what sinks her minute by minute |
| SubFamily.cs, SubSketch.cs, SubKind.cs | The window's tabs, its drawing cut open, and the entry among the kinds of ship |

Pictures: [from ahead](../../../previews/submarines_bow.jpg), [from the side, one scale](../../../previews/submarines_side.jpg), [stern](../../../previews/submarines_stern.jpg), [towers](../../../previews/submarines_towers.jpg), [the window](../../../previews/submarine_window.png).

## Checks without KSP (Mono; pictures need `pip install bpy numpy pillow`)
- `tests/rules.sh`: the thirteen boats against real figures: weight within 5 %, draft 15 %, speed 7 %, dived 13 %; 400 random designs, and every cure cures.
- `tests/boats.sh - test`: every boat and 150 random ones: closed shapes, no face turned inwards. At most 12,430 triangles.
- `tests/window.sh MANAGED - test ""`: 520 choices and 250 mixed designs in the real window code; changing a design takes 1 to 2 ms.
- `../subpart/tests/run.sh`: all thirteen dived, stopped, blown up, hit and crushed on the simulated sea.

## Known to be off
- Draft: Surcouf 12 % too little, Balao 11 %, I-400 and the S class 10 %.
- Distance under water: Balao 64 % too far, Type XXIII 37 %, UB III 26 %; Surcouf 25 % too short.
- Crew of the E class: 45 instead of 30. The rule is made for boats of the Second World War.

## Not built yet
Torpedoes, guns, mines and aircraft are shapes and weight only. Nothing drops depth charges yet; other explosions near her hull count. No crew seats, no fuel use, no research locks; the same as on the carriers.
