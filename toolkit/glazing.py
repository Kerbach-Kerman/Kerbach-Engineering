"""Turret shells with real windows, made like the bombers' noses (big_cockpits.py): a smooth skin with a lining behind it, panes of clear glass set into it and an edge round every opening.
A surface is unrolled on a flat chart in metres; windows are polygons on that chart (shapely) and are cut out with a constrained Delaunay mesh. Used by dome_turrets.py and ball_turrets.py, outside and inside."""
import math
import numpy as np
from mathutils import Vector as V, geometry
from shapely.geometry import Point, Polygon, box
from shapely.ops import unary_union
from cockpits import shader
DEEP, SET = .016, .005                                  # thickness of the skin with its lining; how far the glass lies below the skin
def rounded(p, r=.012): return p.buffer(-r).buffer(r, quad_segs=3)
def glass(): return shader('kerbach_cockpit_glass', 'KSP/Alpha/Translucent Specular', 'kerbach_cockpit_glass', False, .9)
def parts(p): return [p] if p.geom_type == 'Polygon' else [q for q in p.geoms if q.geom_type == 'Polygon']

class Chart:
    """at(x, y) -> point on the outside, normal(x, y) -> its direction out, as (side, up, ahead); edge = outline of the chart as a list of points."""
    def __init__(s, at, normal, edge, step=.075): s.at, s.normal, s.edge, s.step = at, normal, edge, step
    def ring(s, poly, step=.05):
        P = list(poly.simplify(.0006).exterior.coords)[:-1]; o = []
        for a, b in zip(P, P[1:]+P[:1]): n = max(1, math.ceil(math.dist(a, b)/step)); o += [(a[0]+(b[0]-a[0])*i/n, a[1]+(b[1]-a[1])*i/n) for i in range(n)]
        return o
    def net(s, cuts):
        """cuts = [(polygon, 'glass' or 'open'), ...], clear of each other and of the edge, or running past the edge."""
        whole = Polygon(s.edge); cuts = [(q, k) for c, k in cuts for q in parts(c.intersection(whole)) if q.area > 2e-4]; pts, edges = [], []; loops = [s.edge]+[s.ring(c) for c, _ in cuts]
        for l in loops: i = list(range(len(pts), len(pts)+len(l))); pts += l; edges += list(zip(i, i[1:]+i[:1]))
        lines = [whole.exterior]+[c.exterior for c, _ in cuts]; x0, y0, x1, y1 = whole.bounds; h = s.step*.866
        for j in range(int((y1-y0)/h)+1):
            for i in range(int((x1-x0)/s.step)+2):
                q = Point(x0+(i-.5*(j % 2))*s.step, y0+(j+.5)*h)
                if whole.contains(q) and all(l.distance(q) > s.step*.42 for l in lines): pts.append((q.x, q.y))
        P, _, T, _, _, _ = geometry.delaunay_2d_cdt([V(q) for q in pts], edges, [], 1, 1e-6); P = [tuple(q) for q in P]; s.loops = [(l, k, c) for l, (c, k) in zip(loops[1:], cuts)]; out = []
        for t in T:
            m = Point(sum(P[i][0] for i in t)/3, sum(P[i][1] for i in t)/3); k = next((k for c, k in cuts if c.contains(m)), 'skin'); a = [P[i] for i in t]
            if k != 'open' and abs((a[1][0]-a[0][0])*(a[2][1]-a[0][1])-(a[2][0]-a[0][0])*(a[1][1]-a[0][1])) > 1e-8: out.append((k, a))
        return out
    def build(s, cuts, skin=None, lining=None, edges=None, panes=None, uv=None, uv_in=None, uv_edge=None, rim=None):
        """Writes into the meshes that are given; uv(x, y) and uv_in(x, y) give places on the picture, uv_edge(u, v) a plain swatch. rim = (radius, faces) of a round lip along every open slot."""
        for k, t in s.net(cuts):
            X = [V(s.at(*q)) for q in t]; N = [V(s.normal(*q)) for q in t]; n = N[0]+N[1]+N[2]
            if k == 'glass':
                if panes: panes.face([x-m*SET for x, m in zip(X, N)], [(.5+q[0]*.4, .5+q[1]*.4) for q in t], n)
                continue
            if skin: skin.face(X, [uv(*q) for q in t], n)
            if lining: lining.face([x-m*DEEP for x, m in zip(X, N)], [uv_in(*q) for q in t], -n)
        if not edges: return
        whole = Polygon(s.edge).exterior
        for l, k, c in s.loops:
            m = c.representative_point(); mid = V(s.at(m.x, m.y))
            for a, b in zip(l, l[1:]+l[:1]):
                if whole.distance(Point((a[0]+b[0])/2, (a[1]+b[1])/2)) < 1e-4: continue
                A, B, na, nb = V(s.at(*a)), V(s.at(*b)), V(s.normal(*a)), V(s.normal(*b)); e = (B-A).cross(na+nb); o = V(((b[1]-a[1]), -(b[0]-a[0]), 0)); q = ((a[0]+b[0])/2+o.x*.01, (a[1]+b[1])/2+o.y*.01); g = V(s.at(q[0], q[1]))-(A+B)/2; g = g if c.contains(Point(q)) else -g
                edges.face([A, B, B-nb*DEEP, A-na*DEEP], [uv_edge(*z) for z in ((.1, .1), (.9, .1), (.9, .9), (.1, .9))], g)
            if k == 'open' and rim:
                r, n = rim; q = [(V(s.at(*p)), V(s.normal(*p))) for p in l]; R = []
                for i, (p, m_) in enumerate(q): d = (q[(i+1) % len(q)][0]-q[i-1][0]).normalized(); w = d.cross(m_).normalized(); R.append([p-m_*r*.3+(w*math.cos(z)+m_*math.sin(z))*r for z in (2*math.pi*j/n for j in range(n))])
                for i in range(len(q)):
                    if whole.distance(Point(l[i])) < 1e-4 and whole.distance(Point(l[(i+1) % len(l)])) < 1e-4: continue
                    for j in range(n): f = [R[i][j], R[(i+1) % len(q)][j], R[(i+1) % len(q)][(j+1) % n], R[i][(j+1) % n]]; edges.face(f, [uv_edge(*z) for z in ((.1, .1), (.1, .9), (.9, .9), (.9, .1))], sum(f, V((0, 0, 0)))/4-(q[i][0]+q[(i+1) % len(q)][0])/2)
