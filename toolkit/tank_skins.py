"""The paint of designed tanks: seamless pictures of 4 by 4 m. Usage: python tank_skins.py GameData/KerbachEngineering
Writes Parts/kerbach_tank.png (white, as the mod's other base paints), _olive, _green, _sand and _camo.png, and two reliefs: _NRM.png for rolled plates (nearly smooth) and _cast_NRM.png for castings (soft
unevenness). Welds and rivets are not painted: TankBuilder.cs puts them where the plates meet. Alpha is the shine, as in the other pictures.
KSP shows a relief several times stronger than Blender does: the first one, with slopes of .1 from pixel to pixel, looked like sandpaper. Nothing here is finer than 2 cm, except single scratches."""
import sys, numpy as np
from PIL import Image, ImageDraw, ImageFilter
N = 2048; M = N/4; OUT = sys.argv[1]+'/Parts/kerbach_tank'; R = np.random.default_rng(5)
fx, fy = np.meshgrid(np.fft.fftfreq(N, 1/M), np.fft.fftfreq(N, 1/M))          # waves per metre


def noise(size, stretch=1.0):
    """Seamless noise whose spots are about that many metres wide, with mean 0 and spread 1."""
    f = np.hypot(fx*stretch, fy)*size; q = np.fft.ifft2(np.fft.fft2(R.standard_normal((N, N)))*np.exp(-f**2)).real; return ((q-q.mean())/q.std()).astype('f4')


def step(x, at, w): t = np.clip((x-at)/w+.5, 0, 1); return t*t*(3-2*t)


def marks(count, long, wide, bunch, soft=.8):
    """Short scratches, more of them where bunch is high; they run on over the picture's edge."""
    im = Image.new('L', (N, N)); g = ImageDraw.Draw(im); done = 0
    while done < count:
        x, y = R.integers(0, N, 2)
        if bunch[y, x] < R.normal(1.0, .5): continue
        a = R.normal(0, .5)+(np.pi/2 if R.random() < .3 else 0); l = R.exponential(long)*M; dx, dy = l*np.cos(a), l*np.sin(a); done += 1; k = int(R.integers(90, 256))
        for ox in (-N, 0, N):
            for oy in (-N, 0, N): g.line((x+ox, y+oy, x+ox+dx, y+oy+dy), fill=k, width=wide)
    return np.asarray(im.filter(ImageFilter.GaussianBlur(soft)), 'f4')/255


broad, patch, small = noise(.8), noise(.22), noise(.05)
used = noise(.45)+.5*noise(.12)                                                # where men climb and things rub
fade = 1+.030*np.clip(broad, -2, 2)+.016*patch+.006*small                      # sun and weather: soft, large
dust = step(noise(.6)+.45*patch, .8, 2.6); damp = step(noise(.35)+.5*noise(.09), 1.5, .9)
rubbed = marks(700, .035, 1, used); bare = marks(150, .02, 2, used); spots = step(noise(.014)+.9*noise(.25), 4.1, .35)      # chips down to the primer
stain = step(noise(.10)+.6*noise(.03), 2.3, 1.0)                                                                             # oil


def save(name, color, dirt=(150, 135, 110), primer=(92, 66, 52)):
    c = np.asarray(color, 'f4'); c = np.broadcast_to(c, (N, N, 3))*fade[..., None]; light = c.mean()/150
    mix = lambda c, to, share: c+(np.asarray(to, 'f4')-c)*share[..., None]
    c = mix(c, np.array(dirt)*light*1.05, .16*dust); c = c*(1-.03*damp-.045*stain)[..., None]; c = mix(c, np.array(dirt)*light*1.25, .22*rubbed); c = mix(c, primer, .42*np.maximum(bare, spots))
    a = 44+3*patch-12*dust+10*damp+22*stain+20*rubbed; Image.fromarray(np.clip(np.dstack((c, a)), 0, 255).round().astype('u1')).save(OUT+name+'.png', optimize=True)


def relief(name, height, strength):
    """height in metres; strength 1 = as it is."""
    dx, dy = ((np.roll(height, -1, i)-np.roll(height, 1, i))*M/2*strength for i in (1, 0)); n = np.dstack((-dx, dy, np.ones((N, N), 'f4'))); n /= np.linalg.norm(n, axis=2, keepdims=True)
    print(name, 'mean slope %.3f' % np.hypot(dx, dy).mean()); Image.fromarray(((n*.5+.5)*255).round().astype('u1')).save(OUT+name+'.png', optimize=True)


save('', (224, 225, 226), (170, 165, 155), (150, 140, 134)); save('_olive', (88, 84, 60)); save('_green', (66, 82, 52)); save('_sand', (176, 150, 104), (190, 170, 135))
a, b = noise(1.0)+.05*noise(.10), noise(1.0)+.05*noise(.10); base = np.zeros((N, N, 3), 'f4')+(172, 148, 102)
for f, c in ((a, (92, 62, 46)), (b, (78, 92, 58))): base = base+(np.array(c, 'f4')-base)*step(f, .62, .16)[..., None]     # sprayed: soft edges
save('_camo', base, (180, 160, 125))
relief('_NRM', .0006*noise(.45)+.00016*noise(.14, .25)-.00025*bare, 1)                                                       # rolled: long shallow waves
relief('_cast_NRM', .0012*noise(.30)+.00042*noise(.075)+.00016*noise(.030)-.0006*step(noise(.03), 2.6, .8), 1.5)              # cast: sand mould, a few pits
