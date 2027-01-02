# Hit marks (KerbachMarks.dll)
Marks where shots strike, on every part, ours or not. Code: toolkit/plugin/marks. Pictures: `python hit_marks.py GameData/KerbachEngineering/Damage/hitmarks.png`. Settings: Damage/hitmarks.cfg.

Which mark (MarkStyle.cs, `Kind` and `Size`; the sheet's rows are in the order of `Mark`):
| What BDArmory worked out | Mark |
| --- | --- |
| pierced, less than 12 mm of armor | round hole; torn open with soot if the shell goes off on striking |
| pierced, 12 mm or more | clean hole with a raised lip |
| on its way out | metal torn outward |
| held | bright dent; black star with splinter scratches if explosive |
| bounced off | long scrape in the direction of flight |
| jet of a hollow charge | small hole in a black splash |

- Size grows with the shell's own caliber. BDArmory flattens a shot while it works out the hit, so read `bullet.caliber`, not `caliber`.
- BDArmory calls SpawnDecal for a pierced and a bounced hit, but draws NOTHING when armor simply stops a shell. That case is seen in the postfix of BulletHitAnalysis: hasPenetrated is false only then. A postfix runs before the finalizer that takes a tank's plate out again (TankPlates.cs), so the thickness is still the plate's.
- On its way out a shot has isReverseHit, and the normal points into the part.
- A mark is cut out of the visible skin's triangles and lifted 3 mm (SkinCut.cs). One extra mesh for each struck piece of a part, all with one material. The collision shape is only roughly the skin, so the skin is searched for within 0.4 m along the shot; if none is found or it can't be read, the mark is flat.
- The paint KSP/Alpha/Translucent also hides what lies behind it: marks at the same height cut each other into splinters (seen in KSP 2026-12-31). So each mark lies 1.2 mm above every older one that it touches, at most 12 layers; then the smallest of the pile goes (MarkStyle.Layers, Spare). Each layer is a submesh with its own material and render queue: this paint lays down the depth of a whole mesh first, so in one draw the top mark wipes out those under it even where it is clear (also seen in KSP).
- Cost: hits wait in a queue, at most 1.5 ms a picture; 60 marks a part. Outside KSP a mark takes about 0.3 ms on 16,000 triangles, at most 5.
- A designed ship (../plugin/shippart) is one part whose few collision shapes lie up to some metres beside her skin: of simulated shots 8 to 18 % met no skin within 0.4 m. So on her the skin is searched for within 6 m, a shot that finds none leaves no mark instead of a flat one in the air, a mark goes on over the border between two surfaces, and she holds `perShip` marks (400). Bombs and torpedoes leave torn holes on her, 5 and 12 m with soot (`MarkQueue.Scar`, called by shippart/ShipScars.cs). On the flight deck marks lie 7 cm high, over the painted stripes. `plugin/marks/tests/ships.sh` shoots at five ships.
- Not marked: tank tracks (the belt changes shape), propellers and wheels (BDArmory's own rule), blast from bombs (but on designed ships), lasers (BDArmory's disc stays). Marks are not saved and go when the craft is unloaded.
- BDArmory's switches for bullet hits and bullet hole decals still count. `on = false` in hitmarks.cfg brings its discs back.
- Tests: `plugin/marks/tests/marks.sh MANAGED DIR` (geometry, sizes, time), then `mark_preview.py DIR SHEET.png OUT.jpg`; `patch.sh` (the hooks). In KSP: `type = marks` and `plates = true` (plugin/qa).
