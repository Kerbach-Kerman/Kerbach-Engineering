"""Cockpits, one builder for all of them: a stretch of fuselage, round at the front for the engines and the real aircraft's section at the back, the canopy of a real aircraft on top, a hatch and a seat.
Usage: python cockpits.py OUTDIR [id]   writes cockpit_<id>.mu and cockpit_<id>.cfg (OUTDIR is GameData/KerbachEngineering/Parts).
Pictures: kerbach_cockpits<n>.png from cockpit_sheet.py, nine cockpits each; the view from inside comes from cockpit_iva.py. All three read the COCKPITS table.
New cockpit = one COCKPITS line at the END (its place on the pictures follows from its position), and a line in strategy_tags.py.
Measurements are metres: x = distance behind the front end, side = to the pilot's right, up = above the centre of the round front end.
KSP takes a part's -Z for the roof of an aircraft (the navball rolls by it), so the roof is Unity -Z here. The engines were built the other way up.
Never move the ends of a finished cockpit: saved craft depend on them."""
from jetkit import *
from collections import namedtuple
from strategy_tags import tagged
SIZE_C, TILE, PER = 2048, 680, 9                       # picture, one cockpit's square on it, cockpits a picture
R = .625                                                # the front end is a 1.25 m circle, like the engines' flat ends
NS, NC = 20, 8                                          # faces round half the body, round half the canopy
# body = (x, half width, height of the widest place, top, bottom, roundness below, roundness above: 2 = oval, more = boxier, less = peaked) per station.
#   The first must be END (the round front); the last is the real fuselage's section and the rear attach point sits at its middle. Under the canopy "top" is where the deck would run on.
# canopy = (x, half width, height, roundness) per station, standing on the body where the body is that wide; if the last one is tall, the body closes behind it (a spine)
# bays = glazed stretches of the canopy: (from x, to x, edges of the panes from the sill (0) to the top (1), True if a frame runs along the top)
# seams = x of the skin's joints; lines = joints along the body (where from belly 0 to roof or sill 1, from x, to x); doors = (x, x, from, to) in the same measure; caps = filler caps (x, where)
# bits = ('mirror', x) on the windscreen's top, ('mast', x, height) on the spine
# eye = (x, up from the sill) of the pilot's eyes; kg = empty weight, fuel = kg of fuel in the real tank of this stretch (0 = none), both my estimates unless noted
Cockpit = namedtuple('Cockpit', 'title era country L body canopy bays seams lines doors caps bits eye kg fuel cost tags text wall panel')
END = (0, R, 0, R, -R, 2, 2)
COCKPITS = dict(
 # Spitfire: sections and stations measured off Jumpei Temma's drawings (frames 5 to 13; heights here are 0.12 m more than above the thrust line, because the Merlin's flat end sits that much lower)
 spitfire=Cockpit('Supermarine Spitfire Mk IX Cockpit', 'ww2early', 'uk', 2.67,
  (END, (.16, .50, 0, .585, -.60, 2.5, 2.5), (.36, .41, .01, .555, -.585, 3.0, 2.8), (.55, .385, .02, .55, -.58, 3.3, 2.6), (.83, .375, -.03, .55, -.58, 3.3, 2.4), (1.53, .375, -.02, .57, -.57, 3.2, 2.4),
   (1.87, .37, -.09, .77, -.51, 3.0, 1.55), (2.27, .345, -.08, .75, -.48, 2.6, 1.6), (2.67, .32, -.03, .74, -.44, 2.2, 1.6)),
  ((.78, .13, .015, 4), (.90, .185, .16, 4), (1.12, .245, .40, 3.4), (1.15, .255, .405, 2.3), (1.33, .27, .435, 2.1), (1.52, .275, .44, 2.1), (1.70, .27, .43, 2.1), (1.85, .26, .40, 2.1), (1.88, .25, .385, 1.7), (2.08, .235, .33, 1.6), (2.27, .22, .30, 1.6)),
  ((.78, 1.12, (0, .50, 1), True), (1.15, 1.85, (.06, 1), False), (1.88, 2.25, (.05, 1), False)),
  (.03, .55, .83, 1.14, 1.87, 2.27, 2.64), ((.50, 0, 2.67), (.80, 0, .83), (.22, .55, 2.67)), ((1.20, 1.80, .60, .975),), ((.33, .955), (.47, .955)), (('mirror', 1.10), ('mast', 2.40, .62)), (1.56, .24), 290, 278, 260,
  'spitfire supermarine merlin fighter british raf cockpit canopy pilot command',
  "The pilot's office of the Spitfire Mk IX: flat armoured windscreen, bulged sliding hood and the fixed glazing that runs into the spine. The fuel tank sits between the engine and the instrument panel, as on the real aircraft, and holds 85 gallons. The front fits a 1.25 m engine; the back is the Spitfire's own narrow, deep fuselage.",
  (112, 132, 108), (30, 31, 33)))
PARTS = list(COCKPITS)
def tile(id): i = PARTS.index(id); return i//PER+1, 8+(i % PER) % 3*TILE, 8+(i % PER)//3*TILE
def scale(k): c = k.canopy; return min(440/(math.pi*max(s[1] for s in k.body)), 640/k.L, 420/(c[-1][0]-c[0][0]))      # picture points per metre
def rects(id):
    """Where the pieces of one cockpit lie on its picture: half the skin (belly to roof), half the canopy (sill to top), the ends and small plain patches."""
    k = COCKPITS[id]; n, x, y = tile(id); s = scale(k); c = k.canopy
    return n, dict(skin=(x, y, 440, k.L*s), can=(x+456, y, 200, (c[-1][0]-c[0][0])*s), plain=(x+456, y+450, 56, 56), end=(x+456, y+536, 128, 128), dark=(x+600, y+536, 56, 56), metal=(x+600, y+608, 56, 56))
def uv(id, name, u, v): n, r = rects(id); x, y, w, h = r[name]; return (x+u*w)/SIZE_C, 1-(y+v*h)/SIZE_C

def lerp(table, x):
    for a, b in zip(table, table[1:]):
        if x <= b[0]+1e-9: t = max(0, (x-a[0])/(b[0]-a[0])); return tuple(p+(q-p)*t for p, q in zip(a[1:], b[1:]))
    return table[-1][1:]
def top(k, x, side):
    """Height of the body's skin (or of the deck that would run under the canopy) at this distance from the middle."""
    hw, zc, t, b, lo, hi = lerp(k.body, x); return zc+(t-zc)*(1-(min(abs(side), hw*.999)/hw)**hi)**(1/hi)
def ring(st, j, gap=0):
    """Point j of NS round half a section, from the belly over the right side to the roof: (side, up). gap = half width of the opening under the canopy, where the ring stops short."""
    hw, zc, t, b, lo, hi = st; up, dn = t-zc, zc-b
    end = math.atan2(up*(1-(gap/hw)**hi)**(1/hi), gap) if gap else math.pi/2; a = -math.pi/2+(end+math.pi/2)*j/NS; c, s = math.cos(a), math.sin(a); h, n = (up, hi) if s >= 0 else (dn, lo); r = ((abs(c)/hw)**n+(abs(s)/h)**n)**(-1/n); return r*c, zc+r*s
def arch(k, st, j, grow=1.):
    """Point j of NC round half a canopy section, from the sill to the top: (side, up)."""
    x, hw, h, n = st; t = math.pi/2*j/NC; base = top(k, x, hw)-.012; return hw*grow*max(0, math.cos(t))**(2/n), base+h*grow*math.sin(t)**(2/n)
def sill(k, x): return top(k, x, lerp(k.canopy, x)[0])-.012

class B(Mesh):
    def __init__(s, L): super().__init__(L)
    def at(s, x, side, up): return V((side, -up, s.L/2-x))
    def face(s, pts, uvs, out):
        n = V((0, 0, 0))
        for p, q in zip(pts, pts[1:]+pts[:1]): n += p.cross(q)
        s.quad(pts if n.dot(out) > 0 else pts[::-1], uvs if n.dot(out) > 0 else uvs[::-1])
    def box(s, place, x0, x1, y0, y1, z0, z1, skip=''):
        """Plain box; place(u, v) gives the picture's point. skip: f k (front, back) l r (left, right) t b (top, bottom)."""
        q = ((0, 0), (1, 0), (1, 1), (0, 1)); sw = [place(.1+.8*a, .1+.8*c) for a, c in q]
        for n, f, o in (('f', [(x0, y, z) for y, z in ((y0, z0), (y1, z0), (y1, z1), (y0, z1))], (0, 0, 1)), ('k', [(x1, y, z) for y, z in ((y0, z0), (y1, z0), (y1, z1), (y0, z1))], (0, 0, -1)),
                        ('l', [(x, y0, z) for x, z in ((x0, z0), (x1, z0), (x1, z1), (x0, z1))], (-1, 0, 0)), ('r', [(x, y1, z) for x, z in ((x0, z0), (x1, z0), (x1, z1), (x0, z1))], (1, 0, 0)),
                        ('t', [(x, y, z1) for x, y in ((x0, y0), (x1, y0), (x1, y1), (x0, y1))], (0, -1, 0)), ('b', [(x, y, z0) for x, y in ((x0, y0), (x1, y0), (x1, y1), (x0, y1))], (0, 1, 0))):
            if n not in skip: s.face([s.at(*p) for p in f], sw, V(o))

def canopy(b, k, id, inside=False, grow=1., place=uv):
    """The canopy's skin; turned inwards and a little smaller it is the view from inside."""
    c = k.canopy; x0, x1 = c[0][0], c[-1][0]
    for a, d in zip(c, c[1:]):
        for j in range(NC):
            q = [(a, j), (d, j), (d, j+1), (a, j+1)]
            for m in (1, -1):
                f = [b.at(st[0], m*arch(k, st, i, grow)[0], arch(k, st, i, grow)[1]) for st, i in q]; ctr = sum(f, V((0, 0, 0)))/4; xc = b.L/2-ctr.z; o = ctr-b.at(xc, 0, top(k, xc, 0)-.45)
                if (f[0]-f[2]).length < 1e-6 or (f[1]-f[3]).length < 1e-6: continue
                b.face(f, [place(id, 'can', i/NC, (st[0]-x0)/(x1-x0)) for st, i in q], -o if inside else o)

def stations(k):
    """Every section of the skin with the opening under the canopy: (x, section, half width of the opening)."""
    c = k.canopy; c0, c1 = c[0][0], c[-1][0]; shut = c[-1][2] > .05; xs = {s[0] for s in k.body}|{s[0] for s in c}|({c1+.004} if shut else set())
    return [(x, lerp(k.body, x), .9*lerp(c, x)[0] if c0-1e-9 <= x <= c1+1e-9 else 0) for x in sorted(xs)], shut

def build(out, id):
    k = COCKPITS[id]; L = k.L; root, mat = start('cockpit_'+id); n, _ = rects(id); mat.name = f'kerbach_cockpits{n}'
    for i in mat.mumatprop.texture.properties: i.tex = i.tex.replace('kerbach', f'kerbach_cockpits{n}')
    assert k.body[0] == END, 'the front must be the 1.25 m circle'
    b = B(L); c0, c1 = k.canopy[0][0], k.canopy[-1][0]; st_, shut = stations(k)                         # no skin under the canopy: it would stand in the pilot's view
    for a, d in zip(st_, st_[1:]):
        for j in range(NS):
            q = [(a, j), (d, j), (d, j+1), (a, j+1)]
            for m in (1, -1):
                f = [b.at(s[0], m*ring(s[1], i, s[2])[0], ring(s[1], i, s[2])[1]) for s, i in q]; c = sum(f, V((0, 0, 0)))/4
                if (f[0]-f[2]).length < 1e-6 or (f[1]-f[3]).length < 1e-6: continue
                b.face(f, [uv(id, 'skin', i/NS, s[0]/L) for s, i in q], V((c.x, c.y+(.3 if abs(d[0]-a[0]) > .01 else 0), 0)) if abs(d[0]-a[0]) > .01 else V((0, 0, 1)))
        for p, q in ((a, d), (d, a)):                                                                    # where the opening begins and ends
            if q[2] and not p[2]: y, z = ring(q[1], NS, q[2]); b.face([b.at(p[0], 0, p[1][2]), b.at(q[0], y, z), b.at(q[0], -y, z)], [uv(id, 'skin', 1, s[0]/L) for s in (p, q, q)], V((0, -1, 0)) if abs(p[0]-q[0]) > .01 else V((0, 0, 1)))
    for x, o, st in ((0, 1, k.body[0][1:]), (L, -1, k.body[-1][1:])):                                  # flat ends
        p = [ring(st, j) for j in range(NS+1)]; p += [(-y, z) for y, z in p[-2:0:-1]]
        b.face([b.at(x, y, z) for y, z in p], [uv(id, 'end', .5+y/1.7, .5-z/1.7) for y, z in p], V((0, 0, o)))
    c = B(L); canopy(c, k, id); pl = lambda n: (lambda u, v: uv(id, n, u, v))
    for bit in k.bits:
        x = bit[1]
        if bit[0] == 'mirror': z = arch(k, (x, *lerp(k.canopy, x)), NC)[1]; c.box(pl('metal'), x-.008, x+.008, -.008, .008, z-.01, z+.075); c.box(pl('dark'), x-.03, x+.012, -.055, .055, z+.07, z+.125)
        if bit[0] == 'mast': z = top(k, x, 0); c.box(pl('plain'), x-.035, x+.035, -.011, .011, z-.02, z+bit[2]*.5, 'b'); c.box(pl('plain'), x-.012, x+.028, -.008, .008, z+bit[2]*.5, z+bit[2], 'b')
    skin, glass = b.obj('Skin', mat, root), c.obj('Canopy', mat, root, sharp=30); total = sum(len(o.data.polygons) for o in (skin, glass)); print(id, total, 'triangles'); assert total <= 3000
    hull(skin, 'SkinHull', [b.at(s[0], m*ring(s[1:], j)[0], ring(s[1:], j)[1]) for s in k.body for j in range(0, NS+1, 2) for m in (1, -1)], 0)
    hull(glass, 'CanopyHull', [c.at(s[0], m*arch(k, s, j)[0], arch(k, s, j)[1]) for s in k.canopy for j in range(0, NC+1, 2) for m in (1, -1)], 0)
    # way in and out on the left, beside the seat: KSP looks for trigger boxes with these tags on layer 21. Local Z (Blender Y) points into the part, local Y (Blender Z) to the roof
    ex = k.eye[0]; s = sill(k, ex); side = lerp(k.body, ex)[0]
    d, u = V((1, 0, 0)), V((0, -1, 0))
    for t in ('Airlock', 'Ladder'):
        e = empty(t.lower(), b.at(ex, -side-.20, s-.05), 0, root); e.rotation_euler = M((d.cross(u), d, u)).transposed().to_euler(); p = e.muproperties; p.tag, p.layer = t, 21; p.collider = 'MU_COL_BOX'; p.isTrigger = True; p.size = (.60, .45, .50)
    bpy.context.view_layer.update(); bpy.context.view_layer.objects.active = root; print(bpy.ops.export_object.ksp_mu(filepath=f'{out}/cockpit_{id}.mu'))

CFG = '''// A cockpit of Kerbach Engineering. Written by toolkit/cockpits.py; change the COCKPITS table there, not this file.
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
	node_stack_top = 0.0, {h:.3f}, 0.0, 0.0, 1.0, 0.0, 1
	node_stack_bottom = 0.0, -{h:.3f}, {back:.3f}, 0.0, -1.0, 0.0, 1
	attachRules = 1,0,1,1,0
	TechRequired = aviation
	entryCost = 2400
	cost = {cost}
	category = Pods
	subcategory = 0
	title = {k.title}
	manufacturer = Kerbach Engineering
	description = {k.text} Room for one kerbal, who climbs in on the left.
	tags = {k.tags} cockpit aircraft plane kerbach
	mass = {mass:.3f}
	dragModelType = default
	maximum_drag = 0.1
	minimum_drag = 0.1
	angularDrag = 2
	crashTolerance = 40
	maxTemp = 2000
	skinMaxTemp = 2200
	vesselType = Plane
	CrewCapacity = 1
	bulkheadProfiles = size1
	INTERNAL
	{{
		name = kerbachCockpit_{id}
	}}
	MODULE
	{{
		name = ModuleCommand
		minimumCrew = 1
	}}
	MODULE
	{{
		name = ModuleScienceExperiment
		experimentID = crewReport
		experimentActionName = #autoLOC_502009
		resetActionName = #autoLOC_502010
		reviewActionName = #autoLOC_502200
		useStaging = False
		useActionGroups = True
		hideUIwhenUnavailable = True
		rerunnable = True
		xmitDataScalar = 1.0
		usageReqMaskInternal = 5
		usageReqMaskExternal = -1
	}}
	MODULE
	{{
		name = ModuleScienceContainer
		reviewActionName = #autoLOC_502201
		storeActionName = #autoLOC_502202
		evaOnlyStorage = True
		storageRange = 1.3
		canBeTransferredToInVessel = True
		canTransferInVessel = True
	}}
	RESOURCE
	{{
		name = ElectricCharge
		amount = 50
		maxAmount = 50
	}}
{fuel}}}
'''
TANK = '''	RESOURCE
	{{
		name = LiquidFuel
		amount = {0}
		maxAmount = {0}
	}}
'''
def config(id):
    k = COCKPITS[id]; units = round(k.fuel/5)          # a unit of liquid fuel weighs 5 kg
    e = k.body[-1]; return tagged(CFG.format(id=id, k=k, h=k.L/2, back=-(e[3]+e[4])/2, mass=k.kg/1000, cost=k.cost+round(units*.8), fuel=TANK.format(units) if units else ''))

if __name__ == '__main__':                              # the .mu add-on can only be started once per run
    import subprocess
    if len(sys.argv) > 2: build(*sys.argv[1:3]); open(f'{sys.argv[1]}/cockpit_{sys.argv[2]}.cfg', 'w').write(config(sys.argv[2]))
    else: [subprocess.run([sys.executable, __file__, sys.argv[1], q], check=True) for q in PARTS]
