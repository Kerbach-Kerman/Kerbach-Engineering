"""Junkers Ju 88 A: shape off the drawing, furniture and data. Loaded by big_shapes.py and big_cockpits.py; see toolkit/README.md, Medium and heavy cockpits."""
from big_shapes import *
from shapely.geometry import Point

# ---- Junkers Ju 88 A-4. A. Granger's 1:72 sheet (JU88-3.TIF, airwar.ru), 110.7 pixels a metre by its own scale bar, traced on the side view enlarged five times; height 0 = the drawn centre line. Sections A, B, C are drawn .035 lower than the side view and were raised by that.
# The glass nose is made of flat panes: x behind the tip is given at their corners as seen from ahead (side, up), and the body's first half metre runs out from the tip in rays instead of in slices.
L, RING = 3.22, .50
px = lambda X, Y: ((X-50)/553.5, (843-Y)/553.5)
HALF, TOP, BOT, NU, NL = (PchipInterpolator(*np.array(t).T) for t in (
    ((.5, .455), (.62, .487), (.8, .52), (1.02, .565), (1.4, .618), (1.83, .648), (2.4, .670), (2.98, .676), (L, .676)), ((.5, .655), (.62, .70), (.8, .746), (1.02, .765), (1.83, .85), (2.6, .895), (2.985, .90), (L, .855)),
    ((.5, -.41), (.56, -.43), (.8, -.475), (1.02, -.51), (1.12, -.525), (2.0, -.53), (L, -.535)), ((.5, 2.1), (1.02, 2.3), (1.83, 2.8), (2.6, 3.6), (2.985, 4), (L, 4)), ((.5, 3), (1.02, 2.7), (1.83, 2.9), (L, 3))))
def half(x, n=160):
    """Half section, belly to crown."""
    h, t, b, nu, nl = (float(f(x)) for f in (HALF, TOP, BOT, NU, NL)); a = np.linspace(0, math.pi/2, n)
    return np.array([(h*math.sin(q)**(2/nl), b*max(0, math.cos(q))**(2/nl)) for q in a]+[(h*max(0, math.cos(q))**(2/nu), t*math.sin(q)**(2/nu)) for q in a[1:]])
RIM = half(RING); ANG = np.arctan2(RIM[:, 0], -RIM[:, 1])
def rim(a, c, n=9):
    """Points of the ring between two angles (degrees from straight down)."""
    return [tuple(float(np.interp(math.radians(q), ANG, RIM[:, k])) for k in (0, 1))+(RING,) for q in np.linspace(a, c, n)]
ang = lambda k, v, up=None: math.degrees(np.interp(v, RIM[RIM[:, 1] >= 0][::-1][:, k] if up else RIM[RIM[:, 1] <= 0][:, k], ANG[RIM[:, 1] >= 0][::-1] if up else ANG[RIM[:, 1] <= 0]))
A0, A1, A2, Am = (0, 0, 0), (0, .33, .081), (0, .547, .28), (0, -.30, .226); B0, B1, B2, Bm = (.25, 0, .18), (.25, .33, .261), (.215, .553, .42), (.25, -.30, .415)
q33, q21, q15, q25 = math.degrees(np.interp(.33, RIM[RIM[:, 1] >= 0][:, 1], ANG[RIM[:, 1] >= 0])), ang(0, .215, True), math.degrees(np.interp(-.15, RIM[RIM[:, 1] <= 0][:, 1], ANG[RIM[:, 1] <= 0])), ang(0, .28)
CELLS = [[A0, A1, B1, B0], [A1, A2, B2, B1], [A2, (0, .655, RING), *rim(180, q21), B2], [B0, B1, *rim(q33, 90)], [B1, B2, *rim(q21, q33)], [Am, A0, B0, Bm], [Bm, B0, *rim(90, q15)], [Bm, *rim(q15, q25)], [(0, -.41, RING), Am, Bm, *rim(q25, 0)]]
POLY = [Polygon([p[:2] for p in c]).buffer(0) for c in CELLS]; FLAT = [LinearNDInterpolator([p[:2] for p in c], [p[2] for p in c]) for c in CELLS]; NEAR = [NearestNDInterpolator([p[:2] for p in c], [p[2] for p in c]) for c in CELLS]
def front(y, z):
    q = Point(y, z); i = min(range(len(POLY)), key=lambda k: POLY[k].distance(q)); x = float(FLAT[i](y, z)); return x if x == x else float(NEAR[i](y, z))
def ray(y, z): a = math.atan2(y, -z); r = [float(np.interp(a, ANG, RIM[:, k])) for k in (0, 1)]; return min(1, math.hypot(y, z)/math.hypot(*r)), a
def fine(P):
    """Points along a closed line, closer together near the tip, where a straight line bends most on the net."""
    o = []
    for a, c in zip(P, P[1:]):
        a, c, t = np.array(a), np.array(c), 0.; l = float(np.hypot(*(c-a)))
        while t < l-.004: q = a+(c-a)*t/max(l, 1e-9); o.append(tuple(q)); t += min(.07, max(.008, .45*float(np.hypot(*q))))
    return o
def outwards(p, c): p.N[(p.N*(p.P-np.array(c))).sum(2) < 0] *= -1; return p
def again(p): p.__init__(p.name, p.P, p.U, p.W, p.us, p.vs, p.windows, p.lines, p.crease, p.rivets); return p      # new normals after a net was bent

# the gondola under the right half: middle, half width, belly, all along x
GC = PchipInterpolator((.55, 1.1, 3.2), (.175, .23, .23)); GB = PchipInterpolator((.552, .575, .612, .976, 1.445, 1.825, 2.566, 2.98, 3.10, 3.15, 3.18), (-.445, -.53, -.585, -.916, -.98, -1.006, -.97, -.916, -.85, -.78, -.70))
GW = lambda x: .35*(math.sqrt(max(1e-4, 1-((1.22-x)/.668)**2)) if x < 1.22 else 1 if x < 2.62 else math.sqrt(max(1e-4, 1-((x-2.62)/.561)**2)))
SPOTS = [('front', .905, .855, (-1, 0), 0, .115), ('back', 2.835, 1.045, (.94, .34), 1), ('belly', 3.185, -.70, (1, 0), 0, .23)]

def shape():
    R, C = 241, 121; S = np.linspace(0, L, R); P = []; W = max(length(half(x)) for x in np.linspace(RING, L, 30)); r0 = even(RIM, C-1)
    for x in S: P.append([(front(*(q*x/RING)), *(q*x/RING)) for q in r0] if x < RING else [(x, *q) for q in even(half(x), C-1)])
    vr = np.linspace(0, W, C); ar = np.arctan2(r0[:, 0], -r0[:, 1])
    us = [0, .014, .032, .06, .10, .15, .21, .28, .36, .44, RING, .555, .66, .78, .90, 1.02, 1.22, 1.45, 1.7, 1.95, 2.2, 2.45, 2.7, 2.985, 3.1, L]; b = Patch('body', P, L, W, us, list(np.linspace(0, W, 21))); b.bare = RING
    # panes of the nose: every flat piece less half the width of its bars, as seen from ahead
    for g in POLY:
        g = g.intersection(box(-1, -1, 1, 1)); m = box(.013, -1, 1, 1).intersection(g.buffer(-.0135, join_style=2)); m = max(m.geoms, key=lambda k: k.area) if hasattr(m, 'geoms') else m
        if m.area < 1e-3: continue
        o = [];
        for y, z in fine(list(m.exterior.coords)): t, a = ray(y, z); o.append((min(t*RING, .474)/L, float(np.interp(a, ar, vr))/W))
        b.windows = [*b.windows, ('net', o, 0, 'glass')]
    skin = lambda x, y, z=None: tuple(float(q) for q in b.at(*(b.find('top', (x, y)) if z is None else b.find('side', (x, z)))))
    b.windows += [('side', (px(364, 846), px(553, 843), px(553, 970), px(364, 962)), .015, 'glass'), ('bottom', rect(.58, .95, .095, .305), .015, 'glass')]
    side = lambda n, *q: ('side', [px(*q[i:i+2]) for i in range(0, len(q), 2)], n)
    b.lines = [side(2, 352, 480, 352, 1080), side(2, 618, 610, 618, 1120), side(2, 1070, 615, 1072, 1130), side(1, 1465, 610, 1467, 1135), side(2, 1705, 620, 1705, 330), side(1, 352, 611, 618, 611), side(1, 620, 802, 1555, 797), side(1, 620, 968, 1467, 958), side(0, 1102, 800, 1102, 958), side(1, 1705, 622, 1832, 622),
        ('bottom', ((1.03, .25), (3.2, .25)), 1), ('top', ((3.0, .30), (3.2, .30)), 1)]
    b.rivets = [('side', (px(X, a), px(X, c))) for X, a, c in ((485, 630, 820), (770, 625, 1125), (920, 625, 1125), (1200, 625, 1130), (1335, 625, 1130), (1590, 625, 1130), (1770, 400, 1130))]+[('side', (px(360, Y), px(1800, Y))) for Y in (700, 890, 1050)]
    # canopy: skirt on the fuselage, posts, rail over the lower side windows, edges of the roof and its crown
    sill = lambda x: float(np.interp(x, (1.02, 2.98), (.437, .447))); foot = [skin(.80, 0), skin(.865, .25), skin(.95, .43), skin(1.02, 0, sill(1.02))]
    X = np.array((1.24, 1.834, 2.226, 2.602)); RY, RZ = PchipInterpolator((*X, 2.976), (.49, .53, .54, .545, .53)), PchipInterpolator((*X, 2.976), (.795, .80, .80, .80, .797)); EY, EZ, CZ = PchipInterpolator(X, (.26, .26, .26, .255)), PchipInterpolator(X, (1.01, 1.11, 1.113, 1.077)), PchipInterpolator(X, (1.10, 1.198, 1.192, 1.153))
    rail = lambda x: (x, float(RY(x)), float(RZ(x))); edge = lambda x: (x, float(EY(x)), float(EZ(x))); arch = lambda x: [edge(x), (x, .14, float(CZ(x)-.29*(CZ(x)-EZ(x)))), (x, 0, float(CZ(x)))]
    K = [(1.02, 1.24), *((x, x) for x in (1.46, 1.834, 2.226, 2.602, 2.976))]; low = []
    for a, c in K: p, q = np.array(skin(a, 0, sill(a))), np.array(rail(c)); low.append([tuple(p+(q-p)*k/4) for k in range(5)])
    zz = np.linspace(sill(2.976), .797, 5); low[-1] = [skin(2.976, 0, z) for z in zz]; corner_r = low[-1][-1]      # the rear post follows the fuselage's round shoulder
    side_ = [((672, 582), (772, 420), (853, 420), (853, 582)), *(((a, 420), (c, 420), (c, 580), (a, 580)) for a, c in ((880, 1046), (1088, 1268), (1296, 1476), (1504, 1682)))]
    sides = net('sides', low, 7, [0, .33, .67, 1], windows=[('side', [px(*p) for p in w], .02, 'glass') for w in side_])
    hr = [[rail(x), *arch(x)] for x in X]; w = np.mean([[length(q[:i+1]) for i in range(4)] for q in hr], axis=0); w = [float(v) for v in w/w[-1]]
    hood = net('hood', hr, 6, [0, w[1]/2, *w[1:]]); hx = hood.P[:, 0, 0]; at = lambda x: float(np.interp(x, hx, np.linspace(0, 1, len(hx)))); g = .020/hood.W
    cell = lambda a, c, v0, v1: ('net', ((at(a), v0), (at(a), v1), (at(c), v1), (at(c), v0)), .012, 'glass'); hood.windows = [cell(a, c, g, w[1]-g) for a, c in ((1.266, 1.80), (1.868, 2.205), (2.247, 2.580))]+[cell(a, c, w[1]+g, 1-.65*g) for a, c in ((1.266, 1.655), (1.695, 1.80), (1.868, 2.205), (2.247, 2.580))]
    a, c, t = edge(1.24), (1.062, .257, .925), rail(1.24); mid = lambda p, q, k=.5: tuple(np.array(p)*(1-k)+np.array(q)*k)
    screen = net('screen', [[foot[0], mid(foot[0], foot[1]), foot[1]], [(.965, 0, .962), (1.004, .13, .950), c], arch(1.24)[::-1]], 4, [0, .5, 1])
    k = [float(np.linalg.norm(np.diff(np.array([foot[0], (.965, 0, .962), arch(1.24)[-1]]), axis=0), axis=1)[0]), float(np.linalg.norm(np.array(foot[1])-c))]; k2 = [float(math.dist((.965, 0, .962), arch(1.24)[-1])), float(math.dist(c, a))]; m = sum(k)/(sum(k)+sum(k2))
    screen.windows = [('net', ((.115, .035), (.115, .93), (m-.03, .93), (m-.03, .035)), .012, 'glass'), ('net', ((m+.035, .035), (m+.035, .93), (.95, .93), (.95, .035)), .012, 'glass')]
    corner = net('corner', [[foot[1], mid(foot[1], c), c], [foot[2], mid(foot[2], mid(c, t, .52), .52), mid(c, t, .52)], [foot[3], mid(foot[3], t), t]], 4, 3, windows=[('net', ((.08, .24), (.08, .92), (.46, .92), (.46, .24)), .012, 'glass'), ('net', ((.54, .24), (.54, .92), (.90, .92), (.90, .40)), .012, 'glass')]); corner.short = .03
    brow = net('brow', [[c, mid(c, t, .5), t], [a, mid(a, t, .5), (t[0]+.002, t[1], t[2]+.002)]], 3, 4, windows=[('net', ((.17, .11), (.17, .66), (.88, .80), (.88, .08)), .008, 'glass')]); brow.short = .06
    e = float(TOP(2.985)); mix3 = lambda p, q: tuple((np.array(p)+q)/2); shoulder = lambda y: skin(2.982, y); back = [[hr[-1][0], mix3(*hr[-1][:2]), *hr[-1][1:]], [rail(2.73), mix3(rail(2.73), (2.75, .256, 1.017)), (2.75, .256, 1.017), (2.757, .14, 1.075), (2.762, 0, 1.098)], [rail(2.86), mix3(rail(2.86), (2.867, .257, .950)), (2.867, .257, .950), (2.872, .14, .995), (2.875, 0, 1.012)], [tuple(corner_r), shoulder(.45), skin(2.985, .258), skin(2.985, .14), skin(2.985, 0)]]
    wt = np.mean([[length(q[:i+1]) for i in range(5)] for q in back], axis=0); wt = [float(v) for v in wt/wt[-1]]; tail = net('tail', back, 5, [0, *wt[1:]])
    eye = [(2.80+.150*math.cos(q), .200*math.sin(q)) for q in np.linspace(0, math.pi, 17)]; tail.windows = [('top', eye, 0, 'glass'), ('net', ((.10, .06), (.10, wt[2]-.05), (.50, wt[2]-.05), (.84, .30), (.84, .10)), .012, 'glass')]
    line = [b.find('top', p[:2]) for p in even([foot[0][:2], foot[1][:2], foot[2][:2]], 10)]+[b.find('side', (x, sill(x))) for x in np.linspace(1.02, 2.964, 24)]+[b.find('side', (2.964, z)) for z in np.linspace(.48, .78, 8)]+[b.find('top', (2.970, y)) for y in (.52, .47, .42, .34, .25, .12)]
    line = [(u/L, v/W) for u, v in line]; b.windows.append(('net', [(line[0][0], 1.1), *line, (2.970/L, 1.1)], 0, 'opening'))
    stand(b, screen, 'top', True); stand(b, corner, 'top'); sides.P[:, 0, 2] = [sill(x) for x in sides.P[:, 0, 0]]; stand(b, sides, 'side'); [again(p) for p in (screen, corner, sides)]
    # gondola: one net from its right upper edge under the belly to the left one; it is no mirror image, so it only stands on the right
    def belt(x):
        c_, w_, z_ = float(GC(x)), GW(x), float(GB(x)); top = [skin_low(x, c_+w_), skin_low(x, c_-w_)]; h = min(.27, .8*(min(top)-z_)) if min(top) > z_ else .01; q = np.linspace(0, math.pi, 40); f = lambda v, n: math.copysign(abs(v)**(2/n), v)
        return even([(x, c_+w_, top[0]+.012), *((x, c_+w_*f(math.cos(i), 2.4), z_+h-h*abs(math.sin(i))**(2/2.4)) for i in q), (x, c_-w_, top[1]+.012)], 60)
    def skin_low(x, y): s = half(x); k = s[:, 1] <= 0; return float(np.interp(abs(y), s[k, 0], s[k, 1]))
    gx = [.5523, .565, .585, .62, .68, .76, .86, .976, 1.1, 1.22, 1.45, 1.7, 1.9, 2.1, 2.3, 2.5, 2.62, 2.75, 2.88, 2.98, 3.06, 3.12, 3.155, 3.172, 3.179]; rows = [belt(x) for x in gx]
    gon = outwards(net('gondola', rows, 6, 14, R=121, C=61), (1.9, .23, -.62)); gon.sides = (1,); ux = [q.mean() for q in gon.P[..., 0]]; gu = lambda x: float(np.interp(x, ux, np.linspace(0, 1, len(ux)))); gon.us = sorted(gu(x)*gon.U for x in gx if x not in (.565, .585, 3.172)); gon.us[0], gon.us[-1] = 0, gon.U
    def gv(x, z, m):
        r = belt(x); d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(r, axis=0), axis=1))]; d /= d[-1]; k = 30; return float(np.interp(-z, -r[:k, 2], d[:k])) if m > 0 else float(np.interp(-z, -r[:k:-1, 2], d[:k:-1]))
    panes = [((1.89, -.575), (2.15, -.575), (2.15, -.725), (1.89, -.725)), ((2.23, -.575), (2.585, -.575), (2.56, -.72), (2.23, -.72)), ((2.685, -.585), (2.79, -.585), (2.79, -.77), (2.66, -.77)), ((2.815, -.585), (2.915, -.585), (2.915, -.77), (2.815, -.77)), ((2.95, -.585), (3.09, -.585), (3.09, -.75), (2.95, -.77))]
    gon.windows = [('net', [(gu(x), gv(x, z, m)) for x, z in p], .012, 'glass') for p in panes for m in (1, -1)]
    gon.windows += [('net', [(gu(x), gv(x, z, -1)) for x, z in ((.92+.08*math.cos(q)+.025*math.sin(q), -.665-.075*math.sin(q)) for q in np.linspace(0, 2*math.pi, 15)[:-1])], 0, 'glass')]      # porthole on the left
    under = lambda x, y: (gu(x), (lambda r, d: float(np.interp(-y, -r[4:57, 1], d[4:57])))(belt(x), np.linspace(0, 1, 61)))
    oval = [(.78+.135*math.cos(q), .185+(.10-.030*math.cos(q+math.pi))*math.sin(q)) for q in np.linspace(0, 2*math.pi, 17)[:-1]]; gon.windows += [('net', [under(*p) for p in oval], 0, 'glass'), ('net', [under(*p) for p in rect(1.06, 1.40, .06, .32)], .02, 'glass')]
    ringed = lambda x, y=0: ('net', [(gu(x+y*k), k) for k in np.linspace(.02, .98, 13)], 2); gon.lines = [ringed(1.07), ringed(2.61)]; gon.rivets = [('net', [(gu(x), k) for k in np.linspace(.03, .97, 13)]) for x in (1.45, 1.80, 2.19)]
    # the window for the bomb aimer's view stands on the left only: a plate closes its mirror image on the right
    plate = outwards(net('plate', [[tuple(np.array(b.at(*b.find('bottom', (x, y))))+(0, .001, -.003)) for y in np.linspace(.080, .320, 6)] for x in np.linspace(.565, .965, 7)], 3, 2), (.8, .2, 0)); plate.sides = (1,); plate.bars = gon.bars = False; screen.steps, corner.steps, brow.steps, sides.steps, hood.steps, tail.steps = (4, 5), (5, 4), (3, 3), (3, 7), (5, 5), (5, 4)      # no bars inside along their edges, nobody sees them
    end = [tuple(q[1:]) for q in (b.at(L, v) for v in np.linspace(0, W, 97))]; return dict(L=L, body=b, patches=[screen, corner, brow, sides, hood, tail, gon, plate], sill=None, foot=foot, rear=[p for p in end if p[1] > .55], node=.17, dome=None, cut=.80, room=1035, spots=SPOTS)


def furnish(s):
    """Furniture; returns the seats: (name, eyes (x, side, up), looks aft?). As many as the real crew of this piece."""
    from big_cockpits import S, office, V
    b = s.off; fl = -.30; xp = 1.13; px_, py, pz = 1.66, -.27, .88; bx, by, bz = 1.74, .30, .74; gx, gy, gz = 2.33, -.24, .84; rx, ry, rz = 2.45, .29, .70; top = lambda t: (.50*t, .70-.215*max(0, t)**2.1)
    s.floor(.78, 3.19, fl, n=9); s.wall(.765, -.445, fl); s.coaming(xp, top)
    # the arched panel; the bomb aimer looks through under it into the glass nose
    up = [top(t) for t in np.linspace(-1, 1, 13)]; up = [(-abs(y) if t < 0 else y, z) for t, (y, z) in zip(np.linspace(-1, 1, 13), [top(abs(t)) for t in np.linspace(-1, 1, 13)])]
    dn = [(.50, .24), (.34, .24), (.26, .38), (.12, .47), (-.04, .47), (-.08, .24), (-.12, .14), (-.44, .14), (-.50, .24)]; b.sheet(S('crackle'), [(xp, *q) for q in up+dn], (1, 0, 0)); b.sheet(S('dark'), [(xp-.02, *q) for q in up+dn], (-1, 0, 0)); b.tube(S('steel'), [(xp-.01, *q) for q in dn], .010, 6)
    for n, y, z, r in (('clock', -.40, .50, .034), ('compass', -.31, .56, .044), ('turn', -.20, .60, .044), ('horizon', -.085, .605, .050), ('airspeed', -.40, .405, .046), ('altimeter', -.295, .45, .046), ('climb', -.19, .485, .044), ('fuel', -.41, .30, .038), ('oxygen', -.42, .215, .030), ('compass', .105, .60, .050), ('rpm', .205, .59, .040), ('rpm', .295, .555, .040), ('boost', .205, .50, .040), ('boost', .295, .465, .040), ('temp', .38, .505, .034), ('temp', .385, .42, .034), ('oilpress', .305, .38, .034), ('fuel', .43, .335, .032), ('fuel', .35, .30, .032)): s.dial(n, xp+.002, y, z, r)
    s.card('switches', xp+.004, -.015, .045, .52, .64)
    s.yoke(1.34, py, .30, fl, -.04)
    for y in (-.13, .13): b.block(S('steel'), 1.02, 1.05, py+y-.05, py+y+.05, fl+.10, fl+.26, lean=-.04); b.tube(S('steel'), [(1.03, py+y, fl), (1.03, py+y, fl+.12)], .012, 6)
    b.block(S('green'), 1.42, 2.02, py-.24, py+.24, fl, fl+.16); s.seat(px_, py, pz, 'green', w=.20, floor=fl+.16); s.seat(bx, by, bz, 'green', w=.19, high=.50, floor=fl)
    # left: throttles and trim; right: the bomb aimer's long console of switches
    w = s.fit(1.20, 1.80, .02, .20, -1); b.block(S('black'), 1.22, 1.80, -w, -w+.09, .02, .20); s.levers(1.34, -w+.045, .20, ('black', 'black'), .036, .13); s.levers(1.48, -w+.045, .20, ('red', 'red'), .036, .09); s.levers(1.60, -w+.045, .20, ('yellow', 'yellow'), .036, .08); b.tube(S('black'), [(1.71, -w+.045, .20), (1.71, -w+.045, .225)], .038, 12)
    w = s.fit(1.22, 2.05, .06, .30); b.block(S('crackle'), 1.22, 2.05, w-.09, w, .06, .30); [b.tube(S('steel'), [(1.30+.12*i, w-.105, .23), (1.30+.12*i, w-.088, .23)], .038, 12) for i in range(6)]; [b.tube(S(c), [(1.30+.12*i, w-.115, .13), (1.30+.12*i, w-.088, .13)], .018, 8) for i, c in enumerate(('red', 'black', 'yellow', 'black', 'green', 'red'))]
    # bomb sight on its foot in the nose, kneeling pad
    b.tube(S('steel'), [(.80, .13, fl), (.78, .13, -.06)], .030, 10); b.block(S('black'), .70, .86, .06, .20, -.08, .06); b.tube(S('black'), [(.80, .13, .06), (.86, .13, .17)], .032, 10); b.tube(S('brass'), [(.78, .20, 0), (.78, .235, 0)], .034, 10); b.block(S('leather'), .96, 1.36, .02, .34, fl, fl+.05)
    b.tube(S('steel'), [(.98, .28, .30), (1.12, .28, .30)], .010, 6); a = [2*math.pi*i/18 for i in range(18)]; b.tube(S('black'), [(1.0, .28+.075*math.cos(q), .30+.075*math.sin(q)) for q in a], .011, 6, loop=True)
    # back to back with them: the rear gunner on his box, the wireless operator on the folding seat
    b.block(S('steel'), 1.905, 1.92, py-.17, py+.17, .30, .88, lean=.02); b.block(S('leather'), 1.86, 1.89, py-.10, py+.10, .72, .90, lean=.02)
    b.block(S('green'), 2.05, 2.62, gy-.22, gy+.22, fl, fl+.13); s.seat(gx, gy, gz, 'green', True, w=.19, high=.48, floor=fl+.13); s.seat(rx, ry, rz, 'leather', True, w=.18, high=.34, floor=fl)
    # radio racks on the rear bulkhead, seen from their seats
    e = [(max(0, y-.008), z-.010) for y, z in ((tuple(s.body.at(L, v)[1:])) for v in np.linspace(s.body.W*.62, s.body.W, 30)) if z > .42]; s.wall(3.195, -.52, .42, False, top=e); [b.block(S('steel'), 2.99, 3.02, y-.015, y+.015, fl, .70) for y in (-.32, 0, .32)]
    for i in range(3):
        for j in range(3): y0, z0 = -.47+.32*i, -.02+.235*j; b.block(S('black' if (i+j) % 2 else 'crackle'), 2.93, 3.17, y0, y0+.29, z0, z0+.21 if j < 2 else z0+.17); [b.tube(S(c), [(2.931, y0+dy, z0+dz), (2.912, y0+dy, z0+dz)], r, 10) for dy, dz, r, c in ((.08, .13, .045, 'steel'), (.20, .14, .028, 'brass'), (.20, .06, .022, 'red' if j else 'yellow'), (.09, .045, .020, 'steel'))]
    w = s.fit(2.1, 2.7, fl, .1); [b.tube(S('yellow'), [(2.14+.15*i, w-.075, -.24), (2.14+.15*i, w-.075, .20)], .055, 10) for i in range(4)]
    w = s.fit(2.2, 2.8, .10, .34, -1); [b.tube(S('black'), [(2.28+.15*i, -w+.02, .24), (2.28+.15*i, -w+.09, .24)], .066, 12) for i in range(4)]      # spare drums
    # the gondola: mattress of the lower gunner and the hatch in its floor
    b.block(S('leather'), 1.75, 2.60, .06, .40, -.90, -.83); b.block(S('wood'), 1.75, 2.60, .06, .40, -.92, -.90); b.block(S('green'), 1.50, 1.72, .08, .38, -.90, -.70)
    return [('Pilot', (px_, py, pz), False), ('Bombardier', (bx, by, bz), False), ('RearGunner', (gx, gy, gz), True), ('RadioOperator', (rx, ry, rz), True)]


def outside(s, P):
    """What stands on the outside besides the skin and frames; P(name) is a plain material of the cockpit's own picture."""
    q = {p.name: p for p in s.q['patches']}; f = s.fr; f.tube(P('plain'), [(1.735, 0, 1.17), (1.735, 0, 1.24)], .030, 8); f.tube(P('metal'), [(1.735, 0, 1.23), (1.725, 0, 2.18)], .015, 7)      # aerial mast
    def mount(p, u, v, r, m=1):                         # closed ball mount: a collar round a plug, where a gun's attach point is
        c, n = np.array(p.at(u, v)), p.normal(u, v); c, n = c*(1, m, 1), n*(1, m, 1); f.tube(P('plain'), [tuple(c-n*.02), tuple(c+n*.016)], r, 20); f.tube(P('dark'), [tuple(c+n*.012), tuple(c+n*.028)], r*.62, 16); f.tube(P('dark'), [tuple(c-n*.026), tuple(c-n*.015)], r*1.04, 16); return c+n*.03
    p = q['screen']; mount(p, *p.find('top', (.905, .115)), .062)
    p = q['tail']; mount(p, *p.find('top', (2.835, 0)), .070); ring = [(2.80+.158*math.cos(a), .208*math.sin(a)) for a in np.linspace(0, math.pi, 21)]; o = [tuple(np.array(p.at(*p.find('top', c)))+p.normal(*p.find('top', c))*.004) for c in ring]; f.tube(P('plain'), o+[(x, -y, z) for x, y, z in o[-2:0:-1]], .015, 8, True)      # the turning ring of the rear gun
    f.tube(P('plain'), [(.550, .175, -.430), (.575, .175, -.440)], .016, 10)      # shuts the gondola's front tip
    f.tube(P('plain'), [(3.150, .23, -.70), (3.178, .23, -.70)], .070, 18); f.tube(P('dark'), [(3.17, .23, -.70), (3.185, .23, -.70)], .042, 14)

# what the .cfg needs; weight and cost are estimates. hatch = (x, up) of the way in on the left, lamps = (x, side, up, reach), wall = color of the lining
CREW = dict(title='Junkers Ju 88 A Cockpit', kg=820, cost=640, entry=4300, size='size2', hatch=(2.05, .20), lamps=((1.55, 0, 1.0, 1.5), (2.5, 0, .95, 1.5), (.75, 0, .35, 1.1)),
  tags='ju-88 ju88 junkers jumo 211 medium bomber german luftwaffe schnellbomber dive bomber glass nose cockpit canopy gondola pilot command',
  text="The crowded nose of the Ju 88 A, from the beetle's eye of flat panes at its tip to the bulkhead behind the radio racks. The whole crew sits together: the pilot on the left, the bomb aimer lower on his right, and back to back with them the rear gunner and the radio operator. The gondola with its lower gunner's couch hangs under the right half of the belly, as on the real one. All guns are left off; the closed mounts in the windscreen, the rear of the canopy and the gondola are attach points. The rear end is the real fuselage.", crew='Room for four kerbals: pilot, bomb aimer, rear gunner and radio operator.', wall=(96, 104, 100))
