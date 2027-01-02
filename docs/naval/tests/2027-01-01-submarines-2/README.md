# Designed submarines, second run in KSP, 2027-01-01

Pull request 14 at `9c41adf`. KSP 1.12.5 with the full mod set, 100 pictures a second, game at full speed. All eight plugins were built from that commit; the offline tests of `water` and `shapes` that run with the build passed. `getCentrifugalAcc(Vector3d, CelestialBody)` compiles against KSP's own library.

**5 of 6 tests passed.** The correction of the weight works. What is left: the I-400 does not settle at periscope depth.

| List | Test | Result |
| --- | --- | --- |
| `run_submarines.cfg` | 1 Submarines in the hangar | passed, 52 s |
| | 2 Type VIIC dives and comes up | passed, 1100 s |
| | 3 Type VIIC on the surface at full speed | passed, 314 s |
| `run_submarines_2.cfg` | 1 Type XXI dives | passed, 1099 s |
| | 2 I-400 dives | **failed**, 285 s: "does not hold periscope depth", "goes far past the depth ordered" |
| | 3 Type XXIII dives, until she is crushed | passed, 1355 s |

Times with loading and launching: 25 minutes for the first list, 46 for the second (the I-400 stopped early; about 60 if she passes).

## Measured

| | Type VIIC | Type XXI | I-400 | Type XXIII |
| --- | --- | --- | --- | --- |
| Draft afloat, m (wanted) | 4.7 (4.67) | 6.7 (6.63) | 6.7 (6.54) | 4.0 (3.97) |
| Deck under after, s | 26 | 29 | 60 | 21 |
| Periscope depth ordered, m | 14.5 | 16.7 | 20.8 | 11.2 |
| Deepest in the alarm, m (limit: 6 more than ordered) | 17.7 | 20.7 | **26.9** | 13.1 |
| Keel after 180 s, m (limit 1.5 off) | 14.0 | 16.2 | **24.8** | 10.9 |
| Dived at full power, m/s (wanted, within 10 %) | 3.95 (4.0) | 8.72 (9.0) | not reached | 6.48 (7.1), 8.7 % too slow |
| Deep, a quarter of the power, m | 99.9 to 100.0 of 100 | 100.1 to 100.3 of 100 | not reached | 59.9 to 60.1 of 60 |
| Deep, stopped, m | 100.0 to 100.1 | 100.1 to 100.2 | not reached | 60.0 to 60.2 |
| Every bottle open: up after, s | 65 | 64 | not reached | 56 |
| Crushed | | | | keel at 266 m, hull should give way with its middle at 263 m |

Type VIIC on the surface: 8.39 m/s. The simulation says 8.8, so 4.7 % off with a limit of 5; real boats 9.1, 8 % off with a limit of 10. Both pass, both narrowly. Thrust 127 kN: 60 friction and shape, 27 waves, **40 air**. Nearly a third for air looks like much for a boat this low; not looked into. Full astern she stops in 59 s and 325 m.

## The I-400

Depth of the keel every 10 s from the alarm, 20.8 m ordered:

- KSP: 6.5, 6.6, 6.7, 7.4, 8.5, 10.5, 14.4, 18.9, 23.7, 26.4, 26.8, 25.5, 23.3, 21.0, 19.4, 19.5, 21.7, 23.5 and 24.8 at the end
- `DiveTests` with the same orders: 6.5, 6.6, 6.7, 7.5, 8.6, 11.3, 15.7, 20.6, 23.7, 23.5, 21.9, 20.6, 20.4, 20.7, 21.1, 21.3, 21.0, 20.6

She swings by about 7 m in some 80 s, and the second swing had not ended when the test did. Past the limit of depth she was only by 0.1 m; that she keeps swinging is the real fault. Whether it dies out later is not known.

**All four boats swing wider in KSP than in the simulation**, the small ones just stay inside the limits. Deepest in KSP against the simulation: Type VIIC 17.7 and 15.7 m, Type XXI 20.7 and 17.8, I-400 26.9 and 24.0, Type XXIII 13.1 and 11.3. They also sink a little slower at first.

The cause is not found. Tried in the simulation, one at a time or two together:

- Weight wrong by .051 m/s2 either way: fits no boat. The weight is right now, as the 100 m show.
- Another pitching inertia instead of `m L L .055`: up to .25 the three smaller boats hardly change (at most 1 m deeper). But with .15 and .25 the I-400 swings on and on as in KSP, between 19 and 25 m and between 18 and 27 m. So she has little margin, and inertia may be a part of it, not all.

Ideas, all guesses: write `rb.inertiaTensor`, pitch, plane angles, `trim`, `heldFor` and the rate of sinking into the notes of `ship dives` every 10 s, then the simulation can be fitted to KSP; or more damping for long boats (the I-400 is the longest, 122 m).

## Pictures

- `sheet_hangar.jpg`: the welcome message is gone, all thirteen boats can be seen and look right: towers, guns, periscopes, aircraft hangars of Surcouf, B1 and I-400, screws. The camera cuts off every bow, so the bows are not judged. Number 15 is the Type VIIC at full speed on the surface.
- `sheet_sea.jpg`: 18 at 100 m, 19 at periscope depth, 20 up again. At periscope depth the boat is a faint shadow and no periscope can be made out over the water. That may only be the distance.
- `sheet_type_xxiii.jpg`: the Type XXIII; "old" is the Type VIIC.
- There are no pictures of the Type XXI and the I-400 at sea: `submarine_periscope`, `_deep` and `_up` have no boat's name, so the last boat overwrites the others. `Named(node, ...)` is already there for the other ships.

## Not tested

- The Essex was only in the hangar (42,003 t as before), so these two lists say nothing about the carriers' draft afloat.
- KSP still says PRELAUNCH while a ship lies still, SPLASHED once she has sailed. Known.
- No part was lost ("Exploded!!" does not occur). Errors in the log come from other mods; ours are only warnings about module order in a saved craft.
