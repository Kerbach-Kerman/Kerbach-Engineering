# Build guide
This file holds what every part needs. Then read ONLY the page for the kind of part you are building:

| Building | Read |
| --- | --- |
| Jet or rocket engine | [guide/jets.md](guide/jets.md) |
| Propeller engine or turboprop | [guide/propellers.md](guide/propellers.md) |
| Fighter or other small cockpit, or a cowl that fits it | [guide/cockpits.md](guide/cockpits.md) |
| Medium or heavy bomber cockpit | [guide/bombers.md](guide/bombers.md) |
| Kerbals and uniforms seen in a cockpit | [guide/kerbals.md](guide/kerbals.md) |
| Gun, turret, gun mount, ammo box | [guide/guns.md](guide/guns.md) |
| Bomb, rocket, torpedo, guided weapon, radar, explosion | [guide/stores.md](guide/stores.md) |
| Procedural part | [guide/procedural.md](guide/procedural.md), then [plugin/shapes/README.md](plugin/shapes/README.md) |
| Engine sound | [guide/sounds.md](guide/sounds.md) |
| Paint choices, skins | [guide/skins.md](guide/skins.md) |

New notes go on the page of their part type, not here. Script paths on every page are relative to toolkit/.

## Medium and heavy cockpits
Moved to [guide/bombers.md](guide/bombers.md), word for word. If a merge conflicts here, keep this pointer and put your lines on that page.

## For every part
Setup: pip install bpy numpy pillow (built with Blender 5.3.1, Python 3.13)
1. python paint_sheet.py OUT   -> shared texture sheet (once for all engines)
2. python jumo004.py OUT       -> jumo004.mu (new engine: copy this file, change the measurements)
3. python preview.py OUT/x.mu OUT x.jpg -> picture of the exported file, bare on top, cowled below
Variants: put always-visible parts in Core, uncowled parts in Bare, cowl in Cowl; the .cfg toggles them.
Surface attach is Unity +Z = Blender +Y = angle 90 (node_attach = 0,0,r, 0,0,-1, as in the stock pre-cooler; that is the model; every engine is turned in its .cfg, see "Which way is up" below).
io_object_mu is the .mu add-on by Bill Currie (taniwha), GPL.
Colours: painted panels use the 'paint' band (KSP off-white), so they follow the Main recolor. steel/alu = Second, cast = Detail.
paint_sheet.py also writes the recolor mask, metal map and KerbachEngineering_Recolor.cfg, which covers every part named kerbach_* with objects Core/Bare/Cowl, except the guns.
Mod: Kerbach Engineering. OUT is GameData/KerbachEngineering/Parts; part names are kerbach_<engine>. All engines ship in one KerbachEngineering.zip.
ne20.py has arc() for curved tanks. preview.py frames any engine length.
hull(parent, name, profile or points, L): convex attachment/collision surfaces, children of Core/Bare/Cowl. List their names in the .cfg variants too. Mesh.loft() skins shapes that are not round.
White is sampled from KSP wiki pictures of the Mk1/Mk2/Mk3 fuselages: neutral with a hint of blue.
NOT IN THIS REPOSITORY: io_object_mu (third-party, GPL). Get it from https://github.com/taniwha/io_object_mu and put the io_object_mu folder next to these scripts.
node agency.js GameData/KerbachEngineering [preview.png] (needs Playwright) -> Flags/kerbach.png (full logo), Flags/kerbach_k.png (winged K) and Agencies/: the manufacturer entry (AGENT) and logos for the part catalog. Every part needs manufacturer = Kerbach Engineering, spelled the same. Guns keep category = none plus bdacategory: BDArmory Plus gives such parts a category of its own at startup.
RacingSansOne-Regular.ttf and Michroma-Regular.ttf: lettering of the logo, SIL Open Font License (*-OFL.txt).
plugin/catalog/ -> GameData/KerbachEngineering/Plugins/KerbachPartsTab.dll: the Kerbach Engineering section of the editor's part list, with a button for each era, plus one tab with every part among the stock tabs. FilterWindow.cs is the window beside the list that narrows it by type and country. Catalog.cs decides where a part goes, only from its ke_ tags, so a new part that went through strategy_tags.py needs nothing extra; parts without a country, and ammo boxes, show in every era from their own on. A new role word or a new kind of engine: `Type` in Catalog.cs. Catalog.cs and Choices.cs (the rows of buttons) are also compiled into KerbachGuns.dll, whose gun mount window sorts by the same eras, types and countries, into KerbachShapes.dll and into KerbachEngines.dll: after changing either file, build and install all four plugins. A type without any part gets no button. Artillery and Anti-aircraft guns wait like that: give such a gun its line in PARTS and in KINDS of strategy_tags.py ('artillery' or 'antiair'). The buttons' pictures (Agencies/era_*.png, kerbach_tab.png) come from agency.js. Build: `plugin/catalog/build.sh MANAGED OUTDIR` (sorts the real parts as a test first). It doesn't need BDArmory.
Strategy mod tags: `strategy_tags.py GameData/KerbachEngineering toolkit` puts the fixed words ke_<era> ke_<country> ke_<role> at the end of every part's tags line, from its PARTS table, and lists parts that are missing. The scripts that write a .cfg call its tagged(), which stops with a message if the part has no line in PARTS, so add a new part there first. Never rename a part. Engine .cfg files in toolkit/ are written by hand: run the script after adding one.
Costs: the engines are the yardstick (a piston engine is about 0.37 per hp + 70, a Merlin 560). Fixed guns up to 37 mm run from 60 (WWI) to 550 (M4); from 40 mm up about 70 * kg^0.45, 650 to 1850. Crewed turret = its guns + about 1.2 per kg of the rest + 100, rounded. Bombs come from the formula in bombs.py, torpedoes 600 to 800. A new part should fit in between its neighbours: the strategy mod may use cost for build points.
Which way is up: every engine is MODELLED with its top at Unity +Z, but KSP's cockpits have their roof at -Z, and KSP puts a new part on a node without turning it, so engines used to come in upside down. The .cfg of every engine (propellers, jets, rocket) therefore turns the model: `rotation = 0, 180, 0` in its MODEL block. Everything else in that .cfg is after the turn: a node that the model has at z = -0.12 is written as 0.12, a surface point on top is `0, y, -r, 0, 0, 1` (like the stock Goliath), and KerbachFittedCowl has belly = 0, 0, 1. The scripts, .mu files and paint stay as they were. A new engine of any kind needs the same. `python check_upright.py PARTS` checks all engine and cockpit pairs.
End-of-day check: `python3 toolkit/check_github.py SHARED [PC_LIST.json]` compares GitHub main with the mod zip, pc-sync, the toolkit zip, unmerged branches and, if its file list is given, the PC folder. It only reads.
drawing_overlays/: the scripts that laid each cockpit and engine over its real drawing. The drawings themselves are not in the repository, and the paths inside are those of the machine they ran on.
Before installing any part: `check_textures.py GameData/KerbachEngineering [part names ...]` finds parts that would show black or unpainted (missing, broken or black pictures, unknown texture sets, wrong meshes, colors such as 1,1,1,1 that Textures Unlimited reads as black). About a minute for all parts.
Automatic tests inside KSP (KerbachQA.dll, not part of the mod): plugin/qa, see its README.md.
The look of all windows (instrument panel; User's choice of three): plugin/ui/WindowStyle.cs, compiled into KerbachShapes.dll, KerbachGuns.dll, KerbachEngines.dll and KerbachPartsTab.dll by their build.sh, so rebuild all four after a change. A new window: add `"$HERE"/../ui/*.cs` and UnityEngine.TextRenderingModule to its build, set `GUI.skin = WindowStyle.Skin;` before GUI.Window, give GUI.Window the title "" and call `WindowStyle.Header("Title");` first in the window, keep the top 30 pixels for the title bar with its buttons at the right, and use `WindowStyle.Picture` for a button with a drawing and `WindowStyle.Row` for a large list entry. Resizing: plugin/ui/Resize.cs, which GUI.Window and GUI.DragWindow call by themselves; end every window with GUI.DragWindow, keep its lower right 18 units free, and use Resize.Keep and Resize.Over in its Draw. Place: call PartsList.Beside in the window's Open, so that it opens beside the part list. Size: plugin/ui/Scaled.cs makes GUI, Event and Screen count in units (one pixel on a screen 1080 pixels high), so write positions for 1080 and never call UnityEngine.GUI directly; a GUI method that is missing there has to be added there. Fonts: KSP cannot load a .ttf (new Font(path) gives an empty font without an error, seen in KSP 2026-12-28), so titles are drawn from UI/title.png and title2.png (Racing Sans One, Open Font License; `title_letters.py`) and other text uses the first font of a short list that the computer has (Windows: Bahnschrift).
Front page (README.md of the repository): after adding or renaming a part run `python3 toolkit/parts_list.py`, which rewrites the list of all parts from the .cfg files, and commit README.md; `--check` only says whether it is current. On a merge conflict in the list take either side and run it again.
Its pictures: `showcase/render.sh WORK [picture...]` renders them into docs/showcase. showcase/parts.py has one short function per group picture (add a part to a row there), showcase/kit.py loads and skins any part, pairs an engine with its cockpit and sets light, camera and background, showcase/Aircraft.cs builds the fighter with the plugin's own code. drawing_overlays/unity_stub.cs stands in for Unity's library there; the bay and gear tests pass with it too.
