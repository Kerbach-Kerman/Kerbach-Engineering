# KerbachQA: automatic tests inside KSP

Not part of the mod. Never put it in a release: it lives in GameData/KerbachQA, not GameData/KerbachEngineering.

- Start: `Run QA test.bat` beside KSP_x64.exe. It starts KSP with `-kerbachqa`; without that argument the plugin removes itself at once.
- What it does: waits for the main menu, makes its own sandbox save `saves/KerbachQA` (refuses if a save of that name exists that it did not make), opens the SPH, runs the tests in `KerbachQA/run.cfg`, writes the report, closes KSP.
- Report: `KerbachQA/reports/<date_time>/report.json` and pictures. It is rewritten after every step. `state` is "running" if KSP crashed or was closed by hand, "finished" at a normal end.
- Clean-up (User's wish): when a run starts, the pictures, craft and KSP thumbnails of earlier runs are deleted; their report.json stays. Copy a picture elsewhere if it is needed later.
- Tests, each a TEST node with `type`. A test starts from a fresh save. `type = parts` puts each part that matches `part` (with *) alone in the SPH and takes pictures: one sheet per part, a row per look, a column per paint. It reports parts that don't load, meshes without a texture, black or empty pictures and errors in the log.
  `type = stand` puts single parts or a copy of a craft on the runway and watches for jumps, tilt, drift, lost parts and power (it switches a radar on). `type = engines` holds each engine in place, keeps its propellants full and compares its thrust with the .cfg in every mode; with `pair = nose, engine` the air comes from the intakes alone. `type = windows` opens the mod's own windows in the hangar (`open = part, class`) and takes a picture of the screen.
- `run_parts.cfg` and `run_runway.cfg` are ready-made runs: install one as KerbachQA/run.cfg.

Files: Runner.cs (start, time limits, closing), Scenes.cs (save and scenes), Tests.cs and FlightTests.cs (the tests; a new kind is one case and one coroutine), Photo.cs (pictures), Report.cs (report.json and the log).

Build: `build.sh MANAGED OUTDIR`. Install: KerbachQA.dll to GameData/KerbachQA/Plugins (never while KSP runs), run.cfg to KerbachQA, the .bat beside KSP_x64.exe.
