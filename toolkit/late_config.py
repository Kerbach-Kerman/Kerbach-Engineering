"""Writes the .cfg of the late big radials from r2800_four.cfg, whose layout they share. Usage: python late_config.py OUTDIR [engine ...]   (OUTDIR is GameData/KerbachEngineering/Parts)
Thrust standing still = .66 of what a perfect propeller of that size would give for the power (the R-2800's share). Curves scale the R-2800's to the new power and thrust. Then run strategy_tags.py."""
import sys, re, math
from late_cowl_data import *
OUT = sys.argv[1]; base = open(f'{OUT}/r2800_four.cfg').read()
def block(t, start):                                      # the {...} block that follows a position
    i = t.index('{', start); d = 0
    for j in range(i, len(t)):
        d += (t[j] == '{')-(t[j] == '}')
        if d == 0: return i, j+1
def keys(P):                                              # smooth curve through (x, y), no overshoot
    s = [(b[1]-a[1])/(b[0]-a[0]) for a, b in zip(P, P[1:])]; m = [s[0]]+[0 if a*b <= 0 else 2*a*b/(a+b) for a, b in zip(s, s[1:])]+[s[-1] if len(P) < 3 else 0]
    return ''.join(f'\t\t\tkey = {x:g} {y:.4g} {k:.4g} {k:.4g}\n' for (x, y), k in zip(P, m))
def curve(t, name, P): i = t.index('\t\t'+name+'\n'); a, b = block(t, i); return t[:a]+'{\n'+keys(P)+'\t\t}'+t[b:]
REF, HP0 = 28, 2100
SPEED = [tuple(map(float, l.split()[2:4])) for l in base[slice(*block(base, base.index('\t\tvelCurveIsp\n')))].split('\n') if 'key' in l]
for e in sys.argv[2:] or ENGINES:
    d = ENGINES[e]; t = base; L = d['L']; kw = d['hp']*.7457; T = .66*(kw*1000)**(2/3)*(2*1.225*math.pi*d['RP']**2)**(1/3)/1000; T = round(T*2)/2; flow = d['hp']*d['lb']*.45359/3600
    i = t.index('\t\t\tname = Thunderbolt'); i = t.rindex('\t\tVARIANT', 0, i); t = t[:i]+t[block(t, i)[1]+1:]; t = re.sub(r'\t+Keel\w* = \w+\n', '', t)
    t = t.replace('r2800_four', e).replace('-1.225', f'{-L/2:.4g}').replace('-3.225', f'{L/2-d["TAIL"]:.4g}'); sub = lambda k, v: re.sub(rf'(?m)^(\t+){re.escape(k)} = .*$', lambda m: f'{m[1]}{k} = {v}', t, count=1)
    for k, v in (('node_attach', '0.0, %.3f, %.3f, 0.0, 0.0, 1.0, 1' % (L/2-d['mount'][0], -d['mount'][1])), ('entryCost', d['entry']), ('cost', round(d['hp']*.37+70, -1).__int__()), ('title', d['title']), ('description', d['text']), ('mass', d['mass']), ('tags', d['tags']), ('maxThrust', f'{T:g}'), ('area', f'{.0044*flow/.146:.4f}')): t = sub(k, v)
    m = iter((d['cowl'], d['nacelle'], d['nacelle'])); t = re.sub(r'(?m)^\t\t\tmass = .*$', lambda _: f'\t\t\tmass = {next(m)}', t)
    t = re.sub(r'\t\t// 28 kN.*', f"\t\t// {T:g} kN standing still on {flow:.3f} kg of fuel a second ({d['lb']} lb per horsepower and hour{d.get('fuelnote', '')})", t); t = re.sub(r'key = 0 19620 0 0', f'key = 0 {T*1000/flow/9.80665:.0f} 0 0', t)
    t = re.sub(r'\t\t// Fuel flow follows.*', '\t\t// Fuel flow follows engine power: '+d['power'], t); t = curve(t, 'atmCurve', d['air'])
    k = (d['hp']/T)/(HP0/REF); t = curve(t, 'velCurveIsp', [(x, min(1, y*k**min(1, x/.22))) for x, y in SPEED])
    for s in ('roar_loop', 'whine_loop', 'startup', 'shutdown'): t = t.replace(f'Sounds/{e}_{s}', f"Sounds/{d['sound']}_{s}")
    if d['sound'] != 'r2800': i, j = t.index('\tEFFECTS'), t.rindex('}'); src = open(f"{OUT}/{d['sound']}.cfg").read(); a = src.index('\tEFFECTS'); t = t[:i]+src[a:block(src, a)[1]]+'\n'+t[j:]
    if d.get('pitch'): t = re.sub(r'pitch = (?:([\d.]+) )?([\d.]+)', lambda m: f"pitch = {m[1]+' ' if m[1] else ''}{float(m[2])*d['pitch']:.3g}", t[:(i := t.index('\t\tflameout\n'))])+t[i:]
    fit = f'''	MODULE
	{{
		name = KerbachFittedCowl		// the button that bends the standard cowl to the part behind (KerbachShapes.dll)
		cowl = Cowl
		hulls = CowlHull1,CowlHull2
		node = bottom
		joint = 0, {-L/2:.4g}, 0
		belly = 0, 0, 1
		sides = {L-d['XF']+.005:.3g}		// metres in front of the joint where the change begins: behind the exhausts
		under = {L-d['XF']+.005:.3g}		// the same under the belly
		chin = 1		// even slope: the cowl is built with the real belly
	}}
'''
    i = t.index('\tEFFECTS'); t = t[:i]+fit+t[i:]; assert t.count('{') == t.count('}') and 'Keel' not in t, e
    open(f'{OUT}/{e}.cfg', 'w').write(t); print(e, f'{T:g} kN', f'{flow:.3f} kg/s')
