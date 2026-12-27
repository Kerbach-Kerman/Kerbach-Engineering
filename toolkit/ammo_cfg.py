"""Writes ammo_boxes.cfg (the parts) and ammo_types.cfg (cartridges and shells). Usage: python ammo_cfg.py OUTDIR
Part names start with kerbachAmmo_, not kerbach_, so the engines' recolor file leaves the boxes alone."""
import sys
from ammo_data import BOXES
from strategy_tags import tagged
def cfg(box):
    return f"""PART:NEEDS[BDArmory]
{{
	name = kerbachAmmo_{box.id}
	module = Part
	author = Kerbach Engineering
	MODEL
	{{
		model = KerbachEngineering/Ammo/ammo_{box.id}
	}}
	rescaleFactor = 1
	node_attach = 0.0, 0.0, 0.0, 0.0, -1.0, 0.0, 0
	attachRules = 0,1,0,1,1
	TechRequired = precisionEngineering
	entryCost = 200
	cost = {box.cost}
	category = none
	bdacategory = Ammo
	subcategory = 0
	bulkheadProfiles = srf
	title = {box.title} Ammo Box
	manufacturer = Kerbach Engineering
	description = A steel box with {box.rounds} rounds of {box.title} ammunition for {box.guns}. Choose armor-piercing or high-explosive on the gun, not here.
	tags = kerbach ammo ammunition box {box.id} {box.title.lower().replace('.', '')} {box.guns.lower().replace(',', '')} ww2
	mass = 0.005
	dragModelType = default
	maximum_drag = 0.2
	minimum_drag = 0.2
	angularDrag = 2
	crashTolerance = 7
	maxTemp = 3600
	RESOURCE
	{{
		name = {box.ammo}
		amount = {box.rounds}
		maxAmount = {box.rounds}
	}}
	MODULE
	{{
		name = ModuleCASE
		CASELevel = 0
	}}
	MODULE
	{{
		name = CFEnable
	}}
	MODULE
	{{
		name = HitpointTracker
		ArmorThickness = 10
		maxHitPoints = 200
		ExplodeMode = Never
	}}
	MODULE:NEEDS[TweakScale]
	{{
		name = TweakScale
		type = surface
		minScale = 0.25
		maxScale = 4
		defaultScale = 1
		scaleFactors = 0.5, 1, 2, 4
		incrementSlide = 0.05, 0.1, 0.2
		scaleNames = Half, Full, Double, Quadruple
	}}
}}
"""
def ammo(b): return f"""RESOURCE_DEFINITION:NEEDS[BDArmory]
{{
	name = {b.ammo}
	title = {b.title} Ammo
	density = {b.grams/1e6:.6f}
	flowMode = STACK_PRIORITY_SEARCH
	transfer = PUMP
	isTweakable = true
}}
"""
def shell(s): 
    color = '255, 60, 10, 160' if s.tnt else '255, 190, 40, 160' if s.fire else '255, 235, 170, 140'
    return f"""BULLET
{{
	name = {s.name}
	DisplayName = {s.label}
	caliber = {s.caliber}
	bulletVelocity = {s.speed}
	bulletMass = {s.mass}
	explosive = {'Shaped' if 'HEAT' in s.name else 'Standard' if s.tnt else 'None'}
	incendiary = {s.fire}
	tntMass = {s.tnt}
	fuzeType = {'Impact' if s.tnt else 'None'}
	apBulletMod = {s.ap}
	projectileCount = 1
	bulletDragTypeName = AnalyticEstimate
	projectileColor = {color}
	fadeColor = False
	startColor = {color}
}}
"""
if __name__ == '__main__':
    note = '// Written by ammo_cfg.py from ammo_data.py. Needs BDArmory Plus and Module Manager; skipped without them.\n'
    open(sys.argv[1]+'/ammo_boxes.cfg', 'w').write(tagged(note+''.join(cfg(b) for b in BOXES)))
    open(sys.argv[1]+'/ammo_types.cfg', 'w').write(note+'// Cartridges. The .50 cal and 23x152 boxes use the ammo types that BDArmory already has.\n'+''.join(ammo(b) for b in BOXES if b.grams)+'// Shells, for bulletType in the guns. Keep the plain name BULLET: BDArmory reads them before Module Manager runs, so with :NEEDS[...] it never sees them and the guns will not fire.\n'+''.join(shell(s) for b in BOXES for s in b.shells))
