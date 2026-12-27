"""Shared by the guns. Builds in jetkit's frame (x = metres behind the muzzle, sideways, up) and turns the result
so that the barrel points along Unity -Z with +Y up, the way BDArmory's own guns are laid out."""
import os
from jetkit import *
from io_object_mu.mu import Mu, MuEnum, MuParticles, MuMaterial, MuMatTex, MuTexture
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

def particles(path, guns=1):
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
             emitter(1, 1, (.20, .45), (.8, 1.5), (1, 2), (.04, .20, .04), (0., 2., 0.), (.4, 1., .4), [g(.35, .30), g(.45, .20), g(.6, .12), g(.65, .06), g(.7, 0.)], .6, .5)]*guns
    def walk(o):
        if o.transform.name == 'muzzleTransform': o.light = Emitter(kinds.pop(0))          # the add-on writes lights but forgets particles
        for c in o.children: walk(c)
    walk(mu.obj); assert not kinds; mu.write(path)

def export(root, path, guns=1):
    bpy.context.view_layer.update(); bpy.context.view_layer.objects.active = root
    print(bpy.ops.export_object.ksp_mu(filepath=path)); particles(path, guns)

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
