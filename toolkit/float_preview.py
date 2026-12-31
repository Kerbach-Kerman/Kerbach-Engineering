"""Pictures of the ready-made floats, from the .json files that plugin/shapes/tests/FloatTests.cs writes when given a folder.
Usage: python float_preview.py SHAPESDIR JSONDIR OUT.png [numbers, comma between] [columns] [samples] [pixels wide] [view: below]      (needs bpy)"""
import sys, json, glob, os
import bpy
from mathutils import Matrix, Vector as V
shapes, src, out = sys.argv[1:4]; files = sorted(glob.glob(src+'/*.json')); arg = lambda i, d: sys.argv[i] if len(sys.argv) > i and sys.argv[i] else d
if arg(4, ''): files = [files[int(i)] for i in sys.argv[4].split(',')]
cols, samples, wide, below = int(arg(5, 3)), int(arg(6, 24)), int(arg(7, 1800)), arg(8, '') == 'below'
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
uni = lambda p: (p[1], p[0], -p[2])                       # the bow to the right; Unity is left-handed, Blender isn't, so x changes places with y
m = bpy.data.materials.new('skin'); m.use_nodes = True; n = m.node_tree.nodes; b = n['Principled BSDF']; t = n.new('ShaderNodeTexImage')
t.image = bpy.data.images.load(os.path.abspath(shapes+'/kerbach_skin.png')); t.image.alpha_mode = 'CHANNEL_PACKED'; m.node_tree.links.new(t.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .42; m.use_backface_culling = True
def add(d, shift):
    if not d['verts']: return
    me = bpy.data.meshes.new('m'); me.from_pydata([uni([a+s for a, s in zip(v, shift)]) for v in d['verts']], [], [(a, b, c) for a, b, c in d['tris']])
    uv = me.uv_layers.new(); idx = [i for f in d['tris'] for i in f]; uv.data.foreach_set('uv', [q for i in idx for q in d['uv'][i]])
    me.normals_split_custom_set_from_vertices([uni(v) for v in d['normals']]); me.materials.append(m)
    o = bpy.data.objects.new('m', me); sc.collection.objects.link(o); return o
data = [json.load(open(f)) for f in files]; cell = 2.12; rows = (len(data)-1)//cols+1; high = 1.5
turn = Matrix.Rotation(-.42 if below else -.5, 4, 'Z')
for k, d in enumerate(data):
    ys = [v[1] for v in d['Skin']['verts']]; long = max(ys)-min(ys); size = 2/long
    for o in [add(d['Skin'], (0, 0, 0)), add(d['Ends'], (0, 0, 0)), add(d['Rudder'], d['hinge'])]:
        if o: o.matrix_world = Matrix.Translation(((k % cols)*cell, 0, -(k//cols)*high))@Matrix.Scale(size, 4)@turn
    c = bpy.data.curves.new('t', 'FONT'); c.body = f"{d['name']}\n{long:.1f} m, {d['volume']:.1f} t of water"; c.size = .1; c.align_x = 'CENTER'; o = bpy.data.objects.new('t', c); sc.collection.objects.link(o)
    o.location = ((k % cols)*cell, -3, -(k//cols)*high-.5+(-1.26 if below else .9)); o.rotation_euler = (1.5708, 0, 0); tm = bpy.data.materials.get('text') or bpy.data.materials.new('text'); tm.use_nodes = True; tm.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (1, 1, 1, 1); c.materials.append(tm)
W, H = cols*cell, rows*high+.1
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); cam.data.type = 'ORTHO'; cam.data.ortho_scale = max(W, H); sc.collection.objects.link(cam); sc.camera = cam
look = V((0, 1, .42 if below else -.3)).normalized(); mid = V(((cols-1)*cell/2, 0, -(rows-1)*high/2-.04)); cam.location = mid-look*60; cam.rotation_euler = look.to_track_quat('-Z', 'Y').to_euler(); cam.data.clip_end = 500
for vec, e in (((-.4, -1, .9), 2.1), ((.8, -.7, -.5), .6)):
    l = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); l.data.energy = e; l.rotation_euler = V(vec).to_track_quat('Z', 'Y').to_euler(); sc.collection.objects.link(l)
sc.world = bpy.data.worlds.new('w'); sc.world.use_nodes = True; g = sc.world.node_tree.nodes['Background'].inputs; g[0].default_value = (.13, .2, .27, 1); g[1].default_value = 1
sc.render.engine = 'CYCLES'; sc.cycles.samples = samples; sc.cycles.use_denoising = False; sc.view_settings.view_transform = 'Standard'
sc.render.resolution_x = wide; sc.render.resolution_y = int(wide*H/W); sc.render.filepath = os.path.abspath(out); bpy.ops.render.render(write_still=True)
