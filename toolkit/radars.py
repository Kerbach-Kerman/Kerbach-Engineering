"""Radars for BDArmory: seven ground sets, three sets of nose aerials, five nose radars. Usage: python radars.py GameData/KerbachEngineering/Radars [id ...]
Writes radar_<id>.mu and .cfg for every entry of RADARS (or the ids named) and the two pictures they share: kerbach_radars.png (solid) and kerbach_radars_cut.png (lattice, wire mesh and railings, cut out through the alpha channel).
Coordinates are KSP's own, in metres: x = right, y = up along the part, z. A ground radar stands on y = 0 and looks along +z.
A nose radar sits on its rear face at y = 0 and looks along +y (BDArmory: radarTransform.up is forward); its roof side is -z, as on a stock cockpit.
Sizes: 'photo' = measured off a photo, 'wave' = half the real wavelength per dipole, 'est' = estimate. Each entry's note says which."""
import subprocess
from jetkit import *
from strategy_tags import tagged
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
SOLID, CUT, S, S2 = 'kerbach_radars', 'kerbach_radars_cut', 1024, 2048          # the solid picture is 1024 wide and 2048 high
COLOURS = dict(sov=(80, 88, 60), olive=(86, 86, 58), grey=(104, 110, 108), raf=(92, 100, 84), black=(38, 39, 40), white=(222, 224, 226), sky=(146, 158, 160), steel=(132, 134, 134), dark=(44, 46, 46), wood=(128, 104, 74))
ROW = {n: 100*i for i, n in enumerate(COLOURS)}                            # 72 px of riveted panel, then 28 px plain
SKIN = {n: 1024+256*i for i, n in enumerate(('white', 'olive', 'sky', 'black'))}   # lower half: radomes and nose skins, about 260 px a metre both ways
NATION = {n: 256*i for i, n in enumerate(('grey', 'olive', 'sov', 'raf'))}   # rows of the cut-out picture: truss 72, mesh 128, railing 40
CUTS = dict(truss=(4, 72, 64), mesh=(84, 128, 128), rail=(214, 38, 64))     # (first row, height, period along the strip)
U = lambda x, y, z: V((x, z, y))                                            # KSP's axes to Blender's

class R(Mesh):
    """Two meshes at once: s for solid things, s.c for cut-out ones."""
    def __init__(s, tint): super().__init__(0); s.tint = tint; s.c = Mesh(0)
    def face(s, pts, band, out, plain=False, to=None, uv=None):
        """Flat face turned towards `out`; the panel band runs along its longer side."""
        pts = [V(p) for p in pts]; n = V((0, 0, 0)); o = sum(pts, V((0, 0, 0)))/len(pts)
        for p, q in zip(pts, pts[1:]+pts[:1]): n += (p-o).cross(q-o)
        if n.dot(out) < 0: pts = pts[::-1]
        y0 = ROW[band]+(76 if plain else 3); h = 20 if plain else 66; e = (pts[1]-pts[0]); f = pts[-1]-pts[0]
        if e.length < f.length: e, f = f, e
        e = e.normalized(); f = (f-e*f.dot(e)).normalized(); a, b = [(p-pts[0]).dot(e) for p in pts], [(p-pts[0]).dot(f) for p in pts]; w = max(b)-min(b) or 1
        s.quad(pts, [((x-min(a))/w*h/S, 1-(y0+h*(1-(y-min(b))/w))/S2) for x, y in zip(a, b)])
    def box(s, c, size, band=None, spin=None, plain=False, skip=''):
        """size = (x, y, z) in KSP's axes; spin = Blender matrix about the centre; skip = faces to leave out, e.g. '-y'."""
        x, y, z = (k/2 for k in size); m = M.Translation(U(*c))@(spin.to_4x4() if spin else M()); o = m@V((0, 0, 0))
        for n, q in {'+x': ((1, -1, -1), (1, 1, -1), (1, 1, 1), (1, -1, 1)), '-x': ((-1, -1, -1), (-1, 1, -1), (-1, 1, 1), (-1, -1, 1)), '+y': ((-1, 1, -1), (1, 1, -1), (1, 1, 1), (-1, 1, 1)), '-y': ((-1, -1, -1), (1, -1, -1), (1, -1, 1), (-1, -1, 1)),
                     '+z': ((-1, -1, 1), (1, -1, 1), (1, 1, 1), (-1, 1, 1)), '-z': ((-1, -1, -1), (1, -1, -1), (1, 1, -1), (-1, 1, -1))}.items():
            if n in skip.split(): continue
            p = [m@U(a*x, b*y, d*z) for a, b, d in q]; s.face(p, band or s.tint, sum(p, V((0, 0, 0)))/4-o, plain)
    def prism(s, outline, x0, x1, band=None, axis='x', at=(0, 0, 0)):
        """Convex outline [(p, q)] pushed along an axis: 'x' takes (y, z), 'y' takes (x, z), 'z' takes (x, y)."""
        f = {'x': lambda t, p, q: U(t+at[0], p+at[1], q+at[2]), 'y': lambda t, p, q: U(p+at[0], t+at[1], q+at[2]), 'z': lambda t, p, q: U(p+at[0], q+at[1], t+at[2])}[axis]
        A, B = [f(x0, *k) for k in outline], [f(x1, *k) for k in outline]; o = (sum(A, V((0, 0, 0)))+sum(B, V((0, 0, 0))))/(2*len(A)); d = B[0]-A[0]
        for i in range(len(A)): j = (i+1) % len(A); p = [A[i], B[i], B[j], A[j]]; s.face(p, band or s.tint, (lambda n: n if n.dot(sum(p, V((0, 0, 0)))/4-o) > 0 else -n)(d.cross(A[j]-A[i])))
        s.face(A, band or s.tint, -d, True); s.face(B, band or s.tint, d, True)
    def rod(s, a, b, r, band=None, seg=4, r2=None, ends=True):
        a, b = U(*a), U(*b); d = (b-a).normalized(); n = (V((1, 0, 0)) if abs(d.x) < .9 else V((0, 1, 0))).cross(d).normalized(); k = d.cross(n); w = [(math.pi/4 if seg == 4 else 0)+2*math.pi*j/seg for j in range(seg)]; r2 = r if r2 is None else r2
        A, B = [a+(n*math.cos(t)+k*math.sin(t))*r for t in w], [b+(n*math.cos(t)+k*math.sin(t))*r2 for t in w]
        for j in range(seg): i = (j+1) % seg; s.face([A[j], B[j], B[i], A[i]], band or s.tint, (A[j]+A[i])/2-a, True)
        if ends: s.face(A, band or s.tint, -d, True); s.face(B, band or s.tint, d, True)
    def spin(s, pts, seg, band=None, at=(0, 0, 0), axis=(0, 1, 0), inside=False, plain=False, rep=2, skin=False):
        """Surface of revolution: pts = [(along the axis, radius)]; the band is wrapped round it."""
        d = U(*axis).normalized(); n = d.orthogonal().normalized(); k = d.cross(n); o = U(*at); y0 = ROW[band or s.tint]+(76 if plain else 3); h = 20 if plain else 66; L = [0]
        if skin: y0, h, rep = SKIN[band]+4, 248, 1
        for p, q in zip(pts, pts[1:]): L.append(L[-1]+math.dist(p, q))
        P = lambda h_, r, j: o+d*h_+(n*math.cos(2*math.pi*j/seg)+k*math.sin(2*math.pi*j/seg))*r
        for i in range(len(pts)-1):
            (h0, r0), (h1, r1) = pts[i], pts[i+1]
            for j in range(seg):
                q = [P(h0, r0, j), P(h1, r1, j), P(h1, r1, j+1), P(h0, r0, j+1)]; uv = [(rep*(j+a)/seg, 1-(y0+h*(1-L[i+b]/L[-1]))/S2) for a, b in ((0, 0), (0, 1), (1, 1), (1, 0))]
                if r0 < 1e-6: q.pop(3); uv.pop(3)
                elif r1 < 1e-6: q.pop(2); uv.pop(2)
                m = (n*math.cos(2*math.pi*(j+.5)/seg)+k*math.sin(2*math.pi*(j+.5)/seg)); out = m*(h1-h0)-d*(r1-r0); w = (q[1]-q[0]).cross(q[2]-q[0])
                if (w.dot(out) < 0) != inside: q, uv = q[::-1], uv[::-1]
                s.quad(q, uv)
    def dish(s, at, axis, rad, depth, band=None, seg=20):
        c = [(depth*(r/rad)**2, r) for r in (0, rad*.5, rad*.8, rad)]; s.spin([(h, r) for h, r in c], seg, band, at, axis, inside=True, plain=True); s.spin([(h-.025, r) for h, r in c]+[(depth, rad)], seg, band, at, axis, plain=True)
    def pierced(s, at, rad, depth, ribs=12, seg=30):
        """Round dish of pierced sheet that looks along +z: hub, rings and ribs are solid, what lies between them is wire mesh. Seen from both sides."""
        z = lambda r: depth*(r/rad)**2; P = lambda r, t, d=0: U(at[0]+r*math.cos(t), at[1]+r*math.sin(t), at[2]+z(r)+d); y, tall, _ = CUTS['mesh']; y += NATION[s.tint]
        for r0, r1 in ((0, .16), (.16, .31), (.63, .7), (.955, 1)):
            for j in range(seg):
                a, b = 2*math.pi*j/seg, 2*math.pi*(j+1)/seg; m = U(0, 0, 1)
                for k in (1, -1): s.face([P(r0*rad, a, k*.012), P(r1*rad, a, k*.012), P(r1*rad, b, k*.012)]+([P(r0*rad, b, k*.012)] if r0 else []), s.tint, m*k, True)
        for j in range(ribs):
            t = 2*math.pi*(j+.5)/ribs
            for r0, r1, w in ((.3, .64, .034), (.69, .96, .012)):
                for k in (1, -1): s.face([P(r0*rad, t-w/r0/2, k*.014), P(r1*rad, t-w/r1/2, k*.014), P(r1*rad, t+w/r1/2, k*.014), P(r0*rad, t+w/r0/2, k*.014)], s.tint, U(0, 0, k), True)
        for r0, r1, turns in ((.31, .47, 1.5), (.47, .63, 1.5), (.7, .83, 2.5), (.83, .955, 2.5)):
            for j in range(seg):
                a, b = 2*math.pi*j/seg, 2*math.pi*(j+1)/seg; v0, v1 = (1-(y+tall)/S, 1-(y+tall/2)/S); uv = [(turns*j/seg, v0), (turns*j/seg, v1), (turns*(j+1)/seg, v1), (turns*(j+1)/seg, v0)]
                for k in (1, -1):
                    q = [P(r0*rad, a, k*.004), P(r1*rad, a, k*.004), P(r1*rad, b, k*.004), P(r0*rad, b, k*.004)]; n = (q[1]-q[0]).cross(q[2]-q[0]).dot(U(0, 0, k)) > 0; s.c.quad(q if n else q[::-1], uv if n else uv[::-1])
        s.spin([(depth-.012, rad), (depth-.012, rad+.02), (depth+.012, rad+.02), (depth+.012, rad)], seg, at=at, axis=(0, 0, 1), plain=True)
    def star(s, c, r, side):
        """White five-pointed star on a wall that faces side (+1 = +x, -1 = -x)."""
        P = lambda i, k: U(c[0], c[1]+k*math.cos(math.pi*i/5), c[2]+k*math.sin(math.pi*i/5))
        for i in range(0, 10, 2): s.face([U(*c), P(i-1, r*.382), P(i, r), P(i+1, r*.382)], 'white', U(side, 0, 0), True)
    def wheel(s, c, r, w):
        s.spin([(-w/2, r*.62), (-w/2, r*.9), (-w*.3, r), (w*.3, r), (w/2, r*.9), (w/2, r*.62)], 14, 'dark', c, (1, 0, 0), plain=True)
        for k in (1, -1): s.spin([(-.04, r*.62), (0, 0)], 10, s.tint, (c[0]+k*w*.42, c[1], c[2]), (k, 0, 0), plain=True)
    def sheet(s, a, b, h, kind, rows=1):
        """Cut-out strip from a to b, h = vector to its other long side; seen from both sides."""
        a, b, h = U(*a), U(*b), U(*h); y, tall, period = CUTS[kind]; y += NATION[s.tint]; L = (b-a).length; H = h.length/rows; cells = max(1, round(L/(H*period/tall))); u = cells*period/S
        n = (b-a).cross(h).normalized()*.004
        for i in range(rows):
            q = [a+h*(i/rows), b+h*(i/rows), b+h*((i+1)/rows), a+h*((i+1)/rows)]; uv = [(0, 1-(y+tall)/S), (u, 1-(y+tall)/S), (u, 1-y/S), (0, 1-y/S)]
            s.c.quad([p+n for p in q], uv); s.c.quad([p-n for p in q][::-1], uv[::-1])
    def lattice(s, a, b, w, side=None, w2=None, faces=4):
        """Square (or triangular) lattice mast from a to b, width w at a and w2 at b."""
        A, B = V(a), V(b); d = (B-A).normalized(); p = V(side or (1, 0, 0)); q = d.cross(p).normalized(); w2 = w if w2 is None else w2; t = [2*math.pi*(j+.5)/faces for j in range(faces)]; k = 1/(2*math.sin(math.pi/faces))
        X, Y = [A+(p*math.cos(j)+q*math.sin(j))*w*k for j in t], [B+(p*math.cos(j)+q*math.sin(j))*w2*k for j in t]; n = max(1, round((B-A).length/(2.2*(w+w2)/2)/2))
        for j in range(faces):
            i = (j+1) % faces
            for m in range(n):
                f, g = m/n, (m+1)/n; C = [X[j].lerp(Y[j], f), X[j].lerp(Y[j], g), X[i].lerp(Y[i], f), X[i].lerp(Y[i], g)]; h = ((C[2]-C[0])+(C[3]-C[1]))/2; s.sheet(C[0]+((C[2]-C[0])-h)/2, C[1]+((C[3]-C[1])-h)/2, h, 'truss')
    def dipoles(s, xs, ys, z, half, stand, r=.032):
        """Dipoles across the front of a reflector at z, each on a stub of length stand."""
        for x in xs:
            for y in ys: s.rod((x-half, y, z+stand), (x+half, y, z+stand), r, 'steel', 3, ends=False); s.rod((x, y, z), (x, y, z+stand), r, 'steel', 3, ends=False)

class Part:
    """One radar: named objects under empties, which BDArmory turns."""
    def __init__(s, name, tint):
        s.root, _ = start('radar_'+name); s.tint, s.mats, s.n, s.all = tint, {}, 0, []
        for n, shader in ((SOLID, 'KSP/Diffuse'), (CUT, 'KSP/Alpha/Cutoff')):
            m = s.mats[n] = bpy.data.materials.new(n); p = m.mumatprop; p.shaderName = shader
            for g in (p.texture, p.color, p.float2, p.float3, p.vector): g.properties.clear()
            t = p.texture.properties.add(); t.name, t.tex, t.type = '_MainTex', n, 0; t = p.color.properties.add(); t.name, t.value = '_Color', (1, 1, 1, 1)
            if n == CUT: t = p.float3.properties.add(); t.name, t.value = '_Cutoff', .3
    def new(s): return R(s.tint)
    def pivot(s, name, at, parent=None, rx=0): e = empty(name, U(*at)-(U(*parent['at']) if parent else V((0, 0, 0))), rx, parent or s.root); e['at'] = at; return e
    def put(s, m, name, parent=None):
        bpy.context.view_layer.update(); parent = parent or s.root; i = parent.matrix_world.inverted(); first = None
        for k, tag, mat in ((m, '', SOLID), (m.c, 'Lattice', CUT)):
            if not k.f: continue
            k.v = [i@v for v in k.v]; o = Mesh.obj(k, name+tag if first is None or not tag else name+tag, s.mats[mat], first or parent, 30 if tag == '' else 1); first = first or o; s.n += len(o.data.polygons); s.all.append(o)
        return first
    def hull(s, name, pts, parent=None):
        bpy.context.view_layer.update(); parent = parent or s.root; i = parent.matrix_world.inverted(); hull(parent, name, [i@U(*p) for p in pts], 0)
    def block(s, name, lo, hi, parent=None): s.hull(name, [(x, y, z) for x in (lo[0], hi[0]) for y in (lo[1], hi[1]) for z in (lo[2], hi[2])], parent)
    def feet(s, spots, size=.5):
        """What a ground radar stands on: four flat blocks at its corners. Every other collider stays clear of the ground, so that it can't rock on a wheel or its belly."""
        for i, (x, z) in enumerate(spots): s.block('Foot%d' % i, (x-size/2, 0, z-size/2), (x+size/2, .16, z+size/2))
    def save(s, out, name):
        bpy.context.view_layer.update(); bpy.context.view_layer.objects.active = s.root; bpy.ops.export_object.ksp_mu(filepath=f'{out}/radar_{name}.mu'); P = [o.matrix_world@v.co for o in s.all for v in o.data.vertices]
        print(name, s.n, 'triangles, size x y z', [round(max(p[i] for p in P)-min(p[i] for p in P), 2) for i in (0, 2, 1)])
RX = lambda a: M.Rotation(math.radians(a), 3, 'X'); RY = lambda a: M.Rotation(math.radians(a), 3, 'Y'); RZ = lambda a: M.Rotation(math.radians(a), 3, 'Z')      # Blender axes: Z is up
ring = lambda n, r, y, a0=0: [(r*math.cos(math.radians(a0+360*i/n)), y, r*math.sin(math.radians(a0+360*i/n))) for i in range(n)]

# ---------------------------------------------------------------- ground radars
def fansong(p):
    b = p.new()                                                             # four-wheeled carriage, levelled on its jacks
    b.box((0, .78, 0), (.5, .3, 4.4)); b.box((0, .78, 0), (1.7, .26, 1.7), plain=True); b.box((0, .74, 1.75), (2.0, .16, .22), plain=True); b.box((0, .74, -1.75), (2.0, .16, .22), plain=True)
    for x in (-1.12, 1.12):
        for z in (-1.75, 1.75): b.wheel((x, .575, z), .575, .3)
        b.box((x*.9, .8, 0), (1.3, .16, .2), plain=True); b.rod((x*1.45, .8, 0), (x*1.45, .12, 0), .07, seg=6); b.spin([(0, .24), (.16, .09)], 8, at=(x*1.45, 0, 0), plain=True)
    b.spin([(.9, .85), (1.02, .85), (1.02, 0)], 16, plain=True); p.put(b, 'Core')
    for x in (-1.12, 1.12): p.block('WheelHull'+'LR'[x > 0], (x-.15, .12, -2.3), (x+.15, 1.15, 2.3))
    p.block('CarriageHull', (-1.7, .4, -.9), (1.7, 1.0, .9)); p.feet([(x, z) for x in (-1.62, 1.62) for z in (-1.75, 1.75)], .32)
    yaw = p.pivot('yawTransform', (0, 1.02, 0)); c = p.new()                # cabin that turns with the aerials
    c.box((0, 1.92, 0), (2.1, 1.8, 2.2)); c.box((0, 2.87, 0), (1.9, .1, 2.0), plain=True); c.box((0, 1.85, 1.13), (.72, 1.6, .06), 'dark', plain=True)
    for x in (-.7, .7): c.box((x, 1.6, 1.16), (.36, .5, .12)); c.box((x, 1.55, -1.16), (.42, .42, .12))
    for z in (-.6, .3): c.box((1.12, 2.1, z), (.14, .5, .5)); c.box((-1.12, 2.1, z), (.14, .5, .5))
    c.box((-.85, 2.6, .75), (.5, .5, .5)); c.spin([(2.9, .5), (3.3, .32), (3.95, .32)], 10, plain=True)
    for z in (-.75, .75): c.sheet((-2.2, 3.0, z), (2.2, 3.0, z), (0, .5, 0), 'truss')
    for x in (-2.2, 2.2): c.sheet((x, 3.0, -.75), (x, 3.0, .75), (0, .5, 0), 'truss')
    c.sheet((-2.2, 3.5, -.75), (2.2, 3.5, -.75), (0, 0, 1.5), 'mesh'); c.sheet((-2.2, 3.5, .75), (2.2, 3.5, .75), (0, .75, 0), 'rail'); c.sheet((-2.2, 3.5, -.75), (2.2, 3.5, -.75), (0, .75, 0), 'rail')
    for x in (-1.9, 1.9): c.rod((x, 3.45, 0), (x*.97, 4.3, 0), .09); c.rod((x, 3.0, -.7), (x*.5, 1.6, -1.1), .04); c.rod((x, 3.0, .7), (x*.5, 2.8, 1.05), .04)
    p.put(c, 'Cabin', yaw); p.block('CabinHull', (-1.05, 1.02, -1.1), (1.05, 2.92, 1.1), yaw); p.block('PlatformHull', (-2.2, 3.0, -.75), (2.2, 3.5, .75), yaw)
    pit = p.pivot('pitchTransform', (0, 4.3, 0), yaw); a = p.new()          # the two crossed troughs and the command dish, which tilt together
    trough = [(-.42, -.55), (.42, -.55), (.52, -.1), (.52, .42), (-.52, .42), (-.52, -.1)]      # across the trough, forwards
    a.prism(trough, -2.05, 2.05, axis='x', at=(0, 4.36, 0)); a.box((0, 4.36, .46), (3.95, .74, .1), 'dark', plain=True); a.box((0, 4.93, .52), (4.1, .1, .5), plain=True); a.box((0, 3.80, .52), (4.1, .1, .5), plain=True)
    up = [(x, z) for x, z in trough]; a.prism(up, 2.15, 6.05, axis='y', at=(-2.72, 0, 0)); a.box((-2.72, 4.1, .46), (.74, 3.75, .1), 'dark', plain=True)
    a.box((-2.16, 4.1, .55), (.1, 3.9, .55), plain=True); a.box((-3.28, 4.1, .55), (.1, 3.9, .55), plain=True); a.box((-2.1, 4.3, -.2), (.5, .5, .4), plain=True)
    a.rod((1.95, 4.3, -.1), (2.95, 4.15, .1), .13, seg=8); a.dish((3.05, 4.15, .12), (0, 0, 1), .84, .22); a.rod((3.05, 4.15, .12), (3.05, 4.15, .95), .045, seg=6); a.spin([(0, .2), (.03, .2)], 10, at=(3.05, 4.15, .93), axis=(0, 0, 1), plain=True)
    a.spin([(0, 0), (.001, .2)], 10, at=(3.05, 4.15, .93), axis=(0, 0, -1), plain=True); a.spin([(0, 0), (-.001, .2)], 10, at=(3.05, 4.15, .96), axis=(0, 0, 1), plain=True); a.box((-1.55, 5.1, .3), (.2, .24, .7), 'dark', plain=True)
    p.put(a, 'Aerials', pit); p.hull('AcrossHull', [(x, 4.36+y, z) for x in (-2.05, 2.05) for y, z in trough], pit); p.hull('UprightHull', [(-2.72+x, y, z) for y in (2.15, 6.05) for x, z in up], pit)

def freya(p):
    b = p.new(); b.spin([(0, 1.5), (.12, 1.5), (.3, .9), (.55, .9)], 12, plain=True)
    for k in range(4):
        a = math.radians(45+90*k); c, d = math.cos(a), math.sin(a); b.rod((c*.8, .35, d*.8), (c*2.5, .2, d*2.5), .09); b.spin([(0, .3), (.1, .3), (.1, 0)], 8, at=(c*2.5, 0, d*2.5), plain=True); b.sheet((c*.9, .1, d*.9), (c*2.4, .1, d*2.4), (0, .45, 0), 'truss')
    p.put(b, 'Core'); p.hull('BaseHull', ring(8, 2.3, .14, 45)+ring(8, 1.0, .55, 45)); p.feet([(x, z) for x in (-1.77, 1.77) for z in (-1.77, 1.77)])
    t = p.pivot('rotationTransform', (0, .55, 0)); c = p.new(); o8 = [(1.72*math.cos(math.radians(22.5+45*i)), 1.72*math.sin(math.radians(22.5+45*i))) for i in range(8)]
    c.prism(o8, .6, 2.6, axis='y'); c.prism([(x*1.05, z*1.05) for x, z in o8], 2.6, 2.7, axis='y'); c.box((0, 1.55, -1.62), (.75, 1.6, .06), 'dark', plain=True); c.box((.85, 2.0, 1.4), (.5, .3, .1), 'dark', RZ(45), plain=True)
    for x in (-.2, .2): c.rod((x+.7, .7, 1.63), (x+.7, 2.7, 1.63), .02, 'steel')
    for i in range(6): c.rod((.5, .85+.32*i, 1.63), (.9, .85+.32*i, 1.63), .015, 'steel', 3)
    c.lattice((0, 2.7, 0), (0, 9.2, 0), .42); p.put(c, 'Cabin', t); a = p.new(); z = .36
    for i in range(8):                                                      # eight lattice bars carry the reflector and the dipoles
        y = 3.35+.8*i; a.sheet((-2.4, y, z-.1), (2.4, y, z-.1), (0, 0, .2), 'truss'); a.sheet((-2.4, y, z+.1), (2.4, y, z+.1), (0, .12, 0), 'truss')
    a.sheet((-2.4, 3.2, z), (2.4, 3.2, z), (0, 2.75, 0), 'mesh', 4); a.sheet((-2.4, 6.4, z), (2.4, 6.4, z), (0, 2.75, 0), 'mesh', 4)
    a.dipoles((-1.8, -.6, .6, 1.8), (3.75, 5.35, 6.95, 8.55), z, .56, .55); 
    for x in (-1.2, 1.2): a.rod((x, 3.2, z-.12), (x, 9.15, z-.12), .03)
    p.put(a, 'Aerial', t); p.hull('CabinHull', [(x, y, w) for y in (.6, 2.7) for x, w in o8], t); p.block('AerialHull', (-2.4, 3.2, 0), (2.4, 9.2, .95), t)

def scr270(p):
    b = p.new(); b.box((0, .85, 0), (2.3, .28, 5.6)); b.box((0, 1.05, -2.2), (1.6, .3, 1.0))
    for x in (-1.0, 1.0):
        for z in (-2.0, 2.0): b.wheel((x, .5, z), .5, .28)
        for z in (-1.1, 1.1): b.rod((x, .8, z), (x*2.5, .15, z*2), .07); b.box((x*2.5, .06, z*2), (.5, .12, .5), 'wood', plain=True)
    b.spin([(.95, 1.22), (1.2, 1.22), (1.2, 0)], 20, plain=True); p.put(b, 'Core'); p.block('TrailerHull', (-1.2, .3, -2.8), (1.2, 1.2, 2.8)); p.feet([(x, z) for x in (-2.5, 2.5) for z in (-2.2, 2.2)])
    t = p.pivot('rotationTransform', (0, 1.2, 0)); c = p.new(); c.lattice((0, 1.2, 0), (0, 9.0, 0), 1.9, w2=1.15, faces=3, side=(0, 0, -1)); c.lattice((0, 9.0, 0), (0, 16.8, 0), 1.15, w2=.42, faces=3, side=(0, 0, -1)); c.spin([(1.2, 1.15), (1.34, 1.15), (1.34, 0)], 16, plain=True)
    p.put(c, 'Tower', t); a = p.new(); z = .95; w = 3.0; ys = [4.75+1.41*i for i in range(9)]       # 36 half-wave dipoles, four across and nine high
    for y in ys: a.sheet((-w, y-.09, z), (w, y-.09, z), (0, .18, 0), 'truss')
    for x in (-w, -w/3, w/3, w): a.rod((x, 4.1, z-.04), (x, 16.7, z-.04), .035); 
    for x in (-w, w): a.sheet((x, 4.1, z-.3), (x, 16.7, z-.3), (0, 0, .3), 'truss')
    a.sheet((-w, 4.1, z), (w, 4.1, z), (0, 12.6, 0), 'mesh', 9); a.dipoles((-2.25, -.75, .75, 2.25), ys, z, .69, .5, .025)
    for y in (5.4, 9.6, 13.8): a.rod((-.5, y, .3), (-1.0, y, z), .04); a.rod((.5, y, .3), (1.0, y, z), .04)
    p.put(a, 'Aerial', t); p.block('TowerHull', (-.8, 1.2, -.9), (.8, 16.8, .6), t); p.block('AerialHull', (-w, 4.1, .6), (w, 16.7, 1.45), t)

def chl(p):
    b = p.new(); w0, w1, h = 4.6, 2.9, 6.0                                  # timber gantry
    for x in (-1, 1):
        for z in (-1, 1): b.rod((x*w0/2, 0, z*w0/2), (x*w1/2, h, z*w1/2), .13, 'wood'); b.box((x*w0/2, .1, z*w0/2), (.6, .2, .6), 'steel', plain=True)
    at = lambda y: (w0+(w1-w0)*y/h)/2
    for y0, y1 in ((.3, 3.1), (3.1, 5.8)):
        q, r = at(y0), at(y1)
        for a, c in (((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((1, 1), (-1, 1)), ((-1, 1), (-1, -1))): b.rod((a[0]*q, y0, a[1]*q), (c[0]*r, y1, c[1]*r), .06, 'wood', ends=False); b.rod((c[0]*q, y0, c[1]*q), (a[0]*r, y1, a[1]*r), .06, 'wood', ends=False); b.rod((a[0]*r, y1, a[1]*r), (c[0]*r, y1, c[1]*r), .08, 'wood', ends=False)
    b.box((0, h+.06, 0), (3.9, .12, 3.9), 'wood'); m = 1.95
    for a, c in (((-m, -m), (m, -m)), ((m, -m), (m, m)), ((m, m), (-m, m)), ((-m, m), (-m, -m))): b.sheet((a[0], h+.12, a[1]), (c[0], h+.12, c[1]), (0, .95, 0), 'rail')
    b.box((0, 1.25, 0), (2.4, 2.5, 2.4), skip='-y'); b.box((0, 1.05, 1.22), (.8, 1.9, .06), 'dark', plain=True); b.rod((0, 2.5, 0), (0, h, 0), .12, 'steel', 8); b.box((1.6, 3, 1.7), (.02, .02, .02), 'wood', plain=True)
    p.put(b, 'Core'); p.hull('GantryHull', [(x*at(.2), .2, z*at(.2)) for x in (-1, 1) for z in (-1, 1)]+[(x*w1/2, h, z*w1/2) for x in (-1, 1) for z in (-1, 1)]); p.feet([(x*w0/2, z*w0/2) for x in (-1, 1) for z in (-1, 1)], .6); p.block('DeckHull', (-1.95, h, -1.95), (1.95, h+.12, 1.95))
    t = p.pivot('rotationTransform', (0, h+.12, 0)); a = p.new(); z = .3; a.spin([(h+.12, .6), (h+.4, .6), (h+.4, 0)], 14, 'steel', plain=True); a.lattice((0, h+.4, 0), (0, 10.3, 0), .5); w = 3.8
    ys = [7.55+.75*i for i in range(4)]
    for y in (7.15, 8.3, 9.45, 10.2): a.sheet((-w, y, z-.32), (w, y, z-.32), (0, 0, .32), 'truss')
    for x in (-w, -1.27, 1.27, w): a.rod((x, 7.15, z-.03), (x, 10.2, z-.03), .03, 'steel')
    a.sheet((-w, 7.15, z), (w, 7.15, z), (0, 3.05, 0), 'mesh', 3); a.dipoles([-3.0+1.5*i for i in range(5)], ys, z, .7, .35)
    p.put(a, 'Aerial', t); p.block('AerialHull', (-w, 7.15, -.3), (w, 10.3, .7), t); p.block('PostHull', (-.35, h+.12, -.35), (.35, 7.2, .35), t)

def redut(p):
    b = p.new(); g = 'sov'                                                  # GAZ-AAA lorry, three axles, nose along +z
    b.box((0, .72, -.15), (.85, .16, 5.0), 'dark', plain=True)
    for x in (-.82, .82):
        b.wheel((x, .41, 1.75), .41, .2)
        for z in (-.75, -1.7): b.wheel((x, .41, z), .41, .32)
        b.prism([(.55, 2.35), (.66, 2.4), (.98, 1.95), (.98, 1.6), (.62, 1.0), (.55, 1.0)], x-.17, x+.17, axis='x'); b.spin([(0, 0), (.02, .1)], 8, 'white', (x*.72, 1.0, 2.38), (0, 0, -1), plain=True); b.spin([(0, .11), (.14, .05)], 8, at=(x*.72, 1.0, 2.36), axis=(0, 0, -1), plain=True)
    b.prism([(-.42, .72), (.42, .72), (.42, 1.2), (.26, 1.36), (-.26, 1.36), (-.42, 1.2)], 1.15, 2.28, axis='z'); b.box((0, 1.04, 2.29), (.62, .6, .05), 'dark', plain=True); b.box((0, 1.35, .68), (1.5, 1.2, .95)); b.box((0, 1.98, .68), (1.6, .08, 1.05), plain=True)
    b.box((0, 1.65, 1.165), (1.25, .42, .03), 'dark', plain=True); b.box((.76, 1.62, .72), (.03, .42, .6), 'dark', plain=True); b.box((-.76, 1.62, .72), (.03, .42, .6), 'dark', plain=True); b.box((0, .62, 2.52), (1.6, .14, .05), 'dark', plain=True)
    b.box((0, .9, -1.2), (2.0, .16, 2.6)); b.spin([(.98, .9), (1.1, .9)], 16, at=(0, 0, -1.2), plain=True); p.put(b, 'Core'); p.block('LorryHull', (-1.0, .3, -2.6), (1.0, 1.0, 2.5)); p.feet([(x, z) for x in (-.82, .82) for z in (-1.7, 1.75)], .32); p.block('CabHull', (-.8, .9, .2), (.8, 2.0, 1.15))
    t = p.pivot('rotationTransform', (0, 1.1, -1.2)); c = p.new(); z = -1.2; c.box((0, 2.0, z), (2.0, 1.8, 2.3)); c.prism([(-1.03, 2.9), (1.03, 2.9), (.7, 3.05), (-.7, 3.05)], z-1.18, z+1.18, axis='z'); c.box((0, 1.95, z-1.17), (.75, 1.55, .05), 'dark', plain=True)
    c.box((1.01, 2.2, z), (.05, .4, .6), 'dark', plain=True); c.box((-1.01, 2.2, z), (.05, .4, .6), 'dark', plain=True); c.rod((0, 3.0, z), (0, 5.4, z), .07, 'steel', 6); H = 5.4; L = [(-1.0, 1.02), (0, .97), (.8, .9), (1.6, .89), (2.4, .88), (3.2, .87), (4.0, .86)]
    c.sheet((0, H-.09, z-1.1), (0, H-.09, z+4.1), (0, .18, 0), 'truss'); c.sheet((-.09, H, z-1.1), (-.09, H, z+4.1), (.18, 0, 0), 'truss')          # seven elements for a 4 m wave
    for d, k in L: c.rod((-k, H, z+d), (k, H, z+d), .028, 'steel', 4)
    for d in (-1, 3.2): c.rod((0, 6.0, z), (0, H, z+d), .012, 'steel', 3, ends=False)
    c.rod((0, H, z), (0, 6.0, z), .04, 'steel'); p.put(c, 'Cabin', t); p.block('CabinHull', (-1.03, 1.1, z-1.18), (1.03, 3.05, z+1.18), t); p.block('AerialHull', (-1.0, 5.25, z-1.1), (1.0, 5.55, z+4.1), t); p.block('MastHull', (-.1, 3.0, z-.1), (.1, 5.4, z+.1), t)

# ---------------------------------------------------------------- aerials on an aircraft's nose
def wurzburg(p):
    b = p.new()                                                             # flat trailer on four wheels, standing on six outrigger feet (four of them carry it here)
    b.box((0, .78, 0), (1.5, .1, 5.0)); b.box((0, .66, 0), (.9, .14, 4.7), plain=True)
    for z in (-1.55, 1.55):
        b.box((0, .5, z), (1.7, .1, .14), plain=True)
        for x in (-.92, .92): b.wheel((x, .39, z), .39, .2)
    for z in (-2.35, 2.35):
        for x in (-1, 1): b.rod((x*.7, .72, z), (x*1.45, .55, z), .045); b.rod((x*.7, .62, z*.8), (x*1.45, .5, z), .03); b.rod((x*1.45, .75, z), (x*1.45, .06, z), .04, 'steel', 6); b.spin([(0, .2), (.05, .18), (.1, .06)], 8, at=(x*1.45, 0, z), plain=True)
    b.rod((-.35, .62, 2.3), (0, .5, 3.1), .04); b.rod((.35, .62, 2.3), (0, .5, 3.1), .04); b.spin([(0, .06), (.03, .1), (.06, .06)], 8, at=(0, .47, 3.12), plain=True)          # drawbar
    b.spin([(.83, .62), (.93, .62), (.93, 0)], 20, plain=True); p.put(b, 'Core')
    p.block('DeckHull', (-.75, .58, -2.5), (.75, .83, 2.5)); p.feet([(x, z) for x in (-1.45, 1.45) for z in (-2.35, 2.35)], .36)
    yaw = p.pivot('yawTransform', (0, .93, 0), p.pivot('sweepTransform', (0, .93, 0))); c = p.new()                 # everything on the turntable: cabinet in the middle, operator behind it
    c.box((0, 1.72, .05), (.95, 1.5, .85)); c.box((0, 2.5, .05), (.8, .08, .7), plain=True)
    for y in (1.35, 1.95): c.box((.485, y, .05), (.03, .5, .68)); c.box((-.485, y, .05), (.03, .5, .68))
    c.box((0, 1.6, .49), (.7, 1.0, .04)); c.box((0, 1.0, -.55), (1.1, .1, 1.7), plain=True)
    c.box((.12, 2.05, -.62), (.62, .42, .5)); c.spin([(0, .085), (.14, .1), (.14, .07)], 10, 'dark', (.0, 2.08, -.87), (0, 0, -1), plain=True); c.spin([(0, .085), (.14, .1), (.14, .07)], 10, 'dark', (.27, 2.08, -.87), (0, 0, -1), plain=True); c.box((.12, 2.3, -.6), (.4, .1, .3), 'dark', plain=True)      # oscilloscopes
    c.spin([(0, .07), (.001, 0)], 10, 'white', (0, 2.08, -1.0), (0, 0, -1), plain=True); c.spin([(0, .07), (.001, 0)], 10, 'white', (.27, 2.08, -1.0), (0, 0, -1), plain=True)
    for x in (-.36, .36):                                                    # the two leg guards either side of the seat
        c.prism([(1.05, -1.5), (1.05, -.72), (1.5, -.62), (1.62, -.8), (1.55, -1.25), (1.3, -1.5)], x-.17, x+.17, at=(0, 0, 0))
    c.box((0, 1.42, -1.3), (.42, .08, .36), 'dark', plain=True); c.rod((0, 1.05, -1.3), (0, 1.4, -1.3), .05); c.box((0, 1.68, -1.5), (.4, .3, .05), 'dark', RX(-10), True); c.rod((-.2, 1.9, -1.53), (.2, 1.9, -1.53), .02)
    for x, y, z in ((-.62, 1.75, -.45), (.62, 1.75, -.45)): c.spin([(-.02, .15), (-.02, .2), (.02, .2), (.02, .15)], 12, 'steel', (x, y, z), (1, 0, 0), plain=True); c.rod((x*.77, y, z), (x*1.04, y, z), .02, 'steel'); c.box((x, y, z), (.02, .34, .04), 'steel', plain=True)          # hand wheels for bearing and height
    c.box((-.32, 2.05, -.5), (.24, .5, .2)); c.box((.62, 1.3, .1), (.2, .5, .5)); c.box((-.62, 1.3, .1), (.2, .5, .5))
    for x in (-.4, .4): c.box((x, 2.62, .1), (.1, .3, .3), plain=True)       # bearings of the dish
    p.put(c, 'Cabinet', yaw); p.block('CabinetHull', (-.48, .95, -.45), (.48, 2.5, .48), yaw); p.block('SeatHull', (-.53, 1.0, -1.5), (.53, 1.6, -.5), yaw)
    pit = p.pivot('pitchTransform', (0, 2.68, .1), yaw); a = p.new(); z0, R_, dep = .52, 1.5, .47; y0 = 2.8          # 3 m dish of sheet metal
    a.dish((0, y0, z0), (0, 0, 1), R_, dep, seg=28); a.spin([(dep-.03, R_), (dep-.03, R_+.035), (dep+.02, R_+.035), (dep+.02, R_)], 28, at=(0, y0, z0), axis=(0, 0, 1), plain=True)
    q = lambda r, t, d=0: (r*math.cos(math.radians(t)), y0+r*math.sin(math.radians(t)), z0+dep*(r/R_)**2-d)
    for t in range(0, 360, 45):                                              # ribs behind it, deep at the middle and thin at the rim
        k = t+90; w = (.02*math.cos(math.radians(k)), .02*math.sin(math.radians(k)))
        for r0, r1, d0, d1 in ((.25, .8, .24, .17), (.8, 1.47, .17, .05)):
            C = [q(r0, t, .02), q(r1, t, .02), q(r1, t, d1), q(r0, t, d0)]; A, B = [[(x+i*w[0], y+i*w[1], z) for x, y, z in C] for i in (1, -1)]; n = V((w[0], 0, w[1])); a.face([U(*v) for v in A], 'grey', n, True); a.face([U(*v) for v in B], 'grey', -n, True); a.face([U(*v) for v in (A[2], A[3], B[3], B[2])], 'grey', V((0, -1, 0)), True)
    a.spin([(-.3, .3), (-.3, .36), (-.02, .42)], 12, at=(0, y0, z0), axis=(0, 0, 1), plain=True); a.spin([(0, .36), (.001, 0)], 12, at=(0, y0, z0-.3), axis=(0, 0, -1), plain=True)
    for x in (-.4, .4): a.box((x, 2.72, .2), (.06, .28, .5), plain=True)
    a.rod((0, y0, z0), (0, y0, z0+.72), .035, 'steel', 8); a.spin([(0, .11), (.05, .13), (.1, .11)], 12, 'dark', (0, y0, z0+.68), (0, 0, 1), plain=True); a.spin([(0, .11), (.001, 0)], 12, 'dark', (0, y0, z0+.78), (0, 0, 1), plain=True); a.spin([(0, .11), (.001, 0)], 12, 'dark', (0, y0, z0+.68), (0, 0, -1), plain=True)
    a.rod((-.15, y0+.06, z0+.82), (.15, y0-.06, z0+.82), .016, 'steel', 5); a.rod((0, y0, z0+.78), (0, y0, z0+.83), .02, 'steel', 5)          # the whisk: a dipole that spins off centre
    for x in (-.8, .8): a.rod((x, y0, z0+.12), (x*.92, y0, z0+.62), .025, 'steel', 5); a.rod((x*.92, y0-.48, z0+.62), (x*.92, y0+.48, z0+.62), .022, 'steel', 5)                      # aerials that ask the aircraft who it is
    p.put(a, 'Mirror', pit); p.hull('MirrorHull', [q(R_, t) for t in range(0, 360, 30)]+[q(R_, t, .1) for t in range(0, 360, 30)]+[(x, y0+y, z0-.25) for x in (-.35, .35) for y in (-.3, .3)], pit)

def scr584(p):
    """The van of the photo (technical manual, figure 22): semi-trailer with a raised front, both doors open, standing on its jacks, the dish on the roof. +z is the raised front end, where the lorry goes."""
    b = p.new(); X, top, low, rear, front = 1.22, 3.15, 1.1, -2.97, 2.97
    arch = [(.45, low), (.62, 1.27), (.85, 1.42), (1.15, 1.51), (1.5, 1.55)]    # the floor steps up to the front
    for x in (-X, X):
        o = V((x, 0, 0))
        if x < 0: b.face([U(x, low, rear), U(x, top, rear), U(x, top, .45), U(x, low, .45)], 'olive', o)
        else:                                                               # doorway on the right-hand side
            for z0, z1, y1 in ((rear, -1.62, top), (-.46, .45, top)): b.face([U(x, low, z0), U(x, y1, z0), U(x, y1, z1), U(x, low, z1)], 'olive', o)
            b.face([U(x, 3.0, -1.62), U(x, top, -1.62), U(x, top, -.46), U(x, 3.0, -.46)], 'olive', o)
        for (za, ya), (zb, yb) in zip(arch, arch[1:]): b.face([U(x, ya, za), U(x, top, za), U(x, top, zb), U(x, yb, zb)], 'olive', o, True)
        b.face([U(x, 1.55, 1.5), U(x, top, 1.5), U(x, top, front), U(x, 1.55, front)], 'olive', o)
        s = 1 if x > 0 else -1; b.star((x+s*.012, 2.6, 2.35), .27, s)
        for z0, z1 in ((rear, -1.66), (-.42, front)) if x > 0 else ((rear, front),): b.box((x+s*.01, 2.16, (z0+z1)/2), (.03, .045, z1-z0), plain=True)
        b.box((x+s*.02, low+.02, (rear+.45)/2) if x < 0 else (x+.02, low+.02, -.0), (.05, .07, .45-rear) if x < 0 else (.05, .07, .9), plain=True); b.box((x+s*.02, 1.56, (1.5+front)/2), (.05, .07, front-1.5), plain=True)
        for (za, ya), (zb, yb) in zip(arch, arch[1:]): b.rod((x+s*.01, ya, za), (x+s*.01, yb, zb), .04, seg=4, ends=False)
    b.face([U(x, y, rear) for x, y in ((-X, low), (X, low), (X, top), (-X, top))], 'olive', U(0, 0, -1)); b.face([U(x, y, front) for x, y in ((-X, 1.55), (X, 1.55), (X, top), (-X, top))], 'olive', U(0, 0, 1))
    b.face([U(x, top, z) for x, z in ((-X, rear), (X, rear), (X, front), (-X, front))], 'olive', U(0, 1, 0)); b.face([U(x, low, z) for x, z in ((-X, rear), (X, rear), (X, .45), (-X, .45))], 'olive', U(0, -1, 0), True); b.face([U(x, 1.55, z) for x, z in ((-X, 1.5), (X, 1.5), (X, front), (-X, front))], 'olive', U(0, -1, 0), True)
    for (za, ya), (zb, yb) in zip(arch, arch[1:]): b.face([U(-X, ya, za), U(X, ya, za), U(X, yb, zb), U(-X, yb, zb)], 'olive', U(0, -1, .6), True)
    for x in (-X, X): b.box((x, top, 0), (.1, .08, front-rear+.1), plain=True)          # rain gutter round the roof
    for z in (rear, front): b.box((0, top, z), (2*X+.1, .08, .1), plain=True)
    b.prism([(.95*math.cos(math.radians(22.5+45*i)), -.2+.95*math.sin(math.radians(22.5+45*i))) for i in range(8)], top, top+.05, axis='y')                         # the lift that carried the dish down into the van
    for x in (-.62, .62): b.box((x, 2.72, front+.09), (.42, .5, .18)); b.box((x, 2.72, front+.185), (.32, .38, .02), 'dark', plain=True)                      # air ducts at the front
    for x in (-.6, .6): b.box((x, 2.1, rear-.015), (1.1, 1.7, .04)); b.rod((x*.15, 1.7, rear-.05), (x*.15, 2.4, rear-.05), .015, 'steel')                                      # rear doors
    d, z0, z1 = .75, -1.62, -.46                                            # the open doorway, a dark recess with racks of sets in it
    for q, n in (([(X, low), (X-d, low), (X-d, 3.0), (X, 3.0)], z0), ([(X, low), (X-d, low), (X-d, 3.0), (X, 3.0)], z1)): b.face([U(x, y, n) for x, y in q], 'dark', U(0, 0, 1 if n == z0 else -1), True)
    b.face([U(X-d, low, z0), U(X-d, 3.0, z0), U(X-d, 3.0, z1), U(X-d, low, z1)], 'dark', U(1, 0, 0), True); b.face([U(X, 3.0, z0), U(X-d, 3.0, z0), U(X-d, 3.0, z1), U(X, 3.0, z1)], 'dark', U(0, -1, 0), True); b.face([U(X, low+.01, z0), U(X-d, low+.01, z0), U(X-d, low+.01, z1), U(X, low+.01, z1)], 'wood', U(0, 1, 0), True)
    for z in (-1.32, -.76): b.box((X-d+.12, 2.0, z), (.22, 1.7, .48), 'grey'); [b.spin([(0, .07), (.001, 0)], 10, 'white', (X-d+.235, y, z), (1, 0, 0), plain=True) for y in (2.45, 2.1)]
    for z, a in ((z0, 1), (z1, -1)): e = .56; b.box((X+.03+e/2*.94, 2.04, z-a*.1), (e, 1.9, .045), 'olive', RZ(-a*20))                                                       # the two leaves, swung out
    for x in (-.93, .93):                                                   # one axle with twin wheels, under the rear
        for k in (-.15, .15): b.wheel((x+k, .5, -2.38), .5, .25)
    b.rod((-.9, .5, -2.38), (.9, .5, -2.38), .07, 'steel', 6); b.box((0, 1.0, -1.2), (1.5, .2, 3.4), plain=True)
    for x in (-.6, .6): b.rod((x, .55, -2.38), (x, 1.0, -2.0), .05, 'steel'); b.rod((x, .55, -2.38), (x, 1.0, -2.75), .05, 'steel')
    for x in (-1.08, 1.08):                                                 # jacks
        for z, y in ((-1.72, low), (1.62, 1.55)): b.rod((x, y, z), (x, .05, z), .055, seg=6); b.spin([(0, .19), (.05, .18), (.1, .07)], 10, at=(x, 0, z), plain=True); b.rod((x, .35, z), (x*.7, y, z+(.6 if z < 0 else -.45)), .03, 'steel')
    for x in (-1, 1):                                                       # slanting stays from the roof to the ground
        for z in (-2.9, .12): b.rod((x*(X+.05), 3.05, z), (x*2.0, .04, z-.15), .03, 'steel', 6); b.spin([(0, .12), (.04, .05)], 8, 'steel', (x*2.0, 0, z-.15), plain=True)
    for z in (-1.25, -.83): b.rod((X+.08, 1.08, z), (X+.5, .14, z), .025, 'wood')
    for i in range(4): f = .15+.24*i; b.box((X+.08+.42*f, 1.08-.94*f, -1.04), (.14, .025, .42), 'wood', plain=True)
    b.box((X+.65, .07, -1.04), (.8, .09, 1.3), 'wood', plain=True)          # duckboard at the foot of the ladder
    c = p.new(); c.spin([(top+.05, .52), (top+.12, .5), (top+.2, .45), (top+.62, .3), (top+.62, 0)], 16, at=(0, 0, -.2)); c.spin([(0, .13), (.02, .13), (.02, 0)], 12, 'steel', (.375, top+.38, -.2), (.93, .33, 0), plain=True)
    p.put(b, 'Core'); p.put(c, 'Pedestal'); p.block('VanHull', (-X, low, rear), (X, top, .45)); p.block('FrontHull', (-X, 1.55, .4), (X, top, front)); p.hull('PedestalHull', [(x*r, y, -.2+z*r) for y, r in ((top, .52), (top+.6, .32)) for x in (-1, 1) for z in (-1, 1)]); p.block('AxleHull', (-1.15, .15, -2.85), (1.15, 1.0, -1.9)); p.feet([(x, z) for x in (-1.08, 1.08) for z in (-1.72, 1.62)], .36)
    y, z = 4.2, -.2; yaw = p.pivot('yawTransform', (0, top+.62, z), p.pivot('sweepTransform', (0, top+.62, z))); m = p.new()     # fork on the pedestal
    m.spin([(top+.62, .34), (top+.7, .34), (top+.7, 0)], 16, at=(0, 0, z), plain=True); m.box((0, top+.76, z), (.62, .14, .4))
    for x in (-.28, .28): m.box((x, y-.16, z), (.07, .55, .3)); m.spin([(-.05, .17), (.05, .17), (.05, 0)], 14, at=(x*1.12, y, z), axis=(1 if x > 0 else -1, 0, 0), plain=True)
    p.put(m, 'Fork', yaw); p.block('ForkHull', (-.33, top+.64, z-.2), (.33, y+.1, z+.2), yaw)
    pit = p.pivot('pitchTransform', (0, y, z), yaw); a = p.new(); f = z+.34; R_, dep = .914, .27; a.pierced((0, y, f), R_, dep)
    a.box((0, y, z+.02), (.42, .34, .5)); a.spin([(0, .3), (.1, .17), (.16, .17)], 14, at=(0, y, f+.02), axis=(0, 0, -1), plain=True)                          # gearbox and the boss that holds the dish
    a.spin([(0, .19), (.3, .19), (.33, .14), (.33, 0)], 14, at=(0, y, z-.2), axis=(0, 0, -1), plain=True); a.box((.12, y-.12, z-.62), (.2, .2, .22), plain=True)      # motor that spins the aerial, behind
    a.spin([(0, .1), (.17, .1), (.17, 0)], 12, 'dark', (0, y, f), (0, 0, 1), plain=True); a.rod((0, y, f+.17), (0, y, f+.42), .022, 'steel', 6); a.spin([(.4, .03), (.47, .055), (.56, .06), (.56, 0)], 10, 'dark', (0, y, f), (0, 0, 1), plain=True)
    for t in range(4): t = math.radians(45+90*t); a.rod((.16*math.cos(t), y+.16*math.sin(t), z+.2), (.6*math.cos(t), y+.6*math.sin(t), f+dep*(.6/R_)**2-.01), .022, 'steel', ends=False)
    p.put(a, 'Mirror', pit); p.hull('MirrorHull', [(R_*math.cos(math.radians(t)), y+R_*math.sin(math.radians(t)), f+dep) for t in range(0, 360, 30)]+[(x, y+k, z-.5) for x in (-.18, .18) for k in (-.15, .15)], pit)

def cap(m, r, h, band=None): m.spin([(0, r), (h*.45, r*.88), (h*.8, r*.55), (h, 0)], 16, band, plain=True)
def sn2(p):
    b = p.new(); cap(b, .32, .2); p.hull('CapHull', ring(12, .32, 0)+ring(12, .18, .16))
    X, Z = .70, .64                                                         # two upright frames beside the nose, each with a boom at its top and foot
    for x in (-1, 1):
        b.rod((x*X, .42, -Z), (x*X, .42, Z), .03, seg=6)
        for z in (-.22, .5): b.rod((x*.2, .08, z*.3), (x*.42, .22, z), .028, seg=6, ends=False); b.rod((x*.42, .22, z), (x*X, .42, z), .028, seg=6, ends=False)
        b.rod((x*.42, .22, -.22), (x*X, .42, -.52), .022, seg=6, ends=False)
        for z in (-Z, Z):                                                   # eight elements: a dipole at the front of each boom, its reflector at the back
            b.rod((x*X, .38, z), (x*X, 1.05, z), .035, 'dark', 8)
            for y, h in ((1.0, .58), (.45, .62)): e = x*(X+.05); b.rod((e, y, z-h), (e, y, z+h), .012, 'steel', 5); b.rod((e, y, z-.09), (e, y, z+.09), .022, 'dark', 6)
        p.block('FrameHull'+'ab'[x > 0], (min(x*X, x*(X+.06)), .38, -Z-.6), (max(x*X, x*(X+.06)), 1.05, Z+.6))
    p.put(b, 'Core')
def arrow(m, y, half, sweep, x0=0, r=.011):
    for k in (-1, 1): m.rod((x0, y, 0), (x0+k*half*math.cos(math.radians(sweep)), y-half*math.sin(math.radians(sweep)), 0), r, 'steel', 5)
def ai4(p):
    b = p.new(); cap(b, .11, .1, 'black'); b.rod((0, .05, 0), (0, .74, 0), .021, 'black', 8, r2=.014); arrow(b, .34, .375, 38); arrow(b, .72, .33, 38); b.spin([(-.03, 0), (-.03, .034), (.03, .034), (.03, 0)], 8, 'black', (0, .34, 0), plain=True)
    p.put(b, 'Core'); p.hull('CapHull', ring(8, .11, 0)+ring(8, .06, .09)); p.block('AerialHull', (-.29, .08, -.03), (.29, .75, .03))
def ai4_rx(p):
    b = p.new(); b.prism([(-.022, -.07), (.022, -.07), (.022, .07), (-.022, .07)], 0, .3, 'black', axis='y'); b.rod((0, .3, 0), (0, .62, 0), .013, 'black', 6); b.rod((-.36, .3, 0), (.36, .3, 0), .011, 'steel', 5); b.rod((-.32, .61, 0), (.32, .61, 0), .011, 'steel', 5); b.box((0, .3, 0), (.1, .05, .05), 'dark', plain=True)
    p.put(b, 'Core'); p.block('AerialHull', (-.36, 0, -.05), (.36, .63, .05))
def gneis(p):
    b = p.new(); cap(b, .16, .13)
    for x in (-1, 1):
        b.rod((x*.08, .05, 0), (x*.3, .34, 0), .02, seg=6); b.rod((x*.3, .34, 0), (x*.3, .72, 0), .016, seg=6)
        for y, h in ((.34, .36), (.7, .32)): b.rod((x*.3, y, -h), (x*.3, y, h), .011, 'steel', 5)
        p.block('ArmHull'+'ab'[x > 0], (x*.3-.03, .3, -.36), (x*.3+.03, .73, .36))
    b.rod((-.3, .34, 0), (.3, .34, 0), .013, 'steel', 5); p.put(b, 'Core'); p.hull('CapHull', ring(8, .16, 0)+ring(8, .08, .12))

# ---------------------------------------------------------------- nose radars: a dish that swings under a radome, which comes off as a look
def nose(p, outline, paint, dish, depth, y, box, feed=.16, collar=.07):
    """outline = [(y, r)] of the radome from its rear edge to its tip."""
    r = outline[0][1]; b = p.new(); b.spin([(0, r), (collar, r)], 28, 'white'); b.spin([(collar, r), (collar, 0)], 28, 'steel', plain=True); b.spin([(0, r), (0, 0)], 28, 'dark', inside=False, plain=True)
    b.spin([(collar, r*.62), (collar+.09, r*.55), (collar+.09, 0)], 16, 'steel', plain=True)
    for x, z, w, d, h in box: b.box((x, collar+h/2, z), (w, h, d), 'black')
    yy = y-.12; b.rod((0, collar, .1), (0, yy, .1), .085, 'steel', 10); b.rod((0, yy-.02, dish*.55), (0, yy-.02, -.02), .06, 'black', 8)
    for x in (-.5, .5): b.rod((x*r*.9, collar, -.1), (x*.12, yy, .06), .022, 'steel')
    p.put(b, 'Core'); p.hull('CollarHull', ring(16, r, 0)+ring(16, r, collar)); p.block('SetHull', (-r*.45, collar, -r*.45), (r*.45, y+.1, r*.45))
    f = p.pivot('scanFrame', (0, yy, 0), None, 90); s = empty('scanRotation', (0, 0, 0), 0, f); d = p.new(); d.dish((0, y, 0), (0, 1, 0), dish, depth, 'black'); d.rod((0, y-.1, 0), (0, y+.04, 0), .05, 'steel', 8); d.rod((0, y, 0), (0, y+feed, 0), .02, 'steel', 6)
    d.spin([(0, 0), (-.001, .055), (.03, .055), (.03, 0)], 8, 'white', (0, y+feed, 0), plain=True); d.box((0, y-.07, 0), (dish*.9, .05, .05), 'steel', plain=True); p.put(d, 'Dish', s)
    c = p.new(); c.spin([(max(h, collar), q) for h, q in outline], 28, paint, skin=True); p.put(c, 'Radome'); o = bpy.data.objects['Radome']; bpy.context.view_layer.update()
    k = [outline[0], outline[len(outline)//3], outline[2*len(outline)//3], outline[-2], outline[-1]]; hull(o, 'RadomeHull', [U(*q) for h, w in k for q in (ring(16, w, h) if w > 0 else [(0, h, 0)])], 0)
ogive = lambda r, L, n=9, p=.5, y0=.07: [(y0+(L-y0)*t, r*(1-t**(1/p))**p) for t in [math.sin(math.pi/2*i/n) for i in range(n+1)]]
def scr720(p): nose(p, ogive(.625, 1.15, p=.55), 'olive', .368, .11, .52, ((-.32, .12, .2, .34, .26), (.32, .12, .2, .34, .26), (0, .38, .4, .16, .2)))
def berlin(p): nose(p, ogive(.475, .95, p=.55), 'sky', .35, .1, .42, ((-.24, .12, .14, .26, .18), (.24, .12, .14, .26, .18)))
def ai17(p): nose(p, ogive(.55, 1.5, p=.72), 'black', .356, .12, .55, ((-.28, .12, .18, .3, .28), (.28, .12, .18, .3, .28)))
def e4(p): nose(p, ogive(.40, .80, p=.62), 'black', .229, .08, .36, ((-.2, .1, .12, .24, .16), (.2, .1, .12, .24, .16)))
def izumrud(p):
    b = p.new(); L = .95; out = [(0, .625), (.3, .59), (.6, .54), (.85, .49), (.93, .465), (.955, .44)]; b.spin(out, 28, 'white', skin=True); b.spin([(.955, .44), (.93, .415), (.8, .40), (.3, .42)], 28, 'white', skin=True); b.spin([(.3, .42), (.3, 0)], 28, 'dark', plain=True); b.spin([(0, .625), (0, 0)], 28, 'dark', plain=True)
    b.prism([(.3, -.415), (.3, .415), (.78, .405), (.84, 0), (.78, -.405)], -.03, .03, 'white', axis='x')                      # splitter in the duct
    b.spin([(.3, .15), (.6, .185), (.86, .185), (.97, .16), (1.05, .10), (1.08, 0)], 16, 'grey', plain=True, rep=1)                          # tracking dish inside the splitter's nose
    c = Mesh(0); ell = lambda i, j: U(.25*math.cos(j)*math.sin(i), .74+.34*math.cos(i), -.485-.125*math.sin(j)*math.sin(i)+.10*(.34*math.cos(i)))     # search aerial: the lump on the upper lip
    N, K = 8, 16; b_ = lambda i, j: ell(math.pi*i/N, 2*math.pi*j/K); y0 = ROW['grey']+76
    for i in range(N):
        for j in range(K):
            q = [b_(i, j), b_(i+1, j), b_(i+1, j+1), b_(i, j+1)]; uv = [((j+a)/K, 1-(y0+20*(i+e)/N)/S2) for a, e in ((0, 0), (0, 1), (1, 1), (1, 0))]
            if i == 0: q.pop(3); uv.pop(3)
            if i == N-1: q.pop(2); uv.pop(2)
            w = (q[1]-q[0]).cross(q[2]-q[0]); o = sum(q, V((0, 0, 0)))/len(q)-ell(math.pi/2, 0).lerp(ell(math.pi/2, math.pi), .5)
            if w.dot(o) < 0: q, uv = q[::-1], uv[::-1]
            b.quad(q, uv)
    p.put(b, 'Core'); p.hull('NoseHull', [q for h, r in (out[0], out[1], out[3], out[5]) for q in ring(16, r, h)]); e = empty('Intake', U(0, .955, 0), 0, p.root)

# Figures. kg = whole part. see = km at which a fighter-sized target (10 m2 in BDArmory) is just seen; sure = km inside which everything is seen; near = blind closer than this; lock = the same for following one target, None if the real set could not.
G, A = 'ground', 'air'
RADARS = dict(
    wurzburg=dict(build=wurzburg, balance=(.75, .1), tint='grey', kind=G, title='FuMG 62 D "Würzburg" Radar', short='Würzburg D', kg=1500, cost=700, see=29, sure=12, near=.3, lock=25, rwr=0, sweep=24, drain=1.5, clutter=.1, turret=(24, 16, -2, 85), show=True, spins=True,
        text='The Luftwaffe\'s radar for its anti-aircraft guns, and the first that could tell a gunner where to aim. Its operator sits behind the 3 m dish and turns the whole set to follow the aircraft. It was also meant to guide the Wasserfall, which needs it, or another radar that can lock, in the game.',
        tags='fumg 62 fumg62 fuse 62 fuse62 wuerzburg wurzburg flak luftwaffe german germany gun laying fire control tracking wasserfall ground', note='3 m dish, 5.0 by 3 m, 560 MHz, 29 km (Wikipedia, radartutorial.eu). Shape: figure in the German handbook and a side view of a scale model, scaled by the dish. Lock range and weight: est.'),
    scr584=dict(build=scr584, balance=(1.0, -.12), tint='olive', kind=G, title='SCR-584 Radar', short='SCR-584', kg=9070, cost=1200, see=64, sure=22, near=.5, lock=29, rwr=0, sweep=30, drain=3, clutter=.12, turret=(35, 25, -9.8, 88), show=True, spins=True,
        text='The American gun-laying radar of 1944, and the best of the war: it searched the sky by itself and then followed one aircraft without anyone touching it. In Kent it aimed the guns that shot down the V-1s. After the war it tracked missiles, and it can guide the Lark.',
        tags='scr-584 scr584 k-78 k78 mpg army usa american gun laying fire control tracking flak anti aircraft lark v-1 ground', note='19.5 by 8 ft K-78 van, 10 short tons, 6 ft dish, searches 64 km, tracks 29 km, elevation -9.8 to +88.9 degrees, 5 turns a minute (Wikipedia, radartutorial.eu). Shape: photo in its technical manual and one of the dish. The depth of the dish and everything inside the doors: est.'),
    fansong=dict(build=fansong, balance=(1.2, .2), tint='sov', kind=G, title='SNR-75 "Fan Song" Radar', short='Fan Song', kg=11000, cost=1900, see=60, sure=25, near=1.5, lock=55, rwr=0, sweep=60, drain=4, clutter=.12, turret=(20, 20, -5, 80), show=True,
        text='Guides the SA-75 missile, which can\'t fly without it. Two crossed troughs fan their beams over the sky, one across and one up and down, and the dish at the end radios the steering orders. The whole cabin turns towards the aircraft it has locked.',
        tags='snr-75 snr75 rsna sa-75 sa75 dvina s-75 sa-2 guideline sam missile guidance soviet russian ussr ground', note='Size: photo (SNR-75 at a show, scaled by its door and wheels; the two dishes on top belong to the later E model and are left out). Range: about 60 km for the first model. Weight: est.'),
    freya=dict(build=freya, balance=(0.9, .3), tint='grey', kind=G, title='FuMG 80 "Freya" Radar', short='Freya', kg=5000, cost=750, see=120, sure=40, near=2, lock=None, rwr=5, sweep=36, drain=1.5, clutter=.05, show=False,
        text='The Luftwaffe\'s first warning radar. The cabin turns with the big frame aerial on its mast. It tells you that something is coming and from where, but not how high.', tags='fumg 80 fumg80 freya-lz luftwaffe german germany early warning ground', note='Size: photo of the Freya-LZ, scaled by the cabin. Range 120 km: KoI wishlist. Weight: est.'),
    scr270=dict(build=scr270, balance=(1.0, .3), tint='olive', kind=G, title='SCR-270 Radar', short='SCR-270', kg=8200, cost=900, see=180, sure=60, near=3, lock=None, rwr=5, sweep=6, drain=3, clutter=.05, show=False,
        text='The set that saw the raid on Pearl Harbor coming, and was told not to worry about it. Its tower folds down on the trailer in real life; here it stays up, so plan your parking.', tags='scr-270 scr270 scr-271 pearl harbor opana american usa us army early warning ground', note='Tower 55 ft on an 8 ft turntable, 36 half-wave dipoles at 106 MHz (ed-thelen.org/SCR-270B). Seen at 110 miles: US Radar, Operational Characteristics, 1943. Weight of the aerial trailer: est.'),
    chl=dict(build=chl, balance=(1.3, .3), tint='raf', kind=G, title='Chain Home Low Radar', short='Chain Home Low', kg=9000, cost=850, see=80, sure=30, near=1.5, lock=None, rwr=5, sweep=20, drain=2.5, clutter=.2, show=False,
        text='Chain Home looked over the heads of low flyers, so Britain built these to catch them. Four stacked rows of aerials turn on a timber gantry. In the first ones a crew member turned them by pedaling.', tags='chl chain home low ames type 2 british britain raf early warning ground', note='Five bays of four stacked dipoles at 200 MHz, turning at up to 3.33 rpm (radarpages.co.uk). Gantry: photo on the same page. Range 80 km and weight: est.'),
    redut=dict(build=redut, balance=(0.9, -0.2), tint='sov', kind=G, title='RUS-2 "Redut" Radar', short='RUS-2 Redut', kg=5200, cost=700, see=110, sure=35, near=2, lock=None, rwr=5, sweep=30, drain=2, clutter=.05, show=False,
        text='A radar on the back of a lorry. The hut turns together with the seven-element aerial on its roof, and so does the operator inside, who is not paid enough for this.', tags='rus-2 rus2 redut redoubt gaz-aaa soviet russian ussr truck lorry early warning ground', note='Seven-element Yagi at 75 to 83 MHz turning with the hut on a GAZ-AAA (radartutorial.eu). Lorry, hut and weight: est.'),
    sn2=dict(build=sn2, tint='grey', kind=A, title='FuG 220 "Lichtenstein" SN-2 Radar', short='FuG 220 SN-2', kg=70, cost=420, see=6, sure=2.5, near=.4, lock=None, sweep=120, drain=.6, clutter=.02, az='120', el='100', surface=True, show=True,
        text='Night fighter crews called these the stag\'s antlers. They cost about 50 km/h of speed and see bombers in the dark at 6 km. Goes on the tip of the nose.', tags='fug 220 fug220 lichtenstein sn-2 sn2 antlers hirschgeweih german germany luftwaffe night fighter bf110 ju88 he219', note='Frames, booms and eight elements: photo of a Bf 110 G-4 in 1945, scaled by the width of its nose. Weight: est.'),
    ai4=dict(build=ai4, tint='raf', kind=A, title='AI Mk IV Radar', short='AI Mk IV', kg=95, cost=380, see=5.5, sure=2, near=.13, lock=None, sweep=140, drain=.5, clutter=.02, az='140', el='100', surface=True, show=True,
        text='The first radar that let one aircraft find another at night. This is the arrowhead aerial on the nose, and it does all the work. The receiving aerials for the wings are a separate part, for looks. America built it as the SCR-540.', tags='ai mk iv mk4 mark 4 scr-540 scr540 british britain raf american beaufighter blenheim p-70 havoc night fighter', note='200 MHz quarter-wave rods (wave). Weight 210 lb, 70 degrees to either side, 300 ft at the nearest: SCR-540, US Radar, Operational Characteristics, 1943.'),
    ai4_rx=dict(build=ai4_rx, tint='raf', kind=None, title='AI Mk IV Wing Aerial', short='', kg=3, cost=20, surface=True,
        text='Receiving aerial that goes with the AI Mk IV. One on the front edge of each wing finds left and right, one above and one below a wing finds up and down. Only for looks: the radar works without it.', tags='ai mk iv mk4 mark 4 scr-540 aerial antenna dipole british raf beaufighter wing', note='200 MHz half-wave dipole (wave).'),
    gneis=dict(build=gneis, tint='sov', kind=A, title='Gneis-2 Radar', short='Gneis-2', kg=125, cost=360, see=3.5, sure=1.5, near=.3, lock=None, sweep=120, drain=.5, clutter=.02, az='120', el='90', surface=True, show=True,
        text='The first Soviet airborne radar. A few Pe-2 bombers carried it on their noses around Stalingrad, hunting the transports that fed the encircled army.', tags='gneiss-2 gneis2 gneiss2 soviet russian ussr pe-2 pe2 night fighter', note='200 MHz half-wave dipoles (wave), 3.5 km (Wikipedia). THE LAYOUT OF THE AERIAL IS A GUESS: no photo found. Weight: est.'),
    scr720=dict(build=scr720, tint='olive', kind=A, title='SCR-720 Radar', short='SCR-720', kg=212, cost=700, see=15, sure=6, near=.1, lock=None, sweep=240, drain=1.1, clutter=.06, az='150', el='-20,50', size=1, show=True,
        text='The dish in the nose of the P-61 Black Widow. The RAF liked it so much that it flew it for ten years as the AI Mk X.', tags='scr-720 scr720 ai mk x mk10 mark 10 american usa british raf p-61 p61 black widow mosquito night fighter dish nose cone radome', note='29 in dish and bulkhead: photo of a P-61. Set 412 lb: US Radar, Operational Characteristics, 1943; radome 25 kg est.'),
    berlin=dict(build=berlin, tint='grey', kind=A, title='FuG 240 "Berlin" Radar', short='FuG 240 Berlin', kg=180, cost=650, see=9, sure=4, near=.5, lock=None, sweep=220, drain=1, clutter=.06, az='110', el='60', size=1, show=True,
        text='Germany\'s answer to the Allied dish radars, copied from one that fell out of the sky near Rotterdam. The nose is plywood, so keep it away from termites. Only a few flew before the war ended.', tags='fug 240 fug240 berlin german germany luftwaffe ju88 night fighter dish nose cone plywood radome', note='0.70 m dish, 55 degrees to either side, 0.5 to 9 km (Wikipedia). Nose shape and weight: est.'),
    izumrud=dict(build=izumrud, tint='grey', kind=A, title='RP-1 "Izumrud" Radar Nose', short='RP-1 Izumrud', kg=240, cost=950, see=12, sure=5, near=.3, lock=4, sweep=180, drain=1.2, clutter=.06, az='120', el='-14,26', size=1, show=True, intake=True,
        text='Two radars in one air intake: the bulge on the upper lip searches, the cone in the middle locks on and follows. Made to fit a MiG-17 without spoiling its air supply. Mostly.', tags='rp-1 rp1 izumrud scan odd soviet russian ussr mig-17 mig17 mig-17pf fighter intake nose', note='LAYOUT OF THE MIG-17PF FROM MEMORY, sizes est. until a drawing is found. Set about 120 kg, nose shell 120 kg: est.'),
    ai17=dict(build=ai17, tint='raf', kind=A, title='AI Mk 17 Radar', short='AI Mk 17', kg=230, cost=1100, see=37, sure=15, near=.3, lock=25, sweep=200, drain=1.6, clutter=.08, az='140', el='-30,50', size=1, show=True,
        text='The night radar of the Gloster Javelin. It sees a target as big as a Javelin at 37 km, which is not hard, because the Javelin was called the Flying Flat Iron for a reason.', tags='ai mk 17 ai17 ai.17 mark 17 british britain raf gloster javelin night fighter dish nose cone radome', note='Sees a Javelin at 37 km (Wikipedia). Dish 28 in, radome shape, angles and weight: est.'),
    e4=dict(build=e4, tint='olive', kind=A, title='Hughes E-4 Radar', short='Hughes E-4', kg=190, cost=1200, see=48, sure=18, near=.3, lock=28, sweep=200, drain=1.8, clutter=.08, az='134', el='-30,60', size=0, show=True,
        text='The brain of the F-86D Sabre Dog. It finds the bomber, locks on, and tells the pilot where to steer. All the pilot has to do is hold the trigger and trust a few hundred vacuum tubes.', tags='hughes e-4 e4 an/apg-37 apg37 apg-37 american usa f-86d f86d sabre dog interceptor dish nose cone radome', note='Radome: photo of an F-86D, scaled by its length of 12.27 m. Dish 18 in, range about 30 miles, lock range, angles and weight: est.'))

LIFT = 1                                                                    # m; see raised()
def raised():
    """The .cfg lines that put a ground part's origin LIFT metres above its feet. The .mu itself stands on y = 0.
    KSP blows up a craft that is off the ground while its first part's origin is lower than the terrain. With the origin at the feet a hair is enough:
    Physics Range Extender lifts distant ground craft for a moment after a quickload, and the Wasserfall's stand was destroyed that way ("crashed through terrain" in KSP.log)."""
    return f"""		// the feet are {LIFT} m below the part's origin: with the origin on the ground KSP can destroy the part after a quickload
		position = 0.0, -{LIFT:.1f}, 0.0
"""
def alone(drain):
    """Modules that let a part on the ground work by itself; drain = what its radar uses."""
    return f"""	// Stands alone: its own control, radio, generator and weapon manager. A BDArmory radar finds nothing on a craft without a weapon manager.
	// No reaction wheel on purpose: nothing may push it over.
	MODULE
	{{
		name = ModuleCommand
		minimumCrew = 0
		RESOURCE
		{{
			name = ElectricCharge
			rate = 0.05
		}}
	}}
	MODULE
	{{
		name = ModuleDataTransmitter
		antennaType = INTERNAL
		packetInterval = 1.0
		packetSize = 2
		packetResourceCost = 12.0
		requiredResource = ElectricCharge
		antennaPower = 500000
		optimumRange = 2500
		packetFloor = .1
		packetCeiling = 5
	}}
	MODULE
	{{
		name = ModuleGenerator
		isAlwaysActive = true
		OUTPUT_RESOURCE
		{{
			name = ElectricCharge
			rate = {drain*1.25+1:g}
		}}
	}}
	MODULE
	{{
		name = MissileFire
	}}
	MODULE
	{{
		name = RadarWarningReceiver
	}}
	MODULE
	{{
		name = ModuleWingCommander
	}}
	RESOURCE
	{{
		name = ElectricCharge
		amount = {max(drain, 1)*120:g}
		maxAmount = {max(drain, 1)*120:g}
	}}
"""

def config(name, r, out):
    air = r['kind'] == A; srf = r.get('surface'); look = r['build'] in (scr720, berlin, ai17, e4); low = f'{-LIFT if r["kind"] == G else 0:.1f}'; n = 'node_stack_bottom = 0.0, %s, 0.0, 0.0, -1.0, 0.0, %d' % (low, r.get('size', 0) if air else 2); curve = lambda far, sure, first: '\n'.join(f'\t\t\tkey = {k:g} {c:g}' for k, c in ((r['near'], first), (sure, first*2 if first else 0), (sure+(far-sure)*.5, 4+first), (far, 10+first*2)))
    module = '' if not r['kind'] else f"""	MODULE
	{{
		name = ModuleRadar
		radarName = {r['short']}
		// what a radar warning receiver calls it: 0 = missile site, 1 = fighter, 5 = ground warning radar
		rwrThreatType = {1 if air else r['rwr']}
{'' if 'turret' in r or srf or name == 'izumrud' else f"		rotationTransformName = {'scanRotation' if air else 'rotationTransform'}"+chr(10)}{'		turretID = 0'+chr(10) if 'turret' in r else ''}		resourceDrain = {r['drain']}
		omnidirectional = {str(not air).lower()}
{f"		directionalFieldOfView = {r['az']}{chr(10)}		elevationFOV = {r['el']}{chr(10)}" if air else ''}		// degrees a second
		scanRotationSpeed = {r['sweep']}
		showDirectionWhileScan = {str(r['show']).lower()}
		canScan = true
		canLock = {str(bool(r['lock'])).lower()}
		maxLocks = 1
		canTrackWhileScan = {str('turret' in r).lower()}
		canReceiveRadarData = {str(not air).lower()}
		// how much of a target near the ground is left in the clutter: 0 = nothing
		radarGroundClutterFactor = {r['clutter']}
		// km, smallest target in m2 that is seen there; nothing is seen closer than the first or farther than the last
		radarDetectionCurve
		{{
{curve(r['see'], r['sure'], 0)}
		}}
"""+(f"""		radarLockTrackCurve
		{{
{curve(r['lock'], r['lock']*.4, 1)}
		}}
""" if r['lock'] else '')+'	}\n'
    if 'turret' in r: a, b, c, d = r['turret']; module += f"""	// turns the cabin and tilts the aerials towards the locked target
	MODULE
	{{
		name = ModuleTurret
		turretID = 0
		pitchTransformName = pitchTransform
		yawTransformName = yawTransform
		pitchSpeedDPS = {b}
		yawSpeedDPS = {a}
		minPitch = {c}
		maxPitch = {d}
		yawRange = 360
		smoothRotation = true
		smoothMultiplier = 5
	}}
"""
    if r.get('spins'): module += f"""	// turns the aerial round while the radar searches, together with the line on its screen, and stops when it locks a target
	MODULE
	{{
		name = KerbachRadarSweep
		sweepTransformName = sweepTransform
		// degrees a second
		speed = {r['sweep']}
	}}
"""
    if look: module += """	MODULE
	{
		name = ModulePartVariants
		baseVariant = Covered
		useMultipleDragCubes = false
		VARIANT
		{
			name = Covered
			displayName = Snoot
			primaryColor = %s
			secondaryColor = #dedfe1
			GAMEOBJECTS
			{
				Radome = true
			}
		}
		VARIANT
		{
			name = Bare
			displayName = Bare
			primaryColor = #262728
			secondaryColor = #868888
			GAMEOBJECTS
			{
				Radome = false
			}
		}
	}
""" % dict(scr720='#56563a', berlin='#929ea0').get(name, '#262728')
    if r.get('intake'): module += """	MODULE
	{
		name = ModuleResourceIntake
		resourceName = IntakeAir
		checkForOxygen = true
		area = 0.006
		intakeSpeed = 15
		intakeTransformName = Intake
	}
	RESOURCE
	{
		name = IntakeAir
		amount = 1.0
		maxAmount = 1.0
	}
"""
    if r['kind'] == G: module += alone(r['drain'])
    use = '' if not r['kind'] else ' It looks forward from the nose.' if air else ' It looks all the way round. Put it on the ground by itself: it has its own generator, battery, controls, radio and weapon manager. Don\'t add a second weapon manager.'
    size = lambda k: 'size%d' % k
    open(f'{out}/radar_{name}.cfg', 'w').write(tagged(f"""// Written by toolkit/radars.py: change it there. Needs BDArmory Plus and Module Manager; skipped without them.
// {r['note']}
PART:NEEDS[BDArmory]
{{
	name = kerbachRadar_{name}
	module = Part
	author = Kerbach Engineering
	MODEL
	{{
		model = KerbachEngineering/Radars/radar_{name}
{raised() if r['kind'] == G else ''}	}}
	rescaleFactor = 1
{f'	node_attach = 0.0, {low}, 0.0, 0.0, -1.0, 0.0, 1'+chr(10) if srf or not air else ''}{'	'+n+chr(10) if r['kind'] else ''}	attachRules = {'1,1' if srf or not air else '1,0'},1,{'0,0' if srf else '1,0' if air else '1,1'}
	TechRequired = precisionEngineering
	entryCost = {r['cost']*4}
	cost = {r['cost']}
	category = none
	bdacategory = Radars
	subcategory = 0
	bulkheadProfiles = {'srf' if srf else size(r['size']) if air else 'srf, size2'}
	title = {r['title'].replace('"', '')}
	manufacturer = Kerbach Engineering
	description = {r['text']}{use}
	tags = {r['tags']} radar antenna aerial kerbach
	mass = {r['kg']/1000:g}
{'	vesselType = Base'+chr(10)+'	// balance point, low down where the heavy parts of the real one are (est.)'+chr(10)+'	CoMOffset = 0, %g, %g' % (round(r['balance'][0]-LIFT, 3), r['balance'][1])+chr(10) if r['kind'] == G else ''}	dragModelType = default
	maximum_drag = 0.2
	minimum_drag = 0.2
	angularDrag = 1
	crashTolerance = {10 if air else 12}
	breakingForce = {400 if r['kg'] < 1000 else 2000}
	breakingTorque = {400 if r['kg'] < 1000 else 2000}
	maxTemp = 2000
{module}}}
"""))

def paint(out):
    rng = np.random.default_rng(7); im = Image.new('RGB', (S, S2), (90, 90, 90)); D = ImageDraw.Draw(im); H = Image.new('L', (S, S2), 0); h = ImageDraw.Draw(H); dim = lambda c, k: tuple(min(255, int(v*k)) for v in c)
    for n, c in COLOURS.items():
        y = ROW[n]; D.rectangle((0, y, S, y+99), fill=c)
        for x in range(0, S, 256):                                          # one panel every 256 px, wraps round
            D.line((x, y, x, y+72), fill=dim(c, .62)); D.line((x+1, y, x+1, y+72), fill=dim(c, 1.2)); h.line((x, y, x, y+72), fill=150, width=5)
            for k in range(8): D.point([(x+6, y+8+k*8), (x+250, y+8+k*8)], fill=dim(c, .6)); D.point([(x+6, y+7+k*8), (x+250, y+7+k*8)], fill=dim(c, 1.25))
        for k in range(8, S, 16): D.point([(k, y+7), (k, y+66)], fill=dim(c, .6)); D.point([(k, y+6), (k, y+65)], fill=dim(c, 1.25))
        h.rectangle((0, y, S, y+3), fill=110); h.rectangle((0, y+68, S, y+72), fill=130)
    for n, y in SKIN.items():                                               # rear edge at the bottom of the row, tip at its top
        c = COLOURS[n]; D.rectangle((0, y, S, y+255), fill=c); e = y+243
        D.line((0, e, S, e), fill=dim(c, .6)); D.line((0, e+1, S, e+1), fill=dim(c, 1.25)); h.line((0, e, S, e), fill=140, width=5)
        for k in range(8, S, 16): D.point((k, e+6), fill=dim(c, .5)); D.point((k, e+5), fill=dim(c, 1.3))
        if n == 'white':
            for i, k in enumerate((e-70, e-150)): D.line((0, k, S, k), fill=dim(c, .7)); h.line((0, k, S, k), fill=110, width=5); [D.point((x, k+4), fill=dim(c, .6)) for x in range(8, S, 16)]
            for k, t, u in ((0, 0, 1), (341, 0, 1), (682, 0, 1), (128, 1, 2), (512, 1, 2), (896, 1, 2)): D.line((k, e-(0, 70)[t], k, e-(0, 70, 150)[u]), fill=dim(c, .7)); h.line((k, e-(0, 70)[t], k, e-(0, 70, 150)[u]), fill=110, width=5)
    a = np.asarray(im, 'f4'); z = np.asarray(H.filter(ImageFilter.GaussianBlur(2)), 'f4')/255; f = lambda n, t=S: (lambda q: (q-q.mean())/q.std())(np.asarray(Image.fromarray((rng.random((n*t//S, n))*255).astype('u1')).resize((S, t), Image.BICUBIC), 'f4'))
    k = np.ones((S2, 1), 'f4')                                              # plain strips are stretched over whole discs, and a radome's tip is pinched: hardly any grain there
    for y in ROW.values(): k[y+73:y+100] = .15
    for y in SKIN.values(): k[y:y+256, 0] = np.linspace(.05, .8, 256)
    a = a*(1+k*(.05*f(20, S2)+.035*f(160, S2)+.02*f(1024, S2)))[..., None]*(1-.4*z)[..., None]; Image.fromarray(a.clip(0, 255).astype('u1')).save(f'{out}/{SOLID}.png')
    Q = 4; al = Image.new('L', (S*Q, S*Q), 0); d = ImageDraw.Draw(al); line = lambda *p, w: d.line([v*Q for v in p], fill=255, width=round(w*Q)); rgb = np.zeros((S, S, 3), 'f4')
    for n, y in NATION.items():
        c = COLOURS['wood' if n == 'raf' else n]; rgb[y:y+256] = COLOURS['steel' if n == 'raf' else n]; t, k, w = CUTS['truss']; t += y
        for e in (t+4, t+k-5): line(0, e, S, e, w=9)
        for x in range(0, S, w): line(x, t+4, x+w/2, t+k-5, w=6); line(x+w/2, t+k-5, x+w, t+4, w=6)
        t, k, _ = CUTS['mesh']; t += y
        for e in np.arange(t+2, t+k, 15.5): line(0, e, S, e, w=3.4)
        for x in range(0, S+1, 16): line(x, t, x, t+k-1, w=3.4)
        t, k, w = CUTS['rail']; t += y
        for e in (t+2, t+k/2): line(0, e, S, e, w=3.5)
        for x in range(0, S+1, w): line(x, t, x, t+k-1, w=4)
    al = np.asarray(al.resize((S, S), Image.BOX)); rgb *= (1+.06*f(200))[..., None]; Image.fromarray(np.dstack([rgb.clip(0, 255), al]).astype('u1'), 'RGBA').save(f'{out}/{CUT}.png')

if __name__ == '__main__':
    out = os.path.abspath(sys.argv[1]); os.makedirs(out, exist_ok=True); names = sys.argv[2:] or list(RADARS)
    if len(names) > 1:                                                      # the add-on starts only once, so every radar gets a fresh Python
        paint(out); sys.exit(any([subprocess.run([sys.executable, __file__, out, n]).returncode for n in names]))
    n = names[0]; r = RADARS[n]; p = Part(n, r['tint']); r['build'](p); p.save(out, n); config(n, r, out)
