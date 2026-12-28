"""Two aircraft's own cowls as a fifth look of finished engines: the P-51D's on the Merlin (merlin.py) and the SBD Dauntless's on the R-1820 (r1820.py). Made with the skins of koi_v12_cowl.py; the outlines are in us_shapes.py and shared with the cockpits, so engine and cockpit meet without the match button.
Used by the two engines (model) and by us_cowl_sheet.py (paint). Everything here is in the aircraft's own measures and is moved to the engine's at the end: SHIFT."""
import us_shapes
from koi_v12_cowl import *
from late_cowl import run
from late_cowl import table as value
SPECS['mustang'] = dict(body='p51', xf=2.05, tail=2.25, slot=(.985, 1.975, .021, .113),
  scoops=[('chin', -1, 2.9, [(.735, .205, .110, -.10), (.741, .216, .121, -.10), (.775, .226, .121, -.08), (.83, .232, .112, 0), (1.0, .240, .080, 0), (1.15, .240, .046, 0), (1.27, .225, .018, 0), (1.38, .195, .002, 0)], False)],
  joints=[([(.70, .185), (.90, .19), (2.75, .240)], (6, -6)), ([(1.975, .10), (2.75, .12)], (6,)), ([(.70, -.075), (2.75, -.012)], (6, -6)), ([(.80, -.29), (2.75, -.24)], (6, -6)), ([(.89, .40), (.89, .06), (.70, .055)], (-5,)), ([(.80, -.30), (.80, -.42)], ()),
          ([(1.80, -.27), (1.51, -.70)], (6, -6)), ([(2.35, -.25), (2.35, -.80)], (6, -6)), ([(1.51, -.70), (2.2, -.745), (2.75, -.76)], (6,))],
  rings=(), rows=[(2.03, .49, .26), (2.30, .515, .26), (2.33, .515, .26), (2.18, .09, -.02), (1.30, -.10, -.27), (1.62, -.09, -.26), (2.05, -.07, -.25), (2.62, -.05, -.23)],
  studs=[(x, .165) for x in (.92, 1.4, 1.9)]+[(x, -.265+(x-.8)*.026) for x in (.95, 1.18, 1.42, 1.66, 1.92, 2.18, 2.45, 2.68)]+[(2.32, u) for u in (-.36, -.52, -.68)]+[(2.38, u) for u in (-.36, -.52, -.68)],
  holes=[(1.32+.045*i-.004*j, -.455-.035*j, .013, .011) for i in range(5) for j in range(4)], hatches=[(1.41, -.508, .165, .105), (2.17, .462, .080, .034), (2.60, .485, .075, .034)])
SPECS['dauntless'] = dict(body='sbd', slot=None, scoops=[('chin', -1, 2.8, [(-.550, .150, .148, -.30), (-.544, .160, .160, -.30), (-.50, .166, .160, -.25), (-.40, .166, .122, -.1), (-.30, .160, .078, 0), (-.20, .145, .036, 0), (-.15, .130, .006, 0)], False)],
  joints=[([(-.60, .595), (-.13, .595)], (6,)), ([(-.60, .14), (-.13, .14)], (6, -6)), ([(-.60, -.15), (-.13, -.15)], (6, -6)), ([(-.60, -.40), (-.13, -.40)], (6,))], rings=(), rows=[(-.36, .68, -.70)],
  studs=[(x, u) for x in (-.18,) for u in (.50, .30, .05, -.05, -.25, -.33, -.50)], holes=[], hatches=[(-.40, -.02, .055, .085)])
SHIFT = dict(mustang=-.10, dauntless=-1.065)             # along the engine: from the look's middle to the engine's
# Dauntless: the round part, (x, radius) from the lip to the hinges of the flaps; inside; flaps (from, to, how far they stand open)
NOSE = [(x-2.13, r) for x, r in ((.630, .525), (.634, .545), (.645, .565), (.670, .595), (.710, .630), (.770, .670), (.840, .705), (.930, .732), (1.03, .745), (1.15, .750), (1.41, .750))]
THROAT = [(x-2.13, r) for x, r in ((.630, .525), (.636, .510), (.665, .503), (.72, .510), (.80, .575), (.90, .665), (1.02, .715), (1.15, .735), (1.41, .742))]
FLAPS = (-.72, -.60, .030)
def nose(x): return value(NOSE, x)[0]
class Radial(Cowl):                                      # a round nose before a body of sections
    def __init__(c):
        c.id, c.spec = 'dauntless', SPECS['dauntless']; c.body = b = BODIES['sbd']; c.L, c.X0, c.ring, c.tabs, c.PX = b.L, b.X0, b.ring, {}, 400; P = c.PX; c.X = sorted({b.X0+(b.L-b.X0)*i/6 for i in range(7)})
        c.D = run(NOSE); c.HALF = math.pi*.75; hw = max(down(c.ring(x))[36] for x in c.X); h = c.table(c.ring, c.L)[-1][1]; c.RECT = dict(cowl=(10, 10, round(hw*P), round(h*P)), nose=(10, 40+round(h*P), round(c.HALF*P), round((c.D[-1]+.13)*P))); y = 90+c.RECT['nose'][1]+c.RECT['nose'][3]
        c.RECT.update(end=(10, y, 600, 600), chin=(1060, 10, 420, 300), matrix=(1060, 350, 300, 150)); c.RECT.update({n: (1060+(i % 3)*130, 540+i//3*130, 108, 108) for i, n in enumerate(SWATCH_M)}); assert y+600 < SIZE_M and max(hw, c.HALF)*P < 1040
def mustang(L):
    """Cowl and spinner for an engine whose flat end is at L."""
    c = Cowl('mustang'); w = Skin(c); w.wrap('cowl', c.FRONT, c.ring); cap(w, c.X0+.0005, c.ring(c.X0), c.plain('iron')); w.slot(c.ring, *c.spec['slot']); [w.scoop(c.ring, *q) for q in c.spec['scoops']]; w.wrap('cowl', c.BACKS, c.ring); cap(w, c.L, c.ring(c.L), c.patch('end'), False)
    s = Skin(c); s.spinner(); x, r = c.body.spin[-1]
    for q in ([(x, r), (x+.004, r-.010), (x+.006, .05)],): turned(s, 'iron', q, 40)
    for k in range(4): s.cyl('black', .52, .322, 90+90*k, .088, .030, 'out', 16)
    for m in (w, s): m.v = [v+V((0, 0, SHIFT['mustang'])) for v in m.v]
    return c, w, s
def turned(w, name, pts, seg=48):
    for (x0, r0), (x1, r1) in zip(pts, pts[1:]):
        for j in range(seg): a, b = 360*j/seg, 360*(j+1)/seg; w.quad([w.p(x0, r0, a), w.p(x1, r1, a), w.p(x1, r1, b), w.p(x0, r0, b)], [w.sw(name, *q) for q in ((.3, .3), (.3, .7), (.7, .7), (.7, .3))])
def dauntless():
    c = Radial(); w = Skin(c); f = lambda j: c.HALF*c.PX*abs(((j-12+24) % 48)-24)/24
    for ((a, r0), ya), ((b, r1), yb) in zip(zip(NOSE, c.D), zip(NOSE[1:], c.D[1:])):
        for j in range(48): e, g = f(j), f(j+1); w.quad([w.p(a, r0, 7.5*j), w.p(b, r1, 7.5*j), w.p(b, r1, 7.5*j+7.5), w.p(a, r0, 7.5*j+7.5)], [c.uv('nose', q, z*c.PX) for q, z in ((e, ya), (e, yb), (g, yb), (g, ya))])
    turned(w, 'dark', THROAT[::-1]); turned(w, 'dark', [(-.72, .56), (-.66, .66)], 40)
    x0, x1, up = FLAPS; r = NOSE[-1][1]; y0 = c.D[-1]*c.PX; t = .008
    for k in range(24):                                  # flaps all the way round
        a, b = 15*k+.6, 15*k+14.4; e, g = (c.HALF*c.PX*abs((q-90+180) % 360-180)/180 for q in (a, b)); m = (e+g)/2; P = lambda x, r_, q: w.p(x, r_, q); y1 = y0+(x1-x0)*c.PX
        w.quad([P(x0, r-.001, a), P(x1, r+up, a), P(x1, r+up, b), P(x0, r-.001, b)], [c.uv('nose', e, y0), c.uv('nose', e, y1), c.uv('nose', g, y1), c.uv('nose', g, y0)])
        w.quad([P(x0, r-t, b), P(x1, r+up-t, b), P(x1, r+up-t, a), P(x0, r-t, a)], [w.sw('dark', *q) for q in ((.1, .1), (.1, .9), (.9, .9), (.9, .1))]); w.quad([P(x1, r+up, a), P(x1, r+up-t, a), P(x1, r+up-t, b), P(x1, r+up, b)], [w.sw('paint', *q) for q in ((.4, .4), (.4, .6), (.6, .6), (.6, .4))])
    for a in (90-24.5, 90+24.5):                         # troughs of the two guns, with the barrels in them
        X = [-1.235, -1.21, -1.17, -1.10, -1.0, -.90, -.80, -.735]; h = .036
        for p, q, s0, s1 in zip(X, X[1:], (.3, .75, 1, 1, 1, 1, 1), (.75, 1, 1, 1, 1, 1, 1)):
            A = lambda x, s, e: w.p(x, nose(x)+.004, a+e*math.degrees(h*s/nose(x))); w.quad([A(p, s0, -1), A(q, s1, -1), A(q, s1, 1), A(p, s0, 1)], [w.sw('black', *z) for z in ((.2, .2), (.8, .2), (.8, .8), (.2, .8))])
        for e in (-1, 1): w.pipe('iron', [(x, nose(x)+.002, a+e*math.degrees(h*s/nose(x))) for x, s in zip(X, (.3, .75, 1, 1, 1, 1, 1, 1))], .005, 4, 1)
        w.pipe('steel', [(x, .745, a) for x in (-1.13, -.735)], .017, 8, 1); w.cyl('black', -1.132, .745, a, .011, .006, 'along', 8)
    for a in (-37, 217):                                 # one exhaust on each side, low down
        w.pipe('iron', [(-1.02, .62, a), (-.94, .70, a), (-.85, .765, a), (-.765, .785, a)], .058, 12, 3); w.cyl('black', -.762, .785, a, .048, .006, 'along', 12)
    w.wrap('cowl', c.X, c.ring); cap(w, c.X0+.0005, c.ring(c.X0), c.plain('dark')); [w.scoop(c.ring, *q) for q in c.spec['scoops']]; cap(w, c.L, c.ring(c.L), c.patch('end'), False); w.v = [v+V((0, 0, SHIFT['dauntless'])) for v in w.v]
    return c, w
