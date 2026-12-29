"""Where the gunner sits in a dome turret, for the kerbal that plugin/Crew.cs shows from outside. The gunner stays upright and turns with the dome while the guns swing past him.
place(k) -> (side, up, ahead) of the point between his eyes, from the middle of the ring on the aircraft's skin; + is left. dome_iva.py writes it into the interior's .cfg as kerbachCrewAt.
His head stays under the glass and as clear of the guns as the dome allows, at every elevation."""
import bpy, math, numpy as np
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree
from crew_fit import head
CHEEK = .68                                             # share of the head's width that must stay clear of the guns: he may lay his cheek on one
def guns(k, steps=6):
    """The breeches, turned to elevations from the lowest to the highest: trees in (side, up, ahead)."""
    import dome_turrets as d
    g, n = d.breeches(k); out = []
    for m in (g, n):
        for i in range(steps):
            a = math.radians(k.pitch[0]+(k.pitch[1]-k.pitch[0])*i/(steps-1)); c, s = math.cos(a), math.sin(a)
            out.append(BVHTree.FromPolygons([(v.x, k.H+v.y*c+v.z*s, v.z*c-v.y*s) for v in m.v], m.f))
    return out
def place(k):
    import dome_turrets as d, glazing
    s = d.Shell(k); H, T = head(); P = np.array(H); r, h = s.q[::-1, 0], s.q[::-1, 1]; G = guns(k); best = None      # radius of the dome by height
    for up in np.arange(.02, k.roof-.2, .01):
        y = P[:, 1]+up; free = np.interp(y, h, r)-glazing.DEEP-.004; free[y > k.roof-.03] = -1; free[y < .02] = 9
        for ahead in np.arange(-.12, .16, .02):
            for side in np.arange(0, .22, .02):
                for m in ((1, -1) if side else (1,)):
                    if (np.hypot(P[:, 0]+m*side, P[:, 2]+ahead) > free).any(): continue
                    t = BVHTree.FromPolygons([(x*CHEEK+m*side, y_+up, z+ahead) for x, y_, z in H], T); hit = sum(len(t.overlap(g)) > 0 for g in G); score = up-.05*hit-.15*side-.3*abs(ahead)
                    if best is None or score > best[0]: best = score, float(m*side), float(up), float(ahead), hit
    assert best, 'no room for a head'; return best[1:]
if __name__ == '__main__':
    import sys, dome_turrets as d
    for q in sys.argv[1:] or d.PARTS: p = place(d.DOMES[q]); print(q, 'eyes %.2f to the left, %.2f up, %.2f ahead; touches the guns at %d of 12' % p)
