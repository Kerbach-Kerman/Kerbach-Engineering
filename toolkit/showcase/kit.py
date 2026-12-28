"""What the front page's pictures share: loading parts and .json shapes, skins as Textures Unlimited colors them, light, camera, background.
Scene axes, as in part_skins.py: x to the rear of the aircraft, y to its right, z up, in metres."""
import sys, os, re, json, math, tempfile
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(os.path.dirname(HERE)); MOD = ROOT+'/GameData/KerbachEngineering'; PARTS = MOD+'/Parts'; SHAPES = MOD+'/Shapes'
sys.path.insert(0, HERE+'/..')
import bpy, numpy as np
from mathutils import Matrix, Vector as V, Quaternion as Q
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from io_object_mu.mu import Mu
argv, sys.argv = sys.argv, [sys.argv[0], MOD]
import part_skins
sys.argv = argv
MEANS = {tuple(l.split()[:2]): [float(q.split(',')[0]) for q in l.split()[2:]] for l in open(HERE+'/../part_skins_means.txt')}
TMP = tempfile.mkdtemp(); S = None; FAST = os.environ.get('FAST')        # FAST=1: half the size and few samples, for trying things out

# ways from a .mu file's axes (as io_object_mu reads them) to the scene's
COCKPIT = Matrix(((0, 0, -1, 0), (1, 0, 0, 0), (0, -1, 0, 0), (0, 0, 0, 1)))      # belly at +y
ENGINE = Matrix(((0, 0, -1, 0), (-1, 0, 0, 0), (0, 1, 0, 0), (0, 0, 0, 1)))       # turned half round in its .cfg
GUN = Matrix(((0, 1, 0, 0), (-1, 0, 0, 0), (0, 0, 1, 0), (0, 0, 0, 1)))           # shoots along -y, stands on its attach point
STORE = Matrix(((0, -1, 0, 0), (1, 0, 0, 0), (0, 0, 1, 0), (0, 0, 0, 1)))         # bombs, rockets, torpedoes: nose along +y
move = lambda x=0, y=0, z=0: Matrix.Translation((x, y, z))
turn = lambda degrees, axis='Z': Matrix.Rotation(math.radians(degrees), 4, axis)


def start(width, height, samples=56):
    global S
    bpy.ops.wm.read_factory_settings(use_empty=True); S = bpy.context.scene; r = S.render; r.engine = 'CYCLES'; c = S.cycles
    c.samples = 12 if FAST else samples; c.use_denoising = True; c.max_bounces = 4; c.transparent_max_bounces = 16; c.use_adaptive_sampling = True; c.adaptive_threshold = .03
    r.resolution_x, r.resolution_y = (width//2, height//2) if FAST else (width, height); r.film_transparent = True; S.view_settings.view_transform = 'Standard'; r.use_persistent_data = True
    # sky over ground, for the metal to mirror
    S.world = bpy.data.worlds.new('w'); S.world.use_nodes = True; N, L = S.world.node_tree.nodes, S.world.node_tree.links
    g, m, t, q = (N.new('ShaderNode'+n) for n in ('TexGradient', 'Mapping', 'TexCoord', 'ValToRGB')); m.inputs['Rotation'].default_value = (0, math.pi/2, 0); m.inputs['Location'].default_value = (.5, 0, 0); m.inputs['Scale'].default_value = (.5, .5, .5)
    L.new(t.outputs['Generated'], m.inputs[0]); L.new(m.outputs[0], g.inputs[0]); L.new(g.outputs[0], q.inputs[0]); L.new(q.outputs[0], N['Background'].inputs[0]); N['Background'].inputs[1].default_value = .75
    e = q.color_ramp.elements; e[0].position, e[0].color = .44, (.17, .17, .16, 1); e[1].position, e[1].color = .60, (.66, .76, .9, 1)


def sun(direction, power, soft=.06):
    l = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); l.data.energy = power; l.data.angle = soft; l.rotation_euler = V(direction).to_track_quat('Z', 'Y').to_euler(); S.collection.objects.link(l)


def floor(z=0):
    me = bpy.data.meshes.new('floor'); me.from_pydata([(-200, -200, z), (200, -200, z), (200, 200, z), (-200, 200, z)], [], [(0, 1, 2, 3)]); o = bpy.data.objects.new('floor', me); S.collection.objects.link(o); o.is_shadow_catcher = True


# ---- materials: KSP draws only the front of a face, so here too
def image(tree, file, raw=False):
    i = tree.nodes.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(os.path.abspath(file), check_existing=True); i.image.alpha_mode = 'CHANNEL_PACKED'; i.image.colorspace_settings.name = 'Non-Color' if raw else 'sRGB'; return i


def painted(name, color, normal=None, metal=None, shine=.7, clear=None, scale=1, glow=0):
    """color: a picture, its alpha is the shine; clear: 'glass', 'cut' or 'fade' take the alpha as how solid it is."""
    m = bpy.data.materials.get(name)
    if m: return m
    m = bpy.data.materials.new(name); m.use_nodes = True; T = m.node_tree; N, L = T.nodes, T.links; b = N['Principled BSDF']; pics = [image(T, color)]; L.new(pics[0].outputs[0], b.inputs['Base Color'])
    if clear:
        a = pics[0].outputs[1]
        if clear == 'cut': k = N.new('ShaderNodeMath'); k.operation = 'GREATER_THAN'; k.inputs[1].default_value = .5; L.new(a, k.inputs[0]); a = k.outputs[0]
        L.new(a, b.inputs['Alpha']); b.inputs['Roughness'].default_value = .06 if clear == 'glass' else .6
    else:
        r = N.new('ShaderNodeMath'); r.operation = 'MULTIPLY_ADD'; r.inputs[1].default_value = -shine; r.inputs[2].default_value = .92; L.new(pics[0].outputs[1], r.inputs[0]); L.new(r.outputs[0], b.inputs['Roughness'])
    if metal: pics.append(image(T, metal, True)); L.new(pics[-1].outputs[0], b.inputs['Metallic'])
    if normal and os.path.exists(normal): pics.append(image(T, normal, True)); n = N.new('ShaderNodeNormalMap'); L.new(pics[-1].outputs[0], n.inputs['Color']); L.new(n.outputs[0], b.inputs['Normal'])
    if glow: b.inputs['Emission Color'].default_value = (1, .22, .03, 1); b.inputs['Emission Strength'].default_value = glow
    if scale != 1:
        c, p = N.new('ShaderNodeTexCoord'), N.new('ShaderNodeMapping'); p.inputs['Scale'].default_value = (scale, scale, 1); L.new(c.outputs['UV'], p.inputs[0])
        for i in pics: L.new(p.outputs[0], i.inputs[0])
    if clear != 'cut':
        g, x = N.new('ShaderNodeNewGeometry'), N.new('ShaderNodeMixShader'); L.new(g.outputs['Backfacing'], x.inputs[0]); L.new(b.outputs[0], x.inputs[1]); L.new(N.new('ShaderNodeBsdfTransparent').outputs[0], x.inputs[2]); L.new(x.outputs[0], N['Material Output'].inputs[0])
    return m


def skinned(folder, tex, skin):
    """The color and metal pictures that the recolor shader makes of a skin (the formula of skins_preview.py)."""
    n = f'{folder}/{tex}'; out = f'{TMP}/{tex}_{skin}'
    if not os.path.exists(out+'_c.png'):
        a = np.asarray(Image.open(n+'_WORN.png').convert('RGBA'), 'f4')/255; q = lambda f, mode: np.asarray(Image.open(f).convert(mode).resize(a.shape[1::-1], Image.BILINEAR), 'f4')/255
        M, E = q(f'{n}_{skin}.png', 'RGB'), q(n+'_MET.png', 'RGBA'); mix = np.clip(1-M.sum(2), 0, 1); lum = a[..., :3]@np.array((.299, .587, .114), 'f4'); cols = part_skins.SKINS[skin][1]; nd, nm, ns = MEANS[tex, skin]; user = lambda i: M@np.array([c[i]/255 for c in cols], 'f4')
        f = lambda x, mean, u: np.clip(u*(1+(x-mean*M.sum(2))*(1-mix)), 0, 1)+mix*x
        rgb = [np.clip((M@np.array([c[2][i]/255 for c in cols], 'f4'))*(1+(lum-nd*M.sum(2))*(1-mix)), 0, 1)+mix*a[..., i] for i in range(3)]
        for x, k in ((np.dstack(rgb+[f(E[..., 3], ns, user(3))]), 'c'), (f(E[..., 0], nm, user(4)), 'm')): Image.fromarray((np.clip(x, 0, 1)*255).astype('u1')).save(f'{out}_{k}.png', compress_level=1)
    return out+'_c.png', out+'_m.png'


def shape_skin(skin):
    """A skin of the procedural parts; the large ones repeat every 4 m."""
    f = f'{SHAPES}/kerbach_skin'+(f'_{skin}' if skin else ''); large = skin in ('bare', 'olive', 'disruptive', 'mottle', 'corrugated', 'lozenge')
    met = f+'_MET.png' if skin in ('bare', 'corrugated') else None
    nrm = next((g for g in (f+'_NRM.png', SHAPES+('/kerbach_skin_bare_NRM.png' if large else '/kerbach_skin_NRM.png')) if os.path.exists(g)), None)
    return painted('shape_'+skin, f+'.png', nrm, met, scale=.25 if large else 1)


# ---- objects
def mesh(name, verts, normals, uv, tris, material, matrix=Matrix()):
    b = bpy.data.meshes.new(name); b.from_pydata([tuple(v) for v in verts], [], [tuple(t) for t in tris]); u = b.uv_layers.new()
    idx = np.fromiter((l.vertex_index for l in b.loops), int, len(b.loops)); u.data.foreach_set('uv', np.asarray(uv, 'f4')[idx][:, :2].ravel()); b.shade_smooth(); b.normals_split_custom_set_from_vertices([V(n) for n in normals]); b.materials.append(material)
    o = bpy.data.objects.new(name, b); o.matrix_world = matrix; S.collection.objects.link(o); return o


def variant(cfg, name):
    """The objects that a look of the part switches off."""
    at = re.search(r'name\s*=\s*'+name+r'\s*\n', cfg[cfg.index('ModulePartVariants'):]); t = cfg[cfg.index('ModulePartVariants'):][at.end():]; t = t[t.index('GAMEOBJECTS'):]
    return set(re.findall(r'(\w+)\s*=\s*false', t[:t.index('}')], re.I))


def part(path, at, look=None, hide=(), skin=None, prop='blades', yaw=0, pitch=0, file=None, glow=0):
    """path as in GameData/KerbachEngineering, without ending. at: from the file's axes to the scene. look: a variant's name in the .cfg. Gives the objects."""
    folder = MOD+'/'+os.path.dirname(path); mu = Mu().read(file or f'{MOD}/{path}.mu'); hide = set(hide)|(variant(open(f'{MOD}/{path}.cfg').read(), look) if look else set()); out = []
    drop = ('Blades',) if prop == 'blur' else ('Blur',)
    def material(r):
        q = mu.materials[r.materials[0]]; tex = mu.textures[q.textureProperties['_MainTex'].index].name.replace('.png', '').split('/')[-1]; f = f'{folder}/{tex}'
        if 'Cutoff' in q.shaderName: return painted(tex, f+'.png', clear='cut')
        if 'Alpha' in q.shaderName: return painted(tex+q.shaderName, f+'.png', clear='glass' if 'glass' in tex else 'fade')
        if skin and (tex, skin) in MEANS: c, m = skinned(folder, tex, skin); return painted(tex+skin, c, f+'_NRM.png', m)
        return painted(tex+('glow' if glow and 'Emissive' in q.shaderName else ''), f+'.png', f+'_NRM.png', glow=glow if 'Emissive' in q.shaderName else 0)
    def walk(m, up):
        t = m.transform; name = t.name
        if name in hide or name.startswith(drop): return
        spin = {'yawTransform': turn(-yaw), 'pitchTransform': turn(pitch, 'X')}.get(name, Matrix()); w = up@Matrix.Translation(t.localPosition)@Q(t.localRotation).to_matrix().to_4x4()@spin; s = getattr(m, 'shared_mesh', None)
        if s and hasattr(m, 'renderer') and not hasattr(m, 'collider'): out.append(mesh(name, s.verts, s.normals, s.uvs, [x for sub in s.submeshes for x in sub], material(m.renderer), w))
        for c in m.children: walk(c, w)
    walk(mu.obj, at); return out


def ksp(p): return (-p[1], p[0], -p[2])         # a procedural part's axes (x aside, y forward, z to the belly) to the scene's: a mirror image, so faces turn over
def piece(d, skin, matrix=Matrix(), axes=ksp, lift=0):
    look = d.get('look', 'skin'); q = [axes(n) for n in d['normals']]; v = [np.add(axes(a), np.multiply(b, lift)) for a, b in zip(d['verts'], q)]
    return mesh(d.get('group', look), v, q, d['uv'], [(a, c, b) for a, b, c in d['tris']], shape_skin(skin) if look == 'skin' else painted('gear', SHAPES+'/kerbach_gear.png'), matrix) if d['verts'] else None


# ---- picture
def camera(target, direction, lens=60, objects=None, margin=1.06, distance=None, shift=(0, 0), roll=0):
    """Looks at the target from that direction, far enough away that all objects fit in."""
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); S.collection.objects.link(cam); S.camera = cam; cam.data.lens = lens; cam.data.clip_end = 2000; cam.data.shift_x, cam.data.shift_y = shift; d = V(direction).normalized()
    a = V((0, 0, 1)).cross(d).normalized(); u = d.cross(a); R = Matrix((a, u, d)).transposed()@Matrix.Rotation(math.radians(roll), 3, 'Z'); bpy.context.view_layer.update()
    objects = objects or [o for o in S.objects if o.type == 'MESH' and o.name != 'floor']; P = np.concatenate([(np.array([v.co for v in o.data.vertices])@np.array(o.matrix_world.to_3x3()).T+np.array(o.matrix_world.translation)) for o in objects])
    hx = 18/lens; hy = hx*S.render.resolution_y/S.render.resolution_x
    if target is None: target = (P.min(0)+P.max(0))/2
    q = (P-np.array(target))@np.array(R)
    if distance is None:                        # middle it in the picture, then step back until it fits
        c = np.zeros(2); distance = 10.
        for _ in range(12):
            z = distance-q[:, 2]; s = (q[:, :2]-c)/z[:, None]; c = c+(s.max(0)+s.min(0))/2*distance; s = (q[:, :2]-c); distance = max((np.abs(s[:, 0])/hx*margin+q[:, 2]).max(), (np.abs(s[:, 1])/hy*margin+q[:, 2]).max())
        target = V(target)+R@V((c[0], c[1], 0))
    cam.matrix_world = Matrix.Translation(V(target)+d*distance)@R.to_4x4(); return cam


def gradient(w, h, top, bottom, glow=0, at=(.5, .45)):
    y, x = np.mgrid[0:h, 0:w].astype('f4'); t = (y/h)[..., None]; a = np.array(top, 'f4')*(1-t)+np.array(bottom, 'f4')*t
    if glow: r = np.exp(-(((x/w-at[0])/.42)**2+((y/h-at[1])/.5)**2)); a += glow*r[..., None]
    return Image.fromarray(np.clip(a+np.random.default_rng(1).uniform(-.7, .7, (h, w, 1)), 0, 255).astype('u1'))


STUDIO = ((112, 131, 156), (62, 80, 106))       # the logo's navy, lighter
def shoot(out, back=None, quality=86, shadow=.6):
    """Renders the objects, then once more roughly with the floor for their shadows, and lays both over the background."""
    f, r = f'{TMP}/shot.png', S.render; r.filepath = f; r.image_settings.color_mode = 'RGBA'; ground = bpy.data.objects.get('floor')
    if ground: ground.hide_render = True
    bpy.ops.render.render(write_still=True); im = Image.open(f).convert('RGBA'); w, h = im.size; b = (back or gradient(w, h, *STUDIO, glow=42)).resize((w, h)).convert('RGBA')
    if ground:
        ground.hide_render = False; S.cycles.samples = 10; bpy.ops.render.render(write_still=True); a = Image.open(f).convert('RGBA').getchannel('A').filter(ImageFilter.GaussianBlur(w/500))
        dark = Image.new('RGBA', (w, h), (12, 20, 34, 0)); dark.putalpha(a.point(lambda v: int(v*shadow))); b.alpha_composite(dark)
    b.alpha_composite(im); b = b.convert('RGB')
    if out: save(b, out, quality)
    return b


def save(im, out, quality=86): im.save(out, quality=quality, optimize=True, progressive=True); print(out, im.size, os.path.getsize(out)//1024, 'KB')


def lettering(size, face='RacingSansOne-Regular'): return ImageFont.truetype(f'{HERE}/../{face}.ttf', size)


def corners(objects): return np.concatenate([np.array([o.matrix_world@v.co for v in o.data.vertices]) for o in objects])
def shift(objects, matrix):
    for o in objects: o.matrix_world = matrix@o.matrix_world
    bpy.context.view_layer.update()


def row(items, view, gap=.35, depth=0, ground=0):
    """Stands the items (lists of objects) side by side as seen from view, their middles in one line, each resting on the ground. depth: metres towards the camera."""
    d = V((view[0], view[1], 0)).normalized(); a = np.array(V((0, 0, 1)).cross(d)); at = 0; put = []
    for it in items:
        bpy.context.view_layer.update(); P = corners(it); s, t = P@a, P@np.array(d); put.append((it, at-s.min(), -(t.min()+t.max())/2, ground-P[:, 2].min())); at += s.max()-s.min()+gap
    for it, x, y, z in put: shift(it, Matrix.Translation(V(a)*(x-(at-gap)/2)+d*(y+depth)+V((0, 0, z))))


def fitted(work, engine, cockpit):
    """The engine with its cowl bent to that cockpit, as the button in the game does it; fit_preview.py works it out once."""
    import subprocess
    f = f'{work}/{engine}_{cockpit}.mu'
    if not os.path.exists(f): subprocess.run([sys.executable, HERE+'/../fit_preview.py', PARTS, engine, cockpit, work, f], check=True, stdout=subprocess.DEVNULL)
    return f


def pair(work, engine, cockpit, skin, prop='blades', look='Standard'):
    """An engine on its cockpit, joined at their attach points."""
    node = lambda t, k: [float(q) for q in re.search(k+r'\s*=\s*(.*)', t).group(1).split('//')[0].split(',')[:3]]; out = []
    if engine: _, y, z = node(open(f'{PARTS}/{engine}.cfg').read(), r'\n\s*joint'); out += part('Parts/'+engine, move(y, 0, z)@ENGINE, look, skin=skin, prop=prop, file=fitted(work, engine, cockpit))
    _, y, z = node(open(f'{PARTS}/cockpit_{cockpit}.cfg').read(), 'node_stack_top') if engine else (0, 0, 0)
    return out+part('Parts/cockpit_'+cockpit, move(y, 0, z)@COCKPIT, skin=skin)


def corner_file(cockpit, out):
    """The corners of a cockpit's faces in the part's axes, for Aircraft.cs."""
    start(100, 100); lines = []
    for o in part('Parts/cockpit_'+cockpit, Matrix()):
        for t in o.data.polygons:
            for i in t.vertices: p = o.matrix_world@o.data.vertices[i].co; lines.append(f'{p.x} {p.z} {p.y}')
    open(out, 'w').write('\n'.join(lines))
