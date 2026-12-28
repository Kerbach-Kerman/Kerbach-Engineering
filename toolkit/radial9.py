"""Five nine-cylinder radials of the 1920s and 1930s from one adjustable model. Usage: python radial9.py OUTDIR ENGINE    (jupiter7, r1340, m62, bmw132 or mercury; writes ENGINE.mu and ENGINE.cfg)
Measurements are in radial9_shapes.py, figures for the .cfg in radial9_cfg.py. Fins and blades come from kerbach_radial.png and other engines' pictures, the cowls from kerbach_radial9.png (radial9_sheet.py).
The bare engine is the R-1820's (r1820.py), squeezed to each engine's own length and width by E below. Looks: Cowl = the aircraft's own nose with a flat round end that Match bends to its cockpit, AltCowl and StraightCowl = nacelles, Bare."""
import sys
from v12kit import *
import radial9_shapes as rs
from radial9_cfg import config
NAME = sys.argv[2]; g = rs.ENGINES[NAME]; L, XC, XP, RP, HEAD, BR = (g[k] for k in ('L', 'xc', 'xp', 'rp', 'head', 'bore')); S = HEAD/.6975
root, mat = start(NAME); cowlmat = own_mat('kerbach_radial9', 'KSP/Bumped Specular', 'kerbach_radial9', True); cylmat = radial_mat('kerbach_radial', 'KSP/Specular')
CYL = [90+40*k for k in range(9)]; KN = ((.43, XP), (1.06, XC), (2.00, L))

class E(Mesh):                                           # takes the R-1820's places and moves them to this engine's
    @staticmethod
    def xm(x): (a, p), (b, q) = KN[:2] if x < 1.06 else KN[1:]; return p+(q-p)*(x-a)/(b-a)
    def p(s, x, r, a): return Mesh.p(s, s.xm(x), r*S, a)
    def frame(s, x, r, a, spin=0): return Mesh.frame(s, s.xm(x), r*S, a, spin)
def painted(m, sw, pts, seg):
    for (x0, r0), (x1, r1) in zip(pts, pts[1:]):
        for j in range(seg):
            a, b = 360*j/seg, 360*(j+1)/seg; m.quad([m.p(x0, r0, a), m.p(x1, r1, a), m.p(x1, r1, b), m.p(x0, r0, b)], [m.sw(sw, *q) for q in ((.3, .3), (.3, .7), (.7, .7), (.7, .3))])

# ---- cylinders, fins painted
y = Mesh(L); t = HEAD-.040*S; b0 = .093*BR
for a in CYL:
    ribbed(y, XC, a, [(.26*S, b0), (.455*S, b0)], (0, 128), 14); ribbed(y, XC, a, [(.455*S, b0), (.46*S, b0*1.28), (.585*S, b0*1.28), (.625*S, b0*1.04), (t, .055), (t+.005, 0)], (128, 256), 14, sx=1.06)
    if g['bristol']:
        for o in (-1, 1): rocker(y, XC-.045, HEAD-.024, a, o*.052, (.052, .048, .070)); rocker(y, XC+.050, HEAD-.026, a, o*.052, (.052, .044, .070))      # four valves
    else:
        for o in (-1, 1): rocker(y, XC-.01, HEAD-.045*S, a, o*(.112 if NAME == 'bmw132' else .086*BR), (.070, .09*S, .15))

# ---- always shown: nose case, crankcase, blower, plumbing
c = E(L)
c.lathe('steel', [(.46, 0), (.46, .055), (.66, .055)], 16)
painted(c, g['nose'], [(.65, .052), (.65, .092), (.665, .104), (.69, .112), (.70, .150), (.725, .195), (.765, .232), (.82, .258), (.875, .268)], 28)
painted(c, g['nose'], [(.875, .268), (.875, .292), (.905, .292), (.91, .280), (.95, .288), (1.18, .288), (1.21, .275)], 27)
c.lathe('alu', [(1.21, .275), (1.22, .37), (1.27, .39), (1.34, .375), (1.38, .32)], 28)
c.lathe('cast', [(1.38, .32), (1.42, .30), (1.44, .33), (1.55, .33), (1.59, .29), (1.63, .21), (1.72, .19), (1.725, 0)], 28)
c.bolts(.873, .280, 27, .010); c.bolts(.663, .088, 8, .008)
c.box('cast', .82, .285, 270, (.12, .09, .10), .016); c.cyl('brass', .82, .340, 270, .020, .02, 'out', 8)                          # oil sump between the two lowest cylinders
c.pipe('iron', [(.90, .345, a) for a in range(0, 361, 15)], .012, 5, 1)                                                           # ignition ring
for a in CYL:
    w = 5.5 if g['bristol'] else 9
    for o in (-1, 1): c.pipe('steel' if 0 else ('white' if g['bristol'] else 'black'), [(.835, .255, a+o*w), (.945, .625, a+o*w*.9)], .0135, 6, 1); c.cyl('steel', .845, .270, a+o*w, .020, .04, 'out', 8)      # pushrods, all in front
    c.pipe('iron', [(.90, .345, a+3), (.905, .43, a+3), (.945, .535, a+2)], .007, 4, 1)
    c.pipe('black', [(1.29, .37, a+14), (1.30, .46, a+14), (1.21, .565, a+12), (1.14, .565, a+9)], .034, 7, 2)                      # intake pipes
c.box('cast', 1.50, .37, 270, (.20, .13, .15), .02); c.box('dark', 1.50, .442, 270, (.15, .012, .11), .003)                       # carburettor
for a in (55, 125): c.cyl('black', 1.73, .14, a, .055, .13, 'along', 12)                                                           # two magnetos
c.cyl('steel', 1.79, .05, 270, .060, .13, 'along', 12); c.cyl('red', 1.76, .16, 200, .035, .10, 'along', 10); c.cyl('steel', 1.76, .16, 340, .035, .10, 'along', 10)
c.pipe('copper', [(1.46, .335, 215), (1.54, .355, 225), (1.66, .27, 235), (1.76, .16, 240)], .012, 5, 2)

# ---- shown without the cowl: exhaust collector (in front on the Bristols) and the engine mount
b = E(L); RX = .80 if g['bristol'] else 1.295
if NAME != 'mercury': b.pipe('iron', [(RX, .555, a) for a in range(-90, 271, 10)], .042, 8, 1)
for a in CYL:
    if g['bristol']: b.pipe('iron', [(.95, .60, a), (.87, .60, a), (RX, .56, a)], .030, 7, 2)
    else: b.pipe('iron', [(1.15, .565, a-10), (1.22, .580, a-10), (RX, .56, a-7)], .033, 7, 1)
if g['bristol']:
    b.pipe('iron', [(RX, .555, a) for a in range(-90, 271, 10)], .042, 8, 1) if NAME == 'mercury' else None
    for a in (230, 310): b.pipe('iron', [(RX, .56, a), (.90, .64, a), (1.30, .66, a), (1.62, .74, a)], .040, 9, 3)
else: b.pipe('iron', [(RX, .56, 250), (1.38, .62, 250), (1.48, .66, 250), (1.66, .68, 250)], .055, 10, 2); b.pipe('iron', [(RX, .56, 290), (1.38, .62, 290), (1.48, .66, 290), (1.66, .68, 290)], .055, 10, 2)
b.pipe('black', [(1.42, .40, a) for a in range(0, 361, 20)], .018, 6, 1)
for k in range(4):
    e = 45+90*k
    for o in (-26, 26): b.pipe('black', [(1.42, .40, e+o), (1.98, .58, e)], .016, 6, 1)
    b.box('iron', 1.975, .58, e, (.09, .09, .05), .008); b.cyl('iron', 1.405, .40, e, .028, .055, 'along', 8)

# ---- cowls, on their own picture
class Skin(Mesh):
    @staticmethod
    def sw(n, u, t): return rs.uv(n, 130*min(1, max(0, u)), 130*min(1, max(0, t)))
    def turn(w, pts, sw, seg=48):                        # lathe in one plain colour
        for (x0, r0), (x1, r1) in zip(pts, pts[1:]):
            for j in range(seg): a, b = 360*j/seg, 360*(j+1)/seg; t = .2+.6*abs((j*6/seg) % 2-1); w.quad([w.p(x0, r0, a), w.p(x1, r1, a), w.p(x1, r1, b), w.p(x0, r0, b)], [w.sw(sw, t, .3), w.sw(sw, t, .7), w.sw(sw, t+.1, .7), w.sw(sw, t+.1, .3)])
    def wrap(w, name, rings, x0=None):
        """Painted skin through rings [(x, radius, height of the middle)]; its place on the picture goes by the way along the skin and by the angle from the crown."""
        x0 = rings[0][0] if x0 is None else x0; R0 = max(r for _, r, _ in rings); d = [max(0, rings[0][0]-x0)]
        for p, q in zip(rings, rings[1:]): d.append(d[-1]+max(abs(q[0]-p[0]), 0 if name == 'tail' or 'skin' in name else .7*math.dist(p[:2], q[:2])))
        f = lambda r, a, l: V((r*math.cos(math.radians(a)), l+r*math.sin(math.radians(a)), 0))
        T = lambda j: R0*math.radians(min(j, 48-j)*7.5)*rs.PX
        for (xa, ra, la), (xb, rb, lb), da, db in zip(rings, rings[1:], d, d[1:]):
            for j in range(48):
                a, e = 90+7.5*j, 97.5+7.5*j; P = [f(ra, a, la), f(rb, a, lb), f(rb, e, lb), f(ra, e, la)]
                for p, x in zip(P, (xa, xb, xb, xa)): p.z = w.L/2-x
                w.quad(P, [rs.uv(name, *q) for q in ((T(j), da*rs.PX), (T(j), db*rs.PX), (T(j+1), db*rs.PX), (T(j+1), da*rs.PX))])
def radius(P, x): return rs.lerp(P, x)[0]
def drop(w, x, a, r, l, h, t, seg=12, back=1.5, sw='paint'):
    """Teardrop bump, round in front and drawn out behind: half length, half width, height."""
    f = w.frame(x, r, a); out = []; fall = lambda z: radius(PROF, min(PROF[-1][0], max(PROF[0][0], x-z)))-r
    for k, z in ((1, 0), (.86, .5), (.55, .86), (0, 1)):
        ring = []
        for q in (2*math.pi*j/seg for j in range(seg)): X, Z = h*k*math.cos(q), l*k*math.sin(q)*(1 if math.sin(q) > 0 else back); ring.append(f@V((X, t*z-.004+fall(Z)-X*X/(2*r), Z)))
        out.append(ring)
    for A, B in zip(out, out[1:]):
        for j in range(seg):
            n = (j+1) % seg; q = [A[j], B[j], B[n], A[n]]; u = [(.5+.3*math.cos(6.283*i/seg), .5+.3*math.sin(6.283*i/seg)) for i in (j, j, n, n)]
            if B is out[-1]: q.pop(2); u.pop(2)
            w.quad(q, [w.sw(sw, *z) for z in u])
def spot(w, x, a, l, h, r, sw='black', seg=14):          # flat oval laid on the skin
    f = w.frame(x, r, a); w.quad([f@V((h*math.cos(q), -(h*math.cos(q))**2/(2*r), l*math.sin(q))) for q in (2*math.pi*j/seg for j in range(seg))], [w.sw(sw, .5+.3*math.cos(6.283*j/seg), .5+.3*math.sin(6.283*j/seg)) for j in range(seg)])
def fairing(w, x0, x1, a, r1, half):
    """Tapering fairing behind a cylinder: its front stands up to radius r1 at x0, its end lies on the skin at x1."""
    n, m = 8, 5; rows = []
    for i in range(m+1):
        t = i/m; x = x0+(x1-x0)*t; f = w.frame(x, 0, a); base = radius(g['skin'], x)-.012; top = base+(r1-base)*(1-t)**.9+.004; h = half*(1-.72*t)
        rows.append([f@V((h*math.copysign(abs(math.cos(q))**.6, math.cos(q)), base+(top-base)*math.sin(q)**.6 if 0 < k < n else base, 0)) for k, q in ((k, math.pi*k/n) for k in range(n+1))])
    for A, B in zip(rows, rows[1:]):
        for k in range(n): w.quad([A[k], B[k], B[k+1], A[k+1]], [w.sw('paint', .2+.6*q/n, .5) for q in (k, k, k+1, k+1)])
    w.quad(rows[0], [w.sw('dark', .2+.6*k/n, .5) for k in range(n+1)]); w.quad(rows[-1][::-1], [w.sw('paint', .2+.6*k/n, .5) for k in range(n+1)])
PROF = g['cowl']
def pipes(w, long):
    """The Bristols' two exhaust pipes, from the collector in front along the lower sides."""
    for s in (-1, 1):
        A = lambda d: 270+s*d
        if NAME == 'jupiter7': P = [(.53, .31, A(40)), (.58, .47, A(40)), (.68, .575, A(40)), (1.0, .610, A(39)), (1.49, .660, A(36))]+[(2.0, .745, A(31)), (2.28, .795, A(28))]*long; r = .038
        else: P = [(.52, .60, A(52)), (.62, .69, A(51)), (.90, .725, A(47)), (1.20, .745, A(42)), (1.58, .770, A(37))]+[(2.05, .815, A(33))]*long; r = .042
        w.pipe('iron', P, r, 10, 3); f = P[-1]; w.cyl('black', f[0]+.001, f[1], f[2], r*.8, .008, 'along', 10)
        for x, q, a in P[3:-1]: w.box('steel', x, q-.02, a, (r*2.3, r*2.4, .025), .006)            # straps
def front(w, long=False):
    turn, k = w.turn, NAME
    w.wrap(k+'_cowl', [(x, r, 0) for x, r in PROF]); turn(g['inner'], 'dark')
    if k == 'jupiter7':
        turn([(.455, .215), (.47, .150)], 'dark', 32)
        for a in CYL:                                    # and an exhaust pipe from every cylinder forward into the nose, which is the collector
            fairing(w, XC+.085, 1.24, a, .600, .098); w.pipe('iron', [(XC-.06, .640, a+4), (.60, .645, a+4), (.535, .56, a+4), (.545, .40, a+4), (.575, .32, a+4)], .026, 8, 3)
        pipes(w, long)
    if k == 'r1340':
        for a in CYL:                                    # one short exhaust stub a cylinder, out from under the ring
            w.pipe('iron', [(.56, .56, a-13), (.66, .545, a-13), (.80, .555, a-13)], .030, 8, 2); w.cyl('black', .801, .555, a-13, .024, .006, 'along', 8)
            w.pipe('steel', [(XC+.02, .57, a+20), (XC+.02, .652, a+20)], .008, 5, 1)
    if k == 'm62':
        turn([(.41, .18), (.405, .29), (.402, .545), (.405, .546)], 'paint'); turn([(.44, .30), (.41, .18)], 'dark')
        for a in CYL:                                    # shutters: nine openings half closed
            spot(w, .4005, a, .0, .0, .1); f = w.frame(.399, .42, a); q = [f@V((x, y_, 0)) for x, y_ in ((-.075, -.085), (.075, -.085), (.120, .085), (-.120, .085))]; w.quad(q, [w.sw('black', *z) for z in ((.2, .2), (.8, .2), (.8, .8), (.2, .8))])
            f = w.frame(.396, .42, a); q = [f@V((x, y_, 0)) for x, y_ in ((-.075, -.085), (.0, -.085), (.0, .085), (-.120, .085))]; w.quad(q, [w.sw('paint', *z) for z in ((.2, .2), (.8, .2), (.8, .8), (.2, .8))])
        for z, x in ((42, 1.13), (5, 1.17), (-40, 1.12), (-76, 1.10)):
            for a in (z, 180-z): r = radius(PROF, x); spot(w, x, a, .070, .046, r+.003); w.pipe('iron', [(x-.05, r-.05, a), (x, r-.012, a), (x+.075, r+.012, a)], .030, 9, 2)
        w.box('paint', .60, .680, 270, (.20, .07, .30), .025); w.box('black', .448, .688, 270, (.15, .035, .012), .003)      # air intake under the chin
    if k == 'bmw132':
        for i in range(18): drop(w, .665, 100+20*i, radius(PROF, .665)-.002, .130, .070, .072, back=1.8)
        for s in (-1, 1): w.pipe('iron', [(1.10, .50, 270+s*38), (1.22, .565, 270+s*38), (1.36, .600, 270+s*38)], .042, 10, 2); w.cyl('black', 1.361, .600, 270+s*38, .034, .006, 'along', 10)
    if k == 'mercury':
        turn(rs.RING, 'iron')
        for a in CYL: drop(w, .775, a, radius(PROF, .775)-.002, .085, .092, .042)
        pipes(w, long)
X0 = g['skin'][0][0]
w = Skin(L); front(w, True); w.wrap(NAME+'_skin', [(x, r, 0) for x, r in g['skin']])
RB = g['skin'][-1][1]; q0 = rs.RECT['end']; pts = [(RB*math.cos(math.radians(7.5*j)), RB*math.sin(math.radians(7.5*j))) for j in range(48)]; w.quad([pt(w, L, *p) for p in pts][::-1], [rs.uv('end', 240+p[0]*360, 240-p[1]*360) for p in pts][::-1])
def nacelle(lift):
    n = Skin(L); front(n); XB = L-.10; XT = X0+rs.TAIL; X = [x for x, _ in g['skin'] if x < XB]+[XB+(XT-XB)*t for t in (0, .13, .27, .41, .54, .66, .76, .85, .92, .97, .992, .99999)]
    def ring(x): t = max(0, (x-XB)/(XT-XB)); return x, max(.003, (radius(g['skin'], x) if x < XB else RB)*math.sqrt(max(0, 1-t**2.3))*(1-.12*t)), lift*t**1.6
    n.wrap('tail', [ring(x) for x in X], X0); return n, lambda x, m=18: (lambda r: [V((r[1]*math.cos(6.28319*j/m), r[2]+r[1]*math.sin(6.28319*j/m), L/2-r[0])) for j in range(m)])(ring(x)), XB, XT
n, ring, XB, XT = nacelle(RB*.45); z, ring0, _, _ = nacelle(0)

# ---- propeller
h = Mesh(L); U = lambda j, m: .905+.075*abs((j*6/m) % 2-1)
def dome(pts, seg=36):
    for i, ((x0, r0), (x1, r1)) in enumerate(zip(pts, pts[1:])):
        for j in range(seg):
            a, b = 360*j/seg, 360*(j+1)/seg; T = lambda j, i: (U(j, seg), h.bv('paint', .1+.8*i/(len(pts)-1))); q = [(h.p(x0, r0, a), T(j, i)), (h.p(x1, r1, a), T(j, i+1)), (h.p(x1, r1, b), T(j+1, i+1)), (h.p(x0, r0, b), T(j+1, i))]
            if r0 == 0: q.pop(3)
            h.quad([p for p, _ in q], [t for _, t in q])
HUB = {'jupiter7': .285, 'r1340': .10, 'm62': .28, 'bmw132': .16, 'mercury': .16}[NAME]
if NAME == 'jupiter7':                                    # claw for the starter truck, then the blunt spinner round a wooden propeller
    h.lathe('steel', [(0, 0), (0, .030), (.05, .034), (.055, .024), (.20, .030), (.24, .050)], 14); dome([(.232, .045), (.236, .110), (.25, .155), (.28, .193), (.32, .226), (.37, .256), (.42, .280), (.442, .285)]); h.lathe('steel', [(.442, .285), (.446, .10)], 36); TOP = .05
elif NAME == 'r1340': h.lathe('steel', [(0, 0), (.004, .034), (.03, .044), (.045, .062), (.19, .064), (.20, .052), (.22, .052)], 18); TOP = .07
elif NAME == 'm62': dome([(0, 0), (.006, .045), (.028, .098), (.07, .150), (.125, .195), (.19, .230), (.26, .256), (.33, .274), (.382, .280)]); h.lathe('steel', [(.382, .280), (.386, .08)], 36); TOP = .10
elif NAME == 'bmw132': h.lathe('alu', [(0, 0), (.004, .045), (.018, .060), (.09, .066), (.10, .092), (.28, .098), (.30, .070), (.34, .062)], 20); TOP = .10
else: dome([(0, 0), (.006, .030), (.025, .062), (.06, .096), (.11, .126), (.17, .149), (.225, .158)], 30); h.lathe('steel', [(.225, .158), (.232, .150), (.235, .08), (.33, .08), (.335, .05)], 24); TOP = .09
N = g['n']; hub_r = .075 if NAME == 'r1340' else HUB
if NAME != 'jupiter7':
    for k in range(N): h.cyl('steel', XP, HUB*.8+.02, 90+360/N*k, .058, .13, 'out', 14); h.cyl('iron', XP, HUB*.8+.075, 90+360/N*k, .063, .024, 'out', 14)
p = Mesh(L); pitch = lambda r: math.degrees(math.atan(.75*RP*math.tan(math.radians(23))/r)); BLUR = {'jupiter7': 'kerbach_mercedes'}.get(NAME, 'kerbach_radial')
if NAME == 'jupiter7':
    bm = own_mat('kerbach_mercedes', 'KSP/Specular', 'kerbach_mercedes'); T_, DT = (.001, .999, 389, 389, 116), (256, 768, 250)      # the wood's lower half has no other engine's lettering on it
    ST = [(r*RP, c_, t, w_ or pitch(r*RP)) for r, c_, t, w_ in ((.03, .150, .110, 12), (.12, .140, .100, 26), (.21, .150, .080, 42), (.32, .178, .056, 0), (.45, .204, .040, 0), (.60, .212, .029, 0), (.75, .200, .021, 0), (.87, .170, .015, 0), (.95, .120, .010, 0), (.985, .070, .007, 0), (1, .025, .005, 0))]
else:
    bm = cylmat; T_, DT = {'r1340': ((.501, .925, 514, 578, 60), (704, 832, 160)), 'm62': ((0, 1, 258, 258, 124), (256, 768, 249.856)), 'bmw132': ((0, .92, 258, 258, 124), (256, 768, 226)), 'mercury': ((.501, .925, 514, 578, 60), (704, 832, 160))}[NAME]
    k = {'r1340': .98, 'm62': 1.05, 'bmw132': 1.10, 'mercury': 1.0}[NAME]
    ST = [(max(r*RP, HUB*.8) if r < .2 else r*RP, c_*k, t, min(60, pitch(r*RP))) for r, c_, t in ((.12, .086, .086), (.20, .100, .074), (.28, .152, .052), (.41, .200, .035), (.58, .218, .025), (.74, .206, .018), (.87, .168, .013), (.95, .116, .009), (1, .040, .006))]
blades(p, XP, RP, N, ST, tex=T_); q = Mesh(L); disc(q, XP, RP, tex=DT); blurmat = own_mat('kerbach_blur', 'KSP/Alpha/Translucent', BLUR)

O = {}
for m, k in ((c, 'Core'), (b, 'Bare'), (w, 'Cowl'), (n, 'AltCowl'), (z, 'StraightCowl')): O[k] = m.obj(k, cowlmat if isinstance(m, Skin) else mat, root)
O['Cylinders'] = y.obj('Cylinders', cylmat, root)
hold = empty('PropAnim', parent=root); spin = empty('PropSpin', parent=hold)
O['Hub'] = h.obj('Hub', mat, spin); O['Blades'] = p.obj('Blades', bm, spin); O['Blur'] = q.obj('Blur', blurmat, spin)
print(NAME, {k: len(o.data.polygons) for k, o in O.items()})
# attachment surfaces. The propeller blades have none, so they cannot hit anything.
xm, H1 = E.xm, HEAD-.012
hull(O['Core'], 'CoreHull1', [(0, .03), (XP, max(.06, HUB)), (XP+.10, max(.06, HUB))], L, 12); hull(O['Core'], 'CoreHull2', [(xm(.65), .10*S), (xm(.725), .195*S), (xm(.875), .292*S)], L)
hull(O['Bare'], 'BareHull1', [(XC-.11, H1), (XC+.09, H1)], L); hull(O['Bare'], 'BareHull2', [(XC+.09, .60*S), (xm(1.35), .60*S)], L); hull(O['Bare'], 'BareHull3', [(xm(1.35), .42*S), (L, .59*S)], L)
FH = [(.45, .20), (.50, .313), (.62, .40), (.74, .66), (.92, .66), (1.20, .545)] if NAME == 'jupiter7' else ([(x, r) for x, r in rs.RING[1::3]] if NAME == 'mercury' else [])+[(x, r) for x, r in PROF[1::2]]+[PROF[-1]]
hull(O['Cowl'], 'CowlHull1', FH, L); hull(O['Cowl'], 'CowlHull2', [(max(X0+.03, FH[-1][0]-.05), radius(g['skin'], FH[-1][0]-.05)), (g['bend'], radius(g['skin'], g['bend'])), (L, RB)], L)
for o, k, f in (('AltCowl', 'AltHull', ring), ('StraightCowl', 'StraightHull', ring0)):
    hull(O[o], k+'1', FH, L); D = XT-XB
    hull(O[o], k+'2', [v for x in (FH[-1][0]-.03, XB, XB+.27*D, XB+.54*D) for v in f(x)], L); hull(O[o], k+'3', [v for x in (XB+.54*D, XB+.76*D, XB+.92*D, XT-.003) for v in f(x)], L)
empty('exhaustTransform', (0, -.62, L/2-min(L, 1.4)), 180, root)
f = f'{sys.argv[1]}/{NAME}.mu'; finish(root, L, f, XP); animate(f, NAME)
open(f'{sys.argv[1]}/{NAME}.cfg', 'w').write(config(NAME, L, L/2-XT, g['bend'], RB))
