"""Renders the finished .mu itself, read back with yj93_mufile.py and posed with the clips stored in it, so the pictures show what is in the game file.
Run: yj93_preview.py PART_DIR OUT_DIR SAMPLES WIDTH HEIGHT look/view[:mode:throttle][,...]   look is bare, cowl, alt (the XB-70 cowl), pod (the NB-58A pod) or row (six of those side by side);   mode is dry or wet; the file is view_mode_throttle.png"""
import bpy, sys, math, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import yj93_mufile as mufile
from mathutils import Vector, Matrix, Quaternion
D, OUTD, SAMPLES, W, H = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4]), int(sys.argv[5]); want = sys.argv[6].split(','); NAME = 'yj93'
os.makedirs(OUTD, exist_ok=True); F = mufile.read(f'{D}/{NAME}.mu'); assert F['leftover'] == 0
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
M = Matrix(((1, 0, 0, 0), (0, 0, 1, 0), (0, 1, 0, 0), (0, 0, 0, 1))); Mi = M.inverted()       # Blender -> Unity and back
GL = []
def mat(m):
    x = bpy.data.materials.new(m['name']); x.use_nodes = True; N, L = x.node_tree.nodes, x.node_tree.links; p = N['Principled BSDF']; x.use_backface_culling = True
    def t(k, nc=False):
        n = N.new('ShaderNodeTexImage'); n.image = bpy.data.images.load(os.path.abspath(f"{D}/{F['textures'][m['props'][k][1][0]][0]}.png"), check_existing=True); n.image.alpha_mode = 'CHANNEL_PACKED'
        if nc: n.image.colorspace_settings.name = 'Non-Color'
        return n
    d = t('_MainTex'); L.new(d.outputs[0], p.inputs['Base Color']); n = t('_BumpMap', True); q = N.new('ShaderNodeNormalMap'); L.new(n.outputs[0], q.inputs['Color']); L.new(q.outputs[0], p.inputs['Normal'])
    mr = N.new('ShaderNodeMapRange'); mr.inputs[1].default_value = .1; mr.inputs[2].default_value = .7; mr.inputs[3].default_value = .8; mr.inputs[4].default_value = .33; L.new(d.outputs[1], mr.inputs[0]); L.new(mr.outputs[0], p.inputs['Roughness'])
    mm = N.new('ShaderNodeMapRange'); mm.inputs[1].default_value = .45; mm.inputs[2].default_value = .62; mm.inputs[4].default_value = .55; L.new(d.outputs[1], mm.inputs[0]); L.new(mm.outputs[0], p.inputs['Metallic'])
    if '_Emissive' in m['props']:
        g, tint = t('_Emissive'), N.new('ShaderNodeMix'); tint.data_type = 'RGBA'; tint.blend_type = 'MULTIPLY'; tint.inputs[0].default_value = 1; L.new(g.outputs[0], tint.inputs[6]); L.new(tint.outputs[2], p.inputs['Emission Color']); GL.append((tint, p))
    return x
mats = [mat(m) for m in F['materials']]; NODES = {}
def visit(n, parent, path):
    if n['name'] == F['root']['name'] and parent is None: path = ''
    NODES[path] = [n, parent, dict(pos=list(n['pos']), rot=list(n['rot'])), None]
    if 'mesh' in n:
        m = n['mesh']; key = id(m); me = bpy.data.meshes.new(n['name']); B = lambda v: Mi.to_3x3() @ Vector(v)
        me.from_pydata([B(v) for v in m['verts']], [], [(a, c, b) for a, b, c in m['tris']]); uv = me.uv_layers.new(name='uv'); uv.data.foreach_set('uv', [x for l in me.loops for x in m['uv'][l.vertex_index]])
        me.polygons.foreach_set('use_smooth', [True]*len(me.polygons)); me.normals_split_custom_set_from_vertices([B(v) for v in m['normals']]); me.materials.append(mats[n['materials'][0]])
        NODES[path][3] = bpy.data.objects.new(n['name'], me); sc.collection.objects.link(NODES[path][3])
    for c in n['children']: visit(c, path, (path+'/' if path else '')+c['name'])
visit(F['root'], None, '')
CL = {c['name']: (p, c) for p, (n, *_) in NODES.items() for c in n.get('anim', [])}
def value(keys, t):
    for a, b in zip(keys, keys[1:]):
        if t <= b[0]: h = b[0]-a[0]; x = (t-a[0])/h; return (2*x**3-3*x*x+1)*a[1]+(x**3-2*x*x+x)*h*a[3]+(-2*x**3+3*x*x)*b[1]+(x**3-x*x)*h*b[2]
    return keys[-1][1]
def setpose(mode, t):
    P = {k: dict(pos=list(v[0]['pos']), rot=list(v[0]['rot'])) for k, v in NODES.items()}; glow = [0, 0, 0]
    if mode:
        base, c = CL['YJ93Nozzle'+mode.capitalize()]
        for cv in c['curves']: a, b = cv['prop'].split('.'); P[f"{base}/{cv['path']}"]['pos' if 'Pos' in a else 'rot']['xyzw'.index(b)] = value(cv['keys'], t)
        if mode == 'wet': glow = [value(cv['keys'], t) for cv in CL['YJ93Heat'][1]['curves'][:3]]
    def world(p):
        x = P[p]; q = x['rot']; L = Matrix.Translation(x['pos']) @ Quaternion((q[3], q[0], q[1], q[2])).to_matrix().to_4x4(); par = NODES[p][1]; return L if par is None else world(par) @ L
    for p, v in NODES.items():
        if v[3]: v[3].matrix_world = Mi @ world(p) @ M
    for tint, p in GL: tint.inputs[7].default_value = (*glow, 1); p.inputs['Emission Strength'].default_value = 1.7 if mode == 'wet' else 0
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; N, L = w.node_tree.nodes, w.node_tree.links; bg = N['Background']
tc, sx, rp = N.new('ShaderNodeTexCoord'), N.new('ShaderNodeSeparateXYZ'), N.new('ShaderNodeValToRGB'); L.new(tc.outputs['Generated'], sx.inputs[0]); ad = N.new('ShaderNodeMapRange'); ad.inputs[1].default_value = -1; L.new(sx.outputs[1], ad.inputs[0]); L.new(ad.outputs[0], rp.inputs[0]); L.new(rp.outputs[0], bg.inputs[0])
e = rp.color_ramp.elements; e[0].color = (.10, .095, .09, 1); e[1].color = (.80, .87, .96, 1); q = e.new(.5); q.color = (.32, .34, .36, 1); q = e.new(.56); q.color = (.56, .61, .66, 1); bg.inputs[1].default_value = .85
def light(d, energy, size, tgt, col=(1, 1, 1)):
    l = bpy.data.lights.new('l', 'AREA'); l.energy = energy; l.size = size; l.color = col; o = bpy.data.objects.new('l', l); o.location = d; o.rotation_euler = (Vector(tgt)-Vector(d)).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(o); return o
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam
V = dict(pright=((-13, .9, .4), (0, 0, .4), 50), pfront=((-5.2, .3, 9.6), (0, -.05, 1.35), 50), pleft=((6.2, 1.9, 8.4), (0, 0, 1.0), 48), plow=((-3.4, -2.6, 8.6), (0, -.1, 2.6), 58), prear=((-5.4, 1.7, -7.0), (0, 0, .1), 46), pmouth=((-1.6, -.3, 8.8), (0, .02, 4.0), 75), rrear=((7.5, 2.6, -11.5), (0, 0, -1.2), 42), rlow=((6.5, -3.2, -10.5), (0, 0, -1.0), 42), rfront=((-8.5, 3.6, 12.5), (0, 0, 1.0), 42), alow=((4.2, -2.6, -6.6), (0, 0, -.2), 46), cfront34=((-6.2, 2.0, 7.2), (0, -.05, .45), 47), crear34=((5.2, 1.9, -7.6), (0, 0, -.1), 47), cfront=((-1.5, .6, 10.5), (0, 0, 3.6), 88), cright=((-12, 1.0, .45), (0, 0, .45), 58), right=((-12, 1.0, 0), (0, -.06, 0), 66), left=((12, 1.0, 0), (0, -.06, 0), 66), front34=((-5.3, 1.7, 6.4), (0, -.08, .55), 54), rear34=((-4.6, 1.5, -7.0), (0, 0, -.65), 52), rear34l=((4.6, 1.5, -7.0), (0, 0, -.65), 52),
         front=((-.8, .35, 9), (0, -.10, 3), 88), rear=((-.9, .45, -9.4), (0, 0, -2.6), 100), nozzle=((-2.1, .75, -5.3), (0, 0, -2.55), 50), comp=((-3.1, .9, 2.4), (0, -.05, 1.75), 50), compl=((3.1, .9, 2.4), (0, -.05, 1.75), 50), under=((-2.6, -3.2, 3.4), (0, -.2, 1.9), 50), mid=((-3.2, .8, .3), (0, 0, -.1), 48), aft=((-3.1, .8, -1.5), (0, 0, -1.55), 48))
sc.render.engine = 'CYCLES'; sc.cycles.samples = SAMPLES; sc.cycles.use_denoising = True; sc.view_settings.view_transform = 'Standard'; sc.render.resolution_x = W; sc.render.resolution_y = H
for item in want:
    look, item = item.split('/'); show = dict(bare='Bare', cowl='Cowl', pod='StraightCowl').get(look, 'AltCowl')
    for n_ in NODES.values():
        if n_[3]: n_[3].hide_render = n_[0]['name'] in ('Bare', 'Cowl', 'AltCowl', 'StraightCowl') and n_[0]['name'] != show
    v, mode, t = (item.split(':')+[None, 0])[:3] if ':' in item else (item, None, 0); setpose(mode, float(t))
    row = []
    for i in range(-3, 3) if look == 'row' else ():               # the engine itself is one of the six: it moves to the middle right place
        for n_ in NODES.values():
            if n_[3] and not n_[3].hide_render: o = bpy.data.objects.new('row', n_[3].data); o.matrix_world = Matrix.Translation((1.5*(i+.5), 0, 0)) @ n_[3].matrix_world; sc.collection.objects.link(o); row.append((o, n_[3]))
    for _, o in row: o.hide_render = True
    p, tg, ln = V[v]; p, tg = Vector(p), Vector(tg); f = (tg-p).normalized(); r = f.cross(Vector((0, 1, 0))).normalized(); u = r.cross(f); cam.matrix_world = Matrix.Translation(p) @ Matrix((r, u, -f)).transposed().to_4x4(); cam.data.lens = ln
    k = min(1.0, (p-tg).length/6); ls = [light(tg - f*4.5*k + u*4.2*k - r*3*k, 620*k*k, 2.6*k, tg, (1, .97, .93)), light(tg + f*2.5*k + u*4*k + r*3.5*k, 480*k*k, 3.0*k, tg, (.86, .92, 1)), light(tg - f*4*k + r*5*k - u*.5*k, 170*k*k, 3*k, tg)]
    sc.view_settings.exposure = -1.0 if look != 'bare' else -.25
    sc.render.filepath = os.path.abspath(f"{OUTD}/{look}_{v}{'_'+mode+'_'+str(t) if mode else ''}.png"); bpy.ops.render.render(write_still=True)
    for l in ls: bpy.data.objects.remove(l)
    for o, _ in row: bpy.data.objects.remove(o)
