# The tank designer
What it should become: docs/research/tank-designer-scope.md. This page: how the first playable version (step 1 of the build order there) is made. Metres and tonnes; a KSP part has its nose at +y, its right at +x, its roof at -z.

HOW IT WORKS IN THE HANGAR: only the hull stands in the parts list. When it has been put down, the plugin adds turret (or casemate) and two tracks to the craft by way of KSP's own undo (TankAssembly.cs works on the ConfigNode, EditorUndo.Exchange puts it back), and opens the window. Later changes rebuild the parts where they are and move them (KerbachTankHull.Arrange). One drag is one step to undo. "Put missing parts back" in the window does what it says. The hull owns the design; turret and tracks carry a copy.
- toolkit/plugin/tankdesign: TankDesign.cs (rules, taken over from mockup/tank-family.js; tests/rules.sh compares the two on 1,801 designs), ArmorBody.cs (convex bodies cut from plates), TankBuilder.cs (shapes), TankFamily.cs (window: tabs, drawing, presets). tests/tanks.sh draws and checks shapes, tests/window.sh the window.
- toolkit/plugin/tankpart: TankPiece.cs (what all parts share), TankHull.cs, TankTurret.cs, TankTrack.cs with TrackDrive.cs, TankPlates.cs, TankShells.cs, TankAssembly.cs, TankDesigner.cs. build.sh makes KerbachTanks.dll, tests/part.sh drives the five presets, puts a tank together and checks names in BDArmory.
- toolkit/tank_designer_parts.py writes the .mu frames, .cfg, seats and ammunition; tank_skins.py the paint.

RULES
- Axes: everything TankBuilder.Track returns (shapes and places) is in the part's own axes, so TrackBase must not be turned; only the turret's shapes are upright. The first version turned the tracks once too often and all belts stood on end, wheels looked right. The drawings of tests/tanks.sh don't go through the plugin and can't show this; the test plugin measures the belts in the hangar, on the runway and after driving.
- Launch: KSP measures how low a craft reaches before the parts have built their design, on the shapes of the parts list. TankPiece.OnPutToGround tells it the real height; a new kind of tank part that can be lowest needs its own Underside.
- Hull and turret each have their own construction (armk, armt), because real tanks mix them.
- Part names begin with kerbachTankDesign_. kerbachTank_ and kerbachDesign_ belong to paint patches for guns and aircraft. Never "armor" in a name: BDArmory takes such a part for a plain plate.
- Weight and price are shared: turret = walls, gun and mount times 1.16; a track = half of trk; the hull has the rest, less the fuel and shells it holds. What BDArmory adds for armor is taken off again (TankPiece.Extra), because the design counts the plates. Hit points: hull 65 %, turret 35 %, each track 20 % on top.
- Damage by plate: thickness times strength of the construction stands in BDArmory's module while a hit is worked out; BDArmory adds the slope. The plate is found from the direction of the surface and the distance to each plate.
- Shells: each kind is a bullet of its own; the factor of penetration makes BDArmory's figure at the muzzle the window's. One resource for all kinds; the turret counts the kinds itself and changes to the next when one is empty. "Next shell" is in the menu and an action.
- Driving: power from the engine and gearbox, top speed and steepest slope as in the window. Backwards 35 % of that. The tank lets go of the brake above half throttle, or BDArmory's ground pilot stands still. Fuel (petrol as LiquidFuel, .17 units a litre) lasts for the range in the window at top speed.
- Seats are fixed by the .cfg (KSP takes them from there): 2 in the hull, 3 in the turret, whatever the design's crew. One kerbal is enough to drive.
- Paint is one choice for the whole tank, on the hull's menu. The pictures cover 4 m and lie on the faces in metres.

NOT BUILT YET: steps 2 to 5 of the scope's build order; an engine sound; dust; recoloring; wheels that move up and down with the ground (the tank itself does).
