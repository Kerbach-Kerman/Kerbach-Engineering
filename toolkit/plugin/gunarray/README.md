# Three guns in one part (a trial, not part of the mod)
Answers questions for the coming gun designer. `GameData/KerbachGunTest` here goes into the game's GameData together with KerbachGunTest.dll (build.sh puts it anywhere; in the game it stands beside three50.cfg). To remove it, delete that one folder. Never put it in a release. It needs the mod itself, whose AN/M2 model, sounds and shells it uses.

- `three50.cfg`: one part with three MODEL nodes of `Parts/anm2`, 0.3 m apart. No new model. The middle gun comes first, because BDArmory aims by the first fireTransform.
- `GunArrayTest.cs`: the module KerbachGunArrayTest, before ModuleWeapon in the .cfg. Its GUN nodes hold the calibers; the chosen name is the only thing saved with the craft. Ammunition is BDArmory's own Ammo Type slider.
- The test: `type = barrels` in ../qa, ready in ../qa/run_barrels.cfg.

Read in BDArmory 1.13.1.0's source, to be confirmed by the test:
- ModuleWeapon takes its rate of fire from the .cfg in OnStart, whatever the field held before. So ours is set in OnStartFinished; shell, ammunition, sounds and spread before its OnStart.
- The rate is the sum of all barrels, and they fire together. Heat is added for every barrel's shot.
- Barrage (useRippleFire) is on by default and only a rate of 1500 or more switches it off. While it is on, a part with several barrels and no fire animation fires only its first barrel. So the module switches it off itself.
- In the hangar the list of shells (bulletInfoList) is private and made in OnStart, so a change of caliber replaces it.
- Hit points belong to the part: when they are gone, all its guns are gone together.
