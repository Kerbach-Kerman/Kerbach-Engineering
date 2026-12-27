"""Shared builder for the early jet engines. Measurements are real metres:
x = distance behind the intake lip, r = distance from the centre line, a = degrees (90 = top, where the wing goes).
Profiles drawn front to back face outwards; back to front face inwards."""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, bmesh
from mathutils import Vector as V, Matrix as M
from bands import SIZE, BANDS, SWATCH
SCALE = 1.0          # real-world size
PX_M = 640           # texture pixels per metre on small parts

class Mesh:
    def __init__(s, length): s.L, s.v, s.f, s.uv = length, [], [], []
    def p(s, x, r, a): a = math.radians(a); return V((r*math.cos(a), r*math.sin(a), s.L/2-x))*SCALE
    def quad(s, pts, uvs):
        i = len(s.v); s.v += pts; s.f.append(tuple(range(i, i+len(pts)))); s.uv += uvs
    @staticmethod
    def bv(band, t): y0, y1 = BANDS[band]; return 1-(y0+7+(y1-y0-14)*t)/SIZE
    def lathe(s, band, pts, seg=32, v=(0, 1), uo=0., rep=1, at=None):
        """Spin [(x, r), ...] around the centre line, or around a line given by at=(matrix)."""
        d = [0]
        for a, b in zip(pts, pts[1:]): d.append(d[-1]+math.dist(a, b))
        P = (lambda x, r, a: at@V((r*math.cos(math.radians(a)), r*math.sin(math.radians(a)), -x))*SCALE) if at else s.p
        for i in range(len(pts)-1):
            v0, v1 = (s.bv(band, v[0]+(v[1]-v[0])*d[k]/d[-1]) for k in (i, i+1)); (x0, r0), (x1, r1) = pts[i], pts[i+1]
            for j in range(seg):
                a0, a1 = 360*j/seg, 360*(j+1)/seg; u0, u1 = uo+rep*j/seg, uo+rep*(j+1)/seg
                q = [(P(x0, r0, a0), (u0, v0)), (P(x1, r1, a0), (u0, v1)), (P(x1, r1, a1), (u1, v1)), (P(x0, r0, a1), (u1, v0))]
                if r0 < 1e-6: q.pop(3)
                elif r1 < 1e-6: q.pop(2)
                s.quad([a for a, _ in q], [b for _, b in q])
    def loft(s, band, fn, xs, v=(0, 1), uo=0., seg=48):
        """Skin that is not round: fn(x, a) gives (x, r) for each station x and angle a, front to back."""
        for i in range(len(xs)-1):
            v0, v1 = (s.bv(band, v[0]+(v[1]-v[0])*(xs[k]-xs[0])/(xs[-1]-xs[0])) for k in (i, i+1))
            for j in range(seg):
                a0, a1 = 360*j/seg, 360*(j+1)/seg
                s.quad([s.p(*fn(xs[i], a0), a0), s.p(*fn(xs[i+1], a0), a0), s.p(*fn(xs[i+1], a1), a1), s.p(*fn(xs[i], a1), a1)],
                       [(uo+j/seg, v0), (uo+j/seg, v1), (uo+(j+1)/seg, v1), (uo+(j+1)/seg, v0)])
    def frame(s, x, r, a, spin=0):
        """Local axes at a point on the engine: X = around, Y = outwards, Z = forwards."""
        t = math.radians(a); o = V((math.cos(t), math.sin(t), 0)); z = V((0, 0, 1)); c = o.cross(z)
        m = M((c, o, z)).transposed().to_4x4()@M.Rotation(math.radians(spin), 4, 'Y'); m.translation = V((r*o.x, r*o.y, s.L/2-x)); return m
    def box(s, band, x, r, a, size, bev=.012, spin=0, uo=0.):
        """size = (around, outwards, along), centred on x, r, a. Edges are chamfered."""
        bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=size, verts=bm.verts)
        bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bev, segments=1, affect='EDGES'); s.add(bm, band, s.frame(x, r, a, spin), uo)
    def add(s, bm, band, m, uo=0.):
        bm.normal_update(); size = [max(q.co[i] for q in bm.verts)-min(q.co[i] for q in bm.verts) for i in range(3)]
        for f in bm.faces:
            n = f.normal; k = max(range(3), key=lambda i: abs(n[i])); i, j = [(1, 2), (0, 2), (0, 1)][k]; uv = []
            if size[j] > size[i] and band in BANDS and size[j]*SCALE*PX_M > BANDS[band][1]-BANDS[band][0]: i, j = j, i       # long parts run along the band
            for l in f.verts:
                c = l.co*SCALE
                if band in SWATCH: uv.append(s.sw(band, .5+c[i], .5+c[j]))
                else:
                    y0, y1 = BANDS[band]; uv.append((uo+c[i]*PX_M/SIZE, s.bv(band, min(1, max(0, .5+c[j]*PX_M/(y1-y0))))))
            s.quad([(m@l.co)*SCALE for l in f.verts], uv)
        bm.free()
    @staticmethod
    def sw(n, u, t):
        i = list(SWATCH).index(n); u = min(1, max(0, u)); t = min(1, max(0, t)); return (i+.15+.7*u)/len(SWATCH), Mesh.bv('swatch', .1+.8*t)
    def cyl(s, band, x, r, a, rad, length, axis='along', seg=14, uo=0., bev=.01):
        """Capped cylinder: axis 'along' the engine, 'out' from it, or 'around' it."""
        m = s.frame(x, r, a)@{'along': M(), 'out': M.Rotation(-math.pi/2, 4, 'X'), 'around': M.Rotation(math.pi/2, 4, 'Y')}[axis]
        h = length/2; b = min(bev, rad*.4); pts = [(-h, 0), (-h, rad-b), (-h+b, rad), (h-b, rad), (h, rad-b), (h, 0)]
        if band in SWATCH:
            bm = bmesh.new(); rings = [[bm.verts.new((q*math.cos(t), q*math.sin(t), -z)) for t in (2*math.pi*j/seg for j in range(seg))] for z, q in pts[1:-1]]
            for A, B in zip(rings, rings[1:]):
                for j in range(seg): bm.faces.new((A[j], B[j], B[(j+1) % seg], A[(j+1) % seg]))
            bm.faces.new(rings[0]); bm.faces.new(rings[-1][::-1]); s.add(bm, band, m)
        else: s.lathe(band, pts, seg, uo=uo, rep=max(.1, 2*math.pi*rad*SCALE*PX_M/SIZE), at=m)
    def pipe(s, sw, pts, rad=.018, seg=7, smooth=4):
        """Tube through [(x, r, a), ...] with rounded corners."""
        P = [s.p(*q)/SCALE for q in pts]; path = [P[0]]
        for a, b, c in zip(P, P[1:], P[2:]):
            k = min(.45, .07/max(1e-6, min((a-b).length, (c-b).length))); p, q = b.lerp(a, k), b.lerp(c, k)
            path += [p.lerp(b, t).lerp(b.lerp(q, t), t) for t in (i/smooth for i in range(smooth+1))]
        path.append(P[-1]); T = [(path[min(i+1, len(path)-1)]-path[max(i-1, 0)]).normalized() for i in range(len(path))]
        n = T[0].orthogonal().normalized(); rings = []
        for o, t in zip(path, T):
            n = (n-t*n.dot(t)).normalized(); b = t.cross(n)
            rings.append([(o+(n*math.cos(w)+b*math.sin(w))*rad)*SCALE for w in (2*math.pi*j/seg for j in range(seg))])
        for i in range(len(rings)-1):
            for j in range(seg):
                k = (j+1) % seg; s.quad([rings[i][j], rings[i][k], rings[i+1][k], rings[i+1][j]],
                    [s.sw(sw, j/seg, i % 2), s.sw(sw, (j+1)/seg, i % 2), s.sw(sw, (j+1)/seg, (i+1) % 2), s.sw(sw, j/seg, (i+1) % 2)])
    def blades(s, x, r0, r1, n, chord, pitch=40, twist=15, band='blade'):
        for k in range(n):
            f = s.frame(x, 0, 360*k/n); q = []
            for r, w in ((r0, pitch-twist), (r1, pitch+twist)):
                w = math.radians(w); d = V((math.cos(w), 0, math.sin(w)))*chord/2; q += [f@(V((0, r, 0))-d)*SCALE, f@(V((0, r, 0))+d)*SCALE]
            q = [q[0], q[1], q[3], q[2]]; u = k*.37 % 1; uv = [(u, s.bv(band, 0)), (u+.03, s.bv(band, 0)), (u+.03, s.bv(band, 1)), (u, s.bv(band, 1))]
            s.quad(q, uv); s.quad(q[::-1], uv[::-1])
    def bolts(s, x, r, n, rad=.011, sw='iron', a0=0, h=.012):
        """Ring of low-poly bolt heads facing forwards."""
        for k in range(n):
            f = s.frame(x, r, a0+360*k/n); q = [V((rad*math.cos(t), rad*math.sin(t), 0)) for t in (math.pi/2*j+math.pi/4 for j in range(4))]
            lo = [(f@p)*SCALE for p in q]; hi = [(f@(p*.8+V((0, 0, h))))*SCALE for p in q]; uv = [s.sw(sw, u, t) for u, t in ((.4, .4), (.6, .4), (.6, .6), (.4, .6))]
            s.quad(hi, uv)
            for j in range(4): i = (j+1) % 4; s.quad([lo[j], lo[i], hi[i], hi[j]], uv)
    def obj(s, name, mat=None, parent=None, sharp=38):
        me = bpy.data.meshes.new(name); me.from_pydata(s.v, [], s.f)
        for l, uv in zip(me.uv_layers.new(name='UV').data, s.uv): l.uv = uv
        bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
        bmesh.ops.triangulate(bm, faces=bm.faces[:]); bm.to_mesh(me); bm.free()
        me.shade_smooth(); me.set_sharp_from_angle(angle=math.radians(sharp))
        if mat: me.materials.append(mat)
        o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o); o.parent = parent; return o

def start(name):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    import io_object_mu; io_object_mu.register()
    root = empty(name); root.muproperties.modelType = 'PART'
    mat = bpy.data.materials.new('kerbach'); p = mat.mumatprop; p.shaderName = 'KSP/Bumped Specular'
    for g in (p.texture, p.color, p.float2, p.float3, p.vector): g.properties.clear()
    for n, t, k in (('_MainTex', 'kerbach', 0), ('_BumpMap', 'kerbach_NRM', 1)):
        i = p.texture.properties.add(); i.name, i.tex, i.type = n, t, k
    for n, c in (('_Color', (1, 1, 1, 1)), ('_SpecColor', (.5, .5, .5, 1))): i = p.color.properties.add(); i.name, i.value = n, c
    i = p.float3.properties.add(); i.name, i.value = '_Shininess', .35
    return root, mat

def empty(name, loc=(0, 0, 0), rx=0, parent=None):
    o = bpy.data.objects.new(name, None); bpy.context.collection.objects.link(o)
    o.location = loc; o.rotation_euler = (math.radians(rx), 0, 0); o.parent = parent; return o

def hull(parent, name, pts, length, seg=20):
    """Convex attachment surface: pts is a profile [(x, r), ...] or a list of points. It switches on and off with its parent."""
    if not isinstance(pts[0], V):
        m = Mesh(length); pts = [m.p(x, r, 360*j/seg) for x, r in pts for j in range(seg)]
    bm = bmesh.new(); [bm.verts.new(p) for p in pts]; g = bmesh.ops.convex_hull(bm, input=bm.verts[:])
    bmesh.ops.delete(bm, geom=list({e for e in g['geom_interior']+g['geom_unused'] if isinstance(e, bmesh.types.BMVert)}), context='VERTS')
    bmesh.ops.dissolve_limit(bm, angle_limit=.002, verts=bm.verts[:], edges=bm.edges[:]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    assert len(bm.faces) < 250 and len(bm.verts) < 250, (name, len(bm.faces), len(bm.verts))      # Unity's limit for a convex collider
    me = bpy.data.meshes.new(name); me.from_pydata([v.co[:] for v in bm.verts], [], []); bmesh.ops.triangulate(bm, faces=bm.faces[:]); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o); o.parent = parent
    o.muproperties.collider = 'MU_COL_MESH'; o.muproperties.isConvex = True; o.muproperties.separate = True; return o

def finish(root, length, path, exit_x=None):
    """Add the thrust and intake points, then write the .mu file."""
    z = lambda x: (length/2-x)*SCALE
    empty('thrustTransform', (0, 0, z(length if exit_x is None else exit_x)), 180, root); empty('Intake', (0, 0, z(0)), 90, root)
    bpy.context.view_layer.update(); bpy.context.view_layer.objects.active = root
    print(bpy.ops.export_object.ksp_mu(filepath=path))
