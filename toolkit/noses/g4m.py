"""Mitsubishi G4M2: shape off the drawing, furniture and data. Loaded by big_shapes.py and big_cockpits.py; see toolkit/README.md, Medium and heavy cockpits."""
from big_shapes import *

# ---- Mitsubishi G4M2. Four Russian sheets with sections. Their scale bars give 95 points a metre, but the whole aircraft, 19.63 m long, then comes out 5 % short, so its length sets the scale: 88.8. Reference line = through the tip of the nose. The nose gun is left off: a closed cap with an attach point stands in its place
S = 88.8
px = lambda X, Y: ((X-248)/S, (1222-Y)/S)                # a point of the lower side view of sheet 1
def shape():
    L = 5.676; T = {}; at = lambda *q: [px(X, Y) for X, Y in zip(q[::2], q[1::2])]; cap = [(0, 0), (.006, .105), (.025, .125)]
    T['top'] = cap+at(254, 1210, 260, 1204, 275, 1190, 300, 1171, 309, 1165, 312, 1163.5, 324, 1161, 350, 1151, 370, 1144.5, 400, 1136, 425, 1132, 450, 1129, 490, 1124.5, 555, 1120, 650, 1113, 752.01, 1110)
    T['bot'] = [(x, -z) for x, z in cap]+at(254, 1236, 260, 1243, 275, 1256, 300, 1271, 309, 1274.5, 312, 1275, 324, 1274, 350, 1285, 370, 1294, 400, 1301, 425, 1305, 450, 1308, 490, 1311, 540, 1315, 575, 1323, 650, 1329, 752.01, 1332)
    T['half'] = cap+[((X-248)/S, h/S) for X, h in ((254, 13), (260, 19), (275, 33), (300, 47.5), (309, 51.5), (312, 52.5), (324, 54.5), (350, 61), (370, 65.5), (400, 71), (425, 74.5), (450, 77), (490, 80), (555, 82.5), (650, 85.5), (752.01, 87.5))]
    f = {c: PchipInterpolator(*np.array(T[c]).T) for c in ('bot', 'half')}; X = [x for x, _ in T['half']]; w = PchipInterpolator((0, .3, .7, 2.7, L+.01), (0, .03, .05, .05, .03)); T['wide'] = [(x, float(w(x))) for x in X]
    lobe = PchipInterpolator((0, 3.0, 4.2, L+.01), (0, 0, 1, 1)); T['cs'] = [(x, float(f['half'](x)*(.6+.09*lobe(x)))) for x in X]; T['cu'] = [(x, float(w(x)-(w(x)-f['bot'](x))*(.8-.155*lobe(x)))) for x in X]      # behind the wing's front the belly is a lobe of its own, as in section V
    T['flat'] = ((0, 0), (L, 0)); T['n'] = ((0, 2), (2.0, 2), (2.7, 2.1), (3.6, 2.04), (L, 2.04)); T['crease'] = 0
    b = body(T, L, [0, .006, .025, .068, .10, .16, .24, .33, .37, .46, .56, .67, .72, .86, .90, 1.02, 1.16, 1.36, 1.56, 1.78, 2.0, 2.25, 2.5, 2.72, 2.9, 3.1, 3.4, 3.8, 4.2, 4.6, 5.0, 5.35, L], 5, 19, R=341)
    # ribs of the glass: each runs along v(x) and keeps its width in metres; a pane lies between two of them
    def angle(deg):                                      # degrees above the horizon, seen from ahead
        def v(x): k = np.linspace(0, b.W, 300); r = np.array([b.at(x, q) for q in k]); a = np.degrees(np.arctan2(r[:, 2]-float(w(x)), np.maximum(r[:, 1], 1e-6))); return float(np.interp(deg, a, k))
        return v
    sideways = lambda *q: (lambda c: lambda x: b.find('side', (x, float(np.interp(x, *c))))[1])(np.array(at(*q)).T); out = lambda *q: (lambda c: lambda x: b.find('top', (x, float(c(x))))[1])(PchipInterpolator(q[::2], q[1::2]))
    def pane(x0, x1, lo, hi, e=.019, n=7):
        xs = np.linspace(x0, x1, n); g = lambda v, m, x: (x/b.U, (v(x)+m*e)/b.W) if v else (x/b.U, -.05 if m > 0 else 1.05); return ('net', [g(lo, 1, x) for x in xs]+[g(hi, -1, x) for x in xs[::-1]], 0, 'glass')
    up, low = angle(15), angle(-42); oval = out(.10, .075, .13, .105, .2, .175, .30, .23, .45, .25, .67, .225); x0, x1, m0, m1 = .10, .662, .330, .366
    cone = [pane(x0, x1, oval, None, n=15), pane(.155, x1, up, oval, n=14), pane(x0, m0, low, up), pane(m1, x1, low, up), pane(x0, m0, None, low), pane(m1, x1, None, low)]
    rows = [None, out(.8, .29, 2.05, .33), sideways(320, 1173, 352, 1167, 385, 1160, 428, 1154), sideways(320, 1196, 352, 1194, 385, 1191, 428, 1189), sideways(320, 1223.5, 428, 1223.5), sideways(320, 1253, 350, 1254, 428, 1255)]; mid = lambda x: b.W-.004
    cols = [((a-248)/S, (c-248)/S) for a, c in ((326, 350.5), (354.5, 385), (389, 424))]; house = [pane(a, c, lo, hi or mid) for a, c in cols for hi, lo in zip(rows, rows[1:])]
    belly = ('bottom', [(.905, 0), (.905, .19), (1.20, .215), (1.33, .185), (1.41, .10), (1.435, 0)], 0, 'glass')
    line = lambda n, *q: ('side', curve([c for p in at(*q) for c in p]), n); post = lambda X, a, c, n=2: ('side', at(X, a, X, c), n); ring = [(1.77+.09*math.cos(t), .47+.09*math.sin(t)) for t in np.linspace(0, 2*math.pi, 17)]
    b.windows = [*cone, *house, belly]
    b.lines = [post(310, 1168, 1272), post(324.5, 1164, 1271), post(428, 1134, 1303), post(518, 1168, 1311), post(590, 1158, 1322), post(662, 1158, 1327),
               line(1, 428, 1150, 493, 1144), line(1, 428, 1171, 493, 1166, 560, 1161, 650, 1155, 751, 1145), line(1, 428, 1198, 751, 1183), line(1, 428, 1223, 751, 1241), line(1, 326, 1259, 428, 1260),
               ('top', ((2.03, .18), (2.76, .17)), 1), ('top', ((2.03, .45), (2.80, .49)), 1), ('bottom', curve((.87, .20, 1.45, .29, 2.3, .345, 3.1, .37)), 1), ('bottom', curve((.87, .46, 1.45, .58, 2.3, .675, 3.6, .74, 4.6, .755, L, .755)), 1), ('bottom', ring, 0), ('bottom', [(3.03+1.0*(1-math.cos(t)), .76*math.sin(t)) for t in np.linspace(0, math.pi/2, 12)], 1), ('bottom', ((4.03, 0), (4.03, .70)), 1), ('bottom', ((4.03, .004), (L, .004)), 0)]
    b.rivets = [post(X, a, c)[:2] for X, a, c in ((450, 1140, 1300), (472, 1140, 1302), (495, 1145, 1303), (542, 1160, 1306), (566, 1160, 1312), (615, 1160, 1318), (638, 1158, 1320), (686, 1156, 1322), (710, 1156, 1322), (734, 1156, 1322))]
    # canopy: a windscreen in a V, corner panes, a fourth pane that ends in a point, and four bays of side windows and roof hatches
    skin = lambda x, y: tuple(float(q) for q in b.at(*b.find('top', (x, y)))); SILL = .80; sl = lambda x: tuple(float(q) for q in b.at(*b.find('side', (x, SILL)))); xh = 3.457; A = sl(xh)
    foot = [skin(2.748, 0), skin(2.98, .50), skin(3.13, .655), A]
    def hoop(x, rail, top): a = sl(x); return [a, tuple((np.array(a)+(x, *rail))/2), (x, *rail)]+[(x, y, z) for y, z in top]
    H = [hoop(xh, (.605, 1.245), ((.565, 1.315), (.45, 1.395), (.245, 1.455), (0, 1.475))), hoop(4.01, (.632, 1.295), ((.592, 1.372), (.47, 1.448), (.255, 1.503), (0, 1.52))), hoop(4.56, (.645, 1.325), ((.603, 1.402), (.478, 1.475), (.26, 1.528), (0, 1.543))), hoop(5.11, (.645, 1.335), ((.603, 1.412), (.478, 1.483), (.26, 1.535), (0, 1.55))), hoop(L, (.640, 1.33), ((.598, 1.407), (.474, 1.478), (.258, 1.53), (0, 1.545)))]
    share = lambda rows: [float(v) for v in (lambda c: c/c[-1])(np.mean([np.r_[0, np.cumsum(np.linalg.norm(np.diff(np.array(h, float), axis=0), axis=1))] for h in rows], axis=0))]
    h = share(H); bays = [((a-248)/S, (c-248)/S) for a, c in ((558.5, 602), (606, 651.5), (656, 699), (703, 747.5))]; hood = net('hood', H, 7, [0, h[1], h[2], h[3], h[4], (h[4]+h[5])/2, h[5], (h[5]+1)/2, 1]); g = .020/hood.W; X = hood.P[:, 0, 0]; u = lambda x: float(np.interp(x, X, np.linspace(0, 1, len(X)))); half = h[4]+(h[5]-h[4])*.62
    hood.windows = [('net', rect(u(a), u(c), lo, hi), 0, 'glass') for a, c in bays for lo, hi in ((.055/hood.W, h[2]-g), (h[2]+g, h[3]+.6*(h[4]-h[3])-g), (h[3]+.6*(h[4]-h[3])+g, half+.3*(1-half)-g), (half+.3*(1-half)+g, 1-2.4*g))]
    hood.lines = [('net', ((u(bays[1][1]+.025), h[2]+g*.6), (u(bays[1][1]+.025), 1)), 1)]
    bar = [(3.03, 0, 1.335), (3.21, .36, 1.275), (3.36, .515, 1.25), H[0][2]]; k = share([foot, bar]); q = lambda a, c, lo=.09, hi=.92: ('net', ((lo, a+.022), (hi, a+.022), (hi, c-.022), (lo, c-.022)), .015, 'glass')
    screen = net('screen', [foot, bar], 5, [0, k[1]/3, k[1]*2/3, k[1], (k[1]+k[2])/2, k[2], (k[2]+1)/2, 1], windows=[q(0, k[1]), q(k[1], k[2]), q(k[2], 1)])
    crown = [H[0][7-i] for i in range(1, 6)] if len(H[0]) > 7 else H[0][:1:-1]; low_ = [bar[0], tuple((np.array(bar[0])+bar[1])/2), *bar[1:]]; r = share([low_, crown]); brow = net('brow', [low_, crown], 4, r, windows=[('net', ((.14, .035), (.14, .80), (.86, .80), (.86, .035)), .015, 'glass')])
    stand(b, screen, 'top', True); stand(b, hood, 'side')
    edge = [(float(p[0]), float(p[1])) for p in screen.P[0, ::3]]+[sl(x)[:2] for x in np.linspace(xh+.1, L-.002, 14)]      # the skin opens exactly along the windscreen's foot
    op = [b.find('top', p) for p in edge]; op = [(p/b.U, q/b.W) for p, q in op]; b.windows += [('net', [(op[0][0], 1.1), *op, (1.05, op[-1][1]), (1.05, 1.1)], 0, 'opening')]
    return dict(L=L, body=b, patches=[screen, brow, hood], sill=edge, foot=[skin(*p) for p in even([q[:2] for q in foot[:3]], 6)]+[A], rear=[tuple(p) for p in hood.P[-1, :, 1:]], node=0., dome=None, cut=2.0, spots=[('nose', -.008, 0, (-1, 0), 0)])


def furnish(s):
    """Furniture; returns the seats: (name, eyes (x, side, up), looks aft?). As many as the real crew of this piece."""
    from big_cockpits import S, office, V
    b = s.off; xp = 3.24; fl = -.17; ex, ey, ez = 3.90, .33, 1.02; wl = 3.10; top = lambda t: (.62*t, .955-.155*t**2.2)
    s.floor(wl+.01, 5.65, fl, n=7); s.wall(wl, -1.03, fl); s.coaming(xp, top)
    p = [(.70, .36), (.69, .66)]+[top(t) for t in (1, .8, .6, .4, .2, 0)]; b.sheet(S('crackle'), [(xp, y, z) for y, z in p+[(-y, z) for y, z in p[::-1] if y]], (1, 0, 0))
    for m in (1, -1):
        for i, n in enumerate(('airspeed', 'horizon', 'climb', 'altimeter', 'compass', 'turn')): s.dial(n, xp+.002, m*.36+(i % 3-1)*.108, .765-(i//3)*.112, .046)
        for i, n in enumerate(('clock', 'oxygen', 'volts')): s.dial(n, xp+.002, m*.36+(i-1)*.10, .535, .036)
        for i, (a, c) in enumerate((('rpm', 'boost'), ('oilpress', 'temp'), ('fuel', 'temp'))): s.dial(a, xp+.002, m*.045, .865-.095*i, .038); s.dial(c, xp+.002, m*.135, .855-.095*i, .038)
        s.yoke(3.52, m*ey, .58, fl); s.seat(ex, m*ey, ez, 'green', floor=fl)
        for y in (ey-.12, ey+.12): b.block(S('steel'), 3.28, 3.31, m*y-.05, m*y+.05, fl+.09, fl+.25, lean=-.03); b.tube(S('steel'), [(3.28, m*y, fl), (3.28, m*y, fl+.11)], .012, 6)
        w = s.fit(3.55, 4.05, .28, .52); b.block(S('black'), 3.55, 4.05, *sorted((m*w, m*(w-.10))), .28, .52); s.levers(3.72, m*(w-.05), .52, ('red', 'black'), .035, .09)
    # pedestal between the pilots: throttles, propellers, mixtures; torpedo sight bar on the coaming
    b.block(S('black'), xp+.01, 3.64, -.10, .10, fl, .44, lean=-.02); b.block(S('crackle'), xp, 3.62, -.10, .10, .44, .55, lean=-.08); s.card('switches', xp+.006, -.10, .10, .575, .635)
    s.levers(3.42, -.045, .54, ('black',)*2, .040, .14); s.levers(3.42, .050, .54, ('yellow',)*2, .040, .11); s.levers(3.54, 0, .52, ('red',)*2, .050, .09); b.tube(S('black'), [(3.66, -.015, .20), (3.66, .015, .20)], .085, 14)
    b.tube(S('steel'), [(3.20, -.44, .97), (3.20, .44, .97)], .009, 6); [b.tube(S('steel'), [(3.20, y, .90), (3.20, y, .975)], .008, 6) for y in (-.33, 0, .33)]
    # behind them: the commander on the right, the box with the intercom and a folding map board on the left
    s.seat(5.02, ey, ez, 'green', floor=fl, high=.50); w = s.fit(4.45, 4.95, .10, .62); b.block(S('crackle'), 4.45, 4.62, -w, -.16, fl, .62); s.dial('compass', 4.622, -.34, .47, .055); [b.tube(S(c), [(4.62, -w+.12+.10*i, .30), (4.645, -w+.12+.10*i, .30)], .026, 8) for i, c in enumerate(('red', 'yellow', 'brass', 'black'))]
    w = s.fit(4.66, 5.20, .36, .40); b.block(S('wood'), 4.66, 5.20, -w, -.16, .36, .39); b.face([b.at(x, y, .394) for x, y in ((4.71, -w+.06), (4.71, -.21), (5.15, -.21), (5.15, -w+.06))], [office('card', *q) for q in ((.05, .2), (.05, .8), (.95, .8), (.95, .2))], V((0, -1, 0))); [b.tube(S('steel'), [(5.15, y, .36), (5.15, y, fl)], .014, 6) for y in (-.20, -w+.10)]
    w = s.fit(5.32, 5.60, fl, .45); [b.tube(S('yellow'), [(5.40+.14*i, -w+.10, fl), (5.40+.14*i, -w+.10, .42)], .06, 10) for i in range(2)]
    r = [(max(0, y-.014), z-.014) for y, z in s.q['rear']]; s.wall(s.L-.012, -1.18, .80, False, top=r); b.block(S('green'), s.L-.044, s.L-.014, -.33, .33, fl+.02, 1.30, skip='k'); b.block(S('dark'), s.L-.050, s.L-.043, -.28, .28, fl+.08, 1.24, skip='k'); b.tube(S('steel'), [(s.L-.060, .22, .48), (s.L-.060, .22, .63)], .010, 6)
    # nose: navigator and bomb aimer behind the sight, which looks down through the pane in the belly
    f2 = -.66; s.floor(1.50, wl, f2, 'wood', 6); s.seat(1.86, 0, .28, 'green', w=.20, high=.42, floor=f2)
    for m in (1, -1): b.tube(S('steel'), [(1.17, m*.27, -.64), (1.17, m*.27, -.42)], .014, 6)
    b.tube(S('steel'), [(1.17, -.27, -.42), (1.17, .27, -.42)], .014, 6); b.tube(S('black'), [(1.17, 0, -.60), (1.17, 0, -.08)], .050, 12); b.block(S('crackle'), 1.09, 1.25, -.08, .08, -.40, -.24); b.tube(S('black'), [(1.17, 0, -.09), (1.24, 0, -.02)], .034, 10); b.tube(S('brass'), [(1.17, .08, -.32), (1.17, .13, -.32)], .035, 10)
    w = s.fit(1.45, 1.80, -.58, -.38); b.block(S('crackle'), 1.45, 1.80, -w, -w+.14, -.58, -.38); s.levers(1.60, -w+.09, -.38, ('red', 'black'), tall=.08); [s.dial(n, 1.804, -w+.07, z, .034) for n, z in (('altimeter', -.43), ('airspeed', -.52))]
    w = s.fit(2.10, 2.75, -.28, -.24); b.block(S('wood'), 2.10, 2.75, -w, -w+.42, -.28, -.25); b.tube(S('steel'), [(2.70, -w+.38, -.28), (2.70, -w+.38, f2)], .014, 6); b.face([b.at(x, y, -.246) for x, y in ((2.16, -w+.06), (2.16, -w+.37), (2.70, -w+.37), (2.70, -w+.06))], [office('card', *q) for q in ((.05, .2), (.05, .8), (.95, .8), (.95, .2))], V((0, -1, 0)))
    for x in (2.05, 2.45): w = s.fit(x, x+.32, f2, -.36); b.block(S('green'), x, x+.32, w-.22, w, f2, -.36)
    return [('Pilot', (ex, ey, ez), False), ('CoPilot', (ex, -ey, ez), False), ('Commander', (5.02, ey, ez), False), ('Navigator', (1.86, 0, .28), False)]


def outside(s, P):
    """What stands on the outside besides the skin and frames; P(name) is a plain material of the cockpit's own picture."""
    b = s.body; s.fr.tube(P('metal'), [(-.006, 0, 0), (.02, 0, 0)], .075, 14)                                                  # the closed gun socket in the tip
    T = np.linspace(0, 2*math.pi, 21); at = lambda x, y: (lambda p: (p[0], p[1]*(1 if y >= 0 else -1), p[2]))(b.at(*b.find('bottom', (x, abs(y))))); s.fr.tube(P('metal'), [at(.349+.055*math.cos(t), .055*math.sin(t)) for t in T], .010, 6)      # ring in the lowest pane
    x, z = px(369, 1222); s.fr.tube(P('metal'), [tuple(b.at(*b.find('side', (x+.05*math.cos(t), z+.05*math.sin(t))))) for t in T], .010, 6); q = [tuple(b.at(*b.find('side', (x+.05*math.cos(t), z+.05*math.sin(t))))) for t in T]; s.fr.tube(P('metal'), [(a, -c, d) for a, c, d in q], .010, 6)      # gun sockets in the side panes
    a, c, d = b.at(*b.find('side', (2.93, -.80))); s.fr.tube(P('metal'), [(a, .01-c, d+.01), (a, -c-.03, d-.20), (a-.27, -c-.03, d-.20)], .011, 6)                              # pitot head under the left side

# what the .cfg needs; weight and cost are estimates. hatch = (x, up) of the way in on the left, lamps = (x, side, up, reach), wall = color of the lining
CREW = dict(title='Mitsubishi G4M Cockpit', kg=1050, cost=720, entry=4700, size='size2', hatch=(3.9, .30), lamps=((3.9, 0, 1.36, 1.8), (5.0, 0, 1.38, 1.7), (1.8, 0, .60, 1.8)),
  tags='g4m g4m2 betty hamaki mitsubishi kasei medium bomber japanese navy ijn rikko cockpit nose canopy pilot command',
  text="The nose of the later G4M, the Japanese Navy's long-range bomber: a glazed cone, a band of windows round the navigator's room and the long greenhouse over the flight deck, ending where the fuselage and its hump run on to the wing. As in the real aircraft the first pilot sits on the right. The nose gun is left off; its socket in the tip is closed and has an attach point for a gun of the mod.", crew='Room for four kerbals: two pilots, the commander behind them, and the navigator, who also aims the bombs, in the nose.', wall=(86, 104, 78))
