# Submarines, third run: I-400 and Type VIIC, 2 of 2 passed

Built at `9736d13` (pull request 23), run on 2027-01-01, 11:56 PM, to 2027-01-02, 12:33 AM Pacific, in a test copy of KSP 1.12.5.

| Pass mark | I-400 | Type VIIC |
| --- | --- | --- |
| Deepest, at most 6 m past periscope depth | **2.8 m** (23.6, ordered 20.8) | **2.3 m** (16.8, ordered 14.5) |
| Within 1.5 m of it after 180 s | **1.2 m** (19.6) | **0.4 m** (14.1) |
| Dived speed within 10 % of yours | **3.42 m/s**, yours 3.50 | **3.95 m/s**, yours 4.00 |
| Deep, within 8 m, at a quarter of the power | **79.2 to 79.5 m**, ordered 80 | **100.3 to 100.9 m**, ordered 100 |
| The same, stopped | 79.7 to 80.2 m | 99.9 to 100.1 m |
| Every bottle open, up after | 34 s, trim -3.2 | 65 s, trim -16.6 |

**Facts**
- The I-400 no longer swings between 19 and 27 m: 23.6 m at 120 s, then up to 19.3 m at 170 s, and 19.6 m at the check. That is what you expected (about 3 m past, within 1.2 m).
- **She passes with little to spare.** At 170 s she was 1.5 m above the order, the limit itself, and the test stops before she has settled.
- **KSP's pitching inertia is not the cause.** `rb.inertiaTensor` over mass x length squared is 0.048 (I-400) and 0.043 (Type VIIC) about both cross axes, near your 0.045 from the collision shapes and far from the fitted 0.3. `rb.angularDrag` is 0.0002 to 0.0013, so it isn't the tenth of her pitching lost each second either.
- KSP's air drag, Type VIIC: 11.6 kN at 7.6 m/s afloat and 3.2 kN at 4.0 m/s dived, the same 0.20 kN per (m/s) squared. So it does act under water, and gives about 14 kN at 8.39 m/s, near your 15. I-400: 4.5 kN at 4.8 m/s afloat, 3.1 kN at 3.0 m/s dived, 0.20 and 0.34; why hers rises we don't know.
- 100 pictures a second at periscope depth, game at full speed. Nothing exploded; the log's exceptions and errors all come from loading, none from your plugins or the test.

**Pictures** (`sheet_sea.jpg`, top row I-400, lower row Type VIIC; periscope depth, deep, up again): hulls whole, level, at the right depth, afloat again afterwards, no fault seen. At periscope depth only a dark shape under the surface shows; a periscope or its wake can't be made out from that distance.

**Our reading, not proven**
- The I-400's rise past the order comes from `held`: it reaches -9.3 t at 130 s, while she is already rising, and is still -4.9 t at 170 s. If you want more margin, let it run back faster once she moves toward the ordered depth.
- What made the boats slower to pitch than your simulation is still unknown, now without inertia and angular drag as suspects.

**Not tested:** the other eleven boats with the new steering, and the I-400 past 180 s at periscope depth.

## The test's notes in full

### I-400 dives, the largest (passed, 1070 s)
- 5325 t in 1 part(s), 85 x 13 x 110 m as KSP sees her
- held 152 m up
- sea bed -891 m
- the sea weighs 1.000 t/m3 here, so she should lie 6.54 m deep
- held -3 m up
- afloat: keel at 6.7 m, trim 0.0, list 0.0, 0.0 m/s, tanks 12 %, battery 100 %, air 100 %, KSP says SPLASHED
- afloat: she weighs 5325 t without the water inside
- under way: keel at 6.5 m, trim 0.0, list 0.0, 4.8 m/s, tanks 0 %, battery 100 %, air 100 %
- rb.inertiaTensor over mass x length squared: 0.0478 0.0010 0.0476, rb.mass 5325 t, rb.angularDrag 0.0005, KSP's air drag 4.5 kN at 4.8 m/s
- alarm, depth of the keel, m: 0 s: 6.5, 10 s: 6.6, 20 s: 6.7, 30 s: 7.4, 40 s: 8.3, 50 s: 9.5, 60 s: 11.5, 70 s: 13.7, 80 s: 16.1, 90 s: 18.8, 100 s: 21.8, 110 s: 23.4, 120 s: 23.6, 130 s: 22.7, 140 s: 21.6, 150 s: 20.7, 160 s: 19.9, 170 s: 19.3

Alarm, her helm:

| s | depth, m | sinks, m/s | speed, m/s | by the bow, deg | planes | trim, t | held, t | quick, t |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 0 | 6.5 | 0.00 | 4.8 | 0.00 | 0.0 0.0 | 0.0 | 0.0 | 0.0 |
| 10 | 6.6 | 0.00 | 5.5 | 0.16 | -28.0 24.5 | 0.0 | 0.0 | 0.0 |
| 20 | 6.7 | 0.06 | 6.1 | 0.18 | -23.0 16.1 | 0.0 | 0.0 | 15.9 |
| 30 | 7.4 | 0.08 | 6.5 | 0.23 | -19.6 13.6 | 0.0 | 0.0 | 33.4 |
| 40 | 8.3 | 0.10 | 6.6 | 0.40 | -15.4 10.5 | 0.0 | 0.0 | 33.4 |
| 50 | 9.5 | 0.16 | 6.5 | 1.18 | -8.3 5.5 | 0.0 | 0.0 | 33.4 |
| 60 | 11.5 | 0.21 | 6.2 | 1.63 | -4.0 2.9 | 0.0 | 0.0 | 33.4 |
| 70 | 13.7 | 0.24 | 5.7 | 1.82 | -1.1 1.4 | 0.0 | 0.0 | 33.4 |
| 80 | 16.1 | 0.25 | 5.1 | 1.83 | 2.0 -0.6 | -1.1 | -0.4 | 33.4 |
| 90 | 18.8 | 0.30 | 4.5 | 1.70 | 6.4 -2.6 | -2.7 | -1.9 | 33.4 |
| 100 | 21.8 | 0.25 | 4.0 | 1.43 | 12.4 -6.9 | -4.2 | -4.3 | 0.0 |
| 110 | 23.4 | 0.08 | 3.6 | 0.44 | 14.9 -9.7 | -5.7 | -6.7 | 0.0 |
| 120 | 23.6 | -0.04 | 3.5 | -0.68 | 5.8 -4.0 | -7.1 | -9.0 | 0.0 |
| 130 | 22.7 | -0.11 | 3.5 | -0.98 | -0.6 -0.4 | -2.7 | -9.3 | 0.0 |
| 140 | 21.6 | -0.10 | 3.5 | -0.92 | -2.1 0.7 | 0.1 | -8.8 | 0.0 |
| 150 | 20.7 | -0.09 | 3.6 | -0.75 | -3.5 1.9 | 0.3 | -8.0 | 0.0 |
| 160 | 19.9 | -0.07 | 3.4 | -0.43 | -6.7 4.1 | 0.4 | -6.8 | 0.0 |
| 170 | 19.3 | -0.04 | 3.2 | 0.00 | -9.0 5.7 | 0.2 | -4.9 | 0.0 |

- rb.inertiaTensor over mass x length squared: 0.0478 0.0010 0.0476, rb.mass 6468 t, rb.angularDrag 0.0002, KSP's air drag 3.1 kN at 3.0 m/s
- deck under after 73 s, at most 1.8 degrees, deepest 23.6 m, ordered 20.8; keel at 19.6 m, trim 0.4, list 0.0, 3.0 m/s, tanks 100 %, battery 100 %, air 100 %
- at periscope depth: 100 pictures a second, the game runs at 100 % of real speed
- dived at full power: 3.42 m/s, outside KSP 3.50; keel at 30.8 m, trim 0.5, list 0.0, 3.4 m/s, tanks 100 %, battery 99 %, air 100 %
- 80 m ordered, a quarter of the power: between 79.2 and 79.5 m; keel at 79.4 m, trim 0.3, list 0.0, 2.2 m/s, tanks 100 %, battery 98 %, air 99 %
- 80 m ordered, stopped: between 79.7 and 80.2 m; keel at 79.7 m, trim 0.0, list 0.0, 0.8 m/s, tanks 100 %, battery 98 %, air 99 %
- every bottle open: up after 34 s; keel at 12.5 m, trim -3.2, list 0.0, 4.7 m/s, tanks 0 %, battery 98 %, air 80 %
- up again: keel at 6.5 m, trim 0.0, list 0.0, 1.0 m/s, tanks 0 %, battery 98 %, air 82 %

### Type VIIC dives and comes up (passed, 1100 s)
- 803 t in 1 part(s), 48 x 7 x 62 m as KSP sees her
- held 151 m up
- sea bed -891 m
- the sea weighs 1.000 t/m3 here, so she should lie 4.67 m deep
- held -2 m up
- afloat: keel at 4.7 m, trim 0.0, list 0.0, 0.0 m/s, tanks 9 %, battery 100 %, air 100 %, KSP says SPLASHED
- afloat: she weighs 803 t without the water inside
- under way: keel at 4.7 m, trim 0.0, list 0.0, 7.6 m/s, tanks 0 %, battery 100 %, air 100 %
- rb.inertiaTensor over mass x length squared: 0.0428 0.0011 0.0423, rb.mass 803 t, rb.angularDrag 0.0013, KSP's air drag 11.6 kN at 7.6 m/s
- alarm, depth of the keel, m: 0 s: 4.7, 10 s: 5.0, 20 s: 6.3, 30 s: 11.3, 40 s: 15.5, 50 s: 16.8, 60 s: 16.2, 70 s: 15.2, 80 s: 14.4, 90 s: 13.8, 100 s: 13.6, 110 s: 13.6, 120 s: 13.7, 130 s: 13.9, 140 s: 14.0, 150 s: 14.0, 160 s: 13.9, 170 s: 14.0

Alarm, her helm:

| s | depth, m | sinks, m/s | speed, m/s | by the bow, deg | planes | trim, t | held, t | quick, t |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 0 | 4.7 | 0.00 | 7.6 | -0.03 | 0.0 0.0 | 0.0 | 0.0 | 0.0 |
| 10 | 5.0 | 0.01 | 7.8 | 1.39 | -18.0 10.2 | 0.0 | 0.0 | 0.3 |
| 20 | 6.3 | 0.34 | 7.7 | 2.90 | -5.6 1.1 | 0.0 | 0.0 | 4.5 |
| 30 | 11.3 | 0.50 | 6.4 | 3.35 | 5.1 -2.3 | -0.1 | -0.1 | 4.5 |
| 40 | 15.5 | 0.28 | 5.1 | 1.68 | 9.7 -4.9 | -0.3 | -0.4 | 0.8 |
| 50 | 16.8 | 0.01 | 4.5 | -0.49 | 7.8 -4.3 | -0.5 | -0.7 | 0.0 |
| 60 | 16.2 | -0.10 | 4.3 | -1.33 | 0.6 -0.4 | -0.1 | -0.9 | 0.0 |
| 70 | 15.2 | -0.09 | 4.1 | -1.16 | -1.4 0.8 | 0.3 | -0.9 | 0.0 |
| 80 | 14.4 | -0.07 | 4.0 | -0.73 | -2.8 1.6 | 0.1 | -0.8 | 0.0 |
| 90 | 13.8 | -0.04 | 4.0 | -0.16 | -4.0 2.3 | 0.0 | -0.6 | 0.0 |
| 100 | 13.6 | -0.01 | 4.0 | 0.35 | -3.9 2.2 | -0.3 | -0.5 | 0.0 |
| 110 | 13.6 | 0.01 | 4.0 | 0.62 | -3.0 1.7 | -0.4 | -0.4 | 0.0 |
| 120 | 13.7 | 0.02 | 4.0 | 0.65 | -2.1 1.2 | -0.4 | -0.3 | 0.0 |
| 130 | 13.9 | 0.02 | 4.0 | 0.57 | -1.7 1.0 | -0.3 | -0.2 | 0.0 |
| 140 | 14.0 | 0.01 | 4.0 | 0.47 | -1.4 0.9 | -0.3 | -0.1 | 0.0 |
| 150 | 14.0 | 0.01 | 4.0 | 0.39 | -1.6 1.0 | -0.2 | -0.1 | 0.0 |
| 160 | 13.9 | 0.01 | 4.0 | 0.40 | -1.8 1.1 | -0.1 | 0.0 | 0.0 |
| 170 | 14.0 | 0.02 | 4.0 | 0.41 | -1.4 0.9 | -0.1 | 0.0 | 0.0 |

- rb.inertiaTensor over mass x length squared: 0.0428 0.0011 0.0423, rb.mass 874 t, rb.angularDrag 0.0003, KSP's air drag 3.2 kN at 4.0 m/s
- deck under after 27 s, at most 3.8 degrees, deepest 16.8 m, ordered 14.5; keel at 14.1 m, trim 0.3, list 0.0, 4.0 m/s, tanks 100 %, battery 98 %, air 100 %
- at periscope depth: 100 pictures a second, the game runs at 100 % of real speed
- dived at full power: 3.95 m/s, outside KSP 4.00; keel at 24.2 m, trim 0.1, list 0.0, 4.0 m/s, tanks 100 %, battery 96 %, air 100 %
- 100 m ordered, a quarter of the power: between 100.3 and 100.9 m; keel at 100.3 m, trim -0.5, list 0.0, 2.5 m/s, tanks 100 %, battery 95 %, air 100 %
- 100 m ordered, stopped: between 99.9 and 100.1 m; keel at 100.0 m, trim 0.0, list 0.0, 0.6 m/s, tanks 100 %, battery 95 %, air 100 %
- every bottle open: up after 65 s; keel at 8.6 m, trim -16.6, list 0.0, 4.4 m/s, tanks 0 %, battery 95 %, air 73 %
- up again: keel at 4.7 m, trim 0.0, list 0.0, 2.2 m/s, tanks 0 %, battery 96 %, air 75 %
