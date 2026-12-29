"""Boeing B-17G: shape off the drawing, furniture and data. Loaded by big_shapes.py and big_cockpits.py; see toolkit/README.md, Medium and heavy cockpits."""
from big_shapes import *

# ---- Boeing B-17G. A. Granger's 1:72 sheets, 218.7 points a metre by their own scale bar; reference line = the fuselage's circle centre. Built without cheek guns, chin and top turret
CHIN = (1.27, -.945, .47)                               # empty mount for a chin turret: x, height of its flat underside, radius
def shape():
    L = 4.885; X = (0, .02, .08, .15, .25, .5, .79, 1.0, 1.25, 1.5, 1.75, 2.0, 2.5, 3.0, 3.5, 4.0, L); T = {}
    T['top'], T['bot'], T['half'] = tab(X, (.08, .20, .31, .37, .44, .59, .705, .775, .855, .925, .98, 1.025, 1.105, 1.155, 1.18, 1.19, 1.19), (.08, -.03, -.10, -.16, -.25, -.46, -.70, -.785, -.87, -.935, -.985, -1.025, -1.085, -1.125, -1.155, -1.165, -1.165), (0, .13, .235, .305, .395, .56, .715, .80, .875, .94, .985, 1.03, 1.105, 1.15, 1.175, 1.18, 1.18))
    T['wide'] = ((0, .08), (.25, .05), (.79, 0), (L, 0)); T['cs'] = ((0, 0), (.02, .06), (.08, .11), (.25, .19), (.5, .30), (.79, .41), (1.2, .45), (1.7, .48), (L, .5)); T['n'] = ((0, 2), (3, 2), (3.5, 2.08), (L, 2.08))
    f = {c: PchipInterpolator(*np.array(T[c]).T) for c in ('bot', 'half', 'cs')}; ov = lambda x: float(f['bot'](x)*math.sqrt(1-(f['cs'](x)/f['half'](x))**2))
    T['cu'] = ((0, .08), (.02, -.025), (.08, -.095), (.25, -.245), (.5, -.455), (.79, -.695), (1.0, -.72), *((x, ov(x)) for x in (1.7, 2.2, 3, 4, L))); T['flat'] = ((0, 1), (.8, 1), (1.7, 0), (L, 0)); T['crease'] = 1.35
    sill = [(3.06, 0), (3.20, .235), (3.335, .47), (3.47, .695), (3.60, .705), (4.2, .71), (L, .71)]; circle = lambda r, n=20: [(2.03+r*math.cos(2*math.pi*i/n), r*math.sin(2*math.pi*i/n)) for i in range(n)]
    half = [p for p in circle(.225, 40) if p[1] >= -1e-9]
    long = [(.82, .345, 2.0, .60, 3.1, .68), (.82, .61, 1.5, .80, 2.25, .91, 3.33, 1.02), (.82, .53, 1.5, .69, 2.25, .81, 3.4, .915, 3.95, .93, L, .96), (1.48, .585, 2.25, .69, 3, .75, L, .80), (1.48, .455, 2.25, .53, 3.74, .595, L, .62), (1.48, .21, 1.80, .225), (2.27, .235, 2.38, .24), (2.84, .255, L, .30), (1.48, 0, L, 0),
            (.82, -.155, 1.48, -.20, 2.06, -.24, 2.9, -.275, L, -.30), (.82, -.33, 1.48, -.42, 2.6, -.49, L, -.55), (1.14, -.53, 2.06, -.66, 3.1, -.745, L, -.80), (2.06, -.80, 2.9, -.87, L, -.94)][1:]
    b = body(T, L, [0, .0204, .042, .075, .13, .20, .29, .40, .52, .65, .765, .80, .95, 1.12, 1.30, 1.48, 1.68, 1.9, 2.15, 2.4, 2.65, 2.9, 3.15, 3.4, 3.65, 3.95, 4.25, 4.55, L], 5, 19,
        windows=[('net', rect(-.1, .765/L, -.1, 1.1), 0, 'glass'), ('side', ((1.13, .50), (1.42, .51), (1.42, .05), (1.24, .05), (1.10, .13), (1.075, .30)), .05, 'glass'), ('side', rect(1.84, 2.23, .06, .36), .075, 'glass'), ('side', rect(2.41, 2.80, .06, .36), .075, 'glass'),
                 ('top', ((.96, 0), (.96, .12), (1.34, .12), (1.34, 0)), 0, 'glass'), ('top', half, 0, 'hole'), ('bottom', [(CHIN[0]+x-2.03, y) for x, y in circle(CHIN[2], 48) if y >= -1e-9], 0, 'hole')],      # the last one: the belly behind the chin mount hangs lower than the mount, so it is cut out round it
       
        lines=[('side', curve(q), 1) for q in long]+[('side', ((x, a), (x, c)), 2) for x, a, c in ((.815, -.69, .70), (1.48, -.90, .90), (2.9, -1.05, 1.0), (4.2, -1.1, .96))]+[('side', ((2.06, -1.0), (2.06, -.24)), 1), ('side', ((3.38, .92), (3.34, 1.02)), 0),
               ('bottom', ((3.42, .20), (3.98, .20), (3.98, .72), (3.42, .72), (3.42, .20)), 1), ('bottom', ((1.6, .35), (L, .35)), 1)],
        rivets=[('side', ((x, a), (x, c))) for x, a, c in ((1.0, -.5, .7), (1.24, -.8, 0), (1.76, -.9, .95), (2.32, -1.0, 1.0), (2.6, -1.0, 1.05), (3.2, -1.05, .95), (3.55, -1.05, .9), (3.87, -1.05, .93), (4.5, -1.05, .95), (4.8, -1.05, .95))])
    op = [b.find('top', p) for p in even(sill, 24)]; op = [(u/b.U, v/b.W) for u, v in op]; b.windows += [('net', [(op[0][0], 1.1), *op, (1.05, op[-1][1]), (1.05, 1.1)], 0, 'opening')]      # past the crown: a strip of skin stayed there
    skin = lambda x, y: (x, y, float(b.at(*b.find('top', (x, y)))[2])); foot = [skin(*p) for p in even(sill[:4], 8)]; se = lambda x, y=.708: skin(x, y)
    H = lambda x: [se(x), (x, .672, 1.15), (x, .625, 1.40), (x, .612, 1.435)]; top = even([(3.32, 0, 1.425), (3.69, .612, 1.435)], 8)
    screen = net('screen', [foot, top], 5, 8, windows=[('net', ((.12, .055), (.12, .93), (.88, .915), (.88, .055)), .025, 'glass')])
    s0 = foot[-1]; q = lambda t: tuple(s0[i]+(top[-1][i]-s0[i])*t for i in range(3)); side = net('sides', [[s0, q(.40), q(.93), tuple(top[-1])], H(3.80), H(4.38), H(L)], 6, [0, .33, .66, .93, 1], windows=[('side', ((3.575, 1.05), (3.775, 1.395), (4.37, 1.395), (4.37, 1.05)), .035, 'glass'), ('side', rect(4.43, 4.83, 1.05, 1.395), .035, 'glass')], lines=[('side', ((4.40, 1.0), (4.40, 1.42)), 1)])
    arc = ((.612, 1.435), (.598, 1.475), (.555, 1.515), (.45, 1.543), (.25, 1.565), (0, 1.575)); rows = []
    for xc, zc, xe in ((3.32, 1.425, 3.69), (3.38, 1.487, 3.705), (3.47, 1.535, 3.735), (3.60, 1.563, 3.79), (3.82, 1.575, 3.92), (4.4, 1.575, 4.4), (L, 1.575, L)):
        k = (zc-1.425)/.15; rows.append([(xc+(xe-xc)*y/.612, y, 1.435-.010*(1-y/.612)*(1-k)+(z-1.435)*k) for y, z in arc])
    roof = net('roof', rows, 9, 9, windows=[('top', ((3.60, .25), (4.04, .25), (4.04, .54), (3.82, .54)), .04, 'glass')], lines=[('top', ((3.60, 0), (L, 0)), 1), ('top', ((4.2, 0), (4.2, .6)), 2)], smooth=True)
    stand(b, screen, 'top', True); stand(b, side, 'top')
    return dict(L=L, body=b, patches=[screen, side, roof], sill=sill, foot=foot, top=top, rear=[tuple(p[1:]) for p in H(L)]+list(arc[1:]), node=0., dome=(2.03, .225, 1.085, 1.215), spots=[('chin', CHIN[0], CHIN[1], (0, -1), 1)])


def furnish(s):
    """Furniture; returns the seats: (name, eyes (x, side, up), looks aft?). As many as the real crew of this piece."""
    from big_cockpits import S, office, V
    b = s.off; xp = 3.46; fl = -.27; ex, ez = 4.02, 1.235; top = lambda t: (.655*t, 1.075-.075*t**2)
    s.floor(3.32, 4.87, fl, n=4); s.wall(3.31, -.60, 1.0, top=[(.35, 1.04), (0, 1.07)]); s.coaming(xp, top)
    p = [(.70, .55), (.70, .95)]+[top(t) for t in (1, .8, .6, .4, .2, 0)]; b.sheet(S('crackle'), [(xp, y, z) for y, z in p+[(-y, z) for y, z in p[::-1] if y]], (1, 0, 0))
    for m in (1, -1):
        for i, n in enumerate(('airspeed', 'horizon', 'climb', 'altimeter', 'compass', 'turn')): s.dial(n, xp+.002, m*.42+(i % 3-1)*.112, .915-(i//3)*.115, .048)
        for i, n in enumerate(('clock', 'volts', 'oxygen')): s.dial(n, xp+.002, m*.42+(i-1)*.10, .685, .038)
        for i, n in enumerate(('rpm', 'boost')): s.dial(n, xp+.002, m*.17, .98-.108*i, .046)
        for i, n in enumerate(('oilpress', 'temp', 'fuel')): s.dial(n, xp+.002, m*.17, .775-.085*i, .035)
        for i, n in enumerate(('boost', 'temp')): s.dial(n, xp+.002, m*.058, .985-.10*i, .040)
        s.yoke(3.70, m*.42, .70, fl); s.seat(ex, m*.42, ez, 'green', floor=fl)
        for y in (.30, .54): b.block(S('steel'), 3.50, 3.53, m*y-.055, m*y+.055, fl+.10, fl+.26, lean=-.03); b.tube(S('steel'), [(3.50, m*y, fl+.02), (3.50, m*y, fl+.12)], .012, 6)
        yw = s.fit(3.85, 4.30, .42, .78); b.block(S('black'), 3.85, 4.30, m*yw-(.10 if m > 0 else 0), m*yw+(0 if m > 0 else .10), .42, .62); s.levers(4.0, m*(yw-.05), .62, ('red',), tall=.10)
    b.block(S('black'), xp+.02, 3.90, -.125, .125, fl, .46, lean=-.02); b.block(S('crackle'), xp, 3.86, -.125, .125, .46, .60, lean=-.10); s.card('switches', xp+.006, -.115, .115, .60, .69)      # pedestal: throttles, mixtures, turbo
    s.levers(3.70, 0, .59, ('black',)*4, .050, .15); s.levers(3.81, 0, .56, ('red',)*4, .050, .09)
    b.block(S('black'), 3.72, 4.02, -.17, .17, 1.515, 1.545); s.card('switches', 3.70, -.15, .15, 1.44, 1.51); b.block(S('black'), 3.68, 3.70, -.16, .16, 1.435, 1.52)      # overhead panel
    # rear bulkhead with its door, the turret's drum behind the pilots left out
    r = [(max(0, y-.010), z-.010*(y < .3)) for y, z in s.q['rear']]; s.wall(4.873, -1.10, .95, False, top=r); b.block(S('green'), 4.843, 4.873, -.36, .36, fl+.02, 1.36, skip='k'); b.block(S('dark'), 4.838, 4.844, -.31, .31, fl+.08, 1.30, skip='k'); b.tube(S('steel'), [(4.828, .25, .45), (4.828, .25, .60)], .010, 6)
    for m in (1, -1): b.tube(S('yellow'), [(4.74, m*.50, .20), (4.74, m*.50, .72)], .065, 10)
    # nose compartment: bombardier with the bomb sight, navigator's table on the left
    f2 = -.62; s.floor(.92, 3.30, f2, 'wood', 8); s.seat(1.42, 0, .42, 'green', high=.42, floor=f2)
    b.block(S('black'), .78, .98, -.10, .10, -.52, -.34); b.tube(S('black'), [(.86, 0, -.34), (.84, 0, -.12)], .085, 12); b.block(S('steel'), .80, .96, .05, .17, -.28, -.14); b.tube(S('black'), [(.92, 0, -.14), (1.00, 0, -.02)], .032, 10); b.tube(S('brass'), [(.86, .17, -.21), (.86, .21, -.21)], .04, 10)
    w = s.fit(1.02, 1.42, -.30, .04); b.block(S('crackle'), 1.02, 1.42, -w, -w+.16, -.30, .04); [s.dial(n, 1.424, -w+.08, z, .036) for n, z in (('airspeed', -.03), ('altimeter', -.12))]; s.levers(1.12, -w+.10, .04, ('red', 'black'), tall=.09)
    for x0, x1 in ((1.90, 2.20), (2.20, 2.50)): w = s.fit(x0, x1, -.03, 0); b.block(S('wood'), x0, x1, -w, -.42, -.03, 0)
    w = s.wide(2.2, 0); b.face([b.at(x, y, .004) for x, y in ((1.97, -w+.12), (1.97, -.48), (2.45, -.48), (2.45, -w+.12))], [office('card', *q) for q in ((.05, .2), (.05, .8), (.95, .8), (.95, .2))], V((0, -1, 0)))
    b.tube(S('steel'), [(2.46, -.50, -.03), (2.46, -.50, f2)], .015, 6); s.seat(2.72, -.62, .42, 'green', high=.36, floor=f2); s.dial('compass', 1.905, -.60, .10, .05); b.block(S('black'), 1.86, 1.905, -.68, -.52, .0, .18)
    for x in (1.70, 2.10, 2.50): w = s.fit(x, x+.30, -.62, -.28); b.block(S('green'), x, x+.30, w-.24, w, -.62, -.28)                                    # ammunition boxes
    w = s.fit(2.9, 3.2, -.3, .25); [b.tube(S('yellow'), [(2.95+.14*i, w-.09, -.30), (2.95+.14*i, w-.09, .25)], .06, 10) for i in range(2)]
    return [('Pilot', (ex, -.42, ez), False), ('CoPilot', (ex, .42, ez), False), ('Bombardier', (1.42, 0, .42), False), ('Navigator', (2.72, -.62, .42), False)]

def outside(s, P):
    """What stands on the outside besides the skin and frames; P(name) is a plain material of the cockpit's own picture."""
    q = s.q; L = s.L
    s.fr.tube(P('metal'), [(3.06, 0, 1.165), (3.32, 0, 1.43)], .013, 6); v = s.body.crease[0][0]; e = [tuple(s.body.at(x, v)) for x in np.linspace(.13, .775, 12)]
    s.fr.tube(P('metal'), [(x, -y, z) for x, y, z in e[::-1]]+e, .007, 6)
    # flat round mount under the nose, closed, where the G has its chin turret: a turret of the mod snaps on there
    c, z, r = CHIN; n = 48; at = [(math.cos(2*math.pi*i/n), math.sin(2*math.pi*i/n)) for i in range(n)]; ring = lambda k, h: [(c+k*a, k*b, h) for a, b in at]; belly = [(x, y, float(s.body.at(*s.body.find('bottom', (x, abs(y))))[2])) for x, y, _ in ring(r, 0)]; low, flat, high = ring(r, z+.015), ring(r-.015, z), [(x, y, max(z+.015, h+.006)) for x, y, h in belly]        # it ends just inside the skin
    for i in range(n):
        j = (i+1) % n; o = (at[i][0]+at[j][0], at[i][1]+at[j][1], 0); s.fr.sheet(P('plain'), [high[i], high[j], low[j], low[i]], o); s.fr.sheet(P('metal'), [low[i], low[j], flat[j], flat[i]], (o[0], o[1], -2)); s.fr.sheet(P('metal'), [flat[i], flat[j], (c, 0, z)], (0, 0, -1)); s.lining.sheet(s.sw('inner'), [low[i], low[j], (c, 0, z+.015)], (0, 0, 1))
        if min(belly[i][2], belly[j][2]) < z+.015: s.fr.sheet(P('plain'), [(x, y, min(h, z+.015)) for x, y, h in (belly[i], belly[j])]+[low[j], low[i]], (-o[0], -o[1], 0))      # behind, the mount lies in a shallow well

# what the .cfg needs; weight and cost are estimates. hatch = (x, up) of the way in on the left, lamps = (x, side, up, reach), wall = color of the lining
CREW = dict(title='Boeing B-17G Flying Fortress Cockpit', kg=1150, cost=780, entry=5200, size='size2', hatch=(3.95, .75), lamps=((3.95, 0, 1.40, 1.9), (1.5, 0, .55, 2.0)),
  tags='b-17 b17 flying fortress boeing wright cyclone heavy bomber american usaaf eighth air force cockpit nose canopy pilot command',
  text="The nose of the B-17G, from its clear tip to the bulkhead behind the pilots: flight deck for two, and below it the bombardier behind his flat aiming pane and the navigator's table under the astrodome. This is a Fortress without cheek guns and chin turret, so the windows are clean; a turret snaps onto the round mount under the nose. The rear end is the real fuselage with the cabin roof running on.", crew='Room for four kerbals: two pilots, a bombardier and a navigator.', wall=(88, 98, 68))
