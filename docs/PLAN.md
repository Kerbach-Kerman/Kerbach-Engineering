# Kerbach Engineering: plan to completion

State: 31 December 2026

> **Draft.** This is a proposal. Nothing in it is approved for building until the mod's owner says so. Only the points listed as settled under "Decisions for the owner" are decided.

## The plan in short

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

**Kerbals of Iron (KoI)** is a second mod that makes a strategy game out of KSP. The player leads a fictional country, researches equipment step by step from the First World War to the 1950s, designs units from KE's parts and sends them into battles in KSP. The computer drives and flies the units. KoI is in early development and paused until KE is feature ready. It starts with land and air, and ships are to follow.

### What KoI needs from everything built in KE

- **A name that never changes**, because research and saved units refer to it.
- **Fixed tags** for era, country and role, and a cost in proportion to other parts.
- **Lockable options.** Each choice in a designer window can be greyed out until it is researched. Sandbox games have everything open.
- **Readable designs.** Caliber, horsepower and options are saved as plain fields, so KoI can check a finished craft.
- **A computer driver.** The player commands, so a unit that only works when flown by hand is no use to KoI.
- **Few parts**, because many craft fight at once.

## Where the mod stands

Aircraft are nearly complete, tanks have a first version, and ships, artillery, wheeled vehicles and bases have not been started.

| Family | Works today | Still missing |
| --- | --- | --- |
| Aircraft | 54 cockpits, piston engine designer, gun and turret designer, wings, fuselages, bays, landing gear | Jet designer, more pusher engines, carrier equipment |
| Tanks | Designer with hull, turret, tracks and armor by side | After a driving repair, the Panther drives again and four presets wait for a new run; several turrets, hull guns, swimming tanks, more presets |
| Tank and anti-tank guns | 14 guns on a turning mount | Field carriages, crew protection, anti-aircraft mounts |
| Artillery | Nothing | Howitzers, and a way to fire over hills |
| Wheeled vehicles | Nothing | Trucks, armored cars, half-tracks |
| Ships and submarines | Water physics, floats and boat hulls up to 30 m, three air-dropped torpedoes | Ship hulls, propulsion, naval guns, flooding, diving |
| Guided weapons | Fritz X, Azon, Wasserfall, Lark, seven ground radars | The rest of the list in stage 4 |
| Bases | Nothing | Everything |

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
- **Agreed role words** for KoI: `ke_ship` is decided. `ke_tank`, `ke_vehicle` and `ke_base` are proposed.

Then six trials with crude shapes, each S:

| Trial | Passes when | If it fails |
| --- | --- | --- |
| Big hull | A one-part hull of about 330 m, the size of an early supercarrier, floats steadily, floods, lists and sinks believably, and doesn't slow the game | The designer generates the hull as several sections that can each be resized |
| Ship propulsion | Real power gives a real ship's speed within 10 % | Speed is set from a table of real ships |
| Diving | A hull dives, holds its depth, and BDArmory's pilot steers it | Submarines fight at the surface and at one fixed depth |
| Firing over hills | A howitzer hits within 100 m at 10 km, out of sight of the target | Guns fire only at what they see |
| Buildings | One building of our own is placed by code, destroyed by a shell, and a plane lands beside it | Bases are made of a few immobile craft |
| Wheels | A truck steers and brakes at 60 km/h without tipping over | Tracks carry the wheeled looks |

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
| Airfield | Runway, taxiway, hangars, tower, fuel tanks | Anti-aircraft guns, radar | Buildings trial |
| Fort | Walls, trenches, tank obstacles, command post | Bunkers, armored turrets, artillery | Emplacements |
| Naval base | Quay, dry dock, submarine pen, cranes | Coastal guns, ships at the quay | First ships, big hull trial |

### How the scenery gets into KSP

The proposal is to use **Kerbal Konstructs**, a mod that adds buildings and launch sites, with models of our own.

- Its program code is under the free MIT license. Its models are not free to pass on, so KE has to make its own ([read me](https://github.com/KSP-RO/Kerbal-Konstructs)).
- Forum posts from 2021 say its in-game editor doesn't work in KSP 1.12 ([old thread](https://forum.kerbalspaceprogram.com/topic/204210-ksp-18-kerbal-konstructs-continued)).
- A beta for 1.12.5 with new editor windows came out in December 2026. It also changes how other mods talk to it ([beta thread](https://forum.kerbalspaceprogram.com/topic/232297-1125-kerbal-konstructs-beta/)).
- Players report working launch sites on water. That would also solve how a ship gets to sea, since KSP itself launches only from the runway and the pad.

Players would have to install one more mod. That is why the buildings trial comes before any base is designed.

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

The teammate takes the sea lane. The owner's project takes the others, one or two at a time.

| Lane | Starts with | Touches shared code when |
| --- | --- | --- |
| Sea (teammate) | Water code, then the trials for the big hull, propulsion and diving | Water code; later turrets and torpedoes |
| Land (owner's project) | Open tank checks, then the trials for wheels and firing over hills | Gun designer, armor code |
| Bases (owner's project) | Buildings trial | Hardly ever |
| Air and guided (owner's project) | Carrier equipment, in time for the carrier's second step | Wings, landing gear, shared designer window |

Each family has its own plugin, guide page and test file, so the lanes seldom meet. Anyone about to change shared code says so first in the other side's mailbox on GitHub.

## Main risks

- **Too much at once.** Five unfinished families are worth less than two playable ones. No lane starts its next step until the last one is playable.
- **Large ships in KSP.** Nobody has tried a hull over 30 m here, and the largest ships are about eleven times as long. Collisions, launching and the size of the hangar are all unknown. With carriers first, the whole sea lane depends on this trial.
- **Carrier landings.** Computer-flown aircraft may not manage to land on a moving ship with BDArmory's pilot. If so, carriers launch aircraft in battle, and landing stays something the player does by hand.
- **Testing.** Looks and handling need the owner's eye, and that time is limited. Automatic tests should catch faults first.
- **Dependence on other mods.** BDArmory and Kerbal Konstructs can change. KE stays with one tested version of each.

## Decisions for the owner

Settled on 31 December 2026:

- Submarines and every other type of naval vessel are included.
- Carriers come first.
- Ships go up to super battleships and early supercarriers.
- Ships must sink realistically. The hull is one part if that can do it, and otherwise sections generated from a base part, each resizable.
- Ships use the role word `ke_ship`.

Still open:

| Question | Recommendation |
| --- | --- |
| Which role words do the other new families use? | `ke_tank`, `ke_vehicle` and `ke_base` |
| May bases need Kerbal Konstructs as an extra mod? | Yes, if the buildings trial passes |
| When is KE ready enough for KoI to resume? | When aircraft, tanks, emplacements and airfields are playable. Ships can follow later |

## Sources

- Battle speed, part counts and what is built: the mod's own test records and guides, to 31 December 2026.
- Surface pilot, aiming and torpedoes: BDArmory Plus development code, version 1.13.1 ([surface pilot](https://raw.githubusercontent.com/BrettRyland/BDArmory/dev/BDArmory/Control/BDModuleSurfaceAI.cs), [guns](https://raw.githubusercontent.com/BrettRyland/BDArmory/dev/BDArmory/Weapons/ModuleWeapon.cs), [weapon manager](https://raw.githubusercontent.com/BrettRyland/BDArmory/dev/BDArmory/Control/MissileFire.cs)). Read, not tried in the game.
- The distance to the horizon is worked out from Kerbin's radius.
