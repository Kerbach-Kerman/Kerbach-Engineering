# Sinking with one part: trial outside KSP (1 January 2027)
Not part of the mod, and nothing here has run in KSP. The trial for the game itself is in `toolkit/plugin/shiptest`.

`run.sh REPO [OUTDIR]` builds SinkingTrial.cs against the mod's own WaterHull.cs, unchanged, and runs all cases in about 40 seconds (needs mcs and mono). Each case also writes a .csv: minutes, list, trim, depth of the centre of mass, tonnes of water, power.

**Question:** can one rigid hull whose compartments exist only as numbers list, capsize and sink like a real ship? **Answer:** yes, though the ships lean too far on the way.

| Case | Trial | Real ship |
|---|---|---|
| Ark Royal, one torpedo | sinks after 14.4 h, without capsizing | 14.6 h, capsized |
| Shinano, four torpedoes | capsizes after 5.2 h | 7.7 h |
| Essex, one torpedo | 4 degrees of list, stays afloat | |
| Essex, five to port | sinks after 2.2 h | |
| Essex, three on each side | sinks after 6.8 h | |
| Essex, bow open | sinks after 18.8 h | |

How it works: 70 to 170 compartments (length x width x two decks). Each has 72 sample points, those outside the hull dropped; the water level at any angle follows from them, so loose water shifts to the low side by itself. Water runs in through holes, through leaks in bulkheads and hatches, and through the hangar deck once that is under. Pumps work until 45 % of the machinery is flooded. The water counts as weight at its own centre.

**What was fitted:** share of a room that water can fill (.7), leaks, pumps and metacentric height of Ark Royal, in two scans of eight, so that she sinks at the right time. Her list still comes out 5 to 20 degrees too large on the way. For Shinano the leaks and pumps were kept; the height of her watertight hull (22 m) was raised after she capsized at once with 18.5 m, and each of her four hits opens the rooms that the history names.

**Traps found**
- Flooding may be sped up, but the ship rolls in real time. At 30 times the list lags for the first minute, then agrees with a run at 15 times.
- How high the watertight hull reaches decides between floating for hours and capsizing in minutes.
- The water's drag is too high for large ships: at their real top speeds Ark Royal, Essex, Midway and Forrestal would need 1.4 to 1.6 times their real power (case `power`). The wave drag table in WaterFigures.cs is an estimate for stubby hulls; it needs about half at these speeds.
- `WaterHull.Measure` makes a small array on each call, which is garbage for KSP to collect; avoid it before ships use it.

Sources: Wikipedia's pages on the ships, read through a tool that answers questions about a page. Marked ESTIMATE in the code: everything else.
