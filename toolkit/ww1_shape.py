"""Fuselage shapes of the Albatros D.Va, the American DH-4 and the Bristol F.2B, used both by their cockpits (cockpits.py) and by the cowls of their engines (ww1_cowl.py), so that the two always meet.
X = metres behind the front of the spinner or propeller hub, heights from the propeller line. Measured off scale drawings:
Albatros: three-view on airwar.ru (albd5-1.gif, 126.8 points a metre), formers of McHard's 1/8 plan. DH-4: side view and frames on airwar.ru (dh4-3.gif, 284 a metre), front views; no true cross-section was found, the deck's roundness comes from Musciano's plan, and over the engine from the room its camshafts need.
Bristol: three-view with sections AA, BB, CC on drawingdatabase.com (316 a metre) and the frames on airwar.ru (brisrtf2b-2.gif, 350 a metre).
Every section is 25 points (half width, up) from the belly to the crown."""
import math
def curve(T, x):
    """Smooth curve through a table (x, value ...), never past the measured values."""
    if x <= T[0][0]: return T[0][1:]
    if x >= T[-1][0]: return T[-1][1:]
    i = max(j for j in range(len(T)-1) if T[j][0] <= x); X = [t[0] for t in T]; h = X[i+1]-X[i]; t = (x-X[i])/h; out = []
    for c in range(1, len(T[0])):
        v = [q[c] for q in T]; g = [(b-a)/(q-p) for a, b, p, q in zip(v, v[1:], X, X[1:])]; m = lambda j: g[0] if j == 0 else g[-1] if j == len(T)-1 else 0 if g[j-1]*g[j] <= 0 else 2*g[j-1]*g[j]/(g[j-1]+g[j])
        out.append((2*t**3-3*t*t+1)*v[i]+(t**3-2*t*t+t)*h*m(i)+(3*t*t-2*t**3)*v[i+1]+(t**3-t*t)*h*m(i+1))
    return tuple(out)
def even(P, n):
    """n+1 points spread evenly along a line of points."""
    d = [0]; o = []; i = 0
    for a, b in zip(P, P[1:]): d.append(d[-1]+math.dist(a, b))
    for k in range(n+1):
        t = d[-1]*k/n
        while i < len(P)-2 and d[i+1] < t: i += 1
        f = min(1, max(0, (t-d[i])/max(1e-9, d[i+1]-d[i]))); o.append(tuple(a+(b-a)*f for a, b in zip(P[i], P[i+1])))
    return o
def arc(w, low, top, n, m=80):
    """Quarter of a rounded box from (w, low) up to (0, top)."""
    return [(w*math.cos(a)**(2/n), low+(top-low)*math.sin(a)**(2/n)) for a in (math.pi/2*i/m for i in range(m))]+[(0, top)]
def box(w, bottom, r, side, top, n, sharp=False):
    """Flat belly, lower corner (the 5th point) with radius r, straight side, arched top. sharp = a cockpit's section, whose corner is a point."""
    if sharp: return [(w*i/4, bottom) for i in range(5)]+even([(w, bottom), (w, side)], 10)[1:]+even(arc(w, side, top, n), 10)[1:]
    c = [(w-r+r*math.sin(a), bottom+r-r*math.cos(a)) for a in (math.pi/2*i/4 for i in range(5))]
    return [((w-r)*i/2, bottom) for i in range(2)]+c+even([c[-1], (w, side)], 7)[1:]+even(arc(w, side, top, n), 11)[1:]

# ---- Albatros D.Va. Its Mercedes has the propeller .07 further back, so there x = X+.07; the cylinders stand in an opening .21 wide on each side
class albatros:
    JOINT, OPEN = 1.98, .21
    CROWN = ((.30, .33), (.55, .41), (.80, .475), (1.19, .55), (1.52, .59), (1.84, .613), (1.98, .620), (2.42, .647), (2.80, .625), (3.13, .588), (3.72, .527))
    BELLY = ((.30, -.33), (.40, -.385), (.57, -.455), (.74, -.495), (.91, -.53), (1.10, -.555), (1.35, -.58), (1.60, -.588), (1.98, -.590), (2.42, -.585), (2.80, -.570), (3.17, -.530), (3.72, -.483))
    WIDE = ((.30, .33), (.38, .355), (.55, .378), (.80, .395), (1.19, .420), (1.50, .437), (1.98, .445), (2.42, .430), (2.80, .415), (3.13, .392), (3.72, .345))
    def section(x, opening=True):
        t, b, w = (curve(T, x)[0] for T in (albatros.CROWN, albatros.BELLY, albatros.WIDE)); m, h = (t+b)/2, (t-b)/2; n = 2+.1*min(1, max(0, (x-.30)/.5)); p = lambda a: (w*math.cos(a)**(2/n) if a < math.pi/2-1e-9 and a > -math.pi/2+1e-9 else 0, m+h*math.copysign(abs(math.sin(a))**(2/n), a))
        if not opening: return [p(-math.pi/2+math.pi*i/24) for i in range(25)]
        a0 = math.acos((albatros.OPEN/w)**(n/2)); return [p(-math.pi/2+(a0+math.pi/2)*i/20) for i in range(20)]+[p(a0+(math.pi/2-a0)*i/4) for i in range(5)]
# ---- Airco DH-4 with the Liberty
class dh4:
    JOINT = 2.05
    CROWN = ((.235, .755), (.42, .760), (1.83, .775), (2.05, .745), (2.25, .710), (2.885, .765), (3.98, .757), (4.04, .69), (4.10, .612), (4.93, .608), (5.21, .565))
    BELLY = ((.235, -.530), (1.0, -.555), (1.49, -.575), (1.58, -.42), (1.80, -.46), (2.05, -.480), (2.5, -.505), (3.0, -.505), (3.6, -.480), (4.0, -.455), (4.5, -.410), (4.9, -.370), (5.21, -.345))
    WIDE = ((.235, .390), (4.70, .390), (4.93, .368), (5.21, .325))
    SIDE = ((.235, .47), (1.62, .45), (2.05, .385), (4.0, .385), (4.9, .360), (5.21, .350))                   # where the arch begins: the upper longeron
    ROUND = ((.235, 3.2), (1.62, 3.1), (2.05, 2.1), (3.98, 2.05), (4.10, 3.6), (4.93, 3.2), (5.21, 2.4))
    CORNER = ((.235, .15), (.42, .15), (.8, .09), (1.49, .05), (1.83, .02), (2.05, .012))
    def section(x, sharp=False): return box(*(curve(T, x)[0] for T in (dh4.WIDE, dh4.BELLY, dh4.CORNER, dh4.SIDE, dh4.CROWN, dh4.ROUND)), sharp)
# ---- Bristol F.2B with the Falcon
class bristol:
    JOINT = 2.15
    CROWN = ((.245, .705), (.46, .710), (1.65, .697), (2.42, .690), (2.72, .690), (2.76, .447), (3.0, .485), (3.83, .482), (4.30, .458))
    BELLY = ((.245, -.24), (.30, -.262), (.46, -.280), (1.0, -.355), (1.65, -.440), (1.80, -.450), (4.0, -.455), (4.30, -.447))
    WIDE = ((.245, .386), (3.60, .386), (3.96, .372), (4.30, .355))
    SIDE = ((.245, .33), (.46, .30), (1.5, .27), (2.15, .25), (2.50, .28), (2.72, .35), (2.76, .37), (3.0, .43), (3.83, .43), (4.30, .405))
    ROUND = ((.245, 2.3), (.46, 2.3), (.70, 2.75), (1.65, 2.75), (2.15, 2.1), (2.72, 2.1), (2.76, 2.6), (4.30, 2.6))
    CORNER = ((.245, .16), (.46, .13), (1.0, .07), (1.65, .02), (2.15, .012))
    def section(x, sharp=False): return box(*(curve(T, x)[0] for T in (bristol.WIDE, bristol.BELLY, bristol.CORNER, bristol.SIDE, bristol.CROWN, bristol.ROUND)), sharp)
def cuts(A, X, zero, **k):
    """Sections for a cockpit: x from the joint, heights from the middle of the engine's flat end, which lies at `zero`."""
    return tuple((round(x-A.JOINT, 4), tuple((round(y, 4), round(z-zero, 4)) for y, z in A.section(x, **k))) for x in X)
def body(C, X, J): return tuple((c[0], max(y for y, _ in c[1]), 0, c[1][-1][1], c[1][0][1], 2.5, 2.2) for c in C if any(abs(c[0]+J-x) < 1e-6 for x in X))
def sill(J, zero, S): return tuple((round(x-J, 4), y, None if z is None else round(z-zero, 4)) for x, y, z in S)
def hole(J, x0, x1, half):
    """Round opening in a flat deck, seen from above."""
    m, r = (x0+x1)/2, (x1-x0)/2; return tuple((round(m-r*math.cos(a)-J, 4), round(max(.03, half*math.sin(a)), 4), None) for a in (math.pi*i/16 for i in range(17)))
ALBATROS = cuts(albatros, (1.98, 2.20, 2.43, 2.62, 2.80, 2.98, 3.13, 3.42, 3.72), -.12, opening=False)
DH4 = cuts(dh4, (2.05, 2.25, 2.55, 2.885, 3.40, 3.96, 4.00, 4.04, 4.07, 4.10, 4.52, 4.93, 5.07, 5.21), .14, sharp=True)
BRISTOL = cuts(bristol, (2.15, 2.42, 2.60, 2.72, 2.76, 2.88, 3.0, 3.42, 3.83, 4.05, 4.30), .12, sharp=True)
