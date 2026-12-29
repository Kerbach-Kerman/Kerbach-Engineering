"""Weight and balance of a laid-out aircraft (OUT.json of an aircraft's .exe). Usage: python balance.py AIRCRAFT.json
Rough: lift slope the same for every surface, no downwash, as in KSP without Ferram. Craft axes: x right, y forward, z down."""
import sys, json, math, re, os
ROOT = os.path.dirname(os.path.abspath(__file__))+'/../../GameData/KerbachEngineering/'
CREW = .09                                      # t, a kerbal with parachute and jetpack
UNIT = {'LiquidFuel': .005, 'Oxidizer': .005, 'MonoPropellant': .004, 'RP3Rocket': .0446, '20mmWW2Ammo': .00021}


def cfg(name):
    """A part's own weight, look weight and fuel, from its .cfg."""
    for folder in ('Parts', 'Shapes', 'Ammo', 'Bombs'):
        for f in os.listdir(ROOT+folder):
            if f.endswith('.cfg'):
                t = open(ROOT+folder+'/'+f).read()
                if re.search(r'^\s*name = '+name+r'\s*$', t, re.M): return t
    raise SystemExit('no part '+name)


def loads(parts, fuel=1.):
    out = []
    for p in parts:
        if p['part'].startswith('kerbachShape') or p['part'].startswith('kerbachGear'): 
            out.append((p['mass'], p['com'])); tank = p['modules'].get('resource LiquidFuel')
            if tank: out.append((float(tank['amount'])*.005*fuel, [float(c) for c in p['modules']['fuel']['at'].split(',')]))
            continue
        if p['mass']: out.append((p['mass'], p['com'])); continue        # a look with its own weight
        t = cfg(p['part']); m = float(re.search(r'^\tmass = ([\d.]+)', t, re.M).group(1)); v = re.search(r'VARIANT.*?mass = ([\d.]+)', t, re.S)
        if 'ModulePartVariants' in t and v: m += float(v.group(1))
        m += CREW*int((re.search(r'^\s*CrewCapacity = (\d+)', t, re.M) or [0, 0])[1])
        for n, a in re.findall(r'^\tRESOURCE\s*{\s*name = (\w+)\s*amount = ([\d.]+)', t, re.M): m += UNIT.get(n, 0)*float(a)*(fuel if n in ('LiquidFuel', 'Oxidizer') else 1)
        out.append((m, p['com']))
    return out


def report(parts):
    r = {}
    for fuel in (1, 0):
        w = loads(parts, fuel); M = sum(m for m, _ in w); c = [sum(m*q[i] for m, q in w)/M for i in range(3)]
        up = [(p['area']*-p['normal'][2], p['lift'][1]) for p in parts if p['area']]; A = sum(a for a, _ in up); neutral = sum(a*y for a, y in up)/A
        r[fuel] = M, c, neutral
        print(f"{'full' if fuel else 'empty'} tanks: {M*1000:.0f} kg, centre of mass y {c[1]:.3f} z {c[2]:.3f} x {c[0]:.4f}; centre of lift {neutral:.3f}: {(c[1]-neutral)*100:.0f} cm behind the centre of mass")
    wings = [p for p in parts if p['id'].split()[0] in ('wing', 'flap', 'aileron')]; S = sum(p['area'] for p in wings); print(f'wing with its surfaces outside the fuselage {S:.2f} m2, all lifting surfaces {A:.2f} m2')
    # level flight hands off: where the moments of wing and tail cancel
    a = sum(p['area']*-p['normal'][2]*(p['lift'][1]-c0) for c0 in [r[1][1][1]] for p in parts if p['area']); b = sum(p['area']*p['normal'][1]*(p['lift'][1]-r[1][1][1]) for p in parts if p['area'])
    print(f'pitches to {math.degrees(b/a):.1f} degrees nose up by itself with full tanks')
    wheels = [p for p in parts if p['part'].startswith('kerbachGear')]
    for p in wheels: print(p['id'], [round(q, 2) for q in p['at']])
    return r


if __name__ == '__main__':
    parts = json.load(open(sys.argv[1])); report(parts)
    for p in parts: print(f"{p['id']:18} {p['mass']*1000:6.1f} kg  {p['area']:5.2f} m2")
