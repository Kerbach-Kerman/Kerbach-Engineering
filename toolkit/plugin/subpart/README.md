# The designed submarine at sea

**State, 2 January 2027. Second run in KSP (commit 9c41adf): Type VIIC, XXI and XXIII passed everything: periscope depth, 60 and 100 m held within .3 m, blown up in about a minute, Type XXIII crushed at 266 m. The I-400 swung between 19 and 27 m with 20.8 m ordered. All four swung 2 to 3 m wider than in the simulation. Corrected since, not run again yet: nearing the depth ordered, a long boat levels off earlier.** The part is `kerbachShipDesign_hull` with a design that begins with `kind:sub`.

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
Boats in KSP are slower to begin and to stop pitching than `m L L .055` says. With .3 instead, a tenth of the pitching lost each second, and KSP's air drag (about 15 kN on the Type VIIC at 8.4 m/s, also under water), the simulation comes near the depths measured in KSP for the three smaller boats, and roughly for the I-400. That is a fit, not a cause: the shapes that KSP gets would give .045. `ship dives` now writes down KSP's real figure. `DiveTests` sails every boat with the quick and with three slow ones, and she must settle in all of them.

KSP runs: `../qa/run_submarines.cfg`, `../qa/run_submarines_2.cfg`, then `../qa/run_submarines_3.cfg` for the change after the second run.
