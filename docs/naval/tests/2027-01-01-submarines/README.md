# Designed submarines, first run in KSP, 2027-01-01

Pull request 14 at `b6ad84b`, `run_submarines.cfg`. KSP 1.12.5 with the full mod set, 100 pictures a second, game at full speed. All eight plugins were built from that commit; all offline tests of `water` and `shapes` passed.

| Test | Result |
| --- | --- |
| 1 Submarines in the hangar | passed, 51 s. Twelve boats, Essex, Type VIIC; saved and loaded the same |
| 2 Type VIIC dives and comes up | **failed**: "does not hold 100 m". Stopped there, 1225 s |
| 3 to 6 | not run, as the request says |

## Type VIIC, measured and asked

| | KSP | Limit |
| --- | --- | --- |
| Draft afloat | 4.7 m, no trim, no list | 4.67 m |
| Deck under | after 27 s | 80 s |
| Steepest | 4.5 degrees | 20 |
| Periscope depth, 14.5 m ordered | 13.4 m, deepest 15.3 m | within 1.5 m |
| Dived at full power | 3.92 m/s | 4.0 within 10 % |
| 100 m ordered, quarter power, 400 to 460 s later | **77.0 to 82.0 m, still sinking**, 4.2 degrees by the bow, 2.4 m/s | within 8 m |

Not reached: stopped at 100 m, every bottle open, afloat again. So there are no pictures `submarine_deep` and `submarine_up`.

## Why she stays too high

Very likely, not proven in KSP: she is about 0.5 % too light. KSP gives every craft the centrifugal force of Kerbin's rotation (0.051 m/s2 at the equator). `shippart/ShipPart.cs` (lines 230 and 235) takes `getGeeForceAtPosition`, which is the pull of the planet alone (read in KSP's own code: `VesselPrecalculate.CalculateGravity` adds `getCentrifugalAcc`, `getGeeForceAtPosition` does not), for the water's lift and for the water aboard. For a dived Type VIIC that leaves some 4 to 5 t of lift, which the slow trim pump and `heldFor` need many minutes to balance.

The simulation in `subpart/tests/DiveTests.cs`, with the same orders and times, Type VIIC, water of 1.000 t/m3:

| | KSP | As it is | Weight less by 0.051 m/s2 |
| --- | --- | --- | --- |
| 180 s after the alarm | 13.4 m | 14.3 m | 13.5 m |
| 400 s after 100 m was ordered | 77.0 (from here to 82.0 m in 60 s) | 99.0 m | 78.5 m |
| Trim then | 4.2 degrees by the bow | 0.9 | 4.4 |

## Pictures

- `submarine_periscope.jpg`: she is under, level, and looks right.
- `sheet.jpg`: KSP's welcome message covers the boats in every hangar picture (1 to 14), so their looks can't be judged. That is the test's fault. `Views` in `toolkit/plugin/qa/ShipTests.cs` on branch `claude/project-thread-46nt9h` draws each design from a camera of its own, without the message.
- No part was lost ("Exploded!!" does not occur in the log). Errors in the log come from other mods; ours are only warnings about module order in a saved craft.
