"""The paint of designed tanks: seamless pictures of 4 by 4 m for rolled or cast steel, without the sheet joints and hatches of the aircraft skins. Usage: python tank_skins.py GameData/KerbachEngineering
Writes Parts/kerbach_tank.png (white, as the mod's other base paints), _NRM.png, _olive, _green, _sand and _camo.png. Alpha is the shine, as in the other pictures."""
import sys, numpy as np
from PIL import Image
N = 1024; OUT = sys.argv[1]+'/Parts/kerbach_tank'; R = np.random.default_rng(5)
fx, fy = np.meshgrid(np.fft.fftfreq(N, 4/N), np.fft.fftfreq(N, 4/N)); F = np.hypot(fx, fy)          # waves per metre


def noise(size, soft=1.0, stretch=1.0):
    """Seamless noise whose spots are about that many metres wide, with mean 0 and spread 1."""
    f = np.hypot(fx*stretch, fy)*size; q = np.fft.ifft2(np.fft.fft2(R.standard_normal((N, N)))*np.exp(-f**2*soft)).real; return (q-q.mean())/q.std()


step = lambda x, at, w: np.clip((x-at)/w+.5, 0, 1)**2*(3-2*np.clip((x-at)/w+.5, 0, 1))
broad, spots, fine, streak = noise(.5), noise(.12), noise(.012), noise(.16, 1, .12)
shade = 1+.018*np.clip(broad, -2, 2)+.018*spots+.018*fine-.028*step(streak, 1.5, 1.2)            # little contrast in the large spots, or the eye finds the repeat
chips = step(noise(.018)+.8*noise(.2), 3.55, .25); dust = step(noise(.3)+.4*spots, 1.1, 2.2)
height = .55*noise(.02)+.35*noise(.05)+.25*noise(.008)-2.0*chips


def save(name, color, dirt=(150, 135, 110), bare=(92, 84, 78)):
    c = np.asarray(color, 'f4'); c = np.broadcast_to(c, (N, N, 3))*shade[..., None]; c = c+(np.array(dirt, 'f4')*(c.mean()/150)-c)*(.10*dust)[..., None]; c = c+(np.array(bare, 'f4')-c)*(chips*.6)[..., None]
    a = 62+8*spots-14*dust+50*chips; Image.fromarray(np.clip(np.dstack((c, a)), 0, 255).astype('u1')).save(OUT+name+'.png', optimize=True)


save('', (224, 225, 226), (170, 165, 155), (120, 118, 116)); save('_olive', (88, 84, 60)); save('_green', (66, 82, 52)); save('_sand', (176, 150, 104), (190, 170, 135))
a, b = noise(1.0, 1.4)+.03*noise(.05), noise(1.0, 1.4)+.03*noise(.05); base = np.zeros((N, N, 3), 'f4')+(172, 148, 102)
for f, c in ((a, (92, 62, 46)), (b, (78, 92, 58))): base = base+(np.array(c, 'f4')-base)*step(f, .55, .12)[..., None]
save('_camo', base, (180, 160, 125))
gx, gy = (np.roll(height, -1, i)-np.roll(height, 1, i) for i in (1, 0)); n = np.dstack((-gx*.22, gy*.22, np.ones((N, N)))); n /= np.linalg.norm(n, axis=2, keepdims=True); Image.fromarray(((n*.5+.5)*255).round().astype('u1')).save(OUT+'_NRM.png', optimize=True)
