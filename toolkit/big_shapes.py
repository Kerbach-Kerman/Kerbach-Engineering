"""Shapes of the medium and heavy cockpits: whole noses of bombers with their glazing, measured off drawings.
big_cockpits.py builds the models from them, big_cockpit_sheet.py paints the pictures. One file in noses/ = one cockpit.
Metres: x = distance behind the tip of the nose, side = to the pilot's right (one half is given, the other mirrors it), up = above the drawing's reference line.

A nose is a body (one half skin from the belly to the crown) with an opening, and patches that stand on it (canopy, windscreen). Every patch is a net of measured rows.
Windows are polygons traced straight off the side, top or bottom view; they are cut out of the skin wherever they fall, get an edge and a pane.

body: x -> top, bot (crown and belly), half (greatest half width), wide (height of the widest place), cs, cu (lower corner: side, up; it only shows where flat > 0), flat (1 = straight from the belly to the corner, 0 = round), n (roundness of the upper half, 2 = oval)
A lopsided nose (noses/he111.py) has two bodies, 'body' for the right half and 'port' for the left, with sides = (1,) and (-1,); side is then measured from the aircraft's middle, not from the nose's.
windows: (view, points, corner radius, 'glass' or 'hole'); view = side, top, bottom or net (u, v as shares of the patch, for panes that are drawn askew)
lines: (view, points, rivets 0 none, 1 one side, 2 both)"""
import math
import numpy as np
from scipy.interpolate import PchipInterpolator, LinearNDInterpolator, NearestNDInterpolator
from shapely.geometry import Polygon, box

class Patch:
    """A net of points, evenly spaced in u (along the aircraft) and v (round it), both in metres."""
    def __init__(s, name, P, U, W, us, vs, windows=(), lines=(), crease=(), rivets=()):
        s.main, s.sides = name in ('body', 'port'), (1, -1)      # main = a fuselage's skin; sides = which halves it makes: 1 right, -1 left
        s.name, s.P, s.U, s.W, s.us, s.vs, s.windows, s.lines, s.crease, s.rivets = name, np.asarray(P, float), U, W, us, vs, windows, lines, crease, rivets
        a = np.gradient(s.P, axis=0); b = np.gradient(s.P, axis=1); n = np.cross(a, b); l = np.linalg.norm(n, axis=2, keepdims=True); s.N = n/np.maximum(l, 1e-12); mid = np.array((s.P[..., 0].mean(), 0, s.P[..., 2].min() if not s.main else 0))
        s.N[(s.N*(s.P-mid)).sum(2) < 0] *= -1; s.N[0] = (-1, 0, 0) if s.main else s.N[0]; s.back = {}
    def at(s, u, v, table=None):
        A = s.P if table is None else table; R, C = A.shape[:2]; i, j = min(max(u/s.U, 0), 1)*(R-1), min(max(v/s.W, 0), 1)*(C-1); a, b = min(int(i), R-2), min(int(j), C-2); f, g = i-a, j-b
        return (A[a, b]*(1-f)+A[a+1, b]*f)*(1-g)+(A[a, b+1]*(1-f)+A[a+1, b+1]*f)*g
    def normal(s, u, v): n = s.at(u, v, s.N); return n/max(1e-9, np.linalg.norm(n))
    def find(s, view, p):
        """u, v of a point of a drawing."""
        if view == 'net': return p[0]*s.U, p[1]*s.W
        if view not in s.back:
            R, C = s.P.shape[:2]; u, v = np.meshgrid(np.linspace(0, s.U, R), np.linspace(0, s.W, C), indexing='ij'); k = dict(side=(0, 2), top=(0, 1), bottom=(0, 1))[view]; ok = np.ones((R, C), bool)
            if s.main and view != 'side': w = s.P[..., 1].argmax(1)[:, None]; c = np.arange(C)[None]; ok = c >= w if view == 'top' else c <= w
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

# every file in noses/ is one cockpit: shape() here, furnish() and CREW for big_cockpits.py. Threads that build different cockpits so never touch the same file.
def nose(id): import importlib.util, os; f = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'noses', id+'.py'); q = importlib.util.spec_from_file_location('nose_'+id, f); m = importlib.util.module_from_spec(q); q.loader.exec_module(m); return m
def _ids(): import os; return sorted(f[:-3] for f in os.listdir(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'noses')) if f.endswith('.py'))
NOSES = {id: (lambda id=id: nose(id).shape()) for id in _ids()}

# ---- places on a cockpit's own picture: the body's half skin (belly left, crown right, nose at the top), the patches beside it, the inside's lining, plain materials
SIZE = 2048
def layout(q):
    b = q['body']; o = q.get('port'); s = min(q.get('room', 1340)/b.W, 2024/b.U) if not o else min(1340/max(b.W, o.W), 1996/2/b.U); r = dict(body=(10, 10, b.W*s, b.U*s)); r.update(dict(port=(10, 38+b.U*s, o.W*s, o.U*s)) if o else {}); wide = max(b.W, o.W if o else 0); x0 = 10+wide*s+18; x, y, h = x0, 10, 0
    items = [(p.name, p.W*s, p.U*s) for p in q['patches']]+[('lining', b.W*95, b.U*95), ('back', 300, 300)]+[(n, 120, 120) for n in ('plain', 'metal', 'dark', 'inner')]
    for n, w, t in sorted(items, key=lambda i: -i[2]):
        if x+w > SIZE-10: x, y, h = x0, y+h+18, 0
        assert x+w <= SIZE-8 and y+t <= SIZE-8, ('no room on the picture for', n, w, t); r[n] = (x, y, w, t); x += w+18; h = max(h, t)
    return r, s
