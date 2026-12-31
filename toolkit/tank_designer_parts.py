"""The parts behind the tank designer (plugin/tankpart): hull, turret or casemate, track, their seats and the ammunition for calibers that no other gun has.

python tank_designer_parts.py GameData/KerbachEngineering     writes Parts/tank_hull.mu, tank_turret.mu, tank_track.mu, tank_iva.mu, Parts/designed_tanks.cfg, Spaces/tank_iva.cfg, Ammo/tank_ammo.cfg
The .mu files are only frames: named objects that the plugin fills. All axes are KSP's: nose +y, right +x, roof -z; what hangs under "turretBase" or "TrackBase" is upright instead (up +y, ahead +z).
Every painted object is called Skin, so that the plugin can paint the whole tank at once (TankPiece.cs, Dress).
The parts' names begin with kerbachTankDesign_: kerbachTank_ and kerbachDesign_ belong to patches for guns and aircraft. NEVER "armor" in a tank part's name: BDArmory then takes it for a plate."""
import math, os, re, struct, sys
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import yj93_mufile as mu
from gun_designer_parts import calibers, weight, SHARED
Q = math.sqrt(.5); UPRIGHT = (-Q, 0, 0, Q)          # y to -z, z to y
START = 'Sherman M4A1'; HULL_SEATS, TURRET_SEATS = 2, 3


def node(name, *children, **more): return dict(name=name, children=list(children), **more)


def lump(size=.05):
    """A small four-sided body: something to see until the plugin has filled the object."""
    v = [(0, size, 0), (size, -size, -size), (-size, -size, -size), (0, -size, size)]; f = [(0, 1, 2), (0, 3, 1), (0, 2, 3), (1, 3, 2)]
    return dict(verts=v, normals=[tuple(c/math.sqrt(sum(x*x for x in p)) for c in p) for p in v], uv=[(.5, .5)]*4, tangents=[(1, 0, 0, 1)]*4, tris=f)


def metal(name): return node(name, mesh=lump(), materials=[0])
def skin(): return node('Skin', mesh=lump(), materials=[1])
def solid(name): return node(name, collider=lump(.1))
def door(): return node('airlock', collider=lump(.12), trigger=1, tag='Airlock', layer=21)


PLAIN = [('_Color', 0, (1, 1, 1, 1)), ('_SpecColor', 0, (.5, .5, .5, 1)), ('_Shininess', 3, .35)]
MATERIALS = [dict(name='kerbach', shader='KSP/Bumped Specular', props=PLAIN+[('_MainTex', 4, 0), ('_BumpMap', 4, 1)]), dict(name='kerbach_tank', shader='KSP/Bumped Specular', props=PLAIN+[('_MainTex', 4, (2, .25)), ('_BumpMap', 4, (3, .25))])]
TEXTURES = [('kerbach', 0), ('kerbach_NRM', 1), ('kerbach_tank', 0), ('kerbach_tank_NRM', 1)]


def models(out):
    def write(name, children, materials=MATERIALS, textures=TEXTURES, layer=0):
        root = node(name, *children)
        if layer:
            for n, _ in mu.walk(root): n['layer'] = layer
        mu.write(f'{out}/{name}.mu', name, root, materials, textures); back = mu.read(f'{out}/{name}.mu'); assert not back['leftover'] and [n['name'] for n, _ in mu.walk(back['root'])] == [n['name'] for n, _ in mu.walk(root)]; print(name, sum(1 for _ in mu.walk(root)), 'objects')
    write('tank_hull', [metal('Core'), skin(), solid('Hull'), door()])
    wheel = lambda name: node(name, metal(name+'Metal'), skin())
    write('tank_track', [solid('Hull'), node('TrackBase', metal('Belt'), metal('Arms'), wheel('Wheel'), wheel('Drive'), wheel('Idler'), metal('Roller'), rot=UPRIGHT)])
    # flash and smoke come from the turret of the aircraft guns; the last four bytes are the number of their material
    old = mu.read(out+'/turret_design.mu'); puffs = [n['particles'] for n, _ in mu.walk(old['root']) if 'particles' in n]; assert len(puffs) == 2
    muzzles = [node('muzzleTransform', particles=p[:286]+struct.pack('<i', 2+i), pos=(0, 0, z)) for i, (p, z) in enumerate(zip(puffs, (.16, .30)))]
    fire = [dict(name=n, shader=s, props=[('_Color', 0, (c,)*4), ('_InvFade', 3, 1.), ('_MainTex', 4, t)]) for n, s, c, t in (('kerbach_flash', 'KSP/Particles/Additive', .5, 4), ('kerbach_smoke', 'KSP/Particles/Alpha Blended', .25, 5))]
    write('tank_turret', [node('turretBase', node('yawTransform', node('Body', metal('Core'), skin(), solid('Hull'), door()), node('pitchTransform', node('Mantlet', metal('MantletMetal'), skin()), node('Slide', metal('Tube'), skin()), solid('GunHull'),
        node('Barrel', node('fireTransform'), *muzzles), node('shellEject', rot=(-Q, 0, 0, Q)))), rot=UPRIGHT)], MATERIALS+fire, TEXTURES+[('kerbach_flash', 0), ('kerbach_smoke', 0)])
    # inside: seats side by side and a lamp. Nobody sees a tank's inside yet, but a seat gives its kerbal a portrait
    lamp = next(n['light'] for n, _ in mu.walk(mu.read(out+'/turret_iva_designed.mu')['root']) if 'light' in n)
    write('tank_iva', [node(f'Seat{i+1}', pos=((i-1)*.95, -.4, 0)) for i in range(3)]+[node('Lamp', light=lamp, pos=(0, .5, .9)), metal('Wall')], MATERIALS[:1], TEXTURES[:2], 20)


def part(name, title, text, model, tags, mass, cost, extra, category='none', crew=0, joints='', rules='1,0,1,1,0', points=60):
    return f'''PART:NEEDS[BDArmory]
{{
	name = kerbachTankDesign_{name}
	module = Part
	author = Kerbach Engineering
	MODEL
	{{
		model = KerbachEngineering/Parts/{model}
	}}
	rescaleFactor = 1
{joints}	attachRules = {rules}
	TechRequired = advancedMotors
	entryCost = 2000
	cost = {cost}
	category = {category}
	subcategory = 0
	bulkheadProfiles = size2
	title = {title}
	manufacturer = Kerbach Engineering
	description = {text}
	tags = {tags}
	mass = {mass}
{f"	CrewCapacity = {crew}" if crew else "	// no seats"}
	dragModelType = default
	maximum_drag = 0.2
	minimum_drag = 0.2
	angularDrag = 2
	crashTolerance = {points}
	breakingForce = 20000
	breakingTorque = 20000
	maxTemp = 3600
	fuelCrossFeed = True
{extra}}}
// Its own window sets its size. TweakScale gives a slider to every part that has none, and the two would fight.
@PART[kerbachTankDesign_{name}]:BEFORE[TweakScale]:NEEDS[TweakScale]
{{
	%tweakscale_ignore = true
}}
'''


def module(name, **fields): return '\tMODULE\n\t{\n\t\tname = '+name+'\n'+''.join(f'\t\t{k} = {v}\n' for k, v in fields.items())+'\t}\n'


def hits(points, plate): return module('HitpointTracker', maxHitPoints=points, ArmorThickness=plate, maxSupportedArmor=500, SelectedArmorType='Mild Steel', ExplodeMode='Never')


def parts():
    note = '// Written by toolkit/tank_designer_parts.py. Needs BDArmory Plus and Module Manager; skipped without them. The plugin is KerbachTanks.dll.\n// Only the hull stands in the parts list. Its window adds the turret and the tracks.\n'
    mine = lambda name, **k: '\t// before ModuleTurret and ModuleWeapon, whose figures it sets: KSP starts modules in this order\n'+module(name, **k)
    inside = lambda which: f'\tINTERNAL\n\t{{\n\t\tname = kerbachTank_{which}\n\t}}\n'
    gun = module('ModuleTurret', yawTransformName='yawTransform', pitchTransformName='pitchTransform', baseTransformName='turretBase', yawSpeedDPS=20, pitchSpeedDPS=15, minPitch=-8, maxPitch=25, yawRange=360, smoothRotation='true', smoothMultiplier=10)
    gun += module('ModuleWeapon', shortName='Tank Gun', fireTransformName='fireTransform', muzzleTransformName='muzzleTransform', shellEjectTransformName='shellEject', hasDeployAnim='false', hasFireAnimation='false', roundsPerMinute=10, maxDeviation=.06,
        maxEffectiveDistance=4000, maxTargetingRange=6000, weaponType='ballistic', bulletType='12.7mmBullet', ammoName='75mmWW2Ammo', requestResourceAmount=1, shellScale=1.8, hasRecoil='true', onlyFireInRange='true', bulletDrop='true', useRippleFire='false', tracerLength=0, tracerDeltaFactor=2.75,
        tracerInterval=0, autoProxyTrackRange=2500, fireSoundPath='KerbachEngineering/Sounds/gun_big75_shot', overheatSoundPath='BDArmory/Parts/50CalTurret/sounds/turretOverheat', oneShotSound='true', soundRepeatTime=0, maxHeat=3600, heatPerShot=1, heatLoss=1000, explModelPath='BDArmory/Models/explosion/30mmExplosion', explSoundPath='BDArmory/Sounds/subExplode')
    return note+part('hull', 'Designed Tank', 'A tank of your own design. Place this hull and the turret and tracks come with it, together with a window for size, plates, gun, crew, engine and tracks. Starts from real tanks if you like. Build it in the spaceplane hangar, where it stands on its tracks. Warranty void if parked on a colleague.', 'tank_hull',
            'tank hull chassis designer custom armored vehicle panzer track casemate destroyer ground rover command kerbach', 20, 1500,
            module('KerbachTankHull', paint='Dark green')+hits(700, 40)+module('ModuleCommand', minimumCrew=1)+inside('hull'), 'Pods', HULL_SEATS, '\tnode_stack_turret = 0.0, 0.0, -0.7, 0.0, 0.0, -1.0, 3\n\tnode_stack_trackL = -0.9, 0.0, 0.3, -1.0, 0.0, 0.0, 3\n\tnode_stack_trackR = 0.9, 0.0, 0.3, 1.0, 0.0, 0.0, 3\n\tvesselType = Rover\n') \
        + part('turret', 'Designed Tank Turret', 'The turret or casemate of a designed tank, with its gun and ammunition. The tank designer puts it on the hull.', 'tank_turret', 'tank turret casemate gun designer kerbach', 6, 900,
            mine('KerbachTankTurret')+gun+hits(400, 60)+inside('turret'), 'none', TURRET_SEATS, '\tnode_stack_bottom = 0.0, 0.0, 0.0, 0.0, 0.0, 1.0, 3\n').replace('\tcategory = none\n', '\tcategory = none\n\tbdacategory = Gun turrets\n') \
        + part('track', 'Designed Tank Track', 'One track of a designed tank, with its wheels and springs. The tank designer puts a pair on the hull.', 'tank_track', 'tank track wheel suspension designer kerbach', 2, 300, module('KerbachTankTrack')+hits(200, 15), 'none', 0, '\tnode_stack_side = -0.2, 0.0, 0.0, -1.0, 0.0, 0.0, 3\n')


def seats():
    seat = lambda i: f'\tMODULE\n\t{{\n\t\tname = InternalSeat\n\t\tseatTransformName = Seat{i}\n\t\tallowCrewHelmet = true\n\t}}\n'
    return '// The seats of a designed tank, for the portraits. Written by toolkit/tank_designer_parts.py\n'+''.join(f'INTERNAL\n{{\n\tname = kerbachTank_{n}\n\tMODEL\n\t{{\n\t\tmodel = KerbachEngineering/Parts/tank_iva\n\t}}\n'+''.join(map(seat, range(1, k+1)))+'}\n' for n, k in (('hull', HULL_SEATS), ('turret', TURRET_SEATS)))


def ammo():
    """Whole millimetres from 8 to 152 that neither the finished guns nor the aircraft guns' designer has. TankShells.cs works out the same names."""
    have = {float(c) for c in calibers()} | {float(c) for c in SHARED}; mine = [c for c in range(8, 153) if c not in have]
    kg = lambda c: weight(c) if c <= 120 else 38*(c/120)**2.6
    return mine, '// Ammunition of designed tanks, for calibers that no other gun has. Written by toolkit/tank_designer_parts.py\n'+''.join(f'RESOURCE_DEFINITION:NEEDS[BDArmory]\n{{\n\tname = Kerbach{c*10}Ammo\n\ttitle = {c} mm Ammo\n\tdensity = {kg(c)/1000:.6f}\n\tflowMode = STACK_PRIORITY_SEARCH\n\ttransfer = PUMP\n\tisTweakable = true\n}}\n' for c in mine)


if __name__ == '__main__':
    from strategy_tags import tagged; root = sys.argv[1]; models(root+'/Parts')
    save = lambda name, text: open(f'{root}/{name}', 'w', encoding='utf-8', newline='\n').write(text)
    save('Parts/designed_tanks.cfg', tagged(parts())); save('Spaces/tank_iva.cfg', seats()); mine, text = ammo(); save('Ammo/tank_ammo.cfg', text); print(len(mine), 'calibers of ammunition:', mine)
