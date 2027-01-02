# Craft storage: one store for carriers and bases

Scope for step 4 of the build order in `docs/PLAN.md`. Nothing here is built yet, except what "Proved" lists. **Proposal** until both sides agree.

## Proved in KSP
The carrier writes an aircraft into her own saved data and brings it back whole, onto a moving and leaning deck: seven times, and twice after a quickload, all 45 compared figures the same ([pull request 7](https://github.com/Kerbach-Kerman/Kerbach-Engineering/pull/7), [pull request 11](https://github.com/Kerbach-Kerman/Kerbach-Engineering/pull/11)). The code is `shippart/ShipHangar.cs` and `Stow.cs`. It serves ships only, picks the place by itself, and has no window.

## What it becomes
- **A plugin of its own**, `KerbachStore.dll` from `toolkit/plugin/store`, referenced by the ships and the bases as `KerbachWater.dll` is by the ships. One copy, so one window and one saved form.
- **Two kinds of entry.** *New*: a saved design and a number. *Flown*: one aircraft with its own fuel, ammunition, hit points and crew, as today. New ones keep a large air group cheap, and KoI can write them without making a craft.
- **One window**: floor, supplies and door on top; a plan of the deck or apron with places to click; lists of what is in the hangar and what stands outside; adding new aircraft. It opens from the ship's menu, and from one toolbar button while a hangar is near.
- **Reasons, never silence**: too wide, too tall, too heavy, no floor left, still moving, a part is missing from the game.
- **Later, in a second run**: refueling, rearming and repair from the place's supplies. The times are guesses to tune.

## Where the two sides meet
The store knows neither ships nor bases. A place tells it this, and gets the rest done for it:

| The place gives | Carrier | Base |
| --- | --- | --- |
| Name, and a fixed id for saving | the ship | the building |
| Frame: origin on the floor outside, x right, y up, z ahead | flight deck | apron in front of the gate |
| Speed and turning of that frame at a point | the ship's | zero |
| Floor in m2, height, door width and length, most weight | from the design | from the building |
| Places outside: name, position | lifts, parking rows, start | gate, apron, runway |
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
1. Move the code into the plugin; the carrier behaves as before.
2. Window, checked in a browser with a real mouse.
3. New aircraft from saved designs.
4. Test hangar on land.
5. One KSP run.
6. Refueling, rearming, repair; a second run.

Only KSP can show:

| Question | Pass mark |
| --- | --- |
| New aircraft from its saved design, on deck in a turn | all parts there, slides under 0.3 m in 20 s |
| Carrier and land hangar loaded together, aircraft from one stored at the other | all compared figures the same |
| 40 flown aircraft below | saving takes at most 1 s longer. Guess of what is bearable |
| BDArmory's pilot takes off from the deck by himself | airborne, no part lost. If not, it needs a job of its own: the first playable version counts on it |
