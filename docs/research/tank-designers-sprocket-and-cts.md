# How Sprocket and Cursed Tank Simulator let players design tanks, and what a KSP mod should borrow

Researched 30 December 2026 from the web. Neither game was played. Written to stand alone, for a Kerbal Space Program (KSP) 1.12.5 part mod whose parts already have "designer" windows.

**Marks:** each claim links its source as *official* (the developer's own post or page), *player* (tested or measured by players) or *opinion*. Official Sprocket patch notes are sometimes linked through SteamDB, which copies them. **My own suggestions are only in the summary and Part 4**, plus lines that start "My reading:".

---

## Summary

**Versions covered.** Sprocket 0.2.57.2, 18 December 2026 ([official][N57]). Cursed Tank Simulator (CTS), updated about 25 December 2026 ([player][RBX]); its last published change list is the "Hold the Line" playtest ([player][CLOG]).

**The two games sit at opposite ends.**

| | Sprocket | CTS |
|---|---|---|
| Idea | Shape the tank point by point, then fit every part inside it | Pick one hull, one turret, one gun |
| What limits a design | Physical fit, era, cost | Tier average |
| First tank | About 20 minutes to 3 hours | Three choices |
| Strength | Freedom and depth | Instant results, silly mixes |
| Weakness | Steep start, updates break old tanks | Balance, little to shape |

**What matters most for this mod**

1. **Aim between them.** Use Sprocket's trade-offs with CTS's small number of choices. A window with tabs, sliders and a drawing suits that middle ground.
2. **Use a space budget, not physical packing.** Sprocket once gave a hull an "internal space" number that crew and machinery used up. The version that became standard in November 2025 replaced it with real 3D fitting, down to posing crew limbs. For a window, the older idea fits far better.
3. **Make the turret ring the master number.** Gun size, crew, traverse and hull width can all hang on it, and it explains itself on a drawing.
4. **Always say why.** Sprocket's most useful warnings name the part in the way. The worst moments are silent: a gun that won't fire because the ammunition is the wrong caliber.
5. **Offer a basic and an advanced mode for drive.** Transmission design is a repeated annoyance in Sprocket, and its developer later added a five-option basic mode.
6. **Show armor as a color map, both raw and effective.** Sprocket had it, lost it in a rewrite, and brought it back.
7. **Never break saved designs.** Broken old tanks are a top-five complaint about Sprocket.
8. **Biggest technical question:** can one KSP part carry a different armor thickness on each face under BDArmory Plus? Test this before anything else, because it decides how many parts a tank needs.

**Suggested tank:** four parts (hull, turret with gun, two tracks), nine tabs, five eras.

---

# Part 1: How each builder works

## 1A. Sprocket (0.2.57.2)

Sprocket was largely rewritten for version 0.2, which became the normal version on 4 November 2025 ([official][STABLE]). **Most guides written before then describe a different builder.** Older facts below are dated.

### Hull
- Two ways to shape it: a **generated** hull driven by sliders and dragging, and **freeform**, where you move points, edges and faces ([official, 2022][F22]; both still in 0.2, [official][STABLE]).
- Freeform has duplicate, mirrored edits, a slope tool, and full-plate, linked, radial and box selection ([official][STABLE]). Points and edges can now slide along the surface ([official][N57]).
- Snapping starts at 1 mm ([official, Apr 2024][A20]).
- Symmetry is a mirror mode with a fixed link between paired parts ([official][STABLE]).
- Open tops are allowed; hulls no longer need to be sealed ([official][STABLE]).
- Maximum hull size: not found.

### Turret
- Shaped with the same tools as the hull. Several turrets are possible, each needing its own gunner in it ([player, 2022][TROUBLE]).
- **Ring:** a modelled part of structural steel. Its thickness can't be edited; you protect it with extra plates ([official, Nov 2025][RING]). Ring height went up to 1.0 m in the old version ([official, Jan 2023][OV23]). Diameter limits: not found.
- **How the ring limits the gun:** not by a rule. The breech, its recoil and swing area, crew and basket must all physically fit ([official][STABLE]).
- **Traverse:** an electric motor that grows with torque, a gearbox that grows as its ratio falls, or a hand crank that takes no space. Drives can be damaged in battle ([official][RING]). Gearing trades top turning speed for acceleration ([official, 2021][T21]).
- **Casemates:** put the gun in the hull. Turretless anti-tank guns work too, because the whole powertrain can be removed ([official][STABLE]).

### Gun
| Item | What was found |
|---|---|
| Caliber, propellant, barrel | A save-editing guide treats 250 mm caliber, 1,200 mm propellant length and ten barrel segments as the normal ceilings ([player, Jan 2025][EDIT]) |
| Penetration | Simulated from the shell and plate; no published formula found |
| Mantlet | Placed separately from the gun, and several guns can share one ([official][STABLE]) |
| Elevation and depression | You set the limits by hand; this creates a zone that must stay empty ([official][STABLE]) |
| Balance | Nose- or tail-heavy guns elevate slowly or not at all ([player, 2022][TROUBLE]) |
| Recoil | Absorption cut from 99.9% to 99.75%, so 2.5 times more recoil reaches the tank ([official, Jul 2026][COM]) |
| Reload | Sum of pickup, travel and ram times. Loading is one-handed, two-handed, two-piece or by crane, depending on shell length and weight ([official, Apr 2024][LOAD]) |
| Ammunition | Solid armor-piercing only. A shell designer is planned, after machine guns, infantry and multiplayer ([official][ROAD]) |
| Storage | Racks sized to the shell, spaced 1 cm apart ([official, Feb 2026][COST]). A rack held up to 100 rounds in the old version ([official, 2022][F22]) |

### Armor
- **Set per plate**, and thickness can vary across a plate ([official, 2022][F22]).
- Two materials: rolled armor, or structural steel at **half the cost and half the protection** ([official, Feb 2026][COST]). Steel density was set to 7,850 kg/m³ ([official, 2022][F22]).
- **Overlay:** heat maps of raw thickness and of thickness allowing for angle, with plate editing inside the map ([official, Jul 2026][OVERLAY]). Clicking the tank simulates a hit from your viewpoint ([official, Nov 2024][SIM]).
- Add-on plates can be modelled and spaced freely. Tracks and wheels also give a little protection ([official][STABLE]).
- Maximum thickness: a player guide for 2023-24 says 500 mm for hull and turret ([player][AUTO]). Not confirmed for 0.2.

### Crew
- Each person is a posable figure, so the space they need is their posed body; no figure is published. **They work at 100% however many jobs they have, but do one job per limb at a time**, and they can swap seats ([official][STABLE]).
- You give someone a role by assigning them a part to operate ([official, Apr 2024][A20]).
- **Commander:** with none, reload is 0.5 s slower. With one, crew change roles 50% faster and view cones double. A loader-commander loses the bonus while loading ([official, Jan 2026][CMD]).
- A crew abandons the tank when fewer than half its seats with roles are filled ([official][N57]).
- *Out of date:* guides that say a commander gives 50% to 200% efficiency describe the old system ([player][AUTO]).

### Engine, transmission, fuel, cooling
- **Engine layouts:** inline from WWI, radial from the interwar era, V from early war. V engines grew by about 12% at 2 L and 45% at 0.5 L per cylinder ([official, Nov 2026][ENG]).
- Bigger cylinders give more torque at lower speed. In 2021, six 1.0 L cylinders allowed 1,700 rpm, and 4.0 L cylinders 1,100 rpm ([player, 2021][TRANS21]).
- **The driveshaft must be routed from engine to tracks** ([official][STABLE]). Shafts can't join at more than 5 degrees ([official, Jul 2025][SHAFT]).
- **Forward gear limits** ([official, Feb 2026][COST]):

| Era | Before | Now |
|---|---|---|
| WWI | 3 | 6 |
| Interwar | 6 | 8 |
| Mid and late war | 24 | 12 |

  An auxiliary gear doubles the number of speeds. Early war: not listed.
- Steering is by clutch braking (one gearbox) or twin transmission (two), which each need only half the torque ([official][COST]).
- A "basic" mode cuts transmission design to five options ([official, Jul 2026][COM]).
- **Fuel tanks** are parts that must fit; outside barrel tanks can be damaged ([official][SHAFT]).
- **Cooling:** no radiators; players were still asking for them this month ([opinion][FRHUB]).

### Tracks and suspension
| Type | Trade-off | Source |
|---|---|---|
| Fixed wheels (WWI) | Heavy vibration | [official][MOVE] |
| Leaf spring | Cheap, low-tech, rough | [official][MOVE] |
| Volute spring | Cheaper than torsion bars | [official][COST] |
| Christie | Cheaper than torsion bars, takes side space, allows a lower hull | [official][CHR] |
| Torsion bar | Dearest; at least 30 mm thick, no longer than the gap between tracks; 100 mm long at most in WWI | [official][MOVE], [official][FIX35] |

- Wheels can be spaced, interleaved or grouped, for example [oo ooo o] ([official][STABLE]). Wheel count and width limits: not found.
- **Over-travel is punished:** if a suspension bottoms out, the ride gets rougher, slower and spoils aim ([official][MOVE]).
- Track grip was cut from a friction value of 1.2 to 0.8 ([official, Jun 2026][FIX32]). A ground pressure readout: not found.
- Center of mass is calculated from the real layout. It used to be fixed 0.1 m above the hull floor ([official][COM]).

### Details and looks
Hatches, stowage, lights, exhausts, automatic rivets, decals, camouflage and free paint colors. **Decorative parts never block anything** ([official][STABLE]).

### Rules
- Five eras: WWI, interwar, early, mid and late war ([official][STORE]). Eras and part limits can be modded ([official][STABLE]).
- **Cost** (0.2.50, [official][COST]). No price list was found, but the structure is published:

| Item | Priced by |
|---|---|
| Plates | Material, number of cuts, weld length |
| Crew | Flat recruitment, plus training for each job |
| Engine | Flat complexity, alloy, number of cylinders |
| Transmission | Flat complexity, alloy, each gear and selector |
| Gun | Material and heavy machining |

- The aim was to narrow the price gap between light and heavy tanks, so heavies appear once or twice more per battle ([official][COST]).
- Beyond that, the brake on silly designs is that everything must fit.

## 1B. Cursed Tank Simulator (late December 2026)

**This is a part picker, not a shape editor**, checked on 28 and 30 December. The game's page calls it mixing and matching modules, "not meant to be realistic" ([official][RBLX]).

| Your question | Answer |
|---|---|
| Hull | A fixed model with its own armor, engine, storage and driver. No stretching found. |
| Turret | A fixed model with turning and elevation speeds and limits, crew, storage and a reload multiplier ([player][LEO]) |
| Ring size | **Not found, and no ring or caliber limit was found.** One player build puts a 152 mm gun on a Contender A1 turret ([player][BUILDS]) |
| Several turrets, casemates | Only as ready-made fixed parts. Counts on 28 December: 370 hulls, 389 turrets, 295 guns, of which 135 parts are fixed combinations ([player][PARTS]) |
| Gun | Caliber, base reload, recoil, shell list and ammunition volume come with the part ([player][GUN]) |
| Armor | Fixed per part. Decorative explosive armor can be placed, but whether it protects is not stated ([player][CLOG]) |
| Crew | Fixed per part. Losing the loader doubles reload time; losing the driver stops the tank until replaced ([player][FAND]) |
| Engine and transmission | Fixed per hull |
| Cooling | Losing the radiator lets the engine catch fire ([player][FAND]) |
| Tracks | Fixed per hull. Width and ground pressure: not found |
| Looks | Paint, camouflage, and decorations with a stack limit of 2 to 4 for some items ([player][CLOG]) |

**Suspension tuning** is the one real slider set. Twenty-two shared presets run from 0.5 to 2.0 times stiffness, 0.5 to 2.0 times damping, and -4 to +4 ride height ([player][TUNES]). Official limits: not confirmed.

**The limiting rule is tier** ([player][TIER]):

    match tier = round up( (2 x hull + 3 x turret + 4 x gun) / 9 )
    the highest part may be at most 1 tier above the match tier

Example: hull 8, turret 8, gun 11 gives 9.33, so tier 10, and it is legal.

**Reload** ([player, reverse-engineered, Aug 2026][REL]), with caliber c in mm and turret multiplier m:

    real reload = base / D
    D = smallest of:  2m / (cube root of c - 2.27)
                      the larger of m and 1
                      1 + (square root of c - 5.91), limited to between 1 and 1 + larger of m and 1

Effect: a good turret speeds up small guns but not big ones. Ready racks are left out, because the page's text and formula disagree on them.

**Penetration** ([player, reverse-engineered][ARM]):
- Effective thickness = plate thickness / material multiplier. Rolled steel 1, high-hardness steel 0.8, cast 1.064, aluminum 2.
- **Overmatch:** if caliber / 3 is more than the effective thickness, solid shot always goes through (6 for sub-caliber shot, 7 for shaped charges).
- A shaped-charge jet loses 3% of its rated penetration per caliber of air gap. Solid shot barely notices gaps.

---

# Part 2: How it feels to use

| | Sprocket | CTS |
|---|---|---|
| **Steps to a driving tank** | Shape hull; place crew and give them jobs; fit gun, mantlet and swing limits; fit ring and drive; fit engine, gearbox, shaft; set tracks; add fuel and ammunition; check armor; test (My reading of the [0.2 notes][STABLE]) | Pick hull, turret, gun; check tier; choose ammunition; test drive ([player, weak fan site][DUM]) |
| **Beginner's time** | Replies in one thread: 20 minutes; 30 minutes with sliders and 1.5 hours in freeform; up to 3 hours; "1,000 hours" ([player][TIME]) | Not found. My reading: minutes, since it is three choices |
| **Layout** | One 3D view, click a part to edit it, side panel of settings. **It dropped tabs for point-and-click in 0.2** ([official][A20]) | Garage with slots, stat cards, inventory and shop ([player][CLOG]) |
| **Views** | Exterior, interior and armor overlays, with see-through filters ([official][SIM]) | X-ray view in battle ([player][FAND]) |
| **Handles and keys** | Move, rotate and resize handles; G moves; typed values may go beyond some sliders ([official][COST]) | None found |
| **Undo** | Rewritten for 0.2 ([official][STABLE]), yet one December 2026 review still says it doesn't work properly ([opinion][FRHUB]) | Not found |
| **Figures while editing** | Speed limit beside the final drive ([official][MOVE]), center-of-mass marker ([official][COM]), reload split into stages ([official][LOAD]) | Stat cards; part, reload and speed comparison only on fan sites ([player][CTSFD]) |
| **Testing** | Free driving in the sandbox; simulated hits in the editor | Garage test drive, and a trial of parts before buying ([player][CLOG]) |

### How they show why something isn't allowed

**Good**
- Obstruction messages name the part, and names were reworded for clarity ([official][SHAFT]).
- While you edit racks, turrets turn see-through and their baskets glow red so you can avoid them ([official, 2023][OV23]).
- Parts not attached to anything turn see-through, showing what will be lost on exit ([official][STABLE]).

**Bad: silent failures**
- A gun wouldn't fire; a reply suggested the rack was still set to another caliber ([player][NOFIRE]).
- Mirror mode stopped guns being placed, with no message ([player, Oct 2024][NOGUN]).
- Curved or thickened corners can leave spots with 0 mm of armor ([player][ZERO]).
- "Out of range" on the transmission still puzzled a player in January 2026 ([opinion][TRANS21]).

### Saving, sharing, copying
- **Sprocket:** designs are blueprint files, and starter tanks are included ([official][FIX35]). Hulls and turrets once saved everything attached to them ([official, 2022][F22]). Players now report saving parts separately, and want to drag one turret onto another hull more easily ([opinion][HORR]). Steam Workshop support is planned ([official][ROAD]).
- **CTS:** a fan site lists over 4,700 shared builds with ratings, plus the suspension presets ([player][BUILDS]). An in-game sharing tool was not found.

---

# Part 3: What players say

Evidence on Sprocket is good: 93% of 8,285 English reviews were positive in early December ([official][STORE]). **Evidence on CTS is thin.** Its rating is 78% ([player][RBX]), but the opinions below come mostly from comments under one critical video that I couldn't play. They are examples, not a survey, and their order is mine.

"Share" figures come from VaporLens, an automatic summary of Steam reviews last updated in December 2025. They show relative weight, not a percentage of players.

## Sprocket

| Most praised | Evidence |
|---|---|
| 1. Freedom and detail of building | Top theme ([opinion][VAP]); "all the freedom I ever could've wanted" ([opinion][REV]) |
| 2. An active, open developer | Share 58 ([opinion][VAP]) |
| 3. Satisfying once learned | Share 52 ([opinion][VAP]); "REALLY fun" after a steep start ([opinion][REV]) |
| 4. Sandbox and replay value | Share 35 ([opinion][VAP]) |
| 5. Battles to test in, and realistic movement and damage | Shares 14 and 11 ([opinion][VAP]) |

| Most criticized | Evidence |
|---|---|
| 1. Bugs and performance | Share 54 ([opinion][VAP]) |
| 2. Steep start, no tutorial | Share 46 ([opinion][VAP]); "no instructions" ([opinion, Dec 2026][REV]) |
| 3. Missing content | Share 45 ([opinion][VAP]); shell types, wheels, multiplayer |
| 4. English only | Share 39 ([opinion][VAP]). Translation is now being built ([official][N57]) |
| 5. Updates break old tanks | Share 38 ([opinion][VAP]); one player had about 75 to fix ([opinion][STABC]) |

Below the top five (share 9) but growing louder in 2026: **realism turning into chores**. "I shouldn't need a degree to figure out how transmissions work" ([opinion][MOVEC]); "a convoluted hellscape" ([opinion][FRHUB]).

## Cursed Tank Simulator

| Praised | Evidence |
|---|---|
| 1. Freedom to mix parts | "you can make anything out of those parts" ([opinion][VID]) |
| 2. Silly builds that work | A top-tier player says "stupid" combinations are often the most dangerous ([opinion][VID]) |
| 3. Armor and component damage | Named as the point of the game by a player with nearly 400 hours ([opinion][VID]) |
| 4. No pay-to-win | The developer's stated aim ([official][RBLX]); the same player agrees ([opinion][VID]) |
| 5. An alternative to War Thunder | One player says they switched for good ([opinion][VID]) |

| Criticized | Evidence |
|---|---|
| 1. Fictional parts unbalanced against real ones | [opinion][VID]; others disagree strongly |
| 2. Missile spam at high tiers | One player dropped to tier 8 over it ([opinion][VID]) |
| 3. Little reason to come back | The video's own theme, and a veteran agrees ([opinion][VID]) |
| 4. Early grind for materials | "a bit annoying" even to a defender ([opinion][VID]) |
| 5. Long waits for new content | [opinion][VID] |

## Changes after feedback

The posts rarely say "because players asked". Where I link a change to a complaint, that is my reading.

| Game | Change | Why |
|---|---|---|
| Sprocket | Internal space number **removed**, real fitting added | Couldn't be measured in open-topped vehicles; pushes designs toward realistic ones ([official][STABLE]) |
| Sprocket | Commander **removed in 0.2, back** in January 2026 | "Commanders are back!" ([official][CMD]) |
| Sprocket | Armor overlay **brought back**, then improved | [official][OVERLAY] |
| Sprocket | Basic transmission mode **added** July 2026 | "a little more accessible" ([official][COM]). My reading: it followed June's complaints |
| Sprocket | Many-gear setups **ended** | They were unrealistic, with about 10 gears where real tanks had about 4 ([official][COST]) |
| Sprocket | Multiplayer **moved forward** | "one of the most in-demand features" ([official][ROAD]) |
| Sprocket | Tutorials **moved back** | The developer thought demand was low ([official][ROAD]). Reviews suggest otherwise |
| CTS | Suspension tuning, garage test drive, part trials, stacked decorations **added** | Reasons not given ([player][CLOG]) |
| CTS | Stabilizers now cut out above a set speed; many parts moved a tier | Reasons not given ([player][CLOG]) |

## Common tricks

| Trick | Game | My reading |
|---|---|---|
| **Downtiering:** a gun one tier high paid for by a weak hull | CTS ([player][TIER]) | Averages get gamed. Use real costs |
| Huge gun on an unrelated turret | CTS ([opinion][VID]) | Without a ring rule, everyone does this |
| Thinning armor to 15 mm to bring more tanks (48 t cut to under 18 t) | Sprocket, 2023 ([player][TON]) | Weight limits alone favor paper tanks |
| Very steep wedge hulls that bounce everything | Sprocket, 2021 ([opinion][CRIT]) | Slope must cost space |
| Fuel tanks used as explosive armor | Sprocket ([player][ERA]); reported patched ([player][AUTO]) | Watch cheap filler parts |
| Tracks scaled to 0.001 so they vanish | Sprocket, older version ([player][AUTO]) | Enforce minimum sizes |
| Editing files for crew efficiency of 5.0 | Sprocket, 2025 ([player][EDIT]) | Re-check limits when a craft loads |

---

# Part 4: What we should borrow

**Everything here is my suggestion**, except linked facts. Copy ideas only: no models, textures, code or text from either game.

## What KSP and BDArmory Plus change

- BDArmory Plus 1.13.1.0 (15 August 2026) has a ground-vehicle AI, spaced armor that can cut fragments, a cap on armor thickness at the smaller of a plate's length and width, and an ammunition box that resizes with shell size ([official][BDA]).
- **Unproven:** I believe BDArmory stores one armor thickness per part, but I didn't confirm it. If so, per-face armor needs either extra code or separate plate parts.
- **Tracks:** Kerbal Foundries Continued has eight track models on the KSPWheel system. Its thread is labelled KSP 1.8, its art is CC BY-NC-SA and KSPWheel is GPL 3.0 or later ([official][KF]). Test on 1.12.5 before relying on it.
- Fox Defense Contracts already offers 39 ready tank turrets for BDArmory Plus, under CC BY-NC 4.0 ([official][FOX]). Compare speeds and sizes with it.

**Suggested part count: 4.** Hull (crew, engine and fuel inside), turret with its gun, left track, right track. A casemate needs 3. Extra turrets add 1 each.

## First version

| Idea | From | Why it works | In the window | Effort | Main risk |
|---|---|---|---|---|---|
| **Space bar:** the hull has a volume, and engine, crew, fuel and ammunition use it up | Sprocket, old version | Shape gains a purpose without packing | A bar per compartment, plus outlines in the side drawing | Medium | Feels abstract if the drawing doesn't show it |
| **Ring as master number** | Sprocket | Links gun, crew, hull width and traverse | A ring slider, with a circle in a top view | Easy | A simple rule will be wrong for some real tanks |
| **Messages that name cause and cure** | Sprocket | Players fix it themselves | "88 mm needs a 1,480 mm ring. Yours is 1,400." with a Fix button | Easy | Must cover every blocked option |
| **Armor by face, with raw and effective colors** | Sprocket | Teaches slope at a glance | Click a face in the drawing; two color buttons | Medium | The per-face question above |
| **Basic and advanced drive** | Sprocket | Most players want a speed, not ratios | Basic: "quick or fast" slider. Advanced: gears | Easy | Two modes to keep in step |
| **Ammunition follows the gun** | Sprocket's mistake | Removes a silent failure | Rack resizes when caliber changes | Easy | Round count changes; say so |
| **Turret quality helps small guns more** | CTS | Stops one best turret | A reload dial split into its causes | Easy | Needs tuning |
| **Three suspension sliders** | CTS | Small, fun and shareable | Stiffness, damping, ride height | Medium | KSP wheel physics may misbehave |
| **Cost by complexity** | Sprocket | Makes cheap and expensive designs both useful | Cost dial with the last change shown | Easy | Must match the mod's existing prices |
| **Presets that are good to start from** | Both | Players advise editing a ready tank first ([player][TIME]) | About eight historical tanks | Medium | Research time per tank |
| **Copy one tab to another tank** | Asked for by Sprocket players | Saves the most rework | Copy and Paste on each tab | Easy | Pasted parts may not fit; keep them and warn |
| **Design version number** | Sprocket's mistake | Old tanks keep working | Hidden; convert on load, keep the old values | Easy | Needs discipline at every update |

## Later

| Idea | From | Why it works | In the window | Effort | Main risk |
|---|---|---|---|---|---|
| Click to simulate a hit | Sprocket | Shows why armor works | Choose shell and range, click the drawing | Hard | Must agree with BDArmory's real result |
| Center-of-mass marker with lean warning | Sprocket | Makes heavy guns and armor matter | A dot on the side drawing | Easy | KSP moves mass as fuel burns |
| Commander bonus | Sprocket | A reason to spend space on a person | Checkbox in Crew | Easy | Needs a BDArmory effect |
| Skirts and spaced plates | Both | Mostly a counter to shaped charges | Add-on list in Armor | Medium | May add parts |
| Extra turrets | Sprocket | Interwar tanks need them | "Add turret" button | Medium | One part and one gunner each |
| Shared presets as text | CTS community | Easy to post on a forum | Copy code and Paste code | Easy | Validate on load |
| Suspension that punishes bottoming out | Sprocket | Makes stiffness a real choice | Warning zone on the slider | Hard | Physics tuning |

## Avoid

| Idea | From | Why it looks tempting | In our window | Effort | Main risk |
|---|---|---|---|---|---|
| Moving points and faces | Sprocket | Total freedom | Doesn't suit sliders | Hard | Steepest part of the learning curve |
| Posing crew, routing shafts | Sprocket | Realism | Needs a 3D editor | Hard | Chores and many parts |
| Tier averages | CTS | Simple | One number | Easy | Downtiering |
| No fit rule | CTS | Funny results | Nothing to show | Easy | Breaks a historical research mod |
| Gear-by-gear design as the only option | Sprocket | Depth | A page of ratios | Medium | A repeated complaint |
| Real plate parts for every detail | Sprocket | Looks | One part each | Easy | Slows KSP; paint details on instead |

## Proposed tabs and ranges

Sprocket gave up tabs for clicking on parts, so do both: clicking a component in the drawing opens its tab.

Always visible: side, front and top drawing; dials for weight, cost, speed, ground pressure, reload and best penetration; space bar; list of problems; undo; and Copy, Paste and Presets.

| Tab | Options | Sliders (step) |
|---|---|---|
| **1. Hull** | Engine rear or front; drive sprocket front or rear; open or closed top; casemate | Length 3.5-10 m (0.1); width between tracks 0.9-2.4 m (0.05); height 0.8-2.0 m (0.05); front slope 0-65° (5); side slope 0-40° (5) |
| **2. Armor** | Riveted, cast, welded, hardened; later skirts and spaced plates | Eleven faces, 5-250 mm (5): hull upper front, lower front, side, rear, roof, floor; turret front, mantlet, side, rear, roof |
| **3. Turret** | None, open, closed; hand, electric or hydraulic traverse; stabilizer none, one or two axes; cupola | Ring 800-2,200 mm (50); height 0.4-1.0 m (0.05); traverse 2-40°/s |
| **4. Gun** | Caliber list: 20, 37, 45, 47, 57, 75, 85, 88, 90, 100, 105, 122, 152 mm; muzzle brake; coaxial gun | Barrel L/15-L/70 (1); elevation +10 to +40° (1); depression 0 to -12° (1) |
| **5. Ammunition** | Shell types by era; hull, turret or floor racks | Rounds 10-120 (1); share of each type |
| **6. Crew** | Roles on or off: commander, gunner, loader, driver, radio operator; allow double jobs | Crew 2-6, or 8 for WWI |
| **7. Engine and drive** | Mod's own engine designs or a simple list; petrol or diesel; clutch, geared or regenerative steering; Basic or Advanced | Power 30-1,000 hp (10); quick-or-fast 0-100; fuel 50-1,500 L (10); Advanced: gears 2-12 |
| **8. Tracks** | Fixed, leaf, coil or volute, Christie, torsion bar; spaced or interleaved wheels; return rollers | Track width 200-800 mm (10); wheels per side 3-9; ground contact 40-80% of hull length; stiffness and damping 0.5-2.0; ride height ±20 cm |
| **9. Looks** | Paint, camouflage, markings, hatches, stowage; none of it blocks anything | Wear 0-100% |

**Starting rules to test**

- **Ground pressure** = weight / (2 x track width x contact length). Published values: T-34-85 10.5, Panther 12.5 and Tiger I 15.6 lb/in² ([player][GP]). Show green below 13 and red above 16.
- **Ring:** minimum ring in mm = 600 + 10 x caliber in mm. This is my rough fit. It allows these six real tanks:

| Tank | Gun | Real ring | My minimum | Source |
|---|---|---|---|---|
| Churchill VII | 75 mm | 1,372 mm (54 in) | 1,350 | [player][HMVF] |
| Cromwell | 75 mm | 1,524 mm (60 in) | 1,350 | [player][HMVF] |
| A30 Challenger | 76.2 mm | 1,651 mm (65 in) | 1,362 | [player][HMVF] |
| Sherman | 76.2 mm | 1,753 mm (69 in) | 1,362 | [player][HMVF] |
| T-34-85 | 85 mm | 1,600 mm | 1,450 | [archive][TA] |
| T-54 (early) | 100 mm | 1,800 mm | 1,600 | [archive][TA] |

  Going under should slow loading before it blocks the choice. The real problem was getting long rounds into the breech at some gun angles ([player][HMVF]), so shell length should count later.
- **Slope costs space:** remove the wedge cut off by the slope from the space bar.

## Option steps by era, 1916 to 1955

Dates with a link are sourced. **The caps and the choice of era are my proposal.** Tank examples without a link come from the earlier equipment file, *military-equipment-1917-1945.txt*, which lists its own sources.

| | 1916-1918 | 1919-1935 | 1936-1941 | 1942-1945 | 1946-1955 |
|---|---|---|---|---|---|
| **Armor cap** | 30 mm (A7V: 30) | 40 mm (T-35: 30) | 100 mm (KV-1: about 90) | 200 mm (Churchill VII: 152) | 250 mm (T-54 turret front: 180, [archive][TA]) |
| **Armor type** | Riveted | + cast | + welded, hardened | + spaced plates 1942, side skirts 1943 | Skirts as standard |
| **Gun cap** | 57 mm (Mark IV) | 76 mm (T-28, T-35) | 76 mm (T-34, KV-1) | 122 mm (IS-2) | 122 mm; 152 mm in casemates |
| **Longest barrel** | L/40 | L/46 | L/55 | L/70 (Panther) | L/70 |
| **Shells** | Solid shot, high explosive | + explosive-filled shot | + capped shot, tungsten-core shot, first shaped charge | + discarding sabot, mid-1944 ([encyclopedia][APDS]) | + squash-head (year not confirmed) |
| **Traverse** | Hand | Hand | + electric or hydraulic | Faster powered | Powered with override |
| **Stabilizer** | None | None | One axis, November 1941 ([encyclopedia][STAB]) | One axis, common | Two axes, 1948 ([encyclopedia][STAB]) |
| **Ring cap** | 1,200 mm | 1,500 mm | 1,700 mm | 2,000 mm | 2,200 mm |
| **Engine type** | Inline petrol | + V petrol, radial | + diesel | Higher power | Higher power |
| **Power cap** | 200 hp (A7V: 200) | 500 hp (T-28) | 600 hp (KV-1) | 700 hp (Panther) | 850 hp |
| **Gears** | 2-4 | 4-6 | 5-8 | 5-10 | 5-12 |
| **Steering** | Brake or second gearbox | Clutch and brake | + geared | + regenerative | Regenerative |
| **Suspension** | Fixed, simple spring | + leaf, coil, Christie (sold to the USSR in 1930, [encyclopedia][CHRW]) | + torsion bar (first used 1934, [encyclopedia][TB]) | + interleaved wheels | Torsion bar common |
| **Crew** | 2-8 | 2-6 | 3-5 | 4-5 | 4 |

**Learn from Sprocket:** it bars V engines until early war, and players objected, naming the Mark VIII tank's V-12 ([opinion][ENGC]). So V engines open from 1919 here. The rows for barrels, traverse, gears, steering, ring caps and crew, and the shells without links, are my estimates and need a historical check before they become locks.

## Ten questions for you to decide

1. **Per-face armor:** if BDArmory Plus can't do it on one part, do you want custom code, separate plate parts, or one thickness per part with slope?
2. **Tracks:** build your own, or depend on KSPWheel and Kerbal Foundries?
3. **How strict is the ring rule:** block the design, or allow it with a heavy reload penalty?
4. **Engine:** should tanks reuse the aircraft engine designer, or get their own simple list?
5. **Hull shape:** is one slider-driven box enough for the first version, or do you also want WWI all-round-track hulls?
6. **Crew:** real kerbals in seats, or a number only?
7. **Size:** true size, as with your engines, or scaled for kerbals? Ring and space numbers depend on it.
8. **Damage:** is BDArmory's hit-point model enough, or should ammunition, engine and crew be separate targets?
9. **Research locks:** five eras as above, or a separate lock for each option?
10. **First presets:** which eight tanks? My starting list: Renault FT, Mark IV, T-26, Panzer III, T-34, Sherman, Panther, T-54.

---

# Sources: checks and gaps

**The links you gave**

| Link | Current? |
|---|---|
| Sprocket Steam page | Yes |
| Japanese Sprocket wiki | **Not used.** The site refused my browser, so I left it alone |
| Steam guide 2595558933 | Opens, but from September 2021. Covers the old engine and gearbox rules |
| gameplay.tips guide 12528 | Undated and old; not used |
| CTS Database information page | Opens. No version or date shown; the fan site CTSFD is fuller |
| EverybodyWiki "Cursed Tanmk Simulator" | Opens with that spelling. Edited May 2026; an outline only |

**Finding the 2026 Sprocket posts:** several links open the Steam news hub, which lists posts by date: 9 and 17 June (small fixes), 18 June (movement), 7 July (center of mass, basic transmission), 28 July (armor overlay), 18 November (engines), 18 December (0.2.57.2).

**Not reached**
- Reddit (blocked in the earlier research, not retried) and the CTS Fandom wiki (refused this time). Facts marked [FAND] come from my 28 December reading of it.
- Videos: Sprocket's community tutorial and the critical CTS one didn't load or play, so screen layouts come from written notes.
- Sprocket's Discord, where many limits are discussed.

**Not found:** Sprocket's penetration formula, price list, maximum hull and ring sizes, and ground pressure readout; any CTS fit rule; how long a CTS beginner needs.

[N57]: https://store.steampowered.com/news/app/1674170
[STABLE]: https://store.steampowered.com/news/app/1674170/view/614304492275368060
[ROAD]: https://store.steampowered.com/news/app/1674170/view/613178682495729709
[CMD]: https://store.steampowered.com/news/app/1674170/view/519737148347253147
[COST]: https://steamdb.info/patchnotes/22058447/
[RING]: https://steamdb.info/patchnotes/20665951/
[SHAFT]: https://steamdb.info/patchnotes/19300809
[LOAD]: https://steamdb.info/patchnotes/14039868
[A20]: https://steamdb.info/patchnotes/14013083
[F22]: https://steamdb.info/patchnotes/8231619
[OV23]: https://steamdb.info/patchnotes/10269227/
[T21]: https://steamdb.info/patchnotes/7457182/
[SIM]: https://steamcommunity.com/games/1674170/announcements/detail/4469353517203587140
[ENG]: https://store.steampowered.com/news/app/1674170
[CHR]: https://store.steampowered.com/news/app/1674170/view/683013558653420378
[COM]: https://store.steampowered.com/news/app/1674170
[OVERLAY]: https://store.steampowered.com/news/app/1674170
[MOVE]: https://store.steampowered.com/news/app/1674170
[FIX35]: https://store.steampowered.com/news/app/1674170
[FIX32]: https://store.steampowered.com/news/app/1674170
[STORE]: https://store.steampowered.com/app/1674170/Sprocket/
[VAP]: https://vaporlens.app/app/1674170/sprocket.md
[REV]: https://steamcommunity.com/app/1674170/reviews/
[FRHUB]: https://steamcommunity.com/app/1674170?l=french
[MOVEC]: https://steamcommunity.com/app/1674170/eventcomments/573793023877569831
[STABC]: https://steamcommunity.com/app/1674170/eventcomments/614304932235006966
[ENGC]: https://steamcommunity.com/app/1674170/eventcomments/567051580345456949
[TIME]: https://steamcommunity.com/app/1674170/discussions/0/600779252329136449/
[HORR]: https://steamcommunity.com/app/1674170/discussions/0/802343275389473359/
[ZERO]: https://steamcommunity.com/app/1674170/discussions/0/681860127366808589/
[NOFIRE]: https://steamcommunity.com/app/1674170/discussions/0/591759545731139232
[NOGUN]: https://steamcommunity.com/app/1674170/discussions/0/4694531693358407171
[TON]: https://steamcommunity.com/app/1674170/discussions/0/3764482382515817486/
[CRIT]: https://steamcommunity.com/app/1674170/discussions/0/3040481180147941186
[TROUBLE]: https://steamcommunity.com/sharedfiles/filedetails/?id=2594374504
[AUTO]: https://steamcommunity.com/sharedfiles/filedetails/?id=2594040886
[EDIT]: https://steamcommunity.com/sharedfiles/filedetails/?id=3398203392
[ERA]: https://steamcommunity.com/sharedfiles/filedetails/?id=3601936289
[TRANS21]: https://steamcommunity.com/sharedfiles/filedetails/?id=2595558933
[RBLX]: https://www.roblox.com/games/6608498361/Cursed-Tank-Simulator
[RBX]: https://rblxdb.com/games/update-cursed-tank-simulator-hold-the-line-2491559356
[CTSFD]: https://ctsfd.com/database/parts
[CLOG]: https://ctsfd.com/changelogs
[TUNES]: https://ctsfd.com/community/tunes
[BUILDS]: https://ctsfd.com/community/builds
[PARTS]: https://ctsfd.com/database/parts
[LEO]: https://ctsfd.pages.dev/database/parts/leopard-2k-turret
[GUN]: https://ctsfd.pages.dev/database/parts/125mm-2a82-1m-gun
[TIER]: https://ctsfd.com/tools/matchmaking-calculator
[REL]: https://ctsfd.com/learn/wiki/reload
[ARM]: https://ctsfd.com/learn/wiki/armor
[FAND]: https://cursed-tank-simulator.fandom.com/wiki/Guide_to_playing_the_Game
[DUM]: https://www.cursedtanksimulator.wiki/guide/Cursed-Tank-Simulator-for-dummies
[VID]: https://www.youtube.com/watch?v=pJTY45C5RHU
[BDA]: https://forum.kerbalspaceprogram.com/topic/209092-19x-112x-bdarmory-plus-bda-v11310-2026-08-15/
[KF]: https://forum.kerbalspaceprogram.com/topic/155056-18x-kerbal-foundries-continued-tracks-wheels-and-gear/
[FOX]: https://forum.kerbalspaceprogram.com/topic/163346-19x-112x-fox-defense-contracts-tank-turrets-bdarmory-plus-update-21-add-more-duct-tape
[GP]: https://mathscinotes.com/2016/06/tank-track-ground-pressure-examples
[HMVF]: https://hmvf.co.uk/topic/12147-up-gunning-why-was-it-so-difficult/
[TA]: https://www.tankarchives.com/2015/01/soviet-medium-tank-family.html
[APDS]: https://en.wikipedia.org/wiki/HVAP
[STAB]: https://en.wikipedia.org/wiki/Gun_stabilizer
[CHRW]: https://en.wikipedia.org/wiki/Christie_suspension
[TB]: https://en.wikipedia.org/wiki/Torsion_bar_suspension
