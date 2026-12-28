"""Consolidated B-24J Liberator: shape off the drawing, furniture and data. Loaded by big_shapes.py and big_cockpits.py; see toolkit/README.md, Medium and heavy cockpits."""
from big_shapes import *

# ---- B-24J. Polish 1:72 sheets (airwar.ru draw/b24), 161.6 points a metre by their own scale bar; reference line = the cross line of its sections a to d. Tip = the front of the lower nose.
# The nose turret (Emerson type) is part of the nose: a glazed hood standing on the flat deck of the lower nose, without its guns
LINE = -.55                                             # height of the widest place from section a on
SECT = {  # x: points (side, up) of the upper and the lower half, off the sections; the ends are the half width at LINE and the crown or belly
    1.15: (((.614, -.45), (.604, -.171), (.553, -.037), (.47, .076), (.346, .159), (.223, .20)), .216, .614, ((.608, -.82), (.577, -1.171), (.522, -1.439), (.429, -1.563), (.285, -1.656)), -1.697),
    2.105: (((.80, -.264), (.769, .004), (.717, .21), (.635, .293), (.47, .365)), .406, .814, ((.806, -.82), (.775, -1.09), (.728, -1.305), (.614, -1.614), (.511, -1.728), (.346, -1.79)), -1.806),
    3.08: (((.93, -.264), (.903, .004), (.862, .169), (.759, .293), (.635, .386), (.346, .441)), .474, .94, ((.934, -.76), (.903, -1.07), (.82, -1.377), (.676, -1.707), (.553, -1.80), (.346, -1.852)), -1.872),
    4.52: (((1.047, -.30), (1.03, 0), (.975, .365), (.80, .55), (.40, .66)), .69, 1.05, ((1.047, -.82), (1.006, -1.233), (.975, -1.48), (.893, -1.655), (.80, -1.78), (.614, -1.893), (.346, -1.955)), -1.975)}
def polar(pts, h, d):
    """Roundness of a quarter section: angle -> distance from the middle, both in shares of the half width and the height."""
    a = [(math.atan2(abs(z-LINE)/d, y/h), math.hypot(y/h, (z-LINE)/d)) for y, z in pts]; return PchipInterpolator(*zip((0, 1), *sorted(a), (math.pi/2, 1)))

def exact(n, turn=0):
    """A finder for nets whose rows lie at one x (or, turned, at one height): straight along the row, so windows on steep skin keep their shape."""
    at = n.P[:, 0, 2 if turn else 0]; old = n.find
    def find(view, p):
        if view == 'net' or turn and view != 'side': return old(view, p)
        a, t = (p[1], p[0]) if turn else p; i = float(np.interp(a, at, np.arange(len(at)))); j = min(int(i), len(at)-2); r = n.P[j]*(1-i+j)+n.P[j+1]*(i-j); q = r[:, 0 if turn else 2 if view == 'side' else 1]; v = np.linspace(0, n.W, len(q)); w = q.argmax()
        if view == 'top': q, v = q[w:][::-1], v[w:][::-1]
        elif view == 'bottom': q, v = q[:w+1], v[:w+1]
        return i/(len(at)-1)*n.U, float(np.interp(t, np.maximum.accumulate(q)+np.arange(len(q))*1e-9, v))
    n.find = find

def shape():
    L = 4.52; T = {}; root = lambda t: (lambda f: lambda x: float(f(math.sqrt(x))))(PchipInterpolator(np.sqrt([p[0] for p in t]), [p[1] for p in t]))
    top = root(((0, -.70), (.008, -.664), (.4, -.66), (.79, -.66), (.83, -.645), (.87, -.60), (.92, -.51), (.965, -.32), (.985, -.05), (1.01, .10), (1.09, .21), (1.21, .264), (1.35, .313), (1.6, .35), (1.89, .384), (2.1, .404), (3.08, .468), (3.5, .53), (L, .69)))
    bot = root(((0, -.70), (.005, -.80), (.02, -.90), (.06, -1.0), (.12, -1.07), (.2, -1.13), (.4, -1.27), (.6, -1.41), (.8, -1.55), (1.0, -1.69), (1.17, -1.808), (1.22, -1.833), (1.35, -1.842), (2.1, -1.862), (2.45, -1.868), (3.08, -1.92), (3.85, -1.985), (L, -1.994)))
    ring_ = lambda x: .56*(1-((.555-x)/.555)**2.35)**(1/2.35); half = root(((0, 0), *((x, ring_(x)) for x in (.003, .01, .02, .04, .08, .14, .22, .32, .45)), (.6, .56), (.8, .566), (1.21, .62), (2.105, .814), (3.08, .94), (3.8, 1.01), (L, 1.05))); wide = root(((0, -.70), (.02, -.74), (.80, -.74), (.98, LINE), (L, LINE)))
    t = np.linspace(0, math.pi/2, 91); boxy = lambda n: (np.abs(np.cos(t))**n+np.abs(np.sin(t))**n)**(-1/n); X = [0, .55, 1.0, *SECT]
    up = [boxy(2.6), boxy(10), polar(*[SECT[1.15][i] for i in (0, 2)], SECT[1.15][1]-LINE)(t)]+[polar(u, h, c-LINE)(t) for u, c, h, _, _ in SECT.values()]; low = [boxy(2.3), boxy(2.3), boxy(2.7)]+[polar(l, h, LINE-b)(t) for _, _, h, l, b in SECT.values()]; up, low = PchipInterpolator(X, up), PchipInterpolator(X, low)
    def ring(x):
        h, w, a, b = max(half(x), 1e-4), wide(x), top(x), bot(x); u, l = up(x), low(x); return [(h*r*math.cos(q), w-(w-b)*r*math.sin(q)) for r, q in zip(l[::-1], t[::-1])], [(h*r*math.cos(q), w+(a-w)*r*math.sin(q)) for r, q in zip(u, t)]
    C, R = 97, 453; v0, v1 = (max(length(ring(x)[i]) for x in np.linspace(1.3, L, 9)) for i in (0, 1)); W = v0+v1; c0 = round((C-1)*v0/W); v0 = c0/(C-1)*W; P = []
    for x in np.linspace(0, L, R): a, b = ring(max(x, 1e-5)); P.append([(x, max(0, y), z) for y, z in np.vstack([even(a, c0), even(b, C-1-c0)[1:]])])
    # deck and turret: rows from the ring on the deck to the ridge
    hood = []; prof = ((-.70, .035, 1.10, .53), (-.35, .036, 1.10, .53), (-.05, .038, 1.095, .525), (.06, .045, 1.09, .505), (.15, .058, 1.08, .465), (.22, .085, 1.06, .405), (.27, .13, 1.0, .33), (.305, .19, .925, .245), (.33, .28, .84, .15), (.343, .40, .72, 0))
    for z, a, c, h in prof: h *= .98; q = np.linspace(0, math.pi, 73); r = (np.abs(np.cos(q))**2.35+np.abs(np.sin(q))**2.35)**(-1/2.35); hood.append(even([((a+c)/2-(c-a)/2*k*math.cos(w), max(0, h*k*math.sin(w)), z) for k, w in zip(r, q)], 48))
    turret = net('turret', hood, 7, 16, R=73, C=121)
    turret.N[-2:] = (0, 0, 1); turret.N[:, (0, -1), 1] = 0; turret.N /= np.linalg.norm(turret.N, axis=2, keepdims=True)
    exact(turret, 1)
    def pick(n, pts, u1=1., v1=.5):
        """u, v shares of points (side, up) seen from the front."""
        A = n.P[:int(u1*len(n.P)), :int(v1*n.P.shape[1])]; o = []
        for y, z in pts: d = (A[..., 1]-max(y, 0))**2+(A[..., 2]-z)**2; i, j = np.unravel_index(d.argmin(), d.shape); o.append((i/(len(n.P)-1), -.05 if y < 0 else j/(n.P.shape[1]-1)))
        return o
    front = lambda y, z0, z1: ('net', pick(turret, ((-1, z0), (y, z0), (y, z1), (-1, z1))), .012, 'glass')
    (ua, va), (_, vb), (ub, _) = [(u/turret.U, v/turret.W) for u, v in (turret.find('side', q) for q in ((.21, -.03), (.985, -.03), (.6, .268)))]
    turret.windows = [front(.185, -.055, .235), front(.185, -.40, -.125), ('net', ((ua, va), (ub, va+.012), (ub, vb), (ua, vb)), .05, 'glass'), ('side', ((.45, -.12), (.985, -.12), (.985, -.60), (.45, -.60)), .025, 'glass')]
    slot = pick(turret, ((.285, -.47), (.285, .0), (.375, .0), (.375, -.47), (.285, -.47))); turret.lines = [('net', slot, 0), ('side', ((.02, -.645), (1.09, -.645)), 1), ('net', ((0, slot[0][1]-.018), (.93, slot[0][1]-.018)), 0)]; turret.rivets = [('side', ((.41, -.60), (.41, -.12)))]
    # the body with its windows; skin(x, y or z)
    long = [(1.21, -.576, L, -.576), (.90, -.69, 1.21, -.69), (1.71, -1.12, 2.54, -1.225, 3.85, -1.30), (1.21, -1.20, 1.71, -1.32, 2.54, -1.48, 3.85, -1.64), (3.93, -1.565, L, -1.53), (1.72, .004, 2.6, .085, 3.44, .17), (2.11, -.025, 3.25, .09), (3.27, .062, 3.75, .127), (.21, -1.113, 1.21, -1.113)]
    b = Patch('body', P, L, W, [0, .010, .022, .042, .07, .11, .16, .22, .30, .40, .50, .60, .70, .79, .82, .85, .885, .92, .955, .975, .99, 1.01, 1.05, 1.12, 1.21, 1.4, 1.65, 1.9, 2.2, 2.5, 2.8, 3.1, 3.4, 3.75, 4.12, L], [*np.linspace(0, v0, 11), *np.linspace(v0, W, 11)[1:]], crease=((v0, 1.05), (v0+(W-v0)*.13, .80))); exact(b)
    x = b.P[..., 0]; mid = np.stack([x+.3*(x < 1.3), 0*x, np.array([wide(max(q, 1e-5)) for q in x[:, 0]])[:, None]-.1+0*x], 2); b.N[1:][((b.N*(b.P-mid)).sum(2) < 0)[1:]] *= -1      # the deck lies below the reference line but still faces up
    hole = [(x, y-.05) for x, y, _ in turret.P[0][::6] if .09 < x < .80 and y > .06]; hole = [(hole[0][0], -.0), *hole, (hole[-1][0], 0)]
    pane = {.30: .10, .36: .19, .47: .25, .62: .27, .78: .255, .92: .20, 1.03: .12}; foot_z = lambda x, y: float(b.at(*b.find('bottom', (x, y)))[2])
    b.windows = [('top', hole, 0, 'hole'), ('bottom', [(.30, 0), *pane.items(), (1.03, 0)], 0, 'glass'), ('side', ((.47, -1.175), (1.135, -1.175), (1.155, -1.58), (1.125, foot_z(1.125, .33)), (.90, foot_z(.90, .33)), (.70, foot_z(.70, .345))), .02, 'glass'),
                 ('side', ((1.31, -1.375), (1.67, -1.455), (1.655, -1.665), (1.315, -1.645)), .03, 'glass'), ('side', rect(1.80, 1.972, -.475, -.12), .03, 'glass'), ('side', rect(.30, .52, -1.07, -.885), .02, 'glass'), ('side', rect(.665, .885, -1.075, -.945), .02, 'glass'), ('side', rect(.985, 1.165, -.873, -.735), .02, 'glass')]
    b.lines = [('side', curve(q), 1) for q in long]+[('side', ((x, a), (x, c)), n) for x, a, c, n in ((1.21, -1.80, .24, 2), (1.685, -1.31, -.585, 1), (2.096, -.576, -.03, 1), (3.854, -1.95, .23, 2))]
    b.lines += [('side', ((4.36, .30), (3.86, -1.93)), 1), ('side', ((1.56, .31), (1.565, .20), (1.585, .11), (1.625, .045), (1.67, .015), (1.72, .004)), 1), ('side', ((2.53, -1.483), (2.44, -1.83)), 1), ('side', ((3.75, .127), (3.75, .22)), 0), ('side', ((2.98, -.66), (3.38, -.66), (3.38, -.77), (2.98, -.77), (2.98, -.66)), 0), ('bottom', ((2.55, 0), (2.55, .36), (3.80, .36), (3.80, 0)), 1), ('bottom', ((1.3, .40), (2.55, .47), (L, .53)), 1)]
    b.rivets = [('side', ((x, a), (x, c))) for x, a, c in ((.93, -1.10, -.70), (1.45, -1.15, .24), (1.95, -1.3, -.55), (2.35, -1.75, .10), (2.6, -1.75, .10), (2.85, -1.8, .12), (3.1, -1.8, .13), (3.35, -1.85, .15), (3.6, -1.85, .10), (4.1, -1.9, .2), (4.4, -1.9, .3))]
    # flight deck: windscreen, side windows and roof
    skin = lambda x, y=None, z=None: tuple(float(q) for q in b.at(*(b.find('top', (x, y)) if z is None else b.find('side', (x, z)))))
    base = [(3.13, 0), (3.135, .20), (3.29, .50), (3.46, .80)]; corner = skin(3.47, z=.235); foot = [skin(*p) for p in base]+[corner]; sill = [(3.47, .235), (3.9, .30), (L, .385)]
    head = [(3.46, 0, .815), (3.465, .195, .81), (3.545, .555, .755), (3.64, .665, .722), (3.675, .715, .69)]
    def par(a, c, n): return [tuple(np.array(a)+(np.array(c)-a)*i/n) for i in range(n)]
    F = [q for a, c, n in zip(foot, foot[1:], (3, 5, 4, 2)) for q in par(a, c, n)]+[foot[-1]]; H = [q for a, c, n in zip(head, head[1:], (3, 5, 4, 2)) for q in par(a, c, n)]+[head[-1]]; F = [skin(p[0], p[1]) for p in F[:-2]]+F[-2:]
    screen = net('screen', [F, H], 3, 9, C=169); g = screen.W; vv = [np.mean([length(r[:i+1]) for r in (F, H)])/g for i in (3, 8, 12)]; screen.vs = [g*v for v in (0, vv[0]/2, vv[0], *np.linspace(vv[0], vv[1], 4)[1:], (vv[1]+vv[2])/2, vv[2], 1)]
    screen.windows = [('net', ((.12, -.05), (.12, vv[0]-.022), (.90, vv[0]-.022), (.90, -.05)), .015, 'glass'), ('net', ((.12, vv[0]+.022), (.12, vv[1]-.022), (.90, vv[1]-.022), (.90, vv[0]+.022)), .02, 'glass'), ('net', ((.14, vv[1]+.022), (.14, vv[2]+.02), (.86, vv[1]+.075), (.86, vv[1]+.022)), .010, 'glass')]
    S = lambda x, t: [skin(x, z=float(np.interp(x, *zip(*sill)))), t]; lift = lambda a, c, k=.018: [a, tuple(a[i]+(c[i]-a[i])*.33+(0, k*.8, 0)[i] for i in range(3)), tuple(a[i]+(c[i]-a[i])*.66+(0, k, 0)[i] for i in range(3)), c]
    side = net('sides', [lift(corner, head[-1], .0), lift(*S(3.90, (3.92, .72, .712))), lift(*S(4.22, (4.22, .72, .722))), lift(*S(L, (L, .72, .727)))], 6, [0, .3, .65, 1], windows=[('side', ((3.60, .365), (3.735, .665), (4.10, .675), (4.045, .435)), .035, 'glass'), ('side', ((4.085, .44), (4.14, .675), (4.42, .685), (4.355, .475)), .03, 'glass')], lines=[('side', ((3.5, .275), (L, .425)), 1)])
    arc = lambda x, k=0.: [(x, .72, .725), (x, .656, .787-k), (x, .53, .845-k), (x, .39, .89-k), (x, .20, .935-k), (x, 0, .950-k)]; mix = lambda p, q, t: tuple(np.array(p)*(1-t)+np.array(q)*t); hd = [head[4], head[3], head[2], mix(head[2], head[1], .46), head[1], head[0]]
    brow = [mix(p, q, .5) if i == 0 else tuple(np.array(mix(p, q, .5))+(0, 0, .022)) for i, (p, q) in enumerate(zip(hd, arc(3.74, .02)))]; a0 = arc(3.74, .02); a0[0] = (3.76, .72, .707); a1 = arc(4.05, .006); a1[0] = (4.05, .72, .717)
    RR = [hd, brow, a0, a1, arc(4.40), arc(L)]; rs = np.mean([[length(q[:i+1]) for i in range(6)] for q in RR], axis=0); rs = [float(v) for v in rs/rs[-1]]
    roof = net('roof', RR, 7, rs, smooth=True, windows=[('top', rect(x0, x1, y0, y1), .022, 'glass') for x0, x1 in ((3.775, 4.09), (4.135, 4.45)) for y0, y1 in ((.165, .335), (.395, .585))]+[('top', rect(x0, x1, -.05, .11), .022, 'glass') for x0, x1 in ((3.775, 4.09), (4.135, 4.45))]+[('top', ((3.52, -.05), (3.52, .165), (3.70, .165), (3.70, -.05)), .015, 'glass'), ('top', ((3.545, .225), (3.60, .49), (3.70, .49), (3.70, .225)), .015, 'glass')], lines=[('top', ((3.725, 0), (3.725, .70)), 0)])
    # neighbours share their edges exactly: the windscreen's head, and the rail over the side windows
    hy, rail = np.array(head).T, np.array((head[-1], (4.05, .72, .717), (4.40, .72, .725), (L, .72, .725))).T; [roof.P.__setitem__((0, slice(None), i), np.interp(roof.P[0, :, 1], hy[1], hy[i])) for i in (0, 2)]
    for A in (side.P[:, -1], roof.P[:, 0]): A[:, 1], A[:, 2] = np.interp(A[:, 0], rail[0], rail[1]), np.interp(A[:, 0], rail[0], rail[2])
    side.us = sorted({0., *(float(np.interp(x, side.P[:, -1, 0], np.linspace(0, side.U, len(side.P)))) for x in (3.86, 4.05, 4.22, 4.40)), side.U})
    op = [b.find('top', p[:2]) for p in F[:-2]]+[b.find('side', (p[0], p[2])) for p in F[-1:]]+[b.find('side', (x, float(np.interp(x, *zip(*sill))))) for x in np.linspace(3.6, L, 10)]; op = [(u/b.U, v/b.W) for u, v in op]+[(1.05, op[-1][1]/b.W), (1.05, 1.1), (op[0][0]/b.U, 1.1)]; b.windows.append(('net', op, 0, 'opening'))
    side.P[:, 0, 2] = np.interp(side.P[:, 0, 0], *zip(*sill)); stand(b, side, 'side')
    return dict(L=L, body=b, patches=[turret, screen, side, roof], sill=None, foot=foot, top=head, rear=[tuple(p[1:]) for p in lift(*S(L, (L, .72, .727)))]+[p[1:] for p in arc(L)[1:]], node=-.50, dome=(1.62, .25, .392, .555), apart=('turret',))


def furnish(s):
    """Furniture; returns the seats: (name, eyes (x, side, up), looks aft?). As many as the real crew of this piece."""
    from big_cockpits import S, office, V
    b = s.off; xp = 3.50; fl = -1.0; ex, ey, ez = 4.03, .44, .55; top = lambda t: (.82*t, .435-.12*t**2)
    s.floor(3.13, 4.505, fl, n=5); s.wall(3.10, -1.88, .24, top=[(.66, .355), (.35, .425), (0, .450)]); s.coaming(xp, top)
    p = [(.86, -.22), (.86, .10)]+[top(t) for t in (1, .8, .6, .4, .2, 0)]; b.sheet(S('crackle'), [(xp, y, z) for y, z in p+[(-y, z) for y, z in p[::-1] if y]], (1, 0, 0))
    for m in (1, -1):
        for i, n in enumerate(('airspeed', 'horizon', 'climb', 'altimeter', 'compass', 'turn')): s.dial(n, xp+.002, m*.46+(i % 3-1)*.112, .235-(i//3)*.115, .048)
        for i, n in enumerate(('clock', 'volts', 'oxygen')): s.dial(n, xp+.002, m*.46+(i-1)*.10, .005, .038)
        for i, n in enumerate(('rpm', 'boost')): s.dial(n, xp+.002, m*.17, .335-.108*i, .046)
        for i, n in enumerate(('oilpress', 'temp', 'fuel')): s.dial(n, xp+.002, m*.17, .13-.085*i, .035)
        for i, n in enumerate(('boost', 'temp')): s.dial(n, xp+.002, m*.058, .345-.10*i, .040)
        s.yoke(3.74, m*ey, .02, fl); s.seat(ex, m*ey, ez, 'green', floor=fl)
        for y in (-.12, .12): b.block(S('steel'), 3.50, 3.53, m*ey+y-.055, m*ey+y+.055, fl+.10, fl+.26, lean=-.03); b.tube(S('steel'), [(3.50, m*ey+y, fl+.02), (3.50, m*ey+y, fl+.12)], .012, 6)
        w = s.fit(3.85, 4.30, -.24, .0); b.block(S('black'), 3.85, 4.30, *sorted((m*w, m*(w-.11))), -.24, -.02); s.levers(4.0, m*(w-.055), -.02, ('red',), tall=.10)
    b.block(S('black'), xp+.02, 3.92, -.125, .125, fl, -.20, lean=-.02); b.block(S('crackle'), xp, 3.88, -.125, .125, -.20, -.06, lean=-.10); s.card('switches', xp+.006, -.115, .115, -.05, .04)      # pedestal: throttles, mixtures, turbo
    s.levers(3.72, 0, -.07, ('black',)*4, .050, .15); s.levers(3.83, 0, -.10, ('red',)*4, .050, .09)
    r = [(max(0, y-.012), z-.012) for y, z in s.q['rear']]; s.wall(4.508, -1.96, .32, False, top=r); b.block(S('green'), 4.478, 4.508, -.34, .34, fl+.02, .64, skip='k'); b.block(S('dark'), 4.473, 4.479, -.29, .29, fl+.08, .58, skip='k'); b.tube(S('steel'), [(4.463, .23, -.30), (4.463, .23, -.15)], .010, 6)
    for m in (1, -1): b.tube(S('yellow'), [(4.38, m*.62, fl), (4.38, m*.62, fl+.50)], .065, 10)
    # navigator between the nose and the flight deck, table under the window on the left
    f2 = -1.50; s.floor(1.98, 3.09, f2, 'wood', 5); s.seat(2.62, -.34, -.36, 'green', high=.36, floor=f2)
    for x0, x1 in ((1.80, 2.08), (2.08, 2.34)): w = s.fit(x0, x1, -.83, -.80); b.block(S('wood'), x0, x1, -w, -.14, -.83, -.80)
    w = s.wide(2.07, -.80); b.face([b.at(x, y, -.796) for x, y in ((1.84, -w+.10), (1.84, -.22), (2.30, -.22), (2.30, -w+.10))], [office('card', *q) for q in ((.05, .2), (.05, .8), (.95, .8), (.95, .2))], V((0, -1, 0)))
    for x in (1.82, 2.32): b.tube(S('steel'), [(x, -.17, -.83), (x, -.17, f2 if x > 2 else -1.76)], .015, 6)
    b.block(S('black'), 2.02, 2.07, -.62, -.36, -.62, -.42); [s.dial(n, 2.072, y, -.52, .05) for n, y in (('compass', -.55), ('altimeter', -.43))]; b.tube(S('steel'), [(2.045, -.49, -.62), (2.045, -.49, -.80)], .015, 6)
    for x in (2.15, 2.50): w = s.fit(x, x+.30, -1.50, -1.16); b.block(S('green'), x, x+.30, w-.24, w, -1.50, -1.16)                                    # ammunition boxes
    w = s.fit(2.84, 3.04, -1.1, -.5); [b.tube(S('yellow'), [(2.88+.14*i, w-.09, -1.10), (2.88+.14*i, w-.09, -.55)], .06, 10) for i in range(2)]
    # bombardier behind the aiming pane, under the turret
    f3 = -1.76; w = s.fit(1.24, 1.96, f3, f3)-.01; b.block(S('wood'), 1.24, 1.965, -w, w, f3, f3+.03); w = s.fit(1.97, 1.99, f3, f2); b.block(S('dark'), 1.965, 1.98, -w, w, f3, f2); s.seat(1.62, 0, -.95, 'green', high=.36, floor=-1.79)
    b.block(S('black'), 1.10, 1.28, -.10, .10, f3+.02, -1.52); b.tube(S('black'), [(1.18, 0, -1.52), (1.16, 0, -1.34)], .075, 12); b.block(S('steel'), 1.12, 1.26, .05, .17, -1.48, -1.36); b.tube(S('black'), [(1.23, 0, -1.36), (1.30, 0, -1.26)], .03, 10); b.tube(S('brass'), [(1.18, .17, -1.42), (1.18, .21, -1.42)], .04, 10)
    w = s.fit(1.26, 1.60, -1.30, -1.0); b.block(S('crackle'), 1.26, 1.60, -w, -w+.13, -1.30, -1.0); [s.dial(n, 1.604, -w+.065, z, .034) for n, z in (('airspeed', -1.07), ('altimeter', -1.16))]; s.levers(1.36, -w+.08, -1.0, ('red', 'black'), tall=.09)
    # gunner in the turret: seat, platform, sight and hand grips; the guns are left out
    c, f4 = .57, -1.04; n = 20; A = [(c+.33*math.cos(2*math.pi*i/n), .33*math.sin(2*math.pi*i/n)) for i in range(n)]; [b.sheet(S('steel'), [(x, y, f4-d) for x, y in A], (0, 0, o)) for d, o in ((0, 1), (.03, -1))]
    s.seat(.64, 0, .04, 'black', high=.40, w=.19, floor=f4); [b.tube(S('steel'), [(.80, m*.27, f4), (.80, m*.27, -.62), (.80, m*.42, -.58)], .018, 6) for m in (1, -1)]
    for m in (1, -1): b.block(S('black'), .22, .54, m*.30-.045, m*.30+.045, -.34, -.18); b.tube(S('steel'), [(.42, m*.30, -.34), (.46, m*.30, -.62)], .02, 6)
    b.tube(S('steel'), [(.24, -.30, -.36), (.24, .30, -.36)], .018, 6); b.block(S('black'), .17, .25, -.045, .045, -.40, -.27); b.block(S('leather'), .25, .275, -.055, .055, -.35, -.28); [b.tube(S('black'), [(.27, m*.10, -.50), (.29, m*.10, -.38)], .016, 6) for m in (1, -1)]; b.tube(S('steel'), [(.27, -.10, -.50), (.27, .10, -.50)], .012, 6)
    return [('Pilot', (ex, -ey, ez), False), ('CoPilot', (ex, ey, ez), False), ('NoseGunner', (.64, 0, .04), False), ('Bombardier', (1.62, 0, -.95), False), ('Navigator', (2.62, -.34, -.36), False)]

def outside(s, P):
    """What stands on the outside besides the skin and frames; P(name) is a plain material of the cockpit's own picture."""
    f = s.body; at = lambda z, y, d=.004: (lambda u: tuple(f.at(*u)-np.array((d, 0, d))))((lambda x: f.find('bottom', (x, y)))(float(np.interp(z, (-1.065, -.95), (.115, .040)))))
    rows = [[at(z, h*k) for k in (0, .5, 1)] for z, h in ((-.95, .135), (-1.01, .16), (-1.065, .19))]                       # small dark pane under the turret: too near the tip to be cut out of the skin
    for a, c in zip(rows, rows[1:]):
        for i in range(2):
            for m in (1, -1): s.fr.sheet(P('dark'), [(x, m*y, z) for x, y, z in (a[i], a[i+1], c[i+1], c[i])], (-1, 0, -.5))

# what the .cfg needs; weight and cost are estimates. hatch = (x, up) of the way in on the left, lamps = (x, side, up, reach), wall = color of the lining
CREW = dict(title='Consolidated B-24J Liberator Cockpit', kg=1450, cost=900, entry=5600, size='size2', hatch=(3.95, -.10), lamps=((4.0, 0, .80, 1.9), (2.2, 0, .20, 2.2), (.75, 0, .10, 1.6)),
  tags='b-24 b24 liberator consolidated pratt whitney twin wasp r-1830 heavy bomber american usaaf eighth fifteenth air force cockpit nose canopy pilot command',
  text="The deep nose of the B-24J, from the glazed turret on its front to the bulkhead behind the pilots. The gunner sits high in the turret, the bombardier lies below him behind the slanted aiming pane, the navigator works at his table under the astrodome, and the flight deck for two is above and behind them. The turret is fixed and comes without its guns. The rear end is the real fuselage with the cabin roof running on.", crew='Room for five kerbals: two pilots, a nose gunner, a bombardier and a navigator.', wall=(88, 98, 68))
