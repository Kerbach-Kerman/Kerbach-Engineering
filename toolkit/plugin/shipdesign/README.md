# Ship designer: carriers

**State, 1 January 2027: rules and shapes are written and checked outside KSP. There is no window and no part yet, and nothing here has run in KSP.** Scope and figures: [ship-designer-scope.md](../../../docs/research/ship-designer-scope.md). The trials it builds on: [../shiptest](../shiptest/README.md).

| File | What it does |
| --- | --- |
| ShipDesign.cs | A ship as one line of text, the eleven ready-made carriers, and all figures. Taken over from mockup/ship-rules.js |
| ShipDamage.cs | The window's quick damage test, and faults with their cures |
| HullForm.cs | The lines of the hull: how wide she is at any place. Drawing, floating and hits are to use this one shape |
| ShipBuilder.cs | Meshes, places for guns, convex collision shapes |
| mockup/ | The clickable mock-up. Change a rule there and here; tests/rules.sh finds the difference |

Pictures: [Essex](../../../previews/ship_essex_shapes.jpg), [six others](../../../previews/ship_carriers_shapes.jpg). The paint in them and the guns are stand-ins.

Checks without KSP (Mono and node; the pictures need `pip install bpy numpy pillow`):
- `tests/rules.sh`: 1,511 designs, every figure, damage test, fault and cure as in the mock-up, also on a PC that writes 1,5.
- `tests/ships.sh - test`: the eleven carriers and 65 other designs without a fault of their own. Each displaces its weight within 1 %, and the eleven are as steady as the rules say within 1 %. No face turned inwards, at most about 10,400 triangles, 22 ms a ship.
- `tests/ships.sh OUT.json Essex`, then `tests/ship_preview.py OUT.json OUT.jpg`: pictures.

The hull is solved for two things: her weight, and the height of the metacentre that the rules count on. A very fine ship therefore gets V-shaped sides. Real lines were not copied, so the hulls of one length and fullness look alike.

Next: the window, then the part with floating, damage, hangar and fire from the trials.
