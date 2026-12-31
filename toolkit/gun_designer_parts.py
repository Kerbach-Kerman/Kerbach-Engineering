"""The parts behind the gun designer (plugin/gunpart), the ammunition for calibers that no finished gun has, and the ammo box that fills itself.

python gun_designer_parts.py GameData/KerbachEngineering [--cfg]    writes Parts/gun_design.mu (not with --cfg; needs Blender's bpy), Parts/designed_guns.cfg, Ammo/designed_ammo.cfg
gun_design.mu is only a frame: one mesh and one collision box for the plugin to fill, and the group "Barrel" (where a shot, its flash and its smoke start), which the plugin copies for each barrel.
One part for each era, because a part has one set of tags and one name for a strategy mod to unlock. The parts list shows one of them. Option parts do nothing: the window greys an option out while its part can't be had."""
import math, os, re, sys
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
# era word: title, the design it starts with
ERAS = dict(ww1=('WWI', 'cal:7.7 bar:79 muz:plain cool:water belt:Ball,Ball,INC'), interwar=('Interwar', 'cal:7.7 bar:79 muz:plain cool:jacket belt:AP,INC'), ww2early=('Early WWII', 'cal:12.7 bar:72 muz:cone cool:jacket belt:AP,API,INC'),
    ww2late=('Late WWII', 'cal:12.7 bar:72 muz:cone cool:jacket belt:AP,API,INC'), postwar=('Postwar', 'cal:20 bar:80 muz:plain cool:bare belt:HE,API'))
OPTIONS = [('gunFlashCone', 'Flash Cone'), ('gunBrake', 'Muzzle Brake'), ('gunHeavyBarrel', 'Heavy Barrel'), ('gunRoundsAP', 'Armor-Piercing Rounds'), ('gunRoundsAPI', 'Armor-Piercing Incendiary Rounds'), ('gunRoundsMine', 'Mine Shells')]
# mm: kg of a whole round, as in plugin/gundesign/GunDesign.cs (tests/GunWindowPreview.cs compares the names)
REAL = {7.7: .024, 11: .07, 12.7: .117, 13.2: .125, 15: .165, 20: .21, 23: .33, 30: .48, 37: .9, 40: 1.8, 50: 4.1, 57: 5.56, 75: 11.9, 102: 24, 120: 38}; SHARED = {7.7, 12.7, 13.2, 20, 23, 30, 37, 40, 50, 57, 75, 102, 120}


def frame(out):
    from gunkit import G, start, empty, hull, export, V
    root, mat = start('gun_design'); mat.name = 'kerbach_guns'
    for i in mat.mumatprop.texture.properties: i.tex = i.tex.replace('kerbach', 'kerbach_guns')
    k = G(0); k.box('iron', 0, .05, 90, (.02, .02, .02), .002); k.obj('Bare', mat, root)
    hull(root, 'Hull', [V((x, y, z)) for x in (-.05, .05) for y in (-.3, .3) for z in (0, .1)], 0)
    barrel = empty('Barrel', parent=root)
    for n, ahead in (('fireTransform', 0), ('muzzleTransform', .16), ('muzzleTransform.001', .30)): e = empty(n, (0, -ahead, 0), 0, barrel); e.rotation_euler = (0, 0, math.pi)       # +Z looks along the shot
    empty('shellEject', (0, 0, 0), -90, root); export(root, f'{out}/gun_design.mu')


def gun(era, k):
    title, design = ERAS[era]
    return f'''PART:NEEDS[BDArmory]
{{
	name = kerbachDesign_gun_{era}
	module = Part
	author = Kerbach Engineering
	MODEL
	{{
		model = KerbachEngineering/Parts/gun_design
	}}
	rescaleFactor = 1
	node_attach = 0.0, 0.0, 0.0, 0.0, -1.0, 0.0, 0
	attachRules = 0,1,0,0,1
	TechRequired = precisionEngineering
	entryCost = 350
	cost = 200
	category = none
	bdacategory = Guns
	subcategory = 0
	bulkheadProfiles = srf
	title = Designed Gun ({title})
	manufacturer = Kerbach Engineering
	description = A gun of your own design, or several side by side in one part, from 7.5 to 120 mm. Attach it and its window opens: choose caliber, barrel, cooling, belt and number of guns. It takes its rounds from a self-filling ammo box or from its own drum. Warranty void if fired.
	tags = gun cannon machinegun designer custom caliber fixed weapon kerbach
	mass = 0.03
	dragModelType = default
	maximum_drag = 0.2
	minimum_drag = 0.2
	angularDrag = 2
	crashTolerance = 60
	maxTemp = 3600
	stagingIcon = SOLID_BOOSTER
	// before ModuleWeapon, whose figures it sets: KSP starts modules in this order
	MODULE
	{{
		name = KerbachDesignedGun		// KerbachGunDesigner.dll
		era = {k}
		design = {design}
	}}
	MODULE
	{{
		name = ModuleWeapon
		shortName = Designed Gun
		fireTransformName = fireTransform
		muzzleTransformName = muzzleTransform
		shellEjectTransformName = shellEject
		hasDeployAnim = false
		hasFireAnimation = false
		roundsPerMinute = 800
		maxDeviation = 0.18
		maxEffectiveDistance = 2800
		maxTargetingRange = 4500
		weaponType = ballistic
		bulletType = 12.7mmBullet
		ammoName = 50CalAmmo
		requestResourceAmount = 1
		shellScale = 0.463
		hasRecoil = true
		onlyFireInRange = true
		bulletDrop = true
		useRippleFire = false
		tracerLength = 0
		tracerDeltaFactor = 2.75
		tracerInterval = 3
		autoProxyTrackRange = 1200
		fireSoundPath = KerbachEngineering/Sounds/gun_anm2_loop
		overheatSoundPath = KerbachEngineering/Sounds/gun_anm2_end
		oneShotSound = false
		soundRepeatTime = 0
		maxHeat = 3600
		heatPerShot = 115
		heatLoss = 825
		explModelPath = BDArmory/Models/explosion/30mmExplosion
		explSoundPath = BDArmory/Sounds/subExplode
	}}
}}
'''


def option(name, title):
    return f'''PART:NEEDS[BDArmory]
{{
	name = kerbachOption_{name}
	module = Part
	author = Kerbach Engineering
	MODEL
	{{
		model = KerbachEngineering/Parts/engine_mount
	}}
	rescaleFactor = 1
	node_stack_bottom = 0.0, 0.0, 0.0, 0.0, -1.0, 0.0, 1
	attachRules = 1,0,1,1,0
	TechRequired = precisionEngineering
	entryCost = 0
	cost = 0
	category = Utility
	subcategory = 0
	title = Gun Option: {title}
	manufacturer = Kerbach Engineering
	description = Not a part to build with: once you have this, the gun designer offers it.
	mass = 0.01
	dragModelType = default
	maximum_drag = 0.2
	minimum_drag = 0.2
	angularDrag = 2
	crashTolerance = 7
	maxTemp = 2000
	tags = gun designer option kerbach
}}
'''


def calibers():
    """Each caliber that the designer can have and no finished gun has: every half millimetre (above 60 every whole one) that isn't within .4 of a real one, and the real ones without ammunition."""
    half = [i/2 for i in range(15, 121)]+[float(i) for i in range(61, 121)]; return sorted({c for c in half if min(abs(c-r) for r in REAL) > .4} | (set(REAL)-SHARED))


def weight(mm):
    known = sorted(REAL); j = 1
    while j < len(known)-1 and known[j] < mm: j += 1
    a, b = known[j-1], known[j]; return REAL[a]*(REAL[b]/REAL[a])**(math.log(mm/a)/math.log(b/a))


def ammo(mm): return f'''RESOURCE_DEFINITION:NEEDS[BDArmory]
{{
	name = Kerbach{round(mm*10)}Ammo
	title = {mm:g} mm Ammo
	density = {weight(mm)/1000:.6f}
	flowMode = STACK_PRIORITY_SEARCH
	transfer = PUMP
	isTweakable = true
}}
'''


def box(root):
    old = open(root+'/Ammo/ammo_boxes.cfg').read(); at = old.index('name = kerbachAmmo_50cal'); one = old[old.rindex('PART', 0, at):]; one = one[:one.index('\n}')+3]
    def put(key, value):
        nonlocal one; one, n = re.subn(rf'(?m)^\t{key} = .*', f'\t{key} = {value}', one); assert n == 1, key
    put('name', 'kerbachAmmo_auto'); put('cost', 90); put('title', 'Self-Filling Ammo Box'); put('tags', 'kerbach ammo ammunition box self-filling automatic every caliber gun designer')
    put('description', 'Fills itself with whatever the guns on your aircraft fire, and shares its room among them so that they all run dry together. Set its size in kilograms of ammunition. Comes empty of opinions about your choice of caliber.')
    one = one[:one.index('\tMODULE:NEEDS[TweakScale]')]+'\tMODULE\n\t{\n\t\tname = KerbachAmmoBox		// KerbachGunDesigner.dll\n\t\tusual = 23\n\t}\n}\n'       # its own slider instead of TweakScale
    return one


if __name__ == '__main__':
    from strategy_tags import tagged; root = sys.argv[1]
    if '--cfg' not in sys.argv: frame(root+'/Parts')
    note = '// Written by toolkit/gun_designer_parts.py. Needs BDArmory Plus and Module Manager; skipped without them.\n'
    open(root+'/Parts/designed_guns.cfg', 'w').write(tagged(note+''.join(gun(e, k) for k, e in enumerate(ERAS))+''.join(option(*o) for o in OPTIONS)))
    open(root+'/Ammo/designed_ammo.cfg', 'w').write(tagged(note+box(root)+''.join(map(ammo, calibers()))))
    print(len(ERAS), 'guns,', len(OPTIONS), 'options,', len(calibers()), 'calibers with ammunition of their own')
