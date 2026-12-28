"""Finds places in a cockpit where one looks straight through it. Usage: python check_holes.py PARTSDIR [id ...]      (no id = every cockpit)
KSP draws only the front of a face, so where a wall is missing the skin's inside is not there either and the ground shows. From many points round the hood, and from the pilot's eyes,
rays go into the cockpit; one that meets the back of a face (and no front) is a hole. Prints the share of such rays and where they come together, in the cockpit's own metres:
x behind the front end, side to the right, up. Glass doesn't count. The last word is a view for cockpit_view.py that looks into the worst one. Up to about .1 % is slits a few millimetres wide."""
import sys, os, glob, math
from collections import Counter
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
from mathutils import Vector as V, Quaternion as Q, Matrix
from mathutils.bvhtree import BVHTree
from io_object_mu.mu import Mu

def solid(f):
    mu = Mu().read(f); P, T, own, found = [], [], [], {}
    def walk(m, up):
        t = m.transform; w = up@Matrix.Translation(t.localPosition)@Q(t.localRotation).to_matrix().to_4x4(); found[t.name] = w; mesh = getattr(m, 'shared_mesh', None)
        if mesh and hasattr(m, 'renderer') and not hasattr(m, 'collider') and t.name != 'Glass':
            n = len(P); P.extend(w@V(v) for v in mesh.verts); new = [tuple(n+i for i in x) for s in mesh.submeshes for x in s]; T.extend(new); own.extend([t.name]*len(new))
        for c in m.children: walk(c, w)
    walk(mu.obj, Matrix()); return P, T, own, found

def check(d, id):
    P, T, own, found = solid(f'{d}/cockpit_{id}.mu'); tree = BVHTree.FromPolygons(P, T); skin = [P[i] for t, o in zip(T, own) if o == 'Skin' for i in t]; L = max(p.z for p in skin)-min(p.z for p in skin)
    office = [P[i] for t, o in zip(T, own) if o == 'Office' for i in t]; lo, hi = [V(f(p[i] for p in office) for i in range(3)) for f in (min, max)]        # up is -y, the nose +z
    mid = V((0, lo.y+.25, (lo.z+hi.z)/2)); bad, n, ray = Counter(), 0, {}; half = (hi.z-lo.z)/2
    eyes = [V((r*math.sin(a), lo.y+.10-h, mid.z+z)) for h in (.35, .9) for a in [2*math.pi*i/12 for i in range(12)] for r in (.15, .75) for z in (-half, -half/2, 0, half/2)]
    for e in eyes:
        for i in range(9):
            for j in range(14):
                for k in range(3):
                    t = V((lo.x+(hi.x-lo.x)*(i+.5)/9, lo.y+(hi.y-lo.y)*(.18+.8*(k+.5)/3), lo.z+(hi.z-lo.z)*(j+.5)/14)); v = (t-e).normalized(); at, nor, f, far = tree.ray_cast(e, v); n += 1
                    if at is None or nor.dot(v) < 0: continue                         # passes by, or meets the front of a face
                    near = [q for q in tree.find_nearest_range(at, .004) if q[1].dot(v) < 0]      # a sheet with two sides
                    if near: continue
                    front = tree.ray_cast(at+v*.0005, v)
                    while front[0] is not None and front[1].dot(v) > 0: front = tree.ray_cast(front[0]+v*.0005, v)
                    if front[0] is None: bad[(round((L/2-at.z)*10)/10, round(at.x*10)/10, round(-at.y*10)/10, own[f])] += 1; ray.setdefault((round((L/2-at.z)*10)/10, round(at.x*10)/10, round(-at.y*10)/10, own[f]), (e, at))
    pt = lambda q: f'{L/2-q.z:.2f},{q.x:.2f},{-q.y:.2f}'; e, at = ray[bad.most_common(1)[0][0]] if bad else (V(), V())
    return 100*sum(bad.values())/n, bad, f'photo:{pt(e)},{pt(at)},40'

if __name__ == '__main__':
    d = sys.argv[1]; ids = sys.argv[2:] or sorted(os.path.basename(f)[8:-3] for f in glob.glob(d+'/cockpit_*.mu') if '_iva_' not in f)
    for id in ids: s, bad, cam = check(d, id); print(f'{id:10s} {s:6.2f} %', '  '.join(f'{q[3]} x {q[0]} side {q[1]} up {q[2]}: {c}' for q, c in bad.most_common(3)), cam if bad else '', flush=True)
