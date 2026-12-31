"""Renders designed turrets without KSP. Usage: python turret_preview.py DUMP.json OUT.jpg [WIDTH HEIGHT COLUMNS]     (DUMP.json from: guns.sh MANAGED DUMP.json turrets "DESIGN" ...)
LABELS: a line for each design. AIM="yaw,pitch;yaw,pitch;...": how each one aims. VIEW=side, top, front, back, out (faces a ring on a side), under or usual. MAN=1: a stand-in for the gunner. A ring's design may say on:belly, or on:side lean:0 to 359 (where the aircraft's top is); UP=1 then turns the picture so that he is upright. SKIN: Olive, Bare ... FAST=1: few samples."""
import sys, os, json, math
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE+'/../../../showcase')
import kit, bpy
from mathutils import Matrix as M, Vector as V, Quaternion
from PIL import Image, ImageDraw, ImageFont
D = json.load(open(sys.argv[1])); W, H, C = (int(x) for x in (sys.argv[3:6] or (900, 620, 2))); P = kit.PARTS; way = {'side': (0, -1, .05), 'top': (-.02, 0, 1), 'front': (-1, 0, .1), 'back': (1, -.35, .35), 'out': (1, -.9, .15), 'under': (-1, -.75, -.25)}.get(os.environ.get('VIEW'), (-1, -.75, .5))
names = [l for l in os.environ.get('LABELS', '').split('\n') if l]; aims = [tuple(float(x) for x in a.split(',')) for a in os.environ.get('AIM', '').split(';') if a]; skin = os.environ.get('SKIN'); pics = []
TO = M(((0, 0, -1, 0), (1, 0, 0, 0), (0, 1, 0, 0), (0, 0, 0, 1)))     # the turret's axes (right, up, ahead) to the scene's (rear, right, up): a mirror image, so faces turn over
UP0 = TO.copy()
def head(at):
    m = kit.bpy.data.materials.new('kerbal'); m.use_nodes = True; m.node_tree.nodes['Principled BSDF'].inputs[0].default_value = (.25, .42, .10, 1); s = m.copy(); s.node_tree.nodes['Principled BSDF'].inputs[0].default_value = (.30, .24, .15, 1)
    w = m.copy(); w.node_tree.nodes['Principled BSDF'].inputs[0].default_value = (.9, .9, .9, 1); b = m.copy(); b.node_tree.nodes['Principled BSDF'].inputs[0].default_value = (.01, .01, .01, 1); eye = [((x*.055, .03, .028), (.05, .06, .035), w) for x in (-1, 1)]+[((x*.05, .03, .054), (.017, .02, .015), b) for x in (-1, 1)]
    for o, r, k in (*eye, ((0, .02, -.10), (.15, .235, .155), m), ((0, -.33, -.10), (.125, .16, .11), s), *(((x*.07, -.44, .03), (.055, .06, .16), s) for x in (-1, 1)), *(((x*.07, -.50, .17), (.05, .07, .07), s) for x in (-1, 1)), *(((x*.15, -.27, .02), (.04, .05, .15), s) for x in (-1, 1))):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=20); q = bpy.context.object; q.data.transform(at@M.Translation(o)@M.Diagonal((*r, 1))); q.data.flip_normals(); q.data.materials.append(k); bpy.ops.object.shade_smooth()
def aircraft(kind, ring):
    """ON=fuselage or wing: a closed skin under the turret, as a part in the game is, and a plain fairing from the ring down to it."""
    m = bpy.data.materials.new('skin'); m.use_nodes = True; q = m.node_tree.nodes['Principled BSDF'].inputs; q[0].default_value = (.30, .33, .36, 1); q['Roughness'].default_value = .45; q['Metallic'].default_value = .3; v, f = [], []; n = 48
    if kind == 'wing': span = 2.6; shape = [(-1.3+2.6*(.5-.5*math.cos(math.pi*k/24)), 1) for k in range(25)]; thick = lambda x: .19*5*.42*2.6*(.2969*math.sqrt(max(0, x))-.126*x-.3516*x*x+.2843*x**3-.1036*x**4); top = max(thick(k/50) for k in range(50)); out = [(1.0-2.6*k/40, thick(k/40)-top) for k in range(41)]+[(1.0-2.6*k/40, -.4*thick(k/40)-top) for k in range(39, 0, -1)]; rows = [[(x, y, z) for z, y in out] for x in (-span, span)]
    else: r = .85; rows = [[(r*math.sin(2*math.pi*k/n), r*math.cos(2*math.pi*k/n)-r, z) for k in range(n)] for z in (-2.2, 1.6)]
    c = len(rows[0]); v = [TO@V(p) for row in rows for p in row]; f = [(k, (k+1) % c, c+(k+1) % c, c+k) for k in range(c)]+[tuple(range(c)), tuple(range(c, 2*c))]; w = [TO@V((ring*math.sin(2*math.pi*k/n), y, ring*math.cos(2*math.pi*k/n))) for y in (-.01, -.6) for k in range(n)]; g = [(k, (k+1) % n, n+(k+1) % n, n+k) for k in range(n)]
    for name, a, b in (('aircraft', v, f), ('fairing', w, g)): d = bpy.data.meshes.new(name); d.from_pydata(a, [], b); d.materials.append(m); o = bpy.data.objects.new(name, d); bpy.context.collection.objects.link(o); [setattr(p, 'use_smooth', len(p.vertices) == 4) for p in d.polygons]
for i, j in enumerate(D):
    if os.environ.get('UP'):
        q = UP0@V(Quaternion(j['seat'])@V((0, 1, 0))); TO = (M.Rotation(math.pi, 4, 'X') if q.z < -.9 else q.rotation_difference(V((0, 0, 1))).to_matrix().to_4x4())@UP0
    kit.start(W, H, 40); yaw, pitch = aims[i] if i < len(aims) else (20, 15)
    guns = kit.painted('kerbach_guns', P+'/kerbach_guns.png', P+'/kerbach_guns_NRM.png'); f = P+'/kerbach_domes'; domes = kit.painted('domes', *((f+'.png', f+'_NRM.png') if not skin else (kit.skinned(P, 'kerbach_domes', skin)[0], f+'_NRM.png', kit.skinned(P, 'kerbach_domes', skin)[1]))); pane = kit.painted('pane', P+'/kerbach_cockpit_glass.png', clear='glass')
    turn = M.Rotation(math.radians(yaw), 4, 'Y'); tilt = M.Translation(j['pivot'])@M.Rotation(math.radians(-pitch), 4, 'X'); up = M.Rotation(math.radians(-90), 4, 'X') if j['sideways'] else M.Identity(4)
    for part, (q, mat, own) in enumerate(zip(j['parts'], (domes, domes, pane, guns), (0, j['tilts'], j['tilts'], 1))):
        T = TO@up@(M.Identity(4) if part == 0 and j['sideways'] or part == 1 and j['stands'] else turn)@(tilt if own else M.Identity(4)); N = T.to_3x3()
        if q['t']: kit.mesh('x', [T@V(v) for v in q['v']], [N@V(n) for n in q['n']], q['uv'], [(a, c, b) for a, b, c in q['t'] if len({a, b, c}) == 3], mat)
    if j['crew'] and os.environ.get('MAN'): head(TO@(M.Identity(4) if j['stands'] else turn)@(tilt if j['tilts'] else M.Identity(4))@M.Translation(j['eyes'])@Quaternion(j['seat']).to_matrix().to_4x4()); any(j['mate']) and head(TO@turn@(tilt if j['tilts'] else M.Identity(4))@M.Translation(j['mate']))
    box = [o for o in bpy.data.objects if o.type == 'MESH']; on = os.environ.get('ON', '').split(';'); on = on[i] if i < len(on) else ''
    if on: aircraft(on, max(math.hypot(q[0], q[2]) for q in j['parts'][0]['v'] if q[1] < .02)-.004)
    if not os.environ.get('UP'): kit.floor(-1.75 if on == 'fuselage' else -.9 if on else 0 if not j['sideways'] else -.3)
    S = kit.S; S.render.film_transparent = False; S.view_settings.exposure = float(os.environ.get('LIGHT', '-.55'))
    for d, p in (((-.6, -.6, .8), 2.6), ((-.3, .9, .4), 1.0), ((.9, -.4, .3), .8)): kit.sun(d, p)
    kit.camera(None, way, 85, box); S.render.filepath = f'{kit.TMP}/{len(pics)}.png'; bpy.ops.render.render(write_still=True); pics.append(Image.open(S.render.filepath).convert('RGB').resize((W, H)))
sheet = Image.new('RGB', (W*C, H*math.ceil(len(pics)/C)), (40, 44, 40)); g = ImageDraw.Draw(sheet); f = ImageFont.truetype(HERE+'/../../../RacingSansOne-Regular.ttf', H//16)
for i, p in enumerate(pics):
    x, y = i % C*W, i//C*H; sheet.paste(p, (x, y))
    if i < len(names): g.text((x+16, y+10), names[i], (250, 250, 240), f, stroke_width=2, stroke_fill=(20, 22, 20))
sheet.save(sys.argv[2], quality=90)
