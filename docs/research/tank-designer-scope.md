# Tank designer: scope

30 December 2026. Nothing is built in KSP yet. Picture: previews/designer-tank-window.png. Rules and figures of the mock-up: toolkit/plugin/tankdesign/mockup/tank-family.js. Background: tank-designers-sprocket-and-cts.md in this folder.

## Parts
Four: hull, turret with its gun, left track, right track. A turretless tank has three. One window designs all of them.

## Window
Same template as the engine, jet and gun designers. Tabs: Hull, Armor, Turret, Gun, Rounds, Crew, Engine, Tracks. The drawing shows the inside from the side, the front, and the ring from above.

| Taken from | What |
| --- | --- |
| Sprocket, old version | The hull has a volume; engine, gearbox, fuel, rounds and crew use it up |
| Sprocket | Turret ring as the master number; plates by face, colored raw or with the slope; faults that name cause and cure; basic and advanced gearbox |
| Cursed Tank Simulator | A roomy turret speeds up small guns more than large ones; stiffness, damping and ride height sliders |
| Left out on purpose | Moving points and faces, posing crew, routing shafts, tier averages, guns that fit anywhere |

## Armor by face: possible, not yet tried
Read in the source of BDArmory Plus 1.13.1.0:
- Each part has one thickness (HitpointTracker.Armor). A hit reads it through ModuleDamageService.GetPartArmor_svc and divides it by the cosine of the angle (ProjectileUtils.CalculateThickness), so slope already works.
- Bullets are worked out in PooledBullet.BulletHitAnalysis, rockets in PooledRocket.HitAnalysis, blast in ProjectileUtils.CalculateExplosiveArmorDamage. All three receive the point that was hit and the direction of the surface.
- Plan: with Harmony, put the thickness of the face that was hit into Armor before such a call, and take back what is left of it afterwards. Each face then wears down on its own.
- maxSupportedArmor in the .cfg lifts the cap that BDArmory works out from the part's size.
- Damage inside stays one pool of hit points for each part.
- If it fails: separate plate parts, or one thickness for hull and one for turret.

## Tracks: our own
Kerbal Foundries' thread is labelled KSP 1.8; users report it working in 1.12.3. It would be a second mod to install, and KSPWheel is GPL. KSP's own wheel module gives one wheel for each part. So: one ray, spring and damper for each road wheel, driven by the wheel throttle and steering that BDArmory's ground pilot also uses.
Risk: that pilot only drives a craft KSP counts as landed. Our tracks must report ground contact themselves.

## Ring rule
Smallest ring in cm = the larger of
- room for the crew beside the breech: 55, 90 or 100 (one, two or three in the turret) + 0.32 x caliber in mm
- longest piece of a round + 60. From 120 mm up, shell and case are loaded separately, which leaves 0.6 of the length.

Length of a round = caliber x (2.6 + 0.16 x barrel length in calibers), an estimate.
Up to 10 cm too small: slower loading. More: the gun is refused, with the missing centimeters and a button that fixes it.

| Tank | Real ring | Rule asks for |
| --- | --- | --- |
| T-34, 76 mm | 142 cm | 130 |
| Panzer III, 50 mm | 152 cm | 116 |
| Sherman, 75 mm | 175 cm | 128 |
| Panther, 75 mm L/70 | 165 cm | 164 |

Rings: [theshermantank.com](https://www.theshermantank.com/sherman/turrets-the-are-the-combat-power-of-the-tank/), converted from inches. The report's rule (600 + 10 x caliber) asks 182 cm for a 122 mm gun, about 2 cm more than the IS-2 had, and 212 cm for the KV-2's 152 mm, which had about 154 (both rings from memory).

## Figures against real tanks
Weight of the eight presets is within about 13 % of the real tanks (T-54 13 % too heavy, Sherman 9 % and Panther 7 % too light). Speeds are geared to the real ones. Real figures are from memory.

## Placeholders, not to become research locks before a check
Armor and horsepower caps by decade; the decade of each option; usual gun sizes by era; prices; reload times; penetration (KSP must use BDArmory's own formula).

## Choices made here, easy to change
Real size. Engine is a simple power slider, not an engine from the engine designer. Crew are KSP seats and a number, not seen inside. One hidden marker part for each option that can be locked. Presets: Renault FT, T-26, Panzer III J, T-34, Sherman, Panther, StuG III, T-54. First World War tanks with tracks all round the hull come later: they need another hull shape. Also later: skirts and spaced plates, several turrets, simulated hits, commander's bonus.

## Build order
1. Test part: a box with a different thickness on each face, shot at from each side. A yes or no decides the number of parts.
2. Test part: a pair of tracks under a plain box, driven by hand and by BDArmory's ground pilot.
3. Hull with its plates and window. 4. Turret and gun, sharing the gun designer's barrel, rounds and refusal text. 5. Tracks' looks. 6. Presets, prices, research markers.
