"""Compares every radar's .cfg with its .mu: names BDArmory looks for, which way things face, looks, pictures, tags. Usage: python check_radars.py RADARSDIR"""
import sys, os, re, glob
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
from mathutils import Vector as V, Quaternion as Q, Matrix as M
from io_object_mu.mu import Mu
D = sys.argv[1]; bad = 0
for f in sorted(glob.glob(D+'/*.cfg')):
    t = open(f).read(); body = re.sub(r'//.*', '', t); get = lambda k: (re.search(r'(?m)^\s*%s\s*=\s*(.*?)\s*$' % k, body) or [None, None])[1]; n = get('name'); mu = Mu().read(f[:-4]+'.mu'); T, W = {}, {}; tris = 0; bugs = []
    def walk(m, up):
        global tris
        x = m.transform; w = up@M.Translation(x.localPosition)@Q(x.localRotation).to_matrix().to_4x4(); T[x.name] = m; W[x.name] = w.to_3x3()
        k = getattr(m, 'shared_mesh', None)
        if k and hasattr(m, 'renderer'): tris += sum(len(s) for s in k.submeshes)
        for c in m.children: walk(c, w)
    walk(mu.obj, M()); say = bugs.append; same = lambda a, b: (a-V(b)).length < 1e-3
    if body.count('{') != body.count('}'): say('brackets')
    for k in ('rotationTransformName', 'pitchTransformName', 'yawTransformName', 'intakeTransformName'):
        if get(k) and get(k) not in T: say(f'{k}: no {get(k)}')
    # in the reader's axes (Blender's) KSP's forward is +Y and its up is +Z
    air = get('omnidirectional') == 'false'; r = get('rotationTransformName')
    if r in W and not (same(W[r]@V((0, 1, 0)), (0, 0, 1) if air else (0, 1, 0)) and same(W[r]@V((0, 0, 1)), (0, -1, 0) if air else (0, 0, 1))): say(f'{r} faces {W[r]}')
    for k in ('yawTransform', 'pitchTransform'):
        if k in W and not same(W[k]@V((0, 1, 0)), (0, 1, 0)): say(k+' is turned')
    for k in re.findall(r'(?m)^\s*(\w+) = (?:true|false)\s*$', '\n'.join(re.findall(r'GAMEOBJECTS\s*\{(.*?)\}', body, re.S))):
        if k not in T: say('look names '+k)
    for k in mu.textures:
        if not os.path.exists(f"{D}/{k.name.removesuffix('.png')}.png"): say('no picture '+k.name)
    if get('manufacturer') != 'Kerbach Engineering' or 'ke_' not in get('tags'): say('manufacturer or tags')
    if not any(hasattr(m, 'collider') for m in T.values()): say('no collider')
    for c in re.findall(r'radar\w+Curve\s*\{(.*?)\}', body, re.S):
        k = [tuple(map(float, x.split())) for x in re.findall(r'key = (.*)', c)]
        if any(a[0] >= b[0] or a[1] > b[1] for a, b in zip(k, k[1:])): say(f'curve {k}')
    if get('omnidirectional') == 'true':                                    # a ground radar has to work, and stand, on its own
        for k in ('ModuleCommand', 'ModuleDataTransmitter', 'ModuleGenerator', 'MissileFire'):
            if f'name = {k}\n' not in body: say('no '+k)
        rate = [float(x) for x in re.findall(r'rate = (\S+)', body)]; use = float(get('resourceDrain'))+rate[0]
        if rate[1] <= use: say(f'generator makes {rate[1]}, needs {use}')
        if sum(k.startswith('Foot') for k in T) != 4 or not get('CoMOffset'): say('feet or balance point')
    if get('canLock') == 'true' and 'radarLockTrackCurve' not in body: say('locks without a curve')
    print(f'{n:24}{tris:6} triangles', ' '.join(re.findall(r'ke_\w+', get('tags'))), 'PROBLEM: '+'; '.join(bugs) if bugs else 'ok'); bad += len(bugs)
sys.exit(bool(bad))
