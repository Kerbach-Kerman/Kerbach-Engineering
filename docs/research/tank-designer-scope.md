# Tank designer: scope

30 December 2026, third round after the User's feedback. The window is a mock-up; both trials in KSP (armor by side, own tracks) were passed, only one recheck is open (does a shell that goes through cost hit points), see toolkit/plugin/tanktest/README.md. Picture: previews/designer-tank-window.png. All rules and figures: toolkit/plugin/tankdesign/mockup/tank-family.js (start with lay, need, run, plates, ratio). Background: tank-designers-sprocket-and-cts.md in this folder.

## Parts
Four: hull, turret with its gun, left track, right track. A turretless tank has three. One window designs all of them.

## Window
Same template as the engine, jet and gun designers. The space used is a bar at the top, on every tab. Tabs:
- Hull: length (the tracks follow), upper and lower width, height and front slope, side slope, sponsons, flat or pike nose, side guns.
- Armor: thickness by hand or by ratio, construction, face hardening. Eleven faces, colored by thickness or protection.
- Gun mount / turret: turret (one, two side by side, small ones in front, a small one behind), casemate, open platform; position; shape.
- Gun: caliber from 8 mm, 1 to 4 barrels, barrel and recoil length, muzzle brake, loading, depression, stabilizer.
- Ammo: up to four shells in a table with penetration at 100, 500 and 1000 m.
- Crew: up to 14, by role. Engine: type, power, position, transmission, gearing, fuel. Tracks: suspension, wheels, width; looks and weight only.

Side view with the inside, front view, and a top view with engine and seats.

## Who sits where (lay)
Along the hull, engine, seats and turrets each get a stretch of their own. The position slider runs from 0 to 100 % of what is LEFT for the turret, so a turret can never stand over the engine, and a design stays valid when the hull changes. Side to side works the same way.
- Seat: 55 x 75 cm. A row holds as many as the lower hull is wide; driver on the left.
- Engine in the rear or the middle: seats in front of it. Engine in front: from 142 cm inside width one column of seats fits beside it (left), from 205 cm one on each side; a narrower engine bay makes the engine longer. Whoever finds no seat there sits behind the engine.
- If it does not fit in a row, the hull is too short, by so many centimeters.
Checked with 9,000 random designs, 5,549 of them fitting: no seat, engine or turret shares a spot.

## Several turrets
- Two side by side: same gun, each ring at most (width of the roof) / 2.16.
- Small ones in front (one or two): the main turret is raised until its gun clears their roofs. A small one behind: that one is raised.
- The small turrets' ring follows from their gun (8 to 75 mm) and crew. They use the first shell of the main gun's list in their own caliber.
- For KSP: every turret needs its own turning transforms and its own ModuleWeapon; the raised ring is part of the hull's collider. Small turrets not tried yet.

## Casemate
The hull's own sides go on upward (same side slope). Front: an upright box that can stand anywhere the layout allows (StuG, Ferdinand), or one plate with the hull's upper front (Jagdpanther, SU-100; engine in the rear only). Gun behind a ball mantlet on a floor mount, can be off center; up to 20 degrees to each side.

## Armor by ratio, construction
- Ratios front / sides / rear: even, 50/40/30, 50/30/10, 50/15/10 or own, with one slider for the front and one for the turret against the hull. "Protection" divides by the slope, so sloped plates get thinner. Moving one plate by hand ends the ratio.
- Construction: riveted (10 % weaker, cheap), cast (5 % weaker, rounded), welded. Face hardening goes with each: 10 % stronger up to 80 mm, a third more expensive. Both are guesses.
- Looks: rows of rivets, weld beads, or a mold line with rounded corners. In KSP: painted on the texture along the edges, except rivets, which can be a normal map; no extra triangles.

## Suspension you can see
None, leaf springs, coil bogies, Christie, torsion bars: each has its own linkage in the drawing and a close-up with one wheel on a bump. In KSP the arms and springs must follow each road wheel's travel.

## Taken from the two games
| Taken from | What |
| --- | --- |
| Sprocket, old version | The hull has a volume; engine, gearbox, fuel, ammo and crew use it up |
| Sprocket | Turret ring as the master number; plates by face; faults that name cause and cure |
| Cursed Tank Simulator | A roomy turret speeds up small guns more than large ones; several barrels |
| Left out on purpose | Moving points and faces, posing crew, routing shafts, tier averages, guns that fit anywhere, ground pressure |

## Plates that never clip
The shape set with the sliders is the OUTSIDE. Each plate grows inward from its own face, and every spot of steel belongs to the plate whose face is nearest, measured in that plate's own thickness (distance / thickness). Neighbours therefore meet in one mitre line, however different they are. Thick plates cost room inside; thick turret sides narrow the space above the ring.
The same rule works in 3D with planes instead of lines, as long as each body is convex. So hull (upper and lower) and mount are each convex, and the mount stands on the roof.
Checked with 4,000 random hull sections: the plates and the space inside add up to the outline exactly, no overlap and no gap.

## Turret shapes
One convex body with six sliders: height, front slope, side slope, front width, bustle, rounding. The six shapes (box, six-sided, round, narrow front, cast with bustle, dome) only set those sliders. That keeps one model, one armor rule and one ring rule for all. Not possible this way: a turret with a hollow (shot trap) or lopsided turrets.

## Recoil length
Force = momentum squared / (2 x recoiling mass x length). In the mock-up a short recoil rocks the tank for longer and needs a heavier mount; a long one needs a larger ring and leaves less room to aim down. A muzzle brake takes off a third.
In KSP: BDArmory pushes the craft by recoilReduction, which can follow the length. The rest (ring, aiming down, weight) is the designer's own arithmetic. Barrels that slide back visibly are animation, for later.

## Loading and crew
- Second loader: up to 45 % faster, most with heavy rounds. Several barrels share the loaders.
- Power rammer: heavy rounds a third faster. Drum: a few fast shots, then a long refill. Autoloader: steady, no loaders, but takes space, weight and money, from the 1950s. Clips or belt: up to 57 mm.
- In KSP: rate of fire, RoundsPerMag, ReloadTime and BeltFed exist in BDArmory's gun module, so each kind can work. "Stops when it is hit" needs our own module.
- Room: beside the gun by width (55, 90, 100 cm, then 17 cm a man), in the hull 0.75 cubic metres a man. At most 14.
- Commander, radio operator, second driver, machine gunners and mechanic have the effects named in the window. Only machine gunners and side gun crews are simple in KSP; the others need a module of ours or guard-mode settings, not looked up yet.

## Ammo
Types: AP, APHE, APCBC, APCR, APDS, HEAT, HE. A click sets sensible length, propellant and filler; sliders change them. Loadouts fill the whole table.
Muzzle velocity = 1340 x (1 - e^(-barrel/57)) x sqrt(propellant x 3.5 / shell weight in calibers), within about 9 % of ten real guns from L/21 to L/70, small high-velocity guns such as the 37 mm M6 come out up to 15 % too slow (real figures from memory). In KSP penetration and slowing down must come from BDArmory's own formula, not from the mock-up's.

## Speed
Top speed = the lower of what the gears allow and what the engine can push with one fixed rolling resistance. Engine type changes size, weight, thirst and revs. Tracks change nothing but weight.

## Armor by face: works in KSP
Read in the source of BDArmory Plus 1.13.1.0:
- Each part has one thickness (HitpointTracker.Armor). A hit reads it through ModuleDamageService.GetPartArmor_svc and divides it by the cosine of the angle (ProjectileUtils.CalculateThickness), so slope already works.
- Bullets are worked out in PooledBullet.BulletHitAnalysis, rockets in PooledRocket.HitAnalysis, blast in ProjectileUtils.CalculateExplosiveArmorDamage. All three receive the point that was hit and the direction of the surface.
- Plan: with Harmony, put the thickness of the face that was hit into Armor before such a call, and take back what is left of it afterwards. Each face then wears down on its own.
- maxSupportedArmor in the .cfg lifts the cap that BDArmory works out from the part's size.
- Damage inside stays one pool of hit points for each part.
- If it fails: separate plate parts, or one thickness for hull and one for turret.

## Tracks: our own
Always as long as the hull, always good grip; width, wheels, springs and clearance are looks and weight.
Kerbal Foundries' thread is labelled KSP 1.8; users report it working in 1.12.3. It would be a second mod to install, and KSPWheel is GPL. KSP's own wheel module gives one wheel for each part. So: one ray, spring and damper for each road wheel, driven by the wheel throttle and steering that BDArmory's ground pilot also uses.
Risk: that pilot only drives a craft KSP counts as landed. Our tracks must report ground contact themselves.

## Ring rule
Smallest ring in cm = the largest of
- room for the crew beside the breech: 55, 90 or 100, then 17 for each further man, + 0.32 x caliber in mm (0.8 more for a second barrel beside it)
- longest piece of a round + 60. From 120 mm up, or when a round is longer than 125 cm, shell and case are loaded separately; smaller rounds can be split by choice, which loads slower
- breech + recoil + 62

Up to 10 cm too small: slower loading. More: the gun is refused, with the missing centimeters and a button that fixes it.

| Tank | Real ring | Rule asks for |
| --- | --- | --- |
| T-34, 76 mm | 142 cm | 131 |
| Panzer III, 50 mm | 152 cm | 116 |
| Sherman, 75 mm | 175 cm | 129 |
| Panther, 75 mm L/70 | 165 cm | 165 |

Rings: [theshermantank.com](https://www.theshermantank.com/sherman/turrets-the-are-the-combat-power-of-the-tank/), converted from inches.

## Figures against real tanks
Weight of the fifteen presets is within about 13 % of the real tanks, except the Renault FT (17 % too heavy). Speeds are geared to the real ones. Real figures are from memory.

## Placeholders, not to become research locks before a check
Armor and horsepower caps by decade; the decade of each option; usual gun sizes by era; prices; reload times; penetration (KSP must use BDArmory's own formula).

## Choices made here, easy to change
Real size. Engine is a type and a power slider, not an engine from the engine designer. Crew are KSP seats and a number, not seen inside. One hidden marker part for each option that can be locked. Presets: Renault FT, T-26 (one and two turrets), T-28, M3 Lee, Panzer III J, T-34, Sherman, Panther, StuG III, Jagdpanther, Marder III, Wirbelwind, IS-3, T-54. First World War tanks with tracks all round the hull come later: they need another hull shape. Also later: skirts and spaced plates, small turrets on a casemate, simulated hits, commander's bonus.

## Build order for the KSP version
Done: armor by side and own tracks work in KSP.
1. First playable version: hull (all sliders, eleven plates, seats, engine as figures), tracks with one suspension look, one turret or casemate with the gun, ammo as designed, this window, five presets (T-26, T-34, Sherman, Panther, StuG III). Mass, cost, crew, speed and fuel from the rules in tank-family.js.
2. The other suspensions, rivets, welds and mold lines, open platform.
3. Several turrets, side guns, several barrels, drum and autoloader.
4. The other presets, prices, research markers.

Traps already known: no part name may contain "armor"; the hull and each mount must stay convex bodies for the plate rule; the turret is a second part on the hull's node, so its position slider moves that node.
