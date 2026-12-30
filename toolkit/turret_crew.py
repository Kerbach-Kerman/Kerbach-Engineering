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
# Under a belly he sits upright with his head up in the aircraft's hull, his eyes a little below the ring, his knees drawn up and bent forward over the guns as far as the dome needs.
# A few outer points of KSP's own seated kerbals, man and woman, from the point between the eyes: (side, up, ahead) in metres, one half, with the legs swung TUCK degrees about the hips
TUCK, ROUND = -70, .026                                 # ROUND: how far the real figure reaches past these points
HEAD_ = ((.03, -.22, -.10), (0, .27, -.21), (.05, .03, .05), (.14, .17, -.08), (0, -.07, -.25), (0, .21, .02), (.07, .12, -.26), (.13, -.12, -.15), (0, -.13, .02), (.13, -.02, -.02), (.12, .21, -.19), (.06, .24, -.07), (.09, -.16, -.05), (.06, -.14, -.22), (0, -.22, -.18), (.12, .22, -.12), (.07, -.22, -.16), (.11, .03, .01))
BODY = ((0, -.41, -.10), (0, -.15, -.28), (.22, -.27, .05), (.18, -.29, -.16), (.09, -.15, -.01), (.08, -.36, .05), (.14, -.17, -.19), (.07, -.37, -.18), (.23, -.35, -.04), (.10, -.38, -.06), (.14, -.29, .09), (.19, -.36, .04), (0, -.39, -.18), (.06, -.17, -.28), (.25, -.30, .01), (.19, -.31, .08), (.22, -.33, -.11))
def under(k):
    """The same for a turret under a belly: (side, up, ahead, lean forward in degrees, TUCK); up is still away from the aircraft, so it is how far his eyes hang below its skin."""
    import dome_turrets as d, glazing
    from scipy.spatial import ConvexHull
    s = d.Shell(k); r, h = s.q[::-1, 0], s.q[::-1, 1]; G = guns(k); found = []
    both = lambda p: np.array([(m*x, y, z) for x, y, z in p for m in ((1, -1) if x else (1,))]); P0, n = np.vstack([both(HEAD_), both(BODY)]), len(both(HEAD_)); parts = [(a, ConvexHull(P0[a:b]).simplices+a) for a, b in ((0, n), (n, len(P0)))]
    for lean in range(0, 46, 5):
        c, q = math.cos(math.radians(lean)), math.sin(math.radians(lean)); P = P0@np.array(((1, 0, 0), (0, c, q), (0, -q, c)))
        for up in np.arange(.06, .24, .02):
            y = up-P[:, 1]+ROUND*.7; free = np.interp(y, h, r)-glazing.DEEP-ROUND*.7; free[y > k.roof-.012] = -1; free[y < .02] = 9      # above the ring he is in the hull
            for ahead in np.arange(-.10, .20, .03):
                for side in np.arange(-.20, .21, .04):
                    if (np.hypot(P[:, 0]+side, P[:, 2]+ahead) <= free).all(): found.append((min(up, .18)-.0012*lean-.15*abs(side)-.1*abs(ahead), side, up, ahead, lean, P))
    best = None; found.sort(key=lambda f: -f[0])
    for score, side, up, ahead, lean, P in found:
        if best and score <= best[0]: break
        t = [BVHTree.FromPolygons([(x*CHEEK+side, up-y, z+ahead) for x, y, z in P], T.tolist()) for _, T in parts]; hit, rest = (sum(len(b.overlap(g)) > 0 for g in G) for b in t); score -= .012*hit+.003*rest      # his face matters more than his knees
        if best is None or score > best[0]: best = score, float(side), float(up), float(ahead), lean, TUCK, hit, rest
    assert best, 'no room for a gunner under a belly'; return best[1:]
if __name__ == '__main__':
    import sys, dome_turrets as d
    for q in sys.argv[1:] or d.PARTS: print(q, 'eyes %.2f to the left, %.2f up, %.2f ahead; touches the guns at %d of 12' % place(d.DOMES[q]), '| under a belly %.2f to the left, %.2f down, %.2f ahead, leans %d; head %d, body %d of 12' % (lambda b: b[:4]+b[5:])(under(d.DOMES[q])), flush=True)
