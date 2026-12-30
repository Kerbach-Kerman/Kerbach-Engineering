"""Flames and smoke for our own missiles, as models that BDArmory's exhaustPrefabPath and boostExhaustPrefabPath can name.
Usage: python exhausts.py GameData/KerbachEngineering/Missiles    writes exhaust_<id>.mu, kerbach_smoke.png and kerbach_flame.png, and prints the figures below.
Why not BDArmory's own: a puff grows by (1 + sizeGrow) ^ (its life in seconds). BDArmory/Models/exhaust/largeExhaust has 1.7 and 15 to 20 s, so 2.75 m becomes 30 km: a white dome
over the launch site that can be seen from 7 km away. smallExhaust: 94 m, mediumExhaust: 43 m.
Unity keeps at most 1000 puffs of one emitter; when they are used up the trail breaks off until the oldest are gone. BDArmory drops one for every (smallest size / 3) metres flown,
at least 50 a second, so size, life and speed belong together: puffs() works out how many are alive and main() refuses more than 1000.
In a .mu the vectors here are (x, z, y); the flame goes along the emitter's own +y, which is the last of the three.
The particle shaders' colour is set under both names in use: KSP's reader of old .mu files calls it _Color, the add-on _TintColor. A name that a shader doesn't have does nothing."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
from PIL import Image, ImageFilter

# smoke: size = m at the start (smallest, largest), life = s, end = how many times larger a puff gets, alpha = its cover at 0, 25, 50, 75 and 100 % of its life, start = m behind the nozzle
# flame: size m, length m, speed m/s; light = its reach in m. fastest = m/s of the missile while it burns (KSP test of 2026-12-29)
EXHAUSTS = dict(
    wasserfall=dict(fastest=630, smoke=dict(size=(3.0, 3.6), life=(1.4, 1.9), end=2.2, alpha=(.10, .20, .13, .06, 0), tint=(.90, .87, .82), start=5), flame=dict(size=.62, length=5.5, speed=28), light=14),
    lark_booster=dict(fastest=340, smoke=dict(size=(2.2, 2.8), life=(1.7, 2.3), end=2.3, alpha=(.16, .26, .17, .08, 0), tint=(.95, .95, .94), start=3), flame=dict(size=.42, length=3.2, speed=20), light=10),
    lark=dict(fastest=340, smoke=dict(size=(1.0, 1.3), life=(.8, 1.1), end=1.8, alpha=(.05, .09, .06, .03, 0), tint=(.92, .90, .87), start=1.2), flame=dict(size=.17, length=1.1, speed=9), light=5))

def puffs(smoke, speed):
    """Puffs alive at this speed: BDAGaplessParticleEmitter.FixedUpdate, 50 steps a second, no other smoke in the air."""
    gap = min(5, max(.3, smoke['size'][0]/3)); return 50*max(1, np.ceil(speed*.02/gap))*sum(smoke['life'])/2
def grow(times, life): return times**(1/life)-1

def emitter(world, size, life, rate, speed, spread, colours, times, material):
    from io_object_mu.mu import MuParticles, MuEnum
    class Emitter(MuParticles):                                             # the add-on reads emitters but leaves them out when it writes an object, except through a slot of another kind
        def write(s, mu): mu.write_int(MuEnum.ET_PARTICLES); super().write(mu)
    p = Emitter(); mean = sum(life)/2; p.emit = 1; p.shape = 0; p.shape3d = (.03, .03, .03); p.shape2d = (1., 1.); p.shape1d = 1.; p.color = (1., 1., 1., 1.); p.useUorldSpace = int(world); p.size = size; p.energy = life; p.emission = (rate, rate)
    p.worldVelocity = p.force = p.rndForce = p.worldRotationAxis = p.localRotationAxis = (0., 0., 0.); p.localVelocity = (0., 0., speed); p.rndVelocity = spread; p.emitterVelocityScale = .04; p.angularVelocity = 0.; p.rndAngularVelocity = 25.; p.rndRotation = 1
    p.doesAnimateColor = 1; p.colorAnimation = colours; p.sizeGrow = grow(times, mean); p.damping = 1.; p.castShadows = p.recieveShadows = 0; p.lengthScale = p.velocityScale = 0.; p.maxParticleSize = .5; p.particleRenderMode = 0; p.uvAnimation = (1, 1, 1); p.count = material
    return p

def write(name, out):
    from io_object_mu.mu import Mu, MuObject, MuTransform, MuMaterial, MuTexture, MuMatTex, MuLight, MuTagLayer
    def thing(n, z=0.):
        o = MuObject(n); t = o.transform = MuTransform(); t.name = n; t.localPosition = (0., 0., z); t.localRotation = (1., 0., 0., 0.); t.localScale = (1., 1., 1.); o.tag_and_layer = MuTagLayer(); o.tag_and_layer.tag = 'Untagged'; o.tag_and_layer.layer = 0; return o
    e = EXHAUSTS[name]; m = Mu(); m.name = 'exhaust_'+name; m.materials, m.textures = [], []; root = m.obj = thing('exhaust_'+name)
    for i, (n, shader) in enumerate((('kerbach_smoke', 'KSP/Particles/Alpha Blended'), ('kerbach_flame', 'KSP/Particles/Additive'))):
        a = MuMaterial(); a.name, a.shaderName = n, shader; t = MuMatTex(); t.index, t.scale, t.offset = i, (1., 1.), (0., 0.); a.textureProperties['_MainTex'] = t; a.colorProperties['_Color'] = a.colorProperties['_TintColor'] = (.5, .5, .5, .5); a.floatProperties3['_InvFade'] = 1.; m.materials.append(a)
        t = MuTexture(); t.name, t.type = n+'.png', 0; m.textures.append(t)
    s = e['smoke']; o = thing('Smoke', float(s['start'])); o.camera = emitter(True, s['size'], s['life'], 50, 12., (1.2, 1.2, 3.), [(*s['tint'], a) for a in s['alpha']], s['end'], 0); root.children.append(o)
    f = e['flame']; life = f['length']/f['speed']; o = thing('Flame'); o.camera = emitter(False, (f['size']*.9, f['size']*1.1), (life*.85, life*1.1), 160, float(f['speed']), (.4, .4, 2.), [(1., .93, .72, .95), (1., .72, .30, .70), (1., .50, .14, .42), (.95, .34, .08, .18), (.8, .25, .05, 0.)], .45, 1); root.children.append(o)
    l = o.light = MuLight(); l.type, l.intensity, l.range, l.color, l.cullingMask, l.spotAngle = 2, 0., float(e['light']), (1., .72, .38, 1.), 0xffffffff, 30.
    m.write(f'{out}/exhaust_{name}.mu')

def pictures(out):
    n = 128; y, x = np.mgrid[:n, :n]; r = np.hypot(x-(n-1)/2, y-(n-1)/2)/(n/2); rng = np.random.default_rng(3); soft = np.clip(1-r, 0, 1)
    cloud = sum(np.asarray(Image.fromarray((rng.random((k, k))*255).astype('u1')).resize((n, n), Image.BICUBIC), 'f4')/255*w for k, w in ((5, .5), (11, .3), (23, .2)))
    a = np.clip(soft**1.1*(.35+1.3*cloud), 0, 1)*np.clip((1-r)*6, 0, 1); shade = 205+50*cloud
    Image.fromarray(np.dstack([shade]*3+[a*255]).clip(0, 255).astype('u1'), 'RGBA').save(f'{out}/kerbach_smoke.png')
    a = np.clip(soft, 0, 1)**1.6; Image.fromarray(np.dstack([255*a]*3+[255*a]).astype('u1'), 'RGBA').save(f'{out}/kerbach_flame.png')

def main(out):
    pictures(out); bad = 0
    for n, e in EXHAUSTS.items():
        write(n, out); s = e['smoke']; alive = puffs(s, e['fastest']*.9); size = s['size'][1]*s['end']; bad += alive > 1000 or size > 12
        print(f"{n}: a puff grows to {size:.1f} m and lives {s['life'][1]:g} s; {alive:.0f} of 1000 puffs alive at {e['fastest']*.9:.0f} m/s; trail {e['fastest']*sum(s['life'])/2:.0f} m; flame {e['flame']['length']} m")
    sys.exit(bool(bad))
if __name__ == '__main__': main(os.path.abspath(sys.argv[1]))
