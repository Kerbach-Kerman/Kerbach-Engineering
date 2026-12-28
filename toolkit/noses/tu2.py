"""Tupolev Tu-2S: shape off the drawing, furniture and data. Loaded by big_shapes.py and big_cockpits.py; see toolkit/README.md, Medium and heavy cockpits."""
from big_shapes import *

# ---- Tupolev Tu-2S. Model builder's sheets (Tu2-1, Tu2-2, in 1:75, 157.6 points a metre; sections A to K in 1:40, 295 points a metre)
def shape():
    L = 3.83; T = {}
    T['top'] = ((0, -.17), (.02, -.075), (.05, -.015), (.10, .05), (.2, .13), (.35, .225), (.5, .305), (.75, .40), (.95, .485), (1.25, .56), (1.42, .60), (1.6, .66), (1.92, .77), (2.5, .79), (3.2, .79), (L, .775))
    T['bot'] = ((0, -.17), (.02, -.285), (.05, -.325), (.1, -.37), (.2, -.42), (.5, -.54), (.75, -.60), (1.0, -.645), (1.36, -.69), (1.75, -.71), (2, -.72), (L, -.72)); T['half'] = ((0, 0), (.02, .085), (.05, .13), (.1, .185), (.2, .25), (.35, .33), (.55, .405), (.75, .455), (.95, .490), (1.35, .55), (1.75, .59), (2.0, .60), (3.4, .60), (L, .585))
    T['wide'] = ((0, -.17), (.2, -.12), (.95, -.06), (1.35, -.02), (2.5, -.04), (L, -.04)); T['cs'] = ((0, 0), (.02, .055), (.05, .085), (.1, .125), (.2, .18), (.5, .255), (.95, .325), (1.36, .365), (L, .38)); T['cu'] = ((0, -.17), (.02, -.225), (.05, -.245), (.1, -.265), (.2, -.295), (.5, -.375), (.95, -.485), (1.36, -.555), (2.0, -.575), (L, -.565))
    T['flat'] = ((0, 1), (1.36, 1), (2.0, 0), (L, 0)); T['n'] = ((0, 2), (L, 2)); T['crease'] = 1.6; f = {c: PchipInterpolator(*np.array(T[c]).T) for c in ('cs', 'cu')}; cs, cu = lambda x: float(f['cs'](x)), lambda x: float(f['cu'](x))
    base = [(1.42, 0), (1.47, .10), (1.56, .25), (1.72, .39), (1.92, .478)]; rear = [(1.92, .455), (3.13, .455), (3.40, .60), (L, .60)]
    b = body(T, L, [0, .016, .036, .06, .11, .19, .235, .4, .545, .73, .91, 1.12, 1.33, 1.42, 1.56, 1.74, 1.92, 2.2, 2.5, 2.8, 3.13, 3.4, 3.6, L], 4, 17,
        windows=[('side', ((a, -.175), (c, -.175), (c, cu(c)+.045), (a, cu(a)+(.05 if a < .3 else .045))), .015, 'glass') for a, c in ((.245, .525), (.565, .89), (.935, 1.31))]+[('bottom', ((a, .022), (c, .022), (c, cs(c)-.04), (a, cs(a)-.035)), .015, 'glass') for a, c in ((.25, .525), (.565, .89), (.935, 1.31))],
        lines=[('side', ((.2, -.42), (.2, .13)), 2), ('side', ((.2, -.135), (1.36, -.135)), 1), ('side', ((1.36, -.69), (1.36, -.135)), 2), ('side', ((.955, -.135), (.955, .48)), 2), ('side', ((2.345, -.47), (2.345, .45)), 2), ('side', ((3.41, -.72), (3.41, .60)), 1), ('side', ((1.36, -.45), (2.0, -.47), (L, -.47)), 1),
               ('side', ((2.49, -.47), (2.49, -.72)), 1), ('side', ((2.53, .04), (2.69, .04), (2.69, .19), (2.53, .19), (2.53, .04)), 0), ('side', ((2.77, .04), (2.92, .04), (2.92, .13), (2.77, .13), (2.77, .04)), 0), ('side', ((2.91, -.10), (3.07, -.10), (3.07, -.01), (2.91, -.01), (2.91, -.10)), 0), ('side', ((3.18, .08), (3.25, .15), (3.33, .08), (3.27, .01), (3.18, .08)), 0)],
        rivets=[('side', ((x, a), (x, c))) for x, a, c in ((.545, -.13, .28), (1.38, -.42, .55), (1.88, -.45, .42), (2.72, -.68, .42), (3.12, -.68, .42), (3.6, -.68, .55))]+[('side', ((1.4, z), (3.38, z))) for z in (.235, .285)]+[('side', ((.22, -.10), (2.33, -.10))), ('side', ((1.40, -.43), (3.38, -.445)))])
    def skin(x, y, z=None): u, v = b.find('top', (x, y)) if z is None else b.find('side', (x, z)); return tuple(float(q) for q in b.at(u, v))
    foot = [skin(*p) for p in base]; sl = lambda x, z: skin(x, None, z); hoop = lambda x, *p: [sl(x, p[0])]+[(x, *q) for q in p[1:]]
    A, B_, C_, D_, E_ = hoop(1.92, .455, (.373, .715), (.300, .895), (.285, .925), (.22, .995), (.11, 1.035), (0, 1.045)), hoop(2.557, .455, (.373, .72), (.303, .895), (.288, .925), (.22, 1.0), (.11, 1.043), (0, 1.054)), hoop(3.13, .455, (.373, .72), (.303, .895), (.288, .925), (.22, .995), (.11, 1.04), (0, 1.05)), hoop(3.40, .60, (.355, .735), (.292, .855), (.275, .885), (.21, .950), (.11, .990), (0, 1.0)), hoop(L, .60, (.345, .665), (.295, .715), (.270, .735), (.18, .782), (.09, .80), (0, .805))
    # the sill goes on along the drawn edge between the hoops, on the body's own skin
    hood = net('hood', [A, B_, C_, D_, E_], 9, [0, .3, .6, .66, .74, .87, 1], windows=[('side', rect(1.96, 2.235, .515, .865), .02, 'glass'), ('side', rect(2.255, 2.52, .515, .865), .02, 'glass'), ('side', rect(2.57, 3.08, .515, .865), .02, 'glass'), ('side', ((3.13, .515), (3.335, .625), (3.335, .845), (3.13, .865)), .02, 'glass'), ('side', ((3.45, .66), (3.665, .66), (3.68, .735), (3.45, .825)), .02, 'glass')]+
        [('top', ((a, 0), (c, 0), (c, w), (a, w)), 0, 'glass') for a, c, w in ((1.965, 2.525, .235), (2.575, 3.08, .235), (3.13, 3.345, .225), (3.45, 3.70, .20))])
    T0, T1 = (1.795, 0, .985), (1.835, .245, .895); front = net('front', [even(foot[:3], 4), even([T0, T1], 4)], 4, 4, windows=[('net', ((.10, .10), (.10, .90), (.93, .88), (.93, .10)), .012, 'glass')])
    corner = net('corner', [[foot[2], tuple((np.array(foot[2])+T1)/2), T1], [foot[3], ((foot[3][0]+1.875)/2+.02, .335, .69), (1.875, .272, .91)], [A[0], A[1], A[2]]], 3, 4, windows=[('net', ((.22, .16), (.22, .80), (.90, .90), (.90, .13)), .015, 'glass')])
    brow = net('brow', [even([T1, T0], 6), [tuple((np.array(p)+q)/2+np.array((0, 0, .012))) for p, q in zip(even([T1, T0], 6), even([A[2], *A[3:]], 6))], even([A[2], *A[3:]], 6)], 2, 6)
    # the opening in the skin follows the feet of all these patches
    op = [b.find('top', p) for p in even(base, 10)]+[b.find('side', p) for a, c in zip(rear, rear[1:]) for p in even((a, c), 5)[1:]]; op = [(u/b.U, v/b.W) for u, v in op]+[(1.05, op[-1][1]/b.W), (1.05, 1.1), (op[0][0]/b.U, 1.1)]; b.windows.append(('net', op, 0, 'opening'))
    stand(b, front, 'top', True); stand(b, corner, 'top'); hood.P[:, 0, 2] = np.interp(hood.P[:, 0, 0], *np.array(rear).T); stand(b, hood, 'side')
    return dict(L=L, body=b, patches=[front, corner, brow, hood], sill=None, foot=foot, top=[T0, T1], rear=[p[1:] for p in E_], node=.04, dome=None)

def furnish(s):
    """Furniture; returns the seats: (name, eyes (x, side, up), looks aft?). As many as the real crew of this piece."""
    from big_cockpits import S, office, V
    b = s.off; xp = 1.86; fl = -.22; ex, ey, ez = 2.27, -.10, .81; top = lambda t: (.44*t, .585-.115*t**2)
    s.floor(1.62, 3.815, fl, n=6); s.wall(1.60, -.60, .50, top=[(.18, .57), (0, .60)]); s.coaming(xp, top)
    p = [(.47, .02)]+[top(t) for t in (1, .8, .6, .4, .2, 0)]; b.sheet(S('crackle'), [(xp, y, z) for y, z in p+[(-y, z) for y, z in p[::-1] if y]], (1, 0, 0))
    b.block(S('black'), xp+.001, xp+.010, -.02, .24, .24, .50, skip='f')
    for i, n in enumerate(('airspeed', 'turn', 'altimeter', 'compass', 'climb', 'horizon')): s.dial(n, xp+.011, .11+(i % 3-1)*.082, .435-(i//3)*.10, .036)
    for n, y, z, r in (('clock', -.20, .42, .034), ('compass', -.20, .32, .040), ('oxygen', -.31, .33, .030), ('volts', -.31, .24, .028), ('rpm', .29, .32, .034), ('boost', .37, .31, .030), ('rpm', .29, .235, .034), ('boost', .37, .235, .030), ('oilpress', .29, .15, .030), ('temp', .37, .16, .030), ('fuel', .21, .16, .032)): s.dial(n, xp+.002, y, z, r)
    s.card('switches', xp+.006, -.36, -.22, .10, .18); s.card('switches', xp+.006, -.02, .14, .08, .17)
    b.block(S('steel'), xp-.02, xp+.05, ey-.025, ey+.025, .55, .60); b.tube(S('black'), [(xp-.02, ey, .60), (xp-.02, ey, .67)], .030, 10); b.block(S('leather'), xp+.045, xp+.075, ey-.05, ey+.05, .575, .635)      # gun sight
    s.yoke(2.00, ey, .33, fl, .06); s.seat(ex, ey, ez, 'grey', w=.20, floor=fl); [b.block(S('steel'), 1.90, 1.93, ey+y-.05, ey+y+.05, fl+.06, fl+.20, lean=-.03) for y in (-.13, .13)]
    w = s.fit(1.94, 2.22, .10, .40); b.block(S('black'), 1.94, 2.22, -w, -w+.10, .10, .26); s.levers(2.08, -w+.05, .26, ('black', 'black', 'yellow', 'yellow'), .024, .10); w = s.fit(1.95, 2.35, .02, .22); b.block(S('crackle'), 1.95, 2.35, w-.10, w, .02, .22); s.card('switches', 1.952, w-.09, w-.01, .10, .2)
    b.block(S('steel'), 2.47, 2.485, ey-.22, ey+.22, .05, .72); b.block(S('leather'), 2.445, 2.47, ey-.09, ey+.09, .70, .86); b.block(S('steel'), 2.47, 2.485, ey-.12, ey+.12, .72, .90)                                # armour behind the pilot
    # navigator, facing the tail, with his radio and the ammunition for the gun
    s.seat(2.86, .06, .80, 'grey', True, w=.19, high=.40, floor=fl); r = [(max(0, y-.010), z-.010*(y < .3)) for y, z in s.q['rear']]; s.wall(3.818, -.66, .56, False, top=r[1:])
    b.block(S('black'), 3.40, 3.76, -.36, -.06, -.06, .20); b.block(S('crackle'), 3.40, 3.76, .02, .36, -.10, .16); b.block(S('green'), 3.52, 3.76, -.28, .28, .24, .50); [s.off.tube(S('black'), [(3.40, y, z), (3.385, y, z)], .03, 10) for y, z in ((-.28, .12), (-.15, .12), (-.28, .02), (.10, .06), (.24, .06))]
    b.tube(S('steel'), [(3.45, -.33, .555), (3.55, 0, .60), (3.45, .33, .555)], .016, 6); w = s.fit(2.6, 2.65, -.05, .36); b.tube(S('yellow'), [(2.62, w-.075, -.05), (2.62, w-.075, .36)], .055, 10)
    # nose: couch for aiming, bomb sight and a lining of its own
    f2 = -.44; s.floor(.98, 1.59, f2, 'wood', 3); b.block(S('leather'), 1.0, 1.55, -.17, .17, f2, f2+.06); b.block(S('black'), .62, .74, -.09, .09, -.36, -.20); b.tube(S('black'), [(.68, 0, -.20), (.72, 0, -.02)], .045, 10); b.tube(S('steel'), [(.68, 0, -.36), (.66, 0, -.50)], .03, 8)
    w = s.fit(.98, 1.30, -.02, .20); b.block(S('crackle'), .98, 1.30, -w, -w+.10, -.02, .20); [s.dial(n, 1.302, -w+.055, z, .034) for n, z in (('altimeter', .15), ('airspeed', .05))]
    return [('Pilot', (ex, ey, ez), False), ('Navigator', (2.86, .06, .80), True)]


def outside(s, P):
    """What stands on the outside besides the skin and frames; P(name) is a plain material of the cockpit's own picture."""
    q = s.q; L = s.L
    s.fr.tube(P('plain'), [(1.86, 0, 1.02), (1.86, 0, 1.44)], .016, 7); s.fr.tube(P('metal'), [(1.70, 0, 1.45), (1.88, 0, 1.45)], .011, 6)
    for m in (1, -1): s.fr.tube(P('plain'), [(x, m*y, z) for x, y, z in ((1.835, .250, .905), (1.875, .277, .916), (1.92, .290, .915), (2.557, .295, .913), (3.13, .295, .912), (3.40, .283, .873), (L, .282, .727))], .010, 6)      # rail between side windows and roof

# what the .cfg needs; weight and cost are estimates. hatch = (x, up) of the way in on the left, lamps = (x, side, up, reach), wall = color of the lining
CREW = dict(title='Tupolev Tu-2S Cockpit', kg=620, cost=520, entry=3600, size='size1', hatch=(2.40, .45), lamps=((2.35, 0, .92, 1.5), (1.0, 0, .2, 1.2)),
  tags='tu-2 tu2 tupolev shvetsov ash-82 medium bomber soviet russian vvs cockpit nose canopy pilot command',
  text="The nose of the Tu-2S: a framed canopy that grows out of the fuselage sides, and the glazed chin through which the bombs were aimed. The pilot sits in front, a little to the left; behind the armour the navigator faces the tail. The rear end is the real fuselage.", crew='Room for two kerbals: pilot and navigator.', wall=(98, 106, 112))
