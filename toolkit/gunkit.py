"""Shared by the guns. Builds in jetkit's frame (x = metres behind the muzzle, sideways, up) and turns the result
so that the barrel points along Unity -Z with +Y up, the way BDArmory's own guns are laid out."""
import os
from jetkit import *
from io_object_mu.mu import Mu, MuEnum, MuParticles, MuMaterial, MuMatTex, MuTexture
PIVOT = 1.0                                             # where the flexible gun is held, behind the muzzle
LENGTH = 1.43                                           # AN/M2 with the 36 inch barrel
GUN = M.Rotation(math.pi/2, 4, 'X')                     # forward = Blender -Y
AIM = M(((-1, 0, 0, 0), (0, 0, 1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))      # forward = local +Y, for children of a turned empty

class G(Mesh):
    """Square coordinates: every x, r, a means (behind the muzzle, sideways, up). ring() is for round parts on the bore."""
    flat = True
    def p(s, x, r, a): return V((r, a, s.L/2-x)) if s.flat else Mesh.p(s, x, r, a)
    def frame(s, x, r, a, spin=0): return M.Translation(V((r, a, s.L/2-x)))@M.Rotation(math.radians(spin), 4, 'Y') if s.flat else Mesh.frame(s, x, r, a, spin)
    def ring(s, f, *a, **k): s.flat = False; getattr(s, f)(*a, **k); s.flat = True
    def post(s, band, pts, x=0, side=0, seg=24, **k):
        """Lathe round an upright axis: pts = [(height, radius), ...] from the top down."""
        s.lathe(band, [(-h, r) for h, r in pts], seg, at=M.Translation(V((side, 0, s.L/2-x)))@M.Rotation(-math.pi/2, 4, 'X'), **k)
    def put(s, name, mat, parent, turn): s.v = [turn@q for q in s.v]; return s.obj(name, mat, parent)

def holes(m, x0, x1, n, r0, r1):
    """Cooling holes of the barrel jacket: dark discs in staggered rows."""
    for i in range(n):
        x = x0+(x1-x0)*i/(n-1); r = r0+(r1-r0)*i/(n-1)+.0008; w = .0085
        for k in range(6):
            f = Mesh.frame(m, x, r, 60*k+30*(i % 2)); pts = [f@V((w*math.cos(t), -(w*math.cos(t))**2/(2*r), w*math.sin(t))) for t in (math.pi/4*j for j in range(8))]
            m.quad(pts[::-1], [m.sw('black', .5+.1*math.cos(j), .5+.1*math.sin(j)) for j in range(8)])

R = lambda x: .0225+(x-.045)/.59*.0065                  # the jacket tapers towards the muzzle
def muzzle(m, x1):
    """Muzzle and the front of the jacket, back to x1."""
    m.ring('lathe', 'dark', [(.05, 0), (.05, .0065), (0, .0068)][::-1], 14); m.ring('lathe', 'steel', [(0, .0068), (0, .0135), (.004, .0155), (.045, .0155)], 18, v=(0, .3))
    m.ring('lathe', 'cast', [(.045, .0155), (.045, R(.045)-.002), (.048, R(.045)), (x1, R(x1))], 20, v=(0, .8))
def jacket(m, x0):
    """The rest of the jacket and the sleeve that screws into the receiver."""
    m.ring('lathe', 'cast', [(x0, R(x0)), (.635, R(.635))], 20, v=(.1, .9), uo=.3)
    m.ring('lathe', 'cast', [(.635, .028), (.635, .037), (.640, .040), (.770, .040), (.778, .036)], 24, v=(0, .6), uo=.6)
    for s in (1, -1): m.cyl('iron', .745, s*.040, 0, .012, .012, 'around', 12, bev=.002)
def receiver(m):
    B = m.box
    B('black', 1.068, 0, .006, (.068, .140, .588), .004)                               # side plates and body
    B('black', .800, 0, 0, (.080, .098, .050), .006)                                   # trunnion block
    B('black', .955, 0, .079, (.076, .020, .270), .006); B('black', 1.225, 0, .078, (.060, .012, .262), .004)      # feed cover, top plate
    B('iron', .835, 0, .092, (.050, .012, .022), .003); B('iron', 1.075, 0, .092, (.030, .010, .030), .003)          # cover hinge and latch
    for s in (1, -1):
        B('dark', .915, s*.0345, .045, (.004, .042, .105), .001)                       # feed opening
        B('iron', .915, s*.039, .070, (.012, .006, .118), .002); B('iron', .915, s*.039, .020, (.012, .006, .118), .002)
        B('iron', 1.068, s*.035, -.055, (.005, .016, .580), .001); B('iron', 1.230, s*.035, .066, (.005, .012, .250), .001)       # riveted rails
        for k in range(9): m.cyl('iron', .80+.0655*k, s*.0385, -.055, .0045, .004, 'around', 6, bev=.001)
        for k in range(4): m.cyl('iron', 1.13+.065*k, s*.0385, .066, .0040, .004, 'around', 6, bev=.001)
        B('dark', 1.225, s*.0345, .010, (.003, .010, .170), .001)                      # charging slot
    B('iron', 1.150, .046, .010, (.022, .012, .016), .003); m.cyl('iron', 1.150, .068, .010, .008, .036, 'around', 8, bev=.002)       # charging handle
    B('black', 1.368, 0, .004, (.072, .136, .016), .004)                               # back plate
def fixed_back(m): m.cyl('iron', 1.402, 0, .025, .019, .056, 'along', 14, bev=.004)
def grips(m):
    m.cyl('iron', 1.402, 0, .025, .019, .056, 'along', 14, bev=.004)
    for y in (.062, -.050): m.box('iron', 1.428, 0, y, (.150, .012, .020), .003); m.box('iron', 1.402, 0, y, (.030, .012, .050), .003)
    for s in (1, -1): m.cyl('black', 1.428, s*.066, .006, .0145, .104, 'out', 10, bev=.004)
    m.box('iron', 1.392, 0, -.012, (.050, .012, .026), .003)                           # trigger
def sights(m):
    m.box('iron', .700, 0, .066, (.006, .056, .010), .001); m.cyl('brass', .700, 0, .150, .005, .010, 'along', 8, bev=.001); m.pipe('iron', [(.700, 0, .09), (.700, 0, .150)], .0022, 5)
    m.pipe('iron', [(1.270, 0, .080), (1.270, 0, .108)], .004, 6)
    for r in (.042, .018): m.pipe('iron', [(1.270, r*math.cos(t), .150+r*math.sin(t)) for t in (math.pi/8*k for k in range(17))], .0024, 5, 1)
    for a in (0, 90): c, q = (.042, 0) if a == 0 else (0, .042); m.pipe('iron', [(1.270, -c, .150-q), (1.270, c, .150+q)], .0014, 4)

def points(parent, x, y=0, turn=180, L=1.7, eject=(1.02, -.075)):
    """The transforms BDArmory looks for by name: +Z of each points where the bullet, flash or shell goes."""
    f = lambda q: L/2-q
    s = -1 if turn else 1
    for n, q in (('fireTransform', x), ('muzzleTransform', x-.16), ('muzzleTransform.001', x-.30)):
        e = empty(n, (0, s*f(q), y), 0, parent); e.rotation_euler = (0, 0, math.radians(turn))
    e = empty('shellEject', (0, s*f(eject[0]), y+eject[1]), 0, parent); e.rotation_euler = (math.radians(-90), 0, 0)       # spent cases drop out of the bottom

class Emitter:
    def __init__(s, p): s.p = p
    def write(s, mu): mu.write_int(MuEnum.ET_PARTICLES); s.p.write(mu)

def particles(path):
    """Add the muzzle flash and smoke that BDArmory fires with every shot; the Blender add-on can't export these."""
    mu = Mu().read(path); base = len(mu.materials)
    def mat(name, shader, tex, col):
        a = MuMaterial(); a.name, a.shaderName = name, shader; a.colorProperties = {'_Color': col}; a.vectorProperties = {}; a.floatProperties2 = {}; a.floatProperties3 = {'_InvFade': 1.0}
        t = MuTexture(); t.name, t.type = tex, 0; mu.textures.append(t); x = MuMatTex(); x.index, x.scale, x.offset = len(mu.textures)-1, (1., 1.), (0., 0.); a.textureProperties = {'_MainTex': x}
        mu.materials.append(a)
    mat('kerbach_flash', 'KSP/Particles/Additive', 'kerbach_flash', (.5, .5, .5, .5)); mat('kerbach_smoke', 'KSP/Particles/Alpha Blended', 'kerbach_smoke', (.25, .25, .25, .25))
    def emitter(k, world, size, energy, emission, shape, vel, rnd, cols, grow, damp):
        p = MuParticles(); z = (0., 0., 0.)
        p.emit = 0; p.shape = 0; p.shape3d = shape; p.shape2d = (1., 1.); p.shape1d = 1.; p.color = (1.,)*4; p.useUorldSpace = world; p.size = size; p.energy = energy; p.emission = emission
        p.worldVelocity = z; p.localVelocity = vel; p.rndVelocity = rnd; p.emitterVelocityScale = .05; p.angularVelocity = 0.; p.rndAngularVelocity = .05; p.rndRotation = 1; p.doesAnimateColor = 1
        p.colorAnimation = cols; p.worldRotationAxis = p.localRotationAxis = p.rndForce = p.force = z; p.sizeGrow = grow; p.damping = damp; p.castShadows = p.recieveShadows = 0
        p.lengthScale = p.velocityScale = 0.; p.maxParticleSize = .25; p.particleRenderMode = 0; p.uvAnimation = (1, 1, 1); p.count = base+k; return p          # count is the material's number
    g = lambda c, a: (c, c, c, a)
    kinds = [emitter(0, 0, (.22, .50), (.02, .04), (10, 18), (.03, .20, .03), (0., 0., 0.), (0., 0., 0.), [g(1., 1.), g(1., .7), g(1., .55), g(1., .4), g(1., 0.)], 0., 1.),
             emitter(1, 1, (.20, .45), (.8, 1.5), (1, 2), (.04, .20, .04), (0., 2., 0.), (.4, 1., .4), [g(.35, .30), g(.45, .20), g(.6, .12), g(.65, .06), g(.7, 0.)], .6, .5)]
    def walk(o):
        if o.transform.name == 'muzzleTransform': o.light = Emitter(kinds.pop(0))          # the add-on writes lights but forgets particles
        for c in o.children: walk(c)
    walk(mu.obj); assert not kinds; mu.write(path)

def export(root, path):
    bpy.context.view_layer.update(); bpy.context.view_layer.objects.active = root
    print(bpy.ops.export_object.ksp_mu(filepath=path)); particles(path)

def textures(out):
    """Muzzle flash and smoke pictures."""
    import numpy as np
    from PIL import Image
    n = 128; y, x = np.mgrid[-1:1:n*1j, -1:1:n*1j]; r = np.hypot(x, y); t = np.arctan2(y, x); edge = np.clip(1-r, 0, 1)
    f = np.clip(edge**2.2*(1+.45*np.cos(6*t+.7)*np.clip(r*2, 0, 1)+.25*np.cos(11*t)*np.clip(r*2, 0, 1)), 0, 1)
    Image.fromarray((np.dstack([np.clip(f*2.6, 0, 1), np.clip(f*1.7, 0, 1), np.clip(f*1.0-.05, 0, 1), np.clip(f*1.6, 0, 1)])*255).astype('u1'), 'RGBA').save(out+'/kerbach_flash.png')
    rng = np.random.default_rng(2); c = np.zeros((n, n))
    for _ in range(26): a, b, w = rng.uniform(-.45, .45), rng.uniform(-.45, .45), rng.uniform(.14, .30); c += np.exp(-((x-a)**2+(y-b)**2)/w**2)
    c = np.clip(c/c.max()*1.3, 0, 1)*np.clip(edge*2.2, 0, 1)
    Image.fromarray((np.dstack([.75+.25*c]*3+[c*.8])*255).astype('u1'), 'RGBA').save(out+'/kerbach_smoke.png')
