"""Avro Lancaster B.I / B.III: shape off the drawing, furniture and data. Loaded by big_shapes.py and big_cockpits.py; see toolkit/README.md, Medium and heavy cockpits."""
from big_shapes import *

# ---- Avro Lancaster. A. Granger's 1:72 sheet 1, 54.5 points a metre by its own scale bar, traced on the side view enlarged five times (272.5 a metre); reference line = the datum, which runs through the centre of the bomb aimer's blister. The front turret's cupola is there, its guns are not
S5 = 272.5
px = lambda X, Y: ((X-62)/S5, (622-Y)/S5)                # a point of the enlarged side view
def again(p): p.__init__(p.name, p.P, p.U, p.W, p.us, p.vs, p.windows, p.lines, p.crease, p.rivets); return p      # new normals after the net was bent
def shape():
    L = 6.334; T = {}; R0 = .49; FLAT = .437              # blister: half a ball of radius R0; FLAT = distance of the flat aiming pane from its centre
    ball = [0, .012, .03, .06, .11, .18, .27, .37, .43]; r = lambda x: math.sqrt(R0**2-(R0-x)**2)
    T['top'] = [(x, r(x)) for x in ball]+[(.49, .495), (.54, .55), (.62, .575), (1.0, .57), (1.385, .55), (1.435, 1.345), (1.5, 1.35), (1.864, 1.37), (2.05, 1.395), (2.238, 1.431), (3, 1.455), (4.1, 1.49), (5.0, 1.525), (5.6, 1.545), (L, 1.556)]
    T['bot'] = [(x, -r(x)) for x in ball]+[(.49, -.495), (.73, -.63), (1.083, -.745), (1.45, -.82), (1.864, -.862), (2.238, -.878), (2.82, -.92), (4.69, -1.04), (L, -1.13)]
    T['half'] = [(x, r(x)) for x in ball]+[(.49, .50), (.75, .625), (1.083, .735), (1.45, .82), (1.864, .862), (2.238, .883), (2.8, .885), (L, .885)]
    T['wide'] = ((0, 0), (L, 0)); T['cs'] = [(x, .6*r(x)) for x in ball]+[(.49, .30), (1.083, .45), (1.45, .51), (1.864, .60), (2.238, .745), (3.0, .77), (L, .775)]; T['cu'] = [(x, -.8*r(x)) for x in ball]+[(.49, -.40), (1.083, -.595), (1.45, -.675), (1.864, -.68), (2.238, -.68), (3.0, -.70), (L, -.90)]
    T['flat'] = ((0, 0), (L, 0)); T['n'] = ((0, 2), (.49, 2), (.75, 3), (1.385, 3), (1.435, 2.4), (1.864, 2.5), (2.238, 2.6), (2.7, 3.15), (4.1, 3.2), (5.0, 3.5), (5.6, 3.3), (L, 2.7)); T['crease'] = .02
    line = lambda n, *q: ('side', curve([c for i in range(0, len(q), 2) for c in px(q[i], q[i+1])]), n); post = lambda X, a, c, n=2: ('side', (px(X, a), px(X, c)), n)
    b = body(T, L, [0, .0132, .0264, .0396, .066, .106, .16, .22, .30, .38, .47, .56, .68, .82, .98, 1.14, 1.28, 1.375, 1.40, 1.42, 1.445, 1.65, 1.864, 2.05, 2.238, 2.6, 3.1, 3.6, 4.13, 4.6, 5.0, 5.4, 5.8, 6.05, L], 5, 15, R=481,
        windows=[('side', rect(.545, .72, -.01, .235), .035, 'glass'), ('side', rect(4.61, 4.93, .83, .955), .055, 'glass'), ('side', rect(5.485, 5.875, .825, 1.115), .045, 'glass')],
        lines=[line(1, 465, 289, 672, 264), line(1, 465, 337, 672, 318), line(1, 465, 403, 672, 403), line(1, 465, 488, 672, 503), line(1, 197, 547, 672, 547), line(1, 197, 634, 672, 637), line(1, 197, 672, 400, 705, 550, 717, 672, 717),
               line(1, 672, 348, 1550, 359), line(1, 1670, 361, 1788, 363), line(1, 672, 442, 1788, 452), line(1, 672, 518, 1788, 529), line(1, 672, 602, 1788, 616), line(1, 672, 662, 1788, 678), line(1, 690, 762, 1788, 769), line(1, 1310, 278, 1788, 285),
               post(195, 495, 760, 1), post(465, 262, 840), post(550, 720, 850, 1), post(672, 235, 855), post(690, 764, 860, 0), post(1178, 335, 760, 1), ('side', (px(370, 512), px(385, 495), px(452, 495), px(452, 533), px(388, 533), px(370, 512)), 0),
               ('bottom', ((.75, .315), (1.72, .315), (1.72, 0)), 1), ('bottom', ((.75, .315), (.75, 0)), 1), ('bottom', [(2.02+.14*math.cos(t), .45+.14*math.sin(t)) for t in np.linspace(0, 2*math.pi, 17)], 0)],
        rivets=[post(X, a, c, 0)[:2] for X, a, c in ((262, 500, 780), (357, 480, 815), (570, 255, 850), (800, 330, 760), (945, 330, 760), (1060, 330, 760), (1300, 285, 760), (1430, 245, 760), (1540, 215, 760), (1700, 205, 760))])
    # the blister: a clear ball with a flat pane for the bomb sight, cut by a plane that leans 45 degrees
    n = np.array((-1, 0, -1))/math.sqrt(2); C = np.array((R0, 0, 0)); phi = math.acos(FLAT/R0); vs = np.linspace(0, b.W, 400)
    def oval(a):                                         # the circle on the ball at this angle round the pane's middle, in u, v
        o = []
        for t in np.linspace(0, math.pi, 17): p = C+R0*(n*math.cos(a)+math.sin(a)*(math.cos(t)*np.array((1, 0, -1))/math.sqrt(2)+math.sin(t)*np.array((0, 1, 0)))); row = np.array([b.at(max(p[0], .001), v) for v in vs]); o.append((max(p[0], .001), float(np.interp(math.atan2(p[1], -p[2]), np.arctan2(row[:, 1], -row[:, 2]), vs))))
        return Polygon([(o[0][0], -.05), *o, (o[-1][0], -.05)])
    rim, pane = oval(phi+.025), oval(phi-.025)
    D = b.P-C; k = D@n; out = (k > FLAT) & (b.P[..., 0] < R0); b.P[out] = (C+D*(FLAT/np.maximum(k, 1e-6))[..., None])[out]; again(b)
    half = lambda g: [(x/b.U, y/b.W) for x, y in list(g.exterior.coords)[:-1]]
    b.windows += [('net', half(box(-.01, -.03, .455, b.W+.03).difference(rim)), 0, 'glass'), ('net', half(pane), 0, 'glass')]
    skin = lambda x, y, z=None: tuple(float(q) for q in b.at(*(b.find('top', (x, y)) if z is None else b.find('side', (x, z)))))
    # front turret: level rings from its foot up to the crown, each from the middle of the front round to the arch behind it
    XR = 1.425; rows = []
    for x0, yr, z in ((.475, .68, .55), (.445, .655, .85), (.495, .60, 1.05), (.61, .47, 1.19), (.78, .27, 1.285), (.98, 0, 1.325)): rows.append([(XR-(XR-x0)*math.cos(a), yr*math.sin(a), z+(.012 if yr == 0 else 0)*math.sin(a)) for a in np.linspace(0, math.pi/2, 13)])
    ring = lambda k, a=0, e=math.pi/2: [(XR-.05-(XR-.05-.475)*k*math.cos(t), .68*k*math.sin(t)) for t in np.linspace(a, e, 12)]
    turret = net('turret', rows, 5, 8, smooth=True, windows=[('net', q, 0, 'glass') for q in [((.045, a), (.045, c), (.27, c), (.27, a)) for a, c in ((.02, .22), (.26, .52), (.56, .93))]+[((.315, a), (.315, c), (.60, c), (.60, a)) for a, c in ((.02, .22), (.26, .52), (.56, .93))]+[((.64, a), (.64, c), (.94, c), (.94, a)) for a, c in ((.03, .50), (.55, .93))]])
    b.windows.append(('top', [*ring(.93), (XR-.05, 0)], 0, 'opening'))
    # canopy: foot of the windscreen on the skin, hoops from the sill over the rail to the crown
    sill = [(2.67, 1.155), (2.85, 1.12), (4.09, 1.095), (4.17, 1.20), (4.54, 1.285), (5.02, 1.455), (5.42, 1.525)]; zs = lambda x: float(np.interp(x, *np.array(sill).T)); foot = [skin(2.195, 0), skin(2.341, .42), skin(2.506, .65), skin(2.67, 0, 1.155)]
    def hoop(x, rail, top):
        a = skin(x, 0, zs(x)); r_ = (min(rail[0], a[1]-.012), rail[1]); f = r_[0]/rail[0]; t = (r_[1]-a[2])/(1.65-1.155); return [a, (x, (a[1]+r_[0])/2+.012*t, (a[2]+r_[1])/2), (x, *r_)]+[(x, y*f, z) for y, z in top]
    H = [hoop(2.67, (.61, 1.65), ((.565, 1.745), (.46, 1.825), (.25, 1.873), (0, 1.888))), hoop(2.95, (.617, 1.652), ((.582, 1.76), (.485, 1.848), (.27, 1.905), (0, 1.925))), hoop(3.26, (.62, 1.652), ((.585, 1.77), (.50, 1.863), (.28, 1.925), (0, 1.945))), hoop(3.70, (.62, 1.65), ((.585, 1.76), (.50, 1.85), (.28, 1.915), (0, 1.935))),
         hoop(4.09, (.62, 1.645), ((.585, 1.745), (.50, 1.832), (.28, 1.897), (0, 1.917))), hoop(4.17, (.62, 1.645), ((.583, 1.743), (.497, 1.83), (.28, 1.894), (0, 1.914))), hoop(4.54, (.59, 1.635), ((.555, 1.73), (.47, 1.815), (.265, 1.877), (0, 1.897))), hoop(5.02, (.50, 1.61), ((.47, 1.70), (.39, 1.78), (.22, 1.835), (0, 1.85))), hoop(5.42, (.40, 1.585), ((.37, 1.665), (.30, 1.74), (.17, 1.79), (0, 1.805)))]
    share = lambda rows: [float(v) for v in (lambda c: c/c[-1])(np.mean([np.r_[0, np.cumsum(np.linalg.norm(np.diff(np.array(h, float), axis=0), axis=1))] for h in rows], axis=0))]      # where the points of the rows lie across a net
    w = share(H); hood = net('hood', H, 6, [0, w[1]*.5, w[1], (w[1]+w[2])/2, w[2], w[3], w[4], w[5], 1])
    X = hood.P[:, 0, 0]; at = lambda q: float(np.interp((q-62)/S5, X, np.linspace(0, 1, len(X)))); g = .021/hood.W
    lo, hi = (lambda a, c, e=0: ('net', ((at(a), 1.8*g), (at(a), w[2]-g), (at(c), w[2]-g), (at(c), 1.8*g)), 0, 'glass')), (lambda a, c, t: ('net', ((at(a), w[2]+g), (at(a), t), (at(c), t), (at(c), w[2]+g)), 0, 'glass'))
    hood.windows = [lo(806, 940), lo(958, 1160), lo(1196, 1288), lo(1304, 1422), *[hi(a, c, 1-g) for a, c in ((806, 940), (1098, 1166), (1190, 1288))], hi(960, 1086, w[5]), hi(1304, 1422, w[5]), hi(1440, 1526, w[5])]
    hood.lines = [('net', ((at(955), w[5]+g), (at(1092), w[5]+g)), 0), ('net', ((at(1000), 1), (at(1000), .965), (at(1050), .965), (at(1050), 1)), 0)]
    bar = [(2.41, 0, 1.68), (2.45, .30, 1.672), (2.535, .49, 1.662), (2.67, H[0][2][1], 1.65)]; m = lambda p, q, d=.018: tuple((np.array(p)+q)/2+np.array((-d, 0, d)))
    screen = net('screen', [foot, [m(p, q, .010) for p, q in zip(foot[:3], bar)]+[H[0][1]], bar], 4, [0, .17, .33, .5, .6, .8, 1], windows=[('net', ((.13, .025), (.13, .50), (.93, .50), (.93, .025)), 0, 'glass'), ('net', ((.14, .56), (.14, .93), (.52, .93), (.52, .56)), 0, 'glass'), ('net', ((.60, .56), (.60, .93), (.92, .93), (.92, .56)), 0, 'glass')])
    crown = H[0][:1:-1]; low = [*bar[:3], m(bar[2], bar[3], 0), bar[3]]; rows = [low, [m(p, q, d) for p, q, d in zip(low, crown, (.02, .02, .02, .008, 0))], crown]; brow = net('brow', rows, 4, share(rows), windows=[('net', ((.13, .025), (.13, .60), (.88, .60), (.88, .025)), 0, 'glass')])
    e = H[-1]; tail = [[tuple(p) for p in e], [(5.458, y, z) for _, y, z in e], [skin(5.485+.02*(1-y/e[0][1]), y) for y in np.linspace(e[0][1], 0, 7)]]; tail[1][0] = skin(5.458, e[0][1])      # fairing that shuts the canopy's rear end
    op = [b.find('top', p) for p in screen.P[0, :-1:6, :2]]+[b.find('side', p) for a, c in zip(sill, sill[1:]) for p in even((a, c), 6)[:-1]]+[b.find('top', p[:2]) for p in tail[2]]; op = [(u/b.U, v/b.W) for u, v in op]
    b.windows += [('net', [(op[0][0], 1.1), *op, (op[-1][0], 1.1)], 0, 'opening'), ('top', [p for p in ((5.78+.27*math.cos(2*math.pi*i/40), .25*math.sin(2*math.pi*i/40)) for i in range(40)) if p[1] >= -1e-9], 0, 'hole')]
    stand(b, turret, 'top', True); stand(b, screen, 'top', True); hood.P[:, 0, 2] = [zs(x)-.010*(x > 2.9) for x in X]; stand(b, hood, 'side')
    # the teardrop blister that the crew looks down through
    e = np.sqrt(((hood.P[..., 0]-3.625)/.36)**2+((hood.P[..., 2]-1.385)/.175)**2); hood.P[..., 1] += .12*np.maximum(0, 1-e**2)**.75
    hood.vs = [hood.W*v for v in sorted({0, *np.linspace(.25, 1, 4)*w[2], *w[3:]})]; hood.us = sorted({*hood.us, *np.interp([*np.linspace(3.30, 3.95, 5), 4.35, 4.7, 4.86, 5.2], X, np.linspace(0, hood.U, len(X)))}); [again(p) for p in (turret, screen, hood, brow)]; brow.N[:, -1] = brow.N[:, -2]; turret.N[-1] = turret.N[-2]
    rear = [tuple(b.at(L, v)[1:]) for v in np.linspace(0, b.W, 97)]; return dict(L=L, body=b, patches=[turret, screen, brow, hood], tail=tail, sill=None, foot=[skin(*p) for p in even([q[:2] for q in foot[:3]], 6)]+[foot[3]], rear=[p for p in rear if p[1] > 1.2], node=.21, dome=(5.78, .27, 1.60, 1.875))


def furnish(s):
    """Furniture; returns the seats: (name, eyes (x, side, up), looks aft?). As many as the real crew of this piece."""
    from big_cockpits import S, office, V
    b = s.off; xp = 2.645; fl = .03; deck = .48; ex, ez = 3.09, 1.575; top = lambda t: (.70*t, 1.385-.245*t**2.2)
    s.floor(2.16, 6.31, fl, n=9); s.wall(2.15, -.84, fl); s.coaming(xp, top)
    p = [(.735, .93), (.72, 1.08)]+[top(t) for t in (1, .8, .6, .4, .2, 0)]; b.sheet(S('crackle'), [(xp, y, z) for y, z in p+[(-y, z) for y, z in p[::-1] if y]], (1, 0, 0))
    # left: the blind flying panel; middle: engine speeds and boost; right: the flight engineer's gauges
    for i, n in enumerate(('airspeed', 'horizon', 'climb', 'altimeter', 'compass', 'turn')): s.dial(n, xp+.002, -.36+(i % 3-1)*.112, 1.185-(i//3)*.115, .048)
    for i, n in enumerate(('clock', 'oxygen', 'volts')): s.dial(n, xp+.002, -.36+(i-1)*.10, .975, .036)
    for i in range(4): s.dial('rpm', xp+.002, -.10+.088*i, 1.275, .038); s.dial('boost', xp+.002, -.10+.088*i, 1.185, .038)
    for j, n in enumerate(('temp', 'oilpress')):
        for i in range(4): s.dial(n, xp+.002, .30+.088*i, 1.12-.085*j, .035)
    for i in range(2): s.dial('fuel', xp+.002, .39+.088*i, .955, .032)
    s.card('switches', xp+.006, .02, .22, 1.03, 1.12)
    # pilot's raised floor with column, pedals and seat; the engineer's folding seat beside it
    w = s.fit(2.66, 3.60, fl, deck); b.block(S('green'), 2.66, 3.60, -w, -.07, fl, deck); s.yoke(2.90, -.36, 1.03, deck); s.seat(ex, -.36, ez, 'green', floor=deck, high=.66)
    for y in (-.48, -.24): b.block(S('steel'), 2.70, 2.73, y-.055, y+.055, deck+.08, deck+.24, lean=-.03); b.tube(S('steel'), [(2.70, y, deck), (2.70, y, deck+.10)], .012, 6)
    b.block(S('black'), xp+.02, 2.98, -.045, .165, fl, .90, lean=-.02); b.block(S('crackle'), xp, 2.94, -.045, .165, .90, 1.0, lean=-.08)
    s.levers(2.80, .06, .99, ('black',)*4, .044, .14); s.levers(2.90, .06, .97, ('red',)*4, .044, .08); s.seat(3.10, .42, 1.50, 'green', floor=fl, high=.40, w=.19)
    w = s.fit(3.30, 3.95, .55, 1.02); b.block(S('crackle'), 3.30, 3.95, w-.09, w, .55, 1.02); [b.tube(S(c), [(3.40+.11*i, w-.115, .92), (3.40+.11*i, w-.09, .92)], .022, 8) for i, c in enumerate(('red', 'yellow', 'red', 'yellow', 'black'))]; [b.tube(S('steel'), [(3.40+.11*i, w-.11, .75), (3.40+.11*i, w-.09, .75)], .030, 8) for i in range(5)]
    b.block(S('green'), 3.40, 3.425, -.60, -.12, 1.02, 1.50, lean=.05)                                                   # armour behind the pilot
    # navigator's table with chart and lamp, on the left behind the pilot
    w = s.fit(3.85, 4.42, .70, .74); b.block(S('wood'), 3.85, 4.42, -w, -.06, .70, .74); b.face([b.at(x, y, .744) for x, y in ((3.90, -w+.08), (3.90, -.12), (4.38, -.12), (4.38, -w+.08))], [office('card', *q) for q in ((.05, .2), (.05, .8), (.95, .8), (.95, .2))], V((0, -1, 0)))
    for x, y in ((3.90, -.10), (4.38, -.10), (3.90, -w+.06)): b.tube(S('steel'), [(x, y, .70), (x, y, fl)], .015, 6)
    w = s.fit(3.70, 3.86, .74, 1.10); b.block(S('black'), 3.70, 3.84, -w+.01, -.14, .74, 1.10); [s.dial(n, 3.842, y, .98, .055) for n, y in (('airspeed', -.60), ('altimeter', -.46), ('compass', -.32))]; b.tube(S('steel'), [(3.84, -.18, .74), (3.86, -.18, .98), (3.98, -.18, 1.04)], .008, 6); b.tube(S('black'), [(3.97, -.18, 1.05), (4.03, -.18, 1.00)], .030, 8)
    s.seat(4.72, -.40, 1.27, 'green', floor=fl, high=.40)
    # wireless operator: transmitter with its colored knobs over the receiver
    w = s.fit(4.98, 5.42, .70, 1.16); b.block(S('wood'), 4.98, 5.42, -w, -.08, .69, .73); [b.tube(S('steel'), [(x, -.12, .69), (x, -.12, fl)], .015, 6) for x in (5.02, 5.38)]
    b.block(S('black'), 5.00, 5.22, -w+.02, -.14, .73, .92); b.block(S('crackle'), 5.00, 5.18, -w+.02, -.14, .93, 1.17); s.dial('compass', 5.222, -.40, .83, .062); [b.tube(S('black'), [(5.22, y, .81), (5.245, y, .81)], .024, 10) for y in (-.27, -.55)]
    for i, c in enumerate(('red', 'yellow', 'brass', 'red', 'yellow')): b.tube(S(c), [(5.18, -w+.10+.11*i, 1.04+.05*(i % 2)), (5.205, -w+.10+.11*i, 1.04+.05*(i % 2))], .030, 8)
    b.block(S('black'), 5.30, 5.38, -.22, -.14, .73, .76); s.seat(5.74, -.40, 1.27, 'green', floor=fl, high=.40)
    # right side: oxygen bottles, stowage; rear bulkhead with its door
    w = s.fit(4.2, 4.8, .1, .8); [b.tube(S('yellow'), [(4.28+.15*i, w-.09, .10), (4.28+.15*i, w-.09, .74)], .062, 10) for i in range(4)]
    w = s.fit(5.0, 5.9, fl, .5); b.block(S('green'), 5.0, 5.9, w-.32, w, fl, .50); b.block(S('leather'), 5.02, 5.88, w-.31, w-.01, .50, .56)
    r = [(max(0, y-.014), z-.014) for y, z in s.q['rear']]; s.wall(6.320, -1.04, 1.19, False, top=r); b.block(S('green'), 6.290, 6.320, -.30, .34, fl+.02, 1.36, skip='k'); b.block(S('dark'), 6.284, 6.291, -.25, .29, fl+.08, 1.30, skip='k'); b.tube(S('steel'), [(6.274, .23, .62), (6.274, .23, .78)], .010, 6)
    # nose: bomb aimer with the bomb sight, his switch box on the right; the ring of the front turret overhead
    f2 = -.55; g = [(x, .80*s.wide(x, f2)) for x in np.linspace(.92, 2.14, 6)]; [b.sheet(S('wood'), [(x, -y, f2), (u, -v, f2), (u, v, f2), (x, y, f2)], (0, 0, 1)) for (x, y), (u, v) in zip(g, g[1:])]; s.seat(1.03, 0, .36, 'green', high=.36, floor=f2, w=.19)
    b.tube(S('steel'), [(.60, 0, -.46), (.60, 0, -.36)], .022, 8); b.block(S('black'), .52, .68, -.09, .09, -.36, -.26); b.tube(S('steel'), [(.36, 0, -.25), (.66, 0, -.25)], .010, 6); b.block(S('black'), .40, .50, -.05, .05, -.25, -.20); b.tube(S('brass'), [(.60, .09, -.31), (.60, .13, -.31)], .035, 10)
    w = s.fit(.76, .96, -.28, .02); b.block(S('crackle'), .76, .96, w-.14, w, -.28, .02); [s.dial(n, .964, w-.07, z, .036) for n, z in (('altimeter', -.05), ('airspeed', -.14))]; s.levers(.88, w-.08, .02, ('red', 'black'), tall=.07)
    w = s.fit(1.5, 2.1, f2, -.2); [b.block(S('green'), 1.5, 2.1, *sorted((m*w, m*(w-.20))), f2, -.2) for m in (1, -1)]
    for m in (1, -1): b.tube(S('steel'), [(1.375-.87*math.cos(a), m*.59*math.sin(a), .47-.10*math.sin(a)) for a in np.linspace(0, math.pi/2, 10)], .022, 6)
    return [('Pilot', (ex, -.36, ez), False), ('FlightEngineer', (3.10, .42, 1.50), False), ('Navigator', (4.72, -.40, 1.27), False), ('WirelessOperator', (5.74, -.40, 1.27), False), ('BombAimer', (1.03, 0, .36), False)]

def outside(s, P):
    """What stands on the outside besides the skin and frames; P(name) is a plain material of the cockpit's own picture."""
    arch = [(.68, .44), (.675, .62), (.655, .85), (.60, 1.05), (.47, 1.19), (.27, 1.285), (0, 1.325)]; a = [(y*.98, z-.004) for y, z in arch]; s.lining.sheet(s.sw('inner'), [(1.345, y, z) for y, z in a+[(-y, z) for y, z in a[-2::-1]]], (-1, 0, 0)); s.lining.sheet(s.sw('inner'), [(1.36, y, z) for y, z in a+[(-y, z) for y, z in a[-2::-1]]], (1, 0, 0))      # wall behind the turret
    body = lambda x, z: tuple(s.body.at(*s.body.find('side', (x, z)))[1:]); hull = [p[1:] for p in (s.body.at(1.49, v) for v in np.linspace(0, s.body.W, 200)) if p[2] > -.65 and p[1] > 0]      # fairing from the turret's arch to the fuselage
    f, g = even([*(body(1.34, z) for z in (-.66, -.5, -.3, -.1, .1, .2, .3, .38)), *arch[1:]], 34), even([body(1.49, -.66), *hull, (0, hull[-1][1])], 34); f, g = [(1.314, y*1.008+.004, z+.012*(z > .5)) for y, z in f], [(1.49, y+.004, z+.004) for y, z in g]
    h = [(1.405, .1*p[1]+.9*q[1]+.004, .1*p[2]+.9*q[2]+.004*(q[2] > .5)) for p, q in zip(f, g)]
    for p, q, u, v in [*zip(f, f[1:], h[1:], h), *zip(h, h[1:], g[1:], g)]:
        for m in (1, -1): s.fr.face([s.fr.at(x, m*y, z) for x, y, z in (p, q, u, v)], [P('plain')(*c) for c in ((.1, .1), (.9, .1), (.9, .9), (.1, .9))], (lambda c: s.fr.at(c[0]-.5, m*c[1]*3, c[2]*3)-s.fr.at(c[0], 0, 0))((p[0], p[1]+.1, max(.1, p[2]-.4))))
    for R, Q in zip(s.q['tail'], s.q['tail'][1:]):
        for f in zip(R, R[1:], Q[1:], Q):
            for m in (1, -1): s.fr.sheet(P('plain'), [(x, m*y, z) for x, y, z in f], (.5, m*f[0][1], .4)); s.lining.sheet(s.sw('inner'), [(x-.012, m*y*.97, z-.012) for x, y, z in f], (-.5, -m*f[0][1], -.4))
    A = s.q['patches'][3].P; X = A[:, 0, 0]; ring = []    # rim of the teardrop blister
    for t in np.linspace(0, 2*math.pi, 29):
        x, z = 3.625+.36*math.cos(t), 1.385+.175*math.sin(t); i = int(np.searchsorted(X, x)); e = (x-X[i-1])/(X[i]-X[i-1]); y = [float(np.interp(z, A[k, :30, 2], A[k, :30, 1])) for k in (i-1, i)]; ring.append((x, y[0]*(1-e)+y[1]*e+.003, z))
    for m in (1, -1): s.fr.tube(P('metal'), [(x, m*y, z) for x, y, z in ring], .007, 5)
    s.fr.tube(P('metal'), [(5.12, 0, 1.83), (5.16, 0, 2.24)], .012, 6)                                                  # aerial mast
    s.fr.tube(P('metal'), [(1.10, -.70, -.40), (1.10, -.86, -.46), (.82, -.86, -.46)], .011, 6)                          # pitot head

# what the .cfg needs; weight and cost are estimates. hatch = (x, up) of the way in on the left, lamps = (x, side, up, reach), wall = color of the lining
CREW = dict(title='Avro Lancaster Cockpit', kg=1400, cost=900, entry=5800, size='size2', hatch=(3.2, .75), lamps=((3.3, .1, 1.72, 1.8), (4.9, .1, 1.62, 1.9), (1.4, 0, .45, 1.8)),
  tags='lancaster avro lanc rolls-royce merlin heavy bomber british raf bomber command dambusters cockpit nose canopy pilot',
  text="The nose of the Avro Lancaster, from the bomb aimer's clear blister with its flat aiming pane to the joint behind the astrodome. Under the long greenhouse sit the pilot on his raised floor, the flight engineer beside him, and behind them the navigator at his chart table and the wireless operator with his set. The front turret's cupola is there without its guns.", crew='Room for five kerbals: pilot, flight engineer, navigator, wireless operator and bomb aimer.', wall=(92, 104, 82))
