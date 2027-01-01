"""Renders designed ships without KSP. Usage: python ship_preview.py DUMP.json OUT.jpg [WIDTH HEIGHT COLUMNS]     (DUMP.json from: ships.sh DUMP.json Essex ...)
COAT="Navy blue" or another paint of the real part (ShipPaint) instead of the stand-in colors; NAME= writes another label.
VIEW=side, top, bow, stern, below, deck, isle (island), close (island from nearer), edge (starboard deck edge), nose (under the front of the deck), foot, ahead, astern, tower, towerback, screws, stem, or several with ; between them. SPAN=330 shows that many metres, for ships at the same scale. SEA=0 leaves the water out. Needs bpy, numpy, pillow. The paint here stands in for the real textures; the guns are crude stand-ins for the gun parts."""
import sys, os, json, math, tempfile
import bpy, numpy as np
from mathutils import Matrix, Vector as V
from PIL import Image, ImageDraw, ImageFont
D = json.load(open(sys.argv[1])); W, H, C = (int(x) for x in (sys.argv[3:6] or (1600, 700, 1))); HERE = os.path.dirname(os.path.abspath(__file__)); TMP = tempfile.mkdtemp()
VIEWS = os.environ.get('VIEW', 'bow').split(';'); SEA = os.environ.get('SEA', '1') != '0'
# where the camera stands: ahead, starboard, up; lens; the part of the ship it looks at (ahead from -1 to 1, half the length it shows; None: all)
WAYS = {'side': ((0, 1, .03), 90, None), 'top': ((-.0001, 0, 1), 90, None), 'bow': ((.8, .75, .30), 50, None), 'stern': ((-.85, -.7, .38), 50, None), 'below': ((-.75, .55, -.35), 50, None), 'deck': ((-.45, .8, .42), 45, (.1, .24)), 'isle': ((.55, .9, .28), 60, (.13, .17)), 'close': ((.55, .9, .28), 60, (.13, .10)), 'edge': ((.35, .9, .3), 55, (.1, .085)), 'nose': ((.95, .5, .12), 50, (.72, .34)), 'foot': ((-.9, .55, -.18), 50, (-.8, .2))}
WAYS.update({'ahead': ((1, .16, .10), 60, None), 'astern': ((-1, .22, .12), 60, None), 'tower': ((.6, .85, .32), 60, (.05, .17)), 'towerback': ((-.65, .8, .32), 60, (.03, .17)), 'screws': ((-.8, .75, .12), 55, (-.9, .2)), 'stem': ((.75, .8, .12), 55, (.85, .3))})      # the last four: close views for small ships

def plates(name, base, seam, size, step, mottle, rng=np.random.default_rng(2)):
    """a tile of so many metres: plates of step metres with darker seams, each a shade of its own"""
    n = 1024; px = n/size; y, x = np.mgrid[0:n, 0:n]/px; a, b = step; r = (y//b).astype(int); c = ((x+(r % 2)*a/2) % size//a).astype(int); k = rng.uniform(1-mottle, 1+mottle, (64, 64))[r % 64, c % 64]
    e = np.minimum(y % b, (x+(r % 2)*a/2) % a); k = np.where(e < 1.6/px, seam, k); im = np.clip(np.array(base)[None, None]*k[..., None]*rng.normal(1, .012, (n, n, 1)), 0, 255).astype('u1'); f = f'{TMP}/{name}.png'; Image.fromarray(im).save(f); return f, size
PAINT = {'bottom': plates('bottom', (112, 44, 36), .86, 24, (6, 2), .05), 'band': plates('band', (34, 36, 38), .9, 24, (6, 2), .04), 'side': plates('side', (118, 127, 134), .88, 24, (6, 2), .035), 'house': plates('house', (128, 137, 144), .9, 12, (3, 2.4), .03),
         'deck': plates('deck', (84, 92, 101), .8, 12, (6, .1875*2), .07), 'dark': plates('dark', (28, 30, 32), .9, 8, (4, 4), .05), 'steel': plates('steel', (92, 98, 104), .9, 12, (3, 3), .04), 'line': plates('line', (222, 222, 212), 1, 8, (4, 4), .03), 'mark': plates('mark', (222, 222, 212), 1, 8, (4, 4), .03), 'wire': plates('wire', (28, 30, 32), .9, 8, (4, 4), .05), 'bronze': plates('bronze', (168, 122, 62), .95, 4, (4, 4), .05)}

# the part's own pictures with the colors of ShipPaint (../../shippart/ShipPart.cs); change both together
COAT = os.environ.get('COAT')
if COAT:
    parts = os.path.join(HERE, '../../../../GameData/KerbachEngineering/Parts/'); side = {'Navy blue': (66, 78, 98), 'Light gray': (176, 182, 186)}.get(COAT, (124, 133, 140)); fixed = {'bottom': (118, 46, 38), 'band': (36, 38, 40), 'dark': (30, 32, 34), 'line': (228, 228, 218), 'mark': (228, 228, 218), 'wire': (30, 32, 34), 'bronze': (176, 130, 68), 'deck': (150, 128, 98) if COAT == 'Light gray' else (88, 96, 106)}
    for k in PAINT:
        size = 12 if k in ('house', 'deck', 'steel') else 24; picture = 'kerbach_ship_deck' if k == 'deck' else 'kerbach_ship_plate'; c = fixed.get(k, [v*{'steel': .78, 'house': 1.06}.get(k, 1) for v in side])
        if COAT == 'Arctic camouflage' and k in ('side', 'house', 'deck', 'steel'): size = 128; picture = 'kerbach_ship_arctic'; c = {'deck': (176, 182, 190), 'steel': (208, 212, 218)}.get(k, (255, 255, 255))
        im = np.asarray(Image.open(f'{parts}{picture}.png').convert('RGB'))*(np.array(c)/255); f = f'{TMP}/coat_{k}.png'; Image.fromarray(np.clip(im, 0, 255).astype('u1')).save(f); PAINT[k] = (f, size)

def paint(name):
    m = bpy.data.materials.get(name)
    if m: return m
    m = bpy.data.materials.new(name); m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links; b = N['Principled BSDF']; f, size = PAINT[name]; i = N.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(f); u, s = N.new('ShaderNodeTexCoord'), N.new('ShaderNodeMapping')
    s.inputs['Scale'].default_value = (1/size, 1/size, 1); L.new(u.outputs['UV'], s.inputs[0]); L.new(s.outputs[0], i.inputs[0]); L.new(i.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .35 if name == 'bronze' else .62; b.inputs['Metallic'].default_value = .8 if name == 'bronze' else 0
    # KSP draws only the front of a face, so here too
    g, x = N.new('ShaderNodeNewGeometry'), N.new('ShaderNodeMixShader'); L.new(g.outputs['Backfacing'], x.inputs[0]); L.new(b.outputs[0], x.inputs[1]); L.new(N.new('ShaderNodeBsdfTransparent').outputs[0], x.inputs[2]); L.new(x.outputs[0], N['Material Output'].inputs[0]); return m

def mesh(name, v, t, mat, n=None, uv=None):
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(p) for p in v], [], [tuple(i) for i in t if len(set(i)) == len(i)]); me.update()
    if uv is not None: u = me.uv_layers.new(); ix = np.fromiter((l.vertex_index for l in me.loops), int, len(me.loops)); u.data.foreach_set('uv', np.asarray(uv, 'f4')[ix].ravel())
    if n is not None: me.validate(); me.shade_smooth(); me.normals_split_custom_set_from_vertices([tuple(q) for q in n])
    me.materials.append(mat); o = bpy.data.objects.new(name, me); S.collection.objects.link(o); return o

# the part's axes (x starboard, y ahead, z down, as a left-handed game has them) to the picture's: x ahead, y to port, z up
way = lambda p: (p[1], -p[0], -p[2])
def box(a, b, M, mat): v = [M@V((x, y, z)) for x in (a[0], b[0]) for y in (a[1], b[1]) for z in (a[2], b[2])]; mesh('gun', v, [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)], mat)
def rod(a, b, r, M, mat, k=10):
    a, b = V(a), V(b); w = (b-a).normalized(); s = w.cross(V((0, 0, 1)) if abs(w.z) < .8 else V((1, 0, 0))).normalized(); u = w.cross(s); v = [M@(q+(s*math.cos(t)+u*math.sin(t))*r) for q in (a, b) for t in (2*math.pi*i/k for i in range(k))]
    mesh('gun', v, [(i, (i+1) % k, k+(i+1) % k, k+i) for i in range(k)]+[tuple(range(k))[::-1], tuple(range(k, 2*k))], mat)
def gun(g, heavy, big):
    M = Matrix.Translation(way(g['at']))@Matrix.Rotation(-math.radians(g['way']), 4, 'Z'); h, k = paint('house'), paint('steel'); q = heavy/127
    if g['kind'] == 'twin': box((-2.4*q, -2.1*q, .3), (2.3*q, 2.1*q, 3*q), M, h); rod((0, 0, 0), (0, 0, .4), 2*q, M, h, 20); [rod((2*q, y*q, 1.9*q), (6*q, y*q, 2.4*q), .13*q, M, k) for y in (-.45, .45)]
    elif g['kind'] == 'single': rod((0, 0, 0), (0, 0, 1.2*q), .9*q, M, h); box((-1*q, -1*q, 1.1*q), (.9*q, 1*q, 2*q), M, k); rod((-1*q, 0, 1.7*q), (4.2*q, 0, 2.3*q), .15*q, M, k)
    elif g['kind'] == 'big': q = big/203; w = [0, 2.1, 3.1, 4.1][g['barrels']]; box((-5*q, -w*q, .4*q), (3.6*q, w*q, 4*q), M, h); [rod((3*q, y*q, 2.4*q), (13.5*q, y*q, 3*q), .24*q, M, k) for y in {1: (0,), 2: (-1, 1), 3: (-1.6, 0, 1.6)}[g['barrels']]]
    else:
        n = g['count']; four = g['kind'] == 'forty'
        for i in range(n):
            y = (i-(n-1)/2)*(2.9 if four else 1.5); rod((0, y, 0), (0, y, .9), .8 if four else .22, M, h)
            if four: box((-.7, y-1, .9), (.5, y+1, 1.5), M, k); [rod((.4, y+e, 1.3), (2.6, y+e, 1.9), .05, M, k, 6) for e in (-.7, -.45, .45, .7)]
            else: rod((-.4, y, 1.1), (1.3, y, 1.5), .05, M, k, 6)

pics = []
for d in D:
    for view in VIEWS:
        bpy.ops.wm.read_factory_settings(use_empty=True); S = bpy.context.scene; r = S.render; r.engine = 'CYCLES'; S.cycles.samples = int(os.environ.get('SAMPLES', 32)); S.cycles.use_denoising = True; S.cycles.max_bounces = 4; S.cycles.transparent_max_bounces = 16; r.resolution_x, r.resolution_y = W, H; S.view_settings.view_transform = 'Standard'
        S.world = bpy.data.worlds.new('w'); S.world.use_nodes = True; S.world.node_tree.nodes['Background'].inputs[0].default_value = (.50, .64, .80, 1); S.world.node_tree.nodes['Background'].inputs[1].default_value = .75
        for q, e in (((.5, -.7, .75), 3.2), ((-.6, .6, .5), .7)): l = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); l.data.energy = e; l.data.angle = .03; l.rotation_euler = V(q).to_track_quat('Z', 'Y').to_euler(); S.collection.objects.link(l)
        for k, q in d['skins'].items(): mesh(k, [way(p) for p in q['v']], [(a, c, b) for a, b, c in q['t']], paint(k), [way(p) for p in q['n']], q['uv'])
        for g in d['guns']: gun(g, d['heavy'], d['caliber'])
        bpy.context.view_layer.update(); P = np.concatenate([np.array([tuple(p.co) for p in o.data.vertices]) for o in S.objects if o.type == 'MESH']); way_, lens, part = WAYS[view]; L = P[:, 0].max()-P[:, 0].min(); below = view in ('below', 'foot')
        if SEA and not below and view != 'side':
            m = bpy.data.materials.new('sea'); m.use_nodes = True; N, K = m.node_tree.nodes, m.node_tree.links; b = N['Principled BSDF']; b.inputs['Base Color'].default_value = (.018, .05, .075, 1); b.inputs['Roughness'].default_value = .12; n, u = N.new('ShaderNodeTexNoise'), N.new('ShaderNodeBump'); n.inputs['Scale'].default_value = .25; n.inputs['Detail'].default_value = 6; c = N.new('ShaderNodeTexCoord'); K.new(c.outputs['Object'], n.inputs['Vector']); u.inputs['Strength'].default_value = .35; u.inputs['Distance'].default_value = .6; K.new(n.outputs[0], u.inputs['Height']); K.new(u.outputs[0], b.inputs['Normal']); q = 6000; mesh('sea', [(-q, -q, d['T']), (q, -q, d['T']), (q, q, d['T']), (-q, q, d['T'])], [(0, 1, 2, 3)], m)
        if part: P = P[abs(P[:, 0]-part[0]*L/2) < part[1]*L/2]
        if view == 'edge': P = P[P[:, 1] < -8]
        if view == 'isle': top = -min(q[2] for q in d['skins']['deck']['v']); P = np.vstack([P[P[:, 2] < top+24], [[part[0]*L/2, 0, top+27]]])      # the same scale with a tall island, a low one or none
        cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); S.collection.objects.link(cam); S.camera = cam; cam.data.lens = lens; cam.data.clip_end = 20000; z = V(way_).normalized(); x = V((0, 0, 1)).cross(z).normalized(); 
        if view == 'top': x = V((1, 0, 0))
        if view == 'side': z = V((0, -1, .02)).normalized(); x = V((0, 0, 1)).cross(z).normalized()
        else: z = V((way_[0], -way_[1], way_[2])).normalized(); x = V((1, 0, 0)) if view == 'top' else V((0, 0, 1)).cross(z).normalized()
        y = z.cross(x); R = Matrix((x, y, z)).transposed(); Q = P@np.array(R); hx = 18/lens; hy = hx*H/W; c = (Q.max(0)+Q.min(0))[:2]/2; far = 100.
        for _ in range(20): s = (Q[:, :2]-c)/(far-Q[:, 2])[:, None]; c = c+(s.max(0)+s.min(0))/2*far*.8; far = max((abs(Q[:, 0]-c[0])/hx*1.05+Q[:, 2]).max(), (abs(Q[:, 1]-c[1])/hy*1.08+Q[:, 2]).max())
        if os.environ.get('SPAN'): cam.data.type = 'ORTHO'; cam.data.ortho_scale = float(os.environ['SPAN']); far = 2000.; c[1] = -Q[:, 1].max()*0+float(os.environ['SPAN'])*H/W*.5-d['T']-4 if view == 'side' else c[1]
        cam.matrix_world = Matrix.Translation(R@V((c[0], c[1], far)))@R.to_4x4(); r.filepath = f'{TMP}/{len(pics)}.png'; bpy.ops.render.render(write_still=True); pics.append((Image.open(r.filepath).convert('RGB'), os.environ.get('NAME', d['name']) if view == VIEWS[0] else ''))
sheet = Image.new('RGB', (W*C, H*math.ceil(len(pics)/C)), (40, 44, 40)); g = ImageDraw.Draw(sheet); font = ImageFont.truetype(HERE+'/../../../RacingSansOne-Regular.ttf', max(18, H//14))
for i, (p, t) in enumerate(pics): x, y = i % C*W, i//C*H; sheet.paste(p, (x, y)); t and g.text((x+16, y+10), t, (250, 250, 240), font, stroke_width=2, stroke_fill=(20, 22, 20))
sheet.save(sys.argv[2], quality=90); print(sys.argv[2], sheet.size)
