# Trial of our own base system
A test plugin, never part of the mod. It asks: can our own code put buildings and launch sites into KSP that last, can be destroyed and cost little speed? Nothing in it comes from another mod.

- `Bases.cs`: two bunkers, fifty more that stay switched off, a runway of 600 x 30 m with a launch site, and a launch site on the sea. On the first start it looks for flat ground near the space center and writes what it found to `PluginData/places.cfg`; later starts read that file.
- `build.sh MANAGED OUTDIR`. Install as `GameData/KerbachBaseTrial/Plugins/KerbachBaseTrial.dll`, only in a copy of KSP.
- Checks: `../qa/BaseTests.cs`, run with `../qa/run_bases.cfg`, then `../qa/run_bases_2.cfg`, then `../qa/run_bases_restart.cfg` with `KerbachBaseTrial.dll` moved out of GameData into the `KerbachQA` folder.
- Seen in the first run: KSP sets every new craft on solid ground before physics starts, at sea on the sea bed. A site on the water must mark the craft as splashed at rollout (`Starter.Rollout`).

Read in KSP's code:
- A launch site whose `BundleName` is null is left out of the list and of the launch without a word; it must be "". Its spawn point must have the same name as the site.
- `PQSCity2` writes its rounded place back into `lat`, `lon`, `alt` at each placing, so ours puts the exact ones in before.
- `DestructibleBuilding` needs its parts before it wakes: build it on a switched-off object. With `preCompiledId` its `id` is the name in the save.
- KSP saves only whether a building stands. BDArmory adds its damage up in `FacilityDamageFraction`, which KSP neither saves nor clears, so a hit but standing building would carry its damage into the next game.
