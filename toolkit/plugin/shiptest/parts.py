"""The model of the plain test ship: python parts.py REPO SHAPE_JSON OUTDIR [330|essex|wide]   (ship.mu, ship330.mu and so on, and one white picture)
SHAPE_JSON comes from tests/run.sh. Axes as in KSP: nose +y, right +x, roof -z; the part's origin is the centre of mass, HullFrame stands on the keel.
The first mesh is the whole hull, because BDArmory takes a part's size from it."""
import json, math, os, sys
from PIL import Image
REPO, SHAPE, OUT = sys.argv[1:4]; SIZE = sys.argv[4] if len(sys.argv) > 4 else ''
sys.path.insert(0, os.path.join(REPO, 'toolkit'))
import yj93_mufile as mu
s = json.load(open(SHAPE)); keel = s['keel']

def flat(verts, tris):
    """Each face by itself, with its own direction: a plain, edged look. Faces come wound outwards."""
    m = dict(verts=[], normals=[], uv=[], tris=[])
    for t in tris:
        a, b, c = (verts[i] for i in t); u = [b[i] - a[i] for i in range(3)]; v = [c[i] - a[i] for i in range(3)]
        n = [u[1]*v[2]-u[2]*v[1], u[2]*v[0]-u[0]*v[2], u[0]*v[1]-u[1]*v[0]]; l = math.sqrt(sum(x*x for x in n))
        if l < 1e-6: continue
        k = len(m['verts']); m['verts'] += [a, b, c]; m['normals'] += [[x/l for x in n]] * 3; m['uv'] += [[.5, .5]] * 3; m['tris'].append([k, k+1, k+2])
    return m

def part(verts): return [[x, y, z + keel] for x, y, z in verts]           # from the keel to the centre of mass

def box(x0, x1, y0, y1, low, high):
    """low, high: metres over the keel."""
    v = [[x, y, -h] for x in (x0, x1) for y in (y0, y1) for h in (low, high)]; quads = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]; mid = [(x0+x1)/2, (y0+y1)/2, -(low+high)/2]; t = []
    for q in quads:
        a, b, c = (v[i] for i in q[:3]); u = [b[i]-a[i] for i in range(3)]; w = [c[i]-a[i] for i in range(3)]; n = [u[1]*w[2]-u[2]*w[1], u[2]*w[0]-u[0]*w[2], u[0]*w[1]-u[1]*w[0]]
        if sum(n[i]*(a[i]-mid[i]) for i in range(3)) < 0: q = q[::-1]
        t += [[q[0], q[1], q[2]], [q[0], q[2], q[3]]]
    return part(v), t

L, B, H, T, D = s['deckLength'], s['deckWidth'], s['deckHeight'], s['deckThick'], s['depth']
a, w = s['length'] / 250, s['beam'] / 28.3      # the hangar and the island grow with the ship
blocks = [('Hangar', box(-11*w, 11*w, -105*a, 100*a, D, H - T), 1), ('FlightDeck', box(-B/2, B/2, -L/2, L/2, H - T, H), 2), ('Island', box(B/2 - 5, B/2, -5*a, 30*a, H, H + 14), 1)]
# a white line down the middle and a red and a green patch, so that a picture shows which way she lies
marks = [('Line', box(-.4, .4, -L/2 + 5, L/2 - 5, H, H + .02), 3), ('Port', box(-B/2, -B/2 + 3, L/2 - 12, L/2 - 2, H, H + .02), 4), ('Starboard', box(B/2 - 3, B/2, L/2 - 12, L/2 - 2, H, H + .02), 5)]
children = [dict(name='Body', mesh=flat(part(s['hull']['verts']), s['hull']['tris']), materials=[0])]
children += [dict(name=n, mesh=flat(*b), materials=[m]) for n, b, m in blocks + marks]
children += [dict(name=f'Solid{i}', collider=dict(verts=part(p['verts']), tris=p['tris'])) for i, p in enumerate(s['solid'])]
children += [dict(name='Solid' + n, collider=dict(verts=b[0], tris=b[1])) for n, b, _ in blocks]
children.append(dict(name='HullFrame', pos=(0, 0, keel)))
colors = [(.30, .33, .37), (.42, .45, .49), (.27, .24, .21), (.9, .9, .9), (.8, .1, .1), (.1, .6, .2)]
os.makedirs(OUT, exist_ok=True); Image.new('RGB', (8, 8), (255, 255, 255)).save(f'{OUT}/kerbach_shiptest_white.png')
mu.write(f'{OUT}/ship{SIZE}.mu', 'ship', dict(name='ship', children=children), [dict(name=f'kerbach_ship{i}', shader='KSP/Diffuse', props=[('_Color', 0, (*c, 1)), ('_MainTex', 4, 0)]) for i, c in enumerate(colors)], [('kerbach_shiptest_white', 0)])
r = mu.R(open(f'{OUT}/ship{SIZE}.mu', 'rb').read()); r.i(2); r.s(); back = mu.r_node(r, dict(version=5, materials=[], textures=[])); assert len(back['children']) == len(children)
print(f'ok     ship{SIZE}.mu:', sum(len(c['mesh']['tris']) for c in children if 'mesh' in c), 'triangles,', sum('collider' in c for c in children), 'collision shapes, at most', max(len(c['collider']['tris']) for c in children if 'collider' in c), 'faces; read back whole')
cfg = open(f'{OUT}/hull{SIZE}.cfg').read(); own = {k: float(cfg.split(f'\t\t{k} = ')[1].split('\n')[0]) for k in ('length', 'beam', 'weight', 'full', 'keel', 'depth', 'draft', 'deck')}; s['deck'] = H
if '\t\tvee = ' in cfg: own['vee'] = float(cfg.split('\t\tvee = ')[1].split('\n')[0])
wrong = {k: (v, s[k]) for k, v in own.items() if abs(v - s[k]) > .001}; assert not wrong, f'hull.cfg and ShipForm.cs differ: {wrong}'
print(f'ok     hull{SIZE}.cfg has the figures of ShipForm.cs')
