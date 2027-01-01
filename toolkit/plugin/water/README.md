# Water: floating, planing and drag for any hull

Shared by everything that is to swim. The seaplane floats use it; boats, submarines and swimming tanks are meant to.

| File | What |
|---|---|
| WaterHull.cs | The physics, no calls into the game: a mesh is cut into strips along its length, and `Push` says what the water does to it at a given place, speed and turning. Tonnes, metres, kilonewtons |
| WaterFigures.cs | Every number behind it, with where it comes from. ESTIMATE marks the ones to replace when better data is there |
| ShipFigures.cs | Displacement ships: waves and shape drag after Holtrop and Mennen, steering after Clarke, the thrust of propellers from a power and their jet on the rudder. Used when a hull sets `ship = true` |
| KerbachWater.cs | The part module. Asks an `IWaterHull` on the same part for its hull every physics step and puts the force on the part |
| build.sh | `build.sh MANAGED OUT` makes **KerbachWater.dll**, a plugin of its own. Build it first; KerbachShapes.dll and every ship plugin refer to it |
| tests/ | `run.sh MANAGED`: buoyancy of boxes and wedges against exact values, planing against Savitsky's formula for prismatic hulls; ships against the worked example of Holtrop and Mennen and real carriers |

## To make something swim
1. Give its module `IWaterHull`: `Hull` = `WaterHull.From(vertices, triangles, strips, steps)` from a closed mesh, y forward; `HullFrame` = the transform the mesh hangs on, scale 1; rudder area 0 if there is none.
2. Add `MODULE { name = KerbachWater }` and `buoyancy = 0` to the .cfg. Water inside a hull (a submarine's tanks) is weight: add it to the part's mass.
3. A ship that never planes: `Hull.ship = true`. Its stern stays wet, and its drag is a real ship's. Floats and planing boats leave it off.
4. Its plugin gets `[assembly: KSPAssemblyDependency("KerbachWater", 1, 0)]` and is compiled against KerbachWater.dll. Never compile these sources into a second plugin: KSP would then have two modules of the same name.

## What it has
Buoyancy from the real shape at any angle; planing on a V bottom with a step that runs dry; slamming; friction (ITTC 1957); wave drag at low speed; side drag and lift; damping of bobbing and rolling. A deeply sunk hull makes no waves.
Not in it: waves on the sea, spray, a propeller's look and sound, a wake to see, flooding.

## KSP's own water, and why it is replaced
KSP treats a part as one box from its drag cube: no hull shape, no planing, heavy drag right after touching down. `KerbachWater` leaves that component on, because it tells the vessel it is splashed, makes the splash and breaks what hits too hard, but takes back its lift (`buoyancy = 0`), `rb.drag` and `submergedPortion` in TimingManager's FashionablyLate stage, just before the FlightIntegrator uses them. All other parts of the craft keep KSP's water.

## How good it is
Against Savitsky, 54 cases: lift usually within 21 %, at worst a factor of 1.66. Ships: twelve figures for real carriers between 19 and 34.5 knots, all within 7 % of the real speed at the real power, on average within 1 %. Turning: set so that an Essex turns about in the 700 m at 30 knots given for her; no second ship checked. The US Navy's own figures for loaded ships come out 4 to 5 % too fast. Simulated takeoffs: most drag 22 to 30 % of the weight at 5 to 17 degrees nose up.
