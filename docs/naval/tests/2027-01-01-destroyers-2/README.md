# Destroyers, second run in KSP: 2 of 2 passed

Commit `9c41adf`, list `toolkit/plugin/qa/run_destroyers_again.cfg`, 2027-01-01 7:25 PM Pacific, 5.4 minutes. Closes what the first run left open.

**Bombs and fire on the Fletcher** (3,700 hit points)
- First bomb: recognized, counted once, 285 hit points, fire 0.05. The fire took another 14 and was out within 60 s (at 30 times speed); BDArmory's bar followed exactly.
- With 3 % left (111) and full fire she burnt out after 15 s. 90 s later the part was still there, engines at 0 %. BDArmory shows 1 % then, which is the floor set in the code.
- Second bomb, on the burnt-out wreck: recognized, counted once, the part stays.

**Four destroyers in the hangar:** built in 47 to 72 ms, saved and loaded alike, 101 pictures a second with the window open.

**Seen in the pictures** (`sheet.jpg`: V class, Fubuki, Le Fantasque, Fletcher, then the Fletcher before and after burning out; `window_fletcher.jpg`)
- Nothing loose, missing or floating. KSP's welcome message is gone. The sterns are outside the picture.
- At sea she lies level in both. The smoke in the second is over the place of the last bomb, 4 s after it burst.
- The window shows the destroyer's own tabs, drawing and figures, weight and price as in the report.

**Small things:** see the review on pull request 13.
