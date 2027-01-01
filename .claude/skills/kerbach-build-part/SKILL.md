---
name: kerbach-build-part
description: Use when adding, changing, painting, tagging, pricing or publishing any part of the Kerbach Engineering KSP mod, or before pushing to its GitHub repository.
---
# Building a Kerbach Engineering part

The repository holds the mod (`GameData/KerbachEngineering`) and everything that builds it (`toolkit/`). Parts are made by scripts, so a change is made in the script and the part is built again.

## Read first
1. `toolkit/README.md`: the section "For every part".
2. The ONE page its table names for your kind of part, in `toolkit/guide/`. Something that swims: also `toolkit/plugin/water/README.md`.

Those pages are the current truth; if this skill disagrees with them, follow them. Don't read the other pages: they are long.

## One base part, or a new part?
Nearly every new family is ONE base part with a window in which the player mixes options, plus real examples as presets. For such a family use the skill `kerbach-designer-window`. Hand-build a single part only for things that stay fixed, such as a cockpit or a bomb.

## Setup
- `pip install bpy numpy pillow` (the guide names the Blender and Python versions that work).
- `git clone https://github.com/taniwha/io_object_mu` outside the repository, then link it as `toolkit/io_object_mu` (git ignores it).
- Plugins: Mono's `mcs`, and the folder `KSP_x64_Data/Managed` from a KSP 1.12.5 install. Some also need the .dll files of BDArmory Plus and Harmony; each `build.sh` says so in its first lines. Never commit any of those libraries.

## Steps
1. Find real figures: size, weight, power, rate of fire. Note the source, and mark every guess as an estimate, in the script and to the person.
2. Copy the closest existing script and change its measurements. Share one adjustable model within a family.
3. Render a preview (the guide page names the script) and LOOK at it. Show the person a picture sheet before the first install: looks get changed most.
4. Give the part a line in `PARTS` of `toolkit/strategy_tags.py`, then run `python3 toolkit/strategy_tags.py GameData/KerbachEngineering toolkit`. (`kerbachTest_three50` is a test part; its message is normal.)
5. Run the checks below.
6. Install in KSP, restart KSP, test (skill `kerbach-ksp-test`). Without KSP, leave this out and ask for the test as `docs/PRIMER.md` says under "Without KSP or local files".
7. Write what you learned on the guide page of the part type, replacing old text instead of adding to it.
8. Run `python3 toolkit/parts_list.py` (it rewrites the list in README.md), commit, push your branch, open the pull request.

## Checks before an install
| Command | Finds |
| --- | --- |
| `python3 toolkit/check_textures.py GameData/KerbachEngineering [part ...]` | parts that would show black or unpainted |
| `python3 toolkit/strategy_tags.py GameData/KerbachEngineering toolkit` | parts without tags |
| `python3 toolkit/parts_list.py --check` | an out-of-date parts list |
| the `check_*.py` and `tests/` that the guide page names | faults of that kind of part |

## Rules for every part
- **Names are forever.** Never rename or remove a finished part or move its attachment points: saved craft and the strategy mod Kerbals of Iron refer to them. Names start with `kerbach`. KSP shows `_` in a part name as `.` in code.
- **Tags:** one era (`ke_ww1`, `ke_interwar`, `ke_ww2early`, `ke_ww2late`, `ke_postwar`), the country if there is one, one role. The allowed words stand at the top of `strategy_tags.py`. A NEW role word is a decision for the mod's owner, because Kerbals of Iron must know it too; it also needs `Type` in `toolkit/plugin/catalog/Catalog.cs`.
- **Cost** in proportion to its neighbours; the yardsticks are under "Costs" in `toolkit/README.md`.
- `manufacturer = Kerbach Engineering`, spelled exactly so.
- Real size, weight, power and fuel use, not scaled to Kerbin.
- Base color is KSP's own off-white. Textures must keep their real scale when a slider changes the size.
- Few triangles: paint small details on the texture.
- Works with BDArmory Plus, Ferram Aerospace and TweakScale Rescaled. Recoloring goes through Textures Unlimited and Module Manager.
- Everything shipped must be allowed under CC BY-NC-SA 4.0. Credits for sounds go in `GameData/KerbachEngineering/Sounds/CREDITS.txt`.

## Installing
Copy the changed files into `<KSP>/GameData/KerbachEngineering`, keeping a copy of the old ones. Replace a .dll only while KSP is closed: KSP reads it while running and breaks. Compare the installed files with yours afterwards, then restart KSP.

## Sharing the repository
Several people and several Claude sessions push here.
- Start each job from a fresh `origin/main`, on a branch of your own. Commit small, finished steps. Finish with a pull request, unless the repository's owner has told you to put work on main directly.
- Before changing a file, look at the open pull requests and the recent commits on main for the same file. If someone is working on it, tell the person you work for before you go on.
- Before every push: `git fetch origin main && git merge origin/main`, run the affected checks again, then push. If the push is refused, repeat. Never force-push, and never settle a conflict by dropping the other side.
- **Shared code** changes other people's parts: `toolkit/plugin/{designer,ui,catalog,undo,water}`, `toolkit/skin_paint.py`, and `toolkit/strategy_tags.py` beyond the lines for your own parts. Keep such a change small, give it a pull request of its own, and rebuild EVERY plugin whose `build.sh` compiles that file.
- **A conflict in a .dll** can't be merged. Merge the source, build it again, commit the new .dll.
- **A conflict in the parts list in README.md:** take either side and run `parts_list.py` again. In `strategy_tags.py` keep both sides' lines.
- The repository is PUBLIC, every branch of it. Keep out: reference photos and drawings, pictures that contain them, names and e-mail addresses, paths with a user name in them, keys. Commit with a GitHub noreply address.
