# The ship designer
One part, `kerbachShipDesign_hull`, is a whole aircraft carrier, destroyer or submarine of the player's own design. This page says how the pieces fit; details and figures stand on the pages it links to. To make a new kind of ship, follow the skill `kerbach-build-ship`. Folders are under `toolkit/plugin/`. Metres and tonnes.

**State, 1 January 2027: checked outside KSP. The carriers' run in KSP has been asked for; destroyers, submarines and the newer pumps haven't been run in KSP.** What was proven in KSP are the trials with a plain hull ([shiptest](../plugin/shiptest/README.md)): one part can float, steam, flood, list, burn, sink and carry aircraft.

## For the player
1. Put down "Designed Ship". The window opens; "Design ship" in the part's menu brings it back.
2. The first tab has the kind of ship and the real ships to start from. Every other tab changes one thing, and the drawing lights up what it is about.
3. The bars on top show weight, room and steadiness. What doesn't fit is listed with a button that cures it.
4. The last tab hits her with bombs, torpedoes or depth charges before the enemy does.
5. On the water: throttle and rudder as on any craft. Carriers take aircraft below from the hull's menu and lash down what stands on deck with its brakes on. Submarines have a slider for the depth and buttons for periscope depth, crash dive, surface and blowing the tanks.

KSP launches from the runway and the pad only. Getting a ship onto the water takes Vessel Mover or KSP's own set-position cheat.

## Where things are
| | Carriers | Destroyers | Submarines |
| --- | --- | --- | --- |
| Rules, shapes, window | [shipdesign](../plugin/shipdesign/README.md) | [destroyerdesign](../plugin/destroyerdesign/README.md) | [subdesign](../plugin/subdesign/README.md) |
| At sea | [shippart](../plugin/shippart/README.md) | `destroyerpart/DestroyerBody.cs` | [subpart](../plugin/subpart/README.md) |
| Ready-made | 11 | 12 | 13 |
| Real figures | [scope page](../../docs/research/ship-designer-scope.md) | [figures](../../docs/research/destroyer-figures.md) | [figures](../../docs/research/submarine-figures.md) |
| Saved line begins with | no kind | `kind:dd` | `kind:sub` |
| How she looks in flight: lines, foam, fire | `qa/run_ship_looks.cfg` | the same | the same |
| KSP run | `qa/run_ship_designed.cfg` | `qa/run_destroyers.cfg` | `qa/run_submarines.cfg` |

Shared by all: the part's module and window (`shippart/ShipPart.cs`, `ShipDesigner.cs`), flooding, fire and engines (`shippart/`), the drawing tools (`shipdesign/ShipKit.cs`), and the water ([water](../plugin/water/README.md)). `toolkit/ship_designer_parts.py` writes the model frame, the paint and the .cfg; never edit `designed_ships.cfg` by hand.

## Rules that hold for every kind
- The saved line, part name, module names and paint names never change once released: saved craft hold them.
- A line of a kind that this version doesn't know stays as it is; a carrier stands in for her.
- Weight, draft and steadiness of the drawn ship, the floating ship and the window are the same figures. A change to one is checked against the others.
- Countries and styles are looks. They change no figure.
- Put the anchor down before saving the game at sea; KSP refuses to save a moving craft.
- Fire, smoke and foam are only for the eye (`shippart/ShipEffects.cs`, `Wake.cs`). They follow the ship's own fire and speed and change nothing. Flames and smoke are moving pictures that `plugin/fire` places, usable for anything that burns. Seen in KSP on 2027-01-01, by day.
- Flooding runs at 60 times real speed in the KSP tests, or a sinking takes hours.

## Checks without KSP, for all kinds together
`shipdesign/tests/kinds.sh`, `shippart/tests/compile.sh`, then each kind's own scripts, listed on its page.

## Guns that fire: destroyers' main guns, run in KSP; carriers' heavy guns, not yet
- Each main gun of 100 to 150 mm is a part of its own, a ship mount of the gun designer (`guns.md`, SHIPS' GUNS). The window puts them on deck when the ship is put down and changes them with the design; "Put the guns on deck" does it again, also for ships saved before. One Ctrl+Z takes back the design and its guns.
- `ShipPlan.DeckGuns` says which guns a design has: place, limits of turning, weight, shells. A kind that wants firing guns overrides it and `Model(apart)`. Destroyers (`DestroyerShipPlan.cs`) and carriers (`CarrierPlan` in `ShipPlan.cs`) do.
- The hull gives the weight and price of every gun on deck up, so the whole ship weighs and floats as designed. Where no gun stands she draws the plain one.
- The shells lie in the hull (`KerbachShip127Ammo` and so on). A burnt-out ship's magazine is shut. A gun that was shot away is gone with its weight.
- The guns need the research options `kerbachOption_gunShipMount` and, above 120 mm, `kerbachOption_gunShipLarge`. Until then they stay shapes.
- The hull has BDArmory's weapon manager and ship pilot, set to 9 km for guns and 16 km for looking.
- First KSP run, 2027-01-01: all guns fire and hit at 2, 4 and 8 km, nothing breaks, she floats as designed, burnt out she falls silent. The mounts wobbled, so they got a rigid joint to the deck (`guns.md`). Second run the same day: lean .000 degrees, mounts move less than 2 mm, 30, 25 and 10 of Fletcher's 85 shells hit at 2, 4 and 8 km, 13 of Fubuki's 42 at 4 km. The test's figures to the side were wrong beyond 2 km and are corrected, not yet run.
- BDArmory aims at the target's centre of mass, on a destroyer about 3 m over the keel and just under water. At 2 km a shell falls at 1 degree, so about half must fall short. Judge aim by height and side where the path crosses the upright plane through the target, never by the distance to her hull.
- A shell that strikes counts twice on a ship: its hole by caliber, and its charge as a small bomb of unknown kind.
- Without KSP: `shippart/tests/mounts.sh`. In KSP: `qa/run_ship_guns.cfg`.

### Carriers' heavy guns, NOT RUN IN KSP YET
- All single and twin mounts of 100 to 133 mm. Smaller ones, Lexington's 203 mm guns (they wait for the cruisers) and light guns (they wait for the flak battery) stay shapes.
- Two words at the end of the saved line, `e1` and `e2`: single and twin mounts open (0) or closed (1). A line without them reads as open singles and closed twins. They change no figure of the ship: the ship counts a fixed weight for each mount, so a heavier house leaves less for shells, 400 a barrel instead of 450 (our choice). The country decides the look of the house and the barrel's length. Lexington's L/25 guns become L/38, because the gun designer begins at L/30.
- BDArmory holds fire only where a collision shape is in the way, and a carrier has none for hangar walls, funnels, sponsons and lift brackets. So `ShipBuilder.Limits` ends each gun's turn where a LEVEL shot would pass through one of them. Guns at the deck edge therefore fire to their own side only, mostly 75 to 85 degrees ahead and astern of abeam, 40 to 70 beside a lift. Twins beside the island also fire across the deck.
- `ShipBuilder.Along` places the sponsons clear of each other, of lifts and funnels. On a deck edge that is too crowded the last guns stay shapes. Before this, two of Forrestal's sponsons stood under her angled deck and a third too close to it.
- Parts on the ready-made ships: most on Midway, 18 guns and the hull.
- In KSP: `qa/run_carrier_guns.cfg`.

### Side lifts within the deck, NOT RUN IN KSP YET
- The word `lf` at the end of the saved line: lifts at the deck's edge stick out (0, as in every older line) or lie within the deck with their outer side flush with its edge (1).
- `ShipDesign.SideLifts` says where they are, for the builder, the drawing and the faults. A lift within the deck moves from the usual place to the nearest one clear of other lifts, the island and the guns beside it, catapults and barrier, with the hangar beneath. If neither side has one it sticks out, and the window shows a fault.
- It takes no room for guns at the edge and doesn't limit their fire. Gun platforms leave its opening in the side free while there is room. It counts .85 of a lift that sticks out, and one in the middle .62 (our choice): it takes some of the deck the flying needs.

NOT BUILT YET: submarines' guns, carriers' big guns, light guns, torpedo tubes and depth charges that work (they are shapes and weight), crew seats, fuel use, options locked by research other than the guns, spray, funnel smoke, engine sound.
