#!/usr/bin/env python3
# figures.py MANAGED: what the engine designer's figures (class Real in EngineDesign.cs) come to, without KSP. The real engines beside the finished parts of the same
# engines (weight with the standard cowling, cost), then one basic engine with one choice changed at a time. Run it before and after every change to a figure.
# Needs Mono. BOOST=1 also prints the "boost" that gives each real engine its takeoff power, for EnginePresets.cs.
import os, re, subprocess, sys, tempfile, shutil
here = os.path.dirname(os.path.abspath(__file__)); P = os.path.join(here, '..', '..'); S = P + '/shapes'; PARTS = os.path.join(P, '..', '..', 'GameData', 'KerbachEngineering', 'Parts')
BASE = 'era:2 per:9 banks:1 lit:3.3 sup:1 cool:flaps blades:3 dia:3.5 cover:2 boost:1.12 '      # about an R-1820
CHANGES = [('basic: 9 cylinders, 1 row', ''), ('no supercharger', 'sup:0'), ('two stages', 'sup:2'), ('turbo', 'turbo:1'), ('two turbos', 'turbo:2'), ('two stages and turbo', 'sup:2 turbo:1'), ('two rows, same litres', 'per:7 banks:2 lit:2.1'),
    ('four rows of 7, 71 litres', 'per:7 banks:4 lit:2.5 dia:5 blades:4'), ('fan', 'cool:fan'), ('liquid, chin', 'liquid:1 cool:chin'), ('liquid, ring', 'liquid:1 cool:ring'), ('bare', 'cover:0'), ('ring cowling', 'cover:1'), ('one blade', 'blades:1'), ('two blades', 'blades:2'),
    ('four blades', 'blades:4'), ('five blades', 'blades:5'), ('contra-rotating 3 + 3', 'contra:1'), ('propeller 2.5 m', 'dia:2.5'), ('propeller 5 m', 'dia:5'), ('pusher, 3 m shaft', 'at:rear shaft:3'), ('propeller in the middle, 1 m', 'at:mid shaft:1'),
    ('WWI', 'era:0 sup:0'), ('Interwar', 'era:1'), ('Late WWII', 'era:3'), ('Postwar', 'era:4'), ('tiny engine, huge propeller', 'per:3 lit:0.5 sup:0 dia:5'), ('everything', 'sup:2 turbo:2 contra:1 blades:4 banks:2 era:3 dia:4.2')]

def run(managed):
    t = tempfile.mkdtemp()
    for l in ('UnityEngine.CoreModule', 'UnityEngine.SharedInternalsModule'): shutil.copy(f'{managed}/{l}.dll', t)
    src = [here + '/Figures.cs', P + '/designer/MeshKit.cs', S + '/CowlFit.cs', S + '/ShapeBuilder.cs', S + '/Fittings.cs', S + '/BayBuilder.cs', S + '/EndDoorBuilder.cs'] + [f'{P}/engines/Engine{n}.cs' for n in ('Design', 'Builder', 'V', 'Radiators', 'Bodies', 'Fit', 'Power', 'Presets')]
    subprocess.run(['mcs', '-codepage:utf8', '-nowarn:436,1701,649,414,169,219', '-out:' + t + '/f.exe', '-r:' + t + '/UnityEngine.CoreModule.dll'] + src, check=True)
    out = subprocess.run(['mono', t + '/f.exe'] + [f'{n}={BASE}{c}' for n, c in CHANGES], check=True, capture_output=True, text=True).stdout; shutil.rmtree(t)
    return [(r[0], r[1], [float(x) for x in r[2:]]) for r in (l.split('\t') for l in out.splitlines())]

def finished(part):
    """Weight in kg with the standard cowling, cost and horsepower's thrust of the finished engine."""
    t = open(f'{PARTS}/{part[8:]}.cfg', encoding='utf-8').read(); look = 'Thunderbolt' if part == 'kerbach_r2800_four' else 'Standard'
    cowl = re.search(r'VARIANT\s*\{[^{}]*?name = ' + look + r'\b.*?mass = (\S+)', t, re.S); one = lambda k: float(re.search(r'^\t' + k + r' = (\S+)', t, re.M)[1])
    return 1000 * (one('mass') + float(cowl[1])), one('cost'), float(re.search(r'maxThrust = (\S+)', t)[1])

if __name__ == '__main__':
    rows = run(sys.argv[1]); wrong = [0, 0]; n = 0
    print(f'{"":26}{"hp":>6}{"kN":>6}{"kg":>7}{"real":>7}{"":>6}{"cost":>7}{"real":>7}{"":>6}{"HP":>6}{"full":>6}{"best":>6}{"top":>6}{"lb/hp":>7}')
    for name, part, v in rows:
        if part == '-': a = b = ''
        else:
            kg, cost, kn = finished(part); a, b = v[3] / kg - 1, v[4] / cost - 1; wrong[0] += abs(a); wrong[1] += abs(b); n += 1; a = f'{kg:7.0f}{a:+6.0%}'; b = f'{cost:7.0f}{b:+6.0%}'
        print(f'{name:26.26}{v[0]:6.0f}{v[1]:6.1f}{v[3]:7.0f}{a:13}{v[4]:7.0f}{b:13}{v[5]:6.0f}{v[6]:6.1f}{v[7]:6.1f}{v[8]:6.1f}{v[9]:7.2f}')
    print(f'real engines, average miss: weight {wrong[0] / n:.0%}, cost {wrong[1] / n:.0%}')
