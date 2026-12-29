"""Medium and heavy cockpits: the whole nose of a bomber, glazed as the real one, with a furnished cockpit for two to four kerbals.
Usage: python big_cockpits.py OUTDIR id [iva]   writes cockpit_<id>.mu, cockpit_iva_<id>.mu, cockpit_<id>.cfg and ../Spaces/cockpit_iva_<id>.cfg. OUTDIR is GameData/KerbachEngineering/Parts.
Shapes and windows are in big_shapes.py; the outside's picture kerbach_nose_<id>.png comes from big_cockpit_sheet.py, the furniture's kerbach_office.png from cockpit_sheet.py.
A new one = a file in noses/ (shape, furniture, data) and a line in strategy_tags.py (role cockpit). Axes and the way KSP hangs an interior are as in cockpits.py: roof = Unity -Z.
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
import crew_seat
DEEP = .020                                             # thickness of the skin with its lining

class Nose:
    def __init__(s, id):
        s.id = id; s.wanted = []; s.q = shapes.NOSES[id](); s.L = s.q['L']; s.r, s.s = shapes.layout(s.q); s.body = s.q['body']; s.port = s.q.get('port', s.body); s.skin, s.lining, s.fr, s.gl, s.off = (B(s.L) for _ in range(5))
    def uv(s, name, u, v): x, y, w, h = s.r[name]; return (x+v*w)/shapes.SIZE, 1-(y+u*h)/shapes.SIZE        # u down the picture (rearwards), v across it
    def sw(s, name): return lambda u, v: s.uv(name, v, u)
    def outline(s, x):
        """Outer half section at x, belly to crown, canopy included: (side, up)."""
        b = s.body; o = [tuple(b.at(x, v)[1:]) for v in np.linspace(0, b.W, 61)]
        for n in s.q['patches']:                         # what stands on the body is higher than it at the same side
            P = n.P.reshape(-1, 3); near = P[abs(P[:, 0]-x) < .05]
            if len(near) > 8: o = [(y, max([z]+[q[2] for q in near if abs(q[1]-y) < .02 and q[2] > z])) for y, z in o]
        return o
    def wide(s, x, up, m=1):
        """Half width inside the skin at a height, on the right or (m = -1) on the left."""
        k = s.body if m > 0 else s.port; o = [tuple(k.at(x, v)[1:]) for v in np.linspace(0, k.W, 61)]; c = [a[0]+(b[0]-a[0])*(up-a[1])/(b[1]-a[1]) for a, b in zip(o, o[1:]) if min(a[1], b[1]) <= up <= max(a[1], b[1]) and a[1] != b[1]]; return max(0, max(c, default=0)-DEEP-.004)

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
        if p.main:                             # the first rows lie much closer together than their points: hold each ring together, or the net jumps over it
            for u in p.us[1:]:
                if u < .16 or u in getattr(p, 'hold', ()): i = [add((u, v)) for v in p.vs]; edges += list(zip(i, i[1:]))
        lines = [c.exterior for c, _ in cuts]
        for u in p.us[1:-1]:
            for v in p.vs[1:-1]:
                q = Point(u, v)
                if not any(l.distance(q) < .022 for l in lines) and not any(abs(v-c) < .01 and u <= e for c, e in p.crease): add((u, v))
        vs, _, tris, _, _, _ = geometry.delaunay_2d_cdt([V(q) for q in pts], edges, [], 0, 1e-5); X = [p.at(*q) for q in vs]; N = [p.normal(*q) for q in vs]
        if p.main and s.q.get('front') is None:          # the front edge of the net is one point, the tip
            tip = [i for i, q in enumerate(vs) if q[0] < 1e-6]; c = np.mean([X[i] for i in tip], axis=0)*(1, len(p.sides) == 1, 1)
            for i in tip: X[i], N[i] = c, np.array((-1., 0, 0))
        kind = lambda t: next((k for c, k in cuts if c.contains(Point(sum(vs[i][0] for i in t)/3, sum(vs[i][1] for i in t)/3))), 'skin')
        joint = [c.exterior for c, k in cuts if k == 'opening']+([shapes.box(0, 0, p.U, 2*p.W).exterior] if not p.main else [])                       # where patches meet, the lining comes out to the skin, so that no light gets in
        deep = [.001 if any(j.distance(Point(*q)) < .004 for j in joint) else DEEP for q in vs]
        at = lambda q, m: V((m*q[1], -q[2], s.L/2-q[0])); to = lambda n, m: V((m*n[1], -n[2], -n[0]))
        for t in tris:
            k = kind(t); flat = np.linalg.norm(np.cross(X[t[1]]-X[t[0]], X[t[2]]-X[t[0]])) < 1e-9
            if k in ('opening', 'hole') or flat: continue
            n = sum(N[i] for i in t); share = [(vs[i][0]/p.U, vs[i][1]/p.W) for i in t]
            for m in p.sides:
                if k == 'glass': s.gl.face([at(X[i]-N[i]*.006, m) for i in t], [(.1+.8*b, .1+.8*a) for a, b in share], to(n, m)); continue
                s.skin.face([at(X[i], m) for i in t], [s.uv(p.name, *q) for q in share], to(n, m))
                if p.main: luv = [s.uv('lining', *q) for q in share]
                else: luv = [s.uv('inner', *q) for q in share]
                s.lining.face([at(X[i]-N[i]*deep[i], m) for i in t], luv, -to(n, m))
        if not p.main:                             # frame bars inside along the patch's edges, which also close the joints
            short = getattr(p, 'short', .018)               # a patch whose front corners meet others at a sharp angle sets more
            nv, nu = getattr(p, 'steps', (9, 13))           # points along those bars; a small patch with straight edges needs few
            for l in [[(0, v) for v in np.linspace(short, p.W-short*(p.at(0, p.W)[1] > .02), nv)], [(p.U, v) for v in np.linspace(.018, p.W-.018*(p.at(p.U, p.W)[1] > .02), nv)], [(u, 0) for u in np.linspace(short, p.U-.018, nu)]][:0 if p.name in s.q.get('apart', ()) or not getattr(p, 'bars', True) else 3]:      # short of the corners, where they would show
                for deep_, r, n in ((.027, .017, 6), (.012, .0096, 6)):      # the thick one shows, the thin one behind it shuts the last slit
                    q = [p.at(*c)-p.normal(*c)*deep_ for c in l if p.at(*c)[0] < s.L-.02]; len(q) > 1 and [s.lining.tube(s.sw('inner'), [(c[0], m*c[1], c[2]) for c in q], r, n) for m in p.sides]
        for c, k in cuts:                                # edges of windows, from the skin to the lining
            if k == 'opening': continue
            l = ring(c); P = s.sw('plain')
            for a, b in zip(l, l[1:]+l[:1]):
                if any(abs(a[i]-e) < 1e-4 and abs(b[i]-e) < 1e-4 for i, e in ((0, 0), (0, p.U), (1, 0), (1, p.W))): continue
                A, B_, na, nb = p.at(*a), p.at(*b), p.normal(*a), p.normal(*b); mid = np.array(c.representative_point().coords[0]); o = p.at(*mid)-(A+B_)/2; near = np.array(c.centroid.coords[0]); o = p.at(*near)-(A+B_)/2
                for m in p.sides: s.fr.face([at(q, m) for q in (A, B_, B_-nb*DEEP, A-na*DEEP)], [P(.1, .1), P(.9, .1), P(.9, .9), P(.1, .9)], to(o, m))
        assert abs(whole.area-sum(abs((vs[t[1]][0]-vs[t[0]][0])*(vs[t[2]][1]-vs[t[0]][1])-(vs[t[2]][0]-vs[t[0]][0])*(vs[t[1]][1]-vs[t[0]][1]))/2 for t in tris)) < .002, 'the net has gaps'

    # ---- furniture
    def fit(s, x0, x1, z0, z1, m=1): return min(s.wide(x, z, m) for x in (x0, (x0+x1)/2, x1) for z in (z0, (z0+z1)/2, z1))      # half width that a box has room in
    def floor(s, x0, x1, up, mat='dark', n=5):
        X = [x0+(x1-x0)*i/n for i in range(n+1)]
        for a, b in zip(X, X[1:]):
            p, q, p_, q_ = s.wide(a, up), s.wide(b, up), s.wide(a, up, -1), s.wide(b, up, -1); lo = lambda x, w, m=1: min(w, s.wide(x, up-.045, m)); dn = [up-.03 if min(lo(x, 9), lo(x, 9, -1)) > .03 else up-.002 for x in (a, b)]; s.off.sheet(S(mat), [(a, -p_, up), (b, -q_, up), (b, q, up), (a, p, up)], (0, 0, 1)); s.off.sheet(S(mat), [(a, -lo(a, p_, -1), dn[0]), (b, -lo(b, q_, -1), dn[1]), (b, lo(b, q), dn[1]), (a, lo(a, p), dn[0])], (0, 0, -1))
    def wall(s, x, lo, hi, both=True, top=None):
        """A bulkhead from one height to another, cut to the fuselage; top = its upper edge instead: (side, up) from the skin to the middle."""
        Z = np.linspace(lo, hi, 12); p = [(s.wide(x, z)+.012, z) for z in Z]; p = p+list(top or ()); p += [(-y, z) for y, z in p[::-1] if y > 1e-6]
        for d, o in ((0, -1), (.02, 1))[:2 if both else 1]: s.lining.sheet(s.sw('inner'), [(x+d, y, z) for y, z in p], (o, 0, 0))
    def dial(s, name, x, y, z, r):
        b = s.off; n = 12; c = [(r*math.cos(2*math.pi*i/n), r*math.sin(2*math.pi*i/n)) for i in range(n)]; d = .010
        for (p, q), (u, v) in zip(c, c[1:]+c[:1]): b.sheet(S('steel'), [(x+d, y+p, z+q), (x+d, y+u, z+v), (x, y+u*1.12, z+v*1.12), (x, y+p*1.12, z+q*1.12)], (1, p+u, q+v))
        b.face([b.at(x+d, y+p, z+q) for p, q in c], [office(name, .5+.49*p/r, .5-.49*q/r) for p, q in c], V((0, 0, -1)))
    def card(s, name, x, y0, y1, z0, z1): s.off.face([s.off.at(x, y, z) for y, z in ((y0, z0), (y1, z0), (y1, z1), (y0, z1))], [office(name, u, v) for u, v in ((.03, .8), (.97, .8), (.97, .2), (.03, .2))], V((0, 0, -1)))
    def seat(s, x, y, eye, mat='green', aft=False, w=.215, high=.56, floor=None, behind=None):
        """Notes a seat under a pilot's eyes at (x, y, eye); seats() builds it once the crew is known. high = the back's height over a pilot's seat .80 below his eyes, behind = x of a wall it must not run into."""
        s.wanted.append((x, y, eye, dict(mat=mat, aft=aft, w=w, top=eye-.80+high, floor=eye-1.22 if floor is None else floor, behind=behind)))
    def seats(s, crew, places):
        """Builds every seat up to the kerbal who sits in it (crew_seat.py)."""
        assert len(s.wanted) == len(crew), 'every seat needs its kerbal'
        for x, y, eye, how in s.wanted:
            i = min(range(len(crew)), key=lambda i: math.dist(crew[i][1], (x, y, eye))); assert math.dist(crew[i][1], (x, y, eye)) < .2 and crew[i][2] == how['aft'], crew[i][0]
            crew_seat.seat(s.off, S, crew[i][1], places[i] if len(places) == len(crew) else (0, 0), **how)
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
class Crews(dict):                                      # id -> CREW of noses/<id>.py, with its furnish()
    def __missing__(s, id): m = shapes.nose(id); s[id] = dict(m.CREW, furnish=m.furnish, outside=getattr(m, 'outside', None)); return s[id]
CREWS = Crews()

# shape() may return front: the height of a joint for an engine in the nose (the body then starts with a whole section, noses/sm79.py), hulls: lists of points (x, side, up) for more colliders, and spots: empty places for the mod's own turrets, (name, x, up, direction out of the skin as (back, up), node size, and its place to the right if it isn't in the middle)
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
	node_stack_bottom = 0.0, -{h:.4f}, {back:.3f}, 0.0, -1.0, 0.0, {node}{front}{spots}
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
    return tagged(CFG.format(id=id, h=q['L']/2, back=-q['node']+0., front='' if q.get('front') is None else f'\n\tnode_stack_top = 0.0, {q["L"]/2:.4f}, {-q["front"]+0.:.3f}, 0.0, 1.0, 0.0, 1', spots=''.join(f'\n\tnode_stack_{n} = {sum(y)+0.:.{3 if y else 1}f}, {q["L"]/2-x:.4f}, {-z+0.:.3f}, 0.0, {-d[0]+0.:.1f}, {-d[1]+0.:.1f}, {size}' for n, x, z, d, size, *y in q.get('spots', ())), node=2 if k['size'] == 'size2' else 1, mass=k['kg']/1000, n=n, **{a: k[a] for a in 'entry cost title text crew tags size'.split()})+rest.replace('{{', '{').replace('}}', '}').replace('amount = 50', f'amount = {50*n}').replace('maxAmount = 50', f'maxAmount = {50*n}')+'}\n')

def build(out, id, iva):
    k = CREWS[id]; s = Nose(id); q = s.q; root, _ = start('cockpit_'+id); tex = 'kerbach_nose_'+id; b = s.off; L = s.L
    for p in [s.body, *([s.port] if s.port is not s.body else []), *q['patches']]: s.patch(p)
    crew = k['furnish'](s); s.seats(crew, crew_seat.places(out, id)); P = s.sw
    rear = [tuple(s.body.at(L, v)[1:]) for v in np.linspace(0, s.body.W, 81)]; sill = q['rear'][0]; low = []                # the rear end: the body up to the sill, then the canopy
    for y, z in rear: 
        if y < sill[0] and z > 0: break
        low.append((y, z))
    # the end walls stand .2 mm inside: with shared points KSP would shade the skin's edge in waves (B-26)
    rim = low+q['rear']; rim = rim+[(-y, z) for y, z in rim[::-1] if y > 1e-6]; c = q['node']; wide = 2.05*max(max(abs(y), abs(z-c)) for y, z in rim); s.skin.face([b.at(L-.0002, y, z) for y, z in rim], [s.uv('back', .5-(z-c)/wide, .5+y/wide) for y, z in rim], V((0, 0, -1)))
    if q.get('front') is not None:                       # an engine in the nose: the body starts with a whole section, closed by a flat firewall
        f = [tuple(s.body.at(0, v)[1:]) for v in np.linspace(0, s.body.W, 81)]; f = f+[(-y, z) for y, z in f[::-1] if y > 1e-6]; c = q['front']; wide = 2.05*max(max(abs(y), abs(z-c)) for y, z in f); s.skin.face([b.at(.0002, y, z) for y, z in f], [s.uv('back', .5-(z-c)/wide, .5+y/wide) for y, z in f], V((0, 0, 1)))
    if q['dome']:                                        # the navigator's astrodome on its collar
        x0, r, z0, z1 = q['dome']; n = 24; A = [2*math.pi*i/n for i in range(n)]; skin = lambda x, y: float(s.body.at(*s.body.find('top', (x, abs(y))))[2]); ring = lambda R, z: [(x0+R*math.cos(a), R*math.sin(a), z if z is not None else skin(x0+R*math.cos(a), R*math.sin(a))) for a in A]
        for a_, c_, d, m in ((ring(r+.085, None), ring(r+.035, z0-.008), 1, 'plain'), (ring(r+.035, z0-.008), ring(r+.012, z0), 1, 'plain'), (ring(r+.012, z0), ring(r-.004, z0), 1, 'plain'), (ring(r-.004, z0), ring(r-.004, None), -1, 'plain')):
            for i in range(n):
                j = (i+1) % n; f = [a_[i], c_[i], c_[j], a_[j]]; m_ = np.mean(f, axis=0); o = (m_[0]-x0, m_[1], 0) if m_[2] < z0-.001 else (0, 0, 1); s.fr.face([b.at(*p) for p in f], [P(m)(*z) for z in ((.1, .1), (.1, .9), (.9, .9), (.9, .1))], V((d*o[1], -o[2]-.3*(d > 0), -d*o[0])))
        T = [math.pi/2*i/6 for i in range(7)]; R = [[(x0+r*math.cos(t)*math.cos(a), r*math.cos(t)*math.sin(a), z0+(z1-z0)*math.sin(t)) for a in A] for t in T]
        for u, w in zip(R, R[1:]):
            for i in range(n): j = (i+1) % n; f = [u[i], u[j], w[j], w[i]]; m_ = np.mean(f, axis=0); s.gl.face([b.at(*p) for p in f], [(.2, .2), (.8, .2), (.8, .8), (.2, .8)], V((m_[1], -(m_[2]-z0+.05), -(m_[0]-x0))))
    if k.get('outside'): k['outside'](s, P)              # mast, pitot tube, bars: outside() in noses/<id>.py
    mat = shader(tex, 'KSP/Bumped Specular', tex); glass, of = shader('kerbach_cockpit_glass', 'KSP/Alpha/Translucent Specular', 'kerbach_cockpit_glass', False, .9), shader('kerbach_office', 'KSP/Bumped Specular', 'kerbach_office', True, .25)
    skin, frames, panes, inside, lining = s.skin.obj('Skin', mat, root, 33), s.fr.obj('Canopy', mat, root, 40), s.gl.obj('Glass', glass, root, 50), b.obj('Office', of, root, 40), s.lining.obj('Lining', mat, root, 45)
    tri = [len(o.data.polygons) for o in (skin, frames, panes, inside, lining)]; print(id, 'skin, frames, glass, furniture, lining', tri, sum(tri), 'triangles'); assert sum(tri) < 22000
    if iva: [bpy.data.objects.remove(o) for o in (skin, panes)]; return interior(out, id, root, (frames, inside, lining), crew)
    X = lambda a, c, n: [a+(c-a)*i/(n-1) for i in range(n)]; cut = q.get('cut', .30*L); pts = lambda x, m: [b.at(x, e*p[1], p[2]) for v in np.linspace(0, 1, m) for e, k_ in ((1, s.body), (-1, s.port)) for p in (k_.at(x, v*k_.W),)]
    x1 = q['foot'][0][0]; under = lambda x: [p for p in pts(x, 11) if x <= x1 or -p.y <= q['foot'][-1][2]+.02]
    cut, up = q.get('deck', (cut, 99))                    # a nose with an open deck: (where it ends, its height); the front hull stops there, so a turret can stand on it
    hull(skin, 'NoseHull', [p for x in (.0, .03*L, .08*L, .16*L, cut) for p in pts(x, 9) if -p.y < up+.001]+([b.at(x, y, up) for x in (.10, cut) for y in (-.3, .3)] if up < 99 else []), 0); hull(skin, 'SkinHull', [p for x in (cut, (cut+x1)/2, x1, L) for p in under(x)], 0)
    own = q.get('apart', ())                              # patches that line an empty turret spot get no hull and no bars, so that the spot stays free
    hull(frames, 'CanopyHull', [b.at(p[0], m*p[1], p[2]) for n in q['patches'] if n.name not in own for p in n.P[::30, ::12].reshape(-1, 3) for m in n.sides], 0)
    for i, h in enumerate(q.get('hulls', ())): hull(skin, f'TopHull{i+1}', [b.at(x, m*y, z) for x, y, z in h for m in (1, -1)], 0)      # what the hulls above leave out, such as a hump that is part of the body
    ex, z = k['hatch']; side = s.wide(ex, z, -1)+DEEP; d, u = V((1, 0, 0)), V((0, -1, 0))                                        # way in and out on the left; see cockpits.py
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
    before = crew_seat.places(*sys.argv[1:3]); build(sys.argv[1], sys.argv[2], 'iva' in sys.argv[3:])
    if 'iva' not in sys.argv[3:]: subprocess.run([sys.executable, __file__, *sys.argv[1:3], 'iva'], check=True); subprocess.run([sys.executable, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'crew_fit.py'), *sys.argv[1:3]], check=True); crew_seat.again(*sys.argv[1:3], before)      # and the places of the kerbals seen from outside, which the seats follow
