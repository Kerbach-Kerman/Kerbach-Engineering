"""Cowls and spinners of the five early V12s (koi_v12.py): the data of each, how the skin is wrapped, and where each piece lies on its picture kerbach_<id>_cowl.png. Used by koi_v12.py (model) and koi_v12_sheet.py (paint).
The outlines are in koi_v12_shapes.py. The flat end is the aircraft's own section, not a circle, so an engine meets its cockpit without the match button; the button bends it to anything else.
The skin is painted true to scale; the left and the right share one half. x = metres behind the spinner's tip, heights from the propeller line."""
from v12kit import *
from koi_v12_shapes import BODIES, ease, lerp, smooth, linear
SIZE_M = 2048
SWATCH_M = 'iron black dark steel paint'.split()
# slot = exhaust opening (x, x, lower edge, upper edge). xf = where the nacelle's tail and the match button's bend begin, behind the exhausts. tail = the nacelles' end.
# scoops = housings on the skin: (name, +1 on top or -1 below, how square, [(x, half width, height over the skin, how far its foot lags behind its lip per metre)], what closes its back)
# joints = panel joints: ([(x, up)], rows of rivets beside them); rings = joints right round; rows = rows of rivets alone, round the engine (x, from, to); studs = fasteners (x, up); holes = dark ovals (x, up, half length, half height); hatches = (x, up, half length, half height)
SPECS = dict(
 am38=dict(body='il2', xf=2.30, tail=4.55, slot=(1.17, 2.25, .045, .135),
  scoops=[('top', 1, 3.6, [(2.200, .270, .078, .9), (2.206, .274, .088, .9), (2.24, .276, .090, .6), (2.40, .276, .078, 0), (2.60, .274, .052, 0), (2.78, .270, .020, 0), (2.836, .262, .006, 0)], False)],
  joints=[([(1.07, .50), (1.07, .13)], (-7,)), ([(1.07, -.14), (1.07, -.47)], (-7,)), ([(.70, .11), (1.17, .128), (2.24, .137)], ()), ([(.70, -.115), (1.17, -.135), (2.26, -.145)], ()), ([(.70, .11), (.70, -.115)], ()),
          ([(.86, .30), (1.07, .365), (1.4, .43), (2.0, .475), (2.2, .48)], (6,)), ([(2.27, .30), (2.27, -.64)], (-7, 7)), ([(2.27, .15), (2.84, .165)], (6,))],
  rings=(.645,), rows=[(1.45, .40, .16), (1.80, .42, .16), (1.45, -.17, -.53), (1.80, -.17, -.58), (2.55, .40, .20), (2.80, .60, -.60)],
  studs=[(x, .147) for x in (.80, 1.0, 1.3, 1.6, 1.9, 2.15)]+[(x, -.157) for x in (.80, 1.0, 1.3, 1.6, 1.9, 2.15)], holes=[], hatches=[(1.62, -.40, .10, .055)]),
 am42=dict(body='il10', xf=2.36, tail=4.65, slot=(1.21, 2.29, .095, .205), scoops=[],          # the coolant and oil radiators sit in the fuselage, fed through the wing roots, so the nose is clean
  joints=[([(1.087, .47), (1.087, -.54)], (-7, 7)), ([(1.087, .39), (2.12, .41), (2.90, .39)], (6,)), ([(1.10, -.06), (2.90, -.075)], (6,)), ([(2.11, .63), (2.11, .41)], (-6, 6)), ([(2.335, .64), (2.335, .41)], (-6, 6)), ([(2.30, .285), (2.79, .285), (2.90, .22)], (6,)),
          ([(.73, -.335), (.73, -.40), (1.12, -.52), (1.12, -.43), (.73, -.335)], ()), ([(1.43, -.58), (1.43, -.635), (1.78, -.665), (1.78, -.615), (1.43, -.58)], ()), ([(2.04, -.64), (2.04, -.69), (2.44, -.70), (2.40, -.655), (2.04, -.64)], ())],
  rings=(.675,), rows=[(1.45, .37, .24), (1.80, .37, .24), (1.45, -.09, -.50), (1.80, -.09, -.56), (2.60, .37, .30), (2.60, -.09, -.60)],
  studs=[(x, .37) for x in (1.15, 1.45, 1.8, 2.07, 2.38, 2.8)]+[(x, -.085) for x in (1.15, 1.4, 1.7, 2.0, 2.25, 2.55, 2.85)], holes=[(1.61, -.46, .06, .05)]+[(2.62+.05*i, .07, .009, .075) for i in range(5)], hatches=[(1.81, .455, .02, .03), (2.04, .445, .045, .018)]),
 merlin3=dict(body='hurricane', xf=1.92, tail=4.05, slot=(.84, 1.87, .025, .165),
  scoops=[('chin', -1, 3.0, [(2.02, .085, .118, -.25), (2.024, .092, .130, -.25), (2.05, .095, .135, -.2), (2.14, .095, .120, 0), (2.24, .088, .070, 0), (2.305, .070, .012, 0)], False)],
  joints=[([(.79, .175), (2.32, .175)], (6, -6)), ([(1.87, .52), (1.87, -.40)], (6, -6)), ([(.79, -.29), (1.0, -.41), (1.2, -.51), (1.45, -.60), (1.69, -.665)], (6, -6)), ([(1.69, -.70), (1.70, -.52), (1.80, -.41), (1.95, -.34), (2.15, -.30), (2.32, -.29)], (6,))],
  rings=(.795,), rows=[(x, a, b) for x in (1.21, 1.24, 1.55, 1.59, 2.07, 2.10) for a, b in ((.50, .19), (.0, -.70 if x < 1.3 else -.42 if x < 1.6 else -.30))],
  studs=[(x, .205) for x in (.84, 1.13, 1.45, 1.82, 1.92, 2.28)]+[(x, u) for x, u in ((.835, -.25), (1.05, -.40), (1.38, -.545), (1.82, .30), (1.92, .42), (1.82, -.05), (1.92, -.17), (1.82, -.29))], holes=[(1.35, -.52, .035, .03), (.68, -.225, .035, .03)], hatches=[(1.16, -.12, .028, .022)]),
 jumo211=dict(body='ju87', xf=2.12, tail=4.45, slot=(1.12, 2.05, -.26, -.11),
  scoops=[('top', 1, 2.6, [(1.5, 0.165, 0.052, 1.2), (1.506, 0.172, 0.052, 1.2), (1.54, 0.178, 0.048, 0.8), (1.6, 0.18, 0.034, 0.3), (1.68, 0.178, 0.017, 0), (1.78, 0.17, 0.007, 0), (1.9, 0.15, 0.003, 0)], False),
          ('chin', -1, 4.5, [(1.050, .300, .365, -.06), (1.055, .310, .382, -.06), (1.09, .318, .395, -.06), (1.25, .330, .405, -.03), (1.50, .335, .398, 0), (1.75, .335, .392, 0), (1.99, .330, .385, 0)], 'open')],
  joints=[([(.69, .15), (2.05, .135)], (7,)), ([(.69, -.285), (1.12, -.285)], ()), ([(1.12, -.285), (2.05, -.28)], (7,)), ([(1.60, .55), (1.60, .14)], (7,)), ([(2.05, .60), (2.05, -.62)], (-7, 7)),
          ([(2.72, .735), (2.37, -.655)], (8, -8)), ([(2.05, .13), (2.52, .115)], (7,)), ([(.80, -.115), (1.12, -.115)], ()), ([(.80, -.255), (1.12, -.255)], ()), ([(.80, -.115), (.76, -.185), (.80, -.255)], ())],
  rings=(.705,), rows=[(x, a, b) for x in (.98, 1.33, 1.80) for a, b in ((.48, .17), (.12, -.09))]+[(x, .60, .16) for x in (2.25,)]+[(2.22, .10, -.60)],
  studs=[(x, .175) for x in (.78, 1.18, 1.56, 1.95, 2.13, 2.32)]+[(x, -.30) for x in (.78, 1.55, 1.95)]+[(2.09, u) for u in (.0, -.12, -.33, -.47)]+[(2.32, -.47)], holes=[(2.34, -.42, .03, .05)], hatches=[(.93, .225, .045, .05), (2.40, .20, .08, .035), (.93, -.41, .045, .045)]),
 jumo213=dict(body='fw190d', xf=2.48, tail=4.85, slot=(1.38, 2.42, -.205, -.055), scoops=[],
  joints=[([(1.0, .02), (.665, .02)], ()), ([(1.24, .455), (2.42, .475)], (6,)), ([(1.24, .0), (2.48, .0)], (6,)), ([(1.24, -.265), (2.48, -.275)], (6,)), ([(1.36, .0), (1.36, -.265)], ()), ([(2.42, .58), (2.55, .36), (2.62, .335), (3.06, .335)], (6,)), ([(2.86, .64), (2.86, .335)], (6,)), ([(2.48, .33), (2.48, -.64)], (6,)), ([(2.48, .0), (3.06, .02)], (6,))]
         +[([(1.0, u), (1.22, u)], ()) for u in (.50, .37, .185, -.02, -.225, -.405, -.52)],       # the flaps behind the ring radiator
  rings=(1.0, 1.225), rows=[(1.28, .43, .03), (1.28, -.29, -.52), (1.75, .44, .03), (1.75, -.30, -.56), (2.12, .44, .03), (2.12, -.30, -.60), (2.95, .30, .05), (2.95, -.02, -.45)],
  studs=[(x, .43) for x in (1.30, 1.6, 1.95, 2.3)]+[(x, .03) for x in (1.30, 1.6, 1.95, 2.3)]+[(x, -.295) for x in (1.30, 1.6, 1.95, 2.3)]+[(x, .37) for x in (2.68, 2.95)], holes=[], hatches=[(2.77, -.22, .10, .07), (1.62, -.45, .08, .04)]),
 bmw6=dict(body='he51', xf=1.86, tail=3.75, slot=(.62, 1.82, .372, .458),
  scoops=[('chin', -1, 3.4, [(1.600, .235, .185, -.45), (1.606, .245, .202, -.45), (1.64, .252, .215, -.4), (1.80, .262, .228, -.1), (1.95, .262, .222, 0), (2.17, .250, .195, 0)], 'open'),
          ('guns', 1, 2.2, [(.88, .010, .001, 0), (.94, .060, .018, 0), (1.02, .085, .036, 0), (1.15, .09, .034, 0), (1.45, .088, .022, 0), (1.75, .07, .010, 0), (2.0, .03, .001, 0)], False)],
  joints=[([(.62, .30), (2.19, .30)], (7,)), ([(.60, -.05), (2.19, -.05)], (6, -6)), ([(1.20, .70), (1.20, -.42)], (-7, 7)), ([(1.86, .73), (1.86, -.46)], (-7, 7)), ([(.60, .60), (1.0, .640), (1.86, .655)], (6,))],
  rings=(), rows=[(.90, .28, .0), (1.55, .28, .0), (.90, -.08, -.36), (1.55, -.08, -.40), (2.05, .60, .0), (2.05, -.08, -.42)],
  studs=[(x, .325) for x in (.70, .95, 1.14, 1.26, 1.55, 1.80, 1.92, 2.12)]+[(x, -.08) for x in (.70, .95, 1.14, 1.26, 1.55, 1.80, 1.92, 2.12)], holes=[], hatches=[(1.0, -.20, .07, .045), (1.36, .15, .10, .05)]),
 kestrel=dict(body='fury', xf=1.70, tail=3.85, slot=None, scoops=[],
  joints=[([(.69, .23), (2.13, .235)], (6, -6)), ([(.69, .37), (.69, -.375)], (6, -6)), ([(.53, -.04), (.75, -.155), (1.0, -.27), (1.25, -.37), (1.5, -.445), (1.8, -.51), (2.12, -.555)], (5,))],
  rings=(2.112,), rows=[(x, a, b) for x in (.96, .985, 1.21, 1.235, 1.50, 1.80, 1.825) for a, b in ((.21, -.24 if x < 1 else -.34 if x < 1.3 else -.42 if x < 1.6 else -.49),)]+[(x, .44, .26) for x in (1.45, 1.9)],
  studs=[(x, u) for x in (.72, 1.02, 1.31, 1.60, 2.07) for u in (.255, .205)]+[(.725, -.115), (1.02, -.255), (1.33, -.365), (1.65, -.45), (2.08, -.12), (2.08, .10)], holes=[(.86+.14*i, .165, .062, .026) for i in range(6)], hatches=[(1.95, -.455, .095, .05), (1.77, -.225, .03, .03)]))

class Cowl:
    def __init__(c, id):
        c.id, c.spec = id, SPECS[id]; c.body = b = BODIES[c.spec['body']]; c.XF, c.TAIL, c.L, c.X0 = c.spec['xf'], c.spec['tail'], b.L, b.X0; c.ring = b.ring; c.nac = {l: c.tailed(l) for l in (.27, -.10)}; c.tabs = {}
        X = sorted({c.X0, c.X0+.015, *(f[0] for f in b.forms), *(p[0] for p in b.top if p[0] < c.X0+.35), *(c.X0+(c.XF-c.X0)*i/9 for i in range(10))}); c.FRONT = [x for i, x in enumerate(X) if x < c.XF-.02 and (i == 0 or x-X[i-1] > .011)]+[c.XF]
        c.BACKS = [c.XF+(c.L-c.XF)*i/6 for i in range(7)]; T = c.TAIL-c.XF; c.TAILS = [c.XF+T*t for t in (0, .13, .27, .40, .52, .63, .73, .82, .895, .95, .985, .9999)]
        # the picture
        h, n = c.table(c.ring, c.L), c.table(c.nac[.27], c.TAIL); hw, nw, sp = max(down(c.ring(x))[36] for x in c.FRONT+c.BACKS), max(down(c.nac[.27](x))[36] for x in c.FRONT+c.TAILS), lengths_(b.spin)[-1]
        c.PX = P = min(400, (SIZE_M-30)/n[-1][1], (SIZE_M-40)/(hw+nw+1.1)); c.RECT = dict(cowl=(10, 10, round(hw*P), round(h[-1][1]*P)), nacelle=(round(hw*P)+26, 10, round(nw*P), round(n[-1][1]*P))); x = round((hw+nw)*P)+44; w = SIZE_M-x-10
        c.RECT.update(spinner=(x, 10, w, round(sp*P)), top=(x, 30+round(sp*P), w, 300), chin=(x, 350+round(sp*P), w, 420), matrix=(x, 790+round(sp*P), 300, 150), end=(10, c.RECT['cowl'][3]+36, 560, 560)); y = 960+round(sp*P); c.RECT.update({q: (x+(i % 3)*130, y+i//3*130, 108, 108) for i, q in enumerate(SWATCH_M)})
        c.RECT['guns'] = c.RECT['top']; assert all(X_+W <= SIZE_M and Y_+H <= SIZE_M for X_, Y_, W, H in c.RECT.values()), c.RECT
    def table(c, sec, x1, n=160):
        """[(x, distance along the skin)], so that paint is not stretched where the nose is blunt."""
        T = [(c.X0, 0.)]
        for i in range(n): a, b = c.X0+(x1-c.X0)*i/n, c.X0+(x1-c.X0)*(i+1)/n; T.append((b, T[-1][1]+sum(math.dist((a, *p), (b, *q)) for p, q in zip(sec(a*.9999+b*.0001), sec(b*.9999+a*.0001)))/48))
        return T
    def along(c, name, x):
        if name not in c.tabs: c.tabs[name] = c.table(c.ring, c.L) if name == 'cowl' else c.table(c.nac[.27], c.TAIL)
        return linear(c.tabs[name], max(c.X0, x))
    def tailed(c, lift):
        """Section of a nacelle; lift = height of the tail tip: .27 keeps the top nearly straight and sweeps the belly up, -.10 is straight."""
        P = c.ring(c.XF); T_, B_ = P[12][1], -P[36][1]; W = max(p[0] for p in P); m, H = (T_-B_)/2, (T_+B_)/2
        def sec(x):
            if x <= c.XF: return c.ring(x)
            t = min(1, (x-c.XF)/(c.TAIL-c.XF)); h = math.sqrt(max(0, 1-t**2.2))*(1-.10*t); z = lerp(m, lift, ease(t)*.35+.65*t**1.5); k = ease(1.5*t); Q = []
            for s, u in P: a = math.atan2((u-m)/H, s/W); Q.append((h*lerp(s, W*math.cos(a), k), z+h*lerp(u-m, H*math.sin(a), k)))
            return Q
        return sec
    def uv(c, name, px, py): x, y, w, h = c.RECT[name]; return (x+min(w, max(0, px)))/SIZE_M, 1-(y+min(h, max(0, py)))/SIZE_M
    def patch(c, name): x, y, w, h = c.RECT[name]; return x/SIZE_M, (x+w)/SIZE_M, 1-y/SIZE_M, 1-(y+h)/SIZE_M
    def plain(c, name): a, b = c.uv(name, 30, 30), c.uv(name, 80, 80); return a[0], b[0], b[1], a[1]
def lengths_(P):
    d = [0]
    for a, b in zip(P, P[1:]): d.append(d[-1]+math.dist(a, b))
    return d
def reach(P, up):
    """Half the width of a section at a height."""
    H = [(P[i % 48][0], P[i % 48][1]) for i in range(12, -13, -1)]
    for (a, u), (b, w) in zip(H, H[1:]):
        if w <= up <= u: return a+(b-a)*(u-up)/max(1e-9, u-w)
    return 0
def crest(P, s, d=1):
    """Height of the upper side (d = 1) or of the belly (-1) at a distance s from the middle."""
    H = [P[(d*12-i*d) % 48] for i in range(13)]; s = abs(s)
    for (a, u), (b, w) in zip(H, H[1:]):
        if a <= s <= b: return u+(w-u)*(s-a)/max(1e-9, b-a)
    return H[-1][1]
def inside(P, s, u, c):
    """1 = on the skin of the section P."""
    a = math.atan2(u-c, abs(s)); d = (math.cos(a), math.sin(a)); r = math.hypot(s, u-c); H = [P[i % 48] for i in range(12, -13, -1)]
    for (s0, u0), (s1, u1) in zip(H, H[1:]):
        e = (s1-s0, u1-u0); w = (s0, u0-c); k = d[0]*e[1]-d[1]*e[0]
        if abs(k) < 1e-12: continue
        R, t = (w[0]*e[1]-w[1]*e[0])/k, (w[0]*d[1]-w[1]*d[0])/k
        if -1e-3 <= t <= 1.001 and R > 1e-6: return r/R
    return 0
def down(P):
    """Distance from the crown round to each point of a 48-point section, metres."""
    d = [0]*48
    for s in (1, -1):
        for k in range(1, 25): a, b = P[(12+s*(k-1)) % 48], P[(12+s*k) % 48]; d[(12+s*k) % 48] = max(d[(12+s*k) % 48], d[(12+s*(k-1)) % 48]+math.dist(a, b))
    return d
def place(P, up):
    """How far down from the crown a height lies on a section."""
    d = down(P); Q = [(P[i % 48][1], d[i % 48]) for i in range(12, -13, -1)]
    for (u0, a), (u1, b) in zip(Q, Q[1:]):
        if u1 <= up <= u0: return a+(b-a)*(u0-up)/max(1e-9, u0-u1)
    return 0 if up > 0 else d[36]

class Skin(Mesh):                                        # like Mesh, but its plain colours come from the cowl's picture
    def __init__(w, c): super().__init__(c.L); w.c = c; w.sw = lambda n, u, t: c.uv(n, 108*min(1, max(0, u)), 108*min(1, max(0, t)))
    def wrap(w, name, X, sec):
        c = w.c
        for x0, x1 in zip(X, X[1:]):
            A, B = sec(x0), sec(x1); a, b = down(A), down(B); P = lambda x, d: c.uv(name, d*c.PX, c.along(name, x)*c.PX)
            for j in range(48): k = (j+1) % 48; w.quad([pt(w, x0, *A[j]), pt(w, x1, *B[j]), pt(w, x1, *B[k]), pt(w, x0, *A[k])], [P(x0, a[j]), P(x1, b[j]), P(x1, b[k]), P(x0, a[k])])
    def spinner(w):
        c = w.c; S = c.body.spin; d = lengths_(S); W = c.RECT['spinner'][2]
        for ((x0, r0), a), ((x1, r1), b) in zip(zip(S, d), zip(S[1:], d[1:])):
            for j in range(40):                          # the picture covers half the way round and is mirrored
                f = lambda i: W*(1-abs(1-(i/20) % 2)); q = [(w.p(x0, r0, 9*j), c.uv('spinner', f(j), a*c.PX)), (w.p(x1, r1, 9*j), c.uv('spinner', f(j), b*c.PX)), (w.p(x1, r1, 9*j+9), c.uv('spinner', f(j+1), b*c.PX)), (w.p(x0, r0, 9*j+9), c.uv('spinner', f(j+1), a*c.PX))]
                r0 < 1e-6 and q.pop(3); w.quad([p for p, _ in q], [t for _, t in q])
    def slot(w, sec, x0, x1, lo, hi):
        """Dark opening for the exhausts on both sides, with a raised rim."""
        c = w.c; m, h = (lo+hi)/2, (hi-lo)/2; X = [x0, x0+.015, x0+.045]+[x0+.045+(x1-x0-.09)*i/8 for i in range(1, 9)]+[x1-.015, x1]; H = [.35, .75, 1]+[1]*8+[.75, .35]
        for s in (1, -1):
            skin(w, [(x, [(s*(reach(sec(x), m+z*k)+.004), m+z*k) for z in (-h, -h/3, h/3, h)]) for x, k in zip(X, H)], c.plain('black'))
            for z in (h+.003, -h-.003): w.pipe('iron', at(*[(x, s*(reach(sec(x), m+z*k)+.002), m+z*k) for x, k in zip(X, H)]), .006, 4, 1)
    def scoop(w, sec, name, d, n, I, back):
        """Housing on the skin, open in front, with its duct and a radiator's face in it."""
        c = w.c; N = 20
        def tub(x, a, h, lag, foot=0.):
            P = sec(x); z = crest(P, 0, d)+d*h; t = crest(P, a, d)-d*(.03+foot); O = []
            for i in range(N+1): k, s = math.cos(math.pi*i/N), math.sin(math.pi*i/N); u = t+(z-t)*abs(s)**(2/n); O.append((x+lag*(z-u)*d, a*math.copysign(abs(k)**(2/n), k), u))
            return O
        T = [tub(*q) for q in I]; run = [0]; paint = c.patch(name)
        for p, q in zip(T, T[1:]): run.append(run[-1]+math.dist(p[N//2], q[N//2]))
        g = [0]
        for p, q in zip(T[len(T)//2], T[len(T)//2][1:]): g.append(g[-1]+math.dist(p, q))
        W, H_ = c.RECT[name][2:]; tex = lambda i, r: c.uv(name, W/2+(g[i]-g[-1]/2)*c.PX, run[r]*c.PX)
        def strip(A, B, uv_, way=1):
            for i in range(N):
                P = [(pt(w, *A[i]), uv_(i, 0)), (pt(w, *B[i]), uv_(i, 1)), (pt(w, *B[i+1]), uv_(i+1, 1)), (pt(w, *A[i+1]), uv_(i+1, 0))]; f = (P[2][0]-P[0][0]).cross(P[3][0]-P[1][0]); m = sum((p for p, _ in P), V((0, 0, 0)))/4; o = V((0, 0, 1)) if way == 0 else V((m.x, m.y-A[0][2], 0))*way
                f.dot(o) < 0 and P.reverse(); w.quad([p for p, _ in P], [t for _, t in P])
        for r in range(len(T)-1): strip(T[r], T[r+1], lambda i, e, r=r: tex(i, r+e))
        if I[0][2] > .02:
            x, a, h, lag = I[0]; e = min(.014, a*.12); D_ = next((k for k in (.13, .10, .08, .06, .045) if linear([(q[0], q[2]) for q in I], x+k) > .7*h), .03); lower = max(0, h-linear([(q[0], q[2]) for q in I], x+D_)) if D_ < .13 else 0      # a housing that soon runs into the skin has a short duct
            lip = tub(x-.003, a-e, h-e, lag); deep = tub(x+D_, a-e*1.3, h-lower-e*1.3, lag*.6); strip(T[0], lip, lambda i, k: w.sw('paint', .2+.6*i/N, .3+.4*k), 0); strip(lip, deep, lambda i, k: w.sw('dark', .2+.6*i/N, .3+.4*k), -1)
            q = [(s, u) for _, s, u in tub(x+D_-.01, a-e, h-lower-e, 0)]; cap(w, x+D_-.01, q, c.patch('matrix'))
        if back: cap(w, I[-1][0], [(s, u) for _, s, u in T[-1]], c.plain('black'), False)
