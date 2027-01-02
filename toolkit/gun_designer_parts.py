"""The parts behind the gun designer (plugin/gunpart), the ammunition for calibers that no finished gun has, and the ammo box that fills itself.

python gun_designer_parts.py GameData/KerbachEngineering [--cfg or --ship]    writes Parts/gun_design.mu, turret_design.mu, turret_iva_designed.mu (not with --cfg; needs Blender's bpy), ship_gun.mu (alone with --ship; needs no Blender), Parts/designed_guns.cfg, Spaces/turret_iva_designed.cfg, Ammo/designed_ammo.cfg
gun_design.mu is only a frame: one mesh and one collision box for the plugin to fill, and the group "Barrel" (where a shot, its flash and its smoke start), which the plugin copies for each barrel.
turret_design.mu is the frame for every mount that aims, with the names BDArmory, the paints and the fairing look for; turret_iva_designed.mu is the view from inside, whose meshes the plugin copies from the part.
Five parts for each era: fixed guns, a turret with a gunner, a mount or turret without one, and for guns that a second kerbal loads, fixed guns and a turret with a seat more (KSP reads a part's crew from its .cfg, so the plugin can't change it). One part for each era, because a part has one set of tags and one name for a strategy mod to unlock. The parts list shows one of them. Option parts do nothing: the window greys an option out while its part can't be had."""
import math, os, re, sys
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
# era word: title, the design it starts with
ERAS = dict(ww1=('WWI', 'cal:7.7 bar:79 muz:plain cool:water belt:Ball,Ball,INC'), interwar=('Interwar', 'cal:7.7 bar:79 muz:plain cool:jacket belt:AP,INC'), ww2early=('Early WWII', 'cal:12.7 bar:72 muz:cone cool:jacket belt:AP,API,INC'),
    ww2late=('Late WWII', 'cal:12.7 bar:72 muz:cone cool:jacket belt:AP,API,INC'), postwar=('Postwar', 'cal:20 bar:80 muz:plain cool:bare belt:HE,API'))
OPTIONS = [('gunFlashCone', 'Flash Cone'), ('gunBrake', 'Muzzle Brake'), ('gunHeavyBarrel', 'Heavy Barrel'), ('gunRoundsAP', 'Armor-Piercing Rounds'), ('gunRoundsAPI', 'Armor-Piercing Incendiary Rounds'), ('gunRoundsMine', 'Mine Shells'),
    ('gunDome', 'Dome Turret'), ('gunBall', 'Ball Turret'), ('gunElectric', 'Electric Turret Drive'), ('gunHydraulic', 'Hydraulic Turret Drive'), ('gunRemote', 'Remote Turret Control'), ('gunAutoloader', 'Autoloader'), ('gunShipMount', 'Ship Mount'), ('gunShipLarge', 'Ship Guns above 120 mm')]
TECH = dict(gunElectric='electrics', gunRemote='unmannedTech', gunAutoloader='electrics', gunShipMount='precisionEngineering', gunShipLarge='advancedMotors')      # KSP's own tree; the others come with the guns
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


def turret_frame(out):
    """Places and names as in dome_turrets.py. The plugin fills the meshes, moves pitchTransform to the guns' pivot, and hangs a ball's shell under it."""
    from gunkit import G, start, empty, hull, export, V
    import glazing
    root, mat = start('turret_design'); mat.name = 'kerbach_guns'
    for i in mat.mumatprop.texture.properties: i.tex = i.tex.replace('kerbach', 'kerbach_guns')
    skin = mat.copy(); skin.name = 'kerbach_domes'
    for i in skin.mumatprop.texture.properties: i.tex = i.tex.replace('kerbach_guns', 'kerbach_domes')
    base = empty('turretBase', (0, 0, 0), 0, root); base.rotation_euler = (0, 0, math.pi); yaw = empty('yawTransform', (0, 0, 0), 0, base); pitch = empty('pitchTransform', (0, 0, .3), 0, yaw)
    def mesh(name, m, parent): k = G(0); k.box('iron', 0, .05, 90, (.02, .02, .02), .002); return k.obj(name, m, parent)
    box = [V((x, y, z)) for x in (-.3, .3) for y in (-.3, .3) for z in (0, .1)]; ring, dome, guns = mesh('TurretRing', skin, yaw), mesh('TurretDome', skin, yaw), mesh('Bare', mat, pitch); mesh('DomeGlass', glazing.glass(), dome)
    for parent, name in ((ring, 'RingHull'), (dome, 'DomeHull'), (guns, 'GunHull')): hull(parent, name, box, 0)
    barrel = empty('Barrel', parent=pitch)
    for n, ahead in (('fireTransform', 0), ('muzzleTransform', .16), ('muzzleTransform.001', .30)): empty(n, (0, ahead, 0), 0, barrel)
    empty('shellEject', (0, 0, 0), -90, pitch); empty('SpotRing', (0, .5, 0), 0, root)
    seat = empty('GunnerSeat', (0, 0, 0), 0, pitch); seat.rotation_euler = (0, math.pi, 0); empty('GunnerChair', parent=seat)
    from ball_turrets import hatch; hatch(yaw, .10, 25, .5); export(root, f'{out}/turret_design.mu')


def interior_frame(out):
    """As dome_iva.py, with empty meshes: Yaw... turn, Pitch... tilt too. The gunner's eyes and seat are put in place by the plugin."""
    from gunkit import G, start, empty, bpy
    from cockpits import shader
    from mathutils import Matrix as M, Vector as V
    root, mat = start('turret_iva_designed'); mat.name = 'kerbach_guns'
    for i in mat.mumatprop.texture.properties: i.tex = i.tex.replace('kerbach', 'kerbach_guns')
    skin = shader('kerbach_domes', 'KSP/Bumped Specular', 'kerbach_domes')
    rx, rz = M(((1, 0, 0), (0, 0, -1), (0, 1, 0))), M(((-1, 0, 0), (0, -1, 0), (0, 0, 1))); sw = M(((1, 0, 0), (0, 0, 1), (0, 1, 0))); rest = (sw@(rx@rz)@sw).inverted()      # see turret_iva.py
    turn = (rest@M.Rotation(math.pi, 3, 'Z')).to_euler(); hang = empty('YawPivot', (0, 0, 0), 0, root); hang.rotation_euler = turn; pivot = empty('TurretPivot', (0, 0, 0), 0, root); pivot.rotation_euler = turn; pivot.location = rest@V((0, 0, .3))
    man = empty('Gunner', (0, 0, 0), 0, pivot); man.rotation_euler = (0, math.pi, 0)
    for name, m, parent in (('YawRing', skin, hang), ('YawShell', skin, hang), ('PitchShell', skin, pivot), ('PitchGuns', mat, pivot)): k = G(0); k.box('iron', 0, .05, 90, (.02, .02, .02), .002); k.obj(name, m, parent)
    empty('Eyes', (0, 0, 0), 0, man); empty('Seat', (0, -.02, -.42), 0, man); empty('Eyes2', (0, 0, 0), 0, man); empty('Seat2', (0, -.02, -.42), 0, man)
    l = bpy.data.lights.new('Lamp', 'POINT'); l.color = (1, .95, .86); l.energy = 450; l.use_custom_distance = True; l.cutoff_distance = 1.4
    for i in range(32): l.mulightprop.cullingMask[i] = i in (16, 20)
    lamp = bpy.data.objects.new('Lamp', l); bpy.context.collection.objects.link(lamp); lamp.parent = man; lamp.location = (0, -.22, -.05)
    for o in bpy.data.objects: o.muproperties.layer = 20
    bpy.context.view_layer.update(); bpy.context.view_layer.objects.active = root; print(bpy.ops.export_object.ksp_mu(filepath=f'{out}/turret_iva_designed.mu'))


INTERIOR = '''// Interior of a designed turret: KerbachDesignedView (KerbachGunDesigner.dll) copies its meshes from the part, KerbachTurretView (KerbachEngineering.dll) turns it with the guns.
// Where the gunner is seen from outside is told by the part itself (KerbachDesignedGun, crew). Written by gun_designer_parts.py.
INTERNAL
{
	name = kerbachTurret_designed
	MODEL
	{
		model = KerbachEngineering/Parts/turret_iva_designed
	}
	MODULE
	{
		name = InternalSeat
		seatTransformName = Seat
		allowCrewHelmet = true
	}
	MODULE
	{
		name = KerbachDesignedView
	}
	MODULE
	{
		name = KerbachTurretView
		pivotName = TurretPivot
		outsideName = pitchTransform
	}
	MODULE
	{
		name = KerbachTurretView
		pivotName = YawPivot
		outsideName = yawTransform
		gunnerName = None
		eyesName = None
	}
}
'''
SEAT = '\tMODULE\n\t{\n\t\tname = InternalSeat\n\t\tseatTransformName = Seat\n\t\tallowCrewHelmet = true\n\t}\n'
# beside a fixed gun: a seat and nothing to see
LOADER = 'INTERNAL\n{\n\tname = kerbachTurret_loader\n\tMODEL\n\t{\n\t\tmodel = KerbachEngineering/Parts/turret_iva_designed\n\t}\n'+SEAT+'}\n'
TURRETS = dict(crew=('_turret', 'Designed Turret', 'nx:2 gx:.6 mount:dome ring:1.12', 'A powered turret of your own design with a kerbal in it: a dome or a ball that fits itself round the guns you choose, or an open ring aimed by hand. Its window sets the ring size, the drive and how far it aims. A dome or ball holds rounds of its own and takes more from a self-filling ammo box. The kerbal climbs in at the back. Warranty void if turned faster than your stomach.'),
    remote=('_remote_turret', 'Designed Gun Mount', 'nx:1 mount:ring ring:.8 drive:hand crew:out', 'Guns of your own design on a mount without a seat: a ball mount, an empty ring, or a turret under remote control. The gun designer puts this part in place when you choose one of those.'),
    loader=('_loader_turret', 'Designed Turret for Two', 'cal:75 bar:41 nx:1 mount:dome ring:2 feed:hand', 'A turret of your own design for guns above 57 mm, with a gunner and a second kerbal who loads. The gun designer puts this part in place when you choose such a gun without an autoloader. Warranty void if the loader is asked to hurry.'))


def turret(era, k, kind):
    """The gun's part with another frame, a ModuleTurret, the fairing, and with a gunner his place."""
    import turret_fairing
    tail, title, mount, text = TURRETS[kind]; one = gun(era, k); start = ERAS[era][1]
    if era == 'postwar' and kind == 'crew': mount = mount.replace('1.12', '1.4')
    if era == 'ww1' and kind == 'crew': mount = mount.replace('dome', 'dome drive:hand')
    def put(a, b):
        nonlocal one; assert one.count(a) == 1, a; one = one.replace(a, b)
    put(f'name = kerbachDesign_gun_{era}\n', f'name = kerbachDesign_{era}{tail}\n'); put('Parts/gun_design\n', 'Parts/turret_design\n'); put(f'Designed Gun ({ERAS[era][0]})', f'{title} ({ERAS[era][0]})'); put('bdacategory = Guns', 'bdacategory = Gun turrets')
    put('\tattachRules = 0,1,0,0,1', '\tnode_stack_bottom = 0.0, 0.0, 0.0, 0.0, -1.0, 0.0, 1\n\tattachRules = 1,1,0,0,1'); put(f'\t\tdesign = {start}\n', f'\t\tdesign = {start} {mount}\n\t\tkind = {dict(crew=2, remote=1, loader=4)[kind]}\n')
    one = re.sub(r'(?m)^\tdescription = .*', '\tdescription = '+text, one); one = re.sub(r'(?m)^\ttags = .*', '\ttags = gun turret dome ball ring mount designer custom caliber weapon bomber gunner kerbach', one); put('\tcost = 200\n', '\tcost = 900\n'); put('\tmass = 0.03\n', '\tmass = 0.3\n'+dict(crew='\tCrewCapacity = 1\n', remote='', loader='\tCrewCapacity = 2\n')[kind])
    put('\tMODULE\n\t{\n\t\tname = ModuleWeapon\n', '''\tMODULE
	{
		name = ModuleTurret
		yawTransformName = yawTransform
		pitchTransformName = pitchTransform
		baseTransformName = turretBase
		yawSpeedDPS = 45
		pitchSpeedDPS = 45
		minPitch = -5
		maxPitch = 80
		yawRange = 360
		smoothRotation = true
		smoothMultiplier = 10
	}
	MODULE
	{
		name = ModuleWeapon
''')
    if kind != 'remote': i = one.rindex('}'); one = one[:i]+'\tINTERNAL\n\t{\n\t\tname = kerbachTurret_designed'+('2' if kind == 'loader' else '')+'\n\t}\n'+one[i:]
    return turret_fairing.added(one, 'dome')


def loaded(era, k):
    """The gun's part with a seat for the loader, who is inside the aircraft and not shown."""
    one = gun(era, k)
    for a, b in ((f'name = kerbachDesign_gun_{era}\n', f'name = kerbachDesign_gun_{era}_loader\n'), (f'Designed Gun ({ERAS[era][0]})', f'Designed Gun with Loader ({ERAS[era][0]})'), ('\tcost = 200\n', '\tcost = 900\n'), ('\tmass = 0.03\n', '\tmass = 1\n\tCrewCapacity = 1\n'), (f'\t\tdesign = {ERAS[era][1]}\n', f'\t\tdesign = {ERAS[era][1]} cal:75 bar:41 feed:hand\n\t\tkind = 3\n')): assert one.count(a) == 1, a; one = one.replace(a, b)
    one = re.sub(r'(?m)^\tdescription = .*', '\tdescription = A gun of your own design above 57 mm, with a kerbal inside the aircraft who loads it. The gun designer puts this part in place when you choose such a gun without an autoloader.', one); i = one.rindex('}'); return one[:i]+'\tINTERNAL\n\t{\n\t\tname = kerbachTurret_loader\n\t}\n'+one[i:]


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


SHIP_SKINS = dict(house=(12, .2), steel=(12, .15), dark=(24, .05))      # metres that kerbach_ship_plate.png shows on it, shine: as on the ships (ship_designer_parts.py)


def ship_frame(out):
    """The frame of a ship's mount, for the plugin to fill (gunpart/DesignedMount.cs). y up from the deck, z along the guns. Written without Blender; flash and smoke come from turret_design.mu."""
    import yj93_mufile as mu
    old = mu.read(f'{out}/turret_design.mu'); nodes = [n for n, _ in mu.walk(old['root'])]; barrel = next(n for n in nodes if n['name'] == 'Barrel'); eject = next(n for n in nodes if n['name'] == 'shellEject')
    v = [(0, .05, 0), (.05, -.05, -.05), (-.05, -.05, -.05), (0, -.05, .05)]; f = [(0, 1, 2), (0, 3, 1), (0, 2, 3), (1, 3, 2)]; lump = dict(verts=v, normals=[tuple(c/math.sqrt(sum(x*x for x in p)) for c in p) for p in v], uv=[(.5, .5)]*4, tangents=[(1, 0, 0, 1)]*4, tris=f)
    def node(name, *children, **more): return dict(name=name, children=list(children), **more)
    def skin(name, kind): return node(name, mesh=lump, materials=[list(SHIP_SKINS).index(kind)])
    # the two emitters keep their bytes but for the last four, the number of their material
    mine = [dict(name='kerbach_ship_gun_'+s, shader='KSP/Specular', props=[('_Color', 0, (.455, .493, .523, 1) if s == 'house' else (.379, .407, .428, 1) if s == 'steel' else (.118, .125, .133, 1)), ('_SpecColor', 0, (shine, shine, shine, 1)), ('_Shininess', 3, .3), ('_MainTex', 4, (0, 1/size))]) for s, (size, shine) in SHIP_SKINS.items()]; textures = [('kerbach_ship_plate', 0)]
    for n in (c for c in barrel['children'] if 'particles' in c):
        m = old['materials'][int.from_bytes(n['particles'][-4:], 'little')]; assert 'Particles' in m['shader']
        if m['name'] not in [q['name'] for q in mine]:
            props = [(key, t, (len(textures), v[1][0]) if t == 4 else v) for key, (t, v) in m['props'].items()]; textures.append(old['textures'][m['props']['_MainTex'][1][0]]); mine.append(dict(name=m['name'], shader=m['shader'], props=props))
        n['particles'] = n['particles'][:-4]+[q['name'] for q in mine].index(m['name']).to_bytes(4, 'little')
    root = node('ship_gun', node('turretBase', skin('ShipStand', 'steel'), node('yawTransform', skin('ShipHouse', 'house'), skin('ShipSteel', 'steel'), skin('ShipDark', 'dark'), node('HouseHull', collider=lump),
        node('pitchTransform', skin('ShipCradle', 'steel'), node('GunSlide', skin('ShipGuns', 'steel'), skin('ShipBores', 'dark')), node('GunHull', collider=lump), barrel, eject, pos=(0, 1.55, 0)))))
    mu.write(f'{out}/ship_gun.mu', 'ship_gun', root, mine, textures); back = mu.read(f'{out}/ship_gun.mu'); assert not back['leftover'] and [n['name'] for n, _ in mu.walk(back['root'])] == [n['name'] for n, _ in mu.walk(root)]; print('ship_gun.mu:', [m['name'] for m in back['materials']])


SHIP_STARTS = dict(ww1='cal:102 bar:50 mount:ship house:bare drive:hand tilt:20', interwar='cal:120 bar:45 mount:ship house:shield drive:hand tilt:40', ww2early='cal:120 bar:45 nx:2 mount:ship house:shield drive:elec tilt:40', ww2late='cal:127 bar:38 mount:ship house:box drive:hyd tilt:85', postwar='cal:127 bar:38 nx:2 mount:ship house:box drive:hyd tilt:85')


def ship(era, k):
    """A ship's mount: the turret's part on another frame, without a seat, without a fairing, and no water of its own: the ship floats for it."""
    one = gun(era, k); tur = turret(era, k, 'remote'); swing = tur[tur.index('\tMODULE\n\t{\n\t\tname = ModuleTurret\n'):tur.index('\tMODULE\n\t{\n\t\tname = ModuleWeapon\n')]
    for a, b in ((f'name = kerbachDesign_gun_{era}\n', f'name = kerbachShipGun_{era}\n'), ('Parts/gun_design\n', 'Parts/ship_gun\n'), (f'Designed Gun ({ERAS[era][0]})', f'Designed Ship Gun ({ERAS[era][0]})'), ('bdacategory = Guns', 'bdacategory = Gun turrets'), ('TechRequired = precisionEngineering\n\tentryCost = 350\n\tcost = 200\n', 'TechRequired = precisionEngineering\n\tentryCost = 2500\n\tcost = 3300\n'),
            (f'\t\tdesign = {ERAS[era][1]}\n', f'\t\tdesign = belt:HE {SHIP_STARTS[era]}\n\t\tkind = 5\n'), ('\tmass = 0.03\n', '\tmass = 18\n\tbuoyancy = 0\n\tbreakingForce = 1E+07\n\tbreakingTorque = 1E+07\n'), ('maxTargetingRange = 4500', 'maxTargetingRange = 16000'), ('maxEffectiveDistance = 2800', 'maxEffectiveDistance = 9000'), ('autoProxyTrackRange = 1200', 'autoProxyTrackRange = 3000'),
            # the last three: attached by surface, fuel may pass, and a rigid joint: bolted to the deck
            ('node_attach = 0.0, 0.0, 0.0, 0.0, -1.0, 0.0, 0\n', 'node_attach = 0.0, 0.0, 0.0, 0.0, -1.0, 0.0, 0, 1, 1, 1\n'),
            ('\tMODULE\n\t{\n\t\tname = ModuleWeapon\n', swing+'\tMODULE\n\t{\n\t\tname = ModuleWeapon\n')): assert one.count(a) == 1, a; one = one.replace(a, b)
    one = re.sub(r'(?m)^\tdescription = .*', '\tdescription = One or two long guns of 100 to 150 mm on a mount for a ship\'s deck, of your own design. The ship designer puts them on deck and aims them clear of her own bridge. Standing on anything else, it takes its shells from a self-filling ammo box. Warranty void if the ship is smaller than the gun.', one)
    return re.sub(r'(?m)^\ttags = .*', '\ttags = gun turret ship naval navy deck mount destroyer designer custom caliber weapon cannon artillery kerbach', one)


# ships' ammunition has names of its own: a 120 mm round for a ship's gun weighs less than the tank's of that caliber. mm: kg of a whole round, as Naval in GunDesign (ShipMount.cs)
NAVAL = {102: 28.8, 120: 36.5, 127: 37.7, 150: 68.8}


def ship_ammo(mm):
    known = sorted(NAVAL); j = 1
    while j < len(known)-1 and known[j] < mm: j += 1
    a, b = known[j-1], known[j]; kg = NAVAL[a]*(NAVAL[b]/NAVAL[a])**(math.log(mm/a)/math.log(b/a)); one = ammo(mm)
    return re.sub(r'density = .*', f'density = {kg/1000:.6f}', one.replace(f'Kerbach{mm*10}Ammo', f'KerbachShip{mm}Ammo').replace(f'title = {mm:g} mm Ammo', f'title = {mm:g} mm Ship Shells'))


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
	TechRequired = {TECH.get(name, 'precisionEngineering')}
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
    one, n = re.subn(r'\tRESOURCE\n\t\{\n(?:\t\t.*\n)*\t\}\n', '', one); assert n == 1        # no rounds of its own: KSP would add them to those in a craft file
    one = one[:one.index('\tMODULE:NEEDS[TweakScale]')]+'\tMODULE\n\t{\n\t\tname = KerbachAmmoBox		// KerbachGunDesigner.dll\n\t\tusual = 23\n\t}\n}\n// Its own slider sets its size. TweakScale gives a slider to every part that has none, and the two would fight.\n@PART[kerbachAmmo_auto]:BEFORE[TweakScale]:NEEDS[TweakScale]\n{\n\t%tweakscale_ignore = true\n}\n'
    return one


if __name__ == '__main__':
    from strategy_tags import tagged; root = sys.argv[1]
    if '--ship' in sys.argv: ship_frame(root+'/Parts'); sys.exit()
    if '--frame' in sys.argv: dict(gun=frame, turret=turret_frame, interior=interior_frame)[sys.argv[-1]](root+'/Parts'); sys.exit()
    if '--cfg' not in sys.argv:
        import subprocess; [subprocess.run([sys.executable, __file__, root, '--frame', f], check=True) for f in ('gun', 'turret', 'interior')]        # the .mu add-on can only be started once per run
    ship_frame(root+'/Parts')
    open(root+'/Spaces/turret_iva_designed.cfg', 'w').write(INTERIOR+INTERIOR[INTERIOR.index('INTERNAL'):].replace('kerbachTurret_designed', 'kerbachTurret_designed2').replace(SEAT, SEAT+SEAT.replace('= Seat', '= Seat2'))+LOADER)
    note = '// Written by toolkit/gun_designer_parts.py. Needs BDArmory Plus and Module Manager; skipped without them.\n'
    open(root+'/Parts/designed_guns.cfg', 'w').write(tagged(note+''.join(gun(e, k) for k, e in enumerate(ERAS))+''.join(loaded(e, k) for k, e in enumerate(ERAS))+''.join(turret(e, k, q) for q in TURRETS for k, e in enumerate(ERAS))+''.join(ship(e, k) for k, e in enumerate(ERAS))+''.join(option(*o) for o in OPTIONS)))
    open(root+'/Ammo/designed_ammo.cfg', 'w').write(tagged(note+box(root)+''.join(map(ammo, calibers()))+''.join(map(ship_ammo, range(100, 151)))))
    print(len(ERAS), 'guns,', len(OPTIONS), 'options,', len(calibers()), 'calibers with ammunition of their own')
