"""Renders designed guns without KSP. Usage: python gun_preview.py DUMP.json OUT.jpg [WIDTH HEIGHT COLUMNS]     (DUMP.json from guns.sh)
An entry "part:FILE:LOOK:label" on a line of the environment variable BESIDE puts a finished gun first, for comparing; the lines of LABELS name the designs. VIEW=side, top, front or usual. FAST=1: few samples."""
import sys, os, json, math
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE+'/../../../showcase')
import kit, bpy
from PIL import Image, ImageDraw, ImageFont
D = json.load(open(sys.argv[1])); W, H, C = (int(x) for x in (sys.argv[3:6] or (900, 520, 2))); P = kit.PARTS; way = {'side': (0, -1, .12), 'top': (-.2, -.3, 1), 'front': (-1, -.25, .25)}.get(os.environ.get('VIEW'), (-.75, -1, .55))
ax = lambda p: (p[2], -p[0], p[1])                      # Unity's axes to the scene's, a mirror image: faces turn over
old = [l.split(':') for l in os.environ.get('BESIDE', '').split('\n') if l]; names = [j[3] for j in old]+[l for l in os.environ.get('LABELS', '').split('\n') if l]; pics = []
for j in old+D:
    kit.start(W, H, 32)
    if isinstance(j, list): kit.part('Parts/'+j[1], kit.GUN, look=j[2] or None)
    else: kit.mesh('Gun', [ax(p) for p in j['v']], [ax(p) for p in j['n']], j['uv'], [(a, c, b) for a, b, c in j['t']], kit.painted('kerbach_guns', P+'/kerbach_guns.png', P+'/kerbach_guns_NRM.png'))
    S = kit.S; S.render.film_transparent = False; S.view_settings.exposure = .5
    for d, p in (((-.6, -.6, .8), 2.6), ((-.3, .9, .4), 1.1), ((.9, -.4, .3), .9)): kit.sun(d, p)
    kit.camera(None, way, 85); S.render.filepath = f'{kit.TMP}/{len(pics)}.png'; bpy.ops.render.render(write_still=True); pics.append(Image.open(S.render.filepath).convert('RGB').resize((W, H)))
sheet = Image.new('RGB', (W*C, H*math.ceil(len(pics)/C)), (40, 44, 40)); g = ImageDraw.Draw(sheet); f = ImageFont.truetype(HERE+'/../../../RacingSansOne-Regular.ttf', H//15)
for i, p in enumerate(pics):
    x, y = i % C*W, i//C*H; sheet.paste(p, (x, y))
    if i < len(names): g.text((x+16, y+10), names[i], (250, 250, 240), f, stroke_width=2, stroke_fill=(20, 22, 20))
sheet.save(sys.argv[2], quality=90)
