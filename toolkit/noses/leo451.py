"""Liore et Olivier LeO 451: shape off the drawing, furniture and data. Loaded by big_shapes.py and big_cockpits.py; see toolkit/README.md, Medium and heavy cockpits."""
from big_shapes import *

# ---- LeO 451. The two sheets leo-451-1.PCX and -2.PCX (airwar.ru): side, top and front view, sections, 113.3 pixels a metre by their own scale bar.
# Side view of sheet 1: tip at pixel x 23.5, reference line (height of the tip) at y 343. In the top view the same frame stands 7 pixels further forward; its middle line is y 1856.
# The fuselage is narrow and tall: an oval nose of glass, and pilots' glazing whose sides are the fuselage's own sides, running up to a flat roof.
L = 3.43                                                 # end = just behind the canopy's last frame, which is the drawing's section 3
X = lambda p: (p-23.5)/113.3
Z = lambda p: (343-p)/113.3
px = lambda *q: tuple((X(a), Z(b)) for a, b in q)        # points as read off the side view
root = lambda *t: (lambda f: lambda x: float(f(math.sqrt(x))))(PchipInterpolator([math.sqrt(a) for a, _ in t], [b for _, b in t]))
CROWN = root((0, 0), (.015, .055), (.057, .115), (.146, .21), (.234, .295), (.34, .37), (.5, .46), (.675, .547), (.85, .627), (1.134, .741), (1.38, .825), (1.558, .874), (1.77, .927), (1.973, .962), (2.2, .99), (2.5, 1.0), (L, 1.0))
BELLY = root((0, 0), (.015, -.055), (.057, -.112), (.146, -.19), (.234, -.25), (.34, -.31), (.5, -.39), (.675, -.45), (.85, -.512), (1.134, -.583), (1.38, -.638), (1.628, -.706), (1.91, -.768), (2.264, -.845), (2.6, -.93), (2.97, -1.02), (3.2, -1.062), (L, -1.08))
HALF = root((0, 0), (.015, .052), (.05, .10), (.09, .137), (.17, .195), (.25, .24), (.34, .285), (.52, .345), (.737, .40), (1.134, .472), (1.38, .51), (1.77, .565), (2.2, .605), (2.5, .625), (2.97, .643), (L, .652))
WIDE = PchipInterpolator((0, .3, 1.13, 2, 2.7, L), (0, .015, .035, -.05, -.12, -.17))
NT = PchipInterpolator((0, 2.2, 2.5, 2.9, 3.15, L), (2, 2.05, 2.05, 2.5, 3, 3.4)); NB = PchipInterpolator((0, 1.1, 2.4, L), (2, 2.05, 2.25, 2.35)); T = np.linspace(0, math.pi/2, 160)
SILL = ((1.973, .945), (2.23, .845), (2.458, .745), (2.917, .567), (3.155, .472), (L, .375))      # the canopy's lower edge in the side view

def row(x, n=97):
    """Half section, belly to crown."""
    t = max(x, 1e-5); h, zw, top, bot, a, b = (float(f(t)) for f in (HALF, WIDE, CROWN, BELLY, NT, NB)); zw = min(max(zw, bot*.5), top*.5)
    y = np.r_[h*np.sin(T)**(2/b), h*np.cos(T[1:])**(2/a)]; z = np.r_[zw-(zw-bot)*np.cos(T)**(2/b), zw+(top-zw)*np.sin(T[1:])**(2/a)]; y[-1] = 0; p = even(np.stack([y, z], 1), n-1); return [(x, *q) for q in p], length(p)

def shape():
    S = np.linspace(0, L, 241); G = [row(s) for s in S]; W = max(g[1] for g in G); us = [0, .012, .03, .06, .10, .15, .21, .27, X(62), X(66), .48, .62, .78, .94, 1.08, X(152), 1.25, 1.38, 1.55, 1.77, 1.98, 2.10, 2.23, 2.46, 2.7, 2.94, 3.18, 3.32, L]
    side = [px(*q) for q in (((160, 304), (179, 304), (179, 340), (160, 340)), ((183, 304), (204, 304), (204, 340), (183, 340)), ((210, 304), (244, 304), (244, 340), (210, 340)))]
    tip = (0, .03, .06, .10, .15, .21, .27, X(62))
    b = Patch('body', [g[0] for g in G], L, W, us, list(np.linspace(0, W, 27)),
        windows=[('net', [(u/L, .982) for u in tip]+[(u/L, .018) for u in tip[::-1]], 0, 'glass'),                                                              # the tip, split by one upright bar
                 ('top', ((X(68), 0), (X(148), 0), (X(148), .255), (X(68), .115)), 0, 'glass'), ('side', px((74, 307), (149, 278), (149, 336)), .008, 'glass'), ('side', px((68, 311.5), (139, 341), (68, 369)), .008, 'glass'), ('side', px((76, 376), (148, 347), (148, 397)), .008, 'glass'),
                 ('bottom', ((.45, 0), (.72, 0), (.72, .125), (.45, .085)), 0, 'glass'), ('bottom', ((.755, 0), (1.09, 0), (1.09, .20), (.755, .135)), 0, 'glass'),
                 ('top', ((X(158), 0), (X(218), 0), (X(218), .185), (X(158), .185)), 0, 'glass')]+[('side', q, .018, 'glass') for q in side],
        lines=[('side', px((180, 252), (180, 299)), 1), ('side', px((224, 242), (224, 299)), 1), 
               ('side', px((153, 299), (248, 299)), 1), ('side', px((153, 345), (248, 345), (276, 346), (411, 347)), 1), ('side', px((153, 359), (248, 359)), 0), ('side', px((248, 400), (330, 414), (411, 420)), 1), ('side', px((248, 299), (300, 300), (357, 303), (411, 304)), 0)],
        rivets=[('side', px(*q)) for q in (((166, 362), (166, 410)), ((228, 368), (228, 425)), ((262, 246), (262, 430)), ((300, 262), (300, 438)), ((328, 274), (328, 448)), ((384, 295), (384, 460)), ((158, 384), (246, 390)), ((250, 322), (408, 324)), ((250, 384), (408, 386)))])
    # panes that cross the middle are carried a little past it, so that no sliver of skin is left there
    past = lambda view, pts: [((lambda q: (q[0]/b.U, q[1]/b.W))(b.find(view, p)) if p[1] else (b.find(view, p)[0]/b.U, 1.05 if view == 'top' else -.05)) for p in pts]
    b.windows = [('net', past(v, p), r, k) if v in ('top', 'bottom') else (v, p, r, k) for v, p, r, k in b.windows]
    for p, top, n in ((153, None, 2), (208, Z(358), 1), (248, None, 2), (276, Z(249), 2), (357, Z(283), 2)): x = X(p); b.lines.append(('net', ((x/L, 0), (x/L, b.find('side', (x, top))[1]/b.W if top else 1)), n))      # frames, from the belly line up
    skin = lambda x, z: tuple(float(q) for q in b.at(*b.find('side', (x, z)))); sill = PchipInterpolator(*np.array(SILL).T); ground = lambda x, y: tuple(float(q) for q in b.at(*b.find('top', (x, y))))
    # canopy: half hoops from the sill over the lower bar (.82 up) and the bar between side and roof (1.174) to the crown
    def hoop(x, *p):
        roof = PchipInterpolator(*np.array(p[:1:-1]).T); return [skin(x, float(sill(x))), *((x, *q) for q in p[:2]), *((x, p[2][0]*t, float(roof(p[2][0]*t))) for t in (1, .87, .73, .58, .42, .22, 0))]
    A = hoop(2.23, (.298, .90), (.262, 1.04), (.19, 1.174), (.132, 1.198), (.066, 1.213), (0, 1.218)); H = [A, hoop(2.458, (.398, .82), (.348, 1.02), (.265, 1.174), (.19, 1.213), (.10, 1.237), (0, 1.244)), hoop(2.917, (.520, .82), (.462, 1.04), (.378, 1.174), (.285, 1.243), (.145, 1.287), (0, 1.297)),
        hoop(3.155, (.566, .82), (.508, 1.055), (.425, 1.174), (.325, 1.254), (.165, 1.304), (0, 1.315)), hoop(L, (.592, .82), (.535, 1.06), (.462, 1.174), (.355, 1.262), (.185, 1.315), (0, 1.327))]
    w = np.mean([np.r_[0, np.cumsum(np.linalg.norm(np.diff(np.array(r), axis=0), axis=1))] for r in H], axis=0)
    bar = lambda x: float(np.interp(x, [h[3][0] for h in H], [h[3][1] for h in H]))-.022       # the roof panes end short of the bar between side and roof
    roof = [('top', ((a, 0), (c, 0), (c, bar(c)), (a, bar(a))), 0, 'glass') for a, c in ((2.262, 2.432), (2.488, 2.700), (2.728, 2.888), (2.946, 3.130), (3.180, 3.362))]
    panes = [((280, 214), (301, 214), (301, 247), (280, 238.5)), ((307, 214), (351, 214), (351, 247), (307, 247)), ((358, 214), (379, 214), (379, 247), (358, 247)), ((384, 214), (403, 214), (403, 247), (384, 247)), ((313, 254), (351, 254), (351, 267.5)), ((358, 254), (379, 254), (379, 278.5), (358, 270)), ((384, 254), (403, 254), (403, 288), (384, 281))]
    hood = net('hood', H, 12, 6, windows=roof+[('side', px(*q), .010, 'glass') for q in panes]); hood.vs = [*w[:-1], hood.W]; hood.crease = tuple((w[i], hood.U) for i in (1, 2, 3))
    # the windscreen, one curved pane from the deck to the first hoop
    f = [(1.985, 0), (1.992, .055), (2.012, .11), (2.045, .16), (2.09, .208), (2.145, .252), (2.222, A[0][1]-.003)]; g = PchipInterpolator([y for _, y in f], [x for x, _ in f]); top = A[::-1]
    f = [tuple(p) for p in even([(float(g(y)), y) for y in np.linspace(0, f[-1][1], 60)], len(top)-1)]; foot = [ground(*p) for p in f]                 # as many points as the hoop has corners, so that the two share an edge
    rows = [[tuple(p[i]+(q[i]-p[i])*k[i] for i in range(3)) for p, q in zip(foot, top)] for k in ((0, 0, 0), (.09, .03, .30), (.20, .12, .60), (.36, .30, .82), (.55, .52, .945), (1, 1, 1))]
    CORNER = .03                                          # the pane runs into the corner, where its lower edge and the hoop meet
    front = net('front', [q[::-1] for q in rows], 5, 7, windows=[('net', ((.10, 1.1), (.10, CORNER), (.93, CORNER), (.93, 1.1)), 0, 'glass')]); front.short = .05; w = np.mean([np.r_[0, np.cumsum(np.linalg.norm(np.diff(np.array(q[::-1]), axis=0), axis=1))] for q in rows], axis=0); front.vs = [*w[:-1], front.W]
    op = [b.find('top', p) for p in even(f, 10)]+[b.find('side', (x, float(sill(x)))) for x in np.linspace(2.23, L, 14)]; op = [(u/b.U, v/b.W) for u, v in op]; op += [(1, 1.1), (op[0][0], 1.1)]; b.windows.append(('net', op, 0, 'opening'))
    stand(b, front, 'top', True); stand(b, hood, 'side'); rear = [(float(p[1]), float(p[2])) for p in hood.P[-1]]
    return dict(L=L, body=b, patches=[front, hood], sill=None, foot=foot, top=None, rear=rear, node=.124, dome=None)


def furnish(s):
    """Furniture; returns the seats: (name, eyes (x, side, up), looks aft?). As many as the real crew of this piece."""
    from big_cockpits import S, office, V
    b = s.off; fl = -.18; xp = 2.32; ex, ez = 2.83, 1.03; top = lambda t: (.31*t, .955-.10*t**2)
    # the pilot, high up in the middle
    s.floor(2.27, L-.03, fl, n=6); s.wall(2.255, -.835, fl); s.coaming(xp, top)
    p = [(.36, .30)]+[top(t) for t in (1, .8, .6, .4, .2, 0)]; b.sheet(S('crackle'), [(xp, y, z) for y, z in p+[(-y, z) for y, z in p[::-1] if y]], (1, 0, 0)); b.sheet(S('dark'), [(xp-.02, y, z) for y, z in p+[(-y, z) for y, z in p[::-1] if y]], (-1, 0, 0))
    b.block(S('black'), xp+.001, xp+.010, -.155, .155, .60, .90, skip='f')
    for i, n in enumerate(('airspeed', 'horizon', 'altimeter', 'compass', 'turn', 'climb')): s.dial(n, xp+.011, (i % 3-1)*.100, .835-(i//3)*.115, .043)
    for n, y, z, r in (('clock', -.215, .84, .032), ('oxygen', -.215, .76, .032), ('volts', -.215, .68, .030), ('rpm', .215, .84, .036), ('rpm', .215, .75, .036), ('boost', .215, .66, .036), ('boost', .29, .70, .030), ('temp', -.29, .72, .030), ('fuel', -.10, .53, .032), ('fuel', -.02, .53, .032), ('oilpress', .06, .53, .030), ('temp', .14, .53, .030)): s.dial(n, xp+.002, y, z, r)
    s.card('switches', xp+.006, -.33, -.18, .42, .50); s.card('switches', xp+.006, .19, .33, .42, .50)
    s.yoke(2.52, 0, .52, fl, .08); s.seat(ex, 0, ez, 'grey', w=.20, floor=fl)
    for y in (-.13, .13): b.block(S('steel'), 2.36, 2.39, y-.05, y+.05, fl+.07, fl+.21, lean=-.03)
    b.block(S('steel'), 3.05, 3.065, -.17, .17, .30, 1.10); b.block(S('leather'), 3.025, 3.05, -.09, .09, .93, 1.07)                                                         # armour behind the pilot
    w = s.fit(2.45, 2.85, .18, .36); b.block(S('black'), 2.45, 2.85, -w, -w+.12, .18, .36); s.levers(2.55, -w+.06, .36, ('black', 'black'), .040, .13); s.levers(2.68, -w+.06, .36, ('red', 'red'), .040, .10); s.levers(2.79, -w+.06, .36, ('yellow', 'green'), .040, .08)
    w = s.fit(2.45, 2.95, .14, .34); b.block(S('crackle'), 2.45, 2.95, w-.11, w, .14, .34); s.card('switches', 2.448, w-.105, w-.005, .20, .32)
    [b.tube(S(c), [(x, w-.055, .34), (x, w-.055, .365)], .020, 8) for x, c in ((2.55, 'red'), (2.65, 'black'), (2.75, 'green'), (2.85, 'black'))]
    w = s.fit(3.12, 3.30, fl, .30); b.tube(S('yellow'), [(3.20, w-.085, fl), (3.20, w-.085, .30)], .06, 10); b.block(S('black'), 3.10, 3.34, -w, -w+.18, .02, .28)
    # rear bulkhead with the door to the radio operator
    e = [(max(0, y-.020), z-.020) for y, z in s.q['rear'][::4]]; e[-1] = (0, s.q['rear'][-1][1]-.020); s.wall(L-.008, -1.07, .36, False, top=e); b.block(S('green'), L-.040, L-.012, .02, .40, fl+.02, .98, skip='k'); b.block(S('dark'), L-.045, L-.039, .06, .36, fl+.07, .93, skip='k'); b.tube(S('steel'), [(L-.055, .10, .35), (L-.055, .10, .50)], .010, 6)
    # the observer in the glass nose: his seat, and before it the bomb sight on its stand over the lower panes
    fo = -.53; xs = np.linspace(1.34, 2.25, 6)
    for a, c in zip(xs, xs[1:]):                         # cut to the width at its underside, because the belly is close
        for z, e in ((fo, 1), (fo-.03, -1)): p, q = s.wide(a, fo-.035), s.wide(c, fo-.035); b.sheet(S('dark'), [(a, -p, z), (c, -q, z), (c, q, z), (a, p, z)], (0, 0, e))
    p = s.wide(xs[0], fo-.035); b.sheet(S('dark'), [(xs[0], -p, fo), (xs[0], p, fo), (xs[0], p, fo-.03), (xs[0], -p, fo-.03)], (-1, 0, 0)); s.seat(1.56, 0, .33, 'grey', w=.18, high=.44, floor=fo)
    b.tube(S('steel'), [(1.15, -s.fit(1.15, 1.15, -.43, -.41)-.01, -.42), (1.15, s.fit(1.15, 1.15, -.43, -.41)+.01, -.42)], .012, 6); b.tube(S('steel'), [(1.15, 0, -.42), (.98, 0, -.36)], .016, 8); b.block(S('black'), .90, 1.03, -.075, .075, -.38, -.20); b.tube(S('black'), [(.97, 0, -.20), (1.02, 0, -.06)], .034, 10); b.tube(S('brass'), [(.96, .075, -.29), (.96, .105, -.29)], .032, 10)
    w = s.fit(1.20, 1.66, -.22, -.04); b.block(S('crackle'), 1.22, 1.64, -w, -w+.09, -.22, -.04); s.levers(1.36, -w+.045, -.04, ('red', 'black', 'yellow'), .026, .08); b.block(S('black'), 1.24, 1.60, w-.09, w, -.22, -.04); s.card('switches', 1.238, w-.085, w-.005, -.18, -.08)
    w = s.fit(1.80, 2.20, -.40, -.05); b.block(S('black'), 1.82, 2.18, -w, -w+.16, -.40, -.05); b.block(S('wood'), 1.82, 2.20, w-.20, w, -.12, -.09); b.tube(S('yellow'), [(2.10, w-.10, fo), (2.10, w-.10, -.18)], .06, 10)
    return [('Pilot', (ex, 0, ez), False), ('Observer', (1.56, 0, .33), False)]


def outside(s, P):
    """What stands on the outside besides the skin and frames; P(name) is a plain material of the cockpit's own picture."""
    x = X(167); s.fr.tube(P('plain'), [(x, 0, BELLY(x)+.02), (x, 0, Z(466)), (x-.02, 0, Z(470)), (X(148), 0, Z(471))], .022, 9); s.fr.tube(P('metal'), [(X(148), 0, Z(471)), (X(128), 0, Z(471))], .011, 7)      # the pitot tube on its long foot

# what the .cfg needs; weight and cost are estimates. hatch = (x, up) of the way in on the left, lamps = (x, side, up, reach), wall = color of the lining
CREW = dict(title='Lioré et Olivier LeO 451 Cockpit', kg=650, cost=560, entry=3800, size='size2', hatch=(2.60, .30), lamps=((2.75, 0, 1.15, 1.6), (1.25, 0, .55, 1.5)),
  tags='leo-451 leo451 leo lioré liore et olivier gnome-rhone gnome rhone 14n medium bomber french armee de l\'air glass nose cockpit canopy pilot command',
  text="The nose of the LeO 451, France's fastest bomber of 1940: narrow, tall and slim as a fish. The observer sits in the glass tip with the bomb sight between his feet; the pilot sits behind and well above him under glazing that is flush with the fuselage's sides. The fixed nose gun is left off. The rear end is the real fuselage, twice as tall as it is wide.", crew='Room for two kerbals: pilot and observer.', wall=(96, 106, 104))
