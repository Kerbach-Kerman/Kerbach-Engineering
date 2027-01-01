# Ship trials in KSP, 31 December 2026
One build of all four trials from commit 1bccc11 (propulsion, stability, hangar, fire). KSP 1.12.5, BDArmory Plus 1.13.1.0, at full game speed: 100 pictures a second in all measured phases.

The `*_report.json` files are the test plugin's own reports; the pictures are cut out around the ship.

| Trial | Result |
|---|---|
| Propulsion | passed, 7 of 7: 250 m 16.76 m/s (16.8 outside KSP), 330 m 16.45 (16.5); floats unchanged |
| Stability | passed, 2 of 2: metacentric height within 0.01 m of her shape's; lean in the turn within 0.3 degrees of the simulation |
| Hangar | failed: the parked Spitfire slid 30.2 m while the ship worked up to 16.1 m/s, so going below was not reached |
| Fire | failed: two dropped bombs did not burst (the test's fault), the two on deck counted as 1 kg of TNT |
