"""Heinkel He 111 H: shape off the drawing, furniture and data. Loaded by big_shapes.py and big_cockpits.py; see toolkit/README.md, Medium and heavy cockpits."""
from big_shapes import *
from shapely.geometry import LineString, Point
from shapely.ops import unary_union

# ---- Heinkel He 111 H-2. Modelist-Konstruktor's sheets (He111-1.gif, He111-2.gif, airwar.ru) in 1:72, 82.5 pixels a metre by their own scale bar; height 0 = the widest line of the sections E and Zh, x 0 = tip of the glass ball.
# The nose is lopsided: the ball sits C(x) to the right of the middle and the panes differ from side to side, so there are two bodies: 'body' makes the right half and 'port' the left. Both split on the nose's own middle line, so side values near it are above 0 on the right and below 0 on the left.
L, RING, R0, ZC, LEAN = 2.88, .456, .467, -.111, .153     # end = the bulkhead behind the seats; the ring between ball and fuselage, its radius, its height, how much it leans
C = PchipInterpolator((0, .38, .47, .75, 1.09, 1.62, 1.76, L), (.138, .138, .127, .10, .04, .015, 0, 0)); H = PchipInterpolator((RING, .75, 1.09, 1.62, 1.73, 2.3, L), (R0, .595, .695, .78, .805, .845, .86))
CROWN = PchipInterpolator((.378, .436, .509, .582, .655, .727, .80, .945, 1.091, 1.236, 1.382, 1.527, 1.745, 2.1, 2.5, L), (.356, .40, .448, .497, .545, .582, .63, .691, .752, .80, .848, .873, .921, .975, 1.01, 1.03))
BELLY = PchipInterpolator((.52, .655, .727, .80, 1.03, 1.32, 1.53, 1.745, 2.27, L), (-.578, -.642, -.679, -.715, -.804, -.895, -.96, -1.018, -1.087, -1.131))
ZW = PchipInterpolator((RING, 1.1, 1.73, L), (ZC, -.04, 0, 0)); NT, NB = (PchipInterpolator((RING, 1.73, L), n) for n in ((2, 2.6, 2.4), (2, 2.5, 2.5))); W_ = PchipInterpolator((RING, .8, 1.1, L), (1, .4, 0, 0)); T = np.linspace(0, math.pi/2, 160)
def row(s, m, n=97):
    """Half section number s, belly to crown, on the right (m = 1) or the left; rows lean like the ring and stand upright from 1.1 m on."""
    if s <= RING: h = R0*math.sqrt(max(1e-10, 1-(1-s/RING)**2)); w, zw, top, bot, a, b = s/RING, ZC, ZC+h, ZC-h, 2, 2
    else:
        h, w, zw, a, b = (float(f(s)) for f in (H, W_, ZW, NT, NB)); top, bot = .5, -.8
        for _ in range(30): top, bot = float(CROWN(s-LEAN*w*(top-ZC))), float(BELLY(s-LEAN*w*(bot-ZC)))
    y = np.r_[h*np.sin(T)**(2/b), h*np.cos(T[1:])**(2/a)]; z = np.r_[zw-(zw-bot)*np.cos(T)**(2/b), zw+(top-zw)*np.sin(T[1:])**(2/a)]; y[-1] = 0; p = even(np.stack([y, z], 1), n-1); c = float(C(s))
    return [(s-LEAN*w*(q[1]-ZC), q[0]+m*c, q[1]) for q in p], length(p)

def shape():
    S = np.linspace(0, L, 241); us = [0, .012, .03, .06, .10, .15, .21, .28, .36, .42, RING, .56, .70, .85, 1.0, 1.15, 1.3, 1.45, 1.6, 1.73, 1.9, 2.1, 2.35, 2.6, 2.76, L]; G = [row(s, 1)[1] for s in S]; W = max(G); half = {}
    for m, name in ((1, 'body'), (-1, 'port')): half[m] = Patch(name, [row(s, m)[0] for s in S], L, W, us, list(np.linspace(0, W, 25))); half[m].sides = (m,)
    b, o = half[1], half[-1]; edge = lambda s: (s/L, 1-.017/float(np.interp(s, S, G)))                # the bar along the crown, on the nose's middle line
    # the ball: ribs drawn as seen from ahead, measured from its middle; the bare spot below it is where the gun was
    line = lambda *p: LineString([(y/577, z/577) for y, z in p]).buffer(.013, cap_style=2); ribs = unary_union([line((10, -86), (37, -78), (97, -8), (142, 82), (174, 186), (195, 212)), line((10, -95), (30, -112), (157, -183), (225, -221)), Point(0, -.155).buffer(.058)]); disc = Polygon([(0, -R0), *((R0*math.cos(a), R0*math.sin(a)) for a in np.linspace(-math.pi/2, math.pi/2, 80)), (0, R0)])
    def ball(g):
        P = list(g.exterior.segmentize(.03).coords)[:-1]; o_ = []; low = g.centroid.y < 0; k = max(range(len(P)), key=lambda i: P[i][1]); P = P[k:]+P[:k]      # the pane that holds the tip goes round it: from the belly line to the crown line at x 0
        for i, (y, z) in enumerate(P):
            r = min(R0, math.hypot(y, z)); u = RING*(1-math.sqrt(max(0, 1-(r/R0)**2))); o_.append((u/L, .5+math.atan2(z, max(y, 0))/math.pi)); q = P[(i+1) % len(P)]
            if y < 1e-6 and q[0] < 1e-6 and z*q[1] < 0: o_ += [(0, float(z > 0)), (0, float(q[1] > 0))]
        o_ = Polygon(o_).buffer(0).intersection(box(0, 0, .427/L, 1)); return [p for p in (o_.geoms if hasattr(o_, 'geoms') else [o_]) if p.area > 1e-3]
    tip = [('net', list(q.exterior.coords)[:-1], 0, 'glass') for g in disc.difference(ribs).geoms if g.area > .01 for q in ball(g)]
    def pane(m, kx, ky, zy, sy, r=.012):                 # panes as read off the enlarged drawing: x = kx(X), height or side = (zy-Y)*sy
        return lambda view, *p, r=r: (view, [(kx(X), (zy-Y)*sy) for X, Y in p], r, 'glass')
    A = pane(1, lambda X: (1512-X)/495, 0, 612, 1/495); B = pane(1, lambda X: (X-110)/495, 0, 453, -1/495); D = pane(-1, lambda X: (X-248)/412.5, 0, 395, 1/412.5); E = pane(-1, lambda X: (X-50)/495, 0, 613, 1/495); F = pane(-1, lambda X: (X-110)/495, 0, 453, 1/495)
    def front(n, stringer): return ('net', [(lambda c: (c[0]/L, c[1]/W))(n.find('side', p)) for p in even(stringer, 6)]+[edge(s) for s in np.linspace(1.055, .487, 7)], .012, 'glass')       # the two big panes ahead of the pilots
    b.windows = [*tip, front(b, ((.436, .331), (.735, .455), (1.055, .572))), A('side', (990, 352), (1295, 475), (1287, 520), (990, 502)), A('side', (990, 530), (1280, 545), (1260, 690), (990, 722)), A('side', (965, 352), (965, 498), (683, 490), (683, 275)), A('side', (965, 530), (965, 728), (795, 745), (795, 518)), A('side', (765, 532), (765, 712), (688, 712), (688, 535)),
        A('side', (632, 197), (632, 275), (365, 250), (365, 165), r=.025), A('side', (632, 300), (632, 462), (370, 432), (370, 270), r=.025), A('side', (315, 160), (315, 240), (125, 220), (125, 145), r=.025), A('side', (315, 265), (315, 428), (125, 408), (125, 245), r=.025),
        *(('top', rect(*q), .012, 'glass') for q in ((1.50, 1.69, .06, .50), (1.83, 2.39, .165, .28), (2.47, 2.80, .165, .28))), B('bottom', (460, 605), (560, 600), (645, 650), (645, 735), (460, 735)), B('bottom', (680, 660), (835, 540), (835, 730), (680, 730))]
    o.windows = [*tip, front(o, ((.425, .25), (.735, .388), (1.055, .490))), D('side', (430, 318), (685, 208), (685, 395), (448, 398)), D('side', (460, 412), (543, 412), (543, 546), (475, 512)), D('side', (555, 415), (688, 415), (688, 600), (555, 560)), D('side', (705, 410), (900, 410), (900, 645), (705, 610)), D('side', (703, 200), (955, 135), (955, 292), (703, 305)), D('side', (703, 322), (955, 312), (955, 390), (703, 395)),
        E('side', (930, 315), (1080, 300), (1080, 470), (930, 485)), E('side', (1102, 300), (1320, 272), (1320, 450), (1102, 465)), E('side', (1368, 265), (1445, 260), (1445, 430), (1368, 437), r=.025),
        F('bottom', (398, 304), (472, 272), (472, 348), (402, 372)), F('bottom', (492, 250), (645, 205), (645, 305), (492, 348)), F('bottom', (667, 195), (898, 140), (898, 255), (667, 300)), F('bottom', (408, 392), (470, 370), (470, 440), (408, 440)), F('bottom', (490, 362), (645, 322), (645, 435), (490, 437)), F('bottom', (665, 318), (895, 275), (895, 360), (880, 385), (815, 390), (775, 430), (665, 435)),
        ('top', ((1.55, .04), (1.69, .04), (1.69, .48), (1.66, .52), (1.55, .50)), 0, 'glass'), ('top', rect(1.90, 2.62, .055, .625), 0, 'opening')]
    hoops = [('side', ((1.73, -1.0), (1.73, .905)), 2), ('side', ((2.835, -1.10), (2.835, 1.0)), 2)]
    b.lines = hoops+[('side', ((1.73, -.20), (2.36, -.20)), 0), ('side', ((1.05, -.70), (1.73, -.794), (2.2, -.844), (L, -.86)), 1), ('side', ((2.36, -.20), (L, -.13)), 0)]
    o.lines = hoops+[('side', ((1.73, -.19), (L, -.17)), 0), ('side', ((1.73, -.75), (2.2, -.84), (L, -.86)), 1), ('side', ((1.615, -.90), (1.615, -.03)), 1)]
    ups = [('side', ((x, a), (x, c))) for x, a, c in ((2.38, -1.05, .27), (2.60, -1.05, .30))]; rows = [('side', ((1.76, z), (2.81, z))) for z in (.13, -.036, -.38, -.55)]
    b.rivets = ups+rows+[('side', ((x, a), (x, c))) for x, a, c in ((1.525, -.92, -.30), (1.09, -.60, -.28))]+[('side', ((.58, -.27), (1.70, -.38))), ('side', ((.60, -.38), (1.70, -.55))), ('top', ((1.09, .06), (1.46, .06))), ('top', ((1.09, .52), (1.46, .57)))]
    o.rivets = ups+rows+[('side', ((1.675, -.95), (1.675, -.05))), ('top', ((1.09, .06), (1.5, .06)))]
    # the pilot's sliding hatch, a raised panel on the left half of the roof; he puts his head out of it to land
    skin = lambda x, y, up=0: tuple(np.array(o.at(*o.find('top', (x, y))))+np.array((0, 0, up))); hy = ((.672, 0), (.662, .7), (.640, 1), (.48, 1), (.30, 1), (.14, 1), (.045, 1), (.025, .7), (.015, 0))
    hatch = net('hatch', [[skin(x, y, .055*k*g) for y, g in hy] for x, k in ((1.806, 0), (1.835, .45), (1.93, 1), (2.15, 1), (2.4, 1), (2.6, 1), (2.795, 1), (2.824, 0))], 9, 10, windows=[('top', ((1.94, .09), (2.57, .09), (2.57, .596), (1.94, .596)), .03, 'glass')]); hatch.sides = (-1,)
    crown = lambda x: float(CROWN(x)); return dict(L=L, body=b, port=o, patches=[hatch], sill=None, foot=[(1.70, 0, 1.2), (1.75, .1, 1.2)], top=None, rear=[(.02, crown(L)), (0, crown(L))], node=0., dome=None, spots=[('nose', -.008, -.275, (-1, 0), 0, .138)])


def furnish(s):
    """Furniture; returns the seats: (name, eyes (x, side, up), looks aft?). As many as the real crew of this piece."""
    from big_cockpits import S, office, V
    b = s.off; fl = -.73; py, oy, ez = -.37, .34, .52; px, ox = 2.45, 2.55
    s.floor(1.62, 2.865, fl, n=5); s.wall(1.61, -.97, fl)
    s.seat(px, py, ez, 'green', w=.19, floor=fl); b.block(S('steel'), 2.62, 2.635, py-.13, py+.13, .30, .50); b.block(S('leather'), 2.595, 2.62, py-.11, py+.11, .32, .47); s.seat(ox, oy, ez, 'green', w=.18, high=.42, floor=fl)
    # the instruments hang from the roof ahead of the seats, the pilot's own small panel stands on an arm below them
    xp = 1.46; roof = lambda y: next((float(p[2]) for p in ((s.body if y > 0 else s.port).at(xp, v*s.body.W) for v in np.linspace(1, 0, 90)) if p[1] >= abs(y)), .5)-.045-.05*abs(y); Y = [-.56, -.45, -.3, -.15, 0, .15, .3, .45, .56]; p = [(y, roof(y)) for y in Y]+[(.56, .60), (.30, .60), (.24, .535), (-.50, .50), (-.56, .53)]
    b.sheet(S('crackle'), [(xp, y, z) for y, z in p], (1, 0, 0)); b.sheet(S('dark'), [(xp-.02, y, z) for y, z in p], (-1, 0, 0)); b.tube(S('steel'), [(xp-.01, y, z) for y, z in p[9:]], .010, 6)
    for n, y, z, r in (('compass', -.47, .57, .036), ('clock', -.38, .60, .036), ('airspeed', -.28, .59, .045), ('altimeter', -.18, .59, .045), ('climb', -.28, .69, .045), ('horizon', -.17, .70, .052), ('turn', -.06, .59, .042), ('rpm', .05, .72, .042), ('rpm', .14, .72, .042), ('boost', .05, .63, .042), ('boost', .14, .63, .042), ('fuel', .23, .70, .034), ('fuel', .31, .69, .034), ('temp', .23, .625, .032), ('temp', .31, .635, .032), ('oilpress', .39, .65, .030), ('oilpress', .46, .635, .028)): s.dial(n, xp+.002, y, z, r)
    s.card('switches', xp+.004, -.09, .0, .67, .76)
    b.block(S('black'), 1.43, 1.46, py-.18, py+.18, -.06, .27); b.tube(S('steel'), [(1.445, py, -.06), (1.50, py, -.45), (1.63, py, fl)], .022, 8)
    for n, y, z, r in (('horizon', -.075, .19, .055), ('airspeed', .06, .205, .042), ('altimeter', .06, .105, .042), ('turn', -.075, .075, .045), ('compass', .0, -.005, .036), ('climb', .135, .155, .032)): s.dial(n, 1.462, py+y, z, r)
    s.yoke(1.86, py, .08, fl, .14)
    for y in (-.15, .15): b.block(S('steel'), 1.38, 1.41, py+y-.055, py+y+.055, -.42, -.26, lean=-.05); b.tube(S('steel'), [(1.41, py+y, -.34), (1.63, py+y, -.60)], .014, 6)
    # throttle box on the left wall
    w = s.fit(1.74, 2.30, -.14, .06, -1); b.block(S('black'), 1.74, 2.30, -w, -w+.12, -.14, .06); s.levers(1.86, -w+.06, .06, ('black', 'black'), .040, .15); s.levers(2.02, -w+.06, .06, ('red', 'red'), .040, .10); s.levers(2.16, -w+.06, .06, ('yellow', 'green'), .040, .08); b.tube(S('black'), [(2.255, -w+.06, .06), (2.255, -w+.06, .085)], .04, 12)
    w = s.fit(1.80, 2.36, -.16, .10); b.block(S('crackle'), 1.80, 2.36, w-.09, w, -.16, .10); [s.off.tube(S(c), [(x, w-.115, .02), (x, w-.09, .02)], .020, 8) for x, c in ((1.88, 'red'), (1.98, 'black'), (2.08, 'black'), (2.18, 'green'), (2.28, 'red'))]
    # the observer's couch into the nose, his bomb sight and switches
    y1 = lambda x: min(.56, s.wide(x, -.47)-.02); X = (.92, 1.2, 1.5, 1.8, 2.16)
    for a, c in zip(X, X[1:]):
        for z, m, e in ((-.43, 'leather', 1), (-.50, 'wood', -1)): b.sheet(S(m), [(a, .04, z), (c, .04, z), (c, y1(c), z), (a, y1(a), z)], (0, 0, e))
        for f, o in ((lambda x: .04, -1), (y1, 1)): b.sheet(S('wood'), [(a, f(a), -.50), (c, f(c), -.50), (c, f(c), -.43), (a, f(a), -.43)], (0, o, 0))
    for x, e in ((.92, -1), (2.16, 1)): b.sheet(S('wood'), [(x, .04, -.50), (x, y1(x), -.50), (x, y1(x), -.43), (x, .04, -.43)], (e, 0, 0))
    b.block(S('leather'), .93, 1.04, .10, .42, -.43, -.36)
    for x in (1.15, 2.05): b.tube(S('steel'), [(x, .10, -.50), (x, .10, fl if x > 1.62 else -.80)], .015, 6)
    b.tube(S('black'), [(.86, .145, -.70), (.86, .145, -.30)], .055, 12); b.block(S('black'), .79, .93, .075, .215, -.34, -.18); b.tube(S('black'), [(.90, .145, -.19), (.95, .145, -.09)], .030, 10); b.tube(S('brass'), [(.86, .215, -.26), (.86, .245, -.26)], .035, 10)
    w = s.fit(1.10, 1.46, -.40, -.27); b.block(S('crackle'), 1.10, 1.46, w-.07, w, -.40, -.27); s.levers(1.2, w-.035, -.27, ('red', 'black'), .03, .07)
    # rear bulkhead with the way to the bomb bay between the seats
    e = [(y, z-.012) for y, z in s.outline(L-.006)[::-1] if z > .30][::-1]; e = [(max(0, y-.022), z-.012) for y, z in e]; s.wall(L-.006, -1.10, .28, False, top=e); b.block(S('green'), L-.036, L-.010, -.13, .27, fl+.02, .70, skip='k'); b.block(S('dark'), L-.041, L-.035, -.09, .23, fl+.07, .65, skip='k'); b.tube(S('steel'), [(L-.05, .19, .05), (L-.05, .19, .20)], .010, 6)
    b.tube(S('yellow'), [(2.78, .66, fl), (2.78, .66, -.30)], .06, 10); b.block(S('black'), 2.66, 2.85, -.74, -.60, .02, .24)
    return [('Pilot', (px, py, ez), False), ('Observer', (ox, oy, ez), False)]


def outside(s, P):
    """What stands on the outside besides the skin and frames; P(name) is a plain material of the cockpit's own picture."""
    b, o = s.body, s.port; at = lambda x, v, m: (lambda p: (p[0], m*p[1], p[2]))((lambda k: k.at(x, v*k.W)+k.normal(x, v*k.W)*.005)(b if m > 0 else o))
    ring = [at(RING, v, 1) for v in np.linspace(0, 1, 25)]+[at(RING, v, -1) for v in np.linspace(1, 0, 25)[1:-1]]; s.fr.tube(P('plain'), ring, .012, 8, True)
    c = float(C(0)); s.fr.tube(P('plain'), [(.05, c, -.262), (.004, c, -.274)], .055, 16); s.fr.tube(P('dark'), [(.02, c, -.270), (-.008, c, -.275)], .030, 12)      # the closed mount of the nose gun, where the attach point is
    for y in (-.03, -.655): z = float(o.at(*o.find('top', (2.8, abs(y))))[2]); s.fr.tube(P('dark'), [(x, y, float(o.at(*o.find('top', (x, abs(y))))[2])+.008) for x in (2.74, L-.004)], .010, 6)      # rails of the hatch
    # housing of the bomb sight below the nose, right of the middle
    n = 28; A = [2*math.pi*i/n for i in range(n)]; y0 = .145
    def level(z, k, dx=0):
        q = []
        for a in A: r = math.cos(a); x = 1.07+dx+k*.235*r; y = y0+k*.11*math.sin(a)*(1-.28*r); m = 1 if y >= 0 else -1; q.append((x, y, z if z is not None else float((b if m > 0 else o).at(*(b if m > 0 else o).find('bottom', (x, abs(y))))[2])+.012))
        return q
    R = [level(None, 1), level(-.95, 1), level(-1.01, .96, .006), level(-1.045, .86, .02), level(-1.056, .66, .035)]
    for u, w in zip(R, R[1:]):
        for i in range(n):
            j = (i+1) % n; f = [u[i], u[j], w[j], w[i]]; m = np.mean(f, axis=0); s.fr.face([s.fr.at(*p) for p in f], [P('plain')(*z) for z in ((.1, .1), (.9, .1), (.9, .9), (.1, .9))], s.fr.at(m[0], m[1], m[2])-s.fr.at(1.07, y0, m[2]+(.0 if w is not R[-1] else .3)))
    s.fr.sheet(P('plain'), R[-1], (0, 0, -1))

# what the .cfg needs; weight and cost are estimates. hatch = (x, up) of the way in on the left, lamps = (x, side, up, reach), wall = color of the lining
CREW = dict(title='Heinkel He 111 H Cockpit', kg=700, cost=600, entry=4000, size='size2', hatch=(2.30, .55), lamps=((2.35, 0, .85, 1.7), (.95, .15, .25, 1.5)),
  tags='he-111 he111 heinkel junkers jumo 211 medium bomber german luftwaffe spade glass nose cockpit canopy pilot command',
  text="The all-glass nose of the He 111 H, from the ball at its tip to the bulkhead behind the seats. It is lopsided on purpose: the ball sits to the right of the middle, so that the pilot on the left sees past it. His instruments hang from the roof under the sliding hatch. The observer beside him crawls forward on his couch to aim the bombs. The nose gun is left off; its mount is an attach point. The rear end is the real fuselage.", crew='Room for two kerbals: pilot and observer.', wall=(104, 110, 104))
