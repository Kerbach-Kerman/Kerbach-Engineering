"""Checks the rockets' .cfg and .mu against what BDArmory looks for. Usage: python check_rockets.py OUT/Parts [BDArmory's GameData/BDArmory folder]"""
import sys, os, re, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
from io_object_mu.mu import Mu
P = sys.argv[1]; B = sys.argv[2] if len(sys.argv) > 2 else None
def tree(path):
    mu = Mu().read(path); found = {}
    def walk(o, up=None): found.setdefault(o.transform.name, []).append((o, up)); [walk(c, o.transform.name) for c in o.children]
    walk(mu.obj)
    for t in mu.textures: assert os.path.exists(f'{P}/{t.name.removesuffix(".png")}.png'), t.name
    return mu, found
still = lambda o: max(map(abs, o.transform.localPosition)) < 1e-5 and abs(abs(o.transform.localRotation[0])-1) < 1e-5
for f in sorted(os.listdir(P)):
    if not f.endswith('.cfg') or 'weaponType = rocket' not in open(f'{P}/{f}').read(): continue
    cfg = open(f'{P}/{f}').read(); assert cfg.count('{') == cfg.count('}'); one = lambda k, s=cfg: re.search(rf'(?m)^\s*{k} = (.+?)\s*$', s).group(1)
    mu, t = tree(f'{P}/{one("model").split("/")[-1]}.mu'); rack, up = t['rockets'][0]; n = int(one('maxAmount')); names = sorted(c.transform.name for c in rack.children)
    assert names == sorted(f'rocket_{i+1}' for i in range(n)) and still(rack) and one('fireTransformName') == 'rockets' and one('name = ModuleWeapon\n\t\tshortName')
    lit = [k for k, l in t.items() for o, _ in l if hasattr(o, 'renderer')]; pod = 'Pod' in t; assert (t['Pod'][0][1] == mu.obj.transform.name if pod else t['Posts'][0][1] == 'rocket_1') and sorted(lit) == sorted(names+['Pod' if pod else 'Posts']) and all(k.endswith('Hull') or k.startswith('PostHull') for k, l in t.items() for o, _ in l if hasattr(o, 'collider'))          # nothing visible stays behind, except a real launcher (Pod)
    parts = cfg.split('\nROCKET\n')[1:]; assert parts and sorted(one('name', s) for s in parts) == sorted(x.strip() for x in one('bulletType').split(';'))
    assert one('ammoName') == re.search(r'RESOURCE\n\t\{\n\t\tname = (.+)', cfg).group(1) == re.search(r'RESOURCE_DEFINITION:NEEDS\[BDArmory\]\n\{\n\tname = (.+)', cfg).group(1)
    for s in parts:
        m, th, tt = (float(one(k, s)) for k in ('rocketMass', 'thrust', 'thrustTime')); assert abs(m-float(one('density'))) < 1e-9
        g, q = tree(f'{P}/{one("rocketModelPath", s).split("/")[-1]}.mu'); r = q['Rocket'][0][0]; a, b = r.shared_mesh.verts, next(c for c in rack.children if c.transform.name == 'rocket_1').shared_mesh.verts          # folding fins are only on the launched rocket
        assert still(r) and (len(a) == len(b) or n > 1 and len(b) < len(a)) and max(min(math.dist(x, y) for x in a) for y in b) < 1e-6          # the launched rocket starts exactly where the hanging one was
        em = [(o.particles.useUorldSpace, g.materials[o.particles.count].name) for l in q.values() for o, _ in l if hasattr(o, 'particles') and o.particles.emit]; assert len(em) == 2, em
        f2 = lambda v: 9.4776185184e-7*v*v; c = float(one('caliber', s)); L = (m*1e6*400/(c*c*math.pi*11.34)+1)*10
        pen = lambda v: ((L-c)*(1-math.exp(-f2(v)*.656060636))*1.2019093+c*1.77791929*math.log(1+f2(v)))*float(one('apMod', s))
        print(f, one('name', s), 'ok: speed gained', round(th*tt/m), 'm/s =', round(th*tt/m/.3048), 'ft/s; armor', round(pen(500)), 'mm at 500 m/s; exhaust', em)
    if B:
        for k in ('fireSoundPath', 'explSoundPath', 'explModelPath'): p = one(k).split('/', 1)[1]; assert any(os.path.exists(f'{B}/{p}{e}') for e in ('.ogg', '.wav', '.mu')), p
