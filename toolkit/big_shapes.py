"""Shapes of the medium and heavy cockpits: whole noses of bombers with their glazing, measured off drawings.
big_cockpits.py builds the models from them, big_cockpit_sheet.py paints the pictures. One entry of NOSES = one cockpit.
Metres: x = distance behind the tip of the nose, side = to the pilot's right (one half is given, the other mirrors it), up = above the drawing's reference line.

A nose is a body (one half skin from the belly to the crown) with an opening, and patches that stand on it (canopy, windscreen). Every patch is a net of measured rows.
Windows are polygons traced straight off the side, top or bottom view; they are cut out of the skin wherever they fall, get an edge and a pane.

body: x -> top, bot (crown and belly), half (greatest half width), wide (height of the widest place), cs, cu (lower corner: side, up; it only shows where flat > 0), flat (1 = straight from the belly to the corner, 0 = round), n (roundness of the upper half, 2 = oval)
windows: (view, points, corner radius, 'glass' or 'hole'); view = side, top, bottom or net (u, v as shares of the patch, for panes that are drawn askew)
lines: (view, points, rivets 0 none, 1 one side, 2 both)"""
import math
import numpy as np
from scipy.interpolate import PchipInterpolator, LinearNDInterpolator, NearestNDInterpolator
from shapely.geometry import Polygon, box

class Patch:
    """A net of points, evenly spaced in u (along the aircraft) and v (round it), both in metres."""
    def __init__(s, name, P, U, W, us, vs, windows=(), lines=(), crease=(), rivets=()):
        s.name, s.P, s.U, s.W, s.us, s.vs, s.windows, s.lines, s.crease, s.rivets = name, np.asarray(P, float), U, W, us, vs, windows, lines, crease, rivets
        a = np.gradient(s.P, axis=0); b = np.gradient(s.P, axis=1); n = np.cross(a, b); l = np.linalg.norm(n, axis=2, keepdims=True); s.N = n/np.maximum(l, 1e-12); mid = np.array((s.P[..., 0].mean(), 0, s.P[..., 2].min() if name != 'body' else 0))
        s.N[(s.N*(s.P-mid)).sum(2) < 0] *= -1; s.N[0] = (-1, 0, 0) if name == 'body' else s.N[0]; s.back = {}
    def at(s, u, v, table=None):
        A = s.P if table is None else table; R, C = A.shape[:2]; i, j = min(max(u/s.U, 0), 1)*(R-1), min(max(v/s.W, 0), 1)*(C-1); a, b = min(int(i), R-2), min(int(j), C-2); f, g = i-a, j-b
        return (A[a, b]*(1-f)+A[a+1, b]*f)*(1-g)+(A[a, b+1]*(1-f)+A[a+1, b+1]*f)*g
    def normal(s, u, v): n = s.at(u, v, s.N); return n/max(1e-9, np.linalg.norm(n))
    def find(s, view, p):
        """u, v of a point of a drawing."""
        if view == 'net': return p[0]*s.U, p[1]*s.W
        if view not in s.back:
            R, C = s.P.shape[:2]; u, v = np.meshgrid(np.linspace(0, s.U, R), np.linspace(0, s.W, C), indexing='ij'); k = dict(side=(0, 2), top=(0, 1), bottom=(0, 1))[view]; ok = np.ones((R, C), bool)
            if s.name == 'body' and view != 'side': w = s.P[..., 1].argmax(1)[:, None]; c = np.arange(C)[None]; ok = c >= w if view == 'top' else c <= w
            q = s.P[..., k][ok]; t = np.stack([u[ok], v[ok]], 1); s.back[view] = LinearNDInterpolator(q, t), NearestNDInterpolator(q, t)
        a, b = s.back[view]; r = a([p])[0]; return tuple(b([p])[0]) if np.isnan(r).any() else tuple(r)
    def trace(s, view, pts, step=.06, closed=False):
        out = []; pts = list(pts)+([pts[0]] if closed else [])
        for a, b in zip(pts, pts[1:]): n = max(1, math.ceil(math.dist(a, b)/(step if view != 'net' else .08))); out += [s.find(view, (a[0]+(b[0]-a[0])*i/n, a[1]+(b[1]-a[1])*i/n)) for i in range(n)]
        return out if closed else out+[s.find(view, pts[-1])]
    def cuts(s):
        """The windows as polygons in u, v."""
        o = []
        for view, pts, r, kind in s.windows:
            p = Polygon(s.trace(view, pts, closed=True)).buffer(0); p = p.buffer(-r, join_style=2).buffer(r, quad_segs=3) if r else p; p = p.buffer(-.010) if kind == 'opening' else p; o.append((p.simplify(.0012).intersection(box(0, 0, s.U, s.W)), kind))
        return o

def body(T, L, xs, n_low=5, n_up=20, R=241, C=97, **k):
    """Half skin from the belly over the lower corner to the crown."""
    names = 'top bot half wide cs cu flat n'.split(); f = {}
    for c in names: t = np.array(T[c], float); f[c] = PchipInterpolator(np.sqrt(t[:, 0]), t[:, 1])           # root of x: the nose is blunt
    def half(x):
        q = {c: float(f[c](math.sqrt(x))) for c in names}; top, bot, h, w, cs, cu, fl, n = (q[c] for c in names); h = max(h, 1e-4); cs = min(cs, h*.97); d = math.sqrt(1-(cs/h)**2); zb = w-(w-cu)/d; a0 = math.acos(cs/h)
        low = [(cs*t, bot+(cu-bot)*(t*fl+(1-fl)*((1-math.sqrt(max(0, 1-(t*cs/h)**2)))/(1-d)))) for t in np.linspace(0, 1, 25)]
        side = [(h*math.cos(a), w-(w-zb)*math.sin(a)) for a in np.linspace(a0, 0, 60)]; up = [(h*max(0, math.cos(a))**(2/n), w+(top-w)*math.sin(a)**(2/n)) for a in np.linspace(0, math.pi/2, 120)[1:]]; return low, side+up
    v0 = max(length(half(x)[0]) for x in np.linspace(.05*L, L, 20)); v1 = max(length(half(x)[1]) for x in np.linspace(.05*L, L, 20)); W = v0+v1; P = []; c0 = round((C-1)*v0/W)
    for x in np.linspace(0, L, R): a, b = half(max(x, 1e-5)); P.append([(x, *p) for p in np.vstack([even(a, c0), even(b, C-1-c0)[1:]])])
    v0 = c0/(C-1)*W; vs = [*np.linspace(0, v0, n_low+1), *np.linspace(v0, W, n_up+1)[1:]]; return Patch('body', P, L, W, xs, vs, crease=((v0, T['crease']),), **k)
def length(p): return sum(math.dist(a, b) for a, b in zip(p, p[1:]))
def even(p, n):
    p = np.asarray(p, float); d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]; t = np.linspace(0, d[-1], n+1); return np.stack([np.interp(t, d, p[:, i]) for i in range(p.shape[1])], 1)
def net(name, rows, nu, nv, R=61, C=49, smooth=False, **k):
    """A patch through rows of points (x, side, up), front to back or bottom to top, all in the same direction; the k-th point of a row belongs to the k-th of the next."""
    rows = [np.asarray(r, float) for r in rows]; w = np.mean([np.r_[0, np.cumsum(np.linalg.norm(np.diff(r, axis=0), axis=1))] for r in rows], axis=0); g = np.mean([length(r) for r in rows]); t = np.linspace(0, w[-1], C)
    A = np.array([(PchipInterpolator(w, r, axis=0) if smooth else lambda q, r=r: np.stack([np.interp(q, w, r[:, i]) for i in range(3)], 1))(t) for r in rows]); d = np.r_[0, np.cumsum([np.linalg.norm(b-a, axis=1).mean() for a, b in zip(A, A[1:])])]
    q = np.linspace(0, d[-1], R); P = np.stack([np.stack([np.interp(q, d, A[:, j, i]) for i in range(3)], 1) for j in range(C)], 1); us = sorted({*np.linspace(0, d[-1], nu+1).round(4), *d.round(4)}); us = [u for i, u in enumerate(us) if i == 0 or u-us[i-1] > .03 or u in d.round(4)]
    return Patch(name, P, d[-1], g, [min(u, d[-1]) for u in us], list(np.linspace(0, g, nv+1)) if isinstance(nv, int) else [g*v for v in nv], **k)
def stand(b, n, view, foot=False):
    """Lets the lower edge of a patch (its first points of every row, or its whole first row) lie on the body's skin."""
    A = n.P if foot else n.P.transpose(1, 0, 2); k = dict(side=(0, 2), top=(0, 1))[view]
    for j in range(A.shape[1]):
        d = np.array(b.at(*b.find(view, A[0, j, k])))-A[0, j]
        for i in range(8): A[i, j] += d*(1-i/8)
    return n
def curve(q): x, z = q[::2], q[1::2]; f = PchipInterpolator(x, z) if len(x) > 2 else lambda t: np.interp(t, x, z); return [(t, float(f(t))) for t in np.linspace(x[0], x[-1], max(2, round((x[-1]-x[0])/.12)))]
def tab(xs, *cols): return [tuple(zip(xs, c)) for c in cols]
rect = lambda x0, x1, y0, y1: ((x0, y0), (x1, y0), (x1, y1), (x0, y1))

# ---- Boeing B-17G. A. Granger's 1:72 sheets (side, top, sections A to D6), 218.7 points a metre by their own scale bar; reference line = the fuselage's circle centre. Built without cheek guns and chin turret, as many G left the works for the depot; the turret is a part of its own.
def b17g():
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
                 ('top', ((.96, 0), (.96, .12), (1.34, .12), (1.34, 0)), 0, 'glass'), ('top', half, 0, 'hole'), ('top', [*sill, (L+.05, .71), (L+.05, 0)], 0, 'opening')],
        lines=[('side', curve(q), 1) for q in long]+[('side', ((x, a), (x, c)), 2) for x, a, c in ((.815, -.69, .70), (1.48, -.90, .90), (2.9, -1.05, 1.0), (4.2, -1.1, .96))]+[('side', ((2.06, -1.0), (2.06, -.24)), 1), ('side', ((3.38, .92), (3.34, 1.02)), 0),
               ('bottom', ((3.42, .20), (3.98, .20), (3.98, .72), (3.42, .72), (3.42, .20)), 1), ('bottom', ((1.6, .35), (L, .35)), 1)],
        rivets=[('side', ((x, a), (x, c))) for x, a, c in ((1.0, -.5, .7), (1.24, -.8, 0), (1.76, -.9, .95), (2.32, -1.0, 1.0), (2.6, -1.0, 1.05), (3.2, -1.05, .95), (3.55, -1.05, .9), (3.87, -1.05, .93), (4.5, -1.05, .95), (4.8, -1.05, .95))])
    skin = lambda x, y: (x, y, float(b.at(*b.find('top', (x, y)))[2])); foot = [skin(*p) for p in even(sill[:4], 8)]; se = lambda x, y=.708: skin(x, y)
    H = lambda x: [se(x), (x, .672, 1.15), (x, .625, 1.40), (x, .612, 1.435)]; top = even([(3.32, 0, 1.425), (3.69, .612, 1.435)], 8)
    screen = net('screen', [foot, top], 5, 8, windows=[('net', ((.12, .055), (.12, .93), (.88, .915), (.88, .055)), .025, 'glass')])
    s0 = foot[-1]; q = lambda t: tuple(s0[i]+(top[-1][i]-s0[i])*t for i in range(3)); side = net('sides', [[s0, q(.40), q(.93), tuple(top[-1])], H(3.80), H(4.38), H(L)], 6, [0, .33, .66, .93, 1], windows=[('side', ((3.575, 1.05), (3.775, 1.395), (4.37, 1.395), (4.37, 1.05)), .035, 'glass'), ('side', rect(4.43, 4.83, 1.05, 1.395), .035, 'glass')], lines=[('side', ((4.40, 1.0), (4.40, 1.42)), 1)])
    arc = ((.612, 1.435), (.598, 1.475), (.555, 1.515), (.45, 1.543), (.25, 1.565), (0, 1.575)); rows = []
    for xc, zc, xe in ((3.32, 1.425, 3.69), (3.38, 1.487, 3.705), (3.47, 1.535, 3.735), (3.60, 1.563, 3.79), (3.82, 1.575, 3.92), (4.4, 1.575, 4.4), (L, 1.575, L)):
        k = (zc-1.425)/.15; rows.append([(xc+(xe-xc)*y/.612, y, 1.435-.010*(1-y/.612)*(1-k)+(z-1.435)*k) for y, z in arc])
    roof = net('roof', rows, 9, 9, windows=[('top', ((3.60, .25), (4.04, .25), (4.04, .54), (3.82, .54)), .04, 'glass')], lines=[('top', ((3.60, 0), (L, 0)), 1), ('top', ((4.2, 0), (4.2, .6)), 2)], smooth=True)
    stand(b, screen, 'top', True); stand(b, side, 'top')
    return dict(L=L, body=b, patches=[screen, side, roof], sill=sill, foot=foot, top=top, rear=[tuple(p[1:]) for p in H(L)]+list(arc[1:]), node=0., dome=(2.03, .225, 1.085, 1.215))

# ---- Tupolev Tu-2S. Model builder's sheets (Tu2-1, Tu2-2, in 1:75, 157.6 points a metre; sections A to K in 1:40, 295 points a metre); reference line = the drawn axis. Checked against the length of 13.8 m.
def tu2():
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

NOSES = dict(b17g=b17g, tu2=tu2)

# ---- places on a cockpit's own picture: the body's half skin (belly left, crown right, nose at the top), the patches beside it, the inside's lining, plain materials
SIZE = 2048
def layout(q):
    b = q['body']; s = min(1340/b.W, 2024/b.U); r = dict(body=(10, 10, b.W*s, b.U*s)); x0 = 10+b.W*s+18; x, y, h = x0, 10, 0
    items = [(p.name, p.W*s, p.U*s) for p in q['patches']]+[('lining', b.W*95, b.U*95), ('back', 300, 300)]+[(n, 120, 120) for n in ('plain', 'metal', 'dark', 'inner')]
    for n, w, t in sorted(items, key=lambda i: -i[2]):
        if x+w > SIZE-10: x, y, h = x0, y+h+18, 0
        assert x+w <= SIZE-8 and y+t <= SIZE-8, ('no room on the picture for', n, w, t); r[n] = (x, y, w, t); x += w+18; h = max(h, t)
    return r, s
