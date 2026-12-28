"""Shapes of the jets' and the Komet's nose sections, measured off scale drawings; cockpits.py turns them into parts.
A nose is a table of (x behind the nose's tip, top, bottom, half width, height of the widest place, roundness below, roundness above); between the lines it runs smoothly, and at the tip it is blunt like the real thing.
RISE is what stands on it under and behind the canopy: (x, half width at its foot, crown, roundness): the metal spine or the outline of fixed rear glazing.
Sources: Me 262 A-1a, Meteor F.4 and P-59A-1 from airwar.ru's three-views, P-80A from the manual's section drawing, Me 163 B from the fuselage layout drawing. Scale checked on span and length; cross-sections fitted to the front views."""
import math

def pchip(X, Y, x):
    """Smooth curve through points that never overshoots them."""
    if x <= X[0]: return Y[0]
    if x >= X[-1]: return Y[-1]
    h = [b-a for a, b in zip(X, X[1:])]; d = [(b-a)/c for a, b, c in zip(Y, Y[1:], h)]; m = [d[0]]
    for i in range(1, len(X)-1):
        if d[i-1]*d[i] <= 0: m.append(0); continue
        w, v = 2*h[i]+h[i-1], h[i]+2*h[i-1]; m.append((w+v)/(w/d[i-1]+v/d[i]))
    m.append(d[-1]); i = next(j for j in range(len(X)-1) if x <= X[j+1]); t = (x-X[i])/h[i]
    return (2*t**3-3*t*t+1)*Y[i]+(t**3-2*t*t+t)*h[i]*m[i]+(3*t*t-2*t**3)*Y[i+1]+(t**3-t*t)*h[i]*m[i+1]
def table(T, x):
    """The table's line at x; near the tip everything grows with the root of x, which makes the nose blunt."""
    X = [math.sqrt(r[0]) for r in T]; return [pchip(X, [r[c] for r in T], math.sqrt(max(0, x))) for c in range(1, len(T[0]))]
def even(P, n):
    d = [0]
    for a, b in zip(P, P[1:]): d.append(d[-1]+math.dist(a, b))
    o = []
    for t in (d[-1]*i/n for i in range(n+1)): i = min(len(P)-2, next(j for j in range(len(P)-1) if d[j+1] >= t-1e-9)); f = (t-d[i])/max(1e-9, d[i+1]-d[i]); o.append((P[i][0]+(P[i+1][0]-P[i][0])*f, P[i][1]+(P[i+1][1]-P[i][1])*f))
    return o
def section(N, R, x):
    """25 points from the belly to the crown, the 5th where the lower corner would be."""
    t, b, w, zc, lo, hi = table(N, x); w = max(w, .004); t, b = max(t, zc+.004), min(b, zc-.004)
    low = [(w*math.cos(a)**(2/lo), zc-(zc-b)*math.sin(a)**(2/lo)) for a in (math.pi/2*(1-i/40) for i in range(41))]; low[0] = (0, b); k = 18
    up = low[k:]+[(w*max(0, math.cos(a))**(2/hi), zc+(t-zc)*math.sin(a)**(2/hi)) for a in (math.pi/2*i/60 for i in range(1, 61))]; up[-1] = (0, t)
    if R and x >= R[0][0]:
        i = next((j for j in range(len(R)-1) if x <= R[j+1][0]), len(R)-2); X = [q[0] for q in R]; s, c, n = (pchip(X, [q[j] for q in R], x) for j in (1, 2, 3))
        if s > .004 and c > t+.002:
            z = foot(N, x, s); up = [p for p in up if p[1] < z-1e-6 or p[0] > s+.02]; up += rise(s, z, c, n)
    low = low[:k+1]; return tuple((round(y, 4), round(z, 4)) for y, z in even(low, 4)+even(up, 20)[1:])
def foot(N, x, s):
    """Height of the plain nose's upper skin at a distance from the middle."""
    t, b, w, zc, lo, hi = table(N, x); return zc+(t-zc)*max(0, 1-(s/w)**hi)**(1/hi)
def rise(s, z, c, n, m=24): return [(s*max(0, math.cos(a))**(2/n), z+(c-z)*math.sin(a)**(2/n)) for a in (math.pi/2*i/m for i in range(m+1))]
def hoop(x0, x1, s, z, c, n):
    """Measured hood hoop: its foot at x0, its top at x1, half width s, foot height z, crown c."""
    return (tuple((x0+(x1-x0)*((v-z)/(c-z))**1.2, y, v) for y, v in rise(s, z, c, n, 14)),)
def shape(N, R, L, more=()):
    """(body, cuts) for a COCKPITS line."""
    X = sorted({0, .014, .04, .09, .17, .28, .42, .62, .9, L}|{round(1.25+.35*i, 3) for i in range(20) if 1.25+.35*i < L-.1}|set(more)); C = tuple((x, section(N, R, x)) for x in X)
    return tuple((x, round(max(.004, max(q[0] for q in c)), 4), table(N, x)[3], c[-1][1], c[0][1], 2.5, 2.1) for x, c in C), C

# Messerschmitt Me 262 A-1a. Height 0 is the nose's tip. The front view gives the rounded triangle: widest low down.
ME262 = ((0, 0, 0, 0, 0, 2, 2), (.125, .14, -.15, .165, 0, 2, 2), (.45, .27, -.285, .32, 0, 2, 2), (.95, .385, -.40, .465, -.03, 2.05, 1.95), (1.5, .475, -.475, .61, -.08, 2.2, 1.85), (2.0, .53, -.52, .705, -.15, 2.4, 1.75), (2.4, .57, -.55, .77, -.22, 2.7, 1.65), (3.0, .605, -.585, .825, -.32, 3.1, 1.55),
         (3.5, .64, -.605, .845, -.36, 3.4, 1.5), (4.0, .655, -.61, .85, -.36, 3.5, 1.5), (4.9, .645, -.61, .845, -.36, 3.5, 1.5), (5.5, .59, -.59, .82, -.35, 3.4, 1.55), (6.02, .53, -.575, .785, -.34, 3.3, 1.6))
ME262R = ((3.99, .36, .90, 1.9), (4.9, .36, .895, 1.9), (5.1, .345, .85, 1.9), (5.35, .31, .772, 1.9), (5.5, .28, .72, 1.9), (5.75, .20, .625, 1.9), (6.0, .04, .54, 1.9), (6.02, .0, .53, 1.9))
# Lockheed P-80A. Height 0 is the drawing's reference line. The last .7 m opens out to the front of the J33's tail (.735 x .775 / .770 round its own middle), which is a little larger than the real fuselage: change both together.
P80 = ((0, -.075, -.085, 0, -.08, 2.1, 2.1), (.05, .10, -.22, .15, -.08, 2.1, 2.1), (.2, .24, -.36, .27, -.07, 2.1, 2.1), (.5, .385, -.475, .39, -.05, 2.1, 2.1), (.8, .485, -.545, .455, -.03, 2.1, 2.1), (1.2, .575, -.60, .515, -.02, 2.1, 2.1), (1.5, .625, -.625, .54, 0, 2.1, 2.1), (2.0, .70, -.65, .57, .02, 2.1, 2.1), (2.6, .755, -.665, .595, .04, 2.1, 2.1),
       (3.3, .765, -.668, .665, .05, 2.1, 2.1), (4.2, .775, -.67, .695, .05, 2.1, 2.1), (4.7, .785, -.68, .71, .052, 2.1, 2.1), (5.34, .8275, -.7175, .735, .0525, 2.1, 2.1))
P80R = ((3.08, .33, 1.035, 2.1), (3.35, .375, 1.075, 2.1), (3.6, .39, 1.06, 2.1), (3.9, .36, 1.02, 2.1), (4.2, .285, .93, 2.1), (4.5, .15, .842, 2.1), (4.64, .03, .79, 2.1), (4.68, 0, .78, 2.1))
# Gloster Meteor F.4.
METEOR = ((0, -.015, -.025, 0, -.02, 2, 2), (.05, .12, -.13, .13, -.01, 2, 2), (.1, .19, -.19, .19, 0, 2, 2), (.2, .25, -.235, .25, 0, 2, 2), (.5, .39, -.335, .36, 0, 2.1, 2.1), (1.04, .60, -.45, .50, 0, 2.2, 2.2), (1.4, .685, -.495, .55, 0, 2.2, 2.4), (2.0, .80, -.54, .605, -.02, 2.3, 2.9), (2.6, .86, -.55, .635, -.04, 2.4, 2.8), (3.1, .875, -.555, .645, -.05, 2.4, 2.6), (3.64, .88, -.56, .65, -.05, 2.4, 2.5))
METEORR = ((1.96, .39, 1.11, 2.1), (2.55, .39, 1.095, 2.1), (2.9, .345, 1.055, 2.1), (3.2, .265, .99, 2.1), (3.45, .15, .92, 2.1), (3.6, .03, .884, 2.1), (3.64, 0, .88, 2.1))
# Bell P-59A-1. An upright egg that runs on into the canopy.
P59 = ((0, .005, -.005, 0, 0, 2, 2), (.05, .10, -.13, .10, -.01, 2, 2), (.2, .21, -.25, .20, -.03, 2, 2), (.43, .31, -.365, .275, -.05, 2, 2), (.93, .455, -.54, .385, -.08, 2, 2), (1.46, .56, -.685, .455, -.10, 2.05, 2.05), (2.0, .625, -.775, .475, -.10, 2.1, 2.1), (2.65, .655, -.805, .48, -.10, 2.1, 2.2), (3.2, .90, -.81, .48, -.10, 2.1, 2.3), (4.1, .925, -.812, .475, -.10, 2.1, 2.3), (4.92, .90, -.815, .47, -.10, 2.1, 2.3))
# Messerschmitt Me 163 B. Height 0 is the rocket's thrust line; the rear end is the joint in front of the engine bay. The rear end is the front of the HWK 109-509's Komet tail (T, D and B in hwk509.py): change both together.
ME163 = ((0, .004, -.004, 0, 0, 2, 2), (.02, .045, -.045, .045, 0, 2, 2), (.09, .065, -.065, .065, 0, 2, 2), (.12, .085, -.085, .09, 0, 2, 2), (.25, .195, -.19, .215, 0, 2, 2), (.5, .33, -.325, .355, 0, 2, 2), (.7, .42, -.41, .435, 0, 2, 2), (1.0, .505, -.51, .505, 0, 2.05, 2.1), (1.3, .55, -.57, .53, 0, 2.1, 2.2), (2.0, .57, -.61, .54, 0, 2.1, 2.2), (2.6, .57, -.60, .55, 0, 2.1, 2.1), (3.0, .60, -.585, .56, 0, 2, 2), (3.41, .689, -.57, .57, 0, 2, 2))
ME163R = ((1.98, .43, .812, 2.2), (2.03, .43, .812, 2.2), (2.4, .43, .794, 2.2), (2.6, .425, .775, 2.2), (2.8, .41, .757, 2.1), (3.0, .37, .736, 2.1), (3.15, .31, .720, 2.0), (3.3, .20, .703, 2), (3.39, .08, .692, 2), (3.41, 0, .689, 2))
