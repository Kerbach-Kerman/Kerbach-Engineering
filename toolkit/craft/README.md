# Craft files written by a script

One sample so far: the Spitfire IX (`Spitfire.cs`). Not flown in KSP yet.

1. `Craft.cs` places parts with the plugin's own geometry code; `Spitfire.cs` holds the aircraft's sizes. From `toolkit/`, with Mono and a stand-in `UnityEngine.CoreModule.dll` in `$W`:
   `mcs -optimize+ -r:$W/UnityEngine.CoreModule.dll -out:$W/spitfire.exe plugin/shapes/{ShapeBuilder,BayBuilder,EndDoorBuilder,CowlFit,Airfoil,WingBuilder,ControlBuilder,GearShape,GearPresets}.cs craft/Craft.cs craft/Spitfire.cs`, then `mono $W/spitfire.exe $W/cockpit.txt $W/spitfire.json` (`cockpit.txt`: the outline of the cockpit's rear end).
2. `balance.py`: rough weight, balance and lift.
3. `craft.py layout.json "Name" out.craft` writes the file.

What a craft file needs: positions and turns of every part in the hangar and against its parent; `mir = 1,1,-1` for a left wing, whose z axis is turned over, and `1,1,1` for left control surfaces and gear, whose x axis is. Only fields that differ from the .cfg are written; KSP finds modules by name and logs a harmless index warning.

Flaps: KSP sets `mirrorDeploy` on the left one, which is right for a part turned by half a turn. Ours is not, so left and right would go opposite ways; the script sets `partDeployInvert` on the left flap (KSP shows no button for it). The plugin now does the same (`SameWay` in ProceduralControl.cs).
