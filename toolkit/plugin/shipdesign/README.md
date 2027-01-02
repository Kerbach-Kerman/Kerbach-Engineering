# Ship designer: carriers

**State, 1 January 2027: rules, shapes and window are written and checked outside KSP. Nothing here has run in KSP.** The part that uses them is in [../shippart](../shippart/README.md). Scope and figures: [ship-designer-scope.md](../../../docs/research/ship-designer-scope.md). The trials it builds on: [../shiptest](../shiptest/README.md).

| File | What it does |
| --- | --- |
| ShipDesign.cs | A ship as one line of text, the eleven ready-made carriers, and all figures. Taken over from mockup/ship-rules.js |
| ShipDamage.cs | The window's quick damage test, and faults with their cures |
| HullForm.cs | The lines of the hull: how wide she is at any place. Drawing, floating and hits are to use this one shape |
| ShipBuilder.cs | Meshes, places for guns and how far each may turn, convex collision shapes |
| ShipPlan.cs | What the real part needs to know; `CarrierPlan.DeckGuns` makes her heavy guns real ones |
| ShipFamily.cs, ShipSketch.cs | The window's tabs and its drawing |
| mockup/ | The clickable mock-up. Change a rule there and here; tests/rules.sh finds the difference |

Pictures: [Essex](../../../previews/ship_essex_shapes.jpg), [six others](../../../previews/ship_carriers_shapes.jpg), [all eleven from the side](../../../previews/ship_carriers_side.jpg), [island styles](../../../previews/ship_island_styles.jpg) and [their outlines](../../../previews/ship_island_outlines.png). The paint in them and the guns are stand-ins.

## Island styles

"No island" (a flush deck, below) or one of seven by country; any of them on any ship. The country is only looks: island size and the funnel's place decide weight, height and deck room, the same for every country. They keep to the real ships' proportions and aren't exaggerated to tell them apart.

All of them carry what such islands had: bridge windows with posts between the panes, doors, portholes, ladders, railings, life rafts, searchlights, signal lines, aerials, range finders, steam pipes and walks on the funnel (`ShipKit.cs`, which the builders of other ships use too). Where each one sits is ours; what there was follows descriptions of Essex, Illustrious, Taiho, Joffre and Aquila.

| Style | After | Seen from far away | Our own guess |
| --- | --- | --- | --- |
| American | Essex | broad stepped block, thick short funnel in it | |
| British | Illustrious | low with round ends, slim tall funnel standing clear, two masts | |
| Japanese | Taiho | tower of many floors, funnel leaning out by 26 degrees | |
| German | Graf Zeppelin (never finished) | long and low, round hoods over the directors, funnel cap bent aft | sizes |
| French | Béarn and the Joffre design | stands outside the deck on a slotted chamber, wide funnel narrowing upwards, short tower with two directors over each other | how the two are put together |
| Russian | Chapayev-class cruisers: the unbuilt Project 71 was to follow them | slim cone of a tower, two raked funnels | most of it: no source we found shows that island |
| Italian | Aquila (never finished) | tall round tower, gap, one large upright funnel | walks round the tower, sizes |

**No island**, after Ryūjō, Zuihō and Hōshō: nothing stands on the flight deck. The ship is steered from a wide glazed bridge under the front of it, set back from the bow. The flying is directed from a platform at its starboard edge, with a director and a searchlight; a lookout's platform is to port. The funnels come out of the starboard side and bend down. Radio masts at the edges are folded out, as for flying. With a closed bow there is no room under the front, so the bridge moves into a longer platform at the edge. Sources: the English Wikipedia's pages on Ryūjō ("just under the forward lip of the flight deck" in a long glassed-in "greenhouse", two funnels curved down) and Hōshō (island removed in 1924, flight control from a platform at the deck's side). Our own guess: sizes, the lookout's platform and the masts' shape. Picture: [no island](../../../previews/ship_no_island.jpg).

The funnel stands in the island, is bent over the side, or stands by itself. The last is Lexington's: without it no style can show her funnel. Bent funnels are upright pipes on American ships and point down on Japanese ones.

Checks without KSP (Mono and node; the pictures need `pip install bpy numpy pillow`):
- `tests/rules.sh`: 1,511 designs, every figure, damage test, fault and cure as in the mock-up, also on a PC that writes 1,5.
- `tests/ships.sh - test`: the eleven carriers and 65 other designs without a fault of their own. Each displaces its weight within 1 %, and the eleven are as steady as the rules say within 1 %. No face turned inwards, at most about 22,000 triangles with plain guns on her, 40 ms a ship. Every island style with every place of the funnel on five hulls: figures unchanged, the same ship when changed back, clear of lifts, standing on the deck. Side lifts within the deck on 76 ships: flush with the edge, clear of each other, the island and the guns.
- `tests/ships.sh OUT.json Essex`, then `tests/ship_preview.py OUT.json OUT.jpg`: pictures.

The hull is solved for two things: her weight, and the height of the metacentre that the rules count on. A very fine ship therefore gets V-shaped sides. Real lines were not copied, so the hulls of one length and fullness look alike.
