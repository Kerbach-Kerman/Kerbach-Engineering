"""Shape of the A6M2 Model 21's cockpit, for the a6m2 line in cockpits.py. x = metres behind the seam in front of the cockpit, 1.918 behind the spinner's tip; heights from the propeller line.
Measured off the A6M2 Model 21 three-view (side, front and top view, 97.8 points a metre on 9.05 m of length, so good to about a centimetre); widths at both ends checked against tape measurements of an A6M5 (1.094 and .962). There are no cross-sections on it: between top, widest place and belly the sections are ovals fitted to the front view."""
import math
# (x, half width, height of the widest place, top, bottom, roundness below, roundness above) per station; the tops under the glazing are those of the ovals the sides belong to
BODY = ((0, .547, .030, .652, -.565, 2.25, 2.3), (.20, .544, .030, .692, -.574, 2.25, 2.35), (.384, .541, .030, .715, -.570, 2.25, 2.4), (.605, .537, .030, .728, -.562, 2.25, 2.35), (.836, .534, .030, .702, -.557, 2.25, 2.2), (1.20, .527, .030, .708, -.549, 2.25, 2.2),
        (1.565, .518, .025, .714, -.540, 2.25, 2.2), (1.95, .510, .015, .720, -.525, 2.25, 2.2), (2.28, .501, .010, .720, -.512, 2.25, 2.2), (2.565, .490, .005, .690, -.499, 2.25, 2.2), (2.77, .480, 0, .679, -.491, 2.25, 2.2))
def station(x):
    for a, b in zip(BODY, BODY[1:]):
        if x <= b[0]+1e-9: t = max(0, (x-a[0])/(b[0]-a[0])); return [p+(q-p)*t for p, q in zip(a[1:], b[1:])]
    return BODY[-1][1:]
def section(x, n=25):
    """n points (half width, up) from the belly to the crown."""
    hw, zc, t, b, lo, hi = station(x); o = []
    for i in range(n):
        a = -math.pi/2+math.pi*i/(n-1); c, s = max(0, math.cos(a)), math.sin(a); h, e = (t-zc, hi) if s >= 0 else (zc-b, lo); r = ((c/hw)**e+(abs(s)/h)**e)**(-1/e); o.append((r*c if 0 < i < n-1 else 0, zc+r*s))
    return tuple(o)
def deck(x, y): hw, zc, t, _, _, hi = station(x); return zc+(t-zc)*(1-(y/hw)**hi)**(1/hi)
CUTS = tuple((s[0], section(s[0])) for s in BODY)
SILL = ((.345, .130, None), (.605, .245, None), (.665, .343, .566), (.836, .348, .563), (1.20, .347, .565), (1.565, .345, .572), (2.28, .335, .575), (2.42, .315, None), (2.545, .272, None), (2.65, .195, None), (2.72, .105, None), (2.75, .030, None))
def rim(i): x, y, z = SILL[i]; return x, y, deck(x, y) if z is None else z
def sill(x):
    P = [rim(i) for i in range(len(SILL))]
    for a, b in zip(P, P[1:]):
        if x <= b[0]+1e-9: t = (x-a[0])/(b[0]-a[0]); return a[1]+(b[1]-a[1])*t, a[2]+(b[2]-a[2])*t
def hoop(x, y, z, top, lift=0.):
    """Half a hoop from the sill to the crown: a nearly flat side up to the lengthwise frame at (y, z), then the curved upper pane. Two lists that share the frame's point."""
    s, u = sill(x); m = ((s+y)/2+.010, (u+z)/2); k = (y*.70, top-.004); side = [(s+lift, u), (m[0]+lift, m[1]), (y+lift, z)]
    up = [((1-t)**2*(y+lift)+2*t*(1-t)*k[0], (1-t)**2*z+2*t*(1-t)*k[1]+t*t*top) for t in (i/8 for i in range(9))]
    return [(x, *p) for p in side], [(x, *p) for p in up]
FOOT, BROW = [(.345, y, deck(.345, y)+.001) for y in (.130, .065, 0)], [(.685, .120, .938), (.692, .060, .972), (.694, 0, .983)]
ARCH = hoop(.836, .200, .934, 1.040)
HOOD = [hoop(.840, .200, .934, 1.041, .003), hoop(1.190, .200, .938, 1.072, .003), hoop(1.558, .200, .935, 1.017, .003)]
TAIL = [hoop(1.562, .198, .925, 1.009), hoop(1.944, .195, .882, .964), hoop(2.281, .160, .800, .882), hoop(2.545, .080, .755, .782)]
LAST = hoop(2.42, .126, .780, .840)                       # the bottom of the last bay follows the bend of the opening's edge
def panes():
    """Curves of (x, side, up), frame widths (first curve, last curve, beginnings, ends), glass or not, mirrored or right across, steps along a curve."""
    M, C = rim(1), rim(2); N = BROW[0]; P = [(FOOT, BROW, (.026, .024, .024, 0), True, 'across', 4)]
    low = lambda z: tuple(p+(q-p)*(z-C[2])/(N[2]-C[2]) for p, q in zip(ARCH[0][0], ARCH[0][-1]))
    CR = [(.765, y, z) for y, z in ((.162, .938), (.142, .967), (.114, .992), (.080, 1.010), (.040, 1.021), (0, 1.024))]
    P += [((FOOT[0], (.3451, .130, FOOT[0][2]+.0001)), (M, N), (0, .014, .014, .014), True, 'both', 2),                                          # three-cornered side pane, from the front pane's edge to the slanting post
          (((.345, .130, FOOT[0][2]-.012), (M[0], M[1], M[2]-.012)), (FOOT[0], M), (0, 0, 0, 0), False, 'both', 2),
          ((C, ARCH[0][0]), (M, low(M[2])), (N, ARCH[0][-1]), (.030, .014, .018, .016), True, 'both', 3),                                           # four-cornered one behind it
          (BROW, CR, ARCH[1], (.016, .024, .018, 0), True, 'top', 4)]                                                                                    # curved pane over the brow
    for (a, A), (b, B), f, g in ((*HOOD[:2], .030, .022), (*HOOD[1:], .022, .030), (*TAIL[:2], .030, .018), (*TAIL[1:3], .018, .018), (*TAIL[2:], .018, .026)):
        fixed = a[0][0] > 1.56; mid = lambda p, q: [((x+u)/2, (y+v)/2, (z+w)/2+(.004 if not fixed else .002)) for (x, y, z), (u, v, w) in zip(p, q)]
        P += [((a, b), (f, g, .045 if not fixed else .022, .012), True, 'both', 3), ((A, mid(A, B), B) if not fixed else (A, B), (f, g, .012, 0 if fixed else .012), True, 'across' if fixed else 'both', 4)]
        P[-2] = ((a, LAST[0], b) if a[0][0] > 2.2 else (a, b))+P[-2][1:]; P[-1] = tuple(P[-1][0])+P[-1][1:]
    a, A = TAIL[-1]; h = a+A[1:]; r = [rim(8), rim(9), rim(10), rim(11), (2.760, 0, station(2.757)[2])]; r = [(x+.004, y+.006*(y > 0), z-.006) for x, y, z in r]                                        # sheet metal cone behind the last panes, down to the rounded end of the opening
    def even(p, n=9):
        d = [0]
        for u, v in zip(p, p[1:]): d.append(d[-1]+math.dist(u, v))
        o = []
        for t in (d[-1]*i/(n-1) for i in range(n)): i = min(len(p)-2, next(j for j in range(len(p)) if d[j+1] >= t-1e-9)); u = (t-d[i])/(d[i+1]-d[i]); o.append(tuple(v+(w-v)*u for v, w in zip(p[i], p[i+1])))
        return o
    h, r = even(h), even(r); P.append((h, [tuple((v+w)/2+(.008*min(1, i/2) if j == 2 else 0) for j, (v, w) in enumerate(zip(p, q))) for i, (p, q) in enumerate(zip(h, r))], r, (0, 0, 0, 0), False, 'both', 8))
    return tuple(P)
def bars():
    """Slim bars over the joints between the panes: along the lengthwise frames, and round the hoops where two pieces meet."""
    c = [[h[0][-1] for h in HOOD], [h[0][-1] for h in (*TAIL[:3], LAST, TAIL[3])], [BROW[0], ARCH[0][-1]], [FOOT[0], BROW[0]], [rim(1), BROW[0]], BROW]+[h[0][::2]+h[1][2::2] for h in (hoop(.838, .200, .934, 1.040, .002), hoop(1.560, .199, .930, 1.013, .002))]
    def out(x, y, z): r = max(1e-6, math.hypot(y, z-.45)); return x, y+.006*y/r, z+.006*(z-.45)/r                          # a little outwards, so that the pilot hardly sees them
    return tuple(('bar', tuple(out(*p) for p in q)) for q in c)
