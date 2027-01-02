# How designed ships look at sea, first run in KSP

**Result of the looks run: 3 of 3 passed, every pass mark of #16, #17 and #18 met. The pictures show four small things to improve, and one fault of the test that hides most of the hit marks.**

Built at `eb6a5b5` (#20, holds `984f9ca`), all plugins from that commit. KSP 1.12.5, 2027-01-01, 8:19 to 8:42 PM Pacific, 23 minutes. The guns run of #20 is reported there separately.

| | Essex | Fletcher | Type VIIC |
| --- | --- | --- | --- |
| SPLASHED after she was let go, and stays so | 2 s | 2 s | 2 s |
| Foam under way (none at rest) | 552 triangles at 13.9 m/s | 1,164 at 17.7 m/s | 992 at 8.4 m/s |
| Fire .2: places, pictures drawn | 1, 58 | 1, 56 | 1, 56 |
| Fire .9: places, pictures drawn | 3, 254 | 3, 241 | 3, 242 |
| Pictures a second: foam / foam and fire | 99 / 99 | 100 / 99 | 71 / 99 |
| 120 shots: marks laid, flat, no skin, dropped | 120, 0, 0, 0 | 120, 0, 0, 0 | 120, 0, 0, 0 |
| Slowest picture while laying marks | 9.9 ms | 2.6 ms | 2.2 ms |
| Anchor: from, still after | 12.9 m/s, 57 s | 17.5 m/s, 45 s | 8.1 m/s, 28 s |
| At anchor; `ClearToSave` | 0.058 m/s, CLEAR | 0.032 m/s, CLEAR | 0.028 m/s, CLEAR |
| 20 s after the quickload: off her place, up or down (limit 1 m) | 1.6 m, **0.93 m** | 0.0 m, 0.57 m | 0.1 m, 0.81 m |

The game ran at 100 % of real speed throughout. Nothing exploded, and our plugins logged no errors, only module order warnings at the hull (`KerbachShip` against `ModuleCommand`), which KSP sorts out itself. The 71 pictures a second were measured once; we don't know why.

**Seen in the pictures**
- **White dots: gone** from the side, at 200 to 2,000 m.
- **Fire: good.** Flames stand on the deck, smoke leaves from their tips, leans back and stays behind; brightness fits daylight, and it draws properly against sky and water. Night and clouds were not tested.
- **Wake: good on the Essex and the Fletcher.** It lies on the sea, follows the turn and stays behind. Single pictures can't show whether it flickers in motion.
- **Shell holes** lie on the skin and look believable, as far as the Essex's pictures show them.

**To improve, none of it urgent**
1. **A burnt-out Type VIIC smokes in separate puffs**, like beads on a string, with clear gaps (`type_viic_wreck`). The Fletcher's wreck smokes in an unbroken column. Probably too few puffs for a thin column under way.
2. **The Type VIIC's foam can hardly be seen**, and not at all in the turn (`type_viic_turn`), though 992 triangles are drawn on the straight course. Our guess: `Strong` is about 0.75 at 8.4 m/s and the bow wave takes its square. She may need a top speed of her own there.
3. **The Essex's deck lines break up into dots from above**, at about 230 to 310 m (`essex_deck_lines_from_above`). This test ran at 1280 x 720, the other two at 5120 x 2160, so a large screen may not show it.
4. **The Fletcher's bow wave starts with a straight-edged corner** (`fletcher_fire_90`).

**Fault of the test: the camera doesn't follow the ship's turn.** Before the turn the views are right; after it, `Shot` with -90 looks at the Fletcher from ahead and at the Type VIIC from her port side, while the shots and the torpedo strike to starboard. So:
- Hit marks on the Fletcher and the Type VIIC were counted, but **not seen**.
- The torpedo's hole was **not seen** on any ship. On the Essex a dark brown patch shows through the foam about where it should be, under water (`essex_marks`).

Suggestion: place the camera from the hull's own frame, or check after `Shot` on which side of the ship it really is. For the torpedo a view from under water, or a ship with a list, would help. Repeating only the marks part is enough, and it can go along with another run.

**Your question: KSP refuses to save above 0.3 m/s.** From the code of `FlightGlobals.ClearToSave`: landed or splashed, it says no if the square of `srf_velocity` is over 0.09. That is the whole speed, so rising and sinking count too. The limit on acceleration doesn't apply to a ship that is SPLASHED. Your 0.1 m/s leaves good room.

Result also as a review on pull request 18. `report.json` is the test plugin's own report. Pictures are cut out, some made smaller.
