"""Pictures of the ready-made landing gears, from the .json files that tests/GearTests.cs writes: each folded out, on its way, and in, the last seen from below.
Usage: python gear_preview.py GEARDIR SHAPESDIR JSONDIR OUT.png [numbers, comma between] [columns] [view: x,y,z of the camera, minus y in front]      (needs bpy)"""
import sys, json, glob, os
import bpy, numpy as np
from mathutils import Matrix, Vector as V
gear, shapes, src, out = sys.argv[1:5]; files = sorted(glob.glob(src+'/*.json'))
if len(sys.argv) > 5 and sys.argv[5]: files = [files[int(i)] for i in sys.argv[5].split(',')]
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
uni = lambda p: (-p[0], -p[2], p[1])                      # Unity's left-handed axes to Blender's, the front of the gear towards the camera
def mat(name, image, rough):
    m = bpy.data.materials.new(name); m.use_nodes = True; n = m.node_tree.nodes; b = n['Principled BSDF']; t = n.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.abspath(image)); t.image.alpha_mode = 'CHANNEL_PACKED'
    m.node_tree.links.new(t.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = rough; m.use_backface_culling = True; return m
metal, skin = mat('metal', gear+'/kerbach_gear.png', .45), mat('skin', shapes+'/kerbach_skin_plain.png', .5)
plain = bpy.data.materials.new('wing'); plain.use_nodes = True; plain.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.32, .42, .5, 1)
def add(name, m, place, at):
    if not m['verts']: return
    me = bpy.data.meshes.new(name); me.from_pydata([uni(v) for v in m['verts']], [], [(a, c, b) for a, b, c in m['tris']])
    uv = me.uv_layers.new(); idx = [i for a, b, c in m['tris'] for i in (a, c, b)]
    if len(me.loops) == len(idx): uv.data.foreach_set('uv', [q for i in idx for q in m['uv'][i]])
    me.normals_split_custom_set_from_vertices([uni(v) for v in m['normals']]); me.materials.append(skin if name.endswith('Skin') else metal)
    o = bpy.data.objects.new(name, me); sc.collection.objects.link(o)
    p, x, y, z = (V(uni(q)) for q in place)
    # columns: where Blender's x, y, z of the piece go (x and y are minus Unity's x and z)
    o.matrix_world = Matrix.Translation(V(at)+p)@Matrix((-x, -z, y)).transposed().to_4x4()
cols = int(sys.argv[6]) if len(sys.argv) > 6 else 4
data = [json.load(open(f)) for f in files]
cell = 2.0
for n, d in enumerate(data):
    cx, cz = (n % cols)*cell*2.0, -(n//cols)*cell
    for k, (pose, dx) in enumerate(zip((d['poses'][0], d['poses'][-1]), (0, cell*.95))):
        tip = Matrix() if k == 0 else Matrix.Rotation(np.radians(-62), 4, 'X')
        before = set(sc.collection.objects)
        for name, m in d['pieces'].items(): name == 'Tucked' and k == 0 or add(name, m, pose[name], (0, 0, 0))
        w = bpy.data.meshes.new('wing'); s = cell*.36*max(d['height'], .9)/1.35; w.from_pydata([(-s, -s, 0), (s, -s, 0), (s, s, 0), (-s, s, 0)], [], [(0, 3, 2, 1)]); w.materials.append(plain); o = bpy.data.objects.new('wing', w); sc.collection.objects.link(o)
        for o in set(sc.collection.objects)-before: o.matrix_world = Matrix.Translation((cx+dx, 0, cz-(cell*.35 if k else 0)))@tip@Matrix.Scale(1.35/max(d['height'], .9), 4)@o.matrix_world
rows = (len(data)-1)//cols+1; W, H = cols*cell*2, rows*cell+cell*.45
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); cam.data.type = 'ORTHO'; cam.data.ortho_scale = max(W, H); sc.collection.objects.link(cam); sc.camera = cam
d = V([float(q) for q in sys.argv[7].split(',')] if len(sys.argv) > 7 else (-.6, -1, -.12)).normalized(); mid = V((W/2-cell*.55, 0, -H/2+cell*.35)); cam.location = mid+d*200; cam.data.clip_end = 1000; cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
for vec, e in (((-.5, -1, .6), 3), ((.7, -.8, -.5), 1.6)):
    l = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); l.data.energy = e; l.rotation_euler = V(vec).to_track_quat('Z', 'Y').to_euler(); sc.collection.objects.link(l)
sc.world = bpy.data.worlds.new('w'); sc.world.use_nodes = True; sc.world.node_tree.nodes['Background'].inputs[0].default_value = (.5, .53, .57, 1); sc.world.node_tree.nodes['Background'].inputs[1].default_value = .7
sc.render.engine = 'CYCLES'; sc.cycles.samples = 16; sc.cycles.use_denoising = False; sc.view_settings.view_transform = 'Standard'
sc.render.resolution_x = 1600; sc.render.resolution_y = int(1600*H/W); sc.render.filepath = os.path.abspath(out); bpy.ops.render.render(write_still=True)
