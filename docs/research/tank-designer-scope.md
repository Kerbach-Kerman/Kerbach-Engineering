# Tank designer: scope

30 December 2026, second round after the User's feedback. Nothing is built in KSP yet; the two trials (armor by side, own tracks) decide what can be. Picture: previews/designer-tank-window.png. Rules and figures of the mock-up: toolkit/plugin/tankdesign/mockup/tank-family.js. Background: tank-designers-sprocket-and-cts.md in this folder.

## Parts
Four: hull, turret with its gun, left track, right track. A turretless tank has three. One window designs all of them.

## Window
Same template as the engine, jet and gun designers. The space used is a bar at the top, on every tab. Tabs:
- Hull: length (the tracks follow), upper and lower width, height and front slope, side slope, sponsons (none, over the tracks, middle only), flat or pike nose, engine front or rear, side guns.
- Armor: eleven faces, colored raw or with the slope. Upper and lower hull sides are separate.
- Gun mount / turret: turret, fixed superstructure (closed or open), open platform (with or without shield).
- Gun: caliber, 1 to 4 barrels, barrel length, recoil length, muzzle brake, loading, aiming down, stabilizer.
- Ammo: up to four kinds of round, each designed or taken from a preset; presets for a whole load.
- Crew: up to 14, by role. Engine: type, power, transmission, gearing, fuel. Tracks: looks and weight only.

The drawing shows the inside from the side, and the front and the top.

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

## Speed
Top speed = the lower of what the gears allow and what the engine can push with one fixed rolling resistance. Engine type changes size, weight, thirst and revs. Tracks change nothing but weight.

## Armor by face: possible, not yet tried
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
Weight of the twelve presets is within about 13 % of the real tanks, except the Renault FT (17 % too heavy). Speeds are geared to the real ones. Real figures are from memory.

## Placeholders, not to become research locks before a check
Armor and horsepower caps by decade; the decade of each option; usual gun sizes by era; prices; reload times; penetration (KSP must use BDArmory's own formula).

## Choices made here, easy to change
Real size. Engine is a type and a power slider, not an engine from the engine designer. Crew are KSP seats and a number, not seen inside. One hidden marker part for each option that can be locked. Presets: Renault FT, T-26, M3 Lee, Panzer III J, T-34, Sherman, Panther, StuG III, Marder III, Wirbelwind, IS-3, T-54. First World War tanks with tracks all round the hull come later: they need another hull shape. Also later: skirts and spaced plates, several turrets, simulated hits, commander's bonus.

## Build order
1. Test part: a box with a different thickness on each face, shot at from each side. A yes or no decides the number of parts.
2. Test part: a pair of tracks under a plain box, driven by hand and by BDArmory's ground pilot.
3. Hull with its plates and window. 4. Turret and gun, sharing the gun designer's barrel, rounds and refusal text. 5. Tracks' looks. 6. Presets, prices, research markers.
