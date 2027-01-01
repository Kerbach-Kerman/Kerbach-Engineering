# Ship designer: scope, carriers first

1 January 2027, first round. Nothing here is built. The mod's owner judges this page and the window before anything is.

- Picture of the window: [previews/designer-ship-window.png](../../previews/designer-ship-window.png)
- Clickable mock-up: `python3 toolkit/plugin/shipdesign/mockup/build.py ship.html`, then open ship.html in a browser
- All rules and figures: `toolkit/plugin/shipdesign/mockup/ship-rules.js`
- Ten real carriers with sources: [carrier-figures.md](carrier-figures.md)
- Trial of a one-part hull in KSP: [pull request 3](https://github.com/Kerbach-Kerman/Kerbach-Engineering/pull/3), first run on 1 January 2027

Settled already: carriers first, real sizes up to super battleships and early supercarriers, realistic sinking, one hull part if that can do it, role tag `ke_ship`.

## What the trial in KSP shows
**First run: one part works, at 250 m.** It floated, drove, carried an aircraft that parked and landed on it, took torpedo hits and sank, at full game speed. So the first row below holds so far. The hull lay 1.35 m too deep, because BDArmory added armor weight by the size of the part's box. The correction waits for a second run, and a length of 330 m has not been tried.

| If the trial shows | Then |
| --- | --- |
| One part floats, takes hits and sinks | One hull part. This page holds as written |
| KSP can't handle one part this large | Three to five hull sections, filled in by the window and each resizable. Window, rules and flooding stay. The part count goes up by two to four, Hull gets a row for the number of sections, and the joints need a trial of their own |
| It works, but only up to a certain length | One part up to there, sections above. The length slider says where that is |
| Hits don't arrive at the right place | Holes by part: sections become necessary for damage even if one part floats |
| Aircraft can't stand or land on a moving deck | Wires and catapults come later, and carriers only launch at first |
| The ship slows the game down | Fewer rooms to work out, and the water is calculated less often |

Top speed waits for the second trial in `docs/PLAN.md`, ship propulsion. With today's water code the real power is not enough, because waves cost too much on long hulls (`toolkit/plugin/water/WaterFigures.cs`, an estimate).

Everything else on this page doesn't depend on a trial: the tabs, the presets, the locks, the flight deck, hangar, island and guns.

## Parts
- **Hull**, one part (see above): hull, flight deck, hangar, island, lifts, propellers, rudders, machinery, catapults, wires. Name `kerbachShip_hull` (suggested).
- **Heavy guns** from 76 mm: one generated part for each mount, single or twin, resizable.
- **Light guns**: batteries. One part is one weapon with several barrels, because every firing gun in BDArmory checks every craft in the battle. 6 to 10 batteries for a whole ship.

The ten presets come to 7 to 29 parts without their aircraft. The plan allows 60.

Later ships use the same hull and the same window. Battleships add armored turrets, destroyers torpedo tubes. Flight deck, hangar and aircraft gear are then left out.

## Window
The approved layout of the tank designer. Two bars on top: weight by what it is spent on, and aircraft in the hangar. Drawing: side view, flight deck from above, and a larger cross-section from astern. A click on a piece opens its tab.

| Tab | Options |
| --- | --- |
| Real carriers | List with search and eras |
| Hull | Length 120 to 330 m, beam 16 to 45 m, fullness, height of the flight deck, open or closed bow |
| Flight deck | Length, width, straight or angled (8 or 10.5 degrees), wooden or up to 90 mm of armor |
| Hangar and lifts | One or two levels, open or closed sides, length, width, height, 0 to 3 lifts in the middle, 0 to 4 at the deck edge, number of aircraft |
| Island | Starboard, port or none, length, funnel in the island or bent over the side, radar |
| Armor | Belt, flight deck, hangar deck, armor deck, torpedo bulkhead |
| Compartments | Number of bulkheads, side layers, pumps, crew. Buttons that try a torpedo and show the list |
| Machinery | Steam pistons, turbines or high-pressure turbines; power; 1 to 4 propellers; boilers together or in separate units; range |
| Guns | Caliber 76 to 203 mm, single and twin mounts, barrels of 37 to 40 mm and of 20 to 25 mm, number of batteries |
| Aircraft gear | Catapults none, hydraulic or steam, up to 4; arrestor wires; barriers; deck park |

Dials: weight, speed, draft, balance, aircraft, torpedoes on one side before she is lost, range, crew, parts, cost.

Draft is not a slider. It follows from the weight, so more armor pushes the ship down, and a wider hull lifts her again.

## Presets
Ten: Casablanca, Independence, Ark Royal, Yorktown, Illustrious, Shōkaku, Essex, Shinano, Midway, Forrestal. Each stands for something else: cheap, small and fast, two closed hangars, open hangar, armored deck, two hangars and high speed, the standard fleet carrier, a converted battleship, the largest straight deck, angled deck and jets.

First version: **Essex** first, then Casablanca, Ark Royal, Illustrious and Forrestal, which together use nearly every option.

## Rules
- **Weight** = hull + armor + machinery + fuel + guns + aircraft. Bare hull = 0.0505 x root of fullness x (length x beam)^1.5, plus 0.2 t for each square metre of deck beyond the hull. Fitted to the ten ships.
- **Speed**: power = weight^(2/3) x speed^3 / c, the navies' rule of thumb, with weight in long tons and speed in knots. c falls with speed for a given length. In KSP speed must come from the water code, and this rule is the measure for it.
- **Balance** (metacentric height): from beam, draft and how high the weights sit. Under 0.8 m the design is refused as top-heavy. Armor on the flight deck costs most of it.
- **Room for aircraft**: 40 to 46 square metres for a folded propeller aircraft, 100 for a jet. With a deck park, a third of the flight deck counts too.
- **Machinery** takes a length of hull that grows with power and shrinks with beam, 44 % of the hull at most. Separate units need 15 % more and survive a hit better.
- **Hangar floor** at least 2 m above the water, because water that reaches it ends the ship.
- **Deck edge**: heavy mounts, batteries and edge lifts share it.
- **Armor** covers the middle 60 % of the length, and on the flight deck 40 % of its area.

## Flooding and sinking
The window's torpedo button is a simplification that shows which choices help. The real thing is the study in pull request 3, and it works like this:
1. A hit makes a hole at the place where it struck. Its size follows from the charge, armor and torpedo bulkheads.
2. 70 to 170 compartments exist as numbers, not as parts. Water runs in, leaks on, and moves to the low side.
3. Pumps and counterflooding work against it until the machinery drowns.
4. Nothing is scripted. The ship lists, settles or capsizes by weight alone.

Outside KSP, one rigid hull sank this way in 14.4 hours where the real Ark Royal took 14.6, after fitting leaks and pumps to her. She leaned too far on the way. Shinano, with the same leaks and pumps but a hull height corrected after the first try, took 5.2 hours instead of 7.7.

Real sinkings take hours, so flooding runs faster than real time. Suggested: 30 times, which makes half an hour out of Ark Royal's 14.6. How fast is a question for the owner.

## Figures against the real ships
`node toolkit/plugin/shipdesign/mockup/check_presets.js` prints them. No preset shows a fault.

| Carrier | Weight t, rule | real | off | Draft m, rule | real | Knots, rule | real | Parts |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Casablanca | 9,900 | 11,077 | -10 % | 5.7 | 6.3 | 19.0 | 19 | 8 |
| Independence | 16,600 | 14,751 | 13 % | 8.3 | 7.4 | 31.7 | 31.5 | 7 |
| Ark Royal | 29,100 | 28,164 | 3 % | 8.8 | 8.5 | 30.4 | 31 | 15 |
| Yorktown | 27,500 | 25,900 | 6 % | 8.4 | 7.9 | 32.2 | 32.5 | 15 |
| Illustrious | 29,600 | 29,465 | 1 % | 8.8 | 8.8 | 30.9 | 30 | 15 |
| Shōkaku | 33,300 | 32,105 | 4 % | 9.2 | 8.9 | 33.7 | 34.5 | 15 |
| Essex | 41,200 | 36,960 | 12 % | 9.4 | 8.4 | 32.2 | 33 | 17 |
| Shinano | 64,200 | 73,000 | -12 % | 9.5 | 10.8 | 30.2 | 28 | 19 |
| Midway | 62,000 | 60,963 | 2 % | 10.7 | 10.5 | 33.2 | 33 | 29 |
| Forrestal | 82,200 | 82,300 | 0 % | 10.9 | 10.9 | 34.4 | 34 | 9 |

Too heavy: Independence (built on a light cruiser) and Essex. Too light: Shinano (a converted battleship whose bulges the rule doesn't know) and Casablanca (merchant construction). Crew is within about 15 % for American ships from Yorktown to Forrestal, but up to two thirds too high for British and Japanese ones.

The check also tries 20,000 random designs: no broken figure, and the window's own buttons could put every faulty one right.

## What Kerbals of Iron has to lock
Each option below gets a hidden part `kerbachOption_<word>`. **Which era it belongs to is a guess until the owner confirms it.**

| Option | From |
| --- | --- |
| Steam pistons, straight deck, one or two hangars, lifts in the middle | WWI |
| Geared turbines, hydraulic catapults, closed bow, torpedo bulkhead | Interwar |
| Separate machinery units, air search radar, armored flight deck, lifts at the deck edge | Early WWII |
| Strong pumps with counterflooding | Late WWII |
| High-pressure turbines, steam catapults, angled deck, height-finding radar | Postwar |

Caps by era, also guesses: hull length 200, 260, 270, 290, 310 m; power 90,000, 180,000, 180,000, 220,000, 290,000; flight deck armor none, none, 80, 90, 90 mm. The mock-up has a switch below the window that shows the locks. It doesn't lock the torpedo bulkhead yet, because the earliest era it can show is Interwar.

Saved as plain fields for KoI to read: length, beam, weight, power, speed, number of aircraft, heavy caliber, flight deck armor, catapult type, options used.

## Build order
1. **Trials**: one-part hull (pull request 3), then propulsion.
2. **Water code** into a plugin of its own, in a separate pull request, and its wave drag corrected for long hulls.
3. **First playable version**: hull, flight deck, hangar, island, armor and compartments in this window; Essex, then the other four of the first version. Heavy guns and batteries placed by the window. She floats, drives, fights and sinks. Aircraft stand on deck and take off.
4. **Flight operations**: wires, catapults, lifts that move, barriers. Needs the hook from the air lane.
5. **The other five presets**, prices, research parts, fire and magazine explosions.

Before step 3 the pictures of the hull are shown outside the game, as the skill `kerbach-designer-window` asks.

## Not solved yet
- **Getting to sea.** KSP launches only from runway and pad. The plan's own base system is to bring launch sites on water. Until then, Vessel Mover.
- **KSP's hangar** is far smaller than a 300 m ship. How the editor copes is not known.
- **BDArmory's ship pilot** hasn't been tried with our hulls.
- **Breaking in two** can't be done as a physical event with one part. A lost ship could be drawn in two halves, the second as loose wreckage.
- **Parts that dip in**, such as gun mounts, still get KSP's own water.

## Placeholders
Prices, eras, caps, space for each aircraft, crew, torpedo button, weights of guns. They make the window move and shouldn't be copied into KSP without a check.

## Questions for the owner
1. Are the tabs and options right, and is anything missing?
2. Are these the ten presets, and Essex the first?
3. Flooding at 30 times real speed?
