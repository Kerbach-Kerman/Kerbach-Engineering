# Trial of our own base system
A test plugin, never part of the mod. It asks: can our own code put buildings and launch sites into KSP that last, can be destroyed and cost little speed? Nothing in it comes from another mod.

- `Bases.cs`: two bunkers, fifty more that stay switched off, a runway of 600 x 30 m with a launch site, and a launch site on the sea. On the first start it looks for flat ground near the space center and writes what it found to `PluginData/places.cfg`; later starts read that file.
- `build.sh MANAGED OUTDIR`. Install as `GameData/KerbachBaseTrial/Plugins/KerbachBaseTrial.dll`, only in a copy of KSP.
- Checks: `../qa/BaseTests.cs`, run with `../qa/run_bases.cfg`, then `../qa/run_bases_2.cfg`, then `../qa/run_bases_restart.cfg`, each after a new start of KSP. In the third the plugin stays installed; without it in GameData the test only opens the save without the buildings.

Results of four runs on 2026-12-31:

| Check | Result |
| --- | --- |
| Stays in place | Yes: 1.9 to 4.7 cm off, the same after leaving the scene and after a new start of KSP |
| Launch on land | Yes: both our sites are in the hangar's own list, its button starts the craft on our runway, takeoff undamaged |
| Launch on water | Yes: 35 of 35 parts after 30 s, once the craft is marked as splashed at rollout |
| Gun destroys a bunker | Yes: 6 hits, the twice-strong one 11 |
| Damage is saved | Yes: fallen after loading and after a new start of KSP, whole in a new game |
| Cost of 50 bunkers in view | 0.1 % fewer pictures a second, 2.4 % more physics time |
| Save opens without the plugin | Yes, all 3 parts of the craft there, seen in run 3 |

Run 3 crashed KSP (access violation in UnityPlayer.dll) about two seconds after two exceptions in `LaunchSite.SetSpawnPointsLatLonAlt`, called from our `City.Orientate`: a building held a launch site without start points. Our guess: Unity fills the empty `launchSite` field of a building that has none. `City.Own` now puts the right one, or none, in before each placing. Run 4 had that correction, loaded the plugin in the normal way instead of late and by hand, and had neither exception nor crash. Which of the two changes helped is not known.

Seen in the runs:
- KSP sets every new craft on solid ground before physics starts, at sea on the sea bed. A site on the water must mark the craft as splashed at rollout (`Starter.Rollout`).
- BDArmory switches off the guns of a craft that nobody controls.
- The hangar's launch list stays hidden while the new-player greeting is open and while no craft is in the hangar.
- Positions are measured from the planet's middle, 600 km away, where numbers step by about 6 cm. Measure a building against the ground, not against the planet.
- A new game started without passing the main menu showed a fallen bunker. Through the main menu, as a player does it, the bunker is whole.

Read in KSP's code:
- A launch site whose `BundleName` is null is left out of the list and of the launch without a word; it must be "". Its spawn point must have the same name as the site.
- `PQSCity2` writes its rounded place back into `lat`, `lon`, `alt` at each placing, so ours puts the exact ones in before.
- `DestructibleBuilding` needs its parts before it wakes: build it on a switched-off object. With `preCompiledId` its `id` is the name in the save.
- KSP saves only whether a building stands. BDArmory adds its damage up in `FacilityDamageFraction`, which KSP neither saves nor clears, so a hit but standing building would carry its damage into the next game.
