"""Savoia-Marchetti SM.79 Sparviero: shape off the drawing, furniture and data. Loaded by big_shapes.py and big_cockpits.py; see toolkit/README.md, Medium and heavy cockpits.
A three-engined bomber: the body starts at the firewall of the engine in the nose ('front') and carries the hump, so it is one net built from measured half sections (SECT), like the TB-3's."""
from big_shapes import *
from scipy.interpolate import CubicSpline

# ---- SM.79. Soviet 1:72 sheets of airwar.ru at 600 dpi, 329 pixels a metre; side, top and front view and sections A (x .57), B (1.73), V (2.98) and G (just behind the hump). x = 0 is the firewall, up = 0 the thrust line of the nose engine.
L, FOOT, BROW, R = 4.25, 1.15, 1.385, 851
CAP, DECK = 3.10, 3.36                                  # the hump's last hoop; where the flat deck behind it begins
CROWN = ((0, .675), (.57, .742), (FOOT, .825), (1.2, .885), (1.3, .985), (BROW, 1.065), (1.5, 1.165), (1.6, 1.245), (1.73, 1.325), (1.9, 1.42), (2.05, 1.487), (2.2, 1.55), (2.4, 1.615), (2.6, 1.66), (2.8, 1.695), (2.98, 1.713), (CAP, 1.717), (CAP+.01, 1.40), (DECK, 1.40), (3.7, 1.39), (L, 1.36))
# x: belly (flat to, up), side (half width, its lower and upper end), shoulder (points up to the edge of the top), top (points from there to the middle; the last height is the crown)
S_ = lambda x, belly, side, shoulder, top: (x, belly, side, shoulder, top)
HUMP = ((.40, 1.53), (.30, 1.63), (.15, 1.70), (0, 1.713))
SECT = [S_(0, (.06, -.74), (.69, -.06, .04), ((.60, .35), (.47, .505)), ((.30, .61), (.15, .66), (0, .675))),
        S_(.57, (.15, -.80), (.705, -.40, .05), ((.625, .44), (.47, .565)), ((.30, .675), (.15, .73), (0, .742))),
        S_(FOOT, (.45, -.856), (.715, -.55, .30), ((.675, .59), (.47, .765)), ((.30, .795), (.15, .815), (0, .825))),
        S_(BROW, (.50, -.86), (.72, -.60, .50), ((.685, .78), (.62, .925), (.48, 1.035)), ((.30, 1.055), (.15, 1.062), (0, 1.065))),
        S_(1.73, (.55, -.865), (.715, -.70, .60), ((.69, .80), (.63, .95), (.52, 1.11)), ((.34, 1.217), (.16, 1.320), (0, 1.325))),
        S_(2.05, (.58, -.87), (.725, -.72, .72), ((.70, .92), (.62, 1.08), (.43, 1.26)), ((.25, 1.40), (.12, 1.470), (0, 1.487))),
        S_(2.6, (.58, -.87), (.73, -.72, .85), ((.71, 1.05), (.64, 1.19), (.475, 1.315)), ((.40, 1.44), (.30, 1.55), (.15, 1.64), (0, 1.66))),
        S_(2.98, (.58, -.87), (.73, -.72, .90), ((.70, 1.13), (.62, 1.27), (.49, 1.36)), HUMP),
        S_(CAP, (.58, -.87), (.73, -.72, .92), ((.704, 1.145), (.625, 1.285), (.49, 1.37)), HUMP)]
flat = lambda x, z: S_(x, (.58, -.87), (.73, -.72, .98), ((.715, 1.17), (.645, z-.07), (.49, z)), ((.30, z), (.15, z), (0, z))); SECT += [S_(CAP+.01, *SECT[-1][1:4], ((.30, 1.39), (.15, 1.395), (0, 1.40))), flat(DECK, 1.40), flat(L, 1.36)]      # behind the hoop the skin drops to the deck at once; 'cap' stands there
NS = (10, 14, 34, 30, 40)                               # points of the net in the five strips: belly, corner, side, shoulder, top

def strips(q):
    x, (yb, zb), (h, z0, z1), sh, top = q; a = np.linspace(0, math.pi/2, 40); f = float(np.interp(x, (.57, 1.3), (0, 1)))
    corner = [(yb+(h-yb)*((1-f)*math.sin(t)+f*t/(math.pi/2)), zb+(z0-zb)*((1-f)*(1-math.cos(t))+f*t/(math.pi/2))) for t in a]      # round in front, a chamfer at the wing
    p = np.array(((h, z1), *sh)); d = np.r_[0, np.cumsum(np.hypot(*np.diff(p, axis=0).T))]; e = p[-1]-p[-2]; e = e/np.linalg.norm(e); shoulder = CubicSpline(d, p, bc_type=((1, (0, 1)), (2, (0, 0))))(np.linspace(0, d[-1], 60))
    p = np.array((sh[-1], *top)); d = np.r_[0, np.cumsum(np.hypot(*np.diff(p, axis=0).T))]; roof = PchipInterpolator(d, p, axis=0)(np.linspace(0, d[-1], 80)) if x > 2 or x < 1.2 else p
    return [even(c, n)[i > 0:] for i, (c, n) in enumerate(zip(([(0, zb), (yb, zb)], corner, [(h, z0), (h, z1)], shoulder, roof), NS))]
def skin_of(**k):
    Q = np.array([np.vstack(strips(q)) for q in SECT]); X = [q[0] for q in SECT]; X_ = np.linspace(0, L, R); P = np.zeros((R, Q.shape[1], 3)); P[..., 0] = X_[:, None]
    for a, b in ((0, FOOT), (FOOT, BROW), (BROW, CAP), (CAP, CAP+.01), (CAP+.01, L)):      # each stretch runs smoothly, the edges between them stay sharp
        i = [j for j, x in enumerate(X) if a-1e-9 <= x <= b+1e-9]; m = (X_ >= a-1e-9) & (X_ <= b+1e-9); f = PchipInterpolator([X[j] for j in i], Q[i], axis=0) if len(i) > 2 else lambda x, i=i, a=a, b=b: Q[i[0]]+(Q[i[1]]-Q[i[0]])*((x-a)/(b-a))[:, None, None]; P[m, :, 1:] = f(X_[m])
    C, n0, top = np.array(CROWN), sum(NS[:4]), np.zeros(R)
    for a, b in ((0, FOOT), (FOOT, BROW), (BROW, CAP), (CAP, CAP+.01), (CAP+.01, L)): c = C[(C[:, 0] >= a-1e-9) & (C[:, 0] <= b+1e-9)]; m = (X_ >= a-1e-9) & (X_ <= b+1e-9); top[m] = PchipInterpolator(*c.T)(X_[m])
    for r in range(R):                                  # the crown follows the side view's own line between the sections
        e, c = P[r, n0, 2], P[r, -1, 2]
        if c-e > .02: P[r, n0:, 2] = e+(P[r, n0:, 2]-e)*(top[r]-e)/(c-e)
    arc = np.linalg.norm(np.diff(P[:, :, 1:], axis=1), axis=2); W = float(arc.sum(1).max()); J = [W*n/sum(NS) for n in np.cumsum(NS)]
    xs = [0, .12, .28, .44, .60, .76, .92, 1.06, FOOT-.015, FOOT, FOOT+.015, 1.21, 1.27, 1.33, BROW-.01, BROW, 1.41, 1.5, 1.6, 1.73, 1.81, 1.89, 1.97, 2.05, 2.13, 2.21, 2.30, 2.40, 2.5, 2.6, 2.7, 2.8, 2.9, 3.03, CAP, 3.22, DECK, 3.6, 3.85, 4.05, L]
    vs = [0]+[a+(b-a)*i/n for a, b, n in zip([0, *J], J, (2, 3, 4, 6, 7)) for i in range(1, n+1)]
    def exact(view, q):
        """Place on the net of a point of the side or top view, straight from the section there, so that windows keep their straight edges."""
        if view not in ('side', 'top') or not 0 <= q[0] <= L: return near(view, q)
        i = q[0]/L*(R-1); k = min(int(i), R-2); row = P[k]+(P[k+1]-P[k])*(i-k); z, o, a = (row[:, 2], q[1], c0) if view == 'side' else (-row[:, 1], -q[1], c0+NS[1]+NS[2]); e = c1+1 if view == 'side' else P.shape[1]; return q[0], float(np.interp(o, z[a:e], np.arange(a, e)))/(P.shape[1]-1)*W
    p = Patch('body', P, L, W, xs, vs, crease=tuple((v, L) for v in J[:4]), **k); p.joints = J; p.hold = (FOOT, BROW, CAP); p.N[0] = p.N[1]; near = p.find; c0, c1 = NS[0], n0; p.find = exact; return p

def shape():
    roof = lambda *p, r=.014: ('top', p, r, 'glass'); rows = lambda z, a=.05, b=1.10: ('side', ((a, z), (b, z)))
    win = [roof((1.200, 0), (1.200, .195), (1.362, .195), (1.362, 0), r=0), roof((1.205, .228), (1.215, .455), (1.362, .462), (1.362, .228)), roof((1.412, 0), (1.412, .178), (1.700, .125), (1.700, 0), r=0), roof((1.412, .215), (1.700, .162), (1.700, .485), (1.412, .445))]
    side = [((1.240, .802), (1.415, .985), (1.462, .757)), ((1.245, .745), (1.450, .685), (1.262, .632)), ((1.500, 1.025), (1.765, 1.070), (1.815, .800), (1.560, .735)), ((1.800, 1.077), (2.055, 1.125), (2.105, .870), (1.850, .808)),
            ((2.810, 1.245), (3.040, 1.280), (3.040, 1.030), (2.860, 1.000)), ((3.180, 1.290), (3.470, 1.315), (3.500, 1.095), (3.225, 1.055))]
    b = skin_of(windows=win, lines=[('side', ((0, .35), (1.15, .59)), 1), ('side', ((1.15, .59), (3.75, 1.10)), 0), ('side', ((3.75, 1.10), (L, 1.10)), 0), ('side', ((1.53, .52), (3.74, .85)), 0), ('side', ((3.74, .82), (L, .81)), 0), ('side', ((1.53, .355), (3.74, .55)), 0), ('side', ((3.74, .46), (L, .455)), 0),
            ('side', ((0, .24), (1.53, .355)), 1), ('side', ((0, -.33), (1.14, -.41)), 1), ('side', ((.87, .53), (.87, .72)), 1), ('side', ((1.14, -.41), (1.14, -.84)), 1), ('side', ((1.53, -.60), (1.53, .66)), 1), ('side', ((3.74, -.70), (3.74, 1.12)), 1),
            ('side', ((2.075, 1.24), (2.18, .80)), 1), ('side', ((2.60, 1.30), (2.51, .87)), 1), ('side', ((2.76, 1.30), (2.79, .925)), 0), ('side', ((3.545, 1.33), (3.565, 1.07)), 1), ('side', ((.34, .255), (.34, -.36), (.82, -.39), (.82, .295)), 2), ('top', ((.83, 0), (.83, .30), (1.12, .30)), 1),
            ('top', ((2.05, 0), (2.055, .20), (2.075, .40)), 1), ('top', ((2.71, 0), (2.68, .25), (2.62, .46)), 1), ('top', ((3.74, 0), (3.74, .60)), 1), ('bottom', ((.34, 0), (L, 0)), 0), ('bottom', ((1.14, 0), (1.14, .42)), 1), ('bottom', ((2.62, 0), (2.62, .56)), 1), ('bottom', ((3.74, 0), (3.74, .56)), 1)],
            rivets=[rows(.12), rows(-.14), rows(-.25), rows(-.56), rows(-.70), ('top', ((.05, .34), (1.10, .34))), ('top', ((.05, .47), (1.10, .47))), ('top', ((.05, .12), (.80, .12))), ('bottom', ((.05, .18), (1.12, .18))), ('bottom', ((.05, .35), (1.12, .38)))])
    def chord(p):
        """Share of the net of the skin's point nearest to a point in space, on the side or the shoulder."""
        V_ = np.linspace(b.joints[1], b.joints[3], 400); q = np.array([b.at(p[0], v) for v in V_]); return p[0]/L, V_[np.linalg.norm(q-p, axis=1).argmin()]/b.W
    for p in side:                                      # corners from the side view; the edges between them are straight in space, as a real pane's are
        c = [np.array(b.at(*b.find('side', q))) for q in p]; b.windows.append(('net', [chord(a+(e-a)*i/5) for a, e in zip(c, c[1:]+c[:1]) for i in range(5)], .012, 'glass'))
    n = [sum(NS[:4])+i for i in range(NS[4]+1)]; r = round(CAP/L*(R-1)); arch = [tuple(b.P[r, i]) for i in n]; arch = even(arch, 16)
    # behind the last hoop: the sliding hoops of clear panes, shut, down to the deck
    z = float(b.at(DECK, b.W)[2]); at = lambda t, x, k: [(x, p[1], arch[0][2]*(1-t)+z*t+(p[2]-arch[0][2])*k) for p in arch]
    cap = net('cap', [arch, at(.3, 3.17, .985), at(.65, 3.255, .60), at(1, DECK, 0)], 5, 7, windows=[('net', (a, c, d, e), .012, 'glass') for a, c, d, e in (((.46, .20), (.46, .57), (.92, .57), (.92, .20)), ((.46, .62), (.46, 1.05), (.92, 1.05), (.92, .62)), ((.05, .12), (.05, .57), (.36, .57), (.36, .12)), ((.05, .62), (.05, 1.05), (.36, 1.05), (.36, .62)))])
    e, d = b.joints[3]/b.W, .01/b.W; r1 = lambda x: x/L; b.windows.append(('net', ((r1(CAP-.01), e-d), (r1(DECK+.01), e-d), (r1(DECK+.01), 1.05), (r1(CAP-.01), 1.05)), 0, 'opening'))
    foot = [tuple(float(c) for c in b.at(*b.find('top', (FOOT+.004, y)))) for y in (0, .16, .32, .47, .60)]; crest = [(x, 0) for x in (1.73, 2.05, 2.6, CAP)]
    pts = lambda X, lo: [tuple(b.at(x, v)) for x in X for v in np.linspace(b.joints[1], b.W, 24) if b.at(x, v)[2] > lo]
    hulls = [pts((FOOT, BROW, 1.73, 2.05), .58), pts((2.05, 2.6, CAP), .58)+[(DECK, .47, z), (DECK, .70, .6)], [(x, y, u) for x in (DECK, L) for y, u in ((.73, .58), (.73, .98), (.645, z-.05), (.49, float(b.at(x, b.W)[2])))]]
    top = float(b.at(L, b.W)[2]); return dict(L=L, body=b, patches=[cap], sill=None, foot=foot, top=None, rear=[(.02, top), (0, top)], node=.245, front=0., dome=None, hulls=hulls, spots=[('gunner', 3.82, float(b.at(3.82, b.W)[2]), (0, 1), 1)])

def furnish(s):
    """Furniture; returns the seats: (name, eyes (x, side, up), looks aft?). As many as the real crew of this piece."""
    from big_cockpits import S, office, V
    b = s.off; xp = 1.27; fl = .10; ex, ey, ez = 1.93, .35, .98; top = lambda t: (.60*t, .815-.20*abs(t)**2.2); wl = .95
    skin = lambda x, lo: [(max(0, y-.024), z-.024) for y, z in (tuple(s.body.at(x, v)[1:]) for v in np.linspace(s.body.joints[2], s.body.W, 40)) if z > lo+.03]
    s.floor(wl+.01, L-.03, fl, 'wood', 9); s.wall(wl, fl-.10, .45, top=skin(wl, .45)); s.coaming(xp, top)
    # the panel: a half for each pilot, the three engines' instruments in the middle, throttles below them
    p = [(.66, .34), (.66, .50)]+[top(t) for t in (1, .8, .6, .4, .2, 0)]; b.sheet(S('crackle'), [(xp, y, z) for y, z in p+[(-y, z) for y, z in p[::-1] if y]], (1, 0, 0)); b.sheet(S('dark'), [(xp-.02, y, z) for y, z in p+[(-y, z) for y, z in p[::-1] if y]], (-1, 0, 0))
    for m in (1, -1):
        for n, y, z, r in (('airspeed', .245, .69, .046), ('horizon', .355, .67, .050), ('altimeter', .465, .64, .046), ('climb', .245, .575, .044), ('turn', .355, .555, .044), ('compass', .465, .53, .046), ('clock', .245, .465, .036), ('oxygen', .355, .445, .036), ('volts', .465, .425, .036)): s.dial(n, xp+.002, m*y, z, r)
        s.card('switches', xp+.004, min(m*.535, m*.64), max(m*.535, m*.64), .38, .48)
        s.yoke(1.60, m*ey, .56, fl, .05); s.seat(ex, m*ey, ez, 'green', w=.21, high=.60, floor=fl)
        for y in (-.12, .12): b.block(S('steel'), 1.33, 1.36, m*ey+y-.05, m*ey+y+.05, fl+.07, fl+.22, lean=-.03)
        b.tube(S('steel'), [(1.35, m*ey-.18, fl+.12), (1.35, m*ey+.18, fl+.12)], .012, 6)
    b.block(S('crackle'), xp+.001, xp+.014, -.185, .185, .30, .785, skip='f')
    for j, n in enumerate(('rpm', 'boost', 'oilpress', 'temp')): [s.dial(n, xp+.015, (i-1)*.112, .725-.105*j, .043) for i in range(3)]
    b.block(S('black'), xp-.01, 1.46, -.185, .185, fl, .30, lean=-.02); s.levers(1.41, 0, .30, ('black',)*3, .095, .13); s.levers(1.35, .0, .30, ('red',)*3, .095, .08); s.card('switches', 1.452, -.16, .16, .16, .26)
    a = [2*math.pi*i/16 for i in range(16)]; w = s.fit(1.5, 1.8, .25, .45); b.tube(S('black'), [(1.56+.09*math.cos(t), -w+.03, .36+.09*math.sin(t)) for t in a], .010, 6, loop=True); b.tube(S('steel'), [(1.47, -w+.03, .36), (1.65, -w+.03, .36)], .008, 5)      # trim wheel on the left wall
    # frame behind the pilots, open in the middle
    for m in (1, -1): q = [(max(.20, y), z) for y, z in skin(2.33, .20)]; b.tube(S('green'), [(2.33, m*(s.wide(2.33, fl+.02)-.01), fl+.02)]+[(2.33, m*max(.0, y-.012), z-.008) for y, z in skin(2.33, .20)[::4]], .020, 6)
    # engineer on the left, radio operator on the right
    qx, qz = 2.86, .96; [s.seat(qx, m*.35, qz, 'green', w=.19, high=.40, floor=fl) for m in (1, -1)]
    w = s.fit(2.40, 2.58, .20, .85, -1); b.block(S('crackle'), 2.40, 2.45, -w, -.16, .42, .84); [s.dial(n, 2.451, -.61+.125*(i % 4), .77-.115*(i//4), .046) for i, n in enumerate(('rpm', 'rpm', 'rpm', 'fuel', 'temp', 'temp', 'temp', 'fuel', 'oilpress', 'oilpress', 'oilpress', 'clock'))]; b.block(S('steel'), 2.41, 2.45, -w, -w+.04, fl, .42); b.block(S('steel'), 2.41, 2.45, -.20, -.16, fl, .42)
    b.block(S('wood'), 2.38, 2.62, .14, w, .38, .41); b.block(S('steel'), 2.40, 2.43, .16, .19, fl, .38); b.block(S('black'), 2.37, 2.52, .16, .42, .41, .60); b.block(S('black'), 2.37, 2.52, .44, w-.01, .41, .56); b.block(S('green'), 2.37, 2.52, .17, w-.02, .61, .76)
    s.card('switches', 2.522, .18, .40, .44, .58); s.card('switches', 2.522, .46, w-.03, .43, .56); [s.dial(n, 2.521, .25+.14*i, .69, .038) for i, n in enumerate(('volts', 'clock', 'compass'))]; b.tube(S('black'), [(2.59, .30, .41), (2.59, .30, .43)], .025, 10)
    # behind them: step below the gunner's hatch, ammunition, oxygen; the end is closed with a door
    b.block(S('wood'), 3.42, 3.82, -.24, .24, .36, .39); [b.block(S('steel'), x, x+.03, y-.015, y+.015, fl, .36) for x in (3.43, 3.78) for y in (-.21, .21)]
    w = s.fit(3.30, 3.70, .12, .5); [b.block(S('green'), 3.30+.24*i, 3.51+.24*i, w-.20, w, fl, fl+.26) for i in range(3)]; [b.tube(S('yellow'), [(3.36+.17*i, -w+.09, fl), (3.36+.17*i, -w+.09, .72)], .065, 10) for i in range(3)]
    s.wall(L-.03, fl-.10, .98, False, top=skin(L-.03, .98)); b.block(S('green'), L-.055, L-.031, -.33, .33, fl+.02, 1.18, skip='k'); b.block(S('dark'), L-.060, L-.054, -.28, .28, fl+.08, 1.12, skip='k'); b.tube(S('steel'), [(L-.07, .22, .58), (L-.07, .22, .72)], .010, 6)
    return [('Pilot', (ex, -ey, ez), False), ('CoPilot', (ex, ey, ez), False), ('FlightEngineer', (qx, -.35, qz), False), ('RadioOperator', (qx, .35, qz), False)]

def outside(s, P):
    """What stands on the outside besides the skin and frames; P(name) is a plain material of the cockpit's own picture."""
    fr = s.fr; b = s.body
    # the generator with its little propeller on the right side
    y = float(b.at(2.2, b.find('side', (2.2, .40))[1])[1]); c, z = y+.135, .40; prof = ((2.04, .012), (2.07, .045), (2.14, .062), (2.38, .062), (2.50, .040), (2.56, .010)); n = 12
    ring = lambda x, r: [(x, c+r*math.cos(2*math.pi*i/n), z+r*math.sin(2*math.pi*i/n)) for i in range(n)]
    for (x0, r0), (x1, r1) in zip(prof, prof[1:]):
        A, B_ = ring(x0, r0), ring(x1, r1)
        for i in range(n): j = (i+1) % n; t = 2*math.pi*(i+.5)/n; fr.sheet(P('metal'), [A[i], B_[i], B_[j], A[j]], (0, math.cos(t), math.sin(t)))
    for x in (2.16, 2.32): fr.block(P('plain'), x, x+.05, y-.01, c-.04, z-.012, z+.012)
    for e in (1, -1): fr.block(P('metal'), 2.055, 2.063, c-.014, c+.014, min(z, z+e*.15), max(z, z+e*.15))
    # rim round the gunner's place on the deck: closed, the gun or a turret of the mod goes there
    cx, r = 3.82, .41; up = lambda x: float(b.at(x, b.W)[2]); fr.tube(P('plain'), [(cx+r*math.cos(t), r*math.sin(t), up(cx+r*math.cos(t))+.002) for t in np.linspace(0, 2*math.pi, 33)[:-1]], .010, 6, loop=True)
    u = b.find('top', (1.97, 0)); o, k = b.at(*u), b.normal(*u); k = np.array((k[0], 0, k[2]))/math.hypot(k[0], k[2]); e = np.array((k[2], 0, -k[0])); fr.sheet(P('dark'), [tuple(o+k*.004+e*.040*math.cos(a)+np.array((0, .028*math.sin(a), 0))) for a in np.linspace(0, 2*math.pi, 13)[:-1]], tuple(k))      # port of the fixed gun, without the gun

# what the .cfg needs; weight and cost are estimates. hatch = (x, up) of the way in on the left, lamps = (x, side, up, reach), wall = color of the lining
CREW = dict(title='Savoia-Marchetti SM.79 Cockpit', kg=900, cost=620, entry=4000, size='size2', hatch=(3.55, .55), lamps=((1.95, 0, 1.30, 1.7), (2.95, 0, 1.55, 1.8)),
  tags='sm79 sm.79 sm-79 savoia marchetti sparviero alfa romeo trimotor three engine medium bomber torpedo italian regia aeronautica hunchback cockpit nose canopy pilot command',
  text="The front of the SM.79 Sparviero, the three-engined bomber with the hump. The third engine goes on the flat firewall in front; press Match there to bend its cowl to the fuselage. Two pilots sit side by side behind the slanted windscreen, with the flight engineer and the radio operator behind them under the hump. The gunner's place on the deck behind it is left empty, with an attach point for a gun or turret. The rear end is the real fuselage.", crew='Room for four kerbals: two pilots, flight engineer and radio operator.', wall=(120, 130, 112))
