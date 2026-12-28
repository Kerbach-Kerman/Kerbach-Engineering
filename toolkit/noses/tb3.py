"""Tupolev TB-3 (4M-17F): shape off the drawing, furniture and data. Loaded by big_shapes.py and big_cockpits.py; see toolkit/README.md, Medium and heavy cockpits.
An open cockpit on a square, corrugated fuselage, so the skin is built here (skin_of) and not by body(): four strips from the belly's middle to the crown, split at the lower corner, the middle longeron and the upper longeron."""
from big_shapes import *

# ---- Tupolev TB-3 4M-17F. A. Radutsky's 1:100 and 1:50 sheets: nose with sections K, L, M (Tb3-2, 480 points a metre), side and front (Tb3-1, 237.5), plans (Tb3-3 and Tb3-4, 242). up = 0 lies half a metre below the upper longeron, the middle of the rear end
L, RIM, MID, R = 4.90, .50, -.44, 981                   # length, upper and middle longeron, rows of the net: one every 5 mm, so that the step behind the glazed chin (at STEP) is upright
STEP = 1.13; RAKE = .185; GUN = (.415, .345)            # frame behind the chin; how far the gunner's tub leans; ring of the nose gunner: x, radius of the opening
T = lambda q, root=False: (lambda f: lambda x: float(f(math.sqrt(max(0, x)) if root else x)))(PchipInterpolator(*np.array([(math.sqrt(a) if root else a, b) for a, b in q]).T, extrapolate=True))
plan = T(((0, 0), (.01, .089), (.03, .152), (.06, .211), (.10, .265), (.15, .312), (.2, .346), (.3, .40), (.4, .445), (.53, .485), (.78, .57), (1.13, .64), (1.58, .725), (2.15, .845), (2.84, .925), (3.31, .955), (3.75, .963), (L, 1.0)), True)
at_mid = T(((0, .82), (.53, .82), (STEP, .935), (1.58, 1), (L, 1))); at_low = T(((0, .83), (STEP, .83), (1.58, .873), (2.6, .955), (3.5, 1), (L, 1)))      # width at the middle longeron and the lower corner as shares of the width above
crown = lambda x: float(np.interp(x, *np.array(((0, RIM), (.90, RIM), (.935, .55), (1.0, .60), (1.06, .622), (STEP, .635), (3.31, .945), (3.55, .985), (4.0, 1.09), (4.5, 1.15), (L, 1.155))).T)); belly = lambda x: float(np.interp(x, (.6, STEP, 3.31, L), (-.98, -1.02, -1.163, -1.195)))
round_ = lambda x: float(np.interp(x, (1.1, 1.6, 3.3, L), (3, 3, 3.5, 3.8)))
def ledge(x): return plan(max(0, x-RAKE*float(np.interp(x, (.53, STEP), (1, 0)))))*at_mid(x)      # half width of the tub's flat underside

def half(x):
    """Half section in its four strips."""
    fade = float(np.interp(x, (.53, STEP), (1, 0))); h = plan(x); lean = RAKE*fade; side = []
    z0 = MID if x >= lean else RIM-(RIM-MID)*x/max(1e-9, lean)                            # the tub's front leans, so a cut near the tip only meets its upper part
    for z in np.linspace(z0, RIM, 40): t = (RIM-z)/(RIM-MID); side.append((plan(max(0, x-lean*t))*(1+(at_mid(x)-1)*t), z))
    H = crown(x)-RIM; n = round_(x); roof = [(h*max(0, math.cos(a))**(2/n), RIM+H*math.sin(a)**(2/n)) for a in np.linspace(0, math.pi/2, 160)] if H > 0 else [(h, RIM), (0, RIM)]
    if x < STEP-1e-6: e = side[0]; under = [(0, e[1]), (e[0]*.55, e[1])]; low = [(e[0]*.55, e[1]), e]
    else: b, z = h*at_low(x), belly(x); under = [(0, z), (b-.05, z), (b-.030, z+.004), (b-.015, z+.015), (b-.004, z+.030), (b, z+.05)]; low = [(b, z+.05), side[0]]
    return under, low, side, roof
def skin_of(windows, lines, rivets):
    N = (37, 29, 38, 46); rows = []; arc = [max(length(half(x)[i]) for x in (STEP, 2, 3, 4, L)) for i in range(4)]; W = sum(arc)
    N = [round(150*a/W) for a in arc]; N[3] = 150-sum(N[:3]); V_ = [W*n/150 for n in np.cumsum(N)]; S = []
    for x in np.linspace(0, L, R):
        q = half(x); S.append([length(p) for p in q]); rows.append([(x, *p) for p in np.vstack([even(p, n)[i > 0:] for i, (p, n) in enumerate(zip(q, N))])])
    xs = [0, .005, .015, .035, .065, .10, .145, RAKE, .24, .31, .40, .53, .66, .80, .90, .95, 1.0, 1.06, STEP, 1.35, 1.58, 1.8, 2.05, 2.4, 2.86, 3.31, 3.53, 3.75, 4.0, 4.25, 4.56, L]
    vs = [0]+[a+(b-a)*i/n for a, b, n in zip([0, *V_], V_, (2, 2, 4, 9)) for i in range(1, n+1)]
    p = Patch('body', rows, L, W, xs, vs, windows=windows, lines=lines, rivets=rivets, crease=tuple((v, L) for v in V_[:3])); p.joints = V_; p.arcs = np.array(S); return p

def waves(b, pitch=.065, n=8):
    """The corrugated skin, 65 mm from ridge to ridge, as narrow strips (outline in u, v; height -1 to 1) for big_cockpit_sheet.py; ridges run fore and aft."""
    out = []; A, B_, C_, D_ = b.joints
    def field(x0, n_, arc, v_of):
        X = [x for x in np.linspace(x0, L, 60)]; arc = [arc(x) for x in X]
        for k in range(int(max(arc)/pitch*n)):
            a, c = k*pitch/n, (k+1)*pitch/n; h = math.cos(2*math.pi*(k+.5)/n); lo = [(x, v_of(min(a, s), s)) for x, s in zip(X, arc)]; hi = [(x, v_of(min(c, s), s)) for x, s in zip(X, arc)]; out.append((lo+hi[::-1], h))
    S = lambda i: (lambda x: float(b.arcs[min(R-1, round(x/L*(R-1))), i]))
    field(STEP, n, S(0), lambda s, t: A*s/t); field(STEP, n, S(1), lambda s, t: B_-(B_-A)*s/t); field(.53, n, S(2), lambda s, t: C_-(C_-B_)*s/t); field(STEP, n, S(3), lambda s, t: D_-(D_-C_)*s/t); return out

def outwards(p, c):
    """Turns a patch's normals away from the point c; Patch itself takes for granted that a patch stands on top."""
    p.N[(p.N*(p.P-np.array(c))).sum(2) < 0] *= -1; return p
def shares(rows): w = np.mean([np.r_[0, np.cumsum(np.linalg.norm(np.diff(np.array(r), axis=0), axis=1))] for r in rows], axis=0); return w/w[-1]
def cell(u0, u1, v0, v1, a=.03, b=None): b = a if b is None else b; return ('net', ((u0+a, v0+b), (u0+a, v1-b), (u1-a, v1-b), (u1-a, v0+b)), .012, 'glass')

RIMLINE = ((3.54, .768), (3.60, .735), (3.68, .713), (3.75, .708), (3.84, .715), (3.92, .735), (4.04, .782), (4.15, .835), (4.25, .892), (4.35, .955), (4.42, 1.005), (4.47, 1.03))      # edge of the pilots' cockpit in the side view
def shape():
    ring = [(GUN[0]+GUN[1]*math.cos(2*math.pi*i/40), GUN[1]*math.sin(2*math.pi*i/40)) for i in range(21)]; ring[0] = (ring[0][0], 0); ring[-1] = (ring[-1][0], 0)
    win = [('side', ((.70, -.365), (1.07, -.365), (1.07, .135)), .012, 'glass'), ('side', rect(1.18, 1.53, -.085, .145), .02, 'glass'), ('side', rect(2.055, 2.385, -.085, .145), .02, 'glass'), ('side', ((1.17, -.49), (1.40, -.49), (1.285, -.71), (1.17, -.71)), .012, 'glass'), ('side', rect(4.60, 4.835, .215, .44), .02, 'glass'), ('top', [*ring, (GUN[0], -.02)][:21], 0, 'hole')]
    b = skin_of(win, [('side', ((.53, MID+.02), (.53, RIM-.02)), 2), ('side', ((STEP, MID), (STEP, RIM)), 1), ('side', ((3.31, -1.10), (3.31, .90)), 1), ('side', ((4.56, -1.12), (4.56, 1.0)), 1)],
        [('side', ((x, -1.0 if x > STEP else -.40), (x, .46))) for x in (1.58, 2.01, 2.45, 2.86, 3.73, 4.14)]+[('side', ((.09, RIM-.035), (.5, RIM-.035))), ('side', ((.26, MID+.035), (.5, MID+.035))), ('side', ((.32, .44), (.40, -.38)))])
    A, B_, C_, W = b.joints; full = B_
    b.lines += [('net', ((x/L, C_/W), (x/L, .999)), 1) for x in (.915, STEP, 3.31)]+[('net', ((4.56/L, C_/W), (4.56/L, .999)), 2), ('net', ((STEP/L, .001), (STEP/L, B_/W)), 1), ('net', ((3.31/L, .001), (3.31/L, A/W)), 1)]
    skin = lambda x, y: tuple(float(q) for q in b.at(*b.find('top', (x, y)))); b.waves = waves(b)
    # windscreens: one patch from the middle to the outer end, metal in the middle, three panes in front of each pilot
    foot = [skin(*p) for p in ((3.53, 0), (3.53, .20), (3.335, .32), (3.335, .70), (3.535, .885))]; top = [(3.60, 0, 1.10), (3.60, .20, 1.10), (3.55, .345, 1.18), (3.55, .70, 1.18), (3.645, .89, 1.03)]; f = shares((foot, top))
    screen = outwards(net('screen', [foot, top], 2, list(sorted({*f, (f[2]+f[3])/2})), windows=[cell(0, 1, f[1], f[2], .13, .022), cell(0, 1, f[2], f[3], .13, .020), cell(0, 1, f[3], f[4], .13, .026)]), (4.3, 0, .6)); stand(b, screen, 'top', True)
    # the glazed chin under the gunner's tub: floor, then the upright panes
    e = lambda x, y: (x, y, MID); z = belly(STEP); zb = -.985
    floor = [(STEP, 0, z), (STEP, .17, z), (STEP, .35, z), (STEP, .531, z)]; edge = [(.65, 0, zb), (.70, .17, zb), (.85, .35, zb-.008), (STEP-.004, .531, z)]; up = [e(.53, 0), e(.58, .20), e(.76, .41), e(STEP, ledge(STEP))]
    g = shares((floor, edge, up)); d1, d2 = [np.linalg.norm(np.array(p)-q, axis=1).mean() for p, q in ((floor, edge), (edge, up))]; k = d1/(d1+d2)
    chin = outwards(net('chin', [floor, edge, up], 5, list(g), windows=[cell(0, k, g[0], g[1], .035, .030), cell(0, k, g[1], g[2], .035, .030)]+[cell(k, 1, g[i], g[i+1], .035, .030) for i in range(3)]), (1.3, 0, -.6))
    # opening for the chin in the tub's underside, and the pilots' opening
    v = lambda x, y: B_*min(1, y/ledge(x)); line = even(up, 24); b.windows.append(('net', [(x/L, (v(x, y)+(.010 if x > .7 else 0))/W) for x, y, _ in line]+[((STEP+.010)/L, (B_+.010)/W), ((STEP+.010)/L, -.05), (line[0][0]/L, -.05)], 0, 'opening'))
    V_ = np.linspace(C_, W, 200); v_at = lambda x, z: float(np.interp(z, [b.at(x, q)[2] for q in V_], V_))
    rim = [b.find('top', tuple(p[:2])) for p in even(foot, 16)]+[(x, v_at(x, z)) for x, z in RIMLINE]; y_at = lambda x, y: float(np.interp(-y, [-b.at(x, q)[1] for q in V_], V_)); rim += [(x, y_at(x, y)) for x, y in ((4.515, .80), (4.545, .73), (4.558, .64), (4.56, .52), (4.56, .26))]+[(4.56, W)]
    b.windows.append(('net', [(u/L, q/W) for u, q in rim]+[(4.56/L, 1.05), (3.53/L, 1.05)], 0, 'opening'))
    # box under the belly with its forward pane
    low = lambda x: belly(x)+.025; rows = [[(1.18, 0, low(1.18)), (1.18, .19, low(1.18)), (1.18, .234, low(1.18)), (1.18, .235, low(1.18)+.004)]]+[[(x, 0, h), (x, .19, h), (x, .235, h+.045), (x, .235, max(low(x), h+.05))] for x, h in ((1.262, -1.40), (1.7, -1.40), (2.03, -1.385), (2.30, -1.335), (2.57, -1.26), (2.82, -1.19), (3.02, -1.142))]
    keel = outwards(net('keel', rows, 9, 5, windows=[('net', ((.022, -.05), (.022, .24), (.125, .24), (.125, -.05)), 0, 'glass')], lines=[('side', ((1.42, -1.40), (1.42, -1.06)), 1), ('side', ((2.03, -1.38), (2.03, -1.10)), 1)]), (2.0, 0, -1.1))
    end = [tuple(float(q) for q in b.at(L, W*t)[1:]) for t in (.9907, .995, 1)]
    q = dict(L=L, body=b, patches=[screen, chin, keel], sill=None, foot=foot, top=top, rear=end, node=0., dome=None); q['rim'] = [tuple(float(c) for c in b.at(*p)) for p in rim[17:]]; return q


def furnish(s):
    """Furniture; returns the seats: (name, eyes (x, side, up), looks aft?). As many as the real crew of this piece."""
    from big_cockpits import S, office, V
    b = s.off; B_, C_, W = s.body.joints[1:]; fl = -.96; ex, ey, ez = 4.27, .585, 1.02; xb = 3.325; xp = 3.36
    inside = lambda x: [(max(0, y-.022), z-.022) for y, z in (tuple(s.body.at(x, v)[1:]) for v in np.linspace(C_+.03, W, 9))]
    s.floor(1.16, 4.885, fl, 'wood', 8); s.wall(xb, -1.10, .48, top=inside(xb))              # bulkhead between the navigator and the pilots
    b.block(S('grey'), xb+.021, xb+.035, -.25, .25, fl+.05, .08, skip='f'); [b.block(S('steel'), xb+.036, xb+.050, y-.01, y+.01, fl+.05, .36, skip='f') for y in (-.255, 0, .255)]; [b.block(S('dark'), xb+.030, xb+.038, min(m*.03, m*.23), max(m*.03, m*.23), .11, .33, skip='f') for m in (1, -1)]; [b.tube(S('brass'), [(xb+.045, m*.05, -.36), (xb+.075, m*.05, -.36), (xb+.075, m*.05, -.28)], .010, 6) for m in (1, -1)]
    for i in range(15): z = fl+.07+i*.066; [b.block(S('green'), xb+.021, xb+.032, min(m*.27, m*.90), max(m*.27, m*.90), z, z+.030, skip='f') for m in (1, -1)]
    # panels: one for each pilot, the four engines' instruments in the middle
    for m in (1, -1):
        b.block(S('crackle'), xb+.021, xp, min(m*.26, m*.90), max(m*.26, m*.90), .08, .66, skip='f'); b.block(S('crackle'), xb+.021, xp, min(m*.26, m*.84), max(m*.26, m*.84), .66, .80, skip='f')
        for i, n in enumerate(('airspeed', 'turn', 'altimeter', 'climb')): s.dial(n, xp+.001, m*ey+(i-1.5)*.135, .58, .052)
        s.dial('clock', xp+.001, m*ey-.14, .42, .046); s.dial('compass', xp+.001, m*ey+.14, .42, .054); s.dial('horizon', xp+.001, m*ey, .43, .056); s.card('switches', xp+.004, m*ey-.18, m*ey+.18, .20, .30)
        b.block(S('steel'), xp, xp+.17, m*.335-.06, m*.335+.06, .07, .09); b.tube(S('black'), [(xp+.09, m*.335, .09), (xp+.09, m*.335, .20)], .060, 12); b.tube(S('brass'), [(xp+.09, m*.335, .20), (xp+.09, m*.335, .215)], .052, 12)       # compass on its shelf
        s.yoke(3.80, m*ey, .56, -.62, .02); s.seat(ex, m*ey, ez, 'grey', w=.23, high=.62, floor=-.42)
        b.block(S('wood'), 3.62, 4.52, m*ey-.27, m*ey+.27, -.45, -.42); [b.tube(S('steel'), [(x, m*ey+y, fl), (x, m*ey+y, -.45)], .016, 6) for x in (3.70, 4.46) for y in (-.24, .24)]; [b.block(S('steel'), 3.64, 3.67, m*ey+y-.055, m*ey+y+.055, -.34, -.20, lean=-.03) for y in (-.13, .13)]; b.tube(S('steel'), [(3.66, m*ey-.2, -.30), (3.66, m*ey+.2, -.30)], .012, 6)
        w = s.fit(3.7, 4.2, .30, .56); b.block(S('black'), 3.80, 4.12, min(m*w, m*(w-.09)), max(m*w, m*(w-.09)), .30, .44); s.levers(3.92, m*(w-.045), .44, ('black', 'red'), .036, .10)
    b.block(S('crackle'), xb+.021, xp, -.26, .26, .37, .90, skip='f'); [s.dial('rpm', xp+.001, (i-1.5)*.118, .66, .050) for i in range(4)]; [s.dial(n, xp+.001, (i-1.5)*.118, .54, .042) for i, n in enumerate(('oilpress', 'temp', 'oilpress', 'temp'))]; s.card('switches', xp+.004, -.2, .2, .41, .48)
    b.block(S('black'), 3.62, 3.80, -.13, .13, .18, .32, lean=.02); b.tube(S('steel'), [(3.71, 0, .20), (3.71, 0, fl)], .025, 8); s.levers(3.70, 0, .32, ('black',)*4, .050, .13); s.levers(3.77, 0, .32, ('red',)*4, .050, .08)      # throttles between the pilots
    a = [2*math.pi*i/18 for i in range(18)]; w = s.fit(3.9, 4.2, -.5, -.2); b.tube(S('black'), [(4.05+.17*math.cos(t), -w+.05, -.18+.17*math.sin(t)) for t in a], .016, 6, loop=True); [b.tube(S('steel'), [(4.05-.17*math.cos(t), -w+.05, -.18-.17*math.sin(t)), (4.05+.17*math.cos(t), -w+.05, -.18+.17*math.sin(t))], .010, 5) for t in (0, 1.05, 2.1)]      # trim wheel on the left wall
    # leather on the edge of the opening
    r = [(x, y, z+.004) for x, y, z in s.q['rim']]; b.tube(S('leather'), r+[(x, -y, z) for x, y, z in r[-2::-1]], .020, 8); [b.tube(S('leather'), [(x, m*y, z+.002) for x, y, z in (s.q['foot'][-1], s.q['rim'][0])], .018, 8) for m in (1, -1)]
    # behind the pilots: frame with the way aft, fire extinguishers
    e = [(max(0, y-.022), z-.022) for y, z in (tuple(s.body.at(L, v)[1:]) for v in np.linspace(C_+.03, W, 9))]; s.wall(4.885, -1.17, .48, False, top=e); b.block(S('dark'), 4.872, 4.884, -.25, .25, fl+.03, .78, skip='k'); [b.block(S('steel'), 4.862, 4.884, y-.018, y+.018, fl, .80, skip='k') for y in (-.265, .265)]; b.block(S('steel'), 4.862, 4.884, -.28, .28, .78, .82, skip='k')
    for y in (-.62, -.44, .5): b.tube(S('red'), [(4.80, y, -.80), (4.80, y, -.28)], .065, 12); b.tube(S('brass'), [(4.80, y, -.28), (4.80, y, -.20)], .024, 8)
    # navigator: stool, chart table and instruments on the left, radio on the right
    s.seat(2.62, -.12, .16, 'leather', w=.19, high=.34, floor=fl); w = s.wide(1.6, -.36); b.block(S('wood'), 1.45, 2.25, -s.fit(1.45, 1.6, -.39, -.36), -.18, -.39, -.36); b.tube(S('steel'), [(2.22, -.22, -.39), (2.22, -.22, fl)], .016, 6)
    b.face([b.at(x, y, -.355) for x, y in ((1.55, -.62), (1.55, -.24), (2.10, -.24), (2.10, -.62))], [office('card', *q) for q in ((.05, .2), (.05, .8), (.95, .8), (.95, .2))], V((0, -1, 0)))
    b.block(S('crackle'), 1.50, 1.58, -.66, -.02, -.34, -.10); [s.dial(n, 1.581, -.58+i*.125, -.215, .050) for i, n in enumerate(('compass', 'airspeed', 'altimeter', 'temp', 'clock'))]
    w = s.fit(1.6, 2.0, -.45, .05); b.block(S('green'), 1.62, 1.98, w-.26, w, -.42, -.10); b.block(S('black'), 1.62, 1.98, w-.30, w, -.45, -.42); s.card('switches', 1.982, w-.24, w-.02, -.36, -.16); b.block(S('black'), 2.45, 2.75, w-.02, w+.10, -.30, .02)
    w = s.fit(2.8, 3.2, -.8, 0); [b.tube(S('yellow'), [(2.95+.16*i, w-.09, -.90), (2.95+.16*i, w-.09, -.25)], .065, 10) for i in range(2)]
    # nose: bomb sight over the glazed chin, step and drums of the gunner
    b.tube(S('steel'), [(.95, 0, -.995), (.95, 0, -.72)], .022, 8); b.block(S('black'), .86, 1.02, -.08, .08, -.76, -.62); b.tube(S('black'), [(.90, 0, -.62), (.93, 0, -.42)], .040, 10); b.tube(S('brass'), [(.93, 0, -.42), (.935, 0, -.40)], .044, 10); b.tube(S('brass'), [(.92, .08, -.69), (.92, .12, -.69)], .035, 10)
    b.block(S('leather'), 1.18, 1.62, -.24, .24, fl, fl+.07)
    for m in (1, -1): [b.tube(S('black'), [(.62+.13*i, m*.30, .04), (.62+.13*i, m*.30, .10)], .055, 12) for i in range(2)]; b.block(S('wood'), .56, .82, min(m*.24, m*.42), max(m*.24, m*.42), .01, .035)
    return [('Pilot', (ex, -ey, ez), False), ('CoPilot', (ex, ey, ez), False), ('Navigator', (2.62, -.12, .16), False)]


def outside(s, P):
    """What stands on the outside besides the skin and frames; P(name) is a plain material of the cockpit's own picture."""
    body = s.body; A, B_, C_, W = body.joints; fr = s.fr
    def rail(v, x0, x1, w=.021, h=.034, n=16):
        """The raised channels over the longerons, 41 mm wide."""
        X = np.linspace(x0, x1, n); G = []
        for x in X:
            p, q = body.at(x, v), body.normal(x, v); q = q*(0, 1, 1); q = q/np.linalg.norm(q); t = np.array((0, -q[2], q[1])); G.append([p+t*w-q*.012, p+t*w+q*h, p-t*w+q*h, p-t*w-q*.012])
        for m in (1, -1):
            k = np.array((1, m, 1))
            for a, c in zip(G, G[1:]):
                mid = (a[0]+a[3])/2
                for i in range(3): o = (a[i]+a[i+1])/2-mid; fr.sheet(P('plain'), [tuple(z*k) for z in (a[i], c[i], c[i+1], a[i+1])], tuple(o*(0, m, 1)))
            for g, o in ((G[0], -1), (G[-1], 1)): fr.sheet(P('plain'), [tuple(z*k) for z in g], (o, 0, 0))
    rail(C_, .545, L-.002, n=22); rail(B_, .545, L-.002, n=22)
    v_of = lambda x, y: body.find('top', (x, y))[1]
    for x0, x1 in ((STEP+.01, 3.30), (4.60, L-.002)):
        X = np.linspace(x0, x1, 8)
        for m in (1, -1):
            for a, c in zip(X, X[1:]):
                z0, z1 = (float(body.at(x, v_of(x, .35))[2]) for x in (a, c)); y0, y1 = m*.35-.021, m*.35+.021; q = [(a, y0, z0+.03), (c, y0, z1+.03), (c, y1, z1+.03), (a, y1, z0+.03)]; fr.sheet(P('plain'), q, (0, 0, 1))
                for y, o in ((y0, -1), (y1, 1)): fr.sheet(P('plain'), [(a, y, z0+.03), (c, y, z1+.03), (c, y, z1-.01), (a, y, z0-.01)], (0, o, 0))
            for x, o in ((x0, -1), (x1, 1)): z0 = float(body.at(x, v_of(x, .35))[2]); fr.block(P('plain'), x-.001, x+.001, m*.35-.021, m*.35+.021, z0-.01, z0+.03)
    # gun ring, its step, two small panes in the tub's face
    n = 40; c, r = GUN; prof = ((r-.004, .0), (r-.004, .050), (r+.048, .050), (r+.048, .0)); ring = lambda q: [(c+q[0]*math.cos(2*math.pi*i/n), q[0]*math.sin(2*math.pi*i/n), RIM+q[1]) for i in range(n)]
    for (p, q), d in zip(zip(prof, prof[1:]), (-1, 0, 1)):
        a, e = ring(p), ring(q)
        for i in range(n): j = (i+1) % n; t = 2*math.pi*(i+.5)/n; fr.sheet(P('metal'), [a[i], e[i], e[j], a[j]], (d*math.cos(t), d*math.sin(t), 1 if d == 0 else 0))
    fr.block(P('plain'), .74, .87, -.30, -.10, RIM-.005, RIM+.06)
    face = lambda y, z: (float(np.interp(y/(1+(at_mid(.1)-1)*(RIM-z)/(RIM-MID)), [plan(t) for t in np.linspace(0, .2, 200)], np.linspace(0, .2, 200)))+RAKE*(RIM-z)/(RIM-MID), y, z)
    for m in (1, -1):
        Y = np.linspace(.040, .215, 6); lo, hi = ([face(y, z) for y in Y] for z in (.03, .26)); k = lambda p, d: (p[0]-d, m*p[1], p[2]); fr.tube(P('plain'), [k(p, .004) for p in lo+hi[::-1]], .013, 6, loop=True)
        for a, c, e, g in zip(lo, lo[1:], hi[1:], hi): fr.sheet(P('dark'), [k(p, .007) for p in (a, c, e, g)], (-1, m*.5, 0))
    # rear edges of the windscreens, top bar, mirror between them, venturi tubes on the left
    f, t = s.q['foot'], s.q['top']
    for m in (1, -1): fr.tube(P('plain'), [(p[0], m*p[1], p[2]) for p in (f[-1], (3.60, .888, .90), t[-1])], .011, 6)
    fr.tube(P('plain'), [(p[0], -p[1], p[2]) for p in t[:0:-1]]+list(t), .011, 6)
    fr.tube(P('metal'), [(3.61, 0, 1.09), (3.62, 0, 1.17)], .008, 6); fr.block(P('metal'), 3.60, 3.625, -.10, .10, 1.165, 1.235)
    for z in (.20, .32):
        w = plan(3.2)+.075; q = [(3.04, .045), (3.10, .024), (3.36, .040)]; m = 12
        for (x0, r0), (x1, r1) in zip(q, q[1:]):
            for i in range(m):
                a, c_ = 2*math.pi*i/m, 2*math.pi*(i+1)/m; g = lambda x, r, t: (x, -w+r*math.cos(t), z+r*math.sin(t)); u = (a+c_)/2
                for d in (1, -1): fr.sheet(P('metal'), [g(x0, r0-.003*(d < 0), a), g(x1, r1-.003*(d < 0), a), g(x1, r1-.003*(d < 0), c_), g(x0, r0-.003*(d < 0), c_)], (0, d*math.cos(u), d*math.sin(u)))
        fr.block(P('metal'), 3.10, 3.15, -w, -w+.09, z-.012, z+.012)

# what the .cfg needs; weight and cost are estimates. hatch = (x, up) of the way in on the left, lamps = (x, side, up, reach), wall = color of the lining
CREW = dict(title='Tupolev TB-3 Cockpit', kg=950, cost=640, entry=4200, size='size2', hatch=(4.10, .40), lamps=((3.95, 0, .75, 1.7), (2.1, 0, .35, 1.8), (.75, 0, .20, 1.2)),
  tags='tb-3 tb3 ant-6 ant6 tupolev mikulin m-17 heavy bomber soviet russian vvs open cockpit nose pilot command',
  text="The nose of the TB-3, the big corrugated bomber of the 1930s. Two pilots sit side by side in the open behind their windscreens; the navigator works in the cabin ahead of them and aims the bombs through the glazed chin. The nose gunner's ring is there without its guns. The rear end is the real fuselage, just ahead of the wing.", crew='Room for three kerbals: two pilots and a navigator.', wall=(112, 122, 118))
