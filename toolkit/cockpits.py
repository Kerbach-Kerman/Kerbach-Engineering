"""Cockpits, one builder for all of them: a stretch of fuselage with flat round ends, the canopy of a real aircraft on top, a hatch and a seat.
Usage: python cockpits.py OUTDIR [id]   writes cockpit_<id>.mu and cockpit_<id>.cfg (OUTDIR is GameData/KerbachEngineering/Parts).
Pictures: kerbach_cockpits<n>.png from cockpit_sheet.py, nine cockpits each; the view from inside comes from cockpit_iva.py. All three read the COCKPITS table.
New cockpit = one COCKPITS line at the END (its place on the pictures follows from its position), and a line in strategy_tags.py.
Measurements are metres: x = distance behind the front end, side = to the pilot's right, up = above the centre line of the round ends.
KSP takes a part's -Z for the roof of an aircraft (the navball rolls by it), so the roof is Unity -Z here. The engines were built the other way up.
Never move the ends of a finished cockpit: saved craft depend on them."""
from jetkit import *
from collections import namedtuple
from strategy_tags import tagged
SIZE_C, TILE, PER = 2048, 680, 9                       # picture, one cockpit's square on it, cockpits a picture
R = .625                                                # the ends are 1.25 m circles, like the engines' flat ends
NS, NC = 16, 6                                          # faces round half the body, round half the canopy
# body = (x, half width, up, down, roundness below, roundness above: 2 = oval, more = boxier, less = peaked) per station; the first and last must be the round ends
# canopy = (x, half width, height, roundness) per station, standing on the body
# bays = glazed stretches of the canopy: (from x, to x, edges of the panes from the sill (0) to the top (1), True if a frame runs along the top)
# seams = x of the skin's joints; lines = joints along the body, 0 belly to 1 roof; doors = (x, x, from, to) in the same measure; caps = filler caps (x, where)
# eye = (x, up from the sill) of the pilot's eyes; kg = empty weight, fuel = kg of fuel in the real tank of this stretch (0 = none), both my estimates unless noted
Cockpit = namedtuple('Cockpit', 'title era country L body canopy bays seams lines doors caps eye kg fuel cost tags text wall panel')
END = lambda x: (x, R, R, R, 2, 2)
COCKPITS = dict(
 spitfire=Cockpit('Supermarine Spitfire Mk IX Cockpit', 'ww2early', 'uk', 2.80, (END(0), (.50, .60, .66, R, 2, 1.75), (1.00, .57, .70, R, 2, 1.6), (2.00, .57, .70, R, 2, 1.6), (2.45, .60, .66, R, 2, 1.75), END(2.80)),
  ((.66, .19, .04, 2.6), (1.04, .265, .395, 2.7), (1.10, .295, .42, 2.3), (1.45, .31, .445, 2.2), (1.84, .295, .42, 2.3), (1.90, .27, .385, 2.3), (2.38, .17, .15, 2), (2.52, .10, .02, 2)),
  ((.66, 1.04, (0, .56, 1), False), (1.10, 1.84, (0, 1), False), (1.90, 2.38, (0, 1), False)),
  (.035, .62, 1.07, 1.87, 2.42, 2.765), (.5, .80), ((1.22, 1.72, .70, .835),), ((.30, .93),), (1.50, .20), 290, 278, 480,
  'spitfire supermarine merlin fighter british raf cockpit canopy pilot command',
  "The pilot's office of the Spitfire Mk IX: flat armoured windscreen, blown sliding hood and the fixed glazing behind it. The main fuel tank sits between the engine and the instrument panel, as on the real aircraft, and holds 85 gallons.",
  (112, 132, 108), (34, 35, 37)))
PARTS = list(COCKPITS)
def tile(id): i = PARTS.index(id); return i//PER+1, 8+(i % PER) % 3*TILE, 8+(i % PER)//3*TILE
def scale(k): return min(440/(math.pi*max(s[1] for s in k.body)), 640/k.L)      # picture points per metre on the skin
def rects(id):
    """Where the pieces of one cockpit lie on its picture: half the skin (belly to roof), half the canopy (sill to top), the end and small plain patches."""
    k = COCKPITS[id]; n, x, y = tile(id); s = scale(k); c = k.canopy
    return n, dict(skin=(x, y, 440, k.L*s), can=(x+456, y, 200, (c[-1][0]-c[0][0])*s if c else 0), end=(x+456, y+536, 128, 128), dark=(x+600, y+536, 56, 56), metal=(x+600, y+608, 56, 56))
def uv(id, name, u, v): n, r = rects(id); x, y, w, h = r[name]; return (x+u*w)/SIZE_C, 1-(y+v*h)/SIZE_C

def lerp(table, x):
    for a, b in zip(table, table[1:]):
        if x <= b[0]+1e-9: t = (x-a[0])/(b[0]-a[0]); return tuple(p+(q-p)*t for p, q in zip(a[1:], b[1:]))
    return table[-1][1:]
def top(k, x, side):
    """Height of the body's skin above the centre line."""
    hw, up, dn, _, n = lerp(k.body, x); return up*(1-(min(abs(side), hw*.999)/hw)**n)**(1/n)
def ring(hw, up, dn, lo, hi, j, gap=0):
    """Point j of NS round half a section, from the belly over the right side to the roof: (side, up). gap = half width of the opening under the canopy, where the ring stops short."""
    end = math.atan2(up*(1-(gap/hw)**hi)**(1/hi), gap) if gap else math.pi/2; a = -math.pi/2+(end+math.pi/2)*j/NS; c, s = math.cos(a), math.sin(a); h, n = (up, hi) if s >= 0 else (dn, lo); r = ((abs(c)/hw)**n+(abs(s)/h)**n)**(-1/n); return r*c, r*s
def arch(k, st, j, grow=1.):
    """Point j of NC round half a canopy section, from the sill to the top: (side, up)."""
    x, hw, h, n = st; t = math.pi/2*j/NC; base = top(k, x, hw)-.015; return hw*grow*math.cos(t)**(2/n), base+h*grow*math.sin(t)**(2/n)

class B(Mesh):
    def __init__(s, L): super().__init__(L)
    def at(s, x, side, up): return V((side, -up, s.L/2-x))
    def face(s, pts, uvs, out):
        n = V((0, 0, 0))
        for p, q in zip(pts, pts[1:]+pts[:1]): n += p.cross(q)
        s.quad(pts if n.dot(out) > 0 else pts[::-1], uvs if n.dot(out) > 0 else uvs[::-1])

def canopy(b, k, id, inside=False, grow=1., place=uv):
    """The canopy's skin; turned inwards and a little smaller it is the view from inside."""
    c = k.canopy; x0, x1 = c[0][0], c[-1][0]
    for a, d in zip(c, c[1:]):
        for j in range(NC):
            q = [(a, j), (d, j), (d, j+1), (a, j+1)]
            for m in (1, -1):
                f = [b.at(st[0], m*arch(k, st, i, grow)[0], arch(k, st, i, grow)[1]) for st, i in q]; ctr = sum(f, V((0, 0, 0)))/4; xc = b.L/2-ctr.z; o = ctr-b.at(xc, 0, top(k, xc, 0)-.3)
                if (f[0]-f[2]).length < 1e-6 or (f[1]-f[3]).length < 1e-6: continue
                b.face(f, [place(id, 'can', i/NC, (st[0]-x0)/(x1-x0)) for st, i in q], -o if inside else o)

def build(out, id):
    k = COCKPITS[id]; L = k.L; root, mat = start('cockpit_'+id); n, _ = rects(id); mat.name = f'kerbach_cockpits{n}'
    for i in mat.mumatprop.texture.properties: i.tex = i.tex.replace('kerbach', f'kerbach_cockpits{n}')
    assert k.body[0] == END(0) and k.body[-1] == END(L), 'the ends must be 1.25 m circles'
    b = B(L); c0, c1 = k.canopy[0][0], k.canopy[-1][0]; gap = lambda x: .88*lerp(k.canopy, x)[0] if c0-1e-9 <= x <= c1+1e-9 else 0      # no skin under the canopy: it would stand in the pilot's view
    st_ = [(x, *lerp(k.body, x), gap(x)) for x in sorted({s[0] for s in k.body}|{s[0] for s in k.canopy})]
    for a, d in zip(st_, st_[1:]):
        for j in range(NS):
            q = [(a, j), (d, j), (d, j+1), (a, j+1)]
            for m in (1, -1):
                f = [b.at(st[0], m*ring(*st[1:6], i, st[6])[0], ring(*st[1:6], i, st[6])[1]) for st, i in q]; c = sum(f, V((0, 0, 0)))/4
                b.face(f, [uv(id, 'skin', i/NS, st[0]/L) for st, i in q], V((c.x, c.y, 0)))
        for p, q in ((a, d), (d, a)):                                                                    # where the opening begins and ends
            if q[0] in (c0, c1) and not p[-1]: y, z = ring(*q[1:6], NS, q[6]); b.face([b.at(p[0], 0, p[2]), b.at(q[0], y, z), b.at(q[0], -y, z)], [uv(id, 'skin', 1, s[0]/L) for s in (p, q, q)], V((0, -1, 0)))
    for x, o in ((0, 1), (L, -1)):                                                                     # flat ends
        p = [ring(R, R, R, 2, 2, j) for j in range(NS+1)]; p += [(-y, z) for y, z in p[-2:0:-1]]
        b.face([b.at(x, y, z) for y, z in p], [uv(id, 'end', .5+y/R*.47, .5-z/R*.47) for y, z in p], V((0, 0, o)))
    c = B(L); canopy(c, k, id)
    skin, glass = b.obj('Skin', mat, root), c.obj('Canopy', mat, root, sharp=30); total = sum(len(o.data.polygons) for o in (skin, glass)); print(id, total, 'triangles'); assert total <= 1500
    hull(skin, 'SkinHull', [b.at(st[0], m*ring(*st[1:], j)[0], ring(*st[1:], j)[1]) for st in k.body for j in range(0, NS+1, 2) for m in (1, -1)], 0)
    hull(glass, 'CanopyHull', [c.at(st[0], m*arch(k, st, j)[0], arch(k, st, j)[1]) for st in k.canopy for j in range(NC+1) for m in (1, -1)], 0)
    # way in and out on the left, beside the seat: KSP looks for trigger boxes with these tags on layer 21. Local Z (Blender Y) points into the part, local Y (Blender Z) to the roof
    ex = k.eye[0]; hw = lerp(k.canopy, ex)[0]; sill = top(k, ex, hw); side = max(y for y, z in (ring(*lerp(k.body, ex), j) for j in range(NS+1)) if z >= sill-.12)
    d, u = V((1, 0, 0)), V((0, -1, 0))
    for t in ('Airlock', 'Ladder'):
        e = empty(t.lower(), b.at(ex, -side-.18, sill), 0, root); e.rotation_euler = M((d.cross(u), d, u)).transposed().to_euler(); p = e.muproperties; p.tag, p.layer = t, 21; p.collider = 'MU_COL_BOX'; p.isTrigger = True; p.size = (.60, .45, .50)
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
	node_stack_bottom = 0.0, -{h:.3f}, 0.0, 0.0, -1.0, 0.0, 1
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
    return tagged(CFG.format(id=id, k=k, h=k.L/2, mass=k.kg/1000, cost=k.cost+round(units*.8), fuel=TANK.format(units) if units else ''))

if __name__ == '__main__':                              # the .mu add-on can only be started once per run
    import subprocess
    if len(sys.argv) > 2: build(*sys.argv[1:3]); open(f'{sys.argv[1]}/cockpit_{sys.argv[2]}.cfg', 'w').write(config(sys.argv[2]))
    else: [subprocess.run([sys.executable, __file__, sys.argv[1], q], check=True) for q in PARTS]
