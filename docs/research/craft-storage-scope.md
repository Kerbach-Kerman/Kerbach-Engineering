# Craft storage: one store for carriers and bases

Scope for step 4 of the build order in `docs/PLAN.md`. Nothing here is built yet, except what "Proved" lists. **Proposal** until both sides agree.

## Proved in KSP
The carrier writes an aircraft into her own saved data and brings it back whole, onto a moving and leaning deck: seven times, and twice after a quickload, all 45 compared figures the same ([pull request 7](https://github.com/Kerbach-Kerman/Kerbach-Engineering/pull/7), [pull request 11](https://github.com/Kerbach-Kerman/Kerbach-Engineering/pull/11)). The code is `shippart/ShipHangar.cs` and `Stow.cs`. It serves ships only, picks the place by itself, and has no window.

## What it becomes
- **A plugin of its own**, `KerbachStore.dll` from `toolkit/plugin/store`, referenced by the ships and the bases as `KerbachWater.dll` is by the ships. One copy, so one window and one saved form.
- **Two kinds of entry.** *New*: a saved design and a number. *Flown*: one aircraft with its own fuel, ammunition, hit points and crew, as today. New ones keep a large air group cheap, and KoI can write them without making a craft.
- **One window, orders for groups.** Top: the deck or apron and the hangar, drawn in true size; the hangar's picture grows with what is in it. Below: one line for each type with a number and a loadout, and one button for all lines together: make ready, bring on deck, launch, take below, recall.
- **Lifts, parking and the take-off line are the plugin's job.** The player never picks a lift or a place.
- **In flight and in the editor.** In the editor the same window sets what is aboard, with which loadout, and whether it starts below or on deck. In flight it opens from the ship's menu, and from one toolbar button while a hangar is near.
- **Reasons, never silence**: too wide, too tall, too heavy, no floor left, still moving, a part is missing from the game.
- **Making ready**: fuel and the chosen loadout, from the place's supplies; repair takes longer. The times are guesses to tune.

## Loadouts
- **One rack part** holds the bombs, rockets or torpedo that the mod already has. It shows, weighs and drops them, and stays one part however many it holds. So a loadout changes what racks hold, not the craft's parts.
- **Basis:** the Wasserfall stand does this for a missile with BDArmory's `MultiMissileLauncher`. Dropping bombs that way is **untried** and needs a trial first.
- **Loadouts are saved with the craft**: a name, and for each rack what hangs there. A window in the editor makes them.
- **Racks then get a place in the wing, fuselage and bomb bay windows.** Existing bombs stay as parts of their own; saved craft don't change.

## Folding
1. **Folded size.** A fold line in the wing's window gives a folded width and height. The store counts with it for lift and floor. Nothing has to move.
2. **Movement on deck.** Guns, racks and control surfaces beyond the fold have to travel with it. **Untried**; a trial with a gun and a flap on the outer wing comes first.
3. **Tails**, the same way. The AJ Savage's fin folded to fit a 5.3 m (17 ft 6 in) hangar ([source](https://thanlont.blogspot.com/2010/03/hell-it-wont-fit-ii.html)).

`docs/PLAN.md` gives folding wings to the mod owner's project. Who builds them is open.

## Where the two sides meet
The store knows neither ships nor bases. A place tells it this, and gets the rest done for it:

| The place gives | Carrier | Base |
| --- | --- | --- |
| Name, and a fixed id for saving | the ship | the building |
| Frame: origin on the floor outside, x right, y up, z ahead | flight deck | apron in front of the gate |
| Speed and turning of that frame at a point | the ship's | zero |
| Floor in m2, height, door width and length, most weight | from the design | from the building |
| Lifts or gate, parking area, where take-off starts | lifts, flight deck, bow | gate, apron, runway |
| Outline for the plan | flight deck | apron |
| Is this craft standing on the place? | as today | on the apron |
| Closed, and why | on fire, under water | destroyed |
| Supplies | from the design | from the base |

- **Saving.** The place hands the store a `ConfigNode` to write into or read from. A ship keeps it in her part, a base in its own file. The nodes are the same, so an aircraft can land at one and be stored at the other.
- **Loss.** The place reports a share lost, by fire or a fallen building; the store removes that many aircraft and lets the crews out.
- **Orders by code.** Bringing out and taking in are open calls with a result and a reason, so that tests and KoI can use them without the window.

**Ours:** the store, the window, the carrier's side, and a plain test hangar beside the runway. **The base system's:** the building, its place, its damage and its file.

## Known limits of the first version
- KSP needs a craft to look at, so the last craft at a base can't be stored. Starting from an empty base comes later.
- Crews below deck are marked as on duty only once the ship is loaded. The store will also do it when a save is opened, so that nobody is in two places.
- Lifts don't move; that is step 5.

## Order and tests
1. The code in a plugin of its own; the window in flight and in the editor; lifts and parking by the plugin; new aircraft from saved designs; a test hangar on land.
2. Trials: a rack that drops bombs, a wing that folds with a gun on it. One KSP run with the first step.
3. The rack part and loadouts; then racks in the wing, fuselage and bay windows.
4. Folding in the wing's window, then tails.
5. Landings flown by the computer, and lifts that move (step 5 of the plan). Until then a landed aircraft is parked and stowed by the plugin, but the player lands it.

Only KSP can show:

| Question | Pass mark |
| --- | --- |
| New aircraft from its saved design, on deck in a turn | all parts there, slides under 0.3 m in 20 s |
| Carrier and land hangar loaded together, aircraft from one stored at the other | all compared figures the same |
| 40 flown aircraft below | saving takes at most 1 s longer. Guess of what is bearable |
| BDArmory's pilot takes off from the deck by himself | airborne, no part lost. If not, it needs a job of its own: the first playable version counts on it |
| A rack with BDArmory's launcher drops bombs | each falls clear, the count and the weight go down, the pilot aims with them |
| A wing folds with a gun and a flap on it | both stay within 2 cm of their place on the wing, ten times |
