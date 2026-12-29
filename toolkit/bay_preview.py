"""Pictures of the procedural bays with their doors closed, on the way and open.
Usage: python bay_preview.py SHAPESDIR OUT.jpg BAY.json...      (cargo_bay.json and bomb_bay.json from plugin/shapes/build.sh, harder ones from
tests/BayTests.cs with a second folder; needs bpy)"""
import sys, json, os, math
import bpy
from mathutils import Matrix, Vector as V
shapes, out, files = sys.argv[1], sys.argv[2], sys.argv[3:]
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
uni = lambda p: V((-p[0], -p[2], p[1]))                 # Unity's left-handed axes to Blender's: belly at -y, front at +z; laid down below
def mat(name, image):
    m = bpy.data.materials.new(name); m.use_nodes = True; n = m.node_tree.nodes; b = n['Principled BSDF']; t = n.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.abspath(image)); t.image.alpha_mode = 'CHANNEL_PACKED'
    m.node_tree.links.new(t.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .5
    # KSP draws only the front of a face: so here too
    x, g, c, o = n.new('ShaderNodeMixShader'), n.new('ShaderNodeNewGeometry'), n.new('ShaderNodeBsdfTransparent'), n['Material Output']; k = m.node_tree.links
    k.new(g.outputs['Backfacing'], x.inputs[0]); k.new(b.outputs[0], x.inputs[1]); k.new(c.outputs[0], x.inputs[2]); k.new(x.outputs[0], o.inputs['Surface']); return m
skin = mat('skin', shapes+'/kerbach_skin.png')
def add(m, matrix):
    me = bpy.data.meshes.new('m'); me.from_pydata([uni(v) for v in m['verts']], [], [(a, c, b) for a, b, c in m['tris']])
    uv = me.uv_layers.new(); idx = [i for a, b, c in m['tris'] for i in (a, c, b)]; uv.data.foreach_set('uv', [q for i in idx for q in m['uv'][i]])
    me.normals_split_custom_set_from_vertices([uni(v) for v in m['normals']]); me.materials.append(skin)
    o = bpy.data.objects.new('m', me); sc.collection.objects.link(o); o.matrix_world = matrix
for n, f in enumerate(files):
    d = json.load(open(f)); top = 'cargo' in f; rear = 'rear' in os.path.basename(f)      # doors at the rear end: seen from behind
    for k, angle in enumerate((0, 45, 95)):
        # the front to the right and a little nearer, the side with the doors half towards the camera
        front, near = V((.9, -.436, 0)), V((-.436, -.9, 0)); belly = near*.77+V((0, 0, .64 if top else -.64)); belly = -belly if top else belly
        if rear: front, belly = V((.62, .76, .19)).normalized(), V((0, 0, -1)); belly = (belly-front*belly.dot(front)).normalized()
        base = Matrix.Translation(((k-1)*6, 0, -n*4))@Matrix((-belly.cross(front), -belly, front)).transposed().to_4x4()
        # a closed end is two plates in one place, one for each side: a hair apart here, or they flicker
        d['Ends']['verts'] = [[a+.0015*b for a, b in zip(v, q)] for v, q in zip(d['Ends']['verts'], d['Ends']['normals'])]
        for name in ('Skin', 'Ends'): add(d[name], base)
        for door in d['doors']:
            p, a = uni(door['pivot']), uni(door['axis'])
            # the mirror from Unity's axes to Blender's turns the way round
            if door.get('way'):                               # a folding door: moves as well as turns
                *s, t = door['way'][(0, len(door['way'])*11//20, -1)[k]]; add(door['Door'], base@Matrix.Translation(p+uni(s))@Matrix.Rotation(math.radians(-t), 4, a)@Matrix.Translation(-p)); continue
            add(door['Door'], base@Matrix.Translation(p)@Matrix.Rotation(math.radians(-angle*((110 if door.get('second') else 75 if 'ramp' in f or 'door' in f else 110)/95 if rear else 1)), 4, a)@Matrix.Translation(-p))
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = 'ORTHO'; cam.data.ortho_scale = 18; mid = -(len(files)-1)*2; cam.location = (0, -30, mid); cam.rotation_euler = (math.radians(90), 0, 0)
for rot, e in (((50, 0, -30), 2.1), ((110, 0, 30), 1.6)):
    l = bpy.data.objects.new('l', bpy.data.lights.new('l', 'SUN')); l.data.energy = e; l.rotation_euler = [math.radians(x) for x in rot]; sc.collection.objects.link(l)
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.45, .5, .56, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .7
sc.render.engine = 'CYCLES'; sc.cycles.samples = 48; sc.cycles.use_denoising = False; sc.render.resolution_x = 1800; sc.render.resolution_y = int(1800*4*len(files)/18)
sc.view_settings.view_transform = 'Standard'; sc.render.image_settings.file_format = 'JPEG'; sc.render.image_settings.quality = 88; sc.render.filepath = os.path.abspath(out); bpy.ops.render.render(write_still=True)
