"""Fuselage sections of the Fokker Dr.I, for cockpits.py. x here = metres behind the real firewall; the Oberursel brings the first JOINT metres of the fuselage with it.
Side view: the three-view on airwar.ru (fokdr1-1.gif, 156.5 points a metre); steel tube frame, widths and the front section: Flight 1918, a captured machine drawn to scale. Between them the skin runs straight.
The rounded top deck, the three-cornered side panels that lead the round cowl into the flat sides, and the belly round the lower wing all follow from those two."""
import math
JOINT, END, R, POINT = .33, 2.30, .530, 1.9                         # joint with the engine, rear end (a frame of the tubes), radius of the cowl, where the side panels run out into the flat sides
def table(T, x):
    for a, b in zip(T, T[1:]):
        if x <= b[0]: return a[1]+(b[1]-a[1])*max(0, (x-a[0])/(b[0]-a[0]))
    return T[-1][1]
BOTTOM = ((0, -.340), (.17, -.392), (.362, -.426), (.554, -.443), (.80, -.443), (1.364, -.430), (1.768, -.403), (2.30, -.340))
CROWN = ((0, .530), (1.0, .522), (1.214, .518), (1.746, .526), (2.30, .484))      # the last two: ridge of the fairing behind the pilot
BOX = ((0, .358), (1.40, .358), (1.785, .345), (2.30, .328))                       # half width of the tube frame with its fabric
def section(x):
    """25 points from the belly to the crown: 5th = lower corner, 11th = crease of the side panel, 17th = upper longeron."""
    w = table(BOX, x); f = max(0, 1-x/POINT); g = max(0, 1-x/1.2); wb = w+.062*max(0, 1-x/.79); wm = w+(R-.358)*f; zb = table(BOTTOM, x); zt = table(((0, .391), (.6, .386), (2.30, .368)), x); c = table(CROWN, x)
    low, mid, top = (wb, zb), (wm, 0), (w, zt); P = [(wb*i/4, zb) for i in range(4)]
    for A, B in ((low, mid), (mid, top)):
        for i in range(6):
            y, z = (A[0]+(B[0]-A[0])*i/6, A[1]+(B[1]-A[1])*i/6); k = 1+(max(1, R/math.hypot(y, z))-1)*g; P.append((y*k, z*k) if i else (y, z))
    P.append(top); h = c-zt; r = (w*w+h*h)/(2*h); end = math.asin(min(1, w/r)); arc = [(r*math.sin(end*(1-i/8)), c-r+r*math.cos(end*(1-i/8))) for i in range(9)]
    b = table(((1.746, w-.012), (2.30, .224)), x); hill = [top, (b, zt+.003)]+[(b*(1-t), zt+.003+(h-.003)*(t if t < 1 else 1)*(1 if t < .7 else 1-.10*math.sin(math.pi*(t-.7)/.3)*0)) for t in (i/7 for i in range(1, 8))]
    hill[-2] = (hill[-2][0], hill[-2][1]-.004); hill[-1] = (0, c)
    t = max(0, min(1, (x-1.746)/(2.30-1.746))); return P+[(a[0]+(q[0]-a[0])*t, a[1]+(q[1]-a[1])*t) for a, q in zip(arc[1:], hill[1:])]
def rim(z): return math.sqrt(R*R-z*z)
X = (.33, .554, .80, 1.05, 1.214, 1.47, 1.746, 1.9, 2.30)
CUTS = tuple((round(x-JOINT, 4), tuple((round(y, 4), round(z, 4)) for y, z in section(x))) for x in X)
BODY = tuple((c[0], max(y for y, _ in c[1]), 0, c[1][-1][1], c[1][0][1], 2.7, 2.5) for c in (CUTS[0], CUTS[2], CUTS[4], CUTS[6], CUTS[-1]))
def half(x, z):
    """Half width of the top deck at a height."""
    p = section(x)[16:]
    for (y0, z0), (y1, z1) in zip(p, p[1:]):
        if z0 <= z <= z1: return y0+(y1-y0)*(z-z0)/(z1-z0)
    return 0
# the opening: heights of its edge off the side view, on the skin of the deck
EDGE = ((1.214, .5165), (1.235, .500), (1.27, .474), (1.31, .454), (1.385, .428), (1.49, .414), (1.575, .420), (1.66, .456), (1.713, .493), (1.746, .521))
def edge(x):
    """Smooth curve through those heights."""
    i = min(len(EDGE)-2, max(j for j, e in enumerate(EDGE) if e[0] <= x+1e-9)); (a, p), (b, q) = EDGE[i:i+2]; s = lambda j: (EDGE[min(len(EDGE)-1, j+1)][1]-EDGE[max(0, j-1)][1])/(EDGE[min(len(EDGE)-1, j+1)][0]-EDGE[max(0, j-1)][0]); t, h = (x-a)/(b-a), b-a
    return (2*t**3-3*t*t+1)*p+(t**3-2*t*t+t)*h*s(i)+(3*t*t-2*t**3)*q+(t**3-t*t)*h*s(i+1)
XS = (1.214, 1.224, 1.238, 1.255, 1.28, 1.31, 1.35, 1.40, 1.45, 1.50, 1.55, 1.60, 1.64, 1.675, 1.705, 1.728, 1.740, 1.746)
SILL = tuple((round(x-JOINT, 4), round(half(x, edge(x)), 4), None) for x in XS)
