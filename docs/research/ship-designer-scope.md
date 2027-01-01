# Ship designer: scope, carriers first

1 January 2027, third round, after the mod's owner tried the second window. Nothing here is built. This page and the window are judged before anything is.

**Changed since the second round**
1. **Height and draft**: fullness and flight deck height are one slider, Height, from keel to deck. Draft is a gauge that can't be dragged, with the deepest allowed marked. Height above water is height minus draft.
2. **Deck width** sets the largest wingspan and how many aircraft start at once.
3. **Aircraft have sizes.** A new tab reads saved craft from their files and says what fits where, and if not, why. Typical sizes stand in until a craft is picked.
4. **The hangar has a weight**, and the ship is always weighed with every aircraft and all supplies aboard.
5. **Lifts** change the strike time with aircraft on deck too, and their size is a choice.
6. **The island** changes launch, landing and warning. Its size is a choice again.
7. **Fire**, with armor-piercing and high-explosive bombs.
8. **Separate machinery units** make Essex 450,000 dearer, 2.20 to 2.65 million.
9. **Calibers are sliders** that catch at real ones.
10. **Big guns** take far more weight and hull, and the drawing shows where.

- Picture of the window: [previews/designer-ship-window.png](../../previews/designer-ship-window.png)
- Every tab and a fire: [on a computer](../../previews/designer-ship-tabs-computer.png), [on a phone](../../previews/designer-ship-tabs-phone.png)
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

Later ships use the same hull and the same window. Battleships add armored turrets, destroyers torpedo tubes. Flight deck, hangar and flight gear are then left out. Destroyers and submarines are made this way: [destroyers](../../toolkit/plugin/destroyerdesign/README.md), [submarines](../../toolkit/plugin/subdesign/README.md).

## Window
The approved layout of the tank designer. Three bars on top: weight by what it is spent on, aircraft in the hangar, and stability. Drawing: side view, flight deck from above, and a larger cross-section from astern. A click on a piece opens its tab.

Dials: weight, speed, turning circle, aircraft, minutes to launch a strike, minutes to land it, hit points, torpedoes on one side before she is lost, how well the crew works, warning of an attack, parts, cost.

### What each slider and choice is for
| Tab | Option | The player gains | and pays |
| --- | --- | --- | --- |
| Hull | Length | room for deck, hangar, machinery | weight, cost, wider turns |
| | Beam | stability, deeper torpedo protection, tighter turns | weight, cost |
| | **Height** | hangar and deck stay clear of the water | stability, weight |
| | Draft, only shown | | |
| | Ballast | stability without a wider hull | weight, speed |
| | Bow open or closed | looks, KSP has no waves | a little weight |
| Flight deck | Length | heavier aircraft roll off without a catapult, more stand on deck | weight high up |
| | **Width** | wider wings clear the island, more aircraft start at once, more stand on deck | weight high up |
| | Angled | landings are faster and need no barrier | a much wider deck |
| Aircraft | **Saved craft, or typical ones** | a bigger strike | weight, crew, cost, space by their real size |
| | Fuel and bombs | more strikes before she has to restock | weight, room for the crew, feeds a fire |
| Hangar and lifts | Two hangars, hangar length | aircraft under cover | weight, a floor close to the water |
| | Hangar height | taller aircraft fit | a floor closer to the water |
| | Open or closed sides | open: quick launch, blast escapes, fire feeds less. Closed: dry when she leans | the other's advantage |
| | Lifts | faster launch and landing | weight, deck edge |
| | **Size of lifts** | larger and heavier aircraft fit below | weight |
| Island | **Island and its size** | flight control: faster launch and landing; radar sits higher | parked aircraft, width for wings |
| | Funnel | at the side: free deck | openings near the water |
| | Radar | attackers are seen earlier | research |
| Armor | Belt | stops shells, hit points | weight, cost |
| | Flight deck, hangar deck, armor deck | stop a bomb at that deck | stability, weight |
| | Torpedo bulkhead | holes open fewer rooms | weight |
| Compartments | Bulkheads, side layers | less water comes in | weight, room for the crew |
| | Pumps, crew | less water stays in, faster launch | research, cost |
| Machinery | Power | speed | weight, fuel, cost, length of the hull |
| | Propellers | she keeps moving after a hit | weight |
| | Separate units | she keeps moving and pumping after a hit | cost, a quarter of a million and more, weight, length |
| | Range | longer voyages | weight |
| Guns | Big guns, 152 to 457 mm | she can fight ships herself | see below |
| | Anti-aircraft guns, 76 to 127 mm | defense | weight, crew, deck edge, parts |
| Flight gear | Catapults | short decks, jets, faster launch | weight, research |
| | Wires, barrier | faster landings | room for parked aircraft |
| | Parked aircraft on deck | many more aircraft, faster launch | a bomb finds them |

Dropped or merged: fullness (now part of the presets), hangar width (follows the beam), number of batteries, number of barriers, and the second slider for deck armor.

### Stability
The bar shows how steady she is, and beside it how far she leans at full speed and full rudder. That lean was up to twice too much until it was measured in KSP ([pull request 6](https://github.com/Kerbach-Kerman/Kerbach-Engineering/pull/6)); for the four hulls tried there the rule is now within a degree. In the game it comes from the same three things as in the trial: how high the weights sit, the beam, and the water inside. The Hull tab names what works against it, such as turrets or deck armor. To make her steadier: more beam, ballast, a lower deck, or less weight up there.

### A reason for a big ship
The crew's quarters are what is left of the hull after machinery, magazines and stores. Crowded crews work worse, at 60 % at the least: launching, landing and stopping leaks all take longer. More length, or fewer guns and aircraft, helps.

### Hit points and water
Two separate things. Shells and bombs wear down hit points; at zero she can't fly or fight, but still floats. Water alone decides whether she sinks.

### Big guns
Each mount counts turret, armored shaft under it, armored magazine, shells and powder, hoists and a stiffer hull as weights of their own. Shafts and magazines take length from the hull, and with it from hangar, machinery, fuel and crew. The side view and the cross-section draw them.

Two triple 406 mm beside the island of Essex: turrets 3,485 t, shafts 4,187 t, magazines 1,753 t, ammunition 1,152 t, stiffer hull 871 t, hoists 1,220 t. They fill 73 m of the hull, she gets 11,589 t heavier and would roll over.

On Essex, from `check_choices.js`. The second line is the same ship with enough beam to be as steady as without them.

| | Weight t | Knots | Lean in a turn | Room for aircraft | Flight deck m | Torpedoes |
| --- | --- | --- | --- | --- | --- | --- |
| Her own guns only | 42,003 | 31.8 | 11° | 105 | 263 | 4 |
| 4 twin 203 beside the island | 43,462 | 31.7 | 27° | 84 | 263 | 2 |
| … with 29.6 m of beam | 45,125 | 31.5 | 12° | 84 | 263 | 4 |
| 3 triple 203 on the bow | 43,369 | 31.7 | 21° | 62 | 167 | 3 |
| … with 29.4 m of beam | 44,806 | 31.5 | 11° | 62 | 167 | 4 |
| 10 single 203 in the side | 43,598 | 31.7 | 13° | 99 | 263 | 4 |
| … with 28.7 m of beam | 44,113 | 31.6 | 11° | 99 | 263 | 4 |
| 2 triple 356 on the bow | 48,994 | 31.1 | 60° | 60 | 166 | 1 |
| … with 31.9 m of beam | 53,767 | 30.7 | 12° | 60 | 166 | 4 |

What they did to American carriers is in [carrier-figures.md](carrier-figures.md).

### Hangar and weight
**A hangar adds weight.** It needs a strong floor, sides, fire curtains, and makes the ship taller. The sources show the direction: the armored box round the hangar of Illustrious weighed about 1,500 t, and she lost the second hangar that Ark Royal had, to stay steady. No source found gives the weight of a plain hangar, so the rule's figure is a guess: 0.2 t for each square metre of floor, plus the sides. On Essex, 200 m instead of 80 m of hangar add about 660 t.

Weight, draft and speed always assume a full load: every aircraft fueled and armed, all fuel, bombs and shells.

### Aircraft by size
The window reads `size = span,height,length` from a saved craft and checks it against hangar, lifts and deck. Folded wings count only for the typical aircraft, as KSP craft don't fold.

| Sample craft | Essex | Casablanca |
| --- | --- | --- |
| Spitfire IX, 11.2 x 9.5 x 3.5 m | hangar, takes off | hangar, takes off |
| Beaufighter, 17.6 x 11.2 x 4.6 m | on deck, too big for the lifts | on deck, too big for the lifts |
| Lancaster, 31.1 x 17.9 x 6.0 m | on deck only, too high for the hangar; its wings don't clear the island, so it can't take off | the same |

### Test damage
A button in the drawing. The player picks a torpedo, or an armor-piercing or high-explosive bomb of 500 kg, and clicks the ship. Time then runs, and can be dragged back and forth. Shown: water and list over time, what ran in, what the crew stopped, what the pumps threw out, what stays inside, speed and hit points left. In plain words: whether she is lost and why, what saved her, or which single change would have saved her, with a button that makes it. Those changes are found by trying each on the same ship with the same hits.

**Fire.** Armor-piercing bombs go through 100 mm of deck in all and burst deep inside. High-explosive ones go through 45 mm, and start the larger fires. Aviation fuel, loaded aircraft and closed hangar sides feed a fire, crew and pumps fight it. While it burns it takes hit points and aircraft, and the crew stops fewer leaks. At no hit points she burns out. The window draws the fire, plots it over time beside water, list and hit points, and names it when it decided the loss.

Two bombs on Essex: high-explosive ones cost her about 8,300 hit points by the time the fire is out, armor-piercing ones about 1,100 after the strike itself. With closed sides and a green crew the high-explosive ones burn her out in 230 minutes. Two torpedoes let in 2,248 t of water, and about 2,500 t with such a fire aboard.

## Presets
Eleven: Casablanca, Independence, Ark Royal, Yorktown, Illustrious, Shōkaku, Essex, Lexington (new, for her big guns), Shinano, Midway, Forrestal. Each stands for something else: cheap, small and fast, two closed hangars, open hangar, armored deck, two hangars and high speed, the standard fleet carrier, big guns beside the island, a converted battleship, the largest straight deck, angled deck and jets.

First version: **Essex** first, then Casablanca, Ark Royal, Illustrious and Forrestal, which together use nearly every option.

## Rules
- **Weight** = hull + armor + machinery + fuel + guns + aircraft, all at full load. Bare hull = 0.1135 x root of fullness x (length x beam)^1.4, more or less with height, plus 0.25 t for each square metre of deck beyond the hull. Hangar and island come on top. Fitted to the eleven ships.
- **Speed**: power = weight^(2/3) x speed^3 / c, the navies' rule of thumb, with weight in long tons and speed in knots. c falls with speed for a given length, and with fullness. In KSP speed must come from the water code, and this rule is the measure for it.
- **Stability** (metacentric height): from beam, draft and how high the weights sit. Under 0.8 m the design is refused as top-heavy. Armor on the flight deck costs most of it.
- **Room for aircraft**: each takes the space of its folded or real size. With a deck park, part of the flight deck counts too, less what wires, turrets, island and funnel take.
- **Strike time**: the number that start at once grows with the deck's width; lifts bring up the rest and clear the deck, and the island's flight control shortens both ways.
- **Machinery** takes a length of hull that grows with power and shrinks with beam, 44 % of the hull at most. Separate units need 15 % more and survive a hit better.
- **Hangar floor** at least 2 m above the water, because water that reaches it ends the ship.
- **Big guns**: turrets are fitted to two real ones, the twin 203 mm with 190 t and the triple 406 mm with about 1,730 t. Width of the ring, armor of shaft and magazine, hoists and stiffening are guesses that grow smoothly with caliber.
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
| Casablanca | 10,800 | 11,077 | -3 % | 6.1 | 6.3 | 18.7 | 19 | 7 |
| Independence | 17,300 | 14,751 | 17 % | 8.7 | 7.4 | 31.8 | 31.5 | 7 |
| Ark Royal | 31,900 | 28,164 | 13 % | 9.6 | 8.5 | 30.3 | 31 | 17 |
| Yorktown | 28,600 | 25,900 | 10 % | 8.7 | 7.9 | 32.1 | 32.5 | 15 |
| Illustrious | 29,500 | 29,465 | 0 % | 8.8 | 8.8 | 31.1 | 30 | 17 |
| Shōkaku | 34,400 | 32,105 | 7 % | 9.5 | 8.9 | 33.6 | 34.5 | 13 |
| Essex | 42,000 | 36,960 | 14 % | 9.5 | 8.4 | 31.8 | 33 | 18 |
| Lexington | 42,700 | 43,746 | -2 % | 9.1 | 9.3 | 33.6 | 33.25 | 20 |
| Shinano | 61,600 | 73,000 | -16 % | 9.1 | 10.8 | 29.6 | 28 | 18 |
| Midway | 60,800 | 60,963 | 0 % | 10.5 | 10.5 | 33.1 | 33 | 29 |
| Forrestal | 79,200 | 82,300 | -4 % | 10.5 | 10.9 | 34.3 | 34 | 9 |

The fit is a little worse than in the second round (-12 to +12 %), because a wider hull now has to lift the ship and the hangar has a weight. Too heavy: Independence (built on a light cruiser), Essex and Ark Royal. Too light: Shinano (a converted battleship whose bulges the rule doesn't know). Crew is within about 20 % for American ships, but up to half too high for British and Japanese ones.

## Checks, all without KSP
In `toolkit/plugin/shipdesign/mockup`:
- `check_presets.js`: the table above, and 20,000 random designs. No broken figure, and the window's own buttons could put every faulty one right.
- `check_choices.js`: each slider and choice from lowest to highest, and whether the figures go the right way; draft, saved craft, fire, calibers, stability, cost, guns and damage.
- `check_window.js`: a real mouse drag on every slider, leaving the bar; the draft gauge, which must not; a craft read from its file; damage by mouse; 1,500 random clicks; phone width.

## Storing aircraft in KSP
How it would work. **None of it has been tried.**
1. **Measuring.** In the editor the size comes from the craft file, as in the window. In flight the plugin measures a craft that has landed on deck and stands still, from the outline of its parts, and adds up its weight. Then it runs the same check and says what doesn't fit.
2. **Storing.** The player parks on a lift or in a marked place and picks "Take below". The plugin writes the craft down as KSP does in a saved game, keeps that inside the ship's own saved data, and removes the craft from the world. The ship gets its weight, and the space counts as used.
3. **Bringing it back.** The player picks one from the list. The plugin waits until the place on deck is free, creates the craft there from what it wrote down, at the ship's speed and heading, and holds it until physics has settled.
4. **Aircraft that were never on deck.** What the designer put into the hangar starts as a craft file and is created from it the first time. BDArmory's own way to create a craft from a file (`SpawnVesselFromCraftFile`) already works in our automatic tests, on land.

Why store at all: an aircraft in the hangar would otherwise be 20 or more parts that the game works out all the time.

**Unproven, and each needs a trial in KSP**
- Creating a craft on a moving, leaning deck without it jumping, sinking in or breaking.
- Damage, ammunition, fuel and crew staying as they were. Fuel and ammunition are saved with each part; BDArmory's hit points and team are not checked.
- Quicksave, leaving the scene and returning with craft stored.
- Whether the pilot stays in the craft or moves to the ship, so that nobody counts twice or is lost.
- Craft built in the VAB: the order of the three sizes may differ there. Our three samples are all from the SPH.
- Weight: the craft file's header doesn't give it, so the window guesses it from the size (Spitfire 3.6 t, against 2.9 t measured in KSP). In the game it is added up.

## Fire in KSP
How it would work. **None of it has been tried.** KSP has no fire that fits, so it is a number in the ship's own plugin, as the water is.
1. **The hit.** The trial hull in pull request 3 already learns from BDArmory where an explosion or shot strikes and how strong it is. That part has worked in KSP.
2. **What kind of bomb.** BDArmory doesn't tell the hull whether a bomb was made to pierce armor. Either our own bombs carry that as a field that the hull reads, or it follows from the weight of the charge against the weight of the bomb. Bombs of other mods then count as high-explosive.
3. **Burning.** Each room near the hit gets a fire figure that grows or shrinks by the window's rules. It takes hit points, slows the crew's work on leaks, and destroys stored aircraft one by one. Water in a room puts the fire out.
4. **What is seen.** Flames and smoke from a few fixed emitters at the burning place, as many as the game's speed allows.

**Unproven:** telling the two kinds of bomb apart, taking hit points bit by bit without BDArmory destroying the one part before the ship is lost, and how flames look and what they cost on a 250 m hull.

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
5. **The other five presets**, prices, research parts, storing aircraft, fire and magazine explosions.

Before step 3 the pictures of the hull are shown outside the game, as the skill `kerbach-designer-window` asks.

## Not solved yet
- **Getting to sea.** KSP launches only from runway and pad. The plan's own base system is to bring launch sites on water. Until then, Vessel Mover.
- **KSP's hangar** is far smaller than a 300 m ship. How the editor copes is not known.
- **BDArmory's ship pilot** hasn't been tried with our hulls.
- **Breaking in two** can't be done as a physical event with one part. A lost ship could be drawn in two halves, the second as loose wreckage.
- **Parts that dip in**, such as gun mounts, still get KSP's own water.

## Placeholders
Prices, eras, caps, space for each aircraft, crew and quarters, minutes to launch and land, warning times, hit points, damage test and fire, sizes and weights of typical aircraft, weight of hangar and island, weights of guns apart from the two real turrets. They make the window move and shouldn't be copied into KSP without a check.

## Questions for the owner
1. Is this third window right?
2. Are these the presets, with Lexington added and Essex first?
3. Flooding at 30 times real speed?
