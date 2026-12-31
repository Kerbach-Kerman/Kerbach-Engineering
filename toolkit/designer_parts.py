"""The parts behind the engine designer (plugin/engines/DesignedEngine.cs), which are never in the parts list themselves.

python designer_parts.py OUT/Parts    writes engine_design.mu and the .cfg files (needs Blender's bpy). Afterwards: strategy_tags.py, as for every part.
engine_design.mu is only a frame: named objects with a grain of a mesh, the propeller's two animations, one collision shape. The plugin fills them.
One part for each layout and era, because a part has one set of tags, one place in the tech tree and one name for a strategy mod to unlock.
Option parts do nothing. The window greys out an option while its part can't be had, so a tech tree or a strategy mod unlocks options like parts."""
import os, re, sys
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
PARTS = os.path.join(HERE, '../GameData/KerbachEngineering/Parts')
# era word: title, the engine whose place in the tech tree it takes, and whose sounds unless its layout names another
ERAS = dict(ww1=('WWI', 'clerget9b'), interwar=('Interwar', 'jupiter7'), ww2early=('Early WWII', 'r1820'), ww2late=('Late WWII', 'r2800'), postwar=('Postwar', 'r3350'))
# part name: value of "layout" in EngineDesign.cs, title, what it is, engines instead of those in ERAS
LAYOUTS = dict(radial=('Radial', 'Radial', 'cylinders in a circle', {}),
    v=('V', 'V', 'two banks of cylinders in a V shape', dict(ww1='liberty', interwar='kestrel', ww2early='merlin3', ww2late='merlin')),
    invv=('InvV', 'Upside-Down V', 'two banks of cylinders that hang below the crankshaft', dict(ww1='liberty', interwar='bmw6', ww2early='db605', ww2late='jumo213')))
# name, title, era, in the tech node of
OPTIONS = [('supercharger1', 'Supercharger, One Stage', 'ww2early'), ('supercharger2', 'Supercharger, Two Stages', 'ww2late'), ('turbo1', 'Turbocharger', 'ww2late'), ('turbo2', 'Two Turbochargers', 'postwar'),
    ('coolingFlaps', 'Cooling Flaps', 'ww2early'), ('coolingFan', 'Cooling Fan', 'ww2late'), ('radiatorChin', 'Radiator Under the Chin', 'interwar'), ('radiatorRing', 'Ring Radiator', 'ww2late'), ('radiatorAway', 'Radiator Elsewhere', 'interwar'),
    ('propellerMiddle', 'Propeller in the Middle', 'postwar'), ('engineInside', 'Engine Inside the Fuselage', 'ww2early'), ('contra', 'Contra-Rotating Propellers', 'postwar'), ('blades1', 'One-Blade Propeller', 'ww2early'), ('blades3', 'Three-Blade Propeller', 'interwar'),
    ('blades4', 'Four-Blade Propeller', 'ww2early'), ('blades5', 'Five-Blade Propeller', 'ww2late'), ('blades6', 'Six-Blade Propeller', 'postwar')]


def frame(out):
    from propkit import start, radial_mat, Mesh, empty, hull, finish, animate
    root, mat = start('engine_design'); radial = radial_mat('kerbach_radial', 'KSP/Specular'); blur = radial_mat('kerbach_blur', 'KSP/Alpha/Translucent')
    def grain(name, m, parent): k = Mesh(0); k.box('iron', 0, .05, 90, (.02, .02, .02), .002); return k.obj(name, m, parent)
    for n in ('Core', 'Bare', 'Cowl'): grain(n, mat, root)
    grain('Cylinders', radial, root); hold = empty('PropAnim', parent=root)
    for n in ('', '2'):
        spin = empty('PropSpin'+n, parent=hold); grain('Hub'+n, mat, spin); grain('Blades'+n, radial, spin); grain('Blur'+n, blur, spin)
    hull(root, 'Hull', [(-.5, .3), (0, .3)], 0, 12); empty('exhaustTransform', (0, 0, 0), 180, root)
    f = f'{out}/engine_design.mu'; finish(root, 0, f, 0); animate(f, 'design')


def block(text, name):
    """One node of a .cfg with its braces, from the first line with that name."""
    at = re.search(r'(?m)^\t'+name+r'\s*$', text).start(); return text[at:re.compile(r'(?m)^\t\}').search(text, at).end()]


def engine(layout, era):
    kind, title, about, likes = LAYOUTS[layout]; when, like = ERAS[era]; tech = open(f'{PARTS}/{like}.cfg').read(); like = likes.get(era, like); old = open(f'{PARTS}/{like}.cfg').read(); get = lambda k: re.search(r'(?m)^\t+'+k+r' = (\S+)', old)[1]
    return f'''PART
{{
	name = kerbachDesign_{layout}_{era}
	module = Part
	author = Kerbach Engineering
	MODEL
	{{
		model = KerbachEngineering/Parts/engine_design
	}}
	rescaleFactor = 1
	// the plugin moves these with the design and takes away the one that is not in use
	node_stack_bottom = 0.0, 0.0, 0.0, 0.0, -1.0, 0.0, 1
	node_stack_top = 0.0, 0.0, 0.0, 0.0, 1.0, 0.0, 1
	node_attach = 0.0, 0.5, -0.7, 0.0, 0.0, 1.0, 1
	attachRules = 1,1,1,1,0
	TechRequired = {re.search(r'TechRequired = (.*)', tech)[1]}
	entryCost = {re.search(r'entryCost = (.*)', tech)[1]}
	cost = 800
	category = Engine
	subcategory = 0
	title = Designed {title} Engine ({when})
	manufacturer = Kerbach Engineering
	description = An engine of your own design, {about}. Right-click it and press Design engine to choose its cylinders, supercharger, cooling, propeller and cowling. It brings its own air intake. If it doesn't work, we know who drew it.
	mass = 1.4
	emissiveConstant = 0.8
	dragModelType = default
	maximum_drag = 0.2
	minimum_drag = 0.2
	angularDrag = 2
	crashTolerance = 7
	maxTemp = 2000
	bulkheadProfiles = size1, srf
	tags = aircraft propeller prop piston {layout} engine designer kerbach
	MODULE
	{{
		name = ModuleEnginesFX
		engineID = Cruise
		thrustVectorTransformName = thrustTransform
		exhaustDamage = False
		ignitionThreshold = 0.1
		minThrust = 0
		maxThrust = 25
		heatProduction = 10
		useEngineResponseTime = True
		engineAccelerationSpeed = {get('engineAccelerationSpeed')}
		engineDecelerationSpeed = 0.6
		fxOffset = 0, 0, 0
		flameoutEffectName = flameout
		powerEffectName = running_thrust
		engageEffectName = engage
		disengageEffectName = disengage
		spoolEffectName = running_turbine
		engineSpoolIdle = 0.05
		engineSpoolTime = 0.6
		EngineType = Turbine
		clampPropReceived = True
		PROPELLANT
		{{
			name = IntakeAir
			ignoreForIsp = True
			ratio = 13
		}}
		PROPELLANT
		{{
			name = LiquidFuel
			resourceFlowMode = STAGE_STACK_FLOW_BALANCE
			ratio = 1
			DrawGauge = True
		}}
		// thrust, fuel use and all three curves come from the design
		atmosphereCurve
		{{
			key = 0 19000 0 0
		}}
		atmChangeFlow = True
		useVelCurve = False
		useAtmCurve = True
		atmCurve
		{{
			key = 0 0 1 1
			key = 1 1 1 1
		}}
		useVelCurveIsp = True
		velCurveIsp
		{{
			key = 0 1 -1 -1
			key = 1 0.01 0 0
		}}
	}}
	MODULE
	{{
		name = FXModuleAnimateThrottle
		animationName = designSpin
		layer = 1
		dependOnEngineState = True
		dependOnThrottle = True
		responseSpeed = 0.1
		weightOnOperational = True
		affectTime = False
		baseAnimSpeed = 2
		baseAnimSpeedMult = 1.8
		playInEditor = False
		animWrapMode = 2
	}}
	MODULE
	{{
		name = FXModuleAnimateThrottle
		animationName = designSwap
		layer = 2
		dependOnEngineState = True
		dependOnThrottle = True
		responseSpeed = 0.3
	}}
	MODULE
	{{
		name = ModuleResourceIntake
		resourceName = IntakeAir
		checkForOxygen = true
		area = 0.0042
		intakeSpeed = 15
		intakeTransformName = Intake
		machCurve
		{{
			key = 1 1 0 0
			key = 1.5 0.9 -0.4 -0.4
			key = 2.5 0.4 -0.6 -0.6
			key = 3.5 0 0 0
		}}
	}}
	RESOURCE
	{{
		name = IntakeAir
		amount = 1
		maxAmount = 1
	}}
	MODULE
	{{
		name = ModuleAlternator
		RESOURCE
		{{
			name = ElectricCharge
			rate = 1
		}}
	}}
{block(old, 'EFFECTS')}
	MODULE
	{{
		name = KerbachDesignedEngine		// KerbachEngines.dll
		layout = {kind}
		era = {list(ERAS).index(era)}
	}}
	MODULE
	{{
		name = KerbachEngineMount
		family = propeller
		designed = true
		layout = {'V' if kind == 'InvV' else kind}
	}}
}}
'''


def option(name, title, era):
    old = open(f'{PARTS}/{ERAS[era][1]}.cfg').read()
    return f'''PART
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
	TechRequired = {re.search(r'TechRequired = (.*)', old)[1]}
	entryCost = 0
	cost = 0
	category = Engine
	subcategory = 0
	title = Engine Option: {title}
	manufacturer = Kerbach Engineering
	description = Not a part to build with: once you have this, the engine designer offers it.
	mass = 0.01
	dragModelType = default
	maximum_drag = 0.2
	minimum_drag = 0.2
	angularDrag = 2
	crashTolerance = 7
	maxTemp = 2000
	tags = engine designer option kerbach
}}
'''


if __name__ == '__main__':
    out = sys.argv[1]; os.makedirs(out, exist_ok=True); from strategy_tags import tagged
    if '--cfg' not in sys.argv: frame(out)
    for l in LAYOUTS: open(f'{out}/designed_{l}.cfg', 'w').write(tagged('\n'.join(engine(l, e) for e in ERAS)))
    open(f'{out}/designed_options.cfg', 'w').write(tagged('// Never in the parts list. A strategy mod names these to unlock options of the engine designer: see designer_parts.py\n'+'\n'.join(option(*o) for o in OPTIONS)))
    print(len(LAYOUTS)*len(ERAS), 'engines,', len(OPTIONS), 'options')
