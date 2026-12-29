"""Shaded views of a laid-out aircraft, without KSP or Blender, and a check that attached weapons touch the skin.   python3 look.py layout.json OUTDIR [folded] [open]
Needs io_object_mu's mu.py on PYTHONPATH (see ../README.md). Writes side, plan, front and belly .png at 60 px a metre, y = 0 and x = 0 at the cockpit's middle."""
import sys, os, json, re
import numpy as np
from PIL import Image
from mu import Mu
from balance import ROOT, cfg
SCALE = 60; BOX = {}


def model(part, look, only=None, but=None):
    """Vertices (Unity axes) and triangles of what a part shows in this look."""
    text = cfg(part); f = ROOT+re.search(r'model = KerbachEngineering/(\S+)', text).group(1)+'.mu'; hidden = set()
    for v in re.findall(r'VARIANT\s*{(.*?GAMEOBJECTS\s*{.*?})', text, re.S):
        if re.search(r'\bname = '+(look or 'x')+r'\s', v): hidden = set(re.findall(r'(\w+) = false', v))
    turn = np.diag([-1., 1, -1]) if re.search(r'rotation = 0, 180, 0', text) else np.eye(3); V, T, n = [], [], 0
    def walk(o, M):
        nonlocal n
        t = o.transform; w, x, y, z = t.localRotation; L = np.eye(4)
        if t.name in hidden: return
        L[:3, :3] = np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]])@np.diag(t.localScale); L[:3, 3] = t.localPosition; W = M@L
        if hasattr(o, 'renderer') and hasattr(o, 'shared_mesh') and t.name != 'Blur' and only in (None, t.name) and t.name != but:
            v = np.array([list(a) for a in o.shared_mesh.verts])@W[:3, :3].T+W[:3, 3]; V.append(v[:, [0, 2, 1]]@turn.T); T.append(np.array([x for s in o.shared_mesh.submeshes for x in s])+n); n += len(v)
        for c in o.children: walk(c, W)
    walk(Mu().read(f).obj, np.eye(4)); return np.concatenate(V), np.concatenate(T)


def meshes(parts, folded, doors=False):
    for p in parts:
        if p['meshes']:
            for m in p['meshes']:
                if m['look'].endswith(' shut' if doors else ' open'): continue
                if m['verts'] and (' folded' in m['look']) == (folded and p['part'].endswith('retract')): yield p, np.array(m['verts'], float), np.array(m['tris'])
        bent = any(m['look'] == 'cowl' for m in p['meshes'])
        if bent or not p['meshes']:
            v, t = model(p['part'], p['modules'].get('ModulePartVariants', {}).get('selectedVariant'), but='Cowl' if bent else None)
            yield p, v@np.array([p['x'], p['y'], p['z']], float)+np.array(p['at']), t


def draw(shapes, view):
    a, b, c, d = BOX[view]; W, H = int((b-a)*SCALE), int((d-c)*SCALE); depth = np.full((H, W), -1e9); img = np.full((H, W, 3), 255, np.uint8)
    for p, v, t in shapes:
        x, y, z = v.T
        # across, down, nearness
        s = {'side': (y, z, x), 'plan': (x, -y, -z), 'front': (-x, z, y), 'belly': (-x, -y, z)}[view]
        s = np.stack([(s[0]-a)*SCALE, (s[1]-(c if view in ('side', 'front') else -d))*SCALE, s[2]], 1)
        weapon = re.search('Torpedo|Rocket|Bomb_|hispano|Ammo', p['part']); tint = np.array([200, 90, 60] if weapon else [120, 160, 120] if 'control' in p['part'] else [120, 130, 160] if 'Gear' in p['part'] else [205, 205, 200])
        for q, r in zip(s[t], v[t]):
            n = np.cross(r[1]-r[0], r[2]-r[0]); l = np.linalg.norm(n)
            if l < 1e-12: continue
            k = .45+.55*abs(n[{'side': 0, 'plan': 2, 'front': 1, 'belly': 2}[view]]/l)
            lo = np.maximum(np.floor(q.min(0)[:2]).astype(int), 0); hi = np.minimum(np.ceil(q.max(0)[:2]).astype(int)+1, (W, H))
            if (hi <= lo).any(): continue
            X, Y = np.meshgrid(np.arange(lo[0], hi[0])+.5, np.arange(lo[1], hi[1])+.5); A = (q[1, 0]-q[0, 0])*(q[2, 1]-q[0, 1])-(q[1, 1]-q[0, 1])*(q[2, 0]-q[0, 0])
            if abs(A) < 1e-9: continue
            u = ((q[1, 0]-X)*(q[2, 1]-Y)-(q[1, 1]-Y)*(q[2, 0]-X))/A; w = ((q[2, 0]-X)*(q[0, 1]-Y)-(q[2, 1]-Y)*(q[0, 0]-X))/A; g = 1-u-w
            Z = u*q[0, 2]+w*q[1, 2]+g*q[2, 2]; D = depth[lo[1]:hi[1], lo[0]:hi[0]]; on = (u >= 0) & (w >= 0) & (g >= 0) & (Z > D)
            D[on] = Z[on]; img[lo[1]:hi[1], lo[0]:hi[0]][on] = tint*k
    return Image.fromarray(img)


def touch(shapes):
    """How far a weapon's attach point is off its parent's skin, straight up from it: + a gap, - sunk in."""
    from craft import PLACE
    for p, _, _ in shapes:
        kind = p['part'].split('_')[-1]
        if kind not in ('rp3', 'mark12', 'hc4000', 'gp500'): continue
        at = np.array(p['at'])+np.array([p['x'], p['y'], p['z']], float).T@[float(c) for c in PLACE[kind].split('|')]; best = []
        for q, v, t in shapes:
            if q['id'] != p['parent']: continue
            a, b, c = (v[t[:, i]] for i in range(3)); d = lambda u, w: u[:, 0]*w[:, 1]-u[:, 1]*w[:, 0]; A = d(b-a, c-a); ok = np.abs(A) > 1e-9; a, b, c, A = a[ok], b[ok], c[ok], A[ok]
            w1 = d(b-at, c-at)/A; w2 = d(c-at, a-at)/A; w3 = 1-w1-w2; on = (w1 >= 0) & (w2 >= 0) & (w3 >= 0); best += [z for z in (w1*a[:, 2]+w2*b[:, 2]+w3*c[:, 2])[on] if z < at[2]+.15]      # a bay has its doors below
        print(p['id'], 'gap to the skin %.3f m' % (at[2]-max(best)) if best else 'has no skin above it')


if __name__ == '__main__':
    parts = json.load(open(sys.argv[1])); shapes = list(meshes(parts, 'folded' in sys.argv, 'open' in sys.argv))
    a = np.concatenate([v for _, v, _ in shapes]); (x, y, z), (X, Y, Z) = a.min(0)-.3, a.max(0)+.3; BOX.update(side=(y, Y, z, Z), plan=(x, X, y, Y), front=(-X, -x, z, Z), belly=(-X, -x, y, Y))
    print('views begin at y %.2f, z %.2f, x %.2f' % (y, z, x)); touch(shapes)
    for view in BOX: draw(shapes, view).save(os.path.join(sys.argv[2], view+'.png'))
