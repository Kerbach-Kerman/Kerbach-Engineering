# Ship designer: scope, carriers first

1 January 2027, second round, after the mod's owner tried the first window. Nothing here is built. This page and the window are judged before anything is.

**Changed since the first round**
1. **Sliders** follow the mouse until it is released. The window no longer replaces what it shows, it only changes it.
2. **Every slider says what it gains and pays**, and the dials show the difference while it moves. Those without an answer are gone or merged.
3. **Cost** is a thousand times higher: Essex 2.2 million, a Sherman 1,715.
4. **Big guns** from 152 to 406 mm stand beside the island, on the bow or in the hull's side, and cost deck, hangar, aircraft and stability.
5. **Test damage**, a button in the drawing: click where a torpedo or bomb hits and watch the water.

- Picture of the window: [previews/designer-ship-window.png](../../previews/designer-ship-window.png)
- Clickable mock-up: `python3 toolkit/plugin/shipdesign/mockup/build.py ship.html`, then open ship.html in a browser
- All rules and figures: `toolkit/plugin/shipdesign/mockup/ship-rules.js`
- Eleven real carriers with sources: [carrier-figures.md](carrier-figures.md)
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
- **Big guns and heavy anti-aircraft guns**: one generated part for each mount, resizable.
- **Light guns**: batteries. One part is one weapon with several barrels, because every firing gun in BDArmory checks every craft in the battle. Up to 10 batteries for a whole ship, and the window sets how many.

The presets come to 7 to 29 parts without their aircraft. The plan allows 60.

Later ships use the same hull and the same window. Battleships add armored turrets, destroyers torpedo tubes. Flight deck, hangar and aircraft gear are then left out.

## Window
The approved layout of the tank designer. Three bars on top: weight by what it is spent on, aircraft in the hangar, and stability. Drawing: side view, flight deck from above, and a larger cross-section from astern. A click on a piece opens its tab.

Dials: weight, speed, turning circle, aircraft, minutes to launch a strike, minutes to land it, hit points, torpedoes on one side before she is lost, how well the crew works, warning of an attack, parts, cost. Draft, balance and number of crew are no longer shown.

### What each slider and choice is for
| Tab | Option | The player gains | and pays |
| --- | --- | --- | --- |
| Hull | Length | room for deck, hangar, machinery | weight, cost, wider turns |
| | Beam | stability, deeper torpedo protection, tighter turns | weight, cost |
| | Fullness | carries more weight | speed |
| | Flight deck height | the hangar stays dry longer when she floods | stability |
| | **Ballast** (new) | stability without a wider hull | weight, speed |
| | Bow open or closed | looks, KSP has no waves | a little weight |
| Flight deck | Length, width | heavier aircraft roll off without a catapult, more stand on deck | weight high up |
| | Angled | landings are faster and need no barrier | a much wider deck |
| Hangar and lifts | Aircraft | a bigger strike | weight, crew, cost |
| | **Fuel and bombs** (new) | more strikes before she has to restock | weight, room for the crew |
| | Two hangars, hangar length | aircraft under cover | a floor close to the water, space |
| | Hangar height | taller aircraft fit | a floor closer to the water |
| | Open or closed sides | open: quick launch, blast escapes. Closed: dry when she leans | the other's advantage |
| | Lifts | faster launch | weight, deck edge |
| Island | Island, funnel | radar, turrets | parked aircraft |
| | Radar | attackers are seen earlier | research |
| Armor | Belt | stops shells, hit points | weight, cost |
| | Flight deck, hangar deck, armor deck | stop a bomb at that deck | stability, weight |
| | Torpedo bulkhead | holes open fewer rooms | weight |
| Compartments | Bulkheads, side layers | less water comes in | weight, room for the crew |
| | Pumps, crew | less water stays in, faster launch | research, cost |
| Machinery | Power | speed | weight, fuel, cost, length of the hull |
| | Propellers, separate units | she keeps moving and pumping after a hit | weight, length |
| | Range | longer voyages | weight |
| Guns | Big guns | she can fight ships herself | see below |
| | Anti-aircraft guns | defense | weight, crew, deck edge, parts |
| Aircraft gear | Catapults | short decks, jets, faster launch | weight, research |
| | Wires, barrier | faster landings | room for parked aircraft |
| | Parked aircraft on deck | many more aircraft, faster launch | a bomb finds them |

Dropped or merged: hangar width (follows the beam), island length, number of batteries, number of barriers, and the second slider for deck armor.

### Stability
The bar shows how steady she is, and beside it how far she leans at full speed and full rudder. In the game it comes from the same three things as in the trial: how high the weights sit, the beam, and the water inside. The Hull tab names what works against it, such as turrets or deck armor. To make her steadier: more beam, ballast, a lower deck, or less weight up there.

### A reason for a big ship
The crew's quarters are what is left of the hull after machinery, magazines and stores. Crowded crews work worse, at 60 % at the least: launching, landing and stopping leaks all take longer. More length, or fewer guns and aircraft, helps.

### Hit points and water
Two separate things. Shells and bombs wear down hit points; at zero she can't fly or fight, but still floats. Water alone decides whether she sinks.

### Big guns
On Essex, from `check_choices.js`. The second line is the same ship with enough beam to be as steady as without them.

| | Weight t | Knots | Lean in a turn | Room for aircraft | Flight deck m | Torpedoes |
| --- | --- | --- | --- | --- | --- | --- |
| Her own guns only | 41,390 | 31.9 | 8° | 135 | 263 | 5 |
| 4 twin 203 beside the island | 43,515 | 31.7 | 26° | 107 | 263 | 3 |
| … with 30.4 m of beam | 46,652 | 31.3 | 9° | 107 | 263 | 5 |
| 3 triple 203 on the bow | 43,554 | 31.7 | 17° | 93 | 179 | 3 |
| … with 30 m of beam | 46,116 | 31.4 | 8° | 93 | 179 | 5 |
| 10 single 203 in the side | 42,864 | 31.7 | 12° | 127 | 263 | 4 |
| … with 29.3 m of beam | 44,346 | 31.6 | 8° | 127 | 263 | 5 |
| 2 triple 356 on the bow | 48,115 | 31.2 | 60° | 87 | 169 | 1 |
| … with 32.9 m of beam | 55,184 | 30.5 | 9° | 87 | 169 | 5 |

Weight alone slows a big ship little, as with the real ones. The price is stability, flight deck, hangar and aircraft, and then the wider hull that carries it all. What they did to American carriers is in [carrier-figures.md](carrier-figures.md).

### Test damage
A button in the drawing. The player picks torpedo or 500 kg bomb and clicks the ship. Time then runs, and can be dragged back and forth. Shown: water and list over time, what ran in, what the crew stopped, what the pumps threw out, what stays inside, speed and hit points left. In plain words: whether she is lost and why, what saved her, or which single change would have saved her, with a button that makes it. Those changes are found by trying each on the same ship with the same hits.

Draft is not a slider. It follows from the weight, so more armor pushes the ship down, and a wider hull lifts her again.

## Presets
Eleven: Casablanca, Independence, Ark Royal, Yorktown, Illustrious, Shōkaku, Essex, Lexington (new, for her big guns), Shinano, Midway, Forrestal. Each stands for something else: cheap, small and fast, two closed hangars, open hangar, armored deck, two hangars and high speed, the standard fleet carrier, big guns beside the island, a converted battleship, the largest straight deck, angled deck and jets.

First version: **Essex** first, then Casablanca, Ark Royal, Illustrious and Forrestal, which together use nearly every option.

## Rules
- **Weight** = hull + armor + machinery + fuel + guns + aircraft. Bare hull = 0.0505 x root of fullness x (length x beam)^1.5, plus 0.2 t for each square metre of deck beyond the hull. Fitted to ten ships; Lexington was added later and came out 1 % off without any change.
- **Speed**: power = weight^(2/3) x speed^3 / c, the navies' rule of thumb, with weight in long tons and speed in knots. c falls with speed for a given length, and with fullness. In KSP speed must come from the water code, and this rule is the measure for it.
- **Stability** (metacentric height): from beam, draft and how high the weights sit. Under 0.8 m the design is refused as top-heavy. Armor on the flight deck costs most of it.
- **Room for aircraft**: 40 to 46 square metres for a folded propeller aircraft, 100 for a jet. With a deck park, 36 % of the flight deck counts too, less what wires, turrets and funnel take.
- **Machinery** takes a length of hull that grows with power and shrinks with beam, 44 % of the hull at most. Separate units need 15 % more and survive a hit better.
- **Hangar floor** at least 2 m above the water, because water that reaches it ends the ship.
- **Big guns**: a twin turret of 203 mm weighs 190 t, other calibers go with caliber^2.7. Shaft, magazine and a stiffer deck make it 2.5 times that (guess). Beside the island each takes 9 m of hangar; on the bow each shortens flight deck and hangar by 20 m; in the side they narrow the hangar. All grow with caliber.
- **Deck edge**: heavy mounts, batteries and edge lifts share it.
- **Armor** covers the middle 60 % of the length, and on the flight deck 40 % of its area.

## Flooding and sinking
The window's damage test is a simplification that shows which choices help: water comes in within minutes, leaks grow over about an hour, and all hits strike at once. The real thing is the study in pull request 3, and it works like this:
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
| Casablanca | 9,800 | 11,077 | -12 % | 5.6 | 6.3 | 19.0 | 19 | 7 |
| Independence | 16,400 | 14,751 | 11 % | 8.2 | 7.4 | 32.0 | 31.5 | 7 |
| Ark Royal | 29,200 | 28,164 | 4 % | 8.8 | 8.5 | 30.7 | 31 | 17 |
| Yorktown | 27,500 | 25,900 | 6 % | 8.4 | 7.9 | 32.3 | 32.5 | 15 |
| Illustrious | 29,700 | 29,465 | 1 % | 8.9 | 8.8 | 31.1 | 30 | 17 |
| Shōkaku | 33,300 | 32,105 | 4 % | 9.2 | 8.9 | 33.8 | 34.5 | 13 |
| Essex | 41,400 | 36,960 | 12 % | 9.4 | 8.4 | 31.9 | 33 | 18 |
| Lexington | 43,200 | 43,746 | -1 % | 9.2 | 9.3 | 33.5 | 33.25 | 20 |
| Shinano | 64,300 | 73,000 | -12 % | 9.5 | 10.8 | 29.4 | 28 | 18 |
| Midway | 62,500 | 60,963 | 3 % | 10.8 | 10.5 | 33.0 | 33 | 29 |
| Forrestal | 83,000 | 82,300 | 1 % | 11.0 | 10.9 | 34.0 | 34 | 9 |

Too heavy: Independence (built on a light cruiser) and Essex. Too light: Shinano (a converted battleship whose bulges the rule doesn't know) and Casablanca (merchant construction). Crew is within about 15 % for American ships, but up to half too high for British and Japanese ones.

## Checks, all without KSP
In `toolkit/plugin/shipdesign/mockup`:
- `check_presets.js`: the table above, and 20,000 random designs. No broken figure, and the window's own buttons could put every faulty one right.
- `check_choices.js`: each slider and choice from lowest to highest, and whether the figures go the right way; stability, cost, guns and damage.
- `check_window.js`: a real mouse drag on every slider, leaving the bar; damage by mouse; 1,500 random clicks; phone width.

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
3. **First playable version**: hull, flight deck, hangar, island, armor, compartments and the damage test in this window; Essex, then the other four of the first version. Heavy guns and batteries placed by the window. She floats, drives, fights and sinks. Aircraft stand on deck and take off.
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
Prices, eras, caps, space for each aircraft, crew and quarters, minutes to launch and land, warning times, hit points, damage test, weights of guns apart from the 203 mm turret. They make the window move and shouldn't be copied into KSP without a check.

## Questions for the owner
1. Is this second window right?
2. Are these the presets, with Lexington added and Essex first?
3. Flooding at 30 times real speed?
