"""de Havilland Mosquito B.IV series II: shape off the drawing, furniture and data. Loaded by big_shapes.py and big_cockpits.py; see toolkit/README.md, Medium and heavy cockpits."""
from big_shapes import *
from shapely.ops import unary_union

# ---- de Havilland Mosquito B.IV. Model builder's sheets (MOSK_3, MOSK_4) in 1:72 at 300 dpi, 164.04 pixels a metre by their own scale bar; x and height 0 = tip of the nose in the side view without the engine.
# Sections A (x .65), B (1.41), V (2.37) and G (3.66) give the roundness. The fuselage was moulded plywood, so there are hardly any lines and no rivets. Ends just behind the canopy, in front of the roof hatch.
def shape():
    L = 3.80; T = {}
    T['top'] = ((0, -.07), (.02, -.01), (.05, .035), (.1, .12), (.2, .235), (.3, .31), (.5, .43), (.7, .512), (1.0, .60), (1.3, .64), (1.5, .657), (1.62, .705), (1.9, .85), (2.3, .825), (2.7, .80), (3.1, .78), (3.4, .80), (3.7, .868), (L, .872))
    T['bot'] = ((0, -.07), (.02, -.14), (.05, -.172), (.1, -.205), (.2, -.28), (.3, -.36), (.4, -.437), (.5, -.512), (.6, -.578), (.7, -.615), (1.0, -.70), (1.5, -.785), (2.0, -.825), (2.5, -.845), (L, -.84))
    T['half'] = ((0, 0), (.02, .10), (.05, .155), (.1, .212), (.2, .285), (.3, .345), (.4, .40), (.5, .445), (.65, .51), (.8, .555), (1.0, .60), (1.25, .64), (1.5, .667), (1.75, .682), (2.0, .692), (L, .69))
    T['wide'] = ((0, -.07), (.65, -.07), (1.41, -.11), (2.0, -.15), (L, -.12)); T['n'] = ((0, 2), (1.41, 2), (1.65, 2.35), (1.9, 2.6), (2.7, 2.5), (L, 2.45))
    T['cs'] = ((0, 0), (.02, .06), (.05, .10), (.1, .145), (.2, .185), (.3, .195), (.5, .20), (.7, .28), (1.0, .42), (1.41, .5), (L, .5)); T['flat'] = ((0, 1), (.5, 1), (.75, 0), (L, 0)); T['crease'] = 0
    f = {c: PchipInterpolator(*np.array(T[c]).T) for c in ('bot', 'half', 'cs', 'wide')}; g = lambda c, x: float(f[c](x)); ov = lambda x: g('wide', x)-(g('wide', x)-g('bot', x))*math.sqrt(1-(g('cs', x)/g('half', x))**2)
    T['cu'] = ((0, -.07), *((x, g('bot', x)+.012) for x in (.02, .05, .1, .2, .3, .5)), *((x, ov(x)) for x in (.8, 1.0, 1.41)), (2.0, -.615), (L, -.665))
    b = body(T, L, [0, .016, .036, .07, .12, .19, .27, .36, .46, .56, .67, .80, .95, 1.12, 1.3, 1.48, 1.66, 1.84, 2.05, 2.3, 2.55, 2.8, 3.05, 3.3, 3.5, 3.65, L], 5, 17,
        lines=[('side', ((2.42, -.86), (2.42, -.59)), 0), ('side', ((2.42, -.59), (L, -.59)), 0), ('bottom', ((2.42, 0), (L, 0)), 0), ('side', ((2.80, -.59), (2.80, .56)), 0)])
    # the glass tip: its rim is a flat ring that leans back towards the belly; the oval aiming pane lies in it
    def rim(v):
        a = [b.at(x, v) for x in np.linspace(.1, .8, 141)]; return next(p[0] for p in a if p[0] >= .30+.335*(.30-p[2]))
    uv = lambda x, y, view='bottom': b.find(view, (x, y)); W = b.W; tip = Polygon([(.014, -.1), *((rim(max(0, min(W, v))), v) for v in np.linspace(-.1, W+.1, 40)), (.014, W+.1)])
    oval = lambda x0, x1, r: Polygon([uv((x0+x1)/2-(x1-x0)/2*math.cos(t), r*math.sin(t)) for t in np.linspace(0, math.pi, 33)]+[uv(x1, 0), (x1, -.2), (x0, -.2)]).buffer(0)
    bar = unary_union([Polygon([(0, W+.2), (0, W-.022), (.6, W-.022), (.6, W+.2)]), Polygon([(.45, -.2), (.45, .022), (.7, .022), (.7, -.2)]), oval(.036, .535, .195), box(-.1, -.2, .045, .08)]); main = tip.difference(bar); main = max(main.geoms, key=lambda q: q.area) if hasattr(main, 'geoms') else main
    net_ = lambda p: [(u/b.U, v/W) for u, v in list(p.exterior.coords)[:-1]]; b.windows = [('net', net_(main.buffer(0)), 0, 'glass'), ('net', net_(oval(.068, .505, .165)), 0, 'glass'), ('side', rect(.545, .895, .145, .335), .03, 'glass')]

    skin = lambda x, y: tuple(float(q) for q in b.at(*b.find('top', (x, y)))); M0, M1 = (1.715, 0, .925), (1.845, .365, .905)
    f1 = [skin(*p) for p in even([(1.475, 0), (1.655, .385)], 5)]; f2 = [skin(*p) for p in ((1.655, .385), (1.69, .475), (1.76, .54), (1.835, .570), (1.90, .574))]
    front = net('front', [f1, even([M0, M1], 5)], 4, 4, windows=[('net', ((.10, .065), (.10, .93), (.92, .92), (.92, .065)), .012, 'glass')])
    A = [skin(1.90, .574), (2.025, .423, .925), (2.04, .345, 1.020), (2.04, .25, 1.062), (2.04, .13, 1.098), (2.04, 0, 1.110)]
    q = lambda a, c, t, o=0: tuple(a[i]+(c[i]-a[i])*t+(0, o, 0)[i] for i in range(3)); corner = net('corner', [[f2[0], M1], [f2[1], q(M1, A[1], .25)], [f2[2], q(M1, A[1], .5)], [f2[3], q(M1, A[1], .75)], [A[0], A[1]]], 5, 4, windows=[('net', ((.10, .10), (.10, .90), (.88, .93), (.92, .09)), .015, 'glass')])
    m = even([M1, M0], 8); a = even(A[1:], 8); r1 = [tuple(p+(z-p)*t+np.array((0, 0, h*k))) for t, h in ((.35, .040),) for k, p, z in zip((0, .3, .55, .75, .88, .96, 1, 1, 1), m, a)]; brow = net('brow', [m, r1, a], 3, 7, windows=[('top', ((1.758, .022), (1.872, .335), (2.012, .335), (2.012, .022)), .012, 'glass')])
    hoop = lambda x, fy, *p: [skin(x, fy)]+[(x, *t) for t in p]; tail = [skin(*p) for p in ((3.640, .095), (3.660, .075), (3.673, .058), (3.686, .038), (3.696, .018), (3.70, 0))]
    rows = [A, hoop(2.35, .558, (.430, .930), (.350, 1.026), (.25, 1.070), (.13, 1.106), (0, 1.118)), hoop(2.70, .522, (.425, .925), (.345, 1.014), (.25, 1.056), (.13, 1.090), (0, 1.102)), hoop(3.0, .452, (.375, .908), (.305, .978), (.22, 1.018), (.11, 1.044), (0, 1.053)),
            hoop(3.25, .365, (.297, .888), (.245, .936), (.175, .970), (.09, .990), (0, .996)), hoop(3.45, .245, (.200, .873), (.166, .902), (.12, .924), (.06, .939), (0, .944)), hoop(3.58, .150, (.125, .863), (.103, .880), (.075, .893), (.04, .902), (0, .905)), tail]
    pane = lambda *p, r=.018: ('side', p, r, 'glass'); roof = lambda *p: ('top', p, 0, 'glass')
    h = net('hood', rows, 26, [0, .07, .14, .21, .28, .35, .42, .47, .53, .60, .73, .87, 1], windows=[pane((1.925, .600), (2.045, .892), (2.680, .892), (2.680, .605)), pane((2.750, .612), (2.750, .888), (3.215, .868), (3.215, .715), (3.0, .658)), pane((3.285, .738), (3.285, .866), (3.50, .848), (3.55, .840)),
        ('side', ((2.075, .945), (2.075, 1.002), (2.680, 1.000), (2.680, .943)), .008, 'glass'), ('side', ((2.75, .938), (2.75, .990), (3.215, .925), (3.215, .905)), .006, 'glass'),
        roof((2.062, 0), (2.062, .322), (2.670, .322), (2.670, 0)), roof((2.730, .018), (2.730, .315), (3.0, .278), (3.225, .225), (3.225, .018)), roof((3.285, .018), (3.285, .212), (3.45, .142), (3.60, .080), (3.62, .018))])
    brow.short, corner.short = .055, .055
    stand(b, front, 'top', True); stand(b, corner, 'top'); stand(b, h, 'top')
    # the blisters of the side windows, blown out of the pane
    calm = Patch('hood', h.P.copy(), h.U, h.W, h.us, h.vs)
    for i in range(h.P.shape[0]):
        for j in range(h.P.shape[1]): h.P[i, j, 1] += blister(h.P[i, j, 0], h.P[i, j, 2])
    hood = Patch('hood', h.P, h.U, h.W, h.us, h.vs, h.windows)
    feet = [tuple(p[:2]) for p in (*(front.at(0, v) for v in front.vs), *(corner.at(u, 0) for u in corner.us[1:]), *(hood.at(u, 0) for u in hood.us[1:]))]; feet += [p[:2] for p in tail[1:]]
    op = [b.find('top', p) for p in feet]; op = [(u/b.U, v/W) for u, v in op]; b.windows.append(('net', op+[(op[-1][0], 1.1), (op[0][0], 1.1)], 0, 'opening'))
    top = skin(L, .02)[2]; return dict(L=L, body=b, patches=[front, corner, brow, hood], sill=None, foot=f1+f2[1:], top=[M0, M1], rear=[(.02, top), (0, top)], node=0., dome=None, calm=calm)

BL = np.array(((2.015, 0, .745), (2.03, .055, .745), (2.05, .085, .745), (2.10, .118, .745), (2.2, .140, .745), (2.3, .140, .745), (2.4, .120, .748), (2.5, .088, .752), (2.6, .047, .758), (2.69, 0, .762)))      # x, half its height, its middle line
def blister(x, z):
    r, c = np.interp(x, BL[:, 0], BL[:, 1], 0, 0), np.interp(x, BL[:, 0], BL[:, 2]); return 0. if r <= .002 else .135*(r/.14)*max(0, 1-((z-c)/r)**2)**.6

def furnish(s):
    """Furniture; returns the seats: (name, eyes (x, side, up), looks aft?). As many as the real crew of this piece."""
    from big_cockpits import S, office, V
    b = s.off; xp = 1.93; fl = -.27; px, py, ez = 2.34, -.235, .83; nx, ny = 2.50, .235; top = lambda t: (.495*t, .625-.085*t**2)
    s.floor(1.62, 2.95, fl, n=5); s.wall(1.61, -.80, fl); s.coaming(xp, top)
    # the panel: deep in front of the pilot, shallow in front of the navigator, where the way into the nose is open
    p = [(-top(t)[0], top(t)[1]) for t in (1, .8, .6, .4, .2, 0)]+[top(t) for t in (.2, .4, .6, .8, 1)]+[(.50, .40), (.05, .38), (.05, .06), (-.52, .06)]; b.sheet(S('crackle'), [(xp, y, z) for y, z in p], (1, 0, 0)); b.sheet(S('dark'), [(xp-.02, y, z) for y, z in p], (-1, 0, 0))
    b.block(S('black'), xp+.001, xp+.010, py-.135, py+.135, .305, .515, skip='f')
    for i, n in enumerate(('airspeed', 'horizon', 'climb', 'altimeter', 'compass', 'turn')): s.dial(n, xp+.011, py+(i % 3-1)*.086, .462-(i//3)*.098, .038)
    for n, y, z, r in (('rpm', -.02, .53, .036), ('rpm', -.02, .44, .036), ('boost', -.02, .35, .034), ('boost', -.02, .265, .034), ('oxygen', -.44, .40, .032), ('clock', -.44, .32, .032), ('temp', -.36, .235, .030), ('temp', -.28, .235, .030), ('oilpress', -.36, .16, .030), ('oilpress', -.28, .16, .030), ('volts', -.12, .20, .032),
                       ('fuel', .12, .54, .032), ('fuel', .20, .53, .032), ('fuel', .28, .52, .032), ('volts', .36, .50, .030), ('oxygen', .43, .47, .030)): s.dial(n, xp+.002, y, z, r)
    s.card('switches', xp+.006, .09, .36, .41, .47); s.card('switches', xp+.006, -.50, -.40, .10, .25)
    b.block(S('black'), xp-.02, xp+.16, -.085, .035, .03, .215); s.levers(xp+.06, -.045, .20, ('black', 'black'), .030, .13); s.levers(xp+.12, -.025, .20, ('red', 'red', 'yellow'), .026, .08)      # throttles, propellers, mixture
    s.yoke(2.06, py, .30, fl, .05); [b.block(S('steel'), 1.90, 1.93, py+y-.05, py+y+.05, fl+.08, fl+.22, lean=-.03) for y in (-.13, .13)]
    s.seat(px, py, ez, 'green', w=.195, floor=fl); s.seat(nx, ny, ez, 'green', w=.185, high=.46, floor=fl)
    b.block(S('steel'), 2.565, 2.58, py-.19, py+.19, .05, .66); b.block(S('leather'), 2.54, 2.565, py-.085, py+.085, .64, .80); b.block(S('steel'), 2.565, 2.58, py-.10, py+.10, .66, .83)      # armour behind the pilot
    w = s.fit(2.05, 2.42, .10, .36); b.block(S('crackle'), 2.05, 2.42, w-.09, w, .10, .36); [s.off.tube(S(c), [(x, w-.115, .29), (x, w-.09, .29)], .020, 8) for x, c in ((2.12, 'red'), (2.20, 'red'), (2.28, 'black'), (2.36, 'black'))]      # the navigator's switch box on the wall
    b.block(S('black'), 2.05, 2.40, -w, -w+.08, .08, .26); s.levers(2.22, -w+.04, .26, ('green',), tall=.07)
    # behind the seats: the spar's bulkhead, a shelf under the canopy's tail with the radio sets
    s.wall(2.94, -.835, .555); up = .545; s.floor(2.95, 3.78, up, n=4)
    b.block(S('black'), 2.99, 3.24, -.33, -.03, up, .80); b.block(S('crackle'), 2.99, 3.24, .02, .32, up, .77); b.block(S('green'), 3.30, 3.46, -.14, .14, up, .80)
    for y, z in ((-.27, .74), (-.18, .74), (-.09, .74), (-.25, .62), (-.11, .62), (.08, .71), (.17, .71), (.26, .71), (.17, .61)): b.tube(S('steel'), [(2.99, y, z), (2.972, y, z)], .024, 10)
    e = [(s.wide(3.785, z)+.010, z) for z in (.70, .78, .83)]; s.wall(3.785, -.83, .60, False, top=e+[(0, .852)])
    b.tube(S('yellow'), [(2.84, -.42, fl), (2.84, -.42, .25)], .065, 10); b.tube(S('yellow'), [(2.84, -.27, fl), (2.84, -.27, .25)], .065, 10)
    # nose: the navigator's couch for aiming, bomb sight, its switches
    f2 = -.42; s.floor(.85, 1.60, f2, 'wood', 4); b.block(S('leather'), .95, 1.56, -.20, .20, f2, f2+.06); b.block(S('leather'), .84, .95, -.13, .13, f2+.04, f2+.12)
    b.block(S('black'), .52, .66, -.09, .09, -.36, -.20); b.tube(S('black'), [(.59, 0, -.20), (.62, 0, -.03)], .045, 10); b.tube(S('steel'), [(.60, 0, -.36), (.62, 0, -.52)], .03, 8); b.tube(S('brass'), [(.59, .09, -.27), (.59, .13, -.27)], .035, 10)
    w = s.fit(.98, 1.34, -.12, .10); b.block(S('crackle'), .98, 1.34, w-.10, w, -.12, .10); s.levers(1.10, w-.05, .10, ('red', 'black'), tall=.07); w = s.fit(1.0, 1.3, -.20, .05); b.tube(S('yellow'), [(1.0, -w+.075, -.10), (1.35, -w+.075, -.10)], .06, 10)
    return [('Pilot', (px, py, ez), False), ('Navigator', (nx, ny, ez), False)]

def outside(s, P):
    """What stands on the outside besides the skin and frames; P(name) is a plain material of the cockpit's own picture."""
    b = s.body; up = lambda x, y, o=.0: tuple(np.array(b.at(*b.find('bottom', (x, abs(y)))))*(1, 1 if y >= 0 else -1, 1)-np.array((0, 0, o)))
    # crew door in the belly, on the right side only, with its round window
    c = [(1.62, .04), (1.62, .50), (1.66, .54), (2.12, .54), (2.16, .50), (2.16, .04), (2.12, .012), (1.66, .012), (1.62, .04)]; r = [up(*p) for a, d in zip(c, c[1:]) for p in even((a, d), max(1, round(math.dist(a, d)/.09)))[:-1]]; s.fr.tube(P('dark'), r+r[:1], .0035, 4)
    o = [(1.985+.148*math.cos(t), .275+.148*math.sin(t)) for t in np.linspace(0, 2*math.pi, 25)]; s.fr.tube(P('plain'), [up(*p) for p in o], .006, 5); s.fr.sheet(P('dark'), [up(*p, .003) for p in o[:-1]], (0, 0, -1))
    # the bump on the tip and the small air scoop on the crown
    s.fr.tube(P('dark'), [(-.012, 0, -.03), (.028, 0, -.03)], .022, 10); z = s.outline(1.2)[-1][1]; s.fr.tube(P('plain'), [(1.10, 0, z-.030), (1.15, 0, z-.008), (1.21, 0, z), (1.28, 0, z-.010)], .026, 10)
    # rims of the blisters
    X = 2.3525-.3375*np.cos(np.linspace(.12, math.pi-.05, 22)); R = []
    for g in (1, -1): R += [s.q['calm'].at(*s.q['calm'].find('side', (x, np.interp(x, BL[:, 0], BL[:, 2])+g*np.interp(x, BL[:, 0], BL[:, 1])))) for x in X[::g]]
    for m in (1, -1): s.fr.tube(P('plain'), [(p[0], m*(p[1]-.002), p[2]) for p in R+R[:1]], .0032, 4)

# what the .cfg needs; weight and cost are estimates. hatch = (x, up) of the way in on the left, lamps = (x, side, up, reach), wall = color of the lining
CREW = dict(title='de Havilland Mosquito B.IV Cockpit', kg=480, cost=500, entry=3400, size='size1', hatch=(1.75, -.05), lamps=((2.35, 0, .98, 1.5), (1.1, 0, .35, 1.3)),
  tags='mosquito mossie de havilland dh.98 dh98 rolls-royce merlin light medium bomber british raf wooden cockpit nose canopy pilot command',
  text="The nose of the Mosquito B.IV, the wooden bomber that outran the fighters: a clear tip with an oval aiming pane, and a low canopy with a blister on each side to look back and down. The pilot sits on the left, the navigator beside him on the right and a little further back; to drop the bombs he crawls into the nose. The rear end is the real fuselage.", crew='Room for two kerbals: pilot and navigator.', wall=(104, 122, 92))
