"""Renders designed turrets without KSP. Usage: python turret_preview.py DUMP.json OUT.jpg [WIDTH HEIGHT COLUMNS]     (DUMP.json from: guns.sh MANAGED DUMP.json turrets "DESIGN" ...)
LABELS: a line for each design. AIM="yaw,pitch;yaw,pitch;...": how each one aims. VIEW=side, top, front, back or usual. MAN=1: a stand-in for the gunner. SKIN: Olive, Bare ... FAST=1: few samples."""
import sys, os, json, math
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE+'/../../../showcase')
import kit, bpy
from mathutils import Matrix as M, Vector as V
from PIL import Image, ImageDraw, ImageFont
D = json.load(open(sys.argv[1])); W, H, C = (int(x) for x in (sys.argv[3:6] or (900, 620, 2))); P = kit.PARTS; way = {'side': (0, -1, .05), 'top': (-.02, 0, 1), 'front': (-1, 0, .1), 'back': (1, -.35, .35)}.get(os.environ.get('VIEW'), (-1, -.75, .5))
names = [l for l in os.environ.get('LABELS', '').split('\n') if l]; aims = [tuple(float(x) for x in a.split(',')) for a in os.environ.get('AIM', '').split(';') if a]; skin = os.environ.get('SKIN'); pics = []
TO = M(((0, 0, -1, 0), (1, 0, 0, 0), (0, 1, 0, 0), (0, 0, 0, 1)))     # the turret's axes (right, up, ahead) to the scene's (rear, right, up): a mirror image, so faces turn over
def head(at):
    m = kit.bpy.data.materials.new('kerbal'); m.use_nodes = True; m.node_tree.nodes['Principled BSDF'].inputs[0].default_value = (.25, .42, .10, 1); s = m.copy(); s.node_tree.nodes['Principled BSDF'].inputs[0].default_value = (.30, .24, .15, 1)
    for o, r, k in (((0, .02, -.10), (.15, .235, .155), m), ((0, -.33, -.10), (.14, .20, .13), s)):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=20); b = bpy.context.object; b.data.transform(at@M.Translation(o)@M.Diagonal((*r, 1))); b.data.flip_normals(); b.data.materials.append(k); bpy.ops.object.shade_smooth()
for i, j in enumerate(D):
    kit.start(W, H, 40); yaw, pitch = aims[i] if i < len(aims) else (20, 15)
    guns = kit.painted('kerbach_guns', P+'/kerbach_guns.png', P+'/kerbach_guns_NRM.png'); f = P+'/kerbach_domes'; domes = kit.painted('domes', *((f+'.png', f+'_NRM.png') if not skin else (kit.skinned(P, 'kerbach_domes', skin)[0], f+'_NRM.png', kit.skinned(P, 'kerbach_domes', skin)[1]))); pane = kit.painted('pane', P+'/kerbach_cockpit_glass.png', clear='glass')
    turn = M.Rotation(math.radians(yaw), 4, 'Y'); tilt = M.Translation(j['pivot'])@M.Rotation(math.radians(-pitch), 4, 'X'); up = M.Rotation(math.radians(-90), 4, 'X') if j['sideways'] else M.Identity(4)
    for part, (q, mat, own) in enumerate(zip(j['parts'], (domes, domes, pane, guns), (0, j['tilts'], j['tilts'], 1))):
        T = TO@up@(M.Identity(4) if part == 0 and j['sideways'] else turn)@(tilt if own else M.Identity(4)); N = T.to_3x3()
        if q['t']: kit.mesh('x', [T@V(v) for v in q['v']], [N@V(n) for n in q['n']], q['uv'], [(a, c, b) for a, b, c in q['t']], mat)
    if j['crew'] and os.environ.get('MAN'): head(TO@turn@(tilt if j['tilts'] else M.Identity(4))@M.Translation(j['eyes']))
    box = [o for o in bpy.data.objects if o.type == 'MESH']; kit.floor(0 if not j['sideways'] else -.3); S = kit.S; S.render.film_transparent = False; S.view_settings.exposure = float(os.environ.get('LIGHT', '-.55'))
    for d, p in (((-.6, -.6, .8), 2.6), ((-.3, .9, .4), 1.0), ((.9, -.4, .3), .8)): kit.sun(d, p)
    kit.camera(None, way, 85, box); S.render.filepath = f'{kit.TMP}/{len(pics)}.png'; bpy.ops.render.render(write_still=True); pics.append(Image.open(S.render.filepath).convert('RGB').resize((W, H)))
sheet = Image.new('RGB', (W*C, H*math.ceil(len(pics)/C)), (40, 44, 40)); g = ImageDraw.Draw(sheet); f = ImageFont.truetype(HERE+'/../../../RacingSansOne-Regular.ttf', H//16)
for i, p in enumerate(pics):
    x, y = i % C*W, i//C*H; sheet.paste(p, (x, y))
    if i < len(names): g.text((x+16, y+10), names[i], (250, 250, 240), f, stroke_width=2, stroke_fill=(20, 22, 20))
sheet.save(sys.argv[2], quality=90)
