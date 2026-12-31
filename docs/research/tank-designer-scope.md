# Tank designer: scope

30 December 2026, fourth round after the User's feedback. The window is a mock-up; both trials in KSP (armor by side, own tracks) were passed, only one recheck is open (does a shell that goes through cost hit points), see toolkit/plugin/tanktest/README.md. Picture: previews/designer-tank-window.png. All rules and figures: toolkit/plugin/tankdesign/mockup/tank-family.js (start with lay, need, run, plates, ratio). Background: tank-designers-sprocket-and-cts.md in this folder.

## Parts
Four: hull, turret with its gun, left track, right track. A turretless tank has three. One window designs all of them.

## Window
Same template as the engine, jet and gun designers. At the top of every tab: one bar for the room in the hull, one for the turret. With more than one gun a row above the tabs picks the gun that Gun, Ammo and the reload list work on; a click on a gun in the drawing does the same. Tabs:
- Hull: length (the tracks follow), upper and lower width, height and front slope, side slope, sponsons (full length or middle only), flat or pike nose.
- Armor: thickness by hand or by ratio, construction, face hardening. Eleven faces, colored by thickness or protection.
- Gun mount / turret: turret (one, two side by side, small ones in front, a small one behind), casemate, open platform or hull only; hull guns left, right or both; position; shape.
- Gun: caliber from 8 mm, 1 to 4 barrels, barrel and recoil length, muzzle brake, loading, depression, stabilizer.
- Ammo: up to four shells in a table with penetration at 100, 500 and 1000 m.
- Crew: up to 14, by role. Engine: type, power, position, transmission, gearing, fuel. Tracks: suspension, wheels, width; looks and weight only.
- Water: what makes the tank float, and what drives it there.

Side view with the inside, front view, and a top view with engine and seats.

## Who sits where (lay)
Along the hull, hull guns, engine, seats and turrets each get a stretch of their own. The position slider runs from 0 to 100 % of what is LEFT for the turret, so a turret can never stand over the engine, and a design stays valid when the hull changes. Side to side works the same way.
- Seat: 55 x 75 cm. A row holds as many as the lower hull is wide; driver on the left.
- Engine in the rear or the middle: seats in front of it. Engine in front: from 142 cm inside width one column of seats fits beside it (left), from 205 cm one on each side; a narrower engine bay makes the engine longer. Whoever finds no seat there sits behind the engine.
- If it does not fit in a row, the hull is too short, by so many centimeters.
Checked with 9,000 random designs, about 5,900 of them fitting: no seat, engine, turret or hull gun shares a spot, and every fault offers at least one button that helps.

## Upper hull width
Free from 0.8 to 4.6 m, tied to neither tracks nor lower hull. Its only limit is what stands on it: the ring (2.16 rings side by side) + 16 cm, plus what the side slope takes away; for a casemate the width its gun needs.

## Room inside
Real volume inside the plates, so slopes and thick plates take room: lower hull, upper hull, casemate and turret are each summed in twelve slices of their height (prism, inside). The casemate's room belongs to the hull. The turret has its own: 0.2 cubic metres a man (0.13 with an open roof), 0.12 x (caliber/75)^1.5 for the breech, plus half the main ammo if it is stowed in the bustle.

## Several guns
Every gun is its own: main gun, small turrets, left and right hull gun. Each has its own caliber, barrels, recoil, loading, stabilizer, crew and ammo; stored under the same names with F_, L_ or R_ in front (GK, v, all).
Hull guns sit inside the upper front plate, with a turret, with a platform, or alone (mount "hull only"), not with a casemate. Each keeps a box free that nothing else may enter:
- length = 0.4 x caliber + recoil + longest piece of a round + 10 cm (+ 25 with a second man)
- width = 0.3 x caliber + the swing of the breech at full traverse (2 x tan(traverse) x (0.4 x caliber + recoil)) + 48 cm for the man
More traverse, recoil or caliber therefore pushes driver, turret and engine back. The box is drawn in the top view. No front engine with hull guns.
For KSP: each gun is a ModuleWeapon with its own turning transforms and limits, all in the hull part except the main gun.

## Several turrets
- Two side by side: same gun, each ring at most (width of the roof) / 2.16.
- Small ones in front (one or two): the main turret is raised until its gun clears their roofs. A small one behind: that one is raised.
- The small turrets' ring follows from their gun (8 to 75 mm) and crew. They have their own ammo.
- For KSP: every turret needs its own turning transforms and its own ModuleWeapon; the raised ring is part of the hull's collider. Small turrets not tried yet.

## Casemate
The hull's own sides go on upward (same side slope). Front: an upright box, or one plate with the hull's upper front (Jagdpanther, SU-100). The box can stand anywhere from nose to tail: up to a point the engine is behind it, past that point the engine moves in front of it by itself. The driver may sit inside the casemate's front. One plate means all the way forward, engine in the rear. Traverse is a slider; more of it needs a wider hull because the breech swings inside.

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

## Ammo stowage
| Where | Reload | Hit points lost with much propellant aboard | Room |
| --- | --- | --- | --- |
| Hull sides | normal | up to 25 % | normal |
| Hull floor | a quarter slower | up to 12 % | a tenth more |
| Turret bustle, ready racks | 15 % faster | up to 32 % | in the turret |
| Wet racks (late WWII) | 15 % slower | up to 5 % | 30 % more |

Loss = share x propellant / (propellant + 4 kg for each ton of tank), propellant and filler in kg. Hit points before that: 1000 x (weight/30)^0.7, a little more with a large crew, 5 % less with petrol, 4 % less with a hydraulic turret drive. The extra weight of floats does not count. All guesses for balance. Belts and autoloaders keep their own rate.

## Amphibious
| Kind | Example | On land | Price | Limits |
| --- | --- | --- | --- | --- |
| Sealed hull | PT-76, T-37 | 10 % slower | x 1.6 | floats only if the hull is big and light enough; can fire |
| Canvas screen | Sherman DD | 12 % slower | x 1.5 | carries heavy tanks; no firing, one hit tears it |
| Pontoons front and rear | Ka-Mi | 20 % slower | x 1.8 | can be dropped on the beach |

Drive: one or two propellers, water jets (postwar), or the tracks alone. It floats when the outer volume (hull, wheels, screen or pontoons) carries the weight plus a tenth; the drawing shows the waterline. Speed in water grows with the root of the length and a little with power per ton: PT-76 10.3 km/h (real 10.2), Ka-Mi 9.7 (10), Sherman DD 7.1 (7). Real figures: Wikipedia, 30 December 2026.
For KSP: buoyancy of the part, thrust from our track module when the hull is in water, screen and pontoons as switched meshes, dropping them as an action. BDArmory's ground pilot has a surface type "Amphibious" (land and water). None of this tried yet.

Models and animation (User, 30 December 2026): the amphibious versions need animations for the screens coming up and going down. So build the canvas screen from the start as a model that folds: a frame that rises, canvas that follows it, a lowered state lying around the hull's edge, and an action to raise and lower it. Rule (approved by the User): the tank floats only with the screen fully up and fires only with it down.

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
All twenty presets were checked against Wikipedia on 31 December 2026 (`check_presets.js` prints them beside the real figures; run it after every change to the rules). None shows a fault, all have the real crew and a top speed within about 1 km/h (Sherman DD: no land speed to compare). Weight is within 8 %, except T-28 (16 % light), Renault FT (15 % heavy), PT-76 (17 % heavy) and IS-3 (11 % heavy).

What the designer can't show yet, so these presets differ from the real tank:
- Schneider CA1: engine beside the driver in front (not allowed with hull guns), barrel shorter than L/15 (really L/9.5), traverse 30 degrees to each side (20 here, more would push the gun away from the corner), side machine guns.
- Char B1 bis: 16 road wheels a side (the slider ends at 10), cast turret on a riveted hull.
- M3 Lee, IS-3 and T-54: cast turret on a riveted or welded hull. The preset takes the hull's construction, the turret keeps its rounded shape.
- Ka-Mi and PT-76: six-cylinder inline diesels, here the V diesel.
- Turret and hull heights are without the commander's cupola, so most tanks look 10 to 25 cm low. Bow and coaxial machine guns are not drawn.

Guns up to 20 mm carry up to 4,000 rounds, larger ones 300 of each shell.

## Placeholders, not to become research locks before a check
Armor and horsepower caps by decade; the decade of each option; usual gun sizes by era; prices; reload times; penetration (KSP must use BDArmory's own formula).

## Choices made here, easy to change
Real size. Engine is a type and a power slider, not an engine from the engine designer. Crew are KSP seats and a number, not seen inside. One hidden marker part for each option that can be locked. Presets: Renault FT, T-26 (one and two turrets), T-28, M3 Lee, Panzer III J, T-34, Sherman, Panther, StuG III, Jagdpanther, Marder III, Wirbelwind, IS-3, T-54, Schneider CA1, Char B1 bis, Type 2 Ka-Mi, Sherman DD, PT-76. First World War tanks with tracks all round the hull come later: they need another hull shape. Also later: skirts and spaced plates, small turrets or hull guns on a casemate, simulated hits, commander's bonus.

## Build order for the KSP version

Step 1 is built (2026-12-31): toolkit/guide/tanks.md. Unlike the mock-up it has a construction of its own for hull and turret.
Done: armor by side and own tracks work in KSP.
1. First playable version: hull (all sliders, eleven plates, seats, engine as figures), tracks with one suspension look, one turret or casemate with the gun, ammo as designed, this window, five presets (T-26, T-34, Sherman, Panther, StuG III). Mass, cost, crew, speed and fuel from the rules in tank-family.js.
2. The other suspensions, rivets, welds and mold lines, open platform.
3. Several turrets, hull guns, several barrels, drum and autoloader.
4. Amphibious tanks, after a small trial of floating and driving in water. With the animation of the screens going up and down.
5. The other presets, prices, research markers.

Traps already known: no part name may contain "armor"; the hull and each mount must stay convex bodies for the plate rule; the turret is a second part on the hull's node, so its position slider moves that node.
