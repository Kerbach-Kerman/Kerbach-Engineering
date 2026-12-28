"""North American B-25J Mitchell: shape off the drawing, furniture and data. Loaded by big_shapes.py and big_cockpits.py; see toolkit/README.md, Medium and heavy cockpits."""
from big_shapes import *

# ---- North American B-25J with the glazed nose. Two sheets of one set, 124.75 points a metre by their own scale bar; reference line = the drawn dash-dot line (1.20 m below the cabin roof). Built without nose guns and the gun packs on the cheeks
UP = .593                                               # height of the sill under the side windows
def shape():
    L = 3.66; X = (0, .02, .05, .1, .15, .2, .3, .4, .5, .6, .8, 1.0, 1.2, 1.5, 1.84, 2.1, 2.5, 3.0, L); T = {}
    T['top'], T['bot'], T['half'] = tab(X, (.03, .150, .212, .275, .325, .369, .433, .481, .529, .569, .645, .703, .754, .818, .866, .890, 1.0, 1.15, 1.20), (.03, -.09, -.165, -.245, -.335, -.425, -.550, -.622, -.660, -.686, -.721, -.754, -.778, -.810, -.842, -.858, -.882, -.898, -.910), (0, .112, .182, .258, .310, .350, .402, .446, .477, .50, .537, .57, .597, .635, .670, .688, .703, .710, .713))
    T['wide'] = ((0, .03), (.1, 0), (.2, -.03), (.4, -.10), (.8, -.27), (1.3, -.40), (1.84, -.48), (L, -.48)); T['n'] = ((0, 2), (.2, 2.3), (.4, 2.7), (.8, 3.1), (1.84, 3.9), (2.6, 4.2), (L, 4.3))
    # the belly is round at the tip and flat between round edges from the nose joint on
    f = {c: PchipInterpolator(*np.array(T[c]).T) for c in ('wide', 'bot', 'half')}; T['cs'] = [(x, float(f['half'](x))*(.30+.20*min(1, x/1.84))) for x in X]; blend = lambda x: float(np.clip((x-.45)/1.2, 0, 1)); T['flat'] = [(x, blend(x)) for x in X]
    T['cu'] = [(x, float(f['wide'](x)-(f['wide'](x)-f['bot'](x))*(blend(x)+(1-blend(x))*math.sqrt(1-(dict(T['cs'])[x]/max(f['half'](x), 1e-4))**2)))) if x else (0, .03) for x in X]; T['crease'] = 0
    g = L/240; b = body(T, L, [0, g, 2*g, .055, .09, .135, .185, .24, .30, .36, .425, .53, .64, .72, .86, 1.0, 1.12, 1.24, 1.42, 1.62, 1.82, 1.97, 2.12, 2.3, 2.5, 2.7, 2.9, 3.1, 3.3, 3.5, L], 6, 20)
    # the tip's panes are drawn in the front view (side, up), where hoop and ribs run straight, and carried back to the net
    keep = b.P[:, 0, 0] < .75; q = b.P[keep]; q[0] = (0, 0, .03); n = q.shape[0]; uv = np.stack(np.meshgrid(np.linspace(0, b.U, 241)[keep], np.linspace(0, b.W, q.shape[1]), indexing='ij'), 2)
    back = LinearNDInterpolator(q[1:, :, 1:].reshape(-1, 2), uv[1:].reshape(-1, 2)); near = NearestNDInterpolator(q[1:, :, 1:].reshape(-1, 2), uv[1:].reshape(-1, 2)); mid = .03
    def front(y, z): r = back([(y, z)])[0]; r = near([(y, z)])[0] if np.isnan(r).any() else r; v = (0 if z < mid else b.W) if y < 1e-6 else r[1]; return float(r[0]/b.U), float(v/b.W)
    face = lambda x, z: tuple(float(k) for k in b.at(*b.find('side', (x, z)))[1:]); GL, SK = .375, .447
    hoop = lambda z, e=0: .385-.625*(z+.02)+e                     # the hoop leans forward: its middle in the side view
    crown = PchipInterpolator(*np.array(T['top']).T); top = lambda e: next(z for z in np.linspace(.2, .5, 601) if crown(max(0, hoop(z, e))) <= z)
    zt = top(-.022); rim = [(0, zt)]+[face(hoop(z, -.022), z) for z in np.linspace(zt-.004, -.02, 14)]+[tuple(b.at(GL, v)[1:]) for v in np.linspace(b.find('side', (GL, -.05))[1], 0, 26)]; whole = Polygon([*rim, (-.02, rim[-1][1]), (-.02, zt)]).buffer(0)
    rib = lambda e: [(y, z) for y, z in (face(x, -.175+e+.50*(x-.1)) for x in np.linspace(.085, .40, 9))]; hi, lo = rib(.022), rib(-.022); half = Polygon
    over = half([(.0, hi[0][1]), *hi, (.8, hi[-1][1]), (.8, .8), (0, .8)]); under = half([(0, lo[0][1]), *lo, (.8, lo[-1][1]), (.8, -.9), (0, -.9)])
    side = lambda y0, y1: half([(y0, .8), (y0, 0), (y1, -.7), (.9, -.7), (.9, .8)])
    tip = [whole.intersection(half([(-.02, .125), (.125, .125), (.125, .8), (-.02, .8)])), whole.intersection(over).intersection(side(.165, .165)), whole.intersection(under).intersection(side(.155, .085)).intersection(box(0, -.432, 1, 1)), whole.intersection(side(.155, .085)).intersection(box(0, -1, 1, -.468)), whole.intersection(half([(-.02, -.225), (.105, -.225), (.048, -.7), (-.02, -.7)]))]
    def pane(p):
        p = max(getattr(p, 'geoms', [p]), key=lambda i: i.area).buffer(-.008, join_style=1).buffer(.008, quad_segs=3); c = list(p.exterior.segmentize(.045).coords)[:-1]
        return ('net', [front(max(0, y), z) for y, z in c], 0, 'glass')
    # greenhouse behind the hoop: two rows of panes on each side and one row over the middle
    band = lambda z: hoop(z, .028); u0 = lambda z: (band(z), z)
    low = [('side', [u0(.026), (.690, .026), (.690, .335), (.45, .272), u0(.205)], .012, 'glass'), ('side', ((.745, .026), (1.222, .026), (1.222, .475), (.745, .362)), .015, 'glass'), ('side', ((1.322, .115), (1.782, .115), (1.782, .447), (1.322, .430)), .018, 'glass')]
    high = [('side', [u0(.250), (.45, .322), (.690, .388), (.690, .515), (.50, .452), u0(.330)], .008, 'glass'), ('side', ((.745, .418), (1.222, .530), (1.222, .672), (.745, .552)), .010, 'glass'), ('side', ((1.300, .612), (1.782, .668), (1.782, .742), (1.300, .690)), .008, 'glass'), ('side', rect(1.60, 1.782, .497, .590), .010, 'glass')]
    over_ = [('top', ((a, 0), (c, 0), (c, w1), (a, w0)), 0, 'glass') for a, c, w0, w1 in ((.245, .690, .150, .225), (.745, 1.222, .235, .270), (1.300, 1.782, .275, .300))]
    skin = lambda x, y: tuple(float(k) for k in b.at(*b.find('top', (x, y)))); sl = lambda x, z=UP: tuple(float(k) for k in b.at(*b.find('side', (x, z))))
    A0 = sl(2.625); base = [(2.150, 0), (2.170, .18), (2.215, .33), (2.300, .48), (2.40, .585), (2.52, .650), A0[:2]]; foot = [skin(*p) for p in base]
    rim_ = curve([v for p in base for v in p[::-1]]); arcs = np.r_[0, np.cumsum([math.dist(p, q) for p, q in zip(rim_, rim_[1:])])]; along = lambda y0, y1, n: [tuple(float(np.interp(a, arcs, [p[k] for p in rim_])) for k in (1, 0)) for a in np.linspace(*np.interp((y0, y1), [p[0] for p in rim_], arcs), n)]; POST = (0, .16, .31, .492, A0[1])     # the foot of the windscreen: one curve for the opening and the glass, with its posts
    lower = [p for i, (y0, y1) in enumerate(zip(POST, POST[1:])) for p in along(y0, y1, 5)[i > 0:]]; sill = [*lower]+[sl(x)[:2] for x in np.linspace(2.70, L-.002, 12)]
    op = [(u/b.U, v/b.W) for u, v in (b.find('top', p) for p in sill)]; op += [(1.05, op[-1][1]), (1.05, 1.1), (op[0][0], 1.1)]      # past the middle line, or a strip of the crown stays
    b.windows = [*map(pane, tip), *low, *high, *over_, ('net', op, 0, 'opening')]
    ring = lambda x, z, a, c: [(x+a*math.cos(t), z+c*math.sin(t)) for t in np.linspace(0, 2*math.pi, 15)]; hatch = ((1.872, .565), (3.186, .565), (3.186, -.112), (1.872, -.112), (1.872, .565))
    b.lines = [('side', ((SK, -.61), (SK, -.035), (1.262, -.035), (1.262, .055), (1.848, .055)), 1), ('side', ((1.848, -.80), (1.848, .72)), 2), ('side', ((SK, -.440), (1.848, -.440)), 1), ('side', ((1.848, -.353), (L, -.353)), 1), ('side', ((1.848, -.660), (L, -.660)), 1), ('side', hatch, 1),
               ('side', ((1.963, .475), (1.963, .385), (2.08, .395), (2.18, .435), (2.08, .478), (1.963, .475)), 0), ('top', ((1.848, 0), (1.848, .38)), 2), ('bottom', ((SK, .0), (SK, .12)), 1), ('bottom', ((1.76, .004), (1.76, .24), (L-.12, .24), (L-.12, .004)), 1), ('bottom', ((1.76, .004), (L-.12, .004)), 0), ('side', rect(1.465, 1.535, .485, .590), 0)]
    b.rivets = [('side', ((x, a), (x, c))) for x, a, c in ((.78, -.66, -.06), (1.10, -.72, -.06), (1.45, -.77, .03), (2.18, -.82, -.14), (2.52, -.84, -.14), (2.86, -.85, -.14), (3.25, -.86, .55), (3.55, -.87, .55))]+[('side', ((3.21, .10), (L, .10)))]
    # canopy, flush with the fuselage sides: curved windscreen of three panes a side up to a rail, a brow of glass above it, windows and a roof with five strips of glass
    Zs = (UP, .77, .94, 1.02, 1.095); Ys = (.690, .672, .628, .592, .528)                        # the cabin's section from the sill to the edge of the roof
    lean = lambda x: float(np.interp(x, (2.60, 3.1, L), (.985, 1.0, 1.0))); edge = lambda x, i: (x, Ys[i]*lean(x), Zs[i])
    col = lambda x: [sl(x)]+[edge(x-(.02*(i/4) if x < 2.7 else 0), i) for i in range(1, 5)]; H = col(2.625)
    rail = [(2.352, 0, 1.108), (2.366, .14, 1.108), (2.400, .265, 1.107), (2.470, .390, 1.104), H[4]]; low_ = [skin(*p) for p in lower[::4]]
    rows = []
    for t, i in ((0, 0), (.36, 1), (.70, 2), (.86, 3), (1, 4)): rows.append([tuple(p[k]+(q[k]-p[k])*t for k in range(3)) for p, q in zip(low_[:4], rail[:4])]+[H[i] if i else low_[4]])
    fine = lambda r: [tuple(r[i][k]+(r[i+1][k]-r[i][k])*s+(.030 if k == 1 and i == 3 else 0)*4*s*(1-s)*.5 for k in range(3)) for i in range(4) for s in (0, .25, .5, .75)]+[r[4]]
    ry, rx, rz = (np.array([p[k] for p in rail]) for k in (1, 0, 2)); bend, lift = PchipInterpolator(ry, rx), PchipInterpolator(ry, rz); edge_ = [(float(bend(y)), float(y), float(lift(y))) for i, (y0, y1) in enumerate(zip(ry, ry[1:])) for y in np.linspace(y0, y1, 5)[i > 0:]]      # the rail between windscreen and brow
    screen = net('screen', [[skin(*p) for p in lower], *(fine(r) for r in rows[1:-1]), edge_], 7, 16, R=121); s = [0, *np.cumsum([math.dist(p, q) for p, q in zip(rows[2], rows[2][1:])])]; s = [k/s[-1] for k in s]
    screen.windows = [('net', rect(*a, *c), .015, 'glass') for a, c in (((.11, .90), (.022, s[2]-.022)), ((.11, .90), (s[2]+.022, s[3]-.022)), ((.13, .53), (s[3]+.030, .955)), ((.62, .90), (s[3]+.030, .955)))]
    F = [screen.at(screen.U, v)[1]/ry[-1] for v in screen.vs]; Z = PchipInterpolator((0, .19, .49, .72, .85, .95, 1), (1, .985, .85, .63, .42, .16, 0)); ye = lambda x: Ys[4]*lean(x)
    c1 = lambda x: float(np.interp(x, (2.605, 2.9, L), (1.203, 1.212, 1.214)))
    arc = lambda x: [(x, ye(x)*a, Zs[4]+(c1(x)-Zs[4])*float(Z(a))) for a in F]; first = [tuple(float(c) for c in screen.at(screen.U, v)) for v in screen.vs]; full = [(H[4][0], *p[1:]) for p in arc(H[4][0]+.001)]
    part = lambda k, m: [tuple((p[0]+(q[0]-p[0])*k, p[1], p[2]+(q[2]-p[2])*m)) for p, q in zip(first, full)]
    R_ = [first, part(.30, .46), part(.62, .80), full, arc(2.80), arc(3.1), arc(3.4), arc(L)]; w = np.mean([np.r_[0, np.cumsum([math.dist(p, q) for p, q in zip(r, r[1:])])] for r in R_], axis=0)      # its columns stand on those of the windscreen
    roof = net('roof', R_, 11, list(w/w[-1]), C=193, windows=[('top', ((2.592, .022), (2.592, .425), *((float(bend(y))+.058, float(y)) for y in np.linspace(.41, .022, 9))), .012, 'glass'), ('top', ((2.69, 0), (3.185, 0), (3.185, .085), (2.69, .085)), 0, 'glass'), ('top', rect(2.69, 3.375, .130, .245), .012, 'glass'), ('top', rect(2.69, 3.115, .295, .480), .012, 'glass')], lines=[('top', ((2.64, 0), (2.64, .50)), 2), ('top', ((3.44, 0), (3.44, .50)), 1)])
    C_ = [H, col(2.72), col(3.0), col(3.3), col(L)]; w = np.mean([np.r_[0, np.cumsum([math.dist(p, q) for p, q in zip(r, r[1:])])] for r in C_], axis=0); w = w/w[-1]      # its rows meet those of the windscreen at the hoop
    side_ = net('sides', C_, 9, [0, w[1]/2, *w[1:]], C=97, windows=[('side', rect(2.685, 3.135, .650, 1.050), .025, 'glass'), ('side', rect(3.205, 3.590, .650, 1.050), .025, 'glass')], lines=[('side', ((3.17, UP+.01), (3.17, 1.09)), 2)])
    roof.short = .03
    slow = np.linalg.norm(np.gradient(roof.P, axis=0), axis=2) < .004                           # where the rows of the brow run together the net has no slope of its own: take that of the row behind
    for i in range(len(roof.P)-2, -1, -1): roof.N[i][slow[i]] = roof.N[i+1][slow[i]]
    stand(b, screen, 'top', True); stand(b, side_, 'side')
    for p in (screen, roof):                             # turn them so that they start at the hoop and at the roof's edge: there the lining comes out to the skin and no light gets in
        p.P, p.N, p.back, p.vs = p.P[:, ::-1], p.N[:, ::-1], {}, [p.W-v for v in p.vs[::-1]]; p.windows = [(v, [(x, 1-y) for x, y in q] if v == 'net' else q, r, k) for v, q, r, k in p.windows]
    return dict(L=L, body=b, patches=[screen, side_, roof], sill=sill, foot=[tuple(p) for p in even(foot, 12)], top=rail, rear=[p[1:] for p in col(L)]+[p[1:] for p in arc(L)[::-1][1:]], node=0., dome=None, spots=[('nose', -.034, .03, (-1, 0), 0)])


def furnish(s):
    """Furniture; returns the seats: (name, eyes (x, side, up), looks aft?). As many as the real crew of this piece."""
    from big_cockpits import S, office, V
    b = s.off; xp = 2.52; fl = -.40; ex, ey, ez = 3.02, .33, .84; top = lambda t: (.605*t, .775-.150*t**2); wl = 2.16
    s.floor(wl+.01, L_(s)-.015, fl, n=5); s.wall(wl, -.80, .55, top=[(.42, .66), (.25, .74), (0, .77)]); s.coaming(xp, top)
    p = [(.60, .24), (.60, .54)]+[top(t) for t in (1, .8, .6, .4, .2, 0)]; b.sheet(S('crackle'), [(xp, y, z) for y, z in p+[(-y, z) for y, z in p[::-1] if y]], (1, 0, 0))
    for m in (1, -1):
        for i, n in enumerate(('airspeed', 'horizon', 'climb', 'altimeter', 'compass', 'turn')): s.dial(n, xp+.002, m*.35+(i % 3-1)*.104, .605-(i//3)*.108, .044)
        for i, n in enumerate(('clock', 'oxygen', 'volts')): s.dial(n, xp+.002, m*.35+(i-1)*.10, .385, .036)
        for i, (a, c) in enumerate((('rpm', 'boost'), ('oilpress', 'temp'), ('fuel', 'temp'))): s.dial(a, xp+.002, m*.045, .690-.090*i, .038); s.dial(c, xp+.002, m*.135, .680-.090*i, .038)
        s.yoke(2.75, m*ey, .40, fl); s.seat(ex, m*ey, ez, 'green', floor=fl)
        for y in (ey-.12, ey+.12): b.block(S('steel'), 2.55, 2.58, m*y-.05, m*y+.05, fl+.08, fl+.23, lean=-.03)
        w = s.fit(2.76, 3.18, .10, .30); b.block(S('black'), 2.76, 3.18, min(m*w, m*(w-.08)), max(m*w, m*(w-.08)), .10, .30); s.levers(2.90, m*(w-.040), .30, ('red',), tall=.09); s.card('switches', 2.757, m*(w-.040)-.036, m*(w-.040)+.036, .13, .27)
    # pedestal with throttles, propellers and mixtures
    b.block(S('black'), xp+.01, 2.89, -.095, .095, fl, .26, lean=-.02); b.block(S('crackle'), xp, 2.87, -.095, .095, .26, .36, lean=-.08); s.card('switches', xp+.006, -.09, .09, .385, .450)
    s.levers(2.67, -.042, .36, ('black',)*2, .038, .14); s.levers(2.67, .046, .36, ('yellow',)*2, .038, .11); s.levers(2.80, 0, .34, ('red',)*2, .048, .09); b.tube(S('black'), [(2.91, -.015, .02), (2.91, .015, .02)], .080, 14)
    # rear bulkhead with the way to the navigator's room and the turret
    r = [(max(0, y-.003), z-.003) for y, z in s.q['rear']]; s.wall(s.L-.006, -.88, .55, False, top=r); b.block(S('green'), s.L-.042, s.L-.012, -.32, .32, fl+.02, 1.00, skip='k'); b.block(S('dark'), s.L-.047, s.L-.041, -.27, .27, fl+.08, .94, skip='k'); b.tube(S('steel'), [(s.L-.057, .22, .24), (s.L-.057, .22, .39)], .010, 6)
    for m in (1, -1): b.block(S('black'), 3.42, 3.60, min(m*.40, m*.64), max(m*.40, m*.64), fl, .12); b.block(S('crackle'), 3.44, 3.60, min(m*.42, m*.62), max(m*.42, m*.62), .12, .40); s.card('switches', 3.438, m*.52-.085, m*.52+.085, .17, .35)
    # nose: the bombardier on his seat behind the sight, instruments on his left, ammunition along the right wall
    f2 = -.56; s.floor(.62, wl, f2, 'wood', 6); s.seat(1.24, 0, .27, 'green', w=.20, high=.42, floor=f2)
    b.block(S('black'), .56, .76, -.09, .09, -.44, -.28); b.tube(S('black'), [(.64, 0, -.28), (.62, 0, -.10)], .072, 12); b.block(S('steel'), .58, .74, .045, .14, -.24, -.12); b.tube(S('black'), [(.70, 0, -.11), (.78, 0, 0)], .030, 10); b.tube(S('steel'), [(.67, 0, -.44), (.67, 0, -.55)], .035, 8)
    w = s.fit(.82, 1.20, -.24, -.06); b.block(S('crackle'), .82, 1.20, -w, -w+.12, -.24, -.06); [s.dial(n, 1.204, -w+.060, z, .032) for n, z in (('airspeed', -.10), ('altimeter', -.185))]; s.levers(.96, -w+.08, -.06, ('red', 'black'), tall=.08)
    for x in (.95, 1.32, 1.69): w = s.fit(x, x+.31, -.34, -.08); b.block(S('green'), x, x+.31, w-.16, w, -.34, -.08)
    w = s.fit(1.70, 2.05, -.34, .06); [b.tube(S('yellow'), [(1.77+.15*i, -w+.08, -.34), (1.77+.15*i, -w+.08, .06)], .06, 10) for i in range(2)]
    return [('Pilot', (ex, -ey, ez), False), ('CoPilot', (ex, ey, ez), False), ('Bombardier', (1.24, 0, .27), False)]
L_ = lambda s: s.L


def outside(s, P):
    """What stands on the outside besides the skin and frames; P(name) is a plain material of the cockpit's own picture."""
    from big_cockpits import V
    prof = ((0, -.034), (.026, -.034), (.040, -.028), (.044, -.012), (.056, -.012), (.062, -.022), (.084, -.022), (.092, -.012), (.112, -.002), (.130, .030)); A = np.linspace(0, 2*math.pi, 33)      # the empty mount of the nose gun, turned; it closes the tip
    for (r0, x0), (r1, x1) in zip(prof, prof[1:]):
        for a, c in zip(A, A[1:]):
            p = [(x, r*math.cos(t), .03+r*math.sin(t)) for x, r, t in ((x0, r0, a), (x0, r0, c), (x1, r1, c), (x1, r1, a))]; p = p[1:] if r0 == 0 else p; m = (a+c)/2; nx, nr = -(r1-r0), x1-x0; s.fr.face([s.fr.at(*q) for q in p], [P('metal' if r1 < .05 else 'plain')(*q) for q in ((.1, .1), (.1, .9), (.9, .9), (.9, .1))[-len(p):]], V((nr*math.cos(m), -nr*math.sin(m), -nx)))

# what the .cfg needs; weight and cost are estimates. hatch = (x, up) of the way in on the left, lamps = (x, side, up, reach), wall = color of the lining
CREW = dict(title='North American B-25J Mitchell Cockpit', kg=780, cost=630, entry=4200, size='size2', hatch=(2.95, .30), lamps=((3.0, 0, 1.03, 1.8), (1.35, 0, .42, 1.7)),
  tags='b-25 b25 mitchell north american wright twin cyclone medium bomber usaaf army air force cockpit nose canopy pilot command',
  text="The glazed nose of the B-25J, from its clear tip to the bulkhead behind the pilots: two pilots side by side under a roof with strips of glass, and ahead of them, down in the greenhouse, the bombardier behind his sight. This is a Mitchell without its nose guns and cheek packs, so the sides are clean; any gun of the mod can be put back. The rear end is the real fuselage.", crew='Room for three kerbals: two pilots and a bombardier.', wall=(88, 98, 68))
