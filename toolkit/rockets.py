"""Air-launched rockets for BDArmory. First one: the American 5-inch HVAR on its two zero-length launching posts.
Usage: python rockets.py OUT/Parts   writes hvar.mu (posts plus rocket, the part) and hvar_flight.mu (the rocket that BDArmory launches, with flame and smoke).
How BDArmory fires it: ModuleWeapon with weaponType = rocket and rocketPod = true looks for an object named exactly "rockets", whose +Z is the
direction of fire, with children rocket_1, rocket_2 ...; firing hides one child and launches the model named by rocketModelPath in the ROCKET node
(hvar.cfg) from the same spot. So both models need the same origin: the middle of the rocket. An unguided rocket needs no MissileLauncher.
Coordinates: x = metres behind the nose, side, up from the centre line. Forward = Unity +Z, up = +Y, hangs from its node_attach (dir 0, 1, 0)."""
import subprocess
from gunkit import *
from rocket_sheet import RECT, W, H, L
R = .0635; TOP = .175                                   # 5 inch body; distance from the centre line up to the wing's skin
PROFILE = [(0, 0), (.004, .011), (.028, .011), (.034, .017), (.100, .031), (.200, .051), (.330, R), (L, R)]
POSTS = (.520, 1.440); FIN = (1.495, 1.695, .1985)       # posts at the bands; fin front, back, half span (15.6 in across)
SEG = 12
P = lambda x, side, up: V((side, L/2-x, up))
def uv(n, u, v): x, y, w, h = RECT[n]; return (x+u*w)/W, 1-(y+v*h)/H
class R_(Mesh):
    def __init__(s): super().__init__(L)
    def face(s, pts, uvs, out):
        n = (pts[1]-pts[0]).cross(pts[2]-pts[0])
        if n.dot(V(out)) < 0: pts, uvs = pts[::-1], uvs[::-1]
        s.quad(list(pts), list(uvs))
def rocket():
    m = R_(); c = lambda j: (math.sin(2*math.pi*j/SEG), math.cos(2*math.pi*j/SEG))          # j = 0 on top, then towards +side
    for (x0, r0), (x1, r1) in zip(PROFILE, PROFILE[1:]):
        for j in range(SEG):
            q = [(P(x, r*c(k)[0], r*c(k)[1]), uv('hvar_body', x/L, 1-k/SEG)) for x, r, k in ((x0, r0, j), (x1, r1, j), (x1, r1, j+1), (x0, r0, j+1))]
            if r0 == 0: q.pop(3)
            a, b = c(j+.5); m.face([v for v, _ in q], [t for _, t in q], (a, .5 if r1 > r0 else 0, b))
    m.face([P(L, R*c(j)[0], R*c(j)[1]) for j in range(SEG)], [uv('hvar_tail', .5+.49*c(j)[0], .5-.49*c(j)[1]) for j in range(SEG)], (0, -1, 0))
    f0, f1, tip = FIN; t = .003
    for k in range(4):                                  # four thin fins, turned 45 degrees to clear the wing
        a = math.radians(45+90*k); o, n = V((math.sin(a), 0, math.cos(a))), V((math.cos(a), 0, -math.sin(a))); f = lambda x, r, s: P(x, 0, 0)+o*r+n*s*t; r0 = R-.004
        for s in (1, -1): m.face([f(f0, r0, s), f(f1, r0, s), f(f1, tip, s), f(f0, tip, s)], [uv('hvar_fin', *z) for z in ((0, 1), (1, 1), (1, 0), (0, 0))], n*s)
        st = [uv('hvar_steel', *z) for z in ((0, 0), (1, 0), (1, 1), (0, 1))]
        m.face([f(f0, r0, 1), f(f0, r0, -1), f(f0, tip, -1), f(f0, tip, 1)], st, (0, 1, 0)); m.face([f(f1, r0, 1), f(f1, r0, -1), f(f1, tip, -1), f(f1, tip, 1)], st, (0, -1, 0))
        m.face([f(f0, tip, 1), f(f0, tip, -1), f(f1, tip, -1), f(f1, tip, 1)], st, o)
    return m
def posts():
    m = R_(); foil = [(-.055, 0), (-.030, .013), (.015, .013), (.060, 0), (.015, -.013), (-.030, -.013)]; lo, hi = R-.006, TOP+.010            # 1 cm into the wing, for curved skins
    for x in POSTS:
        for i, (a, b) in enumerate(zip(foil, foil[1:]+foil[:1])):
            u = [(p[0]+.055)/.115 for p in (a, b)]
            m.face([P(x+a[0], a[1], lo), P(x+b[0], b[1], lo), P(x+b[0], b[1], hi), P(x+a[0], a[1], hi)], [uv('hvar_post', *z) for z in ((u[0], 1), (u[1], 1), (u[1], 0), (u[0], 0))], (a[1]+b[1], -(a[0]+b[0])*.2, 0))
        m.face([P(x+a, b, hi) for a, b in foil], [uv('hvar_steel', .5, .5)]*6, (0, 0, 1))
    return m
def material():
    mat = bpy.data.materials.new('kerbach_rockets'); p = mat.mumatprop; p.shaderName = 'KSP/Specular'
    for g in (p.texture, p.color, p.float2, p.float3, p.vector): g.properties.clear()
    i = p.texture.properties.add(); i.name, i.tex, i.type = '_MainTex', 'kerbach_rockets', 0
    for n, c in (('_Color', (1, 1, 1, 1)), ('_SpecColor', (.4, .4, .4, 1))): i = p.color.properties.add(); i.name, i.value = n, c
    i = p.float3.properties.add(); i.name, i.value = '_Shininess', .3; return mat
def save(root, path):
    bpy.context.view_layer.update(); bpy.context.view_layer.objects.active = root; print(bpy.ops.export_object.ksp_mu(filepath=path))
def exhaust(path, k=1.):
    """k scales the pictures for thinner rockets. Flame that travels with the rocket and a trail of smoke that stays behind; BDArmory stops both when the motor burns out."""
    mu = Mu().read(path); base = len(mu.materials)
    for k, (name, shader, col) in enumerate((('kerbach_flash', 'KSP/Particles/Additive', (.5, .5, .5, .5)), ('kerbach_smoke', 'KSP/Particles/Alpha Blended', (.5, .5, .5, .5)))):
        a = MuMaterial(); a.name, a.shaderName = name, shader; a.colorProperties = {'_TintColor': col}; a.vectorProperties = {}; a.floatProperties2 = {}; a.floatProperties3 = {'_InvFade': 1.0}
        t = MuTexture(); t.name, t.type = name, 0; mu.textures.append(t); x = MuMatTex(); x.index, x.scale, x.offset = len(mu.textures)-1, (1., 1.), (0., 0.); a.textureProperties = {'_MainTex': x}; mu.materials.append(a)
    k_ = k
    def emitter(k, world, size, energy, emission, vel, rnd, cols, grow):
        p = MuParticles(); z = (0., 0., 0.)
        p.emit = 1; p.shape = 0; p.shape3d = (.03, .03, .03); p.shape2d = (1., 1.); p.shape1d = 1.; p.color = (1.,)*4; p.useUorldSpace = world; p.size = tuple(k_*v for v in size); p.energy = energy; p.emission = emission
        p.worldVelocity = z; p.localVelocity = vel; p.rndVelocity = rnd; p.emitterVelocityScale = .05; p.angularVelocity = 0.; p.rndAngularVelocity = .05; p.rndRotation = 1; p.doesAnimateColor = 1
        p.colorAnimation = cols; p.worldRotationAxis = p.localRotationAxis = p.rndForce = p.force = z; p.sizeGrow = grow; p.damping = 1.; p.castShadows = p.recieveShadows = 0
        p.lengthScale = p.velocityScale = 0.; p.maxParticleSize = 1.; p.particleRenderMode = 0; p.uvAnimation = (1, 1, 1); p.count = base+k; return p          # count is the material's number
    g = lambda c, a: (c, c, c, a)
    kinds = dict(Flame=emitter(0, 0, (.28, .42), (.05, .10), (60, 80), (0., -16., 0.), (.3, 1., .3), [(1., .97, .85, 1.), (1., .85, .5, .9), (1., .65, .25, .7), (1., .45, .12, .4), (.8, .3, .1, 0.)], .4),
                 Smoke=emitter(1, 1, (.9, 1.3), (.9, 1.5), (12, 18), (0., 0., 0.), (.3, .3, .3), [g(.80, .34), g(.82, .26), g(.85, .17), g(.88, .08), g(.9, 0.)], 1.6))
    def walk(o):
        if o.transform.name in kinds: o.light = Emitter(kinds.pop(o.transform.name))
        for c in o.children: walk(c)
    walk(mu.obj); assert not kinds; mu.write(path)
def build(which, out):
    root, _ = start(which); mat = material(); m = rocket()
    if which == 'hvar':
        rack = empty('rockets', parent=root); o = m.obj('rocket_1', mat, rack); p = posts().obj('Posts', mat, o); base = empty('Hulls', parent=root)          # the posts hang on rocket_1, so BDArmory hides them with it (User took posts left behind for lost fins)
        print('triangles', len(o.data.polygons), '+', len(p.data.polygons), [round(d, 3) for d in o.dimensions])
        hull(base, 'RocketHull', [P(x, r*math.sin(a), r*math.cos(a)) for x, r in ((0, .012), (.33, R), (L, R)) for a in (math.pi/4*j for j in range(8))], L)       # stays when the rocket is gone, like BDArmory's pods
        for i, x in enumerate(POSTS): hull(base, f'PostHull{i+1}', [P(x+a, b, z) for a, b in ((-.055, 0), (0, .013), (.06, 0), (0, -.013)) for z in (R-.006, TOP)], L)
        save(root, f'{out}/hvar.mu')
    else:
        m.obj('Rocket', mat, root); empty('Flame', P(L+.05, 0, 0), parent=root); empty('Smoke', P(L+1.0, 0, 0), parent=root); save(root, f'{out}/hvar_flight.mu'); exhaust(f'{out}/hvar_flight.mu')
if __name__ == '__main__':                              # the .mu add-on can only be started once, so each model gets its own run
    if len(sys.argv) > 2: build(sys.argv[2], sys.argv[1])
    else: [subprocess.run([sys.executable, __file__, sys.argv[1], w], check=True) for w in ('hvar', 'hvar_flight')]
