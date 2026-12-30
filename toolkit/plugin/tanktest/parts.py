"""The models of the tank trial's three plain parts: python parts.py OUTDIR   (box, hull and track .mu and one white picture)
Axes as in KSP: nose +y, right +x, roof -z. The first mesh is the whole shape, because BDArmory takes a part's size from it."""
import math, os, sys
from PIL import Image
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
import yj93_mufile as mu
OUT = sys.argv[1]

def flat(faces):
    """faces: lists of corners, clockwise seen from outside (Unity)."""
    m = dict(verts=[], normals=[], uv=[], tris=[])
    for f in faces:
        a, b, c = f[:3]; u = [b[i] - a[i] for i in range(3)]; v = [c[i] - a[i] for i in range(3)]
        n = [u[1]*v[2]-u[2]*v[1], u[2]*v[0]-u[0]*v[2], u[0]*v[1]-u[1]*v[0]]; l = math.sqrt(sum(x*x for x in n)); s = len(m['verts'])
        m['verts'] += f; m['normals'] += [[x/l for x in n]] * len(f); m['uv'] += [[.5, .5]] * len(f)
        m['tris'] += [[s, s+i, s+i+1] for i in range(1, len(f)-1)]
    return m

def prism(outline, half):
    """outline: (y, z) corners round the part; drawn from -half to +half in x. Faces are turned outward here."""
    faces = [[[-half, y, z] for y, z in outline], [[half, y, z] for y, z in outline]]
    for (y, z), (Y, Z) in zip(outline, outline[1:] + outline[:1]): faces.append([[-half, y, z], [half, y, z], [half, Y, Z], [-half, Y, Z]])
    done = []
    for f in faces:
        n = flat([f])['normals'][0]; mid = [sum(p[i] for p in f) / len(f) for i in range(3)]
        done.append(f if sum(a*b for a, b in zip(n, mid)) > 0 else f[::-1])
    return done

def material(name, color): return dict(name=name, shader='KSP/Diffuse', props=[('_Color', 0, (*color, 1)), ('_MainTex', 4, 0)])

def write(name, shapes, colors, solid):
    children = [dict(name=n, mesh=m, materials=[k]) for n, m, k in shapes]
    children.append(dict(name='Hull', collider=dict(verts=solid['verts'], tris=solid['tris'])))
    mu.write(f'{OUT}/{name}.mu', name, dict(name=name, children=children), [material(f'kerbach_test{i}', c) for i, c in enumerate(colors)], [('kerbach_test_white', 0)])
    r = mu.R(open(f'{OUT}/{name}.mu', 'rb').read()); r.i(2); r.s(); back = mu.r_node(r, dict(version=5, materials=[], textures=[]))
    assert len(back['children']) == len(children); print(name, sum(len(m['tris']) for _, m, _ in shapes), 'triangles')

Image.new('RGB', (8, 8), (255, 255, 255)).save(f'{OUT}/kerbach_test_white.png')
box = lambda x, y, z: prism([(-y, -z), (y, -z), (y, z), (-y, z)], x)
# the armor box: 2 m each way, a plate of its own color on each side: front red, rear blue, right green, left yellow, top white, bottom black
inner = flat(box(.98, .98, .98)); plates = box(1, 1, 1); order = [(0, 1, 0), (0, -1, 0), (1, 0, 0), (-1, 0, 0), (0, 0, -1), (0, 0, 1)]
shapes = [('Body', inner, 6)]
for i, way in enumerate(order):
    f = next(f for f in plates if sum(a*b for a, b in zip(flat([f])['normals'][0], way)) > .9)
    shapes.append((('Front', 'Rear', 'Right', 'Left', 'Top', 'Bottom')[i], flat([f]), i))
write('box', shapes, [(.7, .1, .1), (.1, .2, .7), (.1, .5, .15), (.8, .7, .1), (.9, .9, .9), (.08, .08, .08), (.4, .4, .4)], flat(box(1, 1, 1)))
hull = flat(prism([(-2.6, -.5), (2.0, -.5), (2.6, 0), (2.2, .4), (-2.4, .4), (-2.6, .1)], .9)); write('hull', [('Body', hull, 0)], [(.35, .4, .25)], hull)
# the track: alike above and below, because a mirrored one may lie on its back; its lower edge hangs clear of the ground (0.45 m below the middle)
belt = [(-2.5, -.12), (-2.0, -.33), (2.0, -.33), (2.5, -.12), (2.5, .12), (2.0, .33), (-2.0, .33), (-2.5, .12)]
shapes = [('Belt', flat(prism(belt, .22)), 0)]
for i in range(6):
    y = 3.8 * (i / 5 - .5); shapes.append((f'Wheel{i+1}', flat(prism([(y + .3*math.cos(a*math.pi/6), .3*math.sin(a*math.pi/6)) for a in range(12)], .24)), 1))
# drawn down to the ground on both sides: the belt's outer run
for side in (-1, 1): shapes.append((f'Run{side}', flat([[[x, y, z + side*.39] for x, y, z in f] for f in box(.22, 1.95, .05)]), 0))
write('track', shapes, [(.15, .15, .15), (.35, .4, .25)], flat(prism(belt, .22)))
