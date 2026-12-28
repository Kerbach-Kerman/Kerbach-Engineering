"""Medium and heavy cockpits: the whole nose of a bomber, glazed as the real one, with a furnished cockpit for two to four kerbals.
Usage: python big_cockpits.py OUTDIR id [iva]   writes cockpit_<id>.mu, cockpit_iva_<id>.mu, cockpit_<id>.cfg and ../Spaces/cockpit_iva_<id>.cfg. OUTDIR is GameData/KerbachEngineering/Parts.
Shapes and windows are in big_shapes.py; the outside's picture kerbach_nose_<id>.png comes from big_cockpit_sheet.py, the furniture's kerbach_office.png from cockpit_sheet.py.
A new one = an entry in big_shapes.NOSES, one in CREWS below with its furniture, and a line in strategy_tags.py (role cockpit). Axes and the way KSP hangs an interior are as in cockpits.py: roof = Unity -Z.
cockpit_view.py renders these too. Never move the rear attach point of a finished cockpit: saved craft depend on it."""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
import big_shapes as shapes
from cockpits import B, V, M, office, shader, start, empty, hull, bpy
from mathutils import geometry
from shapely.geometry import Point
from shapely.ops import unary_union
from strategy_tags import tagged
DEEP = .020                                             # thickness of the skin with its lining

class Nose:
    def __init__(s, id):
        s.id = id; s.q = shapes.NOSES[id](); s.L = s.q['L']; s.r, s.s = shapes.layout(s.q); s.body = s.q['body']; s.skin, s.lining, s.fr, s.gl, s.off = (B(s.L) for _ in range(5))
    def uv(s, name, u, v): x, y, w, h = s.r[name]; return (x+v*w)/shapes.SIZE, 1-(y+u*h)/shapes.SIZE        # u down the picture (rearwards), v across it
    def sw(s, name): return lambda u, v: s.uv(name, v, u)
    def outline(s, x):
        """Outer half section at x, belly to crown, canopy included: (side, up)."""
        b = s.body; o = [tuple(b.at(x, v)[1:]) for v in np.linspace(0, b.W, 61)]
        for n in s.q['patches']:                         # what stands on the body is higher than it at the same side
            P = n.P.reshape(-1, 3); near = P[abs(P[:, 0]-x) < .05]
            if len(near) > 8: o = [(y, max([z]+[q[2] for q in near if abs(q[1]-y) < .02 and q[2] > z])) for y, z in o]
        return o
    def wide(s, x, up):
        """Half width inside the skin at a height."""
        o = [tuple(s.body.at(x, v)[1:]) for v in np.linspace(0, s.body.W, 61)]; c = [a[0]+(b[0]-a[0])*(up-a[1])/(b[1]-a[1]) for a, b in zip(o, o[1:]) if min(a[1], b[1]) <= up <= max(a[1], b[1]) and a[1] != b[1]]; return max(0, max(c, default=0)-DEEP-.004)

    def patch(s, p):
        """Skin, panes, window edges and lining of one patch, both sides."""
        cuts = p.cuts(); T = 1e-6; pts, edges, polys = [], [], []; whole = shapes.box(0, 0, p.U, p.W); gone = unary_union([c for c, k in cuts if k == 'opening']) if cuts else None
        def add(q): pts.append(q); return len(pts)-1
        def ring(c, step=.13):
            P = list(c.exterior.coords)[:-1]; o = []
            for a, b in zip(P, P[1:]+P[:1]): n = max(1, math.ceil(math.dist(a, b)/step)); o += [(a[0]+(b[0]-a[0])*i/n, a[1]+(b[1]-a[1])*i/n) for i in range(n)]
            return o
        frame = [(u, 0) for u in p.us]+[(p.U, v) for v in p.vs[1:]]+[(u, p.W) for u in p.us[-2::-1]]+[(0, v) for v in p.vs[-2:0:-1]]; loops = [frame]
        for c, k in cuts: loops.append(ring(c, .13 if k != 'opening' else .20))
        for l in loops: i = [add(q) for q in l]; edges += list(zip(i, i[1:]+i[:1]))
        for v, end in p.crease:
            i = [add((u, v)) for u in p.us if u <= end]; edges += list(zip(i, i[1:]))
        if p.name == 'body':                             # the first rows lie much closer together than their points: hold each ring together, or the net jumps over it
            for u in p.us[1:]:
                if u < .16: i = [add((u, v)) for v in p.vs]; edges += list(zip(i, i[1:]))
        lines = [c.exterior for c, _ in cuts]
        for u in p.us[1:-1]:
            for v in p.vs[1:-1]:
                q = Point(u, v)
                if not any(l.distance(q) < .022 for l in lines) and not any(abs(v-c) < .01 and u <= e for c, e in p.crease): add((u, v))
        vs, _, tris, _, _, _ = geometry.delaunay_2d_cdt([V(q) for q in pts], edges, [], 0, 1e-5); X = [p.at(*q) for q in vs]; N = [p.normal(*q) for q in vs]
        if p.name == 'body':                             # the front edge of the net is one point, the tip
            tip = [i for i, q in enumerate(vs) if q[0] < 1e-6]; c = np.mean([X[i] for i in tip], axis=0)*(1, 0, 1)
            for i in tip: X[i], N[i] = c, np.array((-1., 0, 0))
        kind = lambda t: next((k for c, k in cuts if c.contains(Point(sum(vs[i][0] for i in t)/3, sum(vs[i][1] for i in t)/3))), 'skin')
        joint = [c.exterior for c, k in cuts if k == 'opening']+([shapes.box(0, 0, p.U, 2*p.W).exterior] if p.name != 'body' else [])                       # where patches meet, the lining comes out to the skin, so that no light gets in
        deep = [.001 if any(j.distance(Point(*q)) < .004 for j in joint) else DEEP for q in vs]
        at = lambda q, m: V((m*q[1], -q[2], s.L/2-q[0])); to = lambda n, m: V((m*n[1], -n[2], -n[0]))
        for t in tris:
            k = kind(t); flat = np.linalg.norm(np.cross(X[t[1]]-X[t[0]], X[t[2]]-X[t[0]])) < 1e-9
            if k in ('opening', 'hole') or flat: continue
            n = sum(N[i] for i in t); share = [(vs[i][0]/p.U, vs[i][1]/p.W) for i in t]
            for m in (1, -1):
                if k == 'glass': s.gl.face([at(X[i]-N[i]*.006, m) for i in t], [(.1+.8*b, .1+.8*a) for a, b in share], to(n, m)); continue
                s.skin.face([at(X[i], m) for i in t], [s.uv(p.name, *q) for q in share], to(n, m))
                if p.name == 'body': luv = [s.uv('lining', *q) for q in share]
                else: luv = [s.uv('inner', *q) for q in share]
                s.lining.face([at(X[i]-N[i]*deep[i], m) for i in t], luv, -to(n, m))
        if p.name != 'body':                             # frame bars inside along the patch's edges, which also close the joints
            for l in ([(0, v) for v in np.linspace(.018, p.W-.018*(p.at(0, p.W)[1] > .02), 9)], [(p.U, v) for v in np.linspace(.018, p.W-.018*(p.at(p.U, p.W)[1] > .02), 9)], [(u, 0) for u in np.linspace(.018, p.U-.018, 13)]):      # short of the corners, where they would show
                for deep_, r, n in ((.027, .017, 6), (.012, .0096, 6)):      # the thick one shows, the thin one behind it shuts the last slit
                    q = [p.at(*c)-p.normal(*c)*deep_ for c in l if p.at(*c)[0] < s.L-.02]; len(q) > 1 and [s.lining.tube(s.sw('inner'), [(c[0], m*c[1], c[2]) for c in q], r, n) for m in (1, -1)]
        for c, k in cuts:                                # edges of windows, from the skin to the lining
            if k == 'opening': continue
            l = ring(c); P = s.sw('plain')
            for a, b in zip(l, l[1:]+l[:1]):
                if any(abs(a[i]-e) < 1e-4 and abs(b[i]-e) < 1e-4 for i, e in ((0, 0), (0, p.U), (1, 0), (1, p.W))): continue
                A, B_, na, nb = p.at(*a), p.at(*b), p.normal(*a), p.normal(*b); mid = np.array(c.representative_point().coords[0]); o = p.at(*mid)-(A+B_)/2; near = np.array(c.centroid.coords[0]); o = p.at(*near)-(A+B_)/2
                for m in (1, -1): s.fr.face([at(q, m) for q in (A, B_, B_-nb*DEEP, A-na*DEEP)], [P(.1, .1), P(.9, .1), P(.9, .9), P(.1, .9)], to(o, m))
        assert abs(whole.area-sum(abs((vs[t[1]][0]-vs[t[0]][0])*(vs[t[2]][1]-vs[t[0]][1])-(vs[t[2]][0]-vs[t[0]][0])*(vs[t[1]][1]-vs[t[0]][1]))/2 for t in tris)) < .002, 'the net has gaps'

    # ---- furniture
    def fit(s, x0, x1, z0, z1): return min(s.wide(x, z) for x in (x0, (x0+x1)/2, x1) for z in (z0, (z0+z1)/2, z1))      # half width that a box has room in
    def floor(s, x0, x1, up, mat='dark', n=5):
        X = [x0+(x1-x0)*i/n for i in range(n+1)]
        for a, b in zip(X, X[1:]):
            p, q = s.wide(a, up), s.wide(b, up); s.off.sheet(S(mat), [(a, -p, up), (b, -q, up), (b, q, up), (a, p, up)], (0, 0, 1)); s.off.sheet(S(mat), [(a, -p, up-.03), (b, -q, up-.03), (b, q, up-.03), (a, p, up-.03)], (0, 0, -1))
    def wall(s, x, lo, hi, both=True, top=None):
        """A bulkhead from one height to another, cut to the fuselage; top = its upper edge instead: (side, up) from the skin to the middle."""
        Z = np.linspace(lo, hi, 12); p = [(s.wide(x, z)+.012, z) for z in Z]; p = p+list(top or ()); p += [(-y, z) for y, z in p[::-1] if y > 1e-6]
        for d, o in ((0, -1), (.02, 1))[:2 if both else 1]: s.lining.sheet(s.sw('inner'), [(x+d, y, z) for y, z in p], (o, 0, 0))
    def dial(s, name, x, y, z, r):
        b = s.off; n = 12; c = [(r*math.cos(2*math.pi*i/n), r*math.sin(2*math.pi*i/n)) for i in range(n)]; d = .010
        for (p, q), (u, v) in zip(c, c[1:]+c[:1]): b.sheet(S('steel'), [(x+d, y+p, z+q), (x+d, y+u, z+v), (x, y+u*1.12, z+v*1.12), (x, y+p*1.12, z+q*1.12)], (1, p+u, q+v))
        b.face([b.at(x+d, y+p, z+q) for p, q in c], [office(name, .5+.49*p/r, .5-.49*q/r) for p, q in c], V((0, 0, -1)))
    def card(s, name, x, y0, y1, z0, z1): s.off.face([s.off.at(x, y, z) for y, z in ((y0, z0), (y1, z0), (y1, z1), (y0, z1))], [office(name, u, v) for u, v in ((.03, .8), (.97, .8), (.97, .2), (.03, .2))], V((0, 0, -1)))
    def seat(s, x, y, eye, mat='green', aft=False, w=.215, high=.56, floor=None):
        """Bucket seat under eyes at (x, y, eye)."""
        b = s.off; e = -1 if aft else 1; z = eye-.80; down = z-.42 if floor is None else floor; q = x+e*.115; bx = lambda sw, x0, x1, y0, y1, z0, z1, lean=0, skip='': b.block(sw, min(x0, x1), max(x0, x1), y+y0, y+y1, z0, z1, lean=lean, skip=skip)
        bx(S(mat), q-e*.42, q+e*.02, -w, w, z-.06, z); bx(S('leather'), q-e*.40, q-e*.02, -w+.02, w-.02, z, z+.05); bx(S(mat), q, q+e*.022, -w, w, z-.05, z+high, e*.075); bx(S('leather'), q-e*.035, q, -w+.03, w-.03, z+.05, z+high-.03, e*.070)
        for m in (1, -1): bx(S(mat), q-e*.34, q+e*.03, m*w-.008, m*w+.008, z-.02, z+.18); bx(S('belt'), q-e*.040, q-e*.034, m*.09-.022, m*.09+.022, z+.10, z+high-.02, e*.064); b.tube(S('steel'), [(q-e*.36, y+m*(w-.03), z-.05), (q-e*.36, y+m*(w-.03), down)], .014, 6); b.tube(S('steel'), [(q, y+m*(w-.03), z-.05), (q, y+m*(w-.03), down)], .014, 6)
    def yoke(s, x, y, up, foot, lean=.10):
        """Control column with a wheel, open at the top."""
        b = s.off; b.tube(S('steel'), [(x-lean, y, foot), (x-.03, y, up-.10), (x, y, up)], .026, 8); a = [math.radians(t) for t in range(-230, 51, 20)]; b.tube(S('black'), [(x+.02-.03*math.sin(t), y+.165*math.cos(t), up+.125*math.sin(t)) for t in a], .014, 7)
        b.tube(S('black'), [(x+.02, y-.155, up), (x+.02, y+.155, up)], .012, 6); b.block(S('black'), x-.015, x+.04, y-.045, y+.045, up-.04, up+.04)
    def levers(s, x, y, z, colors, gap=.045, tall=.13, lean=-.04):
        for i, c in enumerate(colors): t = y+(i-(len(colors)-1)/2)*gap; s.off.tube(S('steel'), [(x, t, z), (x+lean, t, z+tall)], .006, 6); s.off.tube(S(c), [(x+lean, t-.014, z+tall), (x+lean, t+.014, z+tall)], .016, 8)
    def coaming(s, x, edge, mat='crackle'):
        """The panel's hood: from the foot of the windscreen (outer points of its base) back to the panel's padded upper edge, (side, up) from the middle outwards."""
        b = s.off; f = [(q[0]+.012, q[1], q[2]-.012) for q in s.q['foot']]; g = [(x+.03, *edge(q[1]/f[-1][1])) for q in f]
        for m in (1, -1):
            for i in range(len(f)-1): b.sheet(S(mat), [(p[0], m*p[1], p[2]) for p in (f[i], f[i+1], g[i+1], g[i])], (0, 0, 1))
        b.tube(S('leather'), [(p[0], -p[1], p[2]) for p in g[:0:-1]]+g, .016, 7)

S = lambda n: (lambda u, v: office(n, u, v))

# ---- the furniture and figures of each cockpit
def furnish_b17g(s):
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
    for x0, x1 in ((1.90, 2.32), (2.32, 2.74)): w = s.fit(x0, x1, -.03, 0); b.block(S('wood'), x0, x1, -w, -.42, -.03, 0)
    w = s.wide(2.2, 0); b.face([b.at(x, y, .004) for x, y in ((2.0, -w+.12), (2.0, -.48), (2.5, -.48), (2.5, -w+.12))], [office('card', *q) for q in ((.05, .2), (.05, .8), (.95, .8), (.95, .2))], V((0, -1, 0)))
    b.tube(S('steel'), [(2.70, -.50, -.03), (2.70, -.50, f2)], .015, 6); s.seat(2.72, -.62, .42, 'green', high=.36, floor=f2); s.dial('compass', 1.905, -.60, .10, .05); b.block(S('black'), 1.86, 1.905, -.68, -.52, .0, .18)
    for x in (1.70, 2.10, 2.50): w = s.fit(x, x+.30, -.62, -.28); b.block(S('green'), x, x+.30, w-.24, w, -.62, -.28)                                    # ammunition boxes
    w = s.fit(2.9, 3.2, -.3, .25); [b.tube(S('yellow'), [(2.95+.14*i, w-.09, -.30), (2.95+.14*i, w-.09, .25)], .06, 10) for i in range(2)]
    return [('Pilot', (ex, -.42, ez), False), ('CoPilot', (ex, .42, ez), False), ('Bombardier', (1.42, 0, .42), False), ('Navigator', (2.72, -.62, .42), False)]

def furnish_tu2(s):
    b = s.off; xp = 1.86; fl = -.22; ex, ey, ez = 2.27, -.10, .81; top = lambda t: (.44*t, .585-.115*t**2)
    s.floor(1.62, 3.815, fl, n=6); s.wall(1.60, -.60, .50, top=[(.18, .57), (0, .60)]); s.coaming(xp, top)
    p = [(.47, .02)]+[top(t) for t in (1, .8, .6, .4, .2, 0)]; b.sheet(S('crackle'), [(xp, y, z) for y, z in p+[(-y, z) for y, z in p[::-1] if y]], (1, 0, 0))
    b.block(S('black'), xp+.001, xp+.010, -.02, .24, .24, .50, skip='f')
    for i, n in enumerate(('airspeed', 'turn', 'altimeter', 'compass', 'climb', 'horizon')): s.dial(n, xp+.011, .11+(i % 3-1)*.082, .435-(i//3)*.10, .036)
    for n, y, z, r in (('clock', -.20, .42, .034), ('compass', -.20, .32, .040), ('oxygen', -.31, .33, .030), ('volts', -.31, .24, .028), ('rpm', .29, .32, .034), ('boost', .37, .31, .030), ('rpm', .29, .235, .034), ('boost', .37, .235, .030), ('oilpress', .29, .15, .030), ('temp', .37, .16, .030), ('fuel', .21, .16, .032)): s.dial(n, xp+.002, y, z, r)
    s.card('switches', xp+.006, -.36, -.22, .10, .18); s.card('switches', xp+.006, -.02, .14, .08, .17)
    b.block(S('steel'), xp-.02, xp+.05, ey-.025, ey+.025, .55, .60); b.tube(S('black'), [(xp-.02, ey, .60), (xp-.02, ey, .67)], .030, 10); b.block(S('leather'), xp+.045, xp+.075, ey-.05, ey+.05, .575, .635)      # gun sight
    s.yoke(2.00, ey, .33, fl, .06); s.seat(ex, ey, ez, 'grey', w=.20, floor=fl); [b.block(S('steel'), 1.90, 1.93, ey+y-.05, ey+y+.05, fl+.06, fl+.20, lean=-.03) for y in (-.13, .13)]
    w = s.fit(1.94, 2.22, .10, .40); b.block(S('black'), 1.94, 2.22, -w, -w+.10, .10, .26); s.levers(2.08, -w+.05, .26, ('black', 'black', 'yellow', 'yellow'), .024, .10); w = s.fit(1.95, 2.35, .02, .22); b.block(S('crackle'), 1.95, 2.35, w-.10, w, .02, .22); s.card('switches', 1.952, w-.09, w-.01, .10, .2)
    b.block(S('steel'), 2.47, 2.485, ey-.22, ey+.22, .05, .72); b.block(S('leather'), 2.445, 2.47, ey-.09, ey+.09, .70, .86); b.block(S('steel'), 2.47, 2.485, ey-.12, ey+.12, .72, .90)                                # armour behind the pilot
    # navigator, facing the tail, with his radio and the ammunition for the gun
    s.seat(2.86, .06, .80, 'grey', True, w=.19, high=.40, floor=fl); r = [(max(0, y-.010), z-.010*(y < .3)) for y, z in s.q['rear']]; s.wall(3.818, -.66, .56, False, top=r[1:])
    b.block(S('black'), 3.40, 3.76, -.36, -.06, -.06, .20); b.block(S('crackle'), 3.40, 3.76, .02, .36, -.10, .16); b.block(S('green'), 3.52, 3.76, -.28, .28, .24, .50); [s.off.tube(S('black'), [(3.40, y, z), (3.385, y, z)], .03, 10) for y, z in ((-.28, .12), (-.15, .12), (-.28, .02), (.10, .06), (.24, .06))]
    b.tube(S('steel'), [(3.45, -.33, .555), (3.55, 0, .60), (3.45, .33, .555)], .016, 6); w = s.fit(2.6, 2.65, -.05, .36); b.tube(S('yellow'), [(2.62, w-.075, -.05), (2.62, w-.075, .36)], .055, 10)
    # nose: couch for aiming, bomb sight and a lining of its own
    f2 = -.44; s.floor(.98, 1.59, f2, 'wood', 3); b.block(S('leather'), 1.0, 1.55, -.17, .17, f2, f2+.06); b.block(S('black'), .62, .74, -.09, .09, -.36, -.20); b.tube(S('black'), [(.68, 0, -.20), (.72, 0, -.02)], .045, 10); b.tube(S('steel'), [(.68, 0, -.36), (.66, 0, -.50)], .03, 8)
    w = s.fit(.98, 1.30, -.02, .20); b.block(S('crackle'), .98, 1.30, -w, -w+.10, -.02, .20); [s.dial(n, 1.302, -w+.055, z, .034) for n, z in (('altimeter', .15), ('airspeed', .05))]
    return [('Pilot', (ex, ey, ez), False), ('Navigator', (2.86, .06, .80), True)]

# what a part's .cfg needs: title, era, country, furniture, weight and fuel are my estimates; side hatch = (x, up) of the way in
CREWS = dict(
 b17g=dict(title='Boeing B-17G Flying Fortress Cockpit', furnish=furnish_b17g, kg=1150, cost=780, entry=5200, size='size2', hatch=(3.95, .75), lamps=((3.95, 0, 1.40, 1.9), (1.5, 0, .55, 2.0)),
  tags='b-17 b17 flying fortress boeing wright cyclone heavy bomber american usaaf eighth air force cockpit nose canopy pilot command',
  text="The nose of the B-17G, from its clear tip to the bulkhead behind the pilots: flight deck for two, and below it the bombardier behind his flat aiming pane and the navigator's table under the astrodome. This is a Fortress without cheek guns and chin turret, so the windows are clean; any turret can be put on the belly. The rear end is the real fuselage with the cabin roof running on.", crew='Room for four kerbals: two pilots, a bombardier and a navigator.', wall=(88, 98, 68)),
 tu2=dict(title='Tupolev Tu-2S Cockpit', furnish=furnish_tu2, kg=620, cost=520, entry=3600, size='size1', hatch=(2.40, .45), lamps=((2.35, 0, .92, 1.5), (1.0, 0, .2, 1.2)),
  tags='tu-2 tu2 tupolev shvetsov ash-82 medium bomber soviet russian vvs cockpit nose canopy pilot command',
  text="The nose of the Tu-2S: a framed canopy that grows out of the fuselage sides, and the glazed chin through which the bombs were aimed. The pilot sits in front, a little to the left; behind the armour the navigator faces the tail. The rear end is the real fuselage.", crew='Room for two kerbals: pilot and navigator.', wall=(98, 106, 112)))

CFG = '''// A bomber's cockpit of Kerbach Engineering. Written by toolkit/big_cockpits.py; change the tables there, not this file.
PART
{{
	name = kerbachCockpit_{id}
	module = Part
	author = Kerbach Engineering
	MODEL
	{{
		model = KerbachEngineering/Parts/cockpit_{id}
	}}
	rescaleFactor = 1
	node_stack_bottom = 0.0, -{h:.4f}, {back:.3f}, 0.0, -1.0, 0.0, {node}
	attachRules = 1,0,1,1,0
	TechRequired = aviation
	entryCost = {entry}
	cost = {cost}
	category = Pods
	subcategory = 0
	title = {title}
	manufacturer = Kerbach Engineering
	description = {text} {crew}
	tags = {tags} aircraft plane kerbach
	mass = {mass:.3f}
	dragModelType = default
	maximum_drag = 0.1
	minimum_drag = 0.1
	angularDrag = 2
	crashTolerance = 40
	maxTemp = 2000
	skinMaxTemp = 2200
	vesselType = Plane
	CrewCapacity = {n}
	bulkheadProfiles = {size}
	INTERNAL
	{{
		name = kerbachCockpit_{id}
	}}
	MODULE
	{{
		name = ModuleCommand
		minimumCrew = 1
	}}
'''
def config(id, n):
    k = CREWS[id]; q = shapes.NOSES[id](); rest = open(os.path.dirname(os.path.abspath(__file__))+'/cockpits.py').read(); rest = rest[rest.index('	MODULE\n	{{\n		name = ModuleScienceExperiment'):rest.index('{intake}')]      # crew report, storage and battery are the same as in the small cockpits
    return tagged(CFG.format(id=id, h=q['L']/2, back=-q['node']+0., node=2 if k['size'] == 'size2' else 1, mass=k['kg']/1000, n=n, **{a: k[a] for a in 'entry cost title text crew tags size'.split()})+rest.replace('{{', '{').replace('}}', '}').replace('amount = 50', f'amount = {50*n}').replace('maxAmount = 50', f'maxAmount = {50*n}')+'}\n')

def build(out, id, iva):
    k = CREWS[id]; s = Nose(id); q = s.q; root, _ = start('cockpit_'+id); tex = 'kerbach_nose_'+id; b = s.off; L = s.L
    for p in [s.body, *q['patches']]: s.patch(p)
    crew = k['furnish'](s); P = s.sw
    rear = [tuple(s.body.at(L, v)[1:]) for v in np.linspace(0, s.body.W, 81)]; sill = q['rear'][0]; low = []                # the rear end: the body up to the sill, then the canopy
    for y, z in rear: 
        if y < sill[0] and z > 0: break
        low.append((y, z))
    rim = low+q['rear']; rim = rim+[(-y, z) for y, z in rim[::-1] if y > 1e-6]; c = q['node']; wide = 2.05*max(max(abs(y), abs(z-c)) for y, z in rim); s.skin.face([b.at(L, y, z) for y, z in rim], [s.uv('back', .5-(z-c)/wide, .5+y/wide) for y, z in rim], V((0, 0, -1)))
    if q['dome']:                                        # the navigator's astrodome on its collar
        x0, r, z0, z1 = q['dome']; n = 24; A = [2*math.pi*i/n for i in range(n)]; skin = lambda x, y: float(s.body.at(*s.body.find('top', (x, abs(y))))[2]); ring = lambda R, z: [(x0+R*math.cos(a), R*math.sin(a), z if z is not None else skin(x0+R*math.cos(a), R*math.sin(a))) for a in A]
        for a_, c_, d, m in ((ring(r+.085, None), ring(r+.035, z0-.008), 1, 'plain'), (ring(r+.035, z0-.008), ring(r+.012, z0), 1, 'plain'), (ring(r+.012, z0), ring(r-.004, z0), 1, 'plain'), (ring(r-.004, z0), ring(r-.004, None), -1, 'plain')):
            for i in range(n):
                j = (i+1) % n; f = [a_[i], c_[i], c_[j], a_[j]]; m_ = np.mean(f, axis=0); o = (m_[0]-x0, m_[1], 0) if m_[2] < z0-.001 else (0, 0, 1); s.fr.face([b.at(*p) for p in f], [P(m)(*z) for z in ((.1, .1), (.1, .9), (.9, .9), (.9, .1))], V((d*o[1], -o[2]-.3*(d > 0), -d*o[0])))
        T = [math.pi/2*i/6 for i in range(7)]; R = [[(x0+r*math.cos(t)*math.cos(a), r*math.cos(t)*math.sin(a), z0+(z1-z0)*math.sin(t)) for a in A] for t in T]
        for u, w in zip(R, R[1:]):
            for i in range(n): j = (i+1) % n; f = [u[i], u[j], w[j], w[i]]; m_ = np.mean(f, axis=0); s.gl.face([b.at(*p) for p in f], [(.2, .2), (.8, .2), (.8, .8), (.2, .8)], V((m_[1], -(m_[2]-z0+.05), -(m_[0]-x0))))
    if id == 'tu2':                                      # aerial mast on the canopy's front frame, and the pitot tube
        s.fr.tube(P('plain'), [(1.86, 0, 1.02), (1.86, 0, 1.44)], .016, 7); s.fr.tube(P('metal'), [(1.70, 0, 1.45), (1.88, 0, 1.45)], .011, 6)
        for m in (1, -1): s.fr.tube(P('plain'), [(x, m*y, z) for x, y, z in ((1.835, .250, .905), (1.875, .277, .916), (1.92, .290, .915), (2.557, .295, .913), (3.13, .295, .912), (3.40, .283, .873), (L, .282, .727))], .010, 6)      # rail between side windows and roof
    if id == 'b17g':                                     # bar between the two panes, and the frame of the flat aiming pane
        s.fr.tube(P('metal'), [(3.06, 0, 1.165), (3.32, 0, 1.43)], .013, 6); v = s.body.crease[0][0]; e = [tuple(s.body.at(x, v)) for x in np.linspace(.13, .775, 12)]
        s.fr.tube(P('metal'), [(x, -y, z) for x, y, z in e[::-1]]+e, .007, 6)
    mat = shader(tex, 'KSP/Bumped Specular', tex); glass, of = shader('kerbach_cockpit_glass', 'KSP/Alpha/Translucent Specular', 'kerbach_cockpit_glass', False, .9), shader('kerbach_office', 'KSP/Bumped Specular', 'kerbach_office', True, .25)
    skin, frames, panes, inside, lining = s.skin.obj('Skin', mat, root, 33), s.fr.obj('Canopy', mat, root, 40), s.gl.obj('Glass', glass, root, 50), b.obj('Office', of, root, 40), s.lining.obj('Lining', mat, root, 45)
    tri = [len(o.data.polygons) for o in (skin, frames, panes, inside, lining)]; print(id, 'skin, frames, glass, furniture, lining', tri, sum(tri), 'triangles'); assert sum(tri) < 22000
    if iva: [bpy.data.objects.remove(o) for o in (skin, panes)]; return interior(out, id, root, (frames, inside, lining), crew)
    X = lambda a, c, n: [a+(c-a)*i/(n-1) for i in range(n)]; cut = .30*L; pts = lambda x, m: [b.at(x, e*p[1], p[2]) for p in (s.body.at(x, v) for v in np.linspace(0, s.body.W, m)) for e in (1, -1)]
    x1 = q['foot'][0][0]; under = lambda x: [p for p in pts(x, 11) if x <= x1 or -p.y <= q['foot'][-1][2]+.02]
    hull(skin, 'NoseHull', [p for x in (.0, .03*L, .08*L, .16*L, cut) for p in pts(x, 9)], 0); hull(skin, 'SkinHull', [p for x in (cut, (cut+x1)/2, x1, L) for p in under(x)], 0)
    hull(frames, 'CanopyHull', [b.at(p[0], m*p[1], p[2]) for n in q['patches'] for p in n.P[::30, ::12].reshape(-1, 3) for m in (1, -1)], 0)
    ex, z = k['hatch']; side = s.wide(ex, z)+DEEP; d, u = V((1, 0, 0)), V((0, -1, 0))                                        # way in and out on the left; see cockpits.py
    for t in ('Airlock', 'Ladder'):
        e = empty(t.lower(), b.at(ex, -side-.20, z-.05), 0, root); e.rotation_euler = M((d.cross(u), d, u)).transposed().to_euler(); p = e.muproperties; p.tag, p.layer = t, 21; p.collider = 'MU_COL_BOX'; p.isTrigger = True; p.size = (.60, .45, .50)
    bpy.context.view_layer.update(); bpy.context.view_layer.objects.active = root; print(bpy.ops.export_object.ksp_mu(filepath=f'{out}/cockpit_{id}.mu')); open(f'{out}/cockpit_{id}.cfg', 'w').write(config(id, len(crew)))

def interior(out, id, root, objs, crew):
    b = B(shapes.NOSES[id]()['L']); root.name = 'cockpit_iva_'+id; pivot = empty('Pivot', (0, 0, 0), 0, root); pivot.rotation_euler = M(((-1, 0, 0), (0, 0, -1), (0, -1, 0))).to_euler()      # undoes how KSP hangs an interior, see cockpits.py
    for o in objs: o.parent = pivot
    for i, (_, (x, y, z), aft) in enumerate(crew):
        for n, p in (('Eyes', b.at(x, y, z)), ('Seat', b.at(x, y, z-.42))):
            e = empty(n+(str(i+1) if i else ''), p, 90, pivot)
            if aft: e.rotation_euler = (M(((-1, 0, 0), (0, 1, 0), (0, 0, -1)))@M(((1, 0, 0), (0, 0, -1), (0, 1, 0)))).to_euler()
    for i, (x, y, z, far) in enumerate(CREWS[id]['lamps']):
        l = bpy.data.lights.new(f'Lamp{i}', 'POINT'); l.color = (1, .95, .86); l.energy = 450; l.use_custom_distance = True; l.cutoff_distance = far
        for j in range(32): l.mulightprop.cullingMask[j] = j in (16, 20)
        lamp = bpy.data.objects.new(f'Lamp{i}', l); bpy.context.collection.objects.link(lamp); lamp.parent = pivot; lamp.location = b.at(x, y, z)
    for q in bpy.data.objects: q.muproperties.layer = 20
    bpy.context.view_layer.update(); bpy.context.view_layer.objects.active = root; print(bpy.ops.export_object.ksp_mu(filepath=f'{out}/cockpit_iva_{id}.mu')); os.makedirs(out+'/../Spaces', exist_ok=True)
    seats = ''.join(f'\tMODULE\n\t{{\n\t\tname = InternalSeat\n\t\tseatTransformName = Seat{i+1 if i else ""}\n\t\tdisplayseatName = {n}\n\t\tallowCrewHelmet = false\n\t}}\n' for i, (n, _, _) in enumerate(crew))
    open(f'{out}/../Spaces/cockpit_iva_{id}.cfg', 'w').write(f'// Interior of a cockpit. Written by toolkit/big_cockpits.py.\nINTERNAL\n{{\n\tname = kerbachCockpit_{id}\n\tMODEL\n\t{{\n\t\tmodel = KerbachEngineering/Parts/cockpit_iva_{id}\n\t}}\n{seats}}}\n')

if __name__ == '__main__':                              # the .mu add-on can only be started once per run
    import subprocess
    build(sys.argv[1], sys.argv[2], 'iva' in sys.argv[3:])
    if 'iva' not in sys.argv[3:]: subprocess.run([sys.executable, __file__, *sys.argv[1:3], 'iva'], check=True); subprocess.run([sys.executable, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'crew_fit.py'), *sys.argv[1:3]], check=True)      # and the places of the kerbals seen from outside
