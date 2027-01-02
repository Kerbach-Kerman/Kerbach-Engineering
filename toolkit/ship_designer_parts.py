"""The part behind the ship designer (plugin/shippart): one hull that is a whole ship.

python ship_designer_parts.py GameData/KerbachEngineering     writes Parts/ship_hull.mu, Parts/kerbach_ship_plate.png, Parts/kerbach_ship_deck.png, Parts/kerbach_ship_arctic.png, Parts/kerbach_ship_foam.png and Parts/designed_ships.cfg
The .mu is only a frame: named objects that the plugin fills (ShipPart.cs). Axes: nose +y, right +x, roof -z; the part's origin is the ship's centre of mass, HullFrame stands on the keel amidships.
The pictures are gray: the plugin colors each surface (ShipPaint). Only the arctic camouflage has its own colors; the plugin puts it on by itself. They repeat every 24 m, the camouflage every 128, because the corners carry their place on the picture in metres.
NEVER "armor" in the part's name: BDArmory then takes it for a plate."""
import math, os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import numpy as np
from PIL import Image
import yj93_mufile as mu
# each surface: picture, its size in metres, shine
SKINS = dict(bottom=(0, 24, .1), band=(0, 24, .15), side=(0, 24, .2), house=(0, 12, .2), deck=(1, 12, .05), dark=(0, 24, .05), steel=(0, 12, .15), line=(0, 24, .05), mark=(0, 24, .05), wire=(0, 24, .05), bronze=(0, 24, .5))
TEXTURES = [('kerbach_ship_plate', 0), ('kerbach_ship_deck', 0)]


def node(name, *children, **more): return dict(name=name, children=list(children), **more)


def lump(size=.05):
    """A small four-sided body: something to see until the plugin has filled the object."""
    v = [(0, size, 0), (size, -size, -size), (-size, -size, -size), (0, -size, size)]; f = [(0, 1, 2), (0, 3, 1), (0, 2, 3), (1, 3, 2)]
    return dict(verts=v, normals=[tuple(c/math.sqrt(sum(x*x for x in p)) for c in p) for p in v], uv=[(.5, .5)]*4, tangents=[(1, 0, 0, 1)]*4, tris=f)


def model(out):
    children = [node('Ship_'+s, mesh=lump(), materials=[i]) for i, s in enumerate(SKINS)]+[node('Hull', collider=lump(.1))]
    materials = [dict(name='kerbach_ship_'+s, shader='KSP/Specular', props=[('_Color', 0, (.5, .54, .57, 1)), ('_SpecColor', 0, (shine, shine, shine, 1)), ('_Shininess', 3, .3), ('_MainTex', 4, (picture, 1/size))]) for s, (picture, size, shine) in SKINS.items()]
    root = node('ship_hull', node('HullFrame', *children, pos=(0, 0, 11))); f = f'{out}/ship_hull.mu'; mu.write(f, 'ship_hull', root, materials, TEXTURES); back = mu.read(f)
    assert not back['leftover'] and [n['name'] for n, _ in mu.walk(back['root'])] == [n['name'] for n, _ in mu.walk(root)]; print('ship_hull:', len(SKINS), 'surfaces')


def pictures(out):
    rng = np.random.default_rng(2); n = 1024
    def plates(name, size, step, seam, mottle, grain):
        px = n/size; y, x = np.mgrid[0:n, 0:n]/px; a, b = step; r = (y//b).astype(int); shifted = (x+(r % 2)*a/2) % size; c = (shifted//a).astype(int); k = rng.uniform(1-mottle, 1, (128, 64))[r % 128, c % 64]
        k = np.where(np.minimum(y % b, shifted % a) < 1.3/px, seam, k)*(1-abs(rng.normal(0, grain, (n, n)))); im = np.clip(k*255, 0, 255).astype('u1'); Image.fromarray(np.dstack([im]*3)).quantize(64).save(f'{out}/{name}.png', optimize=True); print(name, os.path.getsize(f'{out}/{name}.png')//1024, 'KB')
    def arctic(name, size=128, n=2048, rng=np.random.default_rng(11)):
        # large fields with straight, slanted edges in gray-white, pale blue and slate: each place belongs to the nearest of 46 points, measured along slanted ways; the tile closes on all sides. Mixed by eye, after no one ship. ESTIMATE
        px = n/size; y, x = np.mgrid[0:n, 0:n]/px; points = rng.uniform(0, size, (46, 2)); tone = rng.choice(3, 46, p=[.5, .3, .2]); best = np.full((n, n), 1e9); who = np.zeros((n, n), int)
        for i, (a, b) in enumerate(points): dx = (x-a+size/2) % size-size/2; dy = (y-b+size/2) % size-size/2; d = np.maximum(abs(dx*.8+dy*.6)*.75, abs(dx*.5-dy*.87)*1.15); near = d < best; best[near] = d[near]; who[near] = i
        # rolled by 66 m, so that a hull's height above the keel meets mostly the light fields
        a, b = 6.4, 2; r = (y//b).astype(int); shifted = (x+(r % 2)*a/2) % size; k = rng.uniform(.95, 1, (64, 20))[r % 64, (shifted//a).astype(int) % 20]; k = np.where(np.minimum(y % b, shifted % a) < 1/px, .87, k)
        im = np.clip(np.array([(203, 209, 212), (146, 164, 178), (88, 104, 120)], float)[tone[who]]*k[..., None], 0, 255).astype('u1'); Image.fromarray(np.roll(im, int(66*px), 0)).quantize(48, dither=0).save(f'{out}/{name}.png', optimize=True); print(name, os.path.getsize(f'{out}/{name}.png')//1024, 'KB')
    def foam(name, n=256, rng=np.random.default_rng(5)):
        # white all over; what shows is the alpha: torn streaks and bubbles, closed on all sides. Only for the wake (plugin/shippart/Wake.cs)
        def cloud(k): a = np.fft.fftfreq(n)[:, None]*n; b = np.fft.fftfreq(n)[None]*n; c = np.fft.ifft2(np.fft.fft2(rng.normal(size=(n, n)))*np.exp(-(a*a+b*b)/(2*k*k))).real; return c/c.std()
        a = np.clip(.5+.20*cloud(5)+.26*np.abs(cloud(14))-.22*np.abs(cloud(9))+.14*cloud(40), 0, 1)**1.3; Image.fromarray(np.dstack([np.full((n, n, 3), 255, 'u1'), (a*255).astype('u1')])).save(f'{out}/{name}.png', optimize=True); print(name, os.path.getsize(f'{out}/{name}.png')//1024, 'KB')
    foam('kerbach_ship_foam'); arctic('kerbach_ship_arctic'); plates('kerbach_ship_plate', 24, (6, 2), .84, .07, .008); plates('kerbach_ship_deck', 12, (6, .1875), .8, .16, .012)


def cfg():
    return '''// Written by toolkit/ship_designer_parts.py. Needs BDArmory Plus and Module Manager; skipped without them. The plugins are KerbachShips.dll and KerbachWater.dll.
// One part is the whole ship. Its window sets everything; the figures here are only what KSP shows before that.
PART:NEEDS[BDArmory]
{
	name = kerbachShipDesign_hull
	module = Part
	author = Kerbach Engineering
	MODEL
	{
		model = KerbachEngineering/Parts/ship_hull
	}
	rescaleFactor = 1
	node_attach = 0.0, 0.0, -14.0, 0.0, 0.0, -1.0, 1
	// she begins a craft; other parts stand on her
	attachRules = 0,0,1,1,0
	TechRequired = advancedMotors
	entryCost = 20000
	cost = 100000
	category = Pods
	subcategory = 0
	bulkheadProfiles = srf
	title = Designed Ship
	manufacturer = Kerbach Engineering
	description = A warship of your own design, in one part: aircraft carrier, destroyer or submarine. Its window sets hull, engines, weapons and everything inside, starting from real ships. She floats, steams, floods room by room, lists, burns and sinks; submarines dive, too. The main guns of a destroyer and the heavy guns of a carrier stand on deck as parts of their own and fire; all other guns and the torpedoes are only shapes so far.
	tags = ship carrier aircraft designer custom naval navy hull boat vessel sea warship destroyer submarine essex kerbach
	mass = 36960
	vesselType = Ship
	dragModelType = default
	maximum_drag = 0.2
	minimum_drag = 0.2
	angularDrag = 2
	buoyancy = 0
	crashTolerance = 2000
	breakingForce = 1E+09
	breakingTorque = 1E+09
	maxTemp = 3600
	maxPressure = 100000
	gTolerance = 1000
	fuelCrossFeed = True
	MODULE
	{
		name = ModuleCommand
		minimumCrew = 0
	}
	MODULE
	{
		name = KerbachShip
		paint = Haze gray
	}
	// in KerbachWater.dll; takes its hull from the module above
	MODULE
	{
		name = KerbachWater
	}
	MODULE
	{
		name = KerbachShipHangar
	}
	MODULE
	{
		name = KerbachShipParking
	}
	// orders for diving; quiet on every other kind of ship
	MODULE
	{
		name = KerbachSubmarine
	}
	// the ship counts her own hit points; BDArmory's bar only shows their share
	MODULE
	{
		name = HitpointTracker
		maxHitPoints = 500000
		ArmorThickness = 25
		maxSupportedArmor = 500
		SelectedArmorType = Mild Steel
		ExplodeMode = Never
	}
	// BDArmory's weapon manager and its pilot for ships, set to the reach of her own guns (m). Without figures of their own they stop at 2.5 and 4 km. The plugin tells the pilot her speed (ShipGuns.cs)
	MODULE
	{
		name = MissileFire
		gunRange = 9000
		guardRange = 16000
	}
	MODULE
	{
		name = BDModuleSurfaceAI
		SurfaceTypeName = Water
		MaxEngagementRange = 9000
		MinEngagementRange = 1500
		BroadsideAttack = True
	}
	RESOURCE
	{
		name = ElectricCharge
		amount = 100000
		maxAmount = 100000
	}
}
// Its own window sets its size. TweakScale gives a slider to every part that has none, and the two would fight.
@PART[kerbachShipDesign_hull]:BEFORE[TweakScale]:NEEDS[TweakScale]
{
	%tweakscale_ignore = true
}
'''


if __name__ == '__main__':
    from strategy_tags import tagged; root = sys.argv[1]; model(root+'/Parts'); pictures(root+'/Parts'); open(root+'/Parts/designed_ships.cfg', 'w', encoding='utf-8', newline='\n').write(tagged(cfg()))
