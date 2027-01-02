![A Spitfire built from the mod's parts, in flight](docs/showcase/banner.jpg)

# Kerbach Engineering

Design, build and fight with real military machines from 1914 to the early 1950s, in **Kerbal Space Program 1.12.5**. Everything is made at real-world size, with real thrust, weight and fuel use. Shooting works through BDArmory Plus.

**In development.** Aircraft are nearly complete and tanks and ships have a first version. Artillery, trucks and bases are still to come. There is no finished release yet, but you can [try it](#install).

[How far it is](#how-far-it-is) · [The plan](#the-plan) · [All parts](#all-parts) · [Install](#install)

## Design your own

Real machines are the presets. Start from one and change what you like, or start from nothing. The drawing and the figures follow every choice.

| Engines | Guns and turrets | Tanks |
| :---: | :---: | :---: |
| ![Engine designer: a V12 cut open, with supercharger and turbo](docs/showcase/designer-engine.jpg) | ![Gun designer: three .50 caliber guns in one part](docs/showcase/designer-gun.jpg) | ![Tank designer: a Sherman with crew, engine and ammunition](docs/showcase/designer-tank.jpg) |
| Radial and V engines, with cowling, radiator, supercharger and propeller | 7.5 to 120 mm, alone or several in one part, fixed or in a turret with its gunner | Hull, turret, tracks, crew and engine, with its own armor on every side |

![Three tanks with riveted, cast and welded armor](docs/showcase/tanks.jpg)

Tanks come with five complete presets and 28 real turrets. Riveted, cast and welded armor each look different.

## In the game

![Six pictures from KSP: a Spitfire taking off, a Zero's instrument panel, a Spitfire on floats, a Panther, a kerbal at a gun and a radar](docs/showcase/in-game.jpg)

*Pictures from KSP, taken during automatic test runs: a Spitfire taking off, the working dials of a Zero, a floatplane, a designed Panther, a gunner and an SCR-584 radar.*

## Build the whole aircraft

![The finished fighter on its landing gear](docs/showcase/fighter.jpg)

The engine and the cockpit of this Spitfire are ready-made parts. Everything else is procedural: you draw it in a window, or pull it into shape with handles right on the part.

![The same fighter taken apart, procedural parts in bare metal](docs/showcase/fighter-parts.jpg)

*In bare metal: the procedural parts.*

- **Fuselage**: draw each end's outline yourself, or let it match the part it is attached to. Add windows, gun bubbles and turret spots. Solid, hollow or a fuel tank.
- **Wing**: outline, sweep, bends, twist and airfoil, with ready-made airfoils, any NACA number or your own `.dat` file. Also makes tailplanes and fins.
- **Control surfaces**: snap into the wing's trailing edge and resize along with it.
- **Floats and boat hulls**: up to 30 m long, with water physics of their own.

![Bomb bay, cargo bay and rear cargo ramp with their doors open](docs/showcase/procedural-bays.jpg)

**Bays and ramps** with thick, ribbed, animated doors: on the belly, on top or at the tail.

| Landing gear, from a Camel's axle to a Tu-95's truck | Skins for every shape |
| :---: | :---: |
| ![Six procedural landing gears](docs/showcase/procedural-gear.jpg) | ![Six skins on a procedural fuselage](docs/showcase/procedural-skins.jpg) |
| **Camouflage that doesn't repeat** | **Hit marks that show what the shell did** |
| ![Camouflage running over the joints of a fuselage and its tail](docs/showcase/camouflage.jpg) | ![Holes, dents, scrapes and soot on a tank's front](docs/showcase/hit-marks.jpg) |

## A look at the parts

| Propeller engines | Jets, turboprops and rockets |
| :---: | :---: |
| ![Clerget 9B, Mercedes D.IIIa, Merlin 61 and R-2800 without cowls](docs/showcase/engines-propeller.jpg) | ![NK-12, YJ93, HWK 109-509A, Derwent V, Jumo 004 and Avon without cowls](docs/showcase/engines-jet.jpg) |
| **Fighter cockpits and engines** | **Bombers and attack aircraft** |
| ![P-40E, Corsair, MiG-15, Bf 109 G, Albatros and Zero noses](docs/showcase/cockpits-fighters.jpg) | ![B-17G, B-26, Tu-2, Mosquito, Beaufighter and Stuka noses](docs/showcase/cockpits-bombers.jpg) |
| **Guns and turrets** | **Bombs, rockets and torpedoes** |
| ![Tank guns, aircraft cannon, turrets and flexible mounts](docs/showcase/guns.jpg) | ![Bombs, torpedo, guided bomb and rockets](docs/showcase/stores.jpg) |

*Renders of the mod's own models and textures, not screenshots from the game. The pictures of the building parts, tanks, camouflage and hit marks above are renders too.*

## How far it is

| | What | State |
| :---: | --- | --- |
| ✅ | Ready-made engines, cockpits, guns, turrets and bombs | Work in KSP |
| ✅ | Procedural fuselages, wings, control surfaces, bays and landing gear | Work in KSP |
| ✅ | Engine designer and gun designer | Work in KSP. Jets can't be designed yet |
| 🧪 | Tank designer | First version. Drives, aims and fires in KSP; the newest turrets and paints have not been checked there yet |
| 🧪 | Floats and boat hulls | Passed one automatic test: floating, steering, takeoff and landing |
| 🧪 | Guided bombs, early anti-aircraft missiles and radars | Hit their targets in automatic tests, from a few distances only |
| 🧪 | Hit marks and the new camouflage | Seen working in test runs, not yet in long battles |
| 🧪 | Torpedoes | Built; a full run under water has not been tested |
| 🧪 | Carriers, destroyers and submarines | First version. They sail, dive, burn and sink, and the heavy guns of carriers and destroyers fire, proved in automatic tests. Light guns and torpedo tubes don't work yet |
| 🧪 | Bases | A trial passed: buildings, a runway and launch sites. No building window yet |
| 📋 | Cruisers, battleships, artillery and wheeled vehicles | Planned, not started |

## The plan

The goal is one battle with aircraft, tanks, guns, ships and bases, all designed by the player, at a playable speed.

```mermaid
flowchart LR
  A["<b>1. Foundations</b><br/>Fix what is broken,<br/>six small trials in KSP"]
  B["<b>2. Land</b><br/>Tanks, gun positions,<br/>artillery, vehicles"]
  C["<b>3. Sea</b><br/>Carriers first, then<br/>warships, submarines"]
  D["<b>4. Air and guided</b><br/>Carrier equipment,<br/>jet designer, missiles"]
  E["<b>5. Bases</b><br/>Airfield, fort,<br/>naval base"]
  F["<b>6. Mixed battle</b><br/>Everything together,<br/>then a release"]
  A --> B & C & D & E --> F
```

Stages 2 to 5 run side by side, and details can still change. Carriers come first at sea, ships go up to super battleships and early supercarriers, and they must sink realistically. Bases get a building system of our own, so no extra mod is needed for them. The details are in [the full plan](docs/PLAN.md).

The parts are also made to fit **Kerbals of Iron**, a strategy mod in early development, where research unlocks the options in the designer windows. It is paused until Kerbach Engineering is feature complete.

## All parts

<!-- parts-list: written by toolkit/parts_list.py -->

**289 parts** so far. Click a heading to open its list.

<details>
<summary><b>Engine designer</b> (15)</summary>

| Part | Country | Era | About |
| --- | --- | --- | --- |
| Designed Radial Engine (WWI) |  | WWI | An engine of your own design, cylinders in a circle. |
| Designed Upside-Down V Engine (WWI) |  | WWI | An engine of your own design, two banks of cylinders that hang below the crankshaft. |
| Designed V Engine (WWI) |  | WWI | An engine of your own design, two banks of cylinders in a V shape. |
| Designed Radial Engine (Interwar) |  | Interwar | An engine of your own design, cylinders in a circle. |
| Designed Upside-Down V Engine (Interwar) |  | Interwar | An engine of your own design, two banks of cylinders that hang below the crankshaft. |
| Designed V Engine (Interwar) |  | Interwar | An engine of your own design, two banks of cylinders in a V shape. |
| Designed Radial Engine (Early WWII) |  | WWII, to 1942 | An engine of your own design, cylinders in a circle. |
| Designed Upside-Down V Engine (Early WWII) |  | WWII, to 1942 | An engine of your own design, two banks of cylinders that hang below the crankshaft. |
| Designed V Engine (Early WWII) |  | WWII, to 1942 | An engine of your own design, two banks of cylinders in a V shape. |
| Designed Radial Engine (Late WWII) |  | WWII, from 1943 | An engine of your own design, cylinders in a circle. |
| Designed Upside-Down V Engine (Late WWII) |  | WWII, from 1943 | An engine of your own design, two banks of cylinders that hang below the crankshaft. |
| Designed V Engine (Late WWII) |  | WWII, from 1943 | An engine of your own design, two banks of cylinders in a V shape. |
| Designed Radial Engine (Postwar) |  | Postwar | An engine of your own design, cylinders in a circle. |
| Designed Upside-Down V Engine (Postwar) |  | Postwar | An engine of your own design, two banks of cylinders that hang below the crankshaft. |
| Designed V Engine (Postwar) |  | Postwar | An engine of your own design, two banks of cylinders in a V shape. |

</details>

<details>
<summary><b>Gun designer</b> (30)</summary>

| Part | Country | Era | About |
| --- | --- | --- | --- |
| Designed Gun (WWI) |  | WWI | A gun of your own design, or several side by side in one part, from 7.5 to 120 mm. |
| Designed Gun Mount (WWI) |  | WWI | Guns of your own design on a mount without a seat: a ball mount, an empty ring, or a turret under remote control. |
| Designed Gun with Loader (WWI) |  | WWI | A gun of your own design above 57 mm, with a kerbal inside the aircraft who loads it. |
| Designed Ship Gun (WWI) |  | WWI | One or two long guns of 100 to 150 mm on a mount for a ship's deck, of your own design. |
| Designed Turret (WWI) |  | WWI | A powered turret of your own design with a kerbal in it: a dome or a ball that fits itself round the guns you choose, or an open ring aimed by hand. |
| Designed Turret for Two (WWI) |  | WWI | A turret of your own design for guns above 57 mm, with a gunner and a second kerbal who loads. |
| Designed Gun (Interwar) |  | Interwar | A gun of your own design, or several side by side in one part, from 7.5 to 120 mm. |
| Designed Gun Mount (Interwar) |  | Interwar | Guns of your own design on a mount without a seat: a ball mount, an empty ring, or a turret under remote control. |
| Designed Gun with Loader (Interwar) |  | Interwar | A gun of your own design above 57 mm, with a kerbal inside the aircraft who loads it. |
| Designed Ship Gun (Interwar) |  | Interwar | One or two long guns of 100 to 150 mm on a mount for a ship's deck, of your own design. |
| Designed Turret (Interwar) |  | Interwar | A powered turret of your own design with a kerbal in it: a dome or a ball that fits itself round the guns you choose, or an open ring aimed by hand. |
| Designed Turret for Two (Interwar) |  | Interwar | A turret of your own design for guns above 57 mm, with a gunner and a second kerbal who loads. |
| Designed Gun (Early WWII) |  | WWII, to 1942 | A gun of your own design, or several side by side in one part, from 7.5 to 120 mm. |
| Designed Gun Mount (Early WWII) |  | WWII, to 1942 | Guns of your own design on a mount without a seat: a ball mount, an empty ring, or a turret under remote control. |
| Designed Gun with Loader (Early WWII) |  | WWII, to 1942 | A gun of your own design above 57 mm, with a kerbal inside the aircraft who loads it. |
| Designed Ship Gun (Early WWII) |  | WWII, to 1942 | One or two long guns of 100 to 150 mm on a mount for a ship's deck, of your own design. |
| Designed Turret (Early WWII) |  | WWII, to 1942 | A powered turret of your own design with a kerbal in it: a dome or a ball that fits itself round the guns you choose, or an open ring aimed by hand. |
| Designed Turret for Two (Early WWII) |  | WWII, to 1942 | A turret of your own design for guns above 57 mm, with a gunner and a second kerbal who loads. |
| Designed Gun (Late WWII) |  | WWII, from 1943 | A gun of your own design, or several side by side in one part, from 7.5 to 120 mm. |
| Designed Gun Mount (Late WWII) |  | WWII, from 1943 | Guns of your own design on a mount without a seat: a ball mount, an empty ring, or a turret under remote control. |
| Designed Gun with Loader (Late WWII) |  | WWII, from 1943 | A gun of your own design above 57 mm, with a kerbal inside the aircraft who loads it. |
| Designed Ship Gun (Late WWII) |  | WWII, from 1943 | One or two long guns of 100 to 150 mm on a mount for a ship's deck, of your own design. |
| Designed Turret (Late WWII) |  | WWII, from 1943 | A powered turret of your own design with a kerbal in it: a dome or a ball that fits itself round the guns you choose, or an open ring aimed by hand. |
| Designed Turret for Two (Late WWII) |  | WWII, from 1943 | A turret of your own design for guns above 57 mm, with a gunner and a second kerbal who loads. |
| Designed Gun (Postwar) |  | Postwar | A gun of your own design, or several side by side in one part, from 7.5 to 120 mm. |
| Designed Gun Mount (Postwar) |  | Postwar | Guns of your own design on a mount without a seat: a ball mount, an empty ring, or a turret under remote control. |
| Designed Gun with Loader (Postwar) |  | Postwar | A gun of your own design above 57 mm, with a kerbal inside the aircraft who loads it. |
| Designed Ship Gun (Postwar) |  | Postwar | One or two long guns of 100 to 150 mm on a mount for a ship's deck, of your own design. |
| Designed Turret (Postwar) |  | Postwar | A powered turret of your own design with a kerbal in it: a dome or a ball that fits itself round the guns you choose, or an open ring aimed by hand. |
| Designed Turret for Two (Postwar) |  | Postwar | A turret of your own design for guns above 57 mm, with a gunner and a second kerbal who loads. |

</details>

<details>
<summary><b>Tank designer</b> (3)</summary>

| Part | Country | Era | About |
| --- | --- | --- | --- |
| Designed Tank |  | WWI | A tank of your own design. |
| Designed Tank Track |  | WWI | One track of a designed tank, with its wheels and springs. |
| Designed Tank Turret |  | WWI | The turret or casemate of a designed tank, with its gun and ammunition. |

</details>

<details>
<summary><b>Ship designer</b> (1)</summary>

| Part | Country | Era | About |
| --- | --- | --- | --- |
| Designed Ship |  | WWI | A warship of your own design, in one part: aircraft carrier, destroyer or submarine. |

</details>

<details>
<summary><b>Propeller engines</b> (36)</summary>

| Part | Country | Era | About |
| --- | --- | --- | --- |
| Clerget 9B Rotary Engine | France | WWI | Nine cylinders, 130 horsepower, and all of it goes round: the crankshaft is bolted to the aircraft and the whole engine spins with the wooden propeller. |
| Falcon III Propeller Engine | UK | WWI | Twelve separate water-cooled cylinders in a V, 275 horsepower, and a gearbox so that the big wooden propeller can turn slower than the engine. |
| Hispano-Suiza 8Be Propeller Engine | France | WWI | Eight cylinders in a V, water cooling and 220 horsepower, which was a great deal in 1918. |
| Liberty L-12 Propeller Engine | USA | WWI | Drawn up in under a week in a hotel room, then built by carmakers by the thousand: America's great engine of the First World War. |
| Liberty L-12 Pusher Propeller Engine | USA | WWI | The same big twelve-cylinder engine turned round, so that its propeller pushes from behind. |
| Mercedes D.IIIa Inline Engine | Germany | WWI | Six tall cylinders in a row, cooled by water and left standing in the wind because nobody saw the point of hiding them. |
| Oberursel UR.II Rotary Engine | Germany | WWI | Nine cylinders, 110 horsepower, and none of it stands still: the crankshaft is bolted to the aircraft, and the engine whirls round it together with the wooden propeller. |
| Propeller Engine Mount |  | WWI | One mount for 35 propeller engines, from the rotaries of the First World War to a turboprop with 14,795 horses. |
| BMW VI Propeller Engine | Germany | Interwar | Two banks of six separate cylinders, no supercharger and no gearing: 47 litres turning a big two-blade propeller straight off the crankshaft at 1,700 revolutions. |
| Fiat A.74 Propeller Engine | Italy | Interwar | Fourteen cylinders in two rows and 858 horsepower, from the last of the great biplane fighters. |
| Jupiter VII Propeller Engine | UK, Germany, USSR | Interwar | Nine big cylinders out in the wind, each with its own little fairing, and a wooden propeller. |
| R-1340 Wasp Propeller Engine | USA | Interwar | The first engine its makers ever sold, and pilots took to it at once: 500 horsepower, light, and no radiator to boil over. |
| Rolls-Royce Kestrel Propeller Engine | UK | Interwar | The engine the Merlin grew out of: twelve small cylinders in two solid blocks, tidy enough to vanish into the sharpest nose of the biplane age. |
| BMW 132 Dc Propeller Engine | Germany | WWII, to 1942 | 880 horsepower from nine cylinders under a cowl with eighteen bumps, one for every rocker box. |
| BMW 801 D-2 Propeller Engine | Germany | WWII, to 1942 | A big fourteen-cylinder radial stuffed into a cowl so tight that it needs a twelve-blade fan behind the propeller to breathe, turning three times as fast. |
| DB 605 Propeller Engine | Germany | WWII, to 1942 | An upside-down V12 with 1,455 horsepower and direct fuel injection, from the best-known German fighter of the war. |
| Junkers Jumo 211 Propeller Engine | Germany | WWII, to 1942 | Twelve cylinders hanging upside down, so the pilot of a dive bomber sees over them. |
| M-62 Propeller Engine | USSR | WWII, to 1942 | A Cyclone that emigrated, learned the language and moved into a very short fighter. |
| Mercury Propeller Engine | UK | WWII, to 1942 | The Jupiter's quick-tempered child: a shorter stroke, higher revs, a stronger supercharger, and 840 horsepower four kilometres up. |
| Merlin 61 Propeller Engine | UK, USA | WWII, to 1942 | Twelve cylinders in a slim V, two superchargers in a row and a four-blade propeller. |
| Merlin III Propeller Engine | UK | WWII, to 1942 | The Merlin that fought the Battle of Britain: one supercharger with one speed, 880 horsepower at takeoff and 1,030 at 5,000 metres. |
| Mikulin AM-38 Propeller Engine | USSR | WWII, to 1942 | Twelve very large cylinders, 47 litres, built to push an armoured attack aircraft along at treetop height. |
| R-1820 Cyclone Propeller Engine | USA | WWII, to 1942 | Nine very large cylinders in a single ring, 1,200 horsepower and a propeller three and a half metres across. |
| R-1830 Twin Wasp Propeller Engine | USA | WWII, to 1942 | Fourteen cylinders in two rows, 1,200 horsepower and a three-blade propeller almost three metres across. |
| R-2800 Double Wasp Propeller Engine | USA | WWII, to 1942 | Eighteen cylinders in two rows, 2,000 horsepower, and a three-blade propeller over four metres across. |
| Sabre IIA Propeller Engine | UK | WWII, to 1942 | Twenty-four cylinders lying down in the shape of an H, two crankshafts, and no valves you would recognise: the cylinder walls slide up and down instead. |
| Sakae 12 Propeller Engine | Japan | WWII, to 1942 | Fourteen small cylinders in two rows, 940 horsepower, and not a gram more than the designers could help. |
| V-1710 Propeller Engine | USA | WWII, to 1942 | Twelve cylinders, one supercharger and a jaw full of radiators. |
| VK-105 Propeller Engine | USSR | WWII, to 1942 | A V12 with 1,210 horsepower and six carburettors, from the light Soviet fighter that fought best close to the ground. |
| ASh-82FN Propeller Engine | USSR | WWII, from 1943 | Fourteen big cylinders in two rows, squeezed under a cowl so tight that seven exhaust pipes have to come out on each side. |
| Bristol Centaurus Propeller Engine | UK | WWII, from 1943 | The last and largest of Bristol's sleeve-valve radials: eighteen cylinders, 2,480 horsepower and five blades that turn the other way from the American engines. |
| Bristol Hercules Propeller Engine | UK | WWII, from 1943 | Fourteen cylinders with sleeve valves and 1,735 horsepower, the engine of the Beaufighter, the Halifax and half of Britain's other heavy aircraft. |
| Junkers Jumo 213A Propeller Engine | Germany | WWII, from 1943 | The Jumo 211 made to turn faster: 3,250 revolutions, 1,726 horsepower at takeoff and still about 1,550 at 5,500 metres. |
| Mikulin AM-42 Propeller Engine | USSR | WWII, from 1943 | The AM-38's block pushed to 2,000 metric horsepower. |
| R-2800 Double Wasp Propeller Engine (4 Blades) | USA | WWII, from 1943 | The late-war version of the big eighteen-cylinder engine: 2,100 horsepower and four broad paddle blades to make use of it. |
| R-3350 Turbo Compound Propeller Engine | USA | Postwar | The big piston airliner engine at its peak: eighteen cylinders, 3,400 horsepower, and three turbines behind them that catch the exhaust and feed its power back to the crankshaft. |

</details>

<details>
<summary><b>Jet, turboprop and rocket engines</b> (14)</summary>

| Part | Country | Era | About |
| --- | --- | --- | --- |
| HWK 109-509A Rocket Motor | Germany | WWII, from 1943 | The throttleable rocket that pushed the Me 163B Komet up to altitude in minutes, and emptied its tanks almost as fast. |
| J31 Turbojet | USA | WWII, from 1943 | The first jet engine to be mass-produced in the United States. |
| J33 Turbojet | USA | WWII, from 1943 | The big American centrifugal turbojet that made the first jet fighter in regular United States service a success. |
| Jet Engine Mount |  | WWII, from 1943 | One mount for 11 jet engines, and a rocket for the impatient. |
| Jumo 004 Turbojet | Germany | WWII, from 1943 | One of the first jet engines built in large numbers. |
| Ne-20 Turbojet | Japan | WWII, from 1943 | Japan's first jet engine to fly an aircraft, designed in a hurry from little more than a drawing. |
| Welland Turbojet | UK | WWII, from 1943 | The first British jet engine to go to war. |
| Avon Turbojet | UK | Postwar | Rolls-Royce's first big axial jet: slimmer than the old round engines and a good deal stronger. |
| Derwent V Turbojet | UK | Postwar | A stout British turbojet with a two-sided centrifugal compressor and nine combustion cans, made to fit the wing nacelles of a twin-engined fighter that went on to take the world speed record. |
| J47 Afterburning Turbojet | USA | Postwar | Twelve compressor stages, eight combustion cans and a long afterburner: the engine of the all-weather Sabre, and one of the most built jets ever. |
| NK-12 Turboprop Engine | USSR | Postwar | A gas turbine with 14,795 horsepower turns two enormous propellers in opposite directions, and nothing with propellers was ever stronger. |
| RD-45F Turbojet | USSR | Postwar | The Soviet copy of the Rolls-Royce Nene: one big two-sided compressor wheel and nine combustion cans. |
| VK-1F Afterburning Turbojet | USSR | Postwar | The RD-45 grown up: bigger cans, more air, and an afterburner behind it with a nozzle that opens when it lights. |
| YJ93 Afterburning Turbojet | USA | Postwar | Six of these pushed the XB-70 Valkyrie past Mach 3. |

</details>

<details>
<summary><b>Cockpits</b> (54)</summary>

| Part | Country | Era | About |
| --- | --- | --- | --- |
| Airco DH-4 Two-Seat Cockpit | USA | WWI | The two cockpits of the American DH-4: the pilot up front, the observer far behind under a gun ring, and the main fuel tank between them. |
| Albatros D.Va Cockpit | Germany | WWI | The pilot's office of the Albatros D.Va: a leather rim, a small windscreen and a plywood shell as smooth as a fish. |
| Bristol F.2B Two-Seat Cockpit | UK | WWI | The two cockpits of the Bristol Fighter: pilot and observer sit back to back, so close that a nudge is enough to give an order. |
| Fokker Dr.I Dreidecker Cockpit | Germany | WWI | The pilot's office of the Dr.I: a leather-padded hole behind two gun butts, and as much fresh air as three wings can spare. |
| SPAD S.XIII Cockpit | France | WWI | The pilot's office of the SPAD S.XIII: a small V windscreen, a leather rim, a rounded headrest that runs out into the spine, and the whole sky. |
| Sopwith Camel F.1 Cockpit | UK | WWI | The pilot's office of the Sopwith Camel: a hole in a wooden box with a leather rim, a knee-high windscreen and a wooden board with a handful of dials. |
| Boeing P-12E Cockpit | USA | Interwar | The pilot's office of the P-12E, the last word in biplane fighters for the Army of 1931, with an all-metal body when most others still wore fabric. |
| Bristol Bulldog Cockpit | UK | Interwar | The pilot's office of the Bristol Bulldog, the RAF's fighter of the early thirties: a small windscreen, a leather-padded rim and a great deal of fresh air. |
| Fiat CR.42 Falco Cockpit | Italy | Interwar | The pilot's office of the CR.42 Falco, last of the great biplane fighters: no hood, just a good windscreen, a leather-padded rim and the wind. |
| Hawker Fury Cockpit | UK | Interwar | The open cockpit of the Hawker Fury, the RAF's first fighter to pass 200 miles an hour in level flight. |
| Heinkel He 51 Cockpit | Germany | Interwar | The open cockpit of the He 51, the Luftwaffe's first fighter: a small windscreen, a padded rim, a headrest and plenty of fresh air. |
| Savoia-Marchetti SM.79 Cockpit | Italy | Interwar | The front of the SM.79 Sparviero, the three-engined bomber with the hump. |
| Tupolev TB-3 Cockpit | USSR | Interwar | The nose of the TB-3, the big corrugated bomber of the 1930s. |
| Curtiss P-40E Warhawk Cockpit | USA | WWII, to 1942 | The pilot's office of the P-40E: a wide, framed sliding hood, a flat windscreen, and windows let into the spine, so that the pilot can look back over both shoulders. |
| Douglas SBD Dauntless Cockpit | USA | WWII, to 1942 | The long glasshouse of the SBD Dauntless, the dive bomber that turned the war in the Pacific in about five minutes. |
| Gloster Gladiator Cockpit | UK | WWII, to 1942 | The pilot's office of the Gladiator, the last British biplane fighter and the first with a roof over the pilot: a framed windscreen, a sliding hood and doors in both sides. |
| Grumman F4F Wildcat Cockpit | USA | WWII, to 1942 | The pilot's office of the F4F-4 Wildcat: high up on a barrel of a fuselage, with a framed sliding hood and a solid spine behind the pilot's head. |
| Hawker Hurricane Mk I Cockpit | UK | WWII, to 1942 | The pilot's office of the Hurricane Mk I: a framed hood that slides back over the hump, a flat bulletproof windscreen and fabric over stringers behind the pilot. |
| Heinkel He 111 H Cockpit | Germany | WWII, to 1942 | The all-glass nose of the He 111 H, from the ball at its tip to the bulkhead behind the seats. |
| Henschel Hs 123 Cockpit | Germany | WWII, to 1942 | The pilot's office of the Hs 123, a dive bomber that was meant to retire in 1937 and was still being asked for in 1943. |
| Ilyushin Il-2 Cockpit | USSR | WWII, to 1942 | The pilot's end of the Il-2 Sturmovik, first version with one seat. |
| Junkers Ju 87 B Stuka Cockpit | Germany | WWII, to 1942 | The long glasshouse of the Ju 87 B Stuka, with the pilot in front and the gunner looking back over the tail. |
| Junkers Ju 88 A Cockpit | Germany | WWII, to 1942 | The crowded nose of the Ju 88 A, from the beetle's eye of flat panes at its tip to the bulkhead behind the radio racks. |
| Lioré et Olivier LeO 451 Cockpit | France | WWII, to 1942 | The nose of the LeO 451, France's fastest bomber of 1940: narrow, tall and slim as a fish. |
| Martin B-26 Marauder Cockpit | USA | WWII, to 1942 | The round nose of the B-26B, from its clear tip to the bulkhead behind the pilots: two pilots side by side under glazed hatches, and ahead of them, down in the nose, the bombardier behind his sight. |
| Messerschmitt Bf 109 G Cockpit | Germany | WWII, to 1942 | The pilot's office of the Bf 109 G-6: narrow and deep, under a heavy framed hood of flat panes that swings open to the side. |
| Mitsubishi A6M2 Zero Cockpit | Japan | WWII, to 1942 | The pilot's office of the A6M2 Zero: a long hood of many small panes with a clear view all round, and the breeches of two machine guns beside the instrument panel. |
| Petlyakov Pe-2 Cockpit | USSR | WWII, to 1942 | The front of the first production Pe-2: a nose glazed below and on the sides, through which the dive bomber's crew kept the target in sight, and a framed canopy that runs out in a fairing on the spine. |
| Polikarpov I-16 Cockpit | USSR | WWII, to 1942 | The pilot's office of the I-16, first of the fast monoplanes and one of the shortest: a glazed windscreen, half-doors that fold down at the pilot's elbows, and a smooth wooden body round everything. |
| Supermarine Spitfire Mk IX Cockpit | UK | WWII, to 1942 | The pilot's office of the Spitfire Mk IX: flat armoured windscreen, blown sliding hood and the fixed glazing that runs into the spine. |
| Tupolev Tu-2S Cockpit | USSR | WWII, to 1942 | The nose of the Tu-2S: a framed canopy that grows out of the fuselage sides, and the glazed chin through which the bombs were aimed. |
| Yakovlev Yak-9 Cockpit | USSR | WWII, to 1942 | The pilot's office of the Yak-9: a framed windscreen, a sliding hood and a long glazed tail that lets the pilot see behind. |
| de Havilland Mosquito B.IV Cockpit | UK | WWII, to 1942 | The nose of the Mosquito B.IV, the wooden bomber that outran the fighters: a clear tip with an oval aiming pane, and a low canopy with a blister on each side to look back and down. |
| Avro Lancaster Cockpit | UK | WWII, from 1943 | The nose of the Avro Lancaster, from the bomb aimer's clear blister with its flat aiming pane to the joint behind the astrodome. |
| Bell P-59A Airacomet Cockpit | USA | WWII, from 1943 | The whole nose of the P-59A Airacomet, America's first jet fighter: a tall egg of a fuselage with a framed hood and a small window behind it on each side. |
| Boeing B-17G Flying Fortress Cockpit | USA | WWII, from 1943 | The nose of the B-17G, from its clear tip to the bulkhead behind the pilots: flight deck for two, and below it the bombardier behind his flat aiming pane and the navigator's table under the astrodome. |
| Bristol Beaufighter Cockpit | UK | WWII, from 1943 | The whole nose of the Beaufighter, blunt and closed, with the pilot high up behind a flat armoured windscreen and a roomy glazed cabin. |
| Consolidated B-24J Liberator Cockpit | USA | WWII, from 1943 | The deep nose of the B-24J, from the slanted aiming pane to the bulkhead behind the pilots. |
| Focke-Wulf Fw 190 A-8 Cockpit | Germany | WWII, from 1943 | The pilot's office of the Fw 190 A-8: a thick sloping armoured pane, a sliding hood that runs far back over the fuselage and more switches than any other fighter of its day. |
| Handley Page Halifax Cockpit | UK | WWII, from 1943 | The nose of the Handley Page Halifax B.II Series IA, the clear one that the B.III kept, from its tip to the frame behind the astrodome. |
| Hawker Sea Fury Cockpit | UK | WWII, from 1943 | The pilot's office of the Sea Fury: a flat armoured windscreen and a blown bubble hood, set high on a hump so that the pilot can look down over the big engine onto a carrier's deck. |
| Hawker Typhoon IB Cockpit | UK | WWII, from 1943 | The pilot's office of a late Typhoon IB: a thick flat windscreen and the one-piece bubble hood that replaced the early car doors. |
| Lavochkin La-5FN Cockpit | USSR | WWII, from 1943 | The pilot's office of the La-5FN: an armoured front pane, a sliding hood and a long glazed tail over a cut-down spine. |
| Lockheed P-80A Shooting Star Cockpit | USA | WWII, from 1943 | The whole front half of the P-80A Shooting Star: a smooth nose with ports for six heavy machine guns, a bubble canopy, an air intake on each side, and the 207 gallon tank behind the pilot. |
| Messerschmitt Me 163 B Komet Cockpit | Germany | WWII, from 1943 | The whole front of the Me 163 B Komet: a barrel with a clear blown hood, a little propeller on the nose that drives the generator, and the landing skid's housing under the belly. |
| Messerschmitt Me 262 A Cockpit | Germany | WWII, from 1943 | The whole nose of the Me 262 A: a rounded triangle that is widest at the bottom, four gun ports, and the pilot under a small framed canopy a long way back. |
| Mitsubishi G4M Cockpit | Japan | WWII, from 1943 | The nose of the later G4M, the Japanese Navy's long-range bomber: a glazed cone, a band of windows round the navigator's room and the long greenhouse over the flight deck, ending where the fuselage and its hump run on to the wing. |
| North American B-25J Mitchell Cockpit | USA | WWII, from 1943 | The glazed nose of the B-25J, from its clear tip to the bulkhead behind the pilots: two pilots side by side under a roof with strips of glass, and ahead of them, down in the greenhouse, the bombardier behind his sight. |
| North American P-51D Mustang Cockpit | USA | WWII, from 1943 | The pilot's office of the P-51D Mustang: a flat windscreen, a blown bubble hood with a view all the way round, and the radiator housing under the floor that was said to give a little push of its own. |
| Vought F4U Corsair Cockpit | USA | WWII, from 1943 | The pilot's office of the F4U-1A Corsair, a long way behind the propeller, because the 237 gallon fuel tank sits between the engine and the instrument panel. |
| Gloster Meteor F.4 Cockpit | UK | Postwar | The whole nose of the Gloster Meteor F.4: a short, blunt nose with two cannon ports on each side, a windscreen of thick flat panes, a sliding hood and a clear fairing over the ammunition bay behind it. |
| Hawker Hunter Cockpit | UK | Postwar | The nose of the Hawker Hunter: a clean pointed cone, a thick curved windscreen and a hood that slides back over the spine. |
| Mikoyan-Gurevich MiG-15 Cockpit | USSR | Postwar | The nose of the MiG-15: one big round intake split in the middle, the housing of the cannons under the chin, and a small, hard seat between the air ducts. |
| North American F-86D Sabre Dog Cockpit | USA | Postwar | The nose of the F-86D Sabre Dog: a black-box radar under the round nose cone, the air intake as a chin below it, and one very busy pilot behind. |

</details>

<details>
<summary><b>Procedural parts</b> (9)</summary>

| Part | About |
| --- | --- |
| Procedural Control Surface | An aileron, elevator, rudder or flap that makes itself fit. |
| Procedural Float | A float for a seaplane, as large as your craft needs. |
| Procedural Fuselage | One length of fuselage, as long, wide and tall as you like. |
| Procedural Landing Gear, fixed | Open its window to pick a ready-made gear, from a light trainer's to those of real aircraft, and change anything you like: struts and an axle as in the first war, a bare leg, or one with a fairing and spats, a fork for a nose or tail wheel; its height, lean, tires and the weight it is made to carry. |
| Procedural Wing | One wing, tailplane or fin in the shape you draw. |
| Procedural Bomb Bay | A hollow length of fuselage that opens underneath, with two thick, ribbed doors. |
| Procedural Landing Gear, retracting | Open its window to pick a ready-made gear, from a light trainer's to those of real aircraft, and change anything you like: one to six wheels, height, lean, tires, doors, which way it folds and the weight it is made to carry. |
| Procedural Cargo Bay | A hollow length of fuselage that opens on top, with two thick, ribbed doors. |
| Procedural Rear Cargo Door | The tail end of a cargo hold: a hollow length of fuselage whose rear end opens, as a ramp, a ramp with a door above it, two side doors or a single one. |

</details>

<details>
<summary><b>Aircraft guns</b> (27)</summary>

| Part | Country | Era | About |
| --- | --- | --- | --- |
| LMG 08/15 "Spandau" Machine Gun | Germany | WWI | The gun of the Red Baron. |
| Vickers .303 Aircraft Machine Gun | UK | WWI | The gun of the Sopwith Camel, which carried two of them in the hump that gave it its name. |
| Breda-SAFAT 12.7 mm Machine Gun | Italy | Interwar | The heavy machine gun of the Italian Macchi and Fiat fighters. |
| Browning .303 Mk II Machine Gun | UK | Interwar | The rifle caliber gun of the Spitfire and the Hurricane, which carried eight of them. |
| Browning AN/M2 .50 cal Machine Gun | USA | Interwar | The fixed .50 caliber gun of American fighters in the Second World War, with the light 36 inch aircraft barrel. |
| MG 17 Machine Gun | Germany | Interwar | The rifle caliber gun of the early Bf 109, on top of the engine and in the wings. |
| ShKAS 7.62 mm Machine Gun | USSR | Interwar | No other rifle caliber gun of its day fired this fast: 1,800 rounds a minute. |
| ShVAK 20 mm Cannon | USSR | Interwar | The 20 mm cannon of the Yak and Lavochkin fighters. |
| 37 mm Automatic Gun M4 | USA | WWII, to 1942 | The big gun that fires through the propeller hub of the P-39 Airacobra. |
| Berezin UBS Machine Gun | USSR | WWII, to 1942 | The gun that fires through the propeller of the Yak-9, the LaGG-3 and the MiG-3. |
| Hispano Mk II Cannon | UK | WWII, to 1942 | The long 20 mm cannon of the Spitfire and the Typhoon. |
| Ho-103 12.7 mm Machine Gun | Japan | WWII, to 1942 | The heavy machine gun of the Ki-43 and the Ki-61. |
| MG 131 Machine Gun | Germany | WWII, to 1942 | The 13 mm gun in the cowling of the later Bf 109 and Fw 190. |
| Mauser MG 151/20 Cannon | Germany | WWII, to 1942 | The 20 mm cannon of the Bf 109 and the Fw 190. |
| Type 99 Model 1 Cannon | Japan | WWII, to 1942 | The short 20 mm cannon in the wings of the early Zero. |
| Volkov-Yartsev VYa-23 Cannon | USSR | WWII, to 1942 | The long 23 mm cannon in the wings of the Il-2. |
| Ansaldo 102 mm Cannon | Italy | WWII, from 1943 | The naval gun in the nose of the Piaggio P.108A, the biggest gun any aircraft of the war carried. |
| Bordkanone BK 7,5 | Germany | WWII, from 1943 | The anti-tank gun under the Hs 129 B-3. |
| Ho-401 57 mm Cannon | Japan | WWII, from 1943 | The light 57 mm cannon of the Ki-102. |
| Molins 57 mm Cannon | UK | WWII, from 1943 | The six-pounder anti-tank gun that made the Mosquito into the Tsetse. |
| NS-45 Cannon | USSR | WWII, from 1943 | The cannon that fires through the propeller hub of the Yak-9K. |
| Rheinmetall-Borsig MK 108 Cannon | Germany | WWII, from 1943 | The short 30 mm cannon of the Me 262 and the Me 163B. |
| T13E1 75 mm Cannon | USA | WWII, from 1943 | The tank gun in the nose of the B-25H Mitchell. |
| Vickers S 40 mm Cannon | UK | WWII, from 1943 | The tank buster of the Hurricane IID, one under each wing. |
| 20 mm M39 Cannon | USA | Postwar | The revolver cannon of the F-100 Super Sabre: 1,500 rounds a minute from a single barrel. |
| 30 mm ADEN Cannon | UK | Postwar | The revolver cannon of the Hawker Hunter, which carried four in one pack. |
| NR-30 Cannon | USSR | Postwar | The 30 mm cannon of the MiG-19. |

</details>

<details>
<summary><b>Turrets and flexible mounts</b> (23)</summary>

| Part | Country | Era | About |
| --- | --- | --- | --- |
| Lewis Mk III Flexible Mount | UK | WWI | The gunner's weapon of the Bristol Fighter and nearly every other Allied two-seater. |
| Parabellum MG 14 Flexible Mount | Germany | WWI | The gun of German observers, Gotha crews and Zeppelin lookouts: a Maxim turned upside down inside and put on a diet. |
| Breda-SAFAT 12.7 Flexible Mount | Italy | Interwar | The gun on the hump of the Italian SM.79 bomber. |
| Browning .303 Ball Mount | UK | Interwar | A single .303 in a ball for a bomber's glass nose, like the Halifax's. |
| Browning .303 Flexible Mount | UK | Interwar | A single .303 on a swivelling post for a gunner's window or a rear seat. |
| Browning AN/M2 .50 cal Ball Mount | USA | Interwar | A .50 caliber gun in a ball, like the one in the glass nose of the B-25 Mitchell. |
| Browning AN/M2 .50 cal Flexible Mount | USA | Interwar | A single .50 caliber gun on a swivelling post, like the ones fired from the waist windows of the B-17 and the rear seats of dive bombers. |
| MG 15 Ball Mount | Germany | Interwar | The hand-held gun of the early German bombers, in the ball that let it swing in the glass of the He 111 and the Ju 88. |
| MG 15 Flexible Mount | Germany | Interwar | The hand-held gun of the early German bombers and of the Ju 87's rear seat. |
| ShKAS Flexible Mount | USSR | Interwar | The gunner's weapon of the SB and the TB-3, and by far the fastest one of the 1930s. |
| Berezin UBT Flexible Mount | USSR | WWII, to 1942 | The gun behind the pilot of the Il-2 and the Pe-2. |
| Boulton Paul Turret | UK | WWII, to 1942 | The powered turret of the Defiant fighter, with four .303 Brownings. |
| Caproni-Lanciani Delta Turret | Italy | WWII, to 1942 | The low, almost flat turret on the back of the CANT Z.1007 and many Caproni bombers, with one 12.7 mm Breda. |
| HDL 151 Turret | Germany | WWII, to 1942 | The dorsal turret of the Fw 200 Condor and of German flying boats, with one MG 151/20 beside the gunner. |
| Ho-103 Flexible Mount | Japan | WWII, to 1942 | The defensive gun of Japanese army bombers such as the Ki-67. |
| MG 131 Flexible Mount | Germany | WWII, to 1942 | The 13 mm gun that German bomber crews fired from the Ju 88 and the He 111. |
| MV-3 Turret | USSR | WWII, to 1942 | The light dorsal turret of the Il-4 bomber, with one fast-firing Berezin. |
| Pe-8 Cannon Turret | USSR | WWII, to 1942 | The tall glass turret of the four-engined Pe-8, with one ShVAK. |
| Sperry Ball Turret | USA | WWII, to 1942 | The ball under the belly of the B-17, with two .50 caliber guns. |
| EDL 131 Turret | Germany | WWII, from 1943 | The electric dorsal turret of the Do 217 and the Ju 188, with one fast 13 mm MG 131 beside the gunner. |
| G4M Dorsal Turret | Japan | WWII, from 1943 | The dorsal turret of the later G4M bombers, with one short 20 mm Type 99 cannon. |
| B-36 Remote Twin 20 mm Turret | USA | Postwar | One of the B-36 Peacemaker's remote turrets, with two M24 cannons. |
| Bristol B.17 Turret | UK | Postwar | The heavy turret of the Lincoln bomber, with two 20 mm Hispano cannons. |

</details>

<details>
<summary><b>Tank and anti-tank guns</b> (15)</summary>

| Part | Country | Era | About |
| --- | --- | --- | --- |
| 37 mm Infantry Gun M1916 | France | WWI | The French trench gun that every ally borrowed. |
| Tank Gun Mount |  | WWI | One mount for 14 tank and anti-tank guns, from the 37 mm of 1916 to the 122 mm of the T-10. |
| 3.7 cm Pak 36 | Germany | Interwar | The towed anti-tank gun that nearly every army copied. |
| 45 mm 20-K Tank Gun | USSR | Interwar | The gun of the T-26 and the BT-7, and in the 1930s probably the best tank gun there was. |
| Ordnance QF 3-pounder Mk II | UK | Interwar | The gun of the Vickers Medium, the tank that taught everyone else how a turret should work. |
| 37 mm Gun M6 | USA | WWII, to 1942 | The quick little gun of the Stuart light tank. |
| 5 cm KwK 38 L/42 | Germany | WWII, to 1942 | The short gun of the Panzer III. |
| 76.2 mm F-34 Tank Gun | USSR | WWII, to 1942 | The gun of the T-34. |
| Ordnance QF 2-pounder | UK | WWII, to 1942 | The gun of the Matilda and the Crusader. |
| 8.8 cm KwK 36 L/56 | Germany | WWII, from 1943 | The gun of the Tiger I, and a close relative of the famous 88 flak. |
| 85 mm ZiS-S-53 Tank Gun | USSR | WWII, from 1943 | The gun that gave the T-34 its reach back in 1944. |
| 90 mm Gun M3 | USA | WWII, from 1943 | The gun of the Pershing, made from an anti-aircraft gun like nearly all the good ones. |
| 120 mm Gun L1 | UK, USA | Postwar | The gun of the Conqueror, made from the American M58 of the M103. |
| 122 mm D-25TA Tank Gun | USSR | Postwar | The gun of the T-10, a close relative of the one that rode to Berlin on the IS-2. |
| Ordnance QF 20-pounder | UK | Postwar | The gun of the Centurion that went to Korea. |

</details>

<details>
<summary><b>Bombs</b> (19)</summary>

| Part | Country | Era | About |
| --- | --- | --- | --- |
| Cooper 20 lb Bomb | UK | WWI | The little bomb of the Royal Flying Corps. |
| P.u.W. 12.5 kg Bomb | Germany | WWI | One of the first bombs shaped to slip through the air. |
| 250 lb GP Bomb | UK | Interwar | The Royal Air Force's bomb between the wars, still painted peacetime yellow. |
| AN-M30 100 lb Bomb | USA | Interwar | The smallest American general purpose bomb. |
| FAB-100 Bomb | USSR | Interwar | The everyday bomb of the Soviet Air Force, hung under the Il-2 and the Pe-2 by the million and dropped by wood and canvas biplanes at night. |
| SC 250 Bomb | Germany | Interwar | The Luftwaffe's medium bomb, the usual load of a Bf 109 fighter-bomber and of the He 111 and Ju 88. |
| SC 50 Bomb | Germany | Interwar | The smallest of the Luftwaffe's standard bombs, and the one it used most. |
| Type 97 60 kg Bomb | Japan | Interwar | The Japanese Navy's light bomb, called No. 6 because the Navy counted in tens of kilograms. |
| 500 lb GP Bomb | UK | WWII, to 1942 | What the Wellingtons and Hampdens carried to Germany in the first years of the war. |
| AN-M64 500 lb Bomb | USA | WWII, to 1942 | The standard American bomb of the war, carried by everything from the Corsair to the B-29. |
| AN-M65 1000 lb Bomb | USA | WWII, to 1942 | The big brother of the AN-M64. |
| FAB-1000 Bomb | USSR | WWII, to 1942 | A long, slim bomb for the big targets. |
| FAB-250 Bomb | USSR | WWII, to 1942 | The middle size of the Soviet Air Force's high explosive bombs. |
| HC 4000 lb Bomb Cookie | UK | WWII, to 1942 | A thin steel drum full of explosive with no fins at all, made to blow the roofs off so that the firebombs could do the rest. |
| SC 1000 Bomb | Germany | WWII, to 1942 | Nicknamed Hermann, after a certain stout Reichsmarschall. |
| SC 2500 Bomb | Germany | WWII, to 1942 | Nicknamed Max, and nearly the biggest bomb the Luftwaffe dropped. |
| Type 99 800 kg Armor-Piercing Bomb | Japan | WWII, to 1942 | A battleship's shell turned down on a lathe and given a tail, made to go through deck armor. |
| AN-M56 4000 lb Bomb | USA | WWII, from 1943 | America's answer to the British Cookie: a case less than half an inch thick, four fifths explosive. |
| FAB-5000 Bomb | USSR | WWII, from 1943 | The heaviest bomb of the Soviet Union in the war. |

</details>

<details>
<summary><b>Rockets</b> (7)</summary>

| Part | Country | Era | About |
| --- | --- | --- | --- |
| RS-132 Rocket | USSR | Interwar | The larger of the two rockets that Soviet Il-2 ground attack aircraft fired from rails under the wings, and the ancestor of the Katyusha. |
| 4.5-inch M8 Rocket Launcher | USA | WWII, from 1943 | Three long plastic tubes under the wing of a Thunderbolt or Mustang, each with one rocket. |
| 5-inch HVAR Rocket | USA | WWII, from 1943 | The "Holy Moses", the unguided rocket that American fighters and dive bombers carried under their wings against trucks, trains and ships. |
| R4M Orkan Rack | Germany | WWII, from 1943 | Twelve small rockets under a wooden rack, as the Me 262 carried under each wing against bombers. |
| RP-3 60 lb Rocket | UK | WWII, from 1943 | The "sixty pounder" that British Typhoons, Beaufighters and Swordfish fired at tanks, trains and ships. |
| Wfr. Gr. 21 Launcher | Germany | WWII, from 1943 | A heavy army rocket in a tube under the wing, used by Fw 190, Bf 109 and Bf 110 fighters to break up bomber formations. |
| S-5 Rocket Pod ORO-57K | USSR | Postwar | The Soviet Union's first jet age rocket, worked out from the German R4M and meant for bombers before it was turned on ground targets. |

</details>

<details>
<summary><b>Guided weapons</b> (7)</summary>

| Part | Country | Era | About |
| --- | --- | --- | --- |
| Lotfe 7 Bomb Sight | Germany | WWII, to 1942 | The Luftwaffe's gyroscopic bomb sight. |
| Fritz X Guided Bomb | Germany | WWII, from 1943 | An armor-piercing bomb with stub wings and a radio in its tail, the first of its kind to sink a battleship. |
| VB-1 Azon Guided Bomb | USA | WWII, from 1943 | A 1,000 lb bomb with a radio tail and a bright flare, which broke bridges in Burma that ordinary bombs kept missing. |
| Wasserfall Anti-Aircraft Missile | Germany | WWII, from 1943 | The first big missile built to shoot down bombers, a V-2 shrunk to a quarter of the weight. |
| Wasserfall Launch Stand | Germany | WWII, from 1943 | The light four-legged table on which a Wasserfall stands before it leaves, with a cone underneath that spreads the flame. |
| Lark Launcher | USA | Postwar | A frame of steel tubes on heavy beams that holds a Lark at 40 degrees, booster and all. |
| SAM-N-2 Lark Anti-Aircraft Missile | USA | Postwar | The US Navy ordered it in January 1945 against kamikaze attacks, and it became one of the first missiles to bring down a target aircraft by radar. |

</details>

<details>
<summary><b>Torpedoes</b> (3)</summary>

| Part | Country | Era | About |
| --- | --- | --- | --- |
| 18-inch Mark XII Torpedo | UK | Interwar | The torpedo of the Swordfish and the Beaufort, the lightest of the three, with 176 kg of TNT and no homing head: it runs straight ahead at 40 knots, for 1,370 m, at the depth you set in the editor. |
| Mark 13 Torpedo | USA | WWII, to 1942 | The torpedo of the TBF Avenger, with 600 lb of Torpex and no homing head: it runs straight ahead at 33.5 knots, for 3.1 nautical miles, at the depth you set in the editor. |
| Type 91 Torpedo | Japan | WWII, to 1942 | The torpedo of the B5N Kate, in the Mod 2 version that was dropped in Pearl Harbor. |

</details>

<details>
<summary><b>Radars</b> (16)</summary>

| Part | Country | Era | About |
| --- | --- | --- | --- |
| AI Mk IV Radar | UK, USA | WWII, to 1942 | The first radar that let one aircraft find another at night. |
| AI Mk IV Wing Aerial | UK, USA | WWII, to 1942 | Receiving aerial that goes with the AI Mk IV. |
| Chain Home Low Radar | UK | WWII, to 1942 | Chain Home looked over the heads of low flyers, so Britain built these to catch them. |
| FuMG 62 D Würzburg Radar | Germany | WWII, to 1942 | The Luftwaffe's radar for its anti-aircraft guns, and the first that could tell a gunner where to aim. |
| FuMG 80 Freya Radar | Germany | WWII, to 1942 | The Luftwaffe's first warning radar. |
| RUS-2 Redut Radar | USSR | WWII, to 1942 | A radar on the back of a lorry. |
| SCR-270 Radar | USA | WWII, to 1942 | The set that saw the raid on Pearl Harbor coming, and was told not to worry about it. |
| FuG 220 Lichtenstein SN-2 Radar | Germany | WWII, from 1943 | Night fighter crews called these the stag's antlers. |
| FuG 240 Berlin Radar | Germany | WWII, from 1943 | Germany's answer to the Allied dish radars, copied from one that fell out of the sky near Rotterdam. |
| Gneis-2 Radar | USSR | WWII, from 1943 | The first Soviet airborne radar. |
| SCR-584 Radar | USA | WWII, from 1943 | The American gun-laying radar of 1944, and the best of the war: it searched the sky by itself and then followed one aircraft without anyone touching it. |
| SCR-720 Radar | USA, UK | WWII, from 1943 | The dish in the nose of the P-61 Black Widow. |
| AI Mk 17 Radar | UK | Postwar | The night radar of the Gloster Javelin. |
| Hughes E-4 Radar | USA | Postwar | The brain of the F-86D Sabre Dog. |
| RP-1 Izumrud Radar Nose | USSR | Postwar | Two radars in one air intake: the bulge on the upper lip searches, the cone in the middle locks on and follows. |
| SNR-75 Fan Song Radar | USSR | Postwar | Guides the SA-75 missile, which can't fly without it. |

</details>

<details>
<summary><b>Ammunition boxes</b> (10)</summary>

| Part | About |
| --- | --- |
| .303 / 7.92 mm Ammo Box | A steel box with 800 rounds of .303 / 7.92 mm ammunition for every rifle caliber gun: Browning .303, Vickers, Lewis, LMG 08/15, Parabellum, MG 15, MG 17 and ShKAS. |
| Self-Filling Ammo Box | Fills itself with whatever the guns on your aircraft fire, and shares its room among them so that they all run dry together. |
| .50 cal Ammo Box | A steel box with 200 rounds of .50 cal ammunition for every .50 cal and 12.7 mm gun: Browning AN/M2, MG 131, Berezin UBS and UBT, Ho-103 and Breda-SAFAT. |
| 20 mm Ammo Box | A steel box with 120 rounds of 20 mm ammunition for all our 20 mm guns: Hispano, MG 151/20, ShVAK, Type 99, M39 and the M24 of the B-36 turret. |
| 23x152 mm Ammo Box | A steel box with 45 rounds of 23x152 mm ammunition for the VYa-23. |
| 37x145 mm Ammo Box | A steel box with 20 rounds of 37x145 mm ammunition for the M4 cannon and the 37 mm M1916, M6 and Pak 36. |
| 30 mm Ammo Box | A steel box with 55 rounds of 30 mm ammunition for every 30 mm gun: MK 108, ADEN and NR-30. |
| 40-57 mm Ammo Box | A steel box with 8 rounds of 40-57 mm ammunition for the Vickers S 40 mm, Molins 57 mm, NS-45 and Ho-401 cannons and the 2-pounder, 3-pounder, 45 mm 20-K and 5 cm KwK 38. |
| 75-102 mm Ammo Box | A steel box with 4 rounds of 75-102 mm ammunition for the T13E1 75 mm, BK 7,5 and Ansaldo 102 mm cannons and the 76 mm F-34, 20-pounder, 85 mm ZiS-S-53, 8.8 cm KwK 36 and 90 mm M3. |
| 120-122 mm Ammo Box | A steel box with 2 rounds of 120-122 mm ammunition for the 120 mm L1 and 122 mm D-25TA tank guns. |

</details>

<!-- parts-list end -->

Each engine has bare and cowled looks on one part. The propeller engines come with a flat end for a fuselage, or as a skewed or straight nacelle for a wing.

## Install

On this page press the green **Code** button, then **Download ZIP** (about 1.2 GB). Unpack it, copy `GameData/KerbachEngineering` into the `GameData` folder of your KSP install, then restart KSP.

| Mod | What it is for |
| --- | --- |
| BDArmory Plus and Module Manager | Guns, turrets, tanks, bombs, rockets, torpedoes, guided weapons and radars |
| Harmony | Tanks and hit marks |
| Textures Unlimited and Module Manager | Skins and recoloring |
| Ferram Aerospace | Optional. The procedural parts support it, but the test runs are made without it |

## Find the parts

In the editor, open the advanced part list (arrow at the top left) and choose the Kerbach Engineering section: pick an era there, then narrow it down by type and country in the window beside the list. Filter by Manufacturer, then Kerbach Engineering, works too.

## Folders

- `GameData/`: the mod itself
- `toolkit/`: the scripts that build the models, textures and sounds
- `previews/`: pictures of each part
- `docs/`: the plan, this page's pictures, research notes and a [primer](docs/PRIMER.md) for anyone who wants to work on the mod

## License
- The mod (models, textures, sounds, configs and previews): [CC BY-NC-SA 4.0](LICENSE). Credit Kerbach-Kerman, no commercial use, and share changed versions under the same license.
- The Python scripts in `toolkit/`: [MIT](toolkit/LICENSE).

The gun sounds and some engine sounds are made from other people's recordings (some are CC BY 3.0, CC BY 4.0 or CC BY-NC 3.0, so they need their credit): see `GameData/KerbachEngineering/Sounds/CREDITS.txt`.
