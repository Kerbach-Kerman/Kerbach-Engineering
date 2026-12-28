"""Checks that every name in a gun's .cfg exists in its .mu, the way BDArmory looks them up. Usage: python check_guns.py OUTDIR"""
import sys, os, re
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
from mathutils import Quaternion as Q, Vector as V
from io_object_mu.mu import Mu
for n in [f[:-4] for f in sorted(os.listdir(sys.argv[1])) if f.endswith('.cfg') and 'name = ModuleWeapon' in open(f'{sys.argv[1]}/{f}').read()]:
    mu = Mu().read(f'{sys.argv[1]}/{n}.mu'); cfg = open(f'{sys.argv[1]}/{n}.cfg').read(); found = {}
    def walk(o, q=Q(), up=None):
        q = q@Q(o.transform.localRotation); found.setdefault(o.transform.name, []).append((o, q, up)); [walk(c, q, o.transform.name) for c in o.children]
    walk(mu.obj); assert cfg.count('{') == cfg.count('}')
    want = [w.strip() for k in ('fireTransformName', 'muzzleTransformName', 'shellEjectTransformName', 'yawTransformName', 'pitchTransformName', 'baseTransformName') for w in re.findall(rf'\b{k} = (.+)', cfg)]
    want += re.findall(r'^\s+(\w+) = (?:true|false)$', cfg.split('GAMEOBJECTS', 1)[1].split('name = ModuleWeapon')[0], re.M) if 'GAMEOBJECTS' in cfg else []
    missing = [w for w in want if w not in found]; assert want and not missing, (n, missing)
    own = os.path.join(sys.argv[1], '../Ammo/ammo_types.cfg')
    if os.path.exists(own):                             # ammo and shells: ours, or the ones BDArmory brings
        have = set(re.findall(r'(?m)^(?:BULLET|RESOURCE_DEFINITION:NEEDS\[BDArmory\])\n\{\n\tname = (.+)', open(own).read()))|{'50CalAmmo', '23x152Ammo', '12.7mmBullet'}
        ask = [w.strip() for k in ('ammoName', 'bulletType') for s in re.findall(rf'\b{k} = (.+)', cfg) for w in s.split(';')]; assert ask and set(ask) <= have, (n, set(ask)-have)
    for q in found['fireTransform']: fwd = q[1]@V((0, 1, 0)); assert (fwd-V((0, 0, 1) if n.endswith('_ball') else (0, -1, 0))).length < 1e-4, (n, fwd)                # Unity -Z, as in BDArmory's guns; a ball mount (ball_mounts.py) straight out of its foot
    assert len(found['fireTransform'])*2 == len(found['muzzleTransform']) and all(hasattr(o, 'particles') and o.particles.emit == 0 for o, *_ in found['muzzleTransform'])
    for o, *_ in found['muzzleTransform']: m = mu.materials[o.particles.count]; assert 'Particles' in m.shaderName
    if 'yawTransform' in found:
        assert found['fireTransform'][0][2] == 'pitchTransform' and found['pitchTransform'][0][2] == 'yawTransform' and found['yawTransform'][0][2] == 'turretBase'
        for t in ('yawTransform', 'pitchTransform'): assert Q(found[t][0][0].transform.localRotation).angle < 1e-4, t
    for t in mu.textures: assert os.path.exists(f"{sys.argv[1]}/{t.name.removesuffix('.png')}.png"), t.name
    print(n, 'ok:', sorted(set(want)), [t.name for t in mu.textures])
