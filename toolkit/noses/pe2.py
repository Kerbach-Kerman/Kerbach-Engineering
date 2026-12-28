"""Petlyakov Pe-2, first production type: shape off the drawing, furniture and data. Loaded by big_shapes.py and big_cockpits.py; see toolkit/README.md, Medium and heavy cockpits."""
from big_shapes import *

# ---- Petlyakov Pe-2. Hubert Cance's sheets in Aviation News, September 1990, 108 points a metre by their own scale bar: "first type of nose and turretless cockpit canopy" (side, top, underside), sections F to I, front view.
# The underside view is drawn 5 % shorter than the side view; places along the aircraft are the side view's.
def shape():
    L = 4.95; T = {}
    T['top'] = ((0, -.02), (.02, .04), (.05, .085), (.1, .14), (.18, .20), (.3, .262), (.5, .35), (.8, .44), (1.0, .485), (1.3, .545), (1.5, .60), (1.7, .64), (1.9, .665), (2.3, .69), (2.7, .70), (L, .70))
    T['bot'] = ((0, -.02), (.02, -.08), (.05, -.12), (.1, -.175), (.18, -.23), (.3, -.285), (.5, -.35), (.75, -.41), (1.0, -.455), (1.3, -.49), (1.75, -.53), (2.2, -.56), (2.7, -.575), (3.5, -.575), (4.2, -.555), (L, -.53))
    T['half'] = ((0, 0), (.02, .075), (.05, .12), (.1, .172), (.18, .23), (.3, .295), (.5, .365), (.8, .44), (1.0, .485), (1.3, .53), (1.65, .583), (2, .61), (2.5, .642), (3, .645), (3.5, .64), (4.5, .625), (L, .62))
    T['wide'] = ((0, -.02), (.2, -.02), (1.3, 0), (1.9, .05), (L, .06)); T['cs'] = ((0, 0), (.02, .035), (.05, .055), (.1, .08), (.2, .11), (.5, .18), (.78, .235), (1.25, .29), (1.75, .33), (L, .33)); f = PchipInterpolator(*np.array(T['bot']).T); T['cu'] = ((0, -.02), *((x, float(f(x))+.012*min(1, x/.2)) for x in (.02, .05, .1, .2, .5, .78, 1.25, 1.75, 2.7, 3.5, L)))
    T['flat'] = ((0, 1), (L, 1)); T['n'] = ((0, 2), (L, 2)); T['crease'] = L-.02; cs = PchipInterpolator(*np.array(T['cs']).T); cs = lambda x, g=cs: float(g(x)); cu = PchipInterpolator(*np.array(T['cu']).T); cu = lambda x, g=cu: float(g(x))
    base = [(1.31, 0), (1.325, .13), (1.365, .25), (1.44, .35), (1.62, .425), (1.90, .455)]; rear = [(1.90, .47), (2.65, .50), (3.33, .52), (3.42, .60), (3.87, .627), (4.2, .643), (4.6, .668), (4.9, .697)]
    pane = ((.23, .735), (.84, 1.25), (1.35, 1.75))
    b = body(T, L, [0, .016, .036, .06, .11, .18, .23, .4, .56, .735, .79, .84, 1.04, 1.25, 1.35, 1.55, 1.75, 1.79, 2.0, 2.26, 2.55, 2.9, 3.28, 3.6, 3.9, 4.2, 4.5, 4.75, L], 4, 17,
        windows=[('side', ((a, -.08), (c, -.08), (c, cu(c)+.045), (a, cu(a)+.045)), .015, 'glass') for a, c in pane]+[('bottom', ((a, .02), (c, .02), (c, cs(c)-.03), (a, cs(a)-.03)), .012, 'glass') for a, c in pane],
        lines=[('side', ((.18, -.23), (.18, .20)), 2), ('side', ((.18, -.025), (1.79, -.025)), 1), ('side', ((.79, -.40), (.79, .435)), 2), ('side', ((1.30, -.47), (1.30, .54)), 2), ('side', ((1.79, -.53), (1.79, .44)), 2), ('side', ((1.30, .36), (1.655, .36), (1.655, .44)), 1), ('side', ((1.54, -.025), (1.54, .36)), 1),
               ('side', ((2.255, -.56), (2.255, .47)), 2), ('side', ((2.255, .32), (3.28, .31)), 1), ('side', ((3.28, -.57), (3.28, .50)), 2), ('side', ((3.35, .53), (4.2, .565), (L, .61)), 1), ('side', ((3.28, .02), (4.2, .035), (L, .04)), 1), ('side', ((1.79, -.30), (3.28, -.33), (L, -.32)), 1),
               ('bottom', ((2.5, 0), (2.5, .29), (3.18, .29), (3.18, 0)), 1), ('side', ((1.83, .43), (1.87, .40), (1.94, .395), (2.0, .415), (2.03, .45)), 0)],
        rivets=[('side', ((x, a), (x, c))) for x, a, c in ((.48, 0, .33), (1.04, 0, .47), (2.02, -.52, .40), (2.6, -.54, .47), (2.95, -.54, .48), (3.62, -.54, .52), (3.95, -.54, .55), (4.3, -.53, .57), (4.65, -.52, .60))]+[('side', ((1.82, z), (4.9, z))) for z in (.17, -.15)]+[('side', ((.22, .02), (1.76, .02)))])
    def skin(x, y, z=None): u, v = b.find('top', (x, y)) if z is None else b.find('side', (x, z)); return tuple(float(q) for q in b.at(u, v))
    foot = [skin(*p) for p in base[:-1]]+[skin(1.90, None, .47)]
    def hoop(x, ye, ze, zt):
        """Half section of the canopy: foot on the skin, window's upper corner (ye, ze), crown zt."""
        a = skin(x, None, float(np.interp(x, *np.array(rear).T))); return [a, (x, a[1]+(ye-a[1])*.5, a[2]+(ze-a[2])*.5), (x, ye, ze), *((x, ye*k, ze+(zt-ze)*h) for k, h in ((.91, .40), (.72, .70), (.38, .93), (0, 1)))]
    A, B_, C_ = hoop(1.90, .292, .89, 1.0), hoop(2.65, .292, .905, 1.0), hoop(3.33, .290, .915, 1.005); D_ = hoop(3.42, .285, .92, 1.02); E_ = hoop(3.87, .235, .885, .985)
    def strip(name, rows, nu, **k):
        """A net whose lengthwise edges run through the corners of the hoops, so that neighbours share them and the roof's edge stays straight."""
        n = net(name, rows, nu, 6, **k); w = np.mean([np.r_[0, np.cumsum(np.linalg.norm(np.diff(np.array(r), axis=0), axis=1))] for r in rows], axis=0); n.vs = [*w[:-1], n.W]; n.crease = ((w[2], n.U), (w[3], n.U)); return n
    hood = strip('hood', [A, B_, C_], 8, windows=[('side', rect(1.965, 2.235, .555, .875), .02, 'glass'), ('side', rect(2.295, 2.58, .56, .885), .02, 'glass'), ('side', rect(2.69, 3.265, .575, .90), .02, 'glass')]+[('top', ((a, 0), (c, 0), (c, .205), (a, .205)), 0, 'glass') for a, c in ((1.965, 2.60), (2.675, 2.955), (3.01, 3.285))])
    aft = strip('aft', [C_, D_, E_], 5, windows=[('side', ((3.415, .72), (3.415, .905), (3.66, .72)), .012, 'glass'), ('side', ((3.50, .905), (3.82, .88), (3.82, .72), (3.74, .72)), .012, 'glass'), ('top', ((3.41, 0), (3.82, 0), (3.82, .165), (3.41, .205)), 0, 'glass')])
    tail = strip('tail', [E_, hoop(4.2, .18, .865, .945), hoop(4.6, .09, .80, .835), hoop(4.9, .03, .700, .703)], 8, lines=[('side', ((4.2, .645), (4.2, .94)), 1)])
    T0, T1 = (1.79, 0, .965), (1.85, .262, .90); front = net('front', [even(foot[:4], 4), even([T0, T1], 4)], 5, 4, windows=[('net', ((.09, .08), (.09, .92), (.93, .90), (.93, .08)), .012, 'glass')])
    corner = net('corner', [[foot[3], tuple((np.array(foot[3])+T1)/2), T1], [foot[4], ((foot[4][0]+1.875)/2+.01, .358, .685), (1.875, .277, .895)], [A[0], A[1], A[2]]], 4, 4, windows=[('net', ((.24, .15), (.24, .72), (.86, .90), (.86, .15)), .015, 'glass')])
    brow = net('brow', [even([T1, T0], 6), [tuple((np.array(p)+q)/2+np.array((0, 0, .008))) for p, q in zip(even([T1, T0], 6), even([A[2], *A[3:]], 6))], even([A[2], *A[3:]], 6)], 2, 6)
    # the opening in the skin follows the feet of all these patches and closes where the fairing runs out on the spine
    op = [b.find('top', p) for p in even(base[:-1], 10)]+[b.find('side', p) for a, c in zip([(1.76, foot[4][2]*.5+.235), *rear], rear) for p in even((a, c), 4)[1:]]; op = [(u/b.U, v/b.W) for u, v in op]; op += [(op[-1][0], 1.1), (op[0][0], 1.1)]; b.windows.append(('net', op, 0, 'opening'))
    stand(b, front, 'top', True); stand(b, corner, 'top')
    for n in (hood, aft, tail): n.P[:, 0, 2] = np.interp(n.P[:, 0, 0], *np.array(rear).T); stand(b, n, 'side')
    return dict(L=L, body=b, patches=[front, corner, brow, hood, aft, tail], sill=None, foot=foot, top=[T0, T1], rear=[(0, .7002)], node=.06, dome=None)

def furnish(s):
    """Furniture; returns the seats: (name, eyes (x, side, up), looks aft?). As many as the real crew of this piece."""
    from big_cockpits import S, office, V
    b = s.off; xp = 1.85; fl = -.22; ex, ey, ez = 2.27, -.08, .79; top = lambda t: (.42*t, .60-.11*t**2)
    s.floor(1.80, 3.93, fl, n=6); s.wall(1.78, -.54, .44, top=[(.2, .55), (0, .56)]); s.coaming(xp, top)
    p = [(.45, .02)]+[top(t) for t in (1, .8, .6, .4, .2, 0)]; b.sheet(S('crackle'), [(xp, y, z) for y, z in p+[(-y, z) for y, z in p[::-1] if y]], (1, 0, 0))
    b.block(S('black'), xp+.001, xp+.010, -.20, .06, .24, .50, skip='f')
    for i, n in enumerate(('airspeed', 'turn', 'altimeter', 'compass', 'climb', 'horizon')): s.dial(n, xp+.011, -.07+(i % 3-1)*.082, .435-(i//3)*.10, .036)
    for n, y, z, r in (('clock', -.27, .43, .032), ('oxygen', -.27, .34, .032), ('volts', -.35, .33, .030), ('rpm', .13, .43, .036), ('boost', .22, .43, .036), ('rpm', .13, .34, .036), ('boost', .22, .34, .036), ('oilpress', .31, .38, .030), ('temp', .31, .30, .030), ('fuel', .22, .25, .032), ('temp', .13, .25, .030)): s.dial(n, xp+.002, y, z, r)
    s.card('switches', xp+.006, -.36, -.22, .14, .22); s.card('switches', xp+.006, .10, .34, .08, .17)
    b.block(S('steel'), xp-.02, xp+.05, ey-.025, ey+.025, .575, .61); b.tube(S('black'), [(xp-.01, ey, .61), (xp-.01, ey, .67)], .028, 10); b.block(S('leather'), xp+.045, xp+.07, ey-.05, ey+.05, .575, .63)      # gun sight
    s.yoke(2.00, ey, .33, fl, .06); s.seat(ex, ey, ez, 'grey', w=.20, floor=fl); [b.block(S('steel'), 1.92, 1.95, ey+y-.05, ey+y+.05, fl+.06, fl+.20, lean=-.03) for y in (-.13, .13)]
    w = s.fit(1.94, 2.22, .10, .40); b.block(S('black'), 1.94, 2.22, -w, -w+.10, .10, .26); s.levers(2.08, -w+.05, .26, ('black', 'black', 'yellow', 'yellow'), .024, .10); w = s.fit(1.95, 2.35, .02, .22); b.block(S('crackle'), 1.95, 2.35, w-.10, w, .02, .22); s.card('switches', 1.952, w-.09, w-.01, .10, .2)
    b.block(S('steel'), 2.47, 2.485, ey-.22, ey+.22, .05, .70); b.block(S('leather'), 2.445, 2.47, ey-.09, ey+.09, .68, .84); b.block(S('steel'), 2.47, 2.485, ey-.12, ey+.12, .70, .88)                                # armour behind the pilot
    # navigator, facing the tail and his gun; radio and ammunition round him
    s.seat(3.02, .06, .78, 'grey', True, w=.19, high=.36, floor=fl); P = s.q['patches'][-1].P; r = P[int(np.argmin(abs(P[:, 0, 0]-3.95)))]; s.wall(3.95, -.54, .60, top=[(max(0, y-.012), z-.012) for _, y, z in r[::4]]+[(0, float(r[-1][2])-.012)])
    b.block(S('black'), 3.52, 3.90, -.38, -.08, -.06, .20); b.block(S('crackle'), 3.52, 3.90, .02, .38, -.10, .16); b.block(S('green'), 3.62, 3.90, -.28, .28, .22, .46); [b.tube(S('black'), [(3.52, y, z), (3.505, y, z)], .03, 10) for y, z in ((-.30, .12), (-.17, .12), (-.30, .02), (.10, .06), (.24, .06))]
    w = s.fit(2.6, 2.65, -.05, .36); b.tube(S('yellow'), [(2.62, w-.075, -.05), (2.62, w-.075, .36)], .055, 10); w = s.fit(2.7, 3.1, 0, .30); b.block(S('black'), 2.70, 3.10, -w, -w+.12, 0, .30); s.card('switches', 2.698, -w+.01, -w+.11, .16, .28)
    # nose: a narrow couch, so that the panes in the belly stay clear, and the bomb sight over them
    b.block(S('leather'), 1.32, 1.76, -.15, .15, -.41, -.36); [b.tube(S('steel'), [(x, -s.fit(x, x, -.40, -.38), -.42), (x, s.fit(x, x, -.40, -.38), -.42)], .010, 6) for x in (1.40, 1.70)]; b.tube(S('steel'), [(.79, -.18, -.375), (.79, .18, -.375)], .012, 6); b.block(S('black'), .80, .94, -.08, .08, -.36, -.20); b.tube(S('black'), [(.87, 0, -.20), (.92, 0, -.04)], .042, 10); b.tube(S('steel'), [(.94, .08, -.27), (.94, .15, -.27)], .025, 8)
    w = s.fit(1.32, 1.70, .02, .22); b.block(S('crackle'), 1.42, 1.70, -w, -w+.10, .02, .22); b.block(S('black'), 1.42, 1.70, w-.10, w, .04, .20)
    return [('Pilot', (ex, ey, ez), False), ('Navigator', (3.02, .06, .78), True)]


def outside(s, P):
    """What stands on the outside besides the skin and frames; P(name) is a plain material of the cockpit's own picture."""
    s.fr.tube(P('plain'), [(3.33, 0, 1.0), (3.33, 0, 1.20)], .034, 9); s.fr.tube(P('plain'), [(3.33, 0, 1.20), (3.34, 0, 1.95)], .021, 8)      # mast with the two pressure tubes
    s.fr.tube(P('metal'), [(3.08, 0, 1.92), (3.35, 0, 1.92)], .012, 6); s.fr.tube(P('metal'), [(3.17, 0, 1.815), (3.34, 0, 1.815)], .010, 6)
    for m in (1, -1): s.fr.tube(P('plain'), [(x, m*y, z) for x, y, z in ((1.905, .297, .896), (2.65, .296, .910), (3.33, .294, .920), (3.42, .289, .925), (3.87, .239, .890))], .009, 6)      # rail between side windows and roof

# what the .cfg needs; weight and cost are estimates. hatch = (x, up) of the way in on the left, lamps = (x, side, up, reach), wall = color of the lining
CREW = dict(title='Petlyakov Pe-2 Cockpit', kg=700, cost=560, entry=3800, size='size1', hatch=(2.45, .42), lamps=((2.35, 0, .90, 1.5), (1.1, 0, .2, 1.2)),
  tags='pe-2 pe2 petlyakov peshka klimov vk-105 m-105 medium bomber dive soviet russian vvs cockpit nose canopy pilot command',
  text="The front of the first production Pe-2: a nose glazed below and on the sides, through which the dive bomber's crew kept the target in sight, and a framed canopy that runs out in a fairing on the spine. The pilot sits a little to the left; behind the armour the navigator faces the tail. The rear end is the real, round fuselage.", crew='Room for two kerbals: pilot and navigator.', wall=(98, 108, 112))
