"""Mark 13 aircraft torpedo with the ring tail of the Mod 6. Usage: python torpedo.py OUTDIR   writes mark13.mu and mark13.cfg.
Measured off photo NH 82842 (13 ft 9 in long, 22.4 in across). x = metres behind the nose, r from the axis, a = degrees (90 = top).
BDArmory's missiles point along Unity +Z with +Y up, which is Blender +Y and +Z. Picture: torpedo_sheet.py."""
from jetkit import *
W, H = 2048, 1024
RECT = dict(body=(12, 12, 1960, 880), ring=(12, 912, 880, 96), fin=(912, 912, 180, 96), blade=(1112, 912, 180, 96), bronze=(1312, 912, 90, 96), steel=(1422, 912, 90, 96))
R, CG, TAIL, SEG = .2845, 1.95, 3.95, 14                # half the diameter; origin and centre of mass; end of the hull skin
HULL = [(0, 0), (.03, .105), (.10, .185), (.22, .252), (.38, R), (2.82, R), (3.15, .245), (3.55, .165), (TAIL, .070)]
SPLIT = 210                                             # the picture's edge runs along the lower left side
def at(n, u, v): x, y, w, h = RECT[n]; return (x+u*w)/W, 1-(y+v*h)/H
def P(x, r, a): a = math.radians(a); return V((r*math.cos(a), CG-x, r*math.sin(a)))

class T(Mesh):
    def __init__(s): super().__init__(0)
    def face(s, pts, uvs, out):
        n = (pts[1]-pts[0]).cross(pts[2]-pts[0]); s.quad(*((pts, uvs) if n.dot(out) > 0 else (pts[::-1], uvs[::-1])))
    def spin(s, prof, seg, uv, sign=1):
        for (x0, r0), (x1, r1) in zip(prof, prof[1:]):
            for j in range(seg):
                a0, a1 = SPLIT+360*j/seg, SPLIT+360*(j+1)/seg; q = [(x0, r0, a0, j), (x1, r1, a0, j), (x1, r1, a1, j+1), (x0, r0, a1, j+1)]
                if r0 < 1e-6: q.pop(3)
                elif r1 < 1e-6: q.pop(2)
                m = math.radians((a0+a1)/2); s.face([P(*c[:3]) for c in q], [uv(c[0], c[3]/seg) for c in q], sign*V((math.cos(m), .9*(1 if r1 > r0 and x1-x0 < .2 else 0), math.sin(m))))
    def sheet(s, pts, uvs):
        """Thin plate seen from both sides. The sides stand 4 mm apart: faces that share their corners are merged into one."""
        n = (pts[1]-pts[0]).cross(pts[2]-pts[0]).normalized()*.002; s.quad([p+n for p in pts], uvs); s.quad([p-n for p in pts[::-1]], uvs[::-1])

def propeller(x, r_hub, hand, name, mat, root, tip=False):
    s = T(); s.spin([(x-(.035 if tip else .10), r_hub+.004), (x+(.040 if tip else .025), r_hub)]+[(x+.065, 0)]*tip, 8, lambda x_, v: at('bronze', .5+(x_-x)*4, v)); w = math.radians(38)*hand
    for k in range(4):
        a = 90*k+(0 if hand > 0 else 45); q = []; c = math.radians(a); side = V((-math.sin(c), 0, math.cos(c)))
        for r, half in ((r_hub*.8, .034), (.200, .060)): d = side*math.cos(w)*half+V((0, math.sin(w)*half, 0)); q += [P(x, r, a)-d, P(x, r, a)+d]
        s.sheet([q[0], q[1], q[3], q[2]], [at('blade', u, v) for u, v in ((0, .1), (0, .9), (1, .9), (1, .1))])
    return s.obj(name, mat, root)

def build(out):
    root, mat = start('mark13'); mat.name = 'kerbach_torpedo'
    for i in mat.mumatprop.texture.properties: i.tex = i.tex.replace('kerbach', 'kerbach_torpedo')
    s = T(); s.spin(HULL, SEG, lambda x, v: at('body', x/TAIL, v))
    ring = lambda x, v: at('ring', (v*2) % 1 if v < 1 else 1, (x-3.57)/.45)
    for prof, sign in (([(3.57, .270), (3.61, R), (4.02, R)], 1), ([(3.57, .270), (4.02, R-.008)], -1)):
        s.spin(prof, SEG, lambda x, v: at('ring', v, (x-3.57)/.45), sign)
    for a in (0, 90, 180, 270): s.sheet([P(3.40, .190, a), P(3.60, .274, a), P(3.96, .278, a), P(3.96, .060, a)], [at('fin', *q) for q in ((0, .9), (.36, .05), (1, .05), (1, .95))])
    e = [(-.02, -.022), (.05, -.022), (.05, .022), (-.02, .022)]                 # towing eye on the nose
    s.sheet([V((0, CG+y, z)) for y, z in e], [at('steel', .5+y*4, .5+z*4) for y, z in e]); s.sheet([V((z, CG+y, 0)) for y, z in e], [at('steel', .5+y*4, .5+z*4) for y, z in e])
    n = [len(o.data.polygons) for o in (s.obj('Torpedo', mat, root), propeller(4.065, .060, 1, 'Prop1', mat, root), propeller(4.125, .048, -1, 'Prop2', mat, root, True))]; print('triangles', n, sum(n)); assert sum(n) <= 420
    hull(root, 'Hull', [P(x, r, 36*j) for x, r in ((.02, .09), (.10, .185), (.22, .252), (.38, R), (4.02, R), (4.17, .04)) for j in range(10)], 0)
    empty('exhaustTransform', (0, CG-4.19, 0), 0, root).rotation_euler = (0, 0, math.pi)
    bpy.context.view_layer.update(); bpy.context.view_layer.objects.active = root; print(bpy.ops.export_object.ksp_mu(filepath=out+'/mark13.mu'))

if __name__ == '__main__':
    import shutil
    build(sys.argv[1]); shutil.copy(os.path.dirname(os.path.abspath(__file__))+'/mark13.cfg', sys.argv[1])
