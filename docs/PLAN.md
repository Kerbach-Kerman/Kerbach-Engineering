# Kerbach Engineering: plan to completion

State: 1 January 2027

> The mod's owner set the finish line on 1 January 2027; it comes first below and wins where the older stages differ. The earlier decisions of 31 December 2026 are listed under "Decisions by the owner". Whatever is called a proposal here can still change. Each step gets a short scope, agreed with the owner, before it is built.

## Finish line for the KSP version

The owner set the finish line on 1 January 2027: full engine designers, working tanks, seaplanes, and ships with working guns, armor, radar and flak, from submarines to battleships. Carriers get a working hangar, flight deck and aircraft elevators. Bases can be built and store craft in a similar way.

A good part of it exists. Engines, guns and tanks are the furthest along. Ships float, steam, burn and sink, but none of their guns fires yet. Bases have only passed a trial.

### Checklist

"Proved" means that it passed a test in KSP.

| Item | Works already | Missing | Who |
| --- | --- | --- | --- |
| Engine designers | Radial and V engines, proved | Jets (rules and mock-up only), rotary and inline engines, a simple rocket engine designer | Owner's project; rockets: teammate |
| Tanks | Five presets drove and fired, proved. After the later suspension repair only the Panther was driven again | New run for the other four | Owner's project |
| Seaplanes | Floats and boat hulls; one floatplane took off and landed, proved | A complete flying boat, spray, a person's verdict | Owner's project |
| Carriers | Essex sails, burns and sinks; a Spitfire parks on deck, goes below and comes back, heavy guns fire and hit, proved | Light guns, crew seats, fuel use | Teammate |
| Hangar, deck and elevators | One aircraft at a time from the ship's menu, proved | A window for all stored aircraft, places on deck, elevators that move, hook and wires, catapult, landings flown by the computer | Teammate; folding wings too; hook: owner's project |
| Destroyers | Sail, burn and sink, main guns fire and hit, proved | Torpedo tubes, depth charges | Teammate |
| Submarines | Dive, hold periscope depth and greater depth, and come up, proved | Working torpedo tubes | Teammate |
| Cruisers and battleships | Nothing of their own; hull, flooding and window can be reused | Everything else, the largest guns included | Teammate |
| Ship guns | Gun and turret designer up to 120 mm, proved on aircraft | Mounts of 100 to 150 mm fire from destroyers and carriers, proved to 8 km. Larger calibers and light guns are still shapes | Teammate, with the gun designer |
| Ship armor | Armor by side on tanks, proved. On ships it counts in weight and steadiness, and the ship tells piercing bombs from explosive ones | Belt, deck and turrets that stop shells in KSP | Teammate |
| Flak | BDArmory has fuzes that burst near an aircraft (read in its code) | Our shells burst only on impact; grouped batteries for ships and bases | Owner's project |
| Radar | Seven ground sets; the Würzburg and the SCR-584 lock an aircraft 9.5 km away, proved | Ship radars, and radar that directs flak | Owner's project; on ships: teammate |
| Bases | Trial: buildings, runway, launch sites on land and water, damage, proved | The building window, saving, real buildings, craft storage | Owner's project |

Artillery, wheeled vehicles and more guided weapons are not on the owner's list. They come after the finish line.

### Build each of these once

- **Craft storage.** The carrier already writes an aircraft into the ship's own saved data and brings it back whole. That code becomes a shared store with one window, used by carrier hangars and base hangars. Only the doors differ: an elevator on a ship, a gate on a base.
- **Guns.** Ships, bases and tanks use the gun designer's weapons. Ships don't get guns of their own kind.
- **Flak.** One shell that bursts in the air and one grouped battery, for ships and bases.
- **Radar.** One module that finds targets for guns, on a mast or on the ground.
- **Armor.** The tank's rules for plates and shells, with a ship's plates.
- **Launch sites.** The base system's start on water also puts ships to sea. Today that takes Vessel Mover or a cheat.

### Build order

Sizes as in the stages below: S is one job, M two to four, L five or more. All are rough guesses.

1. **Close what is running (S).** Repeat runs for submarines and destroyers, a run for the four tanks. Then the ships go into the mod, each with the owner's yes.
2. **Guns that fire on ships, and flak (L).** Destroyer first, then the carrier's batteries.
3. **Bases: place, save and launch (M).** One airfield and one quay.
4. **Shared craft storage (M).** Carrier and airfield together, with one window.
5. **Carrier flight operations (L).** Moving elevators, hook, wires, folding wings (the teammate makes them), and aircraft that the computer lands on deck. First a trial with BDArmory's pilot on a moving ship; if it can't do it, we write a landing autopilot of our own.
6. **Ship armor, then cruisers and battleships (L).**
7. **Radar that directs guns (M).**
8. **Jet designer, then rotary and inline engines, then a simple rocket engine designer (L).** The teammate makes the rocket designer. Turboprops and H engines stay ready-made parts. Depends on nothing else, so it can fill any gap.
9. **Mixed battle (M).**

### First playable cut

Steps 1 to 4 and a small mixed battle already make a game: **an airfield against a carrier group**. The owner chose this cut on 1 January 2027.

- **Airfield:** runway, hangar with stored aircraft, flak, one quay.
- **Ships:** Essex, Fletcher and Type VIIC, with guns, flak and torpedoes that work. Aircraft go below and come back as they do now, without moving elevators. The computer takes off from the deck; landing is by hand until step 5.
- **Land and air:** the five tanks, one floatplane, and aircraft from today's designers.
- **Waiting for the full version:** cruisers and battleships, ship armor, moving elevators and arrestor wires, radar that directs guns, and the jet designer.

Plan this battle for **about 10 craft**. In a later speed test, 20 aircraft ran at only 48 % after about a minute of fighting, below the 70 % this plan asks for. Ten ran at full speed in the first 15 seconds; longer fights and ships are not measured.

### Skills to keep

Each finished piece leaves written instructions that work without KSP as well. In this order: building a designer window, running automatic tests in a game, ships that float and sink, craft storage, and a base builder. The first two exist, but are written for this mod; the ship skill is in `.claude/skills/kerbach-build-ship`.

## The whole plan in short

Kerbach Engineering is finished when a player can design, build and fight aircraft, land vehicles, gun positions, ships and submarines, with early guided weapons, from bases they have laid out themselves. The last proof is one battle with all of them at a playable speed.

```mermaid
flowchart TD
  A["<b>1. Foundations</b><br/>Fix what is broken, agree the shared rules,<br/>run six small trials in KSP"]
  B["<b>2. Land</b><br/>Finish the tanks<br/>Emplacements<br/>Artillery<br/>Wheeled vehicles"]
  C["<b>3. Sea</b><br/>Carriers<br/>Destroyers, cruisers<br/>Battleships<br/>Submarines<br/>Small craft"]
  D["<b>4. Air and guided</b><br/>Carrier equipment<br/>Jet engine designer<br/>Pusher engines<br/>Guided weapons"]
  E["<b>5. Bases</b><br/>Airfield<br/>Fort<br/>Naval base"]
  F["<b>6. Mixed battle and hand-over</b><br/>One battle with every family at playable speed"]
  A --> B & C & D & E --> F
```

Three ideas keep this affordable:

- **Reuse before building.** Tanks already have armor by side, crew, ammunition and a designer window. Gun positions, vehicles and ships take those over instead of starting again.
- **Trial before design.** Six questions could sink a whole family. Each gets a crude test in KSP first.
- **Playable before complete.** Every family reaches a first playable version with about five presets before any family is polished.

Three steps wait for another lane: the fort needs emplacements, the naval base needs the first ships, and landing on a carrier needs the hook from the air lane.

## The two mods

**Kerbach Engineering (KE)** is the parts mod this plan is about. It adds real military machines from the First World War to the early 1950s to KSP 1.12.5, and uses BDArmory Plus for shooting and for the computer pilots.

**Kerbals of Iron (KoI)** is a second mod that makes a strategy game out of KSP. The player leads a fictional country, researches equipment step by step from the First World War to the 1950s, designs units from KE's parts and sends them into battles in KSP. The computer drives and flies the units. KoI is in early development and paused until KE is feature complete, which means that the finish line above is reached. It starts with land and air, and ships are to follow.

### What KoI needs from everything built in KE

- **A name that never changes**, because research and saved units refer to it.
- **Fixed tags** for era, country and role, and a cost in proportion to other parts.
- **Lockable options.** Each choice in a designer window can be greyed out until it is researched. Sandbox games have everything open.
- **Readable designs.** Caliber, horsepower and options are saved as plain fields, so KoI can check a finished craft.
- **A computer driver.** The player commands, so a unit that only works when flown by hand is no use to KoI.
- **Few parts**, because many craft fight at once.

## Where the mod stands

Aircraft are nearly complete, tanks have a first version, ships sail in tests without working guns, and bases have passed a trial. Artillery and wheeled vehicles have not been started.

| Family | Works today | Still missing |
| --- | --- | --- |
| Aircraft | 54 cockpits, piston engine designer, gun and turret designer, wings, fuselages, bays, landing gear | Jet designer, more pusher engines, carrier equipment |
| Tanks | Designer with hull, turret, tracks and armor by side | After a driving repair, the Panther drives again and four presets wait for a new run; several turrets, hull guns, swimming tanks, more presets |
| Tank and anti-tank guns | 14 guns on a turning mount | Field carriages, crew protection, anti-aircraft mounts |
| Artillery | Nothing | Howitzers, and a way to fire over hills |
| Wheeled vehicles | Nothing | Trucks, armored cars, half-tracks |
| Ships and submarines | Water physics, floats and boat hulls; designers for carriers, destroyers and submarines, tested in KSP but not yet part of the mod | Working guns and torpedo tubes, holding a depth, cruisers, battleships, armor |
| Guided weapons | Fritz X, Azon, Wasserfall, Lark, seven ground radars | The rest of the list in stage 4 |
| Bases | A trial: buildings, runway, launch sites | The building window, saving, craft storage |

## Balancing game, realism and performance

When the three pull apart, this order decides: it must run, then it must be fun to design and fight, then it must be real. Size, weight, power and speed stay real in every case.

### Realism: real where the player can see it

- **Real:** dimensions, weight, engine power, top speed, armor thickness, muzzle velocity, rate of fire.
- **Simplified:** what happens inside. A ship's boilers and turbines are one choice with a weight, a power and a fuel use. There are no pipes, and no shell hoists to connect.
- **Bent on purpose:** only where balance needs it, and written down. Guns already weigh more than in reality, to stand for the stronger airframe.

### Game: one window for each machine

- The player places one part, and its window adds the rest, as with tanks.
- Every fault in a design comes with a button that fixes it.
- Real machines are the presets, so nobody has to start from nothing.

### Performance: a budget for the whole battle

KSP slows down with the number of parts, and BDArmory with the number of craft and firing guns. These figures were measured on the owner's fast PC, with aircraft only:

| Craft fighting | Parts | Game speed | Pictures a second |
| --: | --: | --: | --: |
| 10 | 399 | 100 % | 77 |
| 20 | 759 | 73 % | 18 |
| 30 | 1,133 | 43 % | 11 |

The proposed limit is **about 750 parts and 20 craft in one battle**. KoI should count parts for the whole battle, not for each craft.

| Machine | Parts, at most | Basis |
| --- | --: | --- |
| Gun position | 3 | Proposal |
| Tank | 4 | Built that way |
| Truck or armored car | 4 | Proposal |
| Submarine | 12 | Proposal |
| Torpedo boat | 12 | Proposal |
| Single-engine aircraft | 20 | Sample Spitfire |
| Destroyer | 30 | Proposal |
| Bomber | 45 | Sample Lancaster has 43 |
| Battleship, or carrier without its aircraft | 60 | Proposal |
| Base buildings | 0 | They are scenery, not parts |

Three more rules follow:

- **Group the light guns.** Each firing gun checks every craft in the battle. A large ship's 40 light anti-aircraft guns therefore become about six batteries, each one weapon with several barrels.
- **Keep a carrier's air group small in battle.** A carrier with eight fighters is about 220 parts and 9 craft. Two such groups come to 440 parts and 18 craft, which nearly fills the craft limit. Aircraft in the hangar should therefore be a number, and become craft only when they come on deck.
- **Share textures.** The mod is already about 1 GB. A new family uses one common set of pictures, and stays under about 20 MB.

## Stages 1 to 4

Sizes are rough guesses: S is one job, M two to four jobs, L five or more. A job is one Claude thread with one result.

### When a family counts as playable

1. It is designed in a window, with about five real presets.
2. It stays within its part budget.
3. BDArmory's computer pilot can drive it to a target and fight with it.
4. Hits do sensible damage, and it can be destroyed.
5. Tags, cost and research locks are in place.
6. An automatic test in KSP passes, and the owner has tried it and likes how it looks.

### Stage 1: Foundations

First come the open checks: a new drive with the other four tank presets, and a person's look at the tanks, hit marks and floats. Then two shared jobs, both S:

- **Water code in a plugin of its own**, so that floats and ships can both use it.
- **Agreed role words** for KoI: `ke_ship`, `ke_tank`, `ke_vehicle` and `ke_base`. Tanks already carry theirs; the scripts still have to learn the other three.

Then six trials with crude shapes, each S, except the buildings, which are M:

| Trial | Passes when | If it fails |
| --- | --- | --- |
| Big hull | A one-part hull of about 330 m, the size of an early supercarrier, floats steadily, floods, lists and sinks believably, and doesn't slow the game | The designer generates the hull as several sections that can each be resized |
| Ship propulsion | Real power gives a real ship's speed within 10 % | Speed is set from a table of real ships |
| Diving | A hull dives, holds its depth, and BDArmory's pilot steers it | Submarines fight at the surface and at one fixed depth |
| Firing over hills | A howitzer hits within 100 m at 10 km, out of sight of the target | Guns fire only at what they see |
| Buildings | Our own code places a building that is still there after loading a save and that a shell destroys; a plane lands beside it; a craft launches from a site we added, once on land and once on water | Bases are made of a few immobile craft, and our code moves ships to the water |
| Wheels | A truck steers and brakes at 60 km/h without tipping over | Tracks carry the wheeled looks |

**Buildings trial, 2026-12-31: passed.** In four runs our own code placed bunkers, a runway and two launch sites. They stood in the same place, within 5 cm, after a new start of KSP. A Spitfire took off from our runway and a float plane started on the sea. A tank gun destroyed a bunker in 6 hits and one twice as strong in 11. It was still down after a new start of KSP and whole in a new game. Both sites are in the hangar's own launch list. Fifty bunkers in view cost 2.4 % more physics time. Still open: a landing by hand. The third run crashed KSP; after two corrections the fourth did not, and which of them helped is not known. [Details](../toolkit/plugin/basetrial/README.md)

Four findings from BDArmory's current code shape these trials:

- Its surface pilot has five modes: Stationary, Land, Water, Amphibious and Submarine. Gun positions and submarines therefore have a pilot already, though neither has been tried with our parts.
- It aims every gun along the flat path. A note in the code says artillery isn't implemented. High-angle fire needs an aiming module of our own.
- It picks torpedoes and depth charges against targets under water.
- Its pilot doesn't try to shoot down torpedoes.

### Stage 2: Land

| Step | What it adds | Reuses | Size |
| --- | --- | --- | :-: |
| Finish the tanks | Hull guns, several turrets, swimming tanks, the other presets, research locks | Tank designer | L |
| Emplacements | Bunker, open pit and armored turret on a fixed base; anti-aircraft and coastal guns | Tank turret and armor, gun designer, pilot's Stationary mode | M |
| Artillery | Field guns, howitzers and mortars, towed or self-propelled; rocket launchers | Gun designer, tank hull, the aiming module from the trial | M |
| Wheeled vehicles | Trucks, armored cars, half-tracks, towing | Tank hull and drive, with wheels | M |

### Stage 3: Sea

| Step | What it adds | Reuses | Size |
| --- | --- | --- | :-: |
| Carrier as a ship | The ship designer: hull, sinking, propulsion, flight deck, island, anti-aircraft batteries; aircraft stand on deck and take off | Water physics, tank designer, turret designer | L |
| Carrier flight operations | Arrestor wires, catapult, lifts, hangar; landing, by hand first | Carrier equipment from stage 4 | L |
| Destroyers and cruisers | Naval turrets, torpedo tubes, depth charges, smoke; cargo ships as presets | The carrier's hull and propulsion | M |
| Battleships | Armor belts, the largest guns, up to super battleships | Armor by side from tanks | M |
| Submarines | Ballast, batteries, periscope, deck gun, a depth at which the hull fails | Ship hull, torpedo tubes | M |
| Small craft | Torpedo boats, patrol boats, landing craft | Boat hulls, piston engines, aircraft guns | M |

Carriers first is decided. The order after them is a proposal. Starting with the largest ship tests the hull at its hardest size, and every later ship can reuse it. The price is that the first naval result takes longest, so the carrier is split in two. It is a working ship before aircraft land on it.

Kerbin is small, and that helps. With its radius of 600 km, two ships with lookouts 30 m up see each other at about 12 km. Sea battles therefore fit an area the computer can handle, and longer shots need an aircraft or radar to find the target.

### Stage 4: Air and guided weapons

| Step | What it adds | Reuses | Size |
| --- | --- | --- | :-: |
| Carrier equipment | Arrestor hook, folding wings; comes first, because the carrier waits for it | Procedural wings, landing gear | M |
| Jet engine designer | Early jets by compressor, turbine and thrust | Piston designer; the scope is written | M |
| Pusher engines | More engines with the propeller behind | Finished engines | M |
| Guided weapons | See below | Fritz X, Azon, Wasserfall and Lark | M |

The proposed limit for guided weapons is **late war to about 1950, steered by hand, radio, radar or sound**. The candidates are:

- **Against ships:** Hs 293 and the radar-guided Bat.
- **Against aircraft:** X-4, steered by wire.
- **Against bases and cities:** V-1 and V-2.
- **Under water:** homing torpedoes such as the G7es and the Mark 24.

Heat-seeking missiles, the SA-75 and the Bloodhound stay out. How BDArmory would steer each candidate still has to be checked.

## Stage 5: Bases

A base is a saved layout of two kinds of things. **What shoots or sees is a craft**, such as a bunker, an anti-aircraft gun or a radar. **What only stands there is scenery**, such as a runway, a hangar or a wall. Scenery has no joints and no part physics, so a large base should cost far less than the same base built from parts. The buildings trial will measure that.

| Base | Scenery | Craft in it | Waits for |
| --- | --- | --- | --- |
| Airfield | Runway, taxiway, hangars, tower, fuel tanks | Anti-aircraft guns, radar | Base system |
| Fort | Walls, trenches, tank obstacles, command post | Bunkers, armored turrets, artillery | Base system, emplacements |
| Naval base | Quay, dry dock, submarine pen, cranes | Coastal guns, ships at the quay | Base system, first ships |

### How the scenery gets into KSP

KE gets **a base system of its own**, written from scratch. Players need no extra mod for it. The mod Kerbal Konstructs, which adds buildings and launch sites, is the inspiration.

- **It stays ours.** No code, model, texture or text is copied from Kerbal Konstructs, and ours is not written with its source code open. What it can do is learned from using it and from its public descriptions.
- **It builds on KSP itself.** KSP's own programming interface can [add launch sites](https://kspmoddinglibs.github.io/KSPDocsSite/class_p_system_setup.html) and [tie them to buildings on the planet](https://kspmoddinglibs.github.io/KSPDocsSite/class_launch_site.html). Both worked in the trial.
- **It solves how ships get to sea.** KSP launches only from the runway and the pad, so the system also needs launch sites on water.

| Step | What it adds | Size |
| --- | --- | :-: |
| Place and save | A window to place, turn and remove buildings; each base saved as one file | M |
| Launch sites | Aircraft start from our runways, vehicles from our gates, ships from our quays | M |
| Damage | Buildings with a strength of their own that can be shot and bombed | M |

The first version is for flat ground. Shaping the ground under a base comes later, if it is needed at all.

### What KoI would read from a base

Each base is one file with a fixed name, so KoI can build it, damage it and hand it to a new owner:

- type, country, era, cost and research step
- the size of flat ground or shoreline it needs
- each building's place and strength
- each gun position's place and craft
- where aircraft start and land, and where ships appear

KoI needs work of its own before it can use bases. That is planned there, not here.

## Stage 6: Mixed battle and hand-over

- One test battle with aircraft, tanks, guns, ships and a base, inside the 750-part limit and at 70 % speed or better.
- Every option and role word checked against KoI's research tree.
- A much smaller download, a license file in the mod folder and a version file.
- A release on CKAN and the KSP forum, when the owner wants one.

## Who works on what

The teammate takes the sea lane and the rocket engine designer. The owner's project takes the rest, one or two at a time.

| Lane | Starts with | Touches shared code when |
| --- | --- | --- |
| Sea (teammate) | Water code, then the trials for the big hull, propulsion and diving | Water code; later turrets and torpedoes |
| Land (owner's project) | Open tank checks, then the trials for wheels and firing over hills | Gun designer, armor code |
| Bases (owner's project) | Buildings trial, then the base system | Hardly ever |
| Air and guided (owner's project) | Carrier equipment, in time for the carrier's second step | Wings, landing gear, shared designer window |

Each family has its own plugin, guide page and test file, so the lanes seldom meet. Anyone about to change shared code says so first in the other side's mailbox on GitHub.

## Main risks

- **Too much at once.** Five unfinished families are worth less than two playable ones. No lane starts its next step until the last one is playable.
- **Large ships in KSP.** One-part hulls work: an Essex sailed, burned and sank at full game speed. Firing guns, several large ships at once and a full hangar are still unknown.
- **Carrier landings.** Computer-flown aircraft may not manage to land on a moving ship with BDArmory's pilot. If so, we write a landing autopilot of our own. Until it works, the player lands by hand.
- **Testing.** Looks and handling need the owner's eye, and that time is limited. Automatic tests should catch faults first.
- **A base system of our own.** It is clearly more work than using an existing mod, and we have to keep it working ourselves. The first version therefore stays small: flat ground and three kinds of base.
- **Dependence on BDArmory.** It can change. KE stays with one tested version.

## Decisions by the owner

Settled on 31 December 2026:

- Submarines and every other type of naval vessel are included.
- Carriers come first.
- Ships go up to super battleships and early supercarriers.
- Ships must sink realistically. The hull is one part if that can do it, and otherwise sections generated from a base part, each resizable.
- Ships use the role word `ke_ship`.
- The other new families use the role words `ke_tank`, `ke_vehicle` and `ke_base`.
- Bases get a system of our own, to which we hold the rights. Kerbal Konstructs is only the inspiration.
- KoI stays paused until KE is feature complete.

Added on 1 January 2027: the computer should land aircraft on carriers, with our own autopilot if BDArmory's can't. Jets are part of the engine designers, and the teammate makes a simple rocket engine designer. No question is open now.

## Sources

- Battle speed, part counts and what is built: the mod's own test records and guides, to 31 December 2026.
- Surface pilot, aiming and torpedoes: BDArmory Plus development code, version 1.13.1 ([surface pilot](https://raw.githubusercontent.com/BrettRyland/BDArmory/dev/BDArmory/Control/BDModuleSurfaceAI.cs), [guns](https://raw.githubusercontent.com/BrettRyland/BDArmory/dev/BDArmory/Weapons/ModuleWeapon.cs), [weapon manager](https://raw.githubusercontent.com/BrettRyland/BDArmory/dev/BDArmory/Control/MissileFire.cs)). Read, not tried in the game.
- The distance to the horizon is worked out from Kerbin's radius.
