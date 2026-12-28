"""Martin B-26B Marauder: shape off the drawing, furniture and data. Loaded by big_shapes.py and big_cockpits.py; see toolkit/README.md, Medium and heavy cockpits."""
from big_shapes import *

# ---- Martin B-26B (long wing, B-10 and B-20). Three sheets with sections, side views 268.5 and top and front views 272 points a metre by their own scale bars; reference line = the middle of the round nose. Built without nose guns and the gun packs on the cheeks
UP = .575                                               # height of the sill, a straight seam from the nose to the wing
def shape():
    L = 3.91; X = (0, .02, .05, .10, .15, .2, .3, .4, .5, .6, .7, .9, 1.0, 1.2, 1.4, 1.7, 2.0, 2.1, 2.4, 2.8, 3.3, L); T = {}
    T['top'], T['bot'], T['half'] = tab(X, (0, .072, .118, .178, .225, .271, .345, .406, .455, .498, .536, .605, .631, .675, .705, .738, .758, .768, .83, .90, .945, .995), (0, -.072, -.118, -.175, -.222, -.265, -.335, -.390, -.440, -.491, -.535, -.608, -.633, -.681, -.718, -.767, -.805, -.817, -.848, -.882, -.918, -.944), (0, .072, .118, .172, .218, .255, .325, .388, .443, .492, .537, .613, .645, .702, .752, .818, .873, .888, .924, .955, .988, 1.02))
    T['wide'] = ((0, 0), (L, 0)); T['cs'] = [(x, .45*h) for x, h in T['half']]; T['cu'] = [(x, .893*z) for x, z in T['bot']]; T['flat'] = ((0, 0), (L, 0)); T['n'] = ((0, 2), (.9, 2), (1.7, 2.15), (2.4, 2.06), (L, 2)); T['crease'] = 0
    glass = .838; b = body(T, L, [0, .0204, .040, .065, .10, .15, .21, .29, .39, .50, .61, .72, glass, .905, 1.05, 1.25, 1.50, 1.77, 2.0, 2.2, 2.4, 2.6, 2.765, 3.0, 3.25, 3.5, 3.7, L], 5, 19)
    # the tip's five panes: ribs level on both sides and slanting up; each runs along a line of the net and keeps its width in metres
    xs = (.045, .07, .11, .17, .25, .36, .5, .67, glass); f = PchipInterpolator(*np.array(T['half']).T); lev, up = b.find('side', (.6, 0))[1], b.find('side', (.6, .345))[1]
    girth = lambda x: length([b.at(x, v) for v in np.linspace(0, b.W, 30)])/b.W; rib = lambda v, e: [(x/L, (v+e*min(.017, .16*f(x))/girth(x))/b.W) for x in xs]; edge = lambda v: [(x/L, v) for x in xs]
    panes = [('net', a+c[::-1], 0, 'glass') for a, c in ((edge(-.1), rib(lev, -1)), (rib(lev, 1), rib(up, -1)), (rib(up, 1), edge(1.1)))]
    skin = lambda x, y: tuple(float(q) for q in b.at(*b.find('top', (x, y)))); sl = lambda x, z=UP: tuple(float(q) for q in b.at(*b.find('side', (x, z))))
    foot = [skin(*p) for p in even([(2.155, 0), (2.185, .20), (2.24, .35), (2.32, .50)], 8)]; bow = [(2.385, .625), (2.50, .668)]; A0 = sl(2.67)
    sill = [p[:2] for p in foot]+bow+[sl(x)[:2] for x in np.linspace(2.67, L-.002, 14)]
    op = [b.find('top', p) for p in sill]; op = [(u/b.U, v/b.W) for u, v in op]; b.windows = [*panes, ('net', [(op[0][0], 1.1), *op, (1.05, op[-1][1]), (1.05, 1.1)], 0, 'opening')]      # past the crown: a strip of skin stayed there
    seam = [(.905, .485), (1.4, .54), (1.77, .56), (2.42, UP)]; ring = [(2.50+.075*math.cos(t), .395+.075*math.sin(t)) for t in np.linspace(0, 2*math.pi, 17)]
    b.lines = [('side', ((x, a), (x, c)), 2) for x, a, c in ((.905, -.60, .60), (1.77, -.70, .70), (2.765, -.79, .55))]+[('side', curve([v for p in seam for v in p]), 1), ('side', curve((.905, -.435, 1.4, -.515, 1.77, -.572)), 1),
               ('side', curve((1.78, -.705, 2.62, -.787, 3.4, -.845, L, -.858)), 1), ('side', ((1.77, -.76), (1.77, -.70)), 0), ('side', ((2.62, -.86), (2.62, -.79)), 0), ('side', ((3.38, -.915), (3.38, -.85)), 0), ('top', ((.905, 0), (.905, .34)), 2), ('top', ((1.77, 0), (1.77, .34)), 2), ('bottom', ((1.77, .004), (L, .004)), 0), ('side', ring, 0)]
    b.rivets = [('side', ((x, a), (x, c))) for x, a, c in ((1.19, -.66, .66), (1.48, -.72, .70), (2.02, -.72, .74), (2.27, -.74, .56), (2.52, -.77, .30), (3.02, -.80, .55), (3.28, -.82, .55), (3.54, -.84, .55), (3.86, -.85, .55))]+[('side', ((.93, 0), (L, 0)))]
    # canopy: two big panes, a corner pane on each side, side windows and glazed hatches; the hump runs on behind it to the wing
    P1, A1 = (2.82, .42, 1.043), (2.93, .585, 1.020); head = [(2.71, 0, 1.055), (2.74, .20, 1.053), P1]; mid = lambda p, q, t=.5: tuple(p[i]+(q[i]-p[i])*t for i in range(3))
    screen = net('screen', [foot, even(head, 8)], 5, 8, windows=[('net', ((.10, .045), (.10, .93), (.92, .915), (.92, .045)), .02, 'glass')])
    M0, M1 = skin(*bow[0]), (2.875, .515, 1.033); M = [M0, tuple(np.add(mid(M0, M1), (-.01, .012, 0))), M1]; K = [mid(M0, A0, .8), mid(mid(M0, M1), mid(A0, A1), .8), (2.919, .571, 1.031)]; corner = net('corner', [[foot[-1], mid(foot[-1], P1), P1], M, K, [A0, mid(A0, A1), A1]], 5, 5, windows=[('net', ((.10, .11), (.14, .91), (.88, .91), (.90, .10), (.5, .10)), .02, 'glass')])
    H = lambda x: [sl(x), (x, y0(x), z0(x))]; y0 = lambda x: float(np.interp(x, (2.93, 3.43, L), (.585, .610, .635))); z0 = lambda x: float(np.interp(x, (2.93, 3.43, L), (1.020, 1.035, 1.040)))
    side = net('sides', [[A0, A1], H(3.19), H(3.43), H(3.67), H(L)], 8, 4, windows=[('side', ((2.725, .610), (2.915, .985), (3.165, .990), (3.165, .610)), .025, 'glass'), ('side', rect(3.225, 3.410, .615, .990), .025, 'glass')], lines=[('side', ((3.47, UP+.01), (3.47, 1.03)), 2)])
    F = (1, .976, .93, .88, .80, .718, .60, .45, .342, .20, .10, 0); rise = PchipInterpolator((0, .22, .45, .70, .87, .955, 1), (1, .97, .89, .71, .47, .22, 0)); arc = lambda x, c: [(x, y0(x)*a, z0(x)+(c-z0(x))*float(rise(a))) for a in F]
    h = np.array([A1, K[2], M1, P1, head[1], head[0]])[::-1]; front = [(float(np.interp(.585*a, h[:, 1], h[:, 0])), .585*a, float(np.interp(.585*a, h[:, 1], h[:, 2]))) for a in F]      # the same edge as that of the panes below
    rows = [front, *(arc(x, c) for x, c in ((3.05, 1.147), (3.24, 1.183), (3.43, 1.220), (3.65, 1.248), (L, 1.267)))]; w = np.mean([np.r_[0, np.cumsum([math.dist(p, q) for p, q in zip(r, r[1:])])] for r in rows], axis=0)
    roof = net('roof', rows, 9, [w[i]/w[-1] for i in (0, 1, 3, 4, 5, 6, 7, 8, 9, 11)], C=193, windows=[('top', ((2.785, .045), (2.915, .045), (2.915, .47), (2.895, .47), (2.835, .27)), .012, 'glass')]+[('top', rect(a, c, .045, .535), .015, 'glass') for a, c in ((2.955, 3.095), (3.125, 3.250), (3.280, 3.415))],
               lines=[('top', ((3.47, 0), (3.47, .60)), 1), ('top', ((3.68, 0), (3.68, .62)), 1), ('top', ((3.47, .004), (L, .004)), 0)])
    stand(b, screen, 'top', True); stand(b, corner, 'top'); stand(b, side, 'side')
    return dict(L=L, body=b, patches=[screen, corner, side, roof], sill=sill, foot=foot, top=head, rear=[sl(L)[1:]]+[p[1:] for p in arc(L, 1.267)], node=0., dome=None)


def furnish(s):
    """Furniture; returns the seats: (name, eyes (x, side, up), looks aft?). As many as the real crew of this piece."""
    from big_cockpits import S, office, V
    b = s.off; xp = 2.50; fl = -.42; ex, ey, ez = 3.03, .36, .83; top = lambda t: (.60*t, .735-.145*t**2); wl = 2.31
    s.floor(wl+.01, 3.895, fl, n=5); s.wall(wl, -.72, .50, top=[(.50, .62), (.30, .70), (0, .72)]); s.coaming(xp, top)
    p = [(.63, .22), (.63, .52)]+[top(t) for t in (1, .8, .6, .4, .2, 0)]; b.sheet(S('crackle'), [(xp, y, z) for y, z in p+[(-y, z) for y, z in p[::-1] if y]], (1, 0, 0))
    for m in (1, -1):
        for i, n in enumerate(('airspeed', 'horizon', 'climb', 'altimeter', 'compass', 'turn')): s.dial(n, xp+.002, m*.36+(i % 3-1)*.106, .575-(i//3)*.108, .045)
        for i, n in enumerate(('clock', 'oxygen', 'volts')): s.dial(n, xp+.002, m*.36+(i-1)*.10, .355, .036)
        for i, (a, c) in enumerate((('rpm', 'boost'), ('oilpress', 'temp'), ('fuel', 'temp'))): s.dial(a, xp+.002, m*.045, .655-.090*i, .038); s.dial(c, xp+.002, m*.135, .640-.090*i, .038)
        s.yoke(2.74, m*ey, .38, fl); s.seat(ex, m*ey, ez, 'green', floor=fl)
        for y in (ey-.12, ey+.12): b.block(S('steel'), 2.53, 2.56, m*y-.05, m*y+.05, fl+.08, fl+.23, lean=-.03)
        w = s.fit(2.75, 3.20, .10, .30); b.block(S('black'), 2.75, 3.20, min(m*w, m*(w-.09)), max(m*w, m*(w-.09)), .10, .30); s.levers(2.90, m*(w-.045), .30, ('red',), tall=.09); s.card('switches', 2.747, m*(w-.045)-.040, m*(w-.045)+.040, .13, .27)
    # pedestal with throttles, propellers and mixtures; the panel overhead
    b.block(S('black'), xp+.01, 2.88, -.105, .105, fl, .24, lean=-.02); b.block(S('crackle'), xp, 2.86, -.105, .105, .24, .34, lean=-.08); s.card('switches', xp+.006, -.10, .10, .36, .425)
    s.levers(2.66, -.045, .34, ('black',)*2, .040, .14); s.levers(2.66, .050, .34, ('yellow',)*2, .040, .11); s.levers(2.79, 0, .32, ('red',)*2, .050, .09); b.tube(S('black'), [(2.90, -.015, .02), (2.90, .015, .02)], .085, 14)
    # rear bulkhead with the door to the navigator's room
    r = [(max(0, y-.003), z-.003) for y, z in s.q['rear']]; s.wall(s.L-.006, -.90, .50, False, top=r); b.block(S('green'), s.L-.042, s.L-.012, -.34, .34, fl+.02, .98, skip='k'); b.block(S('dark'), s.L-.047, s.L-.041, -.29, .29, fl+.08, .92, skip='k'); b.tube(S('steel'), [(s.L-.057, .23, .22), (s.L-.057, .23, .37)], .010, 6)
    for m in (1, -1): b.block(S('black'), 3.58, 3.86, min(m*.42, m*.74), max(m*.42, m*.74), fl, .14); b.block(S('crackle'), 3.60, 3.86, min(m*.44, m*.72), max(m*.44, m*.72), .14, .42); [b.tube(S('yellow'), [(3.50, m*(.50+.15*i), fl), (3.50, m*(.50+.15*i), .10)], .06, 10) for i in range(2)]
    for y in (-.13, .13): s.card('switches', 3.598, y-.095+(.45 if y > 0 else -.45), y+.095+(.45 if y > 0 else -.45), .18, .38)
    # nose: the bombardier on his seat behind the sight, instruments on his left, ammunition on the right
    f2 = -.60; s.floor(.93, wl, f2, 'wood', 6); s.seat(1.40, 0, .24, 'green', w=.20, high=.42, floor=f2)
    b.block(S('black'), .72, .92, -.09, .09, -.46, -.30); b.tube(S('black'), [(.80, 0, -.30), (.78, 0, -.12)], .075, 12); b.block(S('steel'), .74, .90, .045, .15, -.26, -.14); b.tube(S('black'), [(.86, 0, -.13), (.94, 0, -.02)], .030, 10); b.tube(S('steel'), [(.82, 0, -.46), (.82, 0, -.55)], .035, 8)
    w = s.fit(.98, 1.36, -.24, .08); b.block(S('crackle'), .98, 1.36, -w, -w+.13, -.24, .08); [s.dial(n, 1.364, -w+.065, z, .034) for n, z in (('airspeed', .035), ('altimeter', -.05), ('clock', -.135))]; s.levers(1.12, -w+.09, .08, ('red', 'black'), tall=.08)
    for x in (1.02, 1.42, 1.82): w = s.fit(x, x+.32, -.34, -.06); b.block(S('green'), x, x+.32, w-.17, w, -.34, -.06)
    w = s.fit(1.85, 2.20, -.32, .10); [b.tube(S('yellow'), [(1.92+.15*i, -w+.08, -.32), (1.92+.15*i, -w+.08, .10)], .06, 10) for i in range(2)]
    return [('Pilot', (ex, -ey, ez), False), ('CoPilot', (ex, ey, ez), False), ('Bombardier', (1.40, 0, .24), False)]


def outside(s, P):
    """What stands on the outside besides the skin and frames; P(name) is a plain material of the cockpit's own picture."""
    b = s.body; at = lambda x, y, m=1: (lambda p: (p[0], m*p[1], p[2]))(b.at(*b.find('bottom', (x, abs(y))))); T = np.linspace(0, 2*math.pi, 25)
    s.fr.tube(P('plain'), [at(.375+.265*math.cos(t), .135*math.sin(t), 1 if math.sin(t) >= 0 else -1) for t in T], .012, 6)                          # frame of the pane the bomb sight looks through
    q = [b.at(*b.find('side', (.50+.115*math.cos(t), -.245+.080*math.sin(t)))) for t in T]; s.fr.tube(P('plain'), [tuple(p) for p in q], .010, 6)      # and of the small one on the right

# what the .cfg needs; weight and cost are estimates. hatch = (x, up) of the way in on the left, lamps = (x, side, up, reach), wall = color of the lining
CREW = dict(title='Martin B-26 Marauder Cockpit', kg=820, cost=640, entry=4300, size='size2', hatch=(3.05, .35), lamps=((3.0, 0, 1.02, 1.8), (1.45, 0, .45, 1.7)),
  tags='b-26 b26 marauder martin pratt whitney double wasp medium bomber american usaaf ninth air force cockpit nose canopy pilot command',
  text="The round nose of the B-26B, from its clear tip to the bulkhead behind the pilots: two pilots side by side under glazed hatches, and ahead of them, down in the nose, the bombardier behind his sight. This is a Marauder without its nose guns and cheek packs, so the tip is clean; any gun of the mod can be put back. The rear end is the real fuselage with the cabin's hump running on.", crew='Room for three kerbals: two pilots and a bombardier.', wall=(88, 98, 68))
