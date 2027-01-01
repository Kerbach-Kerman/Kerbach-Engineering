# One-part ship in KSP, 31 December 2026
The three tests of `toolkit/plugin/qa/run_naval.cfg` with the trial hull of `toolkit/plugin/shiptest`. KSP 1.12.5, BDArmory Plus 1.13.1.0. Two lines of the code were corrected first (the commit before this one).

report.json is the test plugin's own report, log_excerpt.txt the lines of KSP.log about the ship, and the pictures are cut out around her.

| Test | Result |
|---|---|
| ship floats | failed on one point: lies 1.35 m too deep |
| ship deck | passed |
| ship hits | passed |
