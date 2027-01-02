---
name: kerbach-designer-window
description: Use when making or changing a part of the Kerbach Engineering KSP mod that the player designs in a window, such as a ship, hull, engine, gun, turret or tank, or when adding tabs, options, presets or research locks to one.
---
# Building a designer window

One base part, one window: a clickable drawing, a tab for each component, live figures, real examples as presets. The window's code knows no family of parts. You write the family; you don't write another window.

## Read first
- `toolkit/plugin/designer/DesignFamily.cs`: everything a family must tell the window (short).
- The closest finished family:

| Yours is | Copy from | Guide |
| --- | --- | --- |
| Several parts that belong together (hull, turrets) | `plugin/tankdesign`, `plugin/tankpart` | `guide/tanks.md` |
| One part with moving pieces | `plugin/engines` | "THE ENGINE DESIGNER" in `guide/propellers.md` |
| One part of several kinds (carrier, destroyer, submarine) | `plugin/shipdesign`, `plugin/shippart` | `guide/ships.md` |
| A weapon | `plugin/gundesign`, `plugin/gunpart` | `guide/guns.md` |

Paths are under `toolkit/`. For tags, costs, checks and pushing use the skill `kerbach-build-part`.

## Order of work
Do these in order. Each step is cheap to correct before the next one.
1. **Scope page** in `docs/research/`: parts, tabs, options, rules, figures with sources, presets, and a build order whose first step is small. `tank-designer-scope.md` is the example. Get the person's yes.
2. **Trials in KSP** of whatever nobody has proven yet, with crude boxes. The tanks needed two (armor by side, own tracks) before anything else was worth building. Example: `plugin/tanktest/README.md`.
3. **Rules**, plain C# without KSP: the design is one line of text such as `banks:2 per:9`; `Tidy()` makes any design possible; `Figures()` works out weight, cost, performance. All numbers stand together in one class.
4. **Shapes**: choices to meshes, joints and convex collision shapes (`designer/MeshKit.cs`).
5. **Picture sheet** rendered outside KSP, presets beside a real part. Show it to the person BEFORE the first install; looks get changed most.
6. **Family file** (tabs, rows, drawing, dials, presets, warnings) and **glue file** (ties the window to the part, undo, saved presets). See `TankFamily.cs` and `TankDesigner.cs`. Give the window an id and a name of its own.
7. **Parts**: a .cfg with empty named meshes that the plugin fills, and the hidden option parts for research.
8. **Tests without KSP**: `tests/` that build many random designs, press every button and draw the window. Copy `tankdesign/tests/window.sh`.
9. **KSP test** with the skill `kerbach-ksp-test`, then the guide page.

## What the window must do
- Layout from top to bottom: title bar; Ready-made or Design your own; drawing with side and front view; one tab per component; that tab's choices; dials with figures and what the last change did; undo and save as preset. The owner has approved this layout, so keep it.
- The drawing is made from the choices. Clicking a piece opens its tab. Labels name the piece.
- Few options: buttons. A measure: a slider with its result beside it. More than about eight options: a list with search, era and country.
- An impossible choice is greyed out and says why. A design with faults lists them, each with a way to put it right (`Troubles`).
- Presets are real vehicles or machines with real figures. Formulas are for made-up designs, and a test compares them with the presets.
- Texts are short and use the plain words of the trade.
- One drag is one undo step. Symmetry twins follow.
- The look comes from `plugin/ui` (`WindowStyle`, `Scaled`, `Resize`, `PartsList`); how to use it is in `toolkit/README.md`, "The look of all windows". Never call `UnityEngine.GUI` directly.

## Research locks (Kerbals of Iron)
The strategy mod Kerbals of Iron unlocks options by research, so every designer supports it from the start:
- Each option that research can unlock gets a hidden part with a fixed name, `kerbachOption_<word>`, with an era tag. Name it in the family's `Option.part`. `toolkit/designer_parts.py` shows how they are written.
- `designer/Research.cs` decides what is locked. Use it as it is. A sandbox save locks nothing, except in a Kerbals of Iron campaign.
- Save the figures that a campaign may limit (options used, power, caliber) as plain fields of the module, because the strategy mod reads craft files and can't work them out.
- Which option belongs to which era is a guess until the owner confirms it. Say so.

## Traps already paid for
- A saved value must not contain `=`; that is why designs use `:`.
- Build a mesh per copy of the part, never on the prefab. Switch unused ones off, or Ferram and KSP's drag still count them.
- A convex collision shape takes 255 faces at most.
- A .mu file finds its textures only in its own folder.
- KSP works out some values only at load (an engine's fuel flow, how low a craft reaches at launch). Set them again after a change.
- Never put "armor" in a part's name: BDArmory takes it for a plain plate.
- BDArmory knows one armor thickness a part. For armor by side see `TankPlates.cs`.
- Two plugins that both contain the same `PartModule` class clash, because KSP finds modules by class name. Helper classes may be compiled into several plugins; modules live in exactly one.
- With KSPCommunityFixes a plugin must store the craft BEFORE a change for undo: use `plugin/undo/UndoStep.cs`.
- Passing tests outside KSP proves nothing about axes in KSP. The first tank's belts stood on end while all numbers were right. Look at pictures from the game.
