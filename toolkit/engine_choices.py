"""What the engine window (plugin/engines) shows about each engine, and the two empty mounts.

python engine_choices.py mounts OUT/Parts    writes engine_mount.mu and the .cfg of both mounts (needs Blender's bpy, as every model here)
python engine_choices.py pictures OUT/Parts  renders kerbach_enginemenu.png, one small picture an engine, and engine_button.png (2 minutes)
member() puts the MODULE into an engine's .cfg; strategy_tags.py calls it, so a rebuilt engine keeps it. A new engine = one line in ENGINES, at the END: its place is
its picture's. Pushers are left out: they attach by the other end, so they stay single parts in the list.
layout: one of EngineWindow.Layouts. power: hp for takeoff, as in the engine's own .cfg or description."""
import math, os, re, sys
L = 'liquid-cooled'; A = 'air-cooled'
ENGINES = [(n, f, *r) for f, t in dict(
    propeller=[('clerget9b', 'Rotary', 9, A, 130), ('oberursel', 'Rotary', 9, A, 110), ('mercedes_d3a', 'Inline', 6, L, 180), ('hispano8be', 'V', 8, L, 220),
        ('falcon', 'V', 12, L, 275), ('liberty', 'V', 12, L, 400), ('bmw6', 'V', 12, L, 740), ('kestrel', 'V', 12, L, 685), ('merlin3', 'V', 12, L, 880), ('merlin', 'V', 12, L, 1280),
        ('v1710', 'V', 12, L, 1150), ('db605', 'V', 12, L, 1455), ('jumo211', 'V', 12, L, 1184), ('jumo213', 'V', 12, L, 1726), ('vk105', 'V', 12, L, 1210), ('am38', 'V', 12, L, 1578),
        ('am42', 'V', 12, L, 1973), ('sabre', 'H', 24, L, 2180), ('jupiter7', 'Radial', 9, A, 440), ('r1340', 'Radial', 9, A, 500), ('m62', 'Radial', 9, A, 1000), ('bmw132', 'Radial', 9, A, 850),
        ('mercury', 'Radial', 9, A, 725), ('r1820', 'Radial', 9, A, 1200), ('a74', 'Radial', 14, A, 858), ('sakae12', 'Radial', 14, A, 940), ('r1830', 'Radial', 14, A, 1200), ('hercules', 'Radial', 14, A, 1735),
        ('bmw801', 'Radial', 14, A, 1677), ('ash82', 'Radial', 14, A, 1850), ('r2800', 'Radial', 18, A, 2000), ('r2800_four', 'Radial', 18, A, 2100), ('centaurus', 'Radial', 18, A, 2480), ('r3350', 'Radial', 18, A, 3400),
        ('nk12', 'Turboprop', 0, '', 14795)],
    jet=[('welland', 'Centrifugal'), ('j31', 'Centrifugal'), ('derwent5', 'Centrifugal'), ('j33', 'Centrifugal'), ('rd45f', 'Centrifugal'), ('vk1f', 'Centrifugal', 0, 'afterburner'),
        ('ne20', 'Axial'), ('jumo004', 'Axial'), ('j47', 'Axial', 0, 'afterburner'), ('avon', 'Axial'), ('yj93', 'Axial', 0, 'afterburner'), ('hwk509', 'Rocket')]).items() for n, *r in t]
ENGINES = {'kerbach_'+n: dict(zip(('family', 'layout', 'cylinders', 'cooling', 'power'), r), picture=i) for i, (n, *r) in enumerate(ENGINES)}
MOUNTS = {'kerbachEngine_propeller': 'propeller', 'kerbachEngine_jet': 'jet'}
ACROSS, WIDE, HIGH = 8, 256, 170                          # of the sheet, 2048 x 1024


def node(values): return '\tMODULE\n\t{\n\t\tname = KerbachEngineMount\t\t// for the engine window (KerbachEngines.dll); written by toolkit/engine_choices.py\n'+''.join(f'\t\t{k} = {v}\n' for k, v in values.items() if v not in ('', 0) or k == 'picture')+'\t}\n'


def member(text):
    """The .cfg text of one part with the engine window's MODULE at the end, or unchanged if it is no engine of the list."""
    name = re.search(r'(?m)^\s*name = (\S+)', text)
    if not name or name[1] not in ENGINES: return text
    nl = '\r\n' if '\r\n' in text else '\n'; text = text.replace('\r\n', '\n')
    text = re.sub(r'\tMODULE\n\t\{\n\t\tname = KerbachEngineMount\b.*?\n\t\}\n', '', text, flags=re.S)
    end = text.rstrip(); assert end.endswith('}'), name[1]
    return (end[:-1]+node(ENGINES[name[1]])+'}\n').replace('\n', nl)


def config(name):
    jet = MOUNTS[name] == 'jet'; many = [e for e in ENGINES.values() if e['family'] == MOUNTS[name]]; way = 1 if jet else -1
    title, words = ('Jet Engine Mount', 'jet turbojet afterburner rocket') if jet else ('Propeller Engine Mount', 'propeller prop piston radial inline rotary v12 turboprop')
    text = (f'One mount for {len(many)-jet} '+('jet engines, and a rocket for the impatient. ' if jet else 'propeller engines, from the rotaries of the First World War to a turboprop with 14,795 horses. ')
        +'Put it on your craft and its window asks which engine it should carry. To change the engine later, right-click it and press Choose engine. Empty, it is the quietest engine we make.')
    return f'''PART
{{
	name = {name}
	module = Part
	author = Kerbach Engineering
	MODEL
	{{
		model = KerbachEngineering/Parts/engine_mount{'''
		rotation = 180, 0, 0''' if jet else ''}
	}}
	rescaleFactor = 1
	node_stack_{'top' if jet else 'bottom'} = 0.0, 0.0, 0.0, 0.0, {way}.0, 0.0, 1
	node_attach = 0.0, {-way*.3}, -0.42, 0.0, 0.0, 1.0, 1
	attachRules = 1,1,1,1,0
	TechRequired = aviation
	entryCost = 0
	cost = 40
	category = Engine
	subcategory = 0
	title = {title}
	manufacturer = Kerbach Engineering
	description = {text}
	mass = 0.04
	dragModelType = default
	maximum_drag = 0.2
	minimum_drag = 0.2
	angularDrag = 2
	crashTolerance = 7
	maxTemp = 2000
	bulkheadProfiles = size1, srf
	tags = aircraft engine mount choose {words} kerbach
{node(dict(family=MOUNTS[name], empty='true'))}}}
'''


def mounts(out):
    """A ring that carries the engine, eight tubes and four feet on the firewall. Its foot is the joint, 0; the ring is 0.6 m in front of it."""
    from jetkit import start, Mesh, hull, finish
    root, mat = start('engine_mount'); LEN = 0; m = Mesh(LEN); R, F = .36, -.6
    m.pipe('iron', [(F, R, a) for a in range(0, 361, 15)], .024, 8, 1)
    for k in range(4):
        e = 45+90*k
        for o in (-38, 38): m.pipe('iron', [(F, R, e+o), (-.03, .40, e)], .017, 8, 1)
        m.box('iron', -.02, .40, e, (.04, .12, .12), .008); m.cyl('steel', F-.03, R, e, .036, .08, 'along', 10)
    o = m.obj('Mount', mat, root); hull(o, 'MountHull', [(F-.03, .39), (0, .44)], LEN, 16)
    print('triangles', len(o.data.polygons)); finish(root, LEN, f'{out}/engine_mount.mu')


def picture(name, out, to):
    """One engine in its usual look, from the front left and a little above. The propeller may leave the picture, so that the engine is large."""
    import bpy
    from mathutils import Vector as V, Quaternion as Q, Matrix as M
    from io_object_mu.mu import Mu
    text = open(f'{out}/{name[8:]}.cfg').read(); looks = re.findall(r'VARIANT\s*{(.*?GAMEOBJECTS\s*{.*?})', text, re.S); base = re.search(r'baseVariant = (\S+)', text)
    look = next((v for v in looks if base and re.search(r'\bname = '+re.escape(base[1])+r'\s', v)), looks[0]); hidden = set(re.findall(r'(\w+) = false', look))|{'Blur', 'Blur2', 'CylBlur'}
    mu = Mu().read(f'{out}/{name[8:]}.mu'); bpy.ops.wm.read_factory_settings(use_empty=True); S = bpy.context.scene; mats = {}; pts = []; blades = []
    def material(i):
        if i not in mats:
            q = mu.materials[i]; t = mu.textures[q.textureProperties['_MainTex'].index].name.rsplit('.', 1)[0]; m = mats[i] = bpy.data.materials.new(t); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = .5
            im = nt.nodes.new('ShaderNodeTexImage'); f = f'{out}/{t}.png'
            if not os.path.exists(f): print('no picture', f); return m
            im.image = bpy.data.images.load(os.path.abspath(f)); im.image.alpha_mode = 'CHANNEL_PACKED'; nt.links.new(im.outputs[0], b.inputs['Base Color'])
            g, tr, mx = (nt.nodes.new('ShaderNode'+k) for k in ('NewGeometry', 'BsdfTransparent', 'MixShader')); o = nt.nodes['Material Output']      # back faces hidden, as in KSP
            nt.links.new(g.outputs['Backfacing'], mx.inputs[0]); nt.links.new(b.outputs[0], mx.inputs[1]); nt.links.new(tr.outputs[0], mx.inputs[2]); nt.links.new(mx.outputs[0], o.inputs[0])
        return mats[i]
    def walk(o, up):
        t = o.transform
        if t.name in hidden: return
        W = up@Matrix_(t); mesh = getattr(o, 'shared_mesh', None)
        if mesh and hasattr(o, 'renderer') and not hasattr(o, 'collider'):
            b = bpy.data.meshes.new(t.name); b.from_pydata(mesh.verts, [], [x for s in mesh.submeshes for x in s]); u = b.uv_layers.new()
            for l, k in zip(b.loops, u.data): k.uv = mesh.uvs[l.vertex_index][:2]
            b.shade_smooth(); b.normals_split_custom_set_from_vertices([V(n) for n in mesh.normals]); b.materials.append(material(o.renderer.materials[0])); b.transform(W)
            S.collection.objects.link(bpy.data.objects.new(t.name, b)); (blades if t.name.startswith('Blades') else pts).extend(v.co.copy() for v in b.vertices)
        for c in o.children: walk(c, W)
    Matrix_ = lambda t: M.LocRotScale(V(t.localPosition), Q(t.localRotation), V(t.localScale) if max(t.localScale) > .01 else V((1, 1, 1)))
    walk(mu.obj, M())
    d = V((-.62, .30, .72)).normalized(); right = V((0, 1, 0)).cross(d).normalized(); up = d.cross(right); cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); S.collection.objects.link(cam); S.camera = cam
    span = lambda a: (min(p@a for p in pts), max(p@a for p in pts)); (x0, x1), (y0, y1) = span(right), span(up); cam.data.type = 'ORTHO'; cam.data.ortho_scale = max((x1-x0)*1.06, (y1-y0)*1.12*WIDE/HIGH)
    far = max(p@d for p in pts+blades)+5; cam.data.clip_end = 60; m = M((right, up, d)).transposed().to_4x4(); m.translation = right*(x0+x1)/2+up*(y0+y1)/2+d*far; cam.matrix_world = m
    for e, w in ((3.4, (-.5, .9, .5)), (1.3, (.9, .1, .5)), (.8, (-.3, -.8, .4))):
        l = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); l.data.energy = e; l.data.angle = .2; l.rotation_mode = 'QUATERNION'; l.rotation_quaternion = V(w).to_track_quat('Z', 'Y'); S.collection.objects.link(l)
    S.world = bpy.data.worlds.new('w'); S.world.use_nodes = True; S.world.node_tree.nodes['Background'].inputs[0].default_value = (.35, .37, .40, 1)
    S.render.engine = 'CYCLES'; S.cycles.samples = 24; S.cycles.use_denoising = False; S.render.film_transparent = True; S.render.resolution_x, S.render.resolution_y = WIDE*2, HIGH*2; S.view_settings.view_transform = 'Standard'; S.render.threads_mode = 'FIXED'; S.render.threads = 1
    S.render.image_settings.file_format = 'PNG'; S.render.image_settings.color_mode = 'RGBA'; S.render.filepath = to; bpy.ops.render.render(write_still=True)


def pictures(out):
    import subprocess, tempfile
    from concurrent.futures import ThreadPoolExecutor
    from PIL import Image
    T = tempfile.mkdtemp()
    def run(n): return subprocess.run([sys.executable, os.path.abspath(__file__), 'picture', out, n, f'{T}/{n}.png'], capture_output=True, text=True)
    with ThreadPoolExecutor(os.cpu_count()) as pool:
        for n, r in zip(ENGINES, pool.map(run, ENGINES)):
            for line in r.stdout.split('\n')+(r.stderr.split('\n')[-4:] if r.returncode else []):
                if line.startswith('no picture') or r.returncode: print(n, line)
    sheet = Image.new('RGBA', (ACROSS*WIDE, 1024))
    for n, e in ENGINES.items(): i = e['picture']; sheet.paste(Image.open(f'{T}/{n}.png').resize((WIDE, HIGH), Image.LANCZOS), (i % ACROSS*WIDE, i//ACROSS*HIGH))
    sheet.save(f'{out}/kerbach_enginemenu.png', optimize=True); button(out)


def button(out):
    """The toolbar's picture: nine cylinders round a hub and a two-blade propeller, in the manner of gun_button.png."""
    from PIL import Image, ImageDraw
    n = 38*8; im = Image.new('RGBA', (n, n)); d = ImageDraw.Draw(im); c = n/2; W = (244, 241, 234, 255)
    P = lambda r, a: (c+r*math.sin(math.radians(a)), c-r*math.cos(math.radians(a)))
    for k in range(9):
        a = 40*k; d.line([P(.13*n, a), P(.34*n, a)], fill=W, width=int(.115*n)); d.line([P(.36*n, a), P(.40*n, a)], fill=W, width=int(.145*n))
    d.ellipse([c-.17*n, c-.17*n, c+.17*n, c+.17*n], fill=W); d.ellipse([c-.075*n, c-.075*n, c+.075*n, c+.075*n], fill=(28, 31, 27, 255))
    im.resize((38, 38), Image.LANCZOS).save(f'{out}/engine_button.png')


if __name__ == '__main__':
    what, out = sys.argv[1:3]; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    if what == 'mounts':
        from strategy_tags import tagged
        mounts(out)
        for n, f in MOUNTS.items(): open(f'{out}/engine_mount_{f}.cfg', 'w').write(tagged(config(n)))
    elif what == 'pictures': pictures(out)
    elif what == 'button': button(out)
    elif what == 'picture': picture(sys.argv[3], out, sys.argv[4])
