"""Renders turrets from outside with their gunner, on a piece of fuselage, and from the gunner's seat. Usage: python turret_view.py PARTSDIR OUT.jpg id[:yaw,pitch[:hide+hide]] [id ...]   (put belly first for a turret under an aircraft; add photo:side,ahead,up,lens[,target ahead] first for another camera; the guns point to minus ahead, so a front view needs a negative second number)
The kerbal is a stand-in of the right size, or KSP's own seated one if KERBACH_KERBAL (and KERBACH_KERBAL_BELOW with the knees drawn up, for a dome under a belly) names a .npz made from the game's files (never put that in the repository)."""
import sys, os, math, re
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, numpy as np
from mathutils import Vector as V, Quaternion as Q, Matrix
from io_object_mu.mu import Mu
from PIL import Image
import crew_fit
d, out, *what = sys.argv[1:]; W, H = 760, 560
def material(d, tex, kind):
    m = bpy.data.materials.new(tex); m.use_nodes = True; N, K = m.node_tree.nodes, m.node_tree.links; b = N['Principled BSDF']; i = N.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(f'{d}/{tex}.png'); i.image.alpha_mode = 'CHANNEL_PACKED'; K.new(i.outputs[0], b.inputs['Base Color'])
    if 'Alpha' in kind: b.inputs['Roughness'].default_value = .06; K.new(i.outputs[1], b.inputs['Alpha'])
    else:
        b.inputs['Roughness'].default_value = .5
        if os.path.exists(f'{d}/{tex}_NRM.png'): n = N.new('ShaderNodeTexImage'); n.image = bpy.data.images.load(f'{d}/{tex}_NRM.png'); n.image.colorspace_settings.name = 'Non-Color'; nm = N.new('ShaderNodeNormalMap'); K.new(n.outputs[0], nm.inputs['Color']); K.new(nm.outputs[0], b.inputs['Normal'])
    g = N.new('ShaderNodeNewGeometry'); mx = N.new('ShaderNodeMixShader'); tr = N.new('ShaderNodeBsdfTransparent'); K.new(g.outputs['Backfacing'], mx.inputs[0]); K.new(b.outputs[0], mx.inputs[1]); K.new(tr.outputs[0], mx.inputs[2]); K.new(mx.outputs[0], N['Material Output'].inputs[0]); return m
def plain(name, c, rough=.6): m = bpy.data.materials.new(name); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (*c, 1); b.inputs['Roughness'].default_value = rough; return m
def add(name, P, T, mat, smooth=True): b = bpy.data.meshes.new(name); b.from_pydata(P, [], T); b.materials.append(mat); smooth and b.shade_smooth(); o = bpy.data.objects.new(name, b); bpy.context.scene.collection.objects.link(o); return o
def kerbal(at):
    """at = matrix from (side to the left seen from behind = -x, ahead = y, up = z) of the eyes to the world."""
    f = os.environ.get('KERBACH_KERBAL_BELOW' if DOWN and LOW else 'KERBACH_KERBAL')
    if f:
        z = np.load(f, allow_pickle=True)
        for n in z['names']: o = add(str(n), [at@V(p) for p in z[f'{n}_v']], [tuple(int(i) for i in t) for t in z[f'{n}_t']], plain(str(n), z[f'{n}_c'])); 
        return
    P, T = crew_fit.head(); s = plain('kerbal', (.30, .52, .16)); add('Head', [at@V((-x, a, u)) for x, u, a in P], T, s); n = 20
    B = [(.17*math.sin(math.pi*j/n)*math.cos(2*math.pi*i/n), -.09+.13*math.sin(math.pi*j/n)*math.sin(2*math.pi*i/n), -.33+.19*math.cos(math.pi*j/n)) for j in range(n+1) for i in range(n)]; add('Body', [at@V(p) for p in B], [t for j in range(n) for i in range(n) for p, q in [(j*n+i, j*n+(i+1) % n)] for t in ((p, q, q+n), (p, q+n, p+n))], plain('cloth', (.30, .25, .15)))
    for x in (-.062, .062): bpy.ops.mesh.primitive_uv_sphere_add(radius=.042, location=at@V((x, .012, .0))); bpy.context.object.data.materials.append(plain('eye', (.9, .9, .9), .2)); bpy.context.object.data.shade_smooth(); bpy.ops.mesh.primitive_uv_sphere_add(radius=.016, location=at@V((x, .046, .0))); bpy.context.object.data.materials.append(plain('pupil', (.01, .01, .01), .2))
def scene(id, yaw, pitch, hide, cam_at, belly=False):
    bpy.ops.wm.read_factory_settings(use_empty=True); S = bpy.context.scene; mu = Mu().read(f'{d}/{id}.mu'); mats, place = {}, {}; name = re.search(r'name = kerbachTurret_(\w+)', open(f'{d}/{id}.cfg').read()); f = name and f'{d}/../Spaces/turret_iva_{name[1]}.cfg'; more = f and re.search(r'kerbachCrewTop = (.+)', open(f).read()); more = tuple(map(float, more[1].split(','))) if more else (0, 0)
    def walk(m, up):
        t = m.transform
        if t.name in hide: return
        w = up@Matrix.Translation(t.localPosition)@Q(t.localRotation).to_matrix().to_4x4()@{'yawTransform': Matrix.Rotation(-math.radians(yaw), 4, 'Z'), 'pitchTransform': Matrix.Rotation(math.radians(pitch), 4, 'X'), 'GunnerSeat': Matrix.Rotation(0 if DOWN else math.pi, 4, 'Y'), 'GunnerChair': Matrix.Translation((0, 0, 0) if DOWN else (0, more[1], more[0]))}.get(t.name, Matrix()); place[t.name] = w; mesh = getattr(m, 'shared_mesh', None)
        if mesh and hasattr(m, 'renderer') and not hasattr(m, 'collider'):
            q = mu.materials[m.renderer.materials[0]]; tex = mu.textures[q.textureProperties['_MainTex'].index].name.removesuffix('.png')
            if tex not in mats: mats[tex] = material(d, tex, q.shaderName)
            o = add(t.name, mesh.verts, [x for s in mesh.submeshes for x in s], mats[tex]); u = o.data.uv_layers.new()
            for l, k in zip(o.data.loops, u.data): k.uv = mesh.uvs[l.vertex_index][:2]
            o.data.normals_split_custom_set_from_vertices([V(n) for n in mesh.normals]); o.data.transform(w)
        for c in m.children: walk(c, w)
    walk(mu.obj, Matrix()); c = f and re.search(r'kerbachCrewAt = (\w+), (.+)', open(f).read())
    low = DOWN and f and re.search(r'kerbachCrewBelow = (.+)', open(f).read()); global LOW; LOW = bool(low)
    if low: x, u, a, lean, _ = map(float, low[1].split(',')); kerbal(place[c[1]]@Matrix.Translation((-x, a, u))@Matrix.Rotation(math.pi, 4, 'Y')@Matrix.Rotation(-math.radians(lean), 4, 'X'))      # upright under a belly
    elif c: x, u, a = map(float, c[2].split(',')); u, a = (u, a) if DOWN else (u+more[0], a+more[1]); kerbal(place[c[1]]@Matrix.Translation((-x, a, u)))
    n = 64; r = 1.05; add('Fuselage', [(r*math.sin(2*math.pi*i/n), y, r*math.cos(2*math.pi*i/n)-r) for y in (-3, 3) for i in range(n)], [(i, (i+1) % n, n+(i+1) % n, n+i) for i in range(n)], plain('skin', (.42, .43, .45), .45))
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); S.collection.objects.link(cam); S.camera = cam; p = V(cam_at[:3]); t = V((0, 0 if len(cam_at) < 5 else cam_at[4], .20)); cam.data.lens = cam_at[3]; cam.data.clip_start = .02; f = (t-p).normalized(); s = f.cross(V((0, 0, -1 if DOWN else 1))).normalized(); cam.matrix_world = Matrix.Translation(p)@Matrix((s, s.cross(f), -f)).transposed().to_4x4()
    for e, v in ((2.3, (-.6, .5, 1.1)), (.6, (.8, -.6, .3))): l = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); l.data.energy = e; l.data.angle = .1; l.rotation_euler = V((v[0], v[1], v[2]*(-.15 if DOWN else 1))).normalized().to_track_quat('Z', 'Y').to_euler(); S.collection.objects.link(l)
    S.world = bpy.data.worlds.new('w'); S.world.use_nodes = True; S.world.node_tree.nodes['Background'].inputs[0].default_value = (.34, .42, .54, 1); S.render.engine = 'CYCLES'; S.cycles.samples = 20; S.cycles.use_denoising = True; S.cycles.transparent_max_bounces = 16; S.view_settings.view_transform = 'Standard'; S.render.resolution_x, S.render.resolution_y = W, H; S.render.filepath = f'/tmp/_t{os.getpid()}.png'; bpy.ops.render.render(write_still=True); return Image.open(S.render.filepath).convert('RGB')
if __name__ == '__main__':
    cams = [(-1.25, 1.9, .95, 58), (1.6, -1.55, 1.05, 58)]; DOWN = what[0] == 'belly' and bool(what.pop(0))
    if what[0].startswith('photo:'): cams = [tuple(map(float, what.pop(0)[6:].split(',')))]
    sheet = Image.new('RGB', (W*len(cams), H*len(what)))
    for j, q in enumerate(what):
        id, aim, hide = (q+'::').split(':')[:3]; y, p = map(float, (aim or '0,0').split(','))
        for i, c in enumerate(cams): sheet.paste(scene(id, y, p, hide.split('+') if hide else ['TurretDome2'], c), (i*W, j*H))
    sheet.save(out, quality=92)
