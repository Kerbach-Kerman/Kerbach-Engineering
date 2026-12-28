"""Checks that engines come out of KSP's parts list with their tops where cockpits have their roofs (-Z). Usage: python check_upright.py PARTS [engine:cockpit ...]   (default: all pairs)
Puts the engine's node on the cockpit's by the .cfg files alone, neither part turned, as KSP does, and compares the cowl where its bend begins with the cockpit's front section.
Per pair: how far the two outlines are apart on average (m) as the engine comes, and turned half round. The first must be the smaller, or the engine comes in upside down.
It also checks that belly points to +Z and that joint is the node of every look the cowl is shown in. Exit code 1 if anything is wrong."""
import sys, os, re, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, numpy as np
from mathutils import Vector as V, Quaternion as Q, Matrix
from io_object_mu.mu import Mu
PAIRS = 'merlin:spitfire db605:bf109g v1710:p40e vk105:yak9 r1830:f4f ash82:la5fn sakae12:a6m2 a74:cr42 clerget9b:camel oberursel:dr1 hispano8be:spad13 bmw801:fw190 sabre:typhoon jupiter7:bulldog r1340:p12e m62:i16 bmw132:hs123 mercury:gladiator centaurus:seafury am38:il2 am42:il2 jumo213:fw190 merlin3:hurricane jumo211:ju87 bmw6:he51 kestrel:fury'      # not the R-2800s: their cowl is round, so this comparison can't tell their top
num = lambda s: [float(v) for v in s.split('//')[0].split(',')]
def turned(cfg):
    """The turn the .cfg gives the model, in Blender's axes (Z along the engine)."""
    m = re.search(r'\n\s*rotation\s*=\s*([^\n]+)', cfg[:cfg.index('rescaleFactor')])
    if not m: return Matrix()
    x, y, z = num(m.group(1)); assert x == z == 0, 'only turns about the long axis are known here'
    return Matrix.Rotation(-math.radians(y), 4, 'Z')
def meshes(f, turn=Matrix()):
    """Every mesh as (points in the part's Unity axes, faces)."""
    r = {}
    def walk(m, up):
        t = m.transform; w = up@Matrix.Translation(t.localPosition)@Q(t.localRotation).to_matrix().to_4x4(); s = getattr(m, 'shared_mesh', None)
        if s: r[t.name] = (np.array([(p.x, p.z, p.y) for p in (w@V(v) for v in s.verts)]), np.array([x for u in s.submeshes for x in u]))
        for c in m.children: walk(c, w)
    walk(Mu().read(f).obj, turn); return r
ROUND = 'jupiter7 r1340 m62 bmw132 mercury'.split()      # their cowls are round where the bend begins, so the outline tells nothing: there the exhaust must point to the belly (shown as 0 and 1)
def place(f, name, turn):
    """Where a transform sits, in the part's Unity axes."""
    m = next(c for c in Mu().read(f).obj.children if c.transform.name == name); p = turn@V(m.transform.localPosition); return p.x, p.z, p.y
def cut(mesh, y):
    """Where a mesh crosses the plane at y, as (x, z)."""
    p, f = mesh; P = []
    for a, b in ((0, 1), (1, 2), (2, 0)):
        A, B = p[f[:, a]], p[f[:, b]]; k = (A[:, 1] < y) != (B[:, 1] < y); A, B = A[k], B[k]; t = ((y-A[:, 1])/(B[:, 1]-A[:, 1]))[:, None]; P.append((A+(B-A)*t)[:, [0, 2]])
    return np.concatenate(P)
def reach(P, n=72):
    """How far the outline reaches in n directions."""
    a = np.arange(n)*2*math.pi/n; return (P@np.stack([np.cos(a), np.sin(a)])).max(0)
if __name__ == '__main__':
    d = sys.argv[1]; bad = 0
    for pair in sys.argv[2:] or PAIRS.split():
        e, c = pair.split(':'); cfg = open(f'{d}/{e}.cfg').read(); mod = cfg[cfg.index('name = KerbachFittedCowl'):]; get = lambda k: num(re.search(r'\n\s*'+k+r'\s*=\s*(.+)', mod).group(1))
        J, belly = get('joint'), get('belly'); top = num(re.search(r'node_stack_top\s*=\s*(.+)', open(f'{d}/cockpit_{c}.cfg').read()).group(1)); wrong = []
        looks = [num(re.search(r'node_stack_bottom\s*=\s*(.+)', v).group(1))[:3] for v in cfg.split('VARIANT\n')[1:] if re.search(r'\bCowl = true', v)]
        first = num(re.search(r'node_stack_bottom\s*=\s*(.+)', cfg).group(1))[:3]
        if any(l != J for l in looks+[first]): wrong.append(f'joint {J} is not the node {looks} {first}')
        if belly != [0, 0, 1]: wrong.append(f'belly {belly}')
        cowl = meshes(f'{d}/{e}.mu', turned(cfg))['Cowl']; pit = meshes(f'{d}/cockpit_{c}.mu')['Skin']
        E = cut(cowl, J[1]+get('sides')[0])-np.array([J[0], J[2]]); C = reach(cut(pit, top[1]-.01)-np.array([top[0], top[2]]))
        up, over = np.abs(reach(E)-C).mean(), np.abs(reach(-E)-C).mean()
        if e in ROUND: up, over = (0, 1) if place(f'{d}/{e}.mu', 'exhaustTransform', turned(cfg))[2] > .3 else (1, 0)
        if up >= over: wrong.append('UPSIDE DOWN')
        bad += bool(wrong); print(f'{pair:20s} as it comes {up:.3f}  turned half round {over:.3f}  thrust line {J[2]:+.3f} above the joint  '+('; '.join(wrong) or 'ok'))
    sys.exit(bad > 0)
