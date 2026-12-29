# Craft files written by a script

Three samples: the Spitfire IX (`Spitfire.cs`; flown, flies well), the twin-engined Beaufighter TF Mk X with torpedo, rockets and cannons (`Beaufighter.cs`; not flown in KSP yet) and the four-engined Lancaster B.I with a bomb bay and turrets (`Lancaster.cs`; not flown yet either). Copy `Lancaster.cs` for a bomber or for nacelles of our own, `Beaufighter.cs` for engines whose look has a nacelle.

1. `Craft.cs` places parts with the plugin's own geometry code; `Spitfire.cs` holds the aircraft's sizes. From `toolkit/`, with Mono and a stand-in `UnityEngine.CoreModule.dll` in `$W`:
   `mcs -optimize+ -r:$W/UnityEngine.CoreModule.dll -out:$W/spitfire.exe plugin/shapes/{ShapeBuilder,BayBuilder,EndDoorBuilder,CowlFit,Airfoil,WingBuilder,ControlBuilder,GearShape,GearPresets}.cs craft/Craft.cs craft/Spitfire.cs`, then `mono $W/spitfire.exe $W/cockpit.txt $W/spitfire.json` (`cockpit.txt`: the outline of the cockpit's rear end, from `faces.py`; `Lancaster.cs` wants the engine's cowl as a second file, in front of the output).
   The stand-in: `mcs -target:library -out:$W/UnityEngine.CoreModule.dll drawing_overlays/unity_stub.cs`. KSP's own `UnityEngine.CoreModule.dll` and `UnityEngine.SharedInternalsModule.dll` side by side do as well as a stand-in. `cockpit.txt`: every triangle corner of the cockpit's Skin mesh, one `x y z` a line, Unity axes (y forward, z to the belly).
2. `balance.py layout.json`: rough weight, balance and lift.
3. `look.py layout.json OUTDIR [folded] [open]` (io_object_mu on PYTHONPATH, 25 s): shaded views from four sides with the real models of engines and weapons, `folded` with the wheels up, `open` with the bay doors open, and how far each rocket, bomb and torpedo is off the skin. Lay the views (60 px a metre) over the drawing at the same scale; never commit that sheet.
4. `craft.py layout.json "Name" out.craft ["description"]` writes the file.

5. `ready_shapes.py CRAFTFOLDER` puts wings, tails and fuselage sections of the craft files into the "Ready-made" list of the Shape windows; add the new aircraft to its table first.

What a craft file needs: positions and turns of every part in the hangar and against its parent; `mir = 1,1,-1` for a left wing, whose z axis is turned over, and `1,1,1` for left control surfaces and gear, whose x axis is. Only fields that differ from the .cfg are written; KSP finds modules by name and logs a harmless index warning.

Flaps: KSP sets `mirrorDeploy` on the left one, which is right for a part turned by half a turn. Ours is not, so left and right would go opposite ways; the script sets `partDeployInvert` on the left flap (KSP shows no button for it). The plugin now does the same (`SameWay` in ProceduralControl.cs).


## Parts with their own model (engines, guns, rockets, ammo)

- `Craft.Own(id, part, parent, frame, pair, weight, look)` places them; look is the VARIANT's `name`, not its shown name. Add a new kind to the tables at the top of `craft.py`: `SURFACE` and `PLACE` (its node_attach in that look), `NODES`, `RESOURCES`, `ENGINES`. The key of `SURFACE` is what follows the last `_` of the part's name.
- A part's own axes: engines and cockpits y forward, z to the belly; guns z BACK, y up (`new Frame(at, up, -forward)`); rockets and torpedoes z forward, y up; ammo boxes stand on their origin, y up, 0.42 m long along z.
- Fuel: the numbers after `pair` in `Craft.Wing` are the tank's reach and how full it is. The tank's room is computed as the plugin does. A thick bomber wing holds far more than the real aircraft did: choose the reach by the real litres, and fill it for the flight wanted.
- `Set("part", "autostrut", "Root")` on a wing, "Grandparent" on an engine: a second hold against bending. The wing hangs on the fuselage, not on the cockpit, because a strut to the root does nothing for a part that already hangs on it.

## Lessons for a multi-engined aircraft

- Measure first: scale the drawing by the real span, then lay a grid in the cockpit's metres over side, plan and front view (nose tip = the cockpit's front end). One pass was enough.
- One wing part from root to tip with a bend (last argument of `Craft.Rib` is the height) is stiffer than two; no control surface may cross the bend.
- Our cockpits and tails are light, so the centre of mass comes out far ahead: 126 cm ahead of the centre of lift here, 53 cm on the Spitfire. Against it: ammo behind the wing, torpedo as far back as looks right, 28 degrees of elevator, tailplane 1.5 degrees nose down. Look at "pitches to": 1 to 2 degrees.
- Wheels that fold back into a nacelle: the gear's dark plate is flat and the nacelle's tail is not, so tilt the gear's `up` a little and shorten the tire until the folded wheel stays under the nacelle's top (look from above with `folded`). Some of the plate still stands out under the tail.
- Put the main wheels ahead of the centre of mass by 0.8 to 1 m, and check the propeller and the torpedo's tail against the ground line.

## Lessons for a bomber (Lancaster)

- The bay is not the whole fuselage: `Craft.Split` cuts the outline at the floor level, a solid deck above carries cockpit, wing and rear, and the bay hangs under it (`Craft.Hung`). So the bombs hang just above the doors, as in the real aircraft, and no end cap faces a hollow neighbour. `keepRearCap` and `keepFrontCap` are set anyway.
- KSP's bay looks for its cargo within 2.5 m of its middle (`lookupRadius` in the .cfg, the same for every length). In a 6 m bay every bomb must reach into that ball, or it may count as outside. From the .cfg only, not seen in KSP.
- Nacelles are fuselage parts hung on the wing, the engine sits on their front node with its short cowl, and `Craft.Fit` bends the cowl to the nacelle as the Match button would. The nacelle's top must stay inside the wing behind the leading edge.
- Turrets: y up, guns along -z. On a surface they need no node; the nose one uses the cockpit's `turret` node.
- With twin fins the parent of a pair may be a pair: `Craft.Wing` finds "tailplane right" and "tailplane left" by itself.

samples/: the finished .craft files (Spitfire IX, Beaufighter TF Mk X, Lancaster B.I).
