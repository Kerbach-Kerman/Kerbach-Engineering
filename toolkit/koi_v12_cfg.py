"""Writes the .cfg of the early V12s (koi_v12.py). Usage: python koi_v12_cfg.py OUTDIR [id ...]   (GameData/KerbachEngineering/Parts)
Taken from merlin.cfg (toolkit copy), with the sound section of the engine whose sounds are borrowed. Thrust standing still = .0642 kN x (horsepower x propeller diameter in m) ^ 2/3, as on the Merlin 61, less a tenth for the fixed two-blade propellers.
Bare weight = the engine's own dry weight and an estimated propeller; cowl and nacelle weights are estimates. Power at height: (m, share of takeoff power); above the last figure it falls with the air's density."""
import sys, os, re, math
from strategy_tags import tagged
from koi_v12_cowl import Cowl
from koi_v12 import ENGINES
G0 = 9.80665
# takeoff hp, propeller m, thrust factor, lb of fuel per hp and hour, bare t, cowl t, nacelle t, cost, sounds from, power at height, title, text, tags
DATA = dict(
 am38=(1578, 3.40, 1, .60, 1.08, .10, .16, 655, 'vk105', ((0, 1), (1650, .97), (3000, .86), (5000, .67), (7000, .51)), 'Mikulin AM-38 Propeller Engine',
  "Twelve very large cylinders, 47 litres, built to push an armoured attack aircraft along at treetop height. It gives 1,600 horsepower at takeoff and nearly all of it up to 1,700 metres; above that it is just heavy. The mouth on top of the cowl feeds the radiator, which on the real aircraft sits safely inside the armour. It brings its own air intake. Bolt the standard version to an Il-2 cockpit, or hang either nacelle version on a wing.",
  'aircraft propeller prop piston inline v12 mikulin am-38 am38 ilyushin il-2 il2 sturmovik soviet russian ussr engine nacelle cowl plane propuls'),
 am42=(1973, 3.60, 1, .60, 1.21, .10, .16, 830, 'vk105', ((0, 1), (1600, .885), (3000, .79), (5000, .62), (7000, .47)), 'Mikulin AM-42 Propeller Engine',
  "The AM-38's block pushed to 2,000 metric horsepower. Still a low-altitude engine: 1,770 are left at 1,600 metres and it fades quickly above. It drove the Il-10, the faster and sleeker follow-up to the Il-2, whose radiators moved into the armoured body and left the nose clean. It brings its own air intake. Bolt the standard version to an Il-2 cockpit, or hang either nacelle version on a wing.",
  'aircraft propeller prop piston inline v12 mikulin am-42 am42 ilyushin il-10 il10 il-2 il2 sturmovik soviet russian ussr engine nacelle cowl plane propuls'),
 merlin3=(880, 3.27, 1, .55, .80, .08, .13, 450, 'merlin', ((0, 1), (2000, 1.07), (4950, 1.17), (6500, 1.0), (8500, .78), (10500, .59)), 'Merlin III Propeller Engine',
  "The Merlin that fought the Battle of Britain: one supercharger with one speed, 880 horsepower at takeoff and 1,030 at 5,000 metres. Lighter and cheaper than the Merlin 61, and out of breath sooner. Three double ejector pipes a side add a little push. It wears the Hurricane's cowl with the carburettor's intake under the belly. Bolt the standard version to a Hurricane cockpit, or hang either nacelle version on a wing.",
  'aircraft propeller prop piston inline v12 merlin iii 3 hurricane hawker spitfire rolls royce rolls-royce british britain uk raf engine nacelle cowl plane propuls'),
 jumo211=(1184, 3.40, 1, .55, .81, .10, .15, 510, 'db605', ((0, 1), (1500, .93), (3000, .87), (5000, .79), (6500, .65), (8500, .48)), 'Junkers Jumo 211 Propeller Engine',
  "Twelve cylinders hanging upside down, so the pilot of a dive bomber sees over them. Germany built more of these than of any other aero engine of the war. 1,200 horsepower at takeoff, fuel injection that does not care which way is down, and the Stuka's big radiator bath under its chin. Bolt the standard version to a Ju 87 cockpit, or hang either nacelle version on a wing. The siren is not included.",
  'aircraft propeller prop piston inline inverted v12 junkers jumo 211 ju 87 ju87 stuka dive bomber german germany luftwaffe engine nacelle cowl plane propuls'),
 jumo213=(1726, 3.50, 1, .52, 1.13, .14, .21, 720, 'db605', ((0, 1), (2000, .97), (5500, .90), (8000, .68), (10500, .47)), 'Junkers Jumo 213A Propeller Engine',
  "The Jumo 211 made to turn faster: 3,250 revolutions, 1,726 horsepower at takeoff and still about 1,550 at 5,500 metres. On the real one, water and methanol sprayed into the supercharger raised that to 2,022 for a few minutes; that is not modelled here. Radiator and oil cooler form a ring behind the propeller, so an engine in a line passes for a radial. The round mouth on the right side feeds the supercharger. Bolt the standard version to an Fw 190 cockpit for the long-nosed D-9, or hang either nacelle version on a wing.",
  'aircraft propeller prop piston inline inverted v12 junkers jumo 213 213a focke wulf focke-wulf fw 190 fw190 d-9 dora annular ring radiator german germany luftwaffe engine nacelle cowl plane propuls'),
 bmw6=(740, 3.10, .9, .55, .61, .07, .12, 345, 'liberty', ((0, 1), (1000, .89), (3000, .69), (5000, .52), (7000, .38)), 'BMW VI Propeller Engine',
  "Two banks of six separate cylinders, no supercharger and no gearing: 47 litres turning a big two-blade propeller straight off the crankshaft at 1,700 revolutions. 750 horsepower at sea level and less with every metre above it. Exhaust pipes sweep down the sides of the He 51's square-shouldered cowl, with the radiator under the belly. The Soviet Union built the same engine as the M-17. Bolt the standard version to an He 51 cockpit, or hang either nacelle version on a wing.",
  'aircraft propeller prop piston inline v12 bmw vi 6 m-17 m17 heinkel he 51 he51 biplane german germany luftwaffe engine nacelle cowl plane propuls'),
 kestrel=(685, 3.28, .9, .55, .52, .06, .10, 305, 'merlin', ((0, 1), (1500, .985), (4400, .925), (6000, .76), (8000, .58)), 'Rolls-Royce Kestrel Propeller Engine',
  "The engine the Merlin grew out of: twelve small cylinders in two solid blocks, tidy enough to vanish into the sharpest nose of the biplane age. Up to 685 horsepower at takeoff and still 630 at 4,400 metres. The exhausts are plain oval holes in the Fury's polished cowl, and the propeller is laminated wood. Bolt the standard version to a Fury cockpit, or hang either nacelle version on a wing.",
  'aircraft propeller prop piston inline v12 kestrel hawker fury biplane rolls royce rolls-royce british britain uk raf engine nacelle cowl plane propuls'))
def density(h): return (1-2.25577e-5*h)**4.2559 if h < 11000 else .297*math.exp(-(h-11000)/6342)
def curve(T, tab):
    P = sorted((density(h), v) for h, v in T); d0, v0 = P[0]; P = [(0, 0), (d0*.5, v0*.46)]+P; S = [(b[1]-a[1])/(b[0]-a[0]) for a, b in zip(P, P[1:])]; m = [S[0]]+[0 if a*b <= 0 else 2*a*b/(a+b) for a, b in zip(S, S[1:])]+[0]
    return ''.join(f'{tab}key = {x:.4g} {y:.4g} {t:.4g} {t:.4g}\n' for (x, y), t in zip(P, m))+f'{tab}key = 1.2 1 0 0\n'
def write(out, id):
    here = os.path.dirname(os.path.abspath(__file__)); s = open(here+'/merlin.cfg').read(); hp, dia, f, sfc, m, mc, mn, cost, snd, power, title, text, tags = DATA[id]; c = Cowl(id); q = ENGINES[id]
    y, z, end = c.L/2, -c.body.ZE, c.TAIL-c.L/2; T = .0642*(hp*dia)**(2/3)*f; flow = hp*sfc*.45359/3600; isp = T*1000/flow/G0
    def sub(p, r, n=None): 
        nonlocal s; s, k = re.subn(p, lambda _: r, s); assert k and (n is None or k == n), (p, k)
    sub('name = kerbach_merlin\n', f'name = kerbach_{id}\n', 1); sub('Parts/merlin\n', f'Parts/{id}\n', 1); sub(r'-1\.475, 0\.12\b', f'-{y:.4g}, {z:.4g}'); sub(r'-3\.225, 0\.0,', f'-{end:.4g}, 0.0,', 2)
    sub(r'node_attach = [^\n]+', f'node_attach = 0.0, {c.L/2-(c.X0+c.XF)/2:.3f}, -{c.ring((c.X0+c.XF)/2)[12][1]:.3f}, 0.0, 0.0, 1.0, 1', 1); sub(r'\n\tcost = \d+', f'\n\tcost = {cost}', 1); sub(r'\n\ttitle = [^\n]+', '\n\ttitle = '+title, 1); sub(r'\n\tdescription = [^\n]+', '\n\tdescription = '+text, 1); sub(r'\n\ttags = [^\n]+', '\n\ttags = '+tags, 1)
    sub(r'\n\tmass = [\d.]+', f'\n\tmass = {m}', 1); sub(r'mass = 0\.09\n', f'mass = {mc}\n', 1); sub(r'mass = 0\.15\n', f'mass = {mn}\n', 2); sub(r'sides = 0\.77', f'sides = {c.L-c.XF:.3g}', 1); sub(r'under = 0\.77', f'under = {c.L-c.XF:.3g}', 1)
    sub(r'maxThrust = [\d.]+', f'maxThrust = {T:.1f}', 1); sub(r'// 16\.7 kN[^\n]+', f'// {T:.1f} kN standing still on {flow:.3f} kg of fuel a second ({sfc} lb per horsepower and hour)', 1); sub(r'key = 0 19198 0 0', f'key = 0 {isp:.0f} 0 0', 1)
    peak = max(power, key=lambda p: p[1]); sub(r'// Fuel flow follows[^\n]+', f'// Fuel flow follows engine power: {hp:,} hp at takeoff'+(f', {hp*peak[1]:,.0f} hp at {peak[0]:,} m' if peak[0] else '')+f', {hp*power[-1][1]:,.0f} hp at {power[-1][0]:,} m', 1)
    s = re.sub(r'(\n\t\tatmCurve\n\t\t\{\n).*?(\t\t\}\n)', lambda k: k[1]+curve(power, '\t\t\t')+k[2], s, flags=re.S); s = s.replace('merlinSpin', id+'Spin').replace('merlinSwap', id+'Swap')
    if q.get('six'): s = s.replace('baseAnimSpeed = 2.5', 'baseAnimSpeed = 2.2')
    donor = open(f'{here}/{snd}.cfg').read(); s = s[:s.index('\tEFFECTS')]+donor[donor.index('\tEFFECTS'):]; assert 'rotation = 0, 180, 0' in s
    open(f'{out}/{id}.cfg', 'w').write(tagged(s)); print(f'{id}: {T:.1f} kN, {flow:.3f} kg/s, Isp {isp:.0f}, joint -{y:.4g} {z:.4g}')
if __name__ == '__main__': [write(sys.argv[1], i) for i in sys.argv[2:] or DATA]
