# The designed submarine at sea

**State, 2 January 2027: passed in KSP. Type VIIC, XXI, XXIII and I-400 dive, hold periscope depth, run dived within 10 % of the window's speed, hold 60 to 100 m under way and stopped, and come up with every bottle open. The Type XXIII was crushed at 266 m. VIIC and I-400 ran with the steering as it is now, XXI and XXIII with the one before; the other nine boats have only been in KSP's hangar.** The part is `kerbachShipDesign_hull` with a design that begins with `kind:sub`.

| File | What it does |
| --- | --- |
| Diving.cs | Main tanks with air and vents, quick-diving tank, trimming, planes, compressed air, battery, snorkel, rooms that flood, and the depth at which the hull gives way. No calls into the game |
| SubBody.cs | The boat as the ship part sees her: weight, forces, damage (`ShipAfloat`) |
| KerbachSubmarine.cs | The orders and displays in the part's menu. Hidden when the design is another kind of ship |
| tests/run.sh | Dives the thirteen boats without KSP. `BOATS="Type VIIC;Type XXI"` chooses, `TRACE="Type VIIC"` shows one dive step by step |

## How she is driven
- **Depth ordered** is a slider, 0 to the depth that crushes her, measured at the keel. Below half the periscope depth means: to the surface. Throttle and rudder as on other ships.
- **Periscope depth, Crash dive!, Surface, Blow all tanks** are buttons, and can be put on action groups. Crash dive floods the quick-diving tank and goes down steeper. Blowing uses up the compressed air, and that comes back only while the diesels can breathe.
- Diesels run on the surface, and at periscope depth with a snorkel. Deeper, the battery drives her. When it is empty she comes up by herself.
- **Battery, times real speed** (10 at first): a real battery lasts a day at slow speed, too long for a game.
- A hit that tears the pressure hull open fills a room; below her safe depth the hull creaks; a shaken hull gives way earlier.

## From the simulation (Kerbin's sea of 1.000 t/m3)
| Boat | Tower under after | Knots dived, window | Crushed at, window |
|---|---|---|---|
| Type VIIC | 22 s | 7.8, 7.7 | 273 m, 270 |
| Type UB III | 27 s | 8.6, 8.5 | 120 m, 118 |
| E class | 27 s | 9.4, 9.3 | 108 m, 105 |
| Surcouf | 44 s | 8.4, 8.4 | 145 m, 141 |
| T class | 33 s | 8.4, 8.3 | 181 m, 178 |
| Type IXC | 20 s | 7.7, 7.7 | 291 m, 289 |
| S class | 28 s | 8.4, 8.4 | 207 m, 205 |
| B1 type | 44 s | 7.6, 7.5 | 193 m, 189 |
| Balao class | 39 s | 9.4, 9.4 | 308 m, 305 |
| I-400 type | 56 s | 6.8, 6.7 | 264 m, 260 |
| Type XXI | 25 s | 17.5, 17.4 | 341 m, 337 |
| Type XXIII | 18 s | 13.8, 13.7 | 265 m, 263 |
| Tang class | 33 s | 16.8, 16.7 | 280 m, 277 |

Undamaged, every boat went less than 4 m past the depth ordered and never more than 7 degrees down.

The water model (../water/WaterHull.cs) has a switch for this, `dives`. Off, it changes nothing for other ships.

## Simulation and KSP
Boats in KSP swing 1 to 3 m wider around the depth ordered than in the simulation. Why is not known. It is not the turning inertia: KSP has .048 (I-400) and .043 (Type VIIC) times mass times length squared, our simulation .055. It is not KSP's angular drag either, which is next to nothing, nor the weight, which fits at 100 m. A hull with .3 that also loses a tenth of its pitching each second swings about as wide as KSP's, so `DiveTests` sails every boat with such slow hulls, too, and she must settle. With that the I-400 went 2.8 m past the order in KSP (the slow hulls: at most 2.6).

KSP's own air drag also acts under water, .2 kN for each (m/s)2 on the Type VIIC; the boats run up to 9 % slower for it. Left as it is.

Little to spare: the I-400 rises 1.5 m above periscope depth before she settles, just the limit of the test, because the trim she took on while sinking (`heldFor`) runs back slowly.

KSP runs: `../qa/run_submarines.cfg`, `../qa/run_submarines_2.cfg`, then `../qa/run_submarines_3.cfg` for the change after the second run.
