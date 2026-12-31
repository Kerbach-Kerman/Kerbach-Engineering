"""Pictures of the marks without KSP: python mark_preview.py DIR(from marks.sh) SHEET.png OUT.jpg     Needs bpy, numpy, pillow. The game's light and shine will differ."""
import sys, os, numpy as np, bpy; from mathutils import Matrix, Vector as V; from PIL import Image, ImageDraw, ImageFont
D, SHEET, OUT = sys.argv[1:4]; HERE = os.path.dirname(os.path.abspath(__file__)); G = HERE+'/../../../../GameData/KerbachEngineering'; W, H = 1100, 640
def load(f):
    b = open(f'{D}/{f}.bin', 'rb').read(); n, t = np.frombuffer(b, 'i4', 2); p = 8; o = []
    for k in (3, 3, 2): o.append(np.frombuffer(b, 'f4', n*k, p).reshape(-1, k)); p += n*k*4
    return (*o, np.frombuffer(b, 'i4', t, p).reshape(-1, 3))
def mat(img, scale, alpha):
    m = bpy.data.materials.new('m'); m.use_nodes = True; N = m.node_tree; b = N.nodes['Principled BSDF']; t = N.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(img); t.image.alpha_mode = 'STRAIGHT' if alpha else 'CHANNEL_PACKED'; u = N.nodes.new('ShaderNodeUVMap'); k = N.nodes.new('ShaderNodeVectorMath'); k.operation = 'SCALE'; k.inputs['Scale'].default_value = scale
    N.links.new(u.outputs[0], k.inputs[0]); N.links.new(k.outputs[0], t.inputs[0]); N.links.new(t.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .7; b.inputs['Specular IOR Level'].default_value = .1; alpha and N.links.new(t.outputs[1], b.inputs['Alpha']); return m
def put(f, m):
    v, n, uv, t = load(f); s = [0, 2, 1]; me = bpy.data.meshes.new(f); me.from_pydata(v[:, s].tolist(), [], t[:, ::-1].tolist()); l = me.uv_layers.new(); i = np.zeros(len(me.loops), 'i4'); me.loops.foreach_get('vertex_index', i); l.data.foreach_set('uv', uv[i].astype('f4').ravel())
    me.polygons.foreach_set('use_smooth', [True]*len(me.polygons)); me.normals_split_custom_set_from_vertices(n[:, s].tolist()); me.materials.append(m); bpy.context.scene.collection.objects.link(bpy.data.objects.new(f, me))
def shot(parts, skin, eye, at, up, sun, lens, name):
    bpy.ops.wm.read_factory_settings(use_empty=True); S = bpy.context.scene; m = mat(skin, .25, False); k = mat(SHEET, 1, True)
    for p in parts: put(p, m); put(p+'_marks', k)
    w = bpy.data.worlds.new('w'); S.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.62, .72, .85, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .9
    l = bpy.data.lights.new('s', 'SUN'); l.energy = 3; l.angle = .02; o = bpy.data.objects.new('s', l); S.collection.objects.link(o); o.rotation_mode = 'QUATERNION'; o.rotation_quaternion = V(sun).to_track_quat('-Z', 'Y')
    c = bpy.data.cameras.new('c'); c.lens = lens; o = bpy.data.objects.new('c', c); S.collection.objects.link(o); S.camera = o; eye, at, up = V(eye), V(at), V(up); z = (eye-at).normalized(); x = up.cross(z).normalized(); o.matrix_world = Matrix.Translation(eye)@Matrix((x, z.cross(x), z)).transposed().to_4x4()
    S.render.engine = 'CYCLES'; S.cycles.samples = 24; S.cycles.use_denoising = True; S.render.resolution_x, S.render.resolution_y = W, H; S.view_settings.view_transform = 'Standard'; S.render.filepath = f'{D}/{name}.png'; bpy.ops.render.render(write_still=True)
# scene axes: x right, y = the part's z, z = the part's y. Hull: ahead +z, down +y. Tail: along z.
shot(('hull', 'turret'), G+'/Parts/kerbach_tank_sand.png', (1.7, -1.7, 7.6), (.05, -.25, 2.6), (0, -1, 0), (-.35, .55, -.8), 42, 'tank')
shot(('tail',), G+'/Shapes/kerbach_skin_olive.png', (-7.2, -.6, 1.4), (0, .0, 1.2), (0, -1, 0), (.9, .35, -.35), 42, 'plane')
# the same marks to scale, one row for each kind and a column for each caliber
f = lambda q: ImageFont.truetype(HERE+'/../../../RacingSansOne-Regular.ttf', q); A = Image.open(SHEET); C = A.width//4; guns = 7.7, 12.7, 20, 37, 75
kinds = ('Went through, thin skin', 0, lambda m: max(.07, 7*m)), ('Went through, explosive', 1, lambda m: min(1.5, max(.12, 17*m))), ('Went through armor', 2, lambda m: max(.07, 5*m)), ('Armor held', 3, lambda m: max(.06, 5*m)), ('Bounced off', 4, lambda m: max(.1, 8*m)), ('Explosive, armor held', 5, lambda m: min(1.6, max(.15, 14*m)))
P, X = 200, [270+i for i in (40, 130, 250, 410, 660)]; Y = [150, 390, 640, 780, 960, 1220]; T = Image.new('RGB', (W, 1390), (104, 112, 88)); g = ImageDraw.Draw(T); g.text((20, 14), 'Size by caliber, all to one scale', (245, 245, 235), f(34))
for x, c in zip(X, guns): g.text((x, 74), f'{c:g} mm', (245, 245, 235), f(24), anchor='mm')
for (name, row, size), y in zip(kinds, Y):
    g.text((20, y), name, (245, 245, 235), f(21), anchor='lm')
    for i, (x, c) in enumerate(zip(X, guns)):
        if row == 1 and c < 20 or row == 5 and c < 20: continue
        q = max(4, round(size(c/1000)*P)); k = i % 4; m = A.crop((k*C, A.height-(row+1)*C, (k+1)*C, A.height-row*C)).resize((q, q), Image.LANCZOS); T.paste(m, (x-q//2, y-q//2), m)
S = Image.new('RGB', (W, 1390+2*H)); S.paste(T, (0, 0))
for i, (n, t) in enumerate((('tank', 'Panther: held, bounced and pierced, 12.7 to 88 mm'), ('plane', 'Fuselage: 7.7 mm to 76 mm, 20 and 37 mm explosive'))):
    S.paste(Image.open(f'{D}/{n}.png').convert('RGB'), (0, 1390+i*H)); ImageDraw.Draw(S).text((20, 1404+i*H), t, (20, 26, 40), f(30))
S.save(OUT, quality=88)
