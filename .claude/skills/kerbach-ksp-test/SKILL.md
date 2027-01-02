---
name: kerbach-ksp-test
description: Use when a Kerbach Engineering part or plugin has to be checked inside KSP, when preparing, starting or reading an automatic KerbachQA run, or when setting up those tests on a new PC.
---
# Running an automatic KSP test

KerbachQA is a test plugin. It starts KSP, runs a list of tests, writes a report with pictures and closes KSP again. It is not part of the mod and never goes into a release.

Test types, their settings and known traps: `toolkit/plugin/qa/README.md`. Search it for your test type instead of reading it all.

`<KSP>` below is the folder that holds `KSP_x64.exe`. It differs on every PC, so ask once and remember it in your own notes, not in the repository.

## What you need
No PC with KSP on your side? Write the test and its list, then hand them over as `docs/PRIMER.md` says under "Without KSP or local files". The rest of this page is for the side that runs it.

- A way to run programs on the PC with KSP: Claude Code on that PC, or a cloud session connected to it. Without one, prepare the files and let the person start the test.
- KSP 1.12.5 with the mod, Module Manager, BDArmory Plus and Textures Unlimited. Check the installed versions before blaming a part for a missing texture or weapon.
- Mono's `mcs` for building. `build.sh` files are shell scripts: run them on Linux or macOS, in WSL or in a cloud session.

## Set up a PC once
1. Get the folder `<KSP>/KSP_x64_Data/Managed` to where you build. Never commit it.
2. `sh toolkit/plugin/qa/build.sh MANAGED OUT` makes `KerbachQA.dll`.
3. Install, with KSP closed:

| File | Goes to |
| --- | --- |
| `KerbachQA.dll` | `<KSP>/GameData/KerbachQA/Plugins/` |
| `toolkit/plugin/qa/Run QA test.bat` | `<KSP>/` |
| your test list, renamed `run.cfg` | `<KSP>/KerbachQA/` |

Without the .bat's `-kerbachqa` argument the plugin removes itself at once, so normal play is not affected.

## One run
1. **Write the list.** One TEST node per check, copied from a `run_*.cfg` in `toolkit/plugin/qa`. Only what is new, changed or failed last time. Keep a list for your own work in the repository, such as `run_naval.cfg`, so two people don't overwrite each other's `run_next.cfg`. On the PC it is always the one `run.cfg`.
2. **A new kind of check** is one case in `Tests.cs` and one coroutine in a file of its own, plus a line in the README.
3. **Is KSP running?** `tasklist /FI "IMAGENAME eq KSP_x64.exe"`. If it is, stop and say so. Never close a KSP that the person opened.
4. **Install** the mod's changed files, the test plugin and `run.cfg`. Compare them with yours afterwards.
5. **Ask before starting**, unless the person has already said that you may start runs: a run takes over the screen for minutes.
6. **Start once**, in PowerShell: `Start-Process -FilePath ".\Run QA test.bat" -WorkingDirectory "<KSP>"`. Look every 30 s until the process is gone.
7. **Read** the newest `<KSP>/KerbachQA/reports/<date_time>/report.json`. `state` = `finished` is a normal end; `running` after KSP has gone means that it crashed or was closed by hand. Then search `<KSP>/KSP.log` for `Exploded!!` and exceptions: a test that lost its part fails later with a misleading message.
8. **Look at the pictures**, on one sheet: `python3 toolkit/plugin/qa/look.py <run folder> --good <folder of good pictures>` leaves out what hasn't changed (README, "Looking at the pictures"). Most faults were found there, not by a number. A part can pass every number and look plainly wrong.
9. **Copy** pictures you want to keep: the next run deletes them.

## Whose fault is it?
| Seen | Likely |
| --- | --- |
| Exception inside KerbachQA, or a new test fails for every part alike | the test: read the code it calls, correct it, run it again |
| One part fails, others pass; or it shows in a picture | the part |
| The same test of yours fails twice | stop guessing: read KSP's code (`ilspycmd`, see the README), or hand the check to the person |

## Report
First whether anything stops the person from playing, then faults, then passes in short. Say what is proven and what is a guess. A pass is the machine's word: how something looks, sounds and handles is for a person to judge.

## Rules
- Never save over the person's craft; tests work on copies.
- Remove test parts from the PC when the results are in.
- Replace a .dll only while KSP is closed.

## Tests on water
KSP launches only from the runway and the pad. `FloatTests.cs` (`type = floats`) is the example: it hangs a craft in the air with `Aloft.Lift`, sets it down on the sea, then checks floating, steering and driving. It is written for a pair of floats under an aircraft; a ship needs a test of its own.
