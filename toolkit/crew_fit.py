"""Finds where a kerbal's head fits in each seat of a cockpit, for the kerbals that plugin/Crew.cs shows from outside, and writes it into the interior's .cfg as
kerbachCrewPlace = up, ahead   (metres from the pilot's eyes, the empty 'Eyes', to the kerbal's eyes; one line per seat, in the order of the InternalSeat modules).
Usage: python crew_fit.py PARTSDIR id [id ...]. cockpits.py runs it by itself; for a cockpit made another way run it by hand.
The head has the measures of KSP's own kerbals (the woman's hair included) and SPARE metres to spare all round."""
import sys, os, re, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, crew_seat
from mathutils import Vector as V, Quaternion as Q, Matrix
from mathutils.bvhtree import BVHTree
from io_object_mu.mu import Mu
HANG = Matrix(((-1, 0, 0), (0, 0, -1), (0, -1, 0))).to_4x4()                              # how KSP hangs an interior, in Blender's axes: up = -Y, nose = +Z
SPARE = .012
# head, measured from the point between the eyes: (up, half width, behind, ahead) from the chin to the crown, then the woman's bun
HEAD = (((-.225, .068, .18, -.07), (-.165, .125, .23, .005), (-.005, .133, .25, .028), (.14, .143, .27, .024), (.195, .147, .275, .024), (.23, .135, .25, .02), (.25, .112, .195, -.005)), ((.17, .065, .28, -.14), (.255, .06, .278, -.145), (.27, .04, .26, -.19)))
def head(size=1.):
    """Triangles of the head round the eyes, as (side, up, ahead)."""
    n = 24; P, T = [], []
    for rows in HEAD:
        k = len(P); last = len(rows)-1
        for j, (y, w, b, f) in enumerate(rows):
            for i in range(n): c, s = math.cos(2*math.pi*i/n), math.sin(2*math.pi*i/n); p = lambda u, e: math.copysign(abs(u)**e, u); P.append((size*w*p(c, .8)+SPARE*c, size*y+(SPARE if j == last else 0), size*((f-b)/2+(f+b)/2*p(s, .8))+SPARE*s))
        T += [t for r in range(last) for i in range(n) for q in [(k+r*n+i, k+r*n+(i+1) % n, k+r*n+n+(i+1) % n, k+r*n+n+i)] for t in ((q[0], q[1], q[2]), (q[0], q[2], q[3]))]+[(k+last*n, k+last*n+i, k+last*n+i+1) for i in range(1, n-1)]
    return P, T
def read(f, base):
    """Meshes that can be seen, and the places of all transforms."""
    mu = Mu().read(f); mesh, place = {}, {}
    def walk(m, up):
        t = m.transform; w = up@Matrix.Translation(t.localPosition)@Q(t.localRotation).to_matrix().to_4x4(); place[t.name] = w; s = getattr(m, 'shared_mesh', None)
        if s and hasattr(m, 'renderer') and not hasattr(m, 'collider'): mesh[t.name] = ([w@V(v) for v in s.verts], [tuple(x) for q in s.submeshes for x in q])
        for c in m.children: walk(c, w)
    walk(mu.obj, base); return mesh, place
def tree(meshes): v, f = [], []; [(f.extend(tuple(i+len(v) for i in t) for t in tri), v.extend(p)) for p, tri in meshes]; return BVHTree.FromPolygons(v, f)
def fit(glass, solid, eyes, way=1):
    """(up, ahead) for the highest and least shifted place. Closed: the head comes up from below and stops at the first glass or frame. Open: eyes where a pilot's would be, unless the head must move ahead or down to clear the rim."""
    H, T = head(); H = [(x*way, y, z) for x, y, z in H]; best = None; closed = glass.ray_cast(eyes, V((0, -1, 0)))[0] is not None
    hits = lambda b, up, ahead: len(BVHTree.FromPolygons([(eyes.x+x, eyes.y-y-up, eyes.z+way*(z+ahead)) for x, y, z in H], T).overlap(b))
    def through(up, ahead):
        n = 0
        for x, y, z in H: a = V((eyes.x, eyes.y-y-up, eyes.z+way*(ahead-.11))); d = V((eyes.x+x, a.y, eyes.z+way*(z+ahead)))-a; n += d.length > .01 and solid.ray_cast(a, d.normalized(), d.length)[0] is not None
        return n/len(H)
    def squeezed(up, ahead):
        """How far his back is inside the seat, whose back can't stand further aft than the wall behind it (Camel, Dr.I, Fury, SPAD)."""
        hit = solid.ray_cast(V((eyes.x, eyes.y-up+.33, eyes.z+way*(ahead-.08))), V((0, 0, -way)), crew_seat.BACK-.08)[3]; return 0 if hit is None else max(0, crew_seat.BACK-.08-.03-hit)
    for ahead in (i*.02 for i in range(8)):
        for i in range(61):
            up = -.30+i*.005; g = hits(glass, up, ahead)
            if closed and g: break
            r = up-ahead*.3-.6*through(up, ahead)-squeezed(up, ahead)                                             # what goes through the rim or the head rest counts against a place, by its share of the head
            if best is None or r > best[0]: best = r, up, ahead
    return best and best[1:]
def under(out, eyes):
    """Is the first thing over these eyes the skin, not glass? Then the skin stops the head too (the Lancaster's wireless operator looked out through the roof)."""
    up = lambda n: n in out and tree([out[n]]).ray_cast(eyes, V((0, -1, 0)))[3] or 9.
    return up('Skin') < min(up('Glass'), up('Canopy'))
def fits(d, id):
    out, _ = read(f'{d}/cockpit_{id}.mu', Matrix()); _, place = read(f'{d}/cockpit_iva_{id}.mu', HANG); cfg = f'{d}/../Spaces/cockpit_iva_{id}.cfg'; s = open(cfg).read()
    glass = tree([m for n, m in out.items() if n in ('Glass', 'Canopy')]); roof = tree([m for n, m in out.items() if n in ('Glass', 'Canopy', 'Skin')]); solid = tree([m for n, m in out.items() if n not in ('Glass', 'Canopy')]); lines = []
    for q in re.findall(r'seatTransformName\s*=\s*(\S+)', s):
        p = place[q].translation; eyes = min((w.translation for n, w in place.items() if n.startswith('Eyes')), key=lambda e: (e-p).length, default=p-V((0, .42, 0))); way = 1 if (place[q].to_3x3()@V((0, 1, 0))).z > 0 else -1; r = fit(roof if under(out, eyes) else glass, solid, eyes, way)                 # a gunner may face aft
        assert r, f'{id}: no room for a head at {q}'; lines.append('\tkerbachCrewPlace = %.3f, %.3f\n' % r); print(id, q, 'eyes %.3f up, %.3f ahead' % r)
    s = re.sub(r'\tkerbachCrewPlace = .*\n', '', s); i = s.index('\tMODEL'); s = s[:i]+''.join(lines)+s[i:]
    # KSP looks out .602 above a seated kerbal's origin, our seats are .42 below the eyes: without this the view from the seat is above the glass
    if 'kerbalOffset' not in s: s = re.sub(r'(\t\tseatTransformName = .*\n)', r'\1\t\tkerbalOffset = 0, -0.18, 0\n', s)
    open(cfg, 'w', newline='').write(s)
if __name__ == '__main__': [fits(sys.argv[1], i) for i in sys.argv[2:]]
