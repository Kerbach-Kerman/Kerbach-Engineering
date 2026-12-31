"""Renders designed tanks without KSP. Usage: python tank_preview.py DUMP.json OUT.jpg [WIDTH HEIGHT COLUMNS]     (DUMP.json from: tanks.sh MANAGED DUMP.json "DESIGN" ...)
LABELS: a line for each design. VIEW=side, top, front, back, usual, or several with ; between them (one picture each). AIM="yaw,pitch": how the turrets aim. SKIN=olive, green, sand, camo or nothing for white; several with , between them take turns. ONLY=3: that design alone. TOWER=1: the turrets without their tanks."""
import sys, os, json, math, types
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE+'/../../../showcase')
try: import io_object_mu.mu
except ImportError: q = types.ModuleType('io_object_mu'); r = types.ModuleType('io_object_mu.mu'); r.Mu = None; q.mu = r; sys.modules.update({'io_object_mu': q, 'io_object_mu.mu': r})     # nothing here reads a .mu file
import kit, bpy
from mathutils import Matrix as M, Vector as V
from PIL import Image, ImageDraw, ImageFont
D = json.load(open(sys.argv[1])); W, H, C = (int(x) for x in (sys.argv[3:6] or (900, 560, 2))); P = kit.PARTS; WAYS = {'side': (0, -1, .04), 'top': (-.02, 0, 1), 'front': (-1, 0, .1), 'back': (1, -.7, .5), 'usual': (-1, -.9, .42), 'low': (-1, -.75, .12)}
names = [l for l in os.environ.get('LABELS', '').split('\n') if l]; views = os.environ.get('VIEW', 'usual').split(';'); yaw, pitch = (float(x) for x in os.environ.get('AIM', '0,3').split(',')); skins = os.environ.get('SKIN', '').split(','); pics = []; only = os.environ.get('ONLY')
PART = M(((0, -1, 0, 0), (1, 0, 0, 0), (0, 0, -1, 0), (0, 0, 0, 1))); UP = M(((0, 0, -1, 0), (1, 0, 0, 0), (0, 1, 0, 0), (0, 0, 0, 1)))        # a part's axes, and a turret's (right, up, ahead), to the scene's: mirror images, so faces turn over
def put(q, mat, T):
    N = T.to_3x3()
    if q['t']: kit.mesh('x', [T@V(v) for v in q['v']], [N@V(n) for n in q['n']], q['uv'], [(a, c, b) for a, b, c in q['t'] if len({a, b, c}) == 3], mat)
at = lambda p: M.Translation(p)
for i, j in enumerate(D):
    if only and int(only) != i: continue
    kit.start(W, H, int(os.environ.get("SAMPLES", 32))); tex = P+'/kerbach_tank'; coat = lambda c: kit.painted('tank'+str(c), tex+(f'_{skins[i % len(skins)]}' if skins[i % len(skins)] else '')+'.png', tex+('_cast' if c else '')+'_NRM.png', scale=.25); paint, hulls, towers = coat(0), coat(j['cast'][0]), coat(j['cast'][1]); iron = kit.painted('kerbach', P+'/kerbach.png', P+'/kerbach_NRM.png')
    alone = os.environ.get('TOWER'); j['sides'] = [] if alone else j['sides']
    for q, m in zip([] if alone else j['hull'], (hulls, iron)): put(q, m, PART)
    turn = UP@at((j['turret'][0], -j['turret'][2], j['turret'][1]))@M.Rotation(math.radians(0 if j['casemate'] else yaw), 4, 'Y'); tilt = turn@at(j['pivot'])@M.Rotation(math.radians(-pitch), 4, 'X')
    for k, q in enumerate(j['tower']): put(q, iron if k % 2 else paint if k == 4 else towers, tilt if k > 1 else turn)
    for s, k, x in zip(j['sides'], j['tracks'], (1, -1)):
        T = PART@at((k[0]+x*j['half'], k[1], k[2])); put(s['belt'], iron, T); put(s['arms'], iron, T)
        for n, w in enumerate(s['wheels']): [put(q, m, T@at((x*j['half']*.24*(1 if n % 2 else -1) if j['lap'] else 0, w[1], w[2]))) for q, m in zip(s['wheel'], (paint, iron))]
        for a in ('drive', 'idler'): [put(q, m, T@at(s[a+'At'])) for q, m in zip(s[a], (paint, iron))]
        for w in s['rollers']: put(s['roller'], iron, T@at(w))
    box = [o for o in bpy.data.objects if o.type == 'MESH']; kit.floor(-j['turret'][2] if alone else j['tracks'][0][2]*-1-j['rest']); S = kit.S; S.render.film_transparent = False; S.view_settings.exposure = float(os.environ.get('LIGHT', '-.55'))
    for d, p in (((-.6, -.6, .8), 2.6), ((-.3, .9, .4), 1.0), ((.9, -.4, .3), .8)): kit.sun(d, p)
    for v in views: kit.camera(None, WAYS[v], 70, box); S.render.filepath = f'{kit.TMP}/{len(pics)}.png'; bpy.ops.render.render(write_still=True); pics.append((Image.open(S.render.filepath).convert('RGB').resize((W, H)), names[i] if i < len(names) and v == views[0] else ''))
sheet = Image.new('RGB', (W*C, H*math.ceil(len(pics)/C)), (40, 44, 40)); g = ImageDraw.Draw(sheet); f = ImageFont.truetype(HERE+'/../../../RacingSansOne-Regular.ttf', H//14)
for i, (p, t) in enumerate(pics):
    x, y = i % C*W, i//C*H; sheet.paste(p, (x, y)); t and g.text((x+16, y+10), t, (250, 250, 240), f, stroke_width=2, stroke_fill=(20, 22, 20))
sheet.save(sys.argv[2], quality=90)
