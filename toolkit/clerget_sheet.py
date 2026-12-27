"""Paints kerbach_clerget.png, the Clerget 9B's own picture (1024 px). Usage: python clerget_sheet.py OUTDIR
Rows: 0-128 cylinder barrel fins, 128-256 cylinder head fins, 256-384 front and 384-512 back of the wooden propeller blade (root left,
tip right), 512-1024 left: the spinning two-blade propeller's blurred disc, 512-896 right of it: the spinning cylinders' blurred disc.
In the discs alpha = how solid they are, elsewhere alpha = shine, as on the main sheet."""
import sys, os, numpy as np
from PIL import Image, ImageDraw, ImageFont
S = 1024; here = os.path.dirname(os.path.abspath(__file__)); rng = np.random.default_rng(9)
def noise(cx, cy):                                       # smooth noise, cx and cy = how fine it is along and across the picture
    f = np.fft.fftfreq(S)*S; g = np.fft.rfftfreq(S)*S
    n = np.fft.irfft2(np.fft.rfft2(rng.standard_normal((S, S)))*np.exp(-(f[:, None]/cy)**2-(g/cx)**2), s=(S, S)); return np.clip(n/n.std()*.2, -.5, .5)
soft, fine, grain, streak = noise(14, 14), noise(220, 220), noise(5, 260), noise(3, 60); rgb = np.zeros((S, S, 3)); a = np.zeros((S, S)); y = np.arange(S)
def fins(y0, y1, step, dark, light):                     # thin turned steel fins: lit edge, dark gap
    t = ((y[y0:y1]-y0) % step)/step; k = np.where(t < .5, 1-.35*t/.5, .10+.2*(t-.5))[:, None, None]
    rgb[y0:y1] = np.array(dark)+(np.array(light)-dark)*k; a[y0:y1] = .45*np.where(t < .5, 1, .2)[:, None]
fins(0, 128, 6, (.05, .047, .045), (.58, .57, .56)); fins(128, 256, 9, (.05, .047, .045), (.64, .63, .61))
rgb[:256] *= (1+.3*soft[:256]+.12*fine[:256])[..., None]
# varnished mahogany, glued up from planks: the joints show as curved lines where the blade is carved through them
u, v = np.meshgrid(np.arange(S)/S, np.arange(128)/128)
for y0, tone in ((256, 1.), (384, .9)):
    n = slice(y0, y0+128); plank = (v-.5)*(4.2-1.8*u)+1.6*np.sqrt(u+.02)+.25*streak[n]; k = np.floor(plank); edge = np.abs(plank-np.round(plank))
    shade = tone*(1+.12*np.sin(k*2.4))*(1+.75*grain[n]+.35*streak[n]+.10*fine[n])*np.where(edge < .035, .62, 1)
    rgb[n] = np.array((.50, .245, .095))*shade[..., None]; a[n] = .5
im = Image.fromarray((np.clip(rgb, 0, 1)*255).astype('u1')); D = ImageDraw.Draw(im); F = lambda n: ImageFont.truetype(here+'/SairaStencilOne-Regular.ttf', n)
for i, t in enumerate(('130 HP CLERGET', 'KERBACH ENGINEERING', 'D 2560  P 2400')): D.text((205, 292+i*18), t, font=F(13), fill=(52, 24, 12))
out = np.zeros((S, S, 4)); out[..., :3] = np.asarray(im)/255; out[..., 3] = a
def polar(n, rad): q = np.mgrid[0:n, 0:n]-(n-1)/2; return np.hypot(q[1], q[0])/rad, np.degrees(np.arctan2(q[0], q[1]))
# propeller: two soft smears of wood on a faint veil, thinner outwards as the blades go faster
r, th = polar(512, 250); smear = np.exp(-(((th % 180)-90)/34)**2)
solid = np.interp(r, [0, .09, .2, .4, .8, .97, 1.], [0, .42, .34, .26, .19, .12, 0])*(.5+.95*smear)
out[512:, :512, :3] = (.38, .205, .10); out[512:, :512, 3] = np.clip(solid, 0, 1)
# cylinders: grey haze as dense as nine cylinders fill the circle, brighter ring at the bronze rockers; radius 1 = 0.52 m
r, th = polar(384, 188); solid = np.interp(r, [0, .36, .42, .60, .85, .95, .985, 1.], [.75, .75, .72, .60, .46, .40, .28, 0])*(1+.10*np.cos(np.radians(th)))
ring = np.exp(-((r-.955)/.025)**2)[..., None]; rings = 1+.10*np.sin(r*95)
out[512:896, 512:896, :3] = np.array((.27, .265, .26))*rings[..., None]*(1-ring)+np.array((.42, .29, .19))*ring; out[512:896, 512:896, 3] = np.clip(solid, 0, 1)
Image.fromarray((np.clip(out, 0, 1)*255).astype('u1'), 'RGBA').save(sys.argv[1]+'/kerbach_clerget.png')
