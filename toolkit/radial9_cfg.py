"""Figures and .cfg text of the five early nine-cylinder radials (radial9.py). Everything that is the same for all engines is read from the Fiat A.74's .cfg beside this toolkit.
Thrust standing still grows with (power x propeller diameter) to the power of 2/3; the A.74 and the R-1820 both give .0645 kN; less for propellers of fixed pitch. The masses are dry engine plus my estimate of propeller and accessories."""
import os, re
from strategy_tags import tagged
# hp = at takeoff, peak = (share of that at the best height, density of the air there against sea level), sfc = pounds per horsepower and hour, fixed = propeller's loss at standstill, dia = propeller
E = dict(
 jupiter7=dict(title='Jupiter VII Propeller Engine', hp=440, peak=(1.11, .742), sfc=.55, dia=2.70, fixed=.90, mass=.50, cowl=.03, pitch=.88, cost=230,
  text='Nine big cylinders out in the wind, each with its own little fairing, and a wooden propeller. In its day half the air forces of the world flew behind one, and most of the others built it under licence. 440 horsepower at sea level, a bit more near three kilometres up, and very little to go wrong. The long exhaust pipes start in front, at the collector in the nose. Bolt the standard version to the front of a fuselage by its flat end and press Match to bend the skin to the part behind (made for the Bulldog cockpit), or hang either nacelle version on a wing.',
  tags='jupiter bristol gnome rhone siemens m-22 bulldog biplane british interwar wooden'),
 r1340=dict(title='R-1340 Wasp Propeller Engine', hp=500, peak=(1.02, .81), sfc=.55, dia=2.74, fixed=.92, mass=.51, cowl=.04, pitch=1.0, cost=255,
  text='The first engine its makers ever sold, and pilots took to it at once: 500 horsepower, light, and no radiator to boil over. The ring round the cylinders looks like decoration, but it makes the aircraft faster and still leaves everything open to a mechanic with a spanner. Bolt the standard version to the front of a fuselage by its flat end and press Match to bend the skin to the part behind (made for the P-12E cockpit), or hang either nacelle version on a wing.',
  tags='r1340 r-1340 wasp pratt whitney boeing p12 p-12 f4b townend ring biplane american interwar'),
 m62=dict(title='M-62 Propeller Engine', hp=1000, peak=(.86, .65), sfc=.55, dia=2.70, fixed=1., mass=.69, cowl=.07, pitch=1.0, cost=440,
  text='A Cyclone that emigrated, learned the language and moved into a very short fighter. A thousand horsepower for takeoff from nine cylinders, a two-speed supercharger, and shutters in the nose that close when it is forty below. Bolt the standard version to the front of a fuselage by its flat end and press Match to bend the cowl to the part behind (made for the I-16 cockpit), or hang either nacelle version on a wing.',
  tags='m62 m-62 ash-62 shvetsov cyclone polikarpov i16 i-16 i153 rata ishak russian soviet'),
 bmw132=dict(title='BMW 132 Dc Propeller Engine', hp=850, peak=(1.035, .78), sfc=.54, dia=3.04, fixed=1., mass=.655, cowl=.06, pitch=1.02, cost=395,
  text='880 horsepower from nine cylinders under a cowl with eighteen bumps, one for every rocker box. Sister engines pulled a famous corrugated airliner across half the world; this one pulled a dive bomber up again, which is harder. Bolt the standard version to the front of a fuselage by its flat end and press Match to bend the skin to the part behind (made for the Hs 123 cockpit), or hang either nacelle version on a wing.',
  tags='bmw132 bmw 132 hornet henschel hs123 hs-123 dive bomber biplane ju52 german luftwaffe'),
 mercury=dict(title='Mercury Propeller Engine', hp=725, peak=(1.159, .645), sfc=.51, dia=3.26, fixed=.93, mass=.59, cowl=.06, pitch=1.10, cost=380,
  text="The Jupiter's quick-tempered child: a shorter stroke, higher revs, a stronger supercharger, and 840 horsepower four kilometres up. The front edge of its cowl is the exhaust collector, so it glows, and two long pipes carry the noise away under the pilot's feet. Bolt the standard version to the front of a fuselage by its flat end and press Match to bend the skin to the part behind (made for the Gladiator cockpit), or hang either nacelle version on a wing.",
  tags='mercury bristol gloster gladiator blenheim lysander biplane british raf'))
def curve(peak, sc):
    """Power against the density of the air: straight up to the best height, then falling as it does on the A.74."""
    top = lambda s: peak*max(0, s-.08)/(sc-.08); X = [.1, .25, .4, .539, sc*.94]; P = [(0, 0)]+[(x, top(x)) for x in X if x < sc-.02]+[(sc, peak)]+([((1+sc)/2, (1+peak)/2+.004)] if sc < .95 else [])+[(1, 1)]
    out = []
    for i, (x, v) in enumerate(P):
        a, b = P[max(0, i-1)], P[min(len(P)-1, i+1)]; s = (b[1]-a[1])/(b[0]-a[0]) if 0 < i else 0
        out.append(f'\t\t\tkey = {x:.3g} {v:.4g} {s:.4g} {s:.4g}')
    return '\n'.join(out)
def config(name, L, tail, bend, rb):
    e = E[name]; t = open(os.path.dirname(os.path.abspath(__file__))+'/../GameData/KerbachEngineering/Parts/a74.cfg').read(); h = L/2
    kn = .0645*(e['hp']*e['dia'])**(2/3)*e['fixed']; flow = e['sfc']*e['hp']*.4536/3600; isp = kn*1000/9.80665/flow
    def put(pat, new, n=1): nonlocal t; t, k = re.subn(pat, lambda m: new, t, flags=re.M); assert k == n, (pat, k)
    t = t.replace('kerbach_a74', 'kerbach_'+name).replace('Parts/a74', 'Parts/'+name).replace('a74Spin', name+'Spin').replace('a74Swap', name+'Swap').replace('Sounds/r1830_', 'Sounds/r1820_').replace('0.0, -0.95, 0.0,', f'0.0, -{h:.3f}, 0.0,').replace('0.0, -2.60, 0.0,', f'0.0, {tail:.3f}, 0.0,')
    put(r'^\tnode_attach = .*$', f'\tnode_attach = 0.0, -{h-.05:.3f}, -{rb:.3f}, 0.0, 0.0, 1.0, 1'); put(r'^\tentryCost = .*$', f'\tentryCost = {round(e["cost"]*5.5, -2):.0f}'); put(r'^\tcost = .*$', f'\tcost = {e["cost"]}'); put(r'^\ttitle = .*$', '\ttitle = '+e['title'])
    put(r'^\tdescription = .*$', '\tdescription = '+e['text']+' It brings its own air intake. Keep the propeller off the runway.'); put(r'^\tmass = .*$', f'\tmass = {e["mass"]}'); put(r'^\t\t\tmass = 0.09$', f'\t\t\tmass = {e["cowl"]}'); put(r'^\t\t\tmass = 0.13$', f'\t\t\tmass = {e["cowl"]+.04:.2f}', 2)
    put(r'^\ttags = .*$', '\ttags = aircraft propeller prop piston radial '+e['tags']+' engine nacelle cowl plane propuls'); put(r'^\t\tjoint = .*$', f'\t\tjoint = 0, -{h:.3f}, 0'); put(r'^\t\tsides = [\d.]+', f'\t\tsides = {L-bend:.3f}'); put(r'^\t\tunder = [\d.]+', f'\t\tunder = {L-bend:.3f}')
    put(r'chin = 1\t.*$', 'chin = 1'); put(r'^\t\tmaxThrust = .*$', f'\t\tmaxThrust = {kn:.1f}'); put(r'^\t\t// 11\.8 kN.*$', f'\t\t// {kn:.1f} kN standing still on {flow:.4f} kg of fuel a second ({e["sfc"]} lb per horsepower and hour)'); put(r'key = 0 20230 0 0', f'key = 0 {isp:.0f} 0 0')
    put(r'^\t\t// Fuel flow follows engine power:.*$', f'\t\t// Fuel flow follows engine power: {e["hp"]} hp for takeoff, {e["hp"]*e["peak"][0]:.0f} at the best height'); a = t.index('\t\tatmCurve\n'); b = t.index('\t\t}', a); t = t[:a]+'\t\tatmCurve\n\t\t{\n'+curve(*e['peak'])+'\n'+t[b:]
    t = re.sub(r'(pitch = )([\d.]+) ([\d.]+)$', lambda m: f'{m[1]}{m[2]} {float(m[3])*e["pitch"]:.4g}', t, flags=re.M); return tagged(t)
