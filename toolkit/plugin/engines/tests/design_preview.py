"""Renders designed engines without KSP. Usage: python design_preview.py DUMP.json OUT.jpg [WIDTH HEIGHT COLUMNS]     (DUMP.json from DesignDump.cs)
An entry "part:FILE:LOOK" on its own line of the environment variable BESIDE puts a finished engine first, for comparing. VIEW=rear, side or front (usual). BLUR=1 shows the disc, NOPROP=1 leaves the propeller out."""
import sys, os, json, math
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE+'/../../../showcase')
import kit, bpy
from kit import V, Matrix
from PIL import Image, ImageDraw
D = json.load(open(sys.argv[1])); W, H, C = (int(x) for x in (sys.argv[3:6] or (900, 620, 2))); view = os.environ.get('VIEW', 'front'); blur = 'BLUR' in os.environ
def load(e):
    out = []; P = kit.PARTS
    mats = lambda n: kit.painted('kerbach_radial', P+'/kerbach_radial.png') if n in ('Cylinders', 'Blades', 'Blades2') else kit.painted('blur', P+'/kerbach_radial.png', clear='fade') if n.startswith('Blur') else kit.painted('kerbach', P+'/kerbach.png', P+'/kerbach_NRM.png')
    for n, m in e['meshes'].items():
        if not m['v'] or 'NOPROP' in os.environ and n.startswith(('Bl', 'Hub')) or n.startswith('Blades' if blur else 'Blur'): continue
        q = [kit.ksp(a) for a in m['n']]; out.append(kit.mesh(n, [kit.ksp(a) for a in m['v']], q, m['uv'], [(a, c, b) for a, b, c in m['t']], mats(n)))
    return out
jobs = [(l.split(':')) for l in os.environ.get('BESIDE', '').split('\n') if l]+D; pics = []
for j in jobs:
    kit.start(W, H, 40); S = kit.S; S.render.film_transparent = False
    objs = kit.part('Parts/'+j[1], kit.ENGINE, look=j[2], prop='blur' if blur else 'blades') if isinstance(j, list) else load(j)
    for d, p in (((-.6, -.5, .8), 2.1), ((-.3, .9, .3), .8), ((.9, -.2, .3), .7)): kit.sun(d, p)
    body = [o.matrix_world@v.co for o in objs if not o.name.startswith(('Bl', 'Hub')) for v in o.data.vertices]; every = [o.matrix_world@v.co for o in objs for v in o.data.vertices]
    use = body if 'CLOSE' in os.environ else every; lo, hi = (V([f(v[i] for v in use) for i in range(3)]) for f in (min, max)); mid = (lo+hi)/2; size = (hi-lo).length*(.60 if 'CLOSE' in os.environ else .52)
    way = V({'front': (-1, -.85, .42), 'rear': (1, -.8, .5), 'side': (0, -1, 0), 'nose': (-1, 0, 0), 'below': (-.7, -.6, -.7)}[view]).normalized()
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); S.collection.objects.link(cam); S.camera = cam; cam.data.lens = 85; cam.location = mid+way*size*5.2; cam.rotation_euler = way.to_track_quat('Z', 'Y').to_euler()
    S.render.filepath = f'{kit.TMP}/{len(pics)}.png'; S.render.resolution_x, S.render.resolution_y = W, H; bpy.ops.render.render(write_still=True); pics.append(Image.open(S.render.filepath).convert('RGB'))
sheet = Image.new('RGB', (W*C, H*math.ceil(len(pics)/C)))
for i, p in enumerate(pics): sheet.paste(p, (i % C*W, i//C*H))
sheet.save(sys.argv[2], quality=90)
