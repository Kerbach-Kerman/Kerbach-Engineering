"""Checks bombs: names, directions, attach point and weight balance. Usage: python check_bomb.py BOMBSDIR [BDARMORYSOURCE]
With BDArmory's source folder it also checks that every setting in the .cfg is one that BDArmory reads."""
import sys, os, re, glob
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
from mathutils import Quaternion as Q, Vector as V
from io_object_mu.mu import Mu
for f in sorted(glob.glob(sys.argv[1]+'/*.cfg')):
    cfg = re.sub(r'//.*', '', open(f).read()); get = lambda k: re.search(rf'(?m)^\s*{k} = (.+?)\s*$', cfg).group(1); assert cfg.count('{') == cfg.count('}')
    mu = Mu().read(os.path.join(sys.argv[1], get('model').split('/')[-1]+'.mu')); pts, hulls = [], 0
    def walk(o, at=V(), turn=Q()):
        global hulls
        at = at+turn@V(o.transform.localPosition); turn = turn@Q(o.transform.localRotation); hulls += hasattr(o, 'collider')
        if hasattr(o, 'renderer') and not hasattr(o, 'collider'): pts.extend(at+turn@V(v) for v in o.shared_mesh.verts)
        for c in o.children: walk(c, at, turn)
    walk(mu.obj); lo, hi = ([fn(p[i] for p in pts) for i in range(3)] for fn in (min, max)); assert hulls      # the add-on reads Unity's x, y, z as x, z, y: forward is Y, up is Z
    n = [float(v) for v in get('node_attach').split(',')]; assert n[3:6] == [0, 1, 0] and abs(n[1]-hi[2]) < .002, (n, hi[2])
    assert hi[1] < -lo[1], 'the tail should be the longer end behind the centre of gravity'
    for t in mu.textures: assert os.path.exists(f"{sys.argv[1]}/{t.name.removesuffix('.png')}.png"), t.name
    if len(sys.argv) > 2:
        src = ''.join(open(p, encoding='utf-8-sig').read() for p in glob.glob(sys.argv[2]+'/BDArmory/Weapons/**/*.cs', recursive=True)); have = set(re.findall(r'public\s+(?:override\s+)?(?:float|bool|string|int|Vector3)\s+(\w+)', src))
        for block in re.findall(r'MODULE\s*\{(.*?)\}', cfg, re.S):
            if 'KerbachFuze' in block: continue            # ours
            bad = set(re.findall(r'(?m)^\s*(\w+) =', block))-have-{'name'}; assert not bad, bad
    print(os.path.basename(f), 'ok: length', round(hi[1]-lo[1], 3), 'width', round(hi[0]-lo[0], 3), 'height', round(hi[2]-lo[2], 3), '| top of lugs', round(hi[2], 4), '| nose', round(hi[1], 3), 'tail', round(lo[1], 3), '| hulls', hulls)
