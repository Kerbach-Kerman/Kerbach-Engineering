"""Explosions for our bombs, drawn by BDArmory when a part's .cfg names one in explModelPath (KerbachEngineering/Explosions/blast_small and so on).
Usage: python explosions.py GameData/KerbachEngineering/Explosions   writes the pictures and one .mu per entry of BLASTS. Then look at it with preview_explosions.py.
What BDArmory's ExplosionFX does with the model (source of 1.13.1.0):
- it switches every emitter on for 0.3 s, then switches the WHOLE explosion off after 2*sqrt(3*radius/422.75) s, radius = 14.8*tntMass^(1/3).
  So 'end' below is that time for the smallest bomb that uses the model, and every particle has to be gone by then or it blinks out.
- it never scales the model with the charge: a bigger bomb needs a bigger model. Damage comes from tntMass alone.
- an emission of 1 a second gives exactly one particle in those 0.3 s (its own explosions draw their fireball that way); a count of 0 below means that.
- it turns the model so that Unity's +Z, which is +Y in this file, points up. The .mu holds no light; BDArmory adds its own.
Speeds stay constant (damping 1) and there is no gravity, because how KSP applies those two inside an explosion has not been tried yet.
An emitter: picture, how many particles, size (m), life (s), speed (m/s) along the emitter, random speed (across, along, across), colour over life, growth per second."""
import math, sys
ON = .3                                                  # BDArmory lets the emitters run this long
g = lambda c, *a: [(*(c if isinstance(c, tuple) else (c, c, c)), v) for v in a]
FLASH = [(1., 1., 1., 1.), (1., .97, .85, .9), (1., .88, .6, .6), (1., .7, .35, .25), (1., .5, .2, 0.)]
FIRE = [(1., .95, .75, .95), (1., .75, .38, .9), (.85, .45, .18, .75), (.35, .25, .2, .5), (.2, .18, .17, 0.)]
DARK = g(.16, .10, .65, .75, .60, 0.)                   # starts faint, so the fire shows first; TNT leaves nearly black smoke
GREY = g(.62, .10, .60, .60, .42, 0.)                   # amatol leaves white or grey smoke
SOIL = g((.36, .28, .20), .35, .95, .95, .70, 0.)
DUST = g((.66, .59, .48), .55, .6, .45, .22, 0.)
SPARK = [(1., .95, .7, 1.), (1., .85, .45, 1.), (1., .7, .3, .8), (1., .5, .2, .5), (1., .35, .1, 0.)]
WAVE = g(1., .55, .42, .28, .12, 0.)
def up(name, pic, n, size, life, speed, rnd, col, grow, spread=(.3, .1, .3)): return [(name, (0, 1, 0), pic, n, size, life, speed, rnd, col, grow, spread)]
def fan(name, jets, lift, pic, n, size, life, speed, rnd, col, grow, spread=(.3, .3, .3), turn=0.):
    """The same emitter several times in a circle; lift = angle above the ground."""
    c, s = math.cos(math.radians(lift)), math.sin(math.radians(lift))
    return [(f'{name}{i+1}', (c*math.cos(a), s, c*math.sin(a)), pic, n, size, life, speed, rnd, col, grow, spread) for i in range(jets) for a in (turn+2*math.pi*i/jets,)]
BLASTS = {
    'blast_small': dict(end=.71, parts=                  # Cooper 20 lb: a crack, a grey puff, splinters
        up('Flash', 'flash', 4, (5., 7.), (.06, .10), 0., (0., 0., 0.), FLASH, 1.)
        + up('Fire', 'fire', 6, (1.8, 3.), (.10, .18), 3., (5., 3., 5.), FIRE, 2.)
        + up('Splinters', 'spark', 70, (.12, .30), (.20, .40), 14., (38., 24., 38.), SPARK, 0.)
        + up('Smoke', 'smoke', 14, (2.2, 3.6), (.34, .40), 6., (6., 4., 6.), GREY, 1.4)
        + fan('Soil', 5, 62, 'dirt', 3, (1.2, 2.2), (.32, .40), 17., (3., 6., 3.), SOIL, 1.4)),
    'blast_medium': dict(end=1.47, parts=                # AN-M64 500 lb: short fire, black smoke, a fountain of soil
        up('Flash', 'flash', 4, (22., 30.), (.08, .14), 0., (0., 0., 0.), FLASH, 1.)
        + up('Fire', 'fire', 18, (7., 12.), (.22, .42), 13., (15., 9., 15.), FIRE, 1.2)
        + up('Splinters', 'spark', 70, (.35, .8), (.35, .7), 40., (80., 50., 80.), SPARK, 0.)
        + up('Smoke', 'smoke', 24, (9., 15.), (.85, 1.15), 17., (10., 12., 10.), DARK, .8, (3., 1., 3.))
        + up('Column', 'dirt', 26, (6., 11.), (.80, 1.15), 40., (5., 20., 5.), SOIL, .7, (2., .5, 2.))
        + fan('Soil', 9, 58, 'dirt', 5, (4., 7.), (.65, 1.1), 36., (5., 13., 5.), SOIL, .8)
        + fan('Dust', 8, 4, 'smoke', 4, (7., 11.), (.8, 1.15), 26., (5., 9., 2.), DUST, .9)),
    'blast_cookie': dict(end=2.15, parts=                # 4000 lb HC: thin drum, so blast instead of splinters: wide and low, with the shock running ahead
        up('Flash', 'flash', 4, (60., 80.), (.10, .18), 0., (0., 0., 0.), FLASH, 1.)
        + up('Shock', 'ring', 0, (36., 38.), (.72, .74), 0., (0., 0., 0.), WAVE, 9.)
        + up('Fire', 'fire', 26, (18., 28.), (.40, .75), 17., (26., 12., 26.), FIRE, .7, (4., 2., 4.))
        + up('Smoke', 'smoke', 30, (20., 32.), (1.35, 1.8), 21., (18., 13., 18.), GREY, .5, (8., 2., 8.))
        + up('Column', 'dirt', 14, (14., 22.), (1.1, 1.7), 30., (12., 15., 12.), SOIL, .5, (6., 1., 6.))
        + fan('Dust', 14, 3, 'smoke', 8, (13., 22.), (1.3, 1.8), 72., (10., 16., 3.), DUST, .6)),
}
ADD = 'KSP/Particles/Additive'; MIX = 'KSP/Particles/Alpha Blended'
PICS = dict(flash=ADD, spark=ADD, fire=MIX, smoke=MIX, dirt=MIX, ring=MIX)
def build(name, out):
    from gunkit import Mu, MuMaterial, MuTexture, MuMatTex, MuEnum, Emitter
    from io_object_mu.mu import MuObject, MuTransform, MuTagLayer, MuParticles
    blast = BLASTS[name]; used = sorted({p[2] for p in blast['parts']}); z = (0., 0., 0.)
    mu = Mu(); mu.name, mu.materials, mu.textures = name, [], []
    for i, k in enumerate(used):
        a = MuMaterial(); a.name, a.shaderName = f'kerbach_blast_{k}', PICS[k]; a.colorProperties = {'_TintColor': (.5, .5, .5, .5)}; a.floatProperties3 = {'_InvFade': 1.0}
        t = MuTexture(); t.name, t.type = a.name+'.png', 0; mu.textures.append(t); x = MuMatTex(); x.index, x.scale, x.offset = i, (1., 1.), (0., 0.); a.textureProperties = {'_MainTex': x}; mu.materials.append(a)
    def thing(n, d=(0, 1, 0)):                           # turned so that its +Y points along d
        o = MuObject(n); o.transform = t = MuTransform(); t.name, t.localPosition, t.localScale = n, z, (1., 1., 1.)
        q = (1+d[1], d[2], 0., -d[0]); r = math.sqrt(sum(v*v for v in q)); t.localRotation = tuple(v/r for v in q)
        o.tag_and_layer = l = MuTagLayer(); l.tag, l.layer = 'Untagged', 0; return o
    mu.obj = thing(name)
    for n, d, pic, count, size, life, speed, rnd, col, grow, spread in blast['parts']:
        assert ON+life[1] <= blast['end']+1e-6 or pic in ('smoke', 'dirt') and .2+life[1] <= blast['end'], (name, n, 'lives longer than BDArmory shows it')
        p = MuParticles(); p.emit = 1; p.shape = 0; p.shape3d = spread; p.shape2d = (1., 1.); p.shape1d = 1.; p.color = (1.,)*4; p.useUorldSpace = 0; p.size = size; p.energy = life; p.emission = (round(count/ON) or 1,)*2
        p.worldVelocity = z; p.localVelocity = (0., speed, 0.); p.rndVelocity = rnd; p.emitterVelocityScale = 0.; p.angularVelocity = 0.; p.rndAngularVelocity = .05; p.rndRotation = int(pic != 'ring'); p.doesAnimateColor = 1; p.colorAnimation = col
        p.worldRotationAxis = p.localRotationAxis = p.rndForce = p.force = z; p.sizeGrow = grow; p.damping = 1.; p.castShadows = p.recieveShadows = 0; p.lengthScale = p.velocityScale = 0.; p.maxParticleSize = 100.; p.particleRenderMode = 0; p.uvAnimation = (1, 1, 1); p.count = used.index(pic)
        o = thing(n, d); o.light = Emitter(p); mu.obj.children.append(o)
    mu.write(f'{out}/{name}.mu'); m = Mu().read(f'{out}/{name}.mu')
    print(name, len(m.obj.children), 'emitters', sum(p[3] or 1 for p in blast['parts']), 'particles', [t.name for t in m.textures])
def pictures(out):
    import numpy as np
    from PIL import Image
    n = 256; y, x = np.mgrid[-1:1:n*1j, -1:1:n*1j]; r = np.hypot(x, y); t = np.arctan2(y, x); edge = np.clip(1-r, 0, 1)
    def noise(seed, first=4, steps=5, fall=.55):         # soft clouds: random grids of rising fineness on top of each other
        rng = np.random.default_rng(seed); c = np.zeros((n, n)); a = 1.
        for i in range(steps): k = first*2**i; c += a*np.asarray(Image.fromarray(rng.random((k, k)).astype('f4')).resize((n, n), Image.BICUBIC)); a *= fall
        return (c-c.min())/(c.max()-c.min())
    def save(name, rgb, a): Image.fromarray((np.clip(np.dstack([*rgb, a]), 0, 1)*255).astype('u1'), 'RGBA').save(f'{out}/kerbach_blast_{name}.png')
    def puff(seed, lumps):                               # a ball of round lumps lit from above
        rng = np.random.default_rng(seed); h = np.zeros((n, n))
        for _ in range(lumps):
            a, d, w = rng.uniform(0, 2*math.pi), .62*math.sqrt(rng.random()), rng.uniform(.13, .30); q = 1-((x-d*math.cos(a))**2+(y-d*math.sin(a))**2)/w**2; h = np.maximum(h, np.sqrt(np.clip(q, 0, 1))*w+(q > 0)*.35*(1-d))
        h = np.asarray(Image.fromarray(h.astype('f4')).resize((64, 64), Image.BILINEAR).resize((n, n), Image.BICUBIC)); return h, np.clip(-np.gradient(h, axis=0)*-28, -1, 1)
    f = np.clip(edge**2.4*(1+.5*np.cos(7*t+.7)*np.clip(r*2, 0, 1)+.3*np.cos(13*t+2)*np.clip(r*2, 0, 1)), 0, 1); save('flash', (np.clip(f*3, 0, 1), np.clip(f*2.4, 0, 1), np.clip(f*1.8, 0, 1)), f*2)
    f = np.clip(edge*1.6, 0, 1)**2; save('spark', (f, f, f), f)
    h, lit = puff(5, 46); c = noise(6, 5); a = np.clip(h*4.2, 0, 1)*np.clip(edge*3.5, 0, 1); save('smoke', (.70+.22*lit+.12*(c-.5),)*3, a*(.62+.38*c))
    h, lit = puff(8, 40); c = noise(9, 6); hot = np.clip(.25+.9*c+.25*lit, 0, 1); a = np.clip(h*4.6, 0, 1)*np.clip(edge*3.5, 0, 1); save('fire', (.55+.45*hot, .25+.75*hot**1.3, .08+.8*hot**2.4), a)
    rng = np.random.default_rng(12); a = np.zeros((n, n)); c = noise(13, 5)                                                 # soil: a cloud torn into clods and streaks that run upward
    for _ in range(420): px, py, w = rng.normal(0, .33), rng.normal(0, .33), rng.uniform(.008, .034); a = np.maximum(a, np.clip(1.6-(((x-px)/w)**2+((y-py)/(w*rng.uniform(1, 2.4)))**2), 0, 1))
    save('dirt', (.72+.28*noise(14, 16, 3),)*3, np.clip(a*.95+np.clip(c*1.5-.35, 0, 1)*edge**.8*.75, 0, 1)*np.clip(edge*4, 0, 1))
    save('ring', (np.ones((n, n)),)*3, np.exp(-((r-.90)/.022)**2)+.30*np.clip((r-.45)/.45, 0, 1)**3*(r < .90))
if __name__ == '__main__':
    import os; os.makedirs(sys.argv[1], exist_ok=True); pictures(sys.argv[1])
    for k in BLASTS: build(k, sys.argv[1])
