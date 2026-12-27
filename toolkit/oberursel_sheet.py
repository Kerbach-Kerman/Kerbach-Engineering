"""Paints kerbach_oberursel.png, the Oberursel UR.II's own picture (1024 px). Usage: python oberursel_sheet.py OUTDIR
Same places as kerbach_clerget.png. Rows: 0-128 cylinder barrel fins, 128-256 cylinder head fins, 256-384 front and 384-512 back of the
wooden propeller blade (root left, tip right), 512-1024 left: the spinning propeller's blurred disc, 512-896 right of it: the spinning
cylinders' blurred disc. In the discs alpha = how solid they are, elsewhere alpha = shine, as on the main sheet."""
import sys, os, numpy as np
from PIL import Image, ImageDraw, ImageFont
S = 1024; here = os.path.dirname(os.path.abspath(__file__)); rng = np.random.default_rng(17)
def noise(cx, cy):                                       # smooth noise, cx and cy = how fine it is along and across the picture
    f = np.fft.fftfreq(S)*S; g = np.fft.rfftfreq(S)*S
    n = np.fft.irfft2(np.fft.rfft2(rng.standard_normal((S, S)))*np.exp(-(f[:, None]/cy)**2-(g/cx)**2), s=(S, S)); return np.clip(n/n.std()*.2, -.5, .5)
soft, fine, grain = noise(14, 14), noise(220, 220), noise(5, 260); rgb = np.zeros((S, S, 3)); a = np.zeros((S, S)); y = np.arange(S)
def fins(y0, y1, step, dark, light):                     # thin turned fins of blued steel: lit edge, dark gap
    t = ((y[y0:y1]-y0) % step)/step; k = np.where(t < .4, 1-.4*t/.4, .06+.2*(t-.4))[:, None, None]
    rgb[y0:y1] = np.array(dark)+(np.array(light)-dark)*k; a[y0:y1] = .5*np.where(t < .4, 1, .2)[:, None]
fins(0, 128, 5, (.035, .035, .04), (.40, .40, .42)); fins(128, 256, 12, (.04, .04, .045), (.50, .50, .51))
rgb[:256] *= (1+.3*soft[:256]+.12*fine[:256])[..., None]
# propeller glued up from light and dark planks: the carving turns the joints into long bands that drift towards one edge at the tip
u, v = np.meshgrid(np.arange(S)/S, np.arange(128)/128); light, dark = np.array((.76, .53, .27)), np.array((.36, .165, .075))
for y0, tone in ((256, 1.), (384, .9)):
    n = slice(y0, y0+128); plank = (v-.5)*(6.4-2.6*u)+1.5*np.sqrt(u+.02)+.06*soft[n]+20; k = np.floor(plank).astype(int); edge = np.abs(plank-np.round(plank))
    wood = np.where((k % 2 == 0)[..., None], light, dark); shade = tone*(1+.45*grain[n]+.10*fine[n])*np.where(edge < .03, .72, 1)
    rgb[n] = wood*shade[..., None]; a[n] = .5
im = Image.fromarray((np.clip(rgb, 0, 1)*255).astype('u1')); D = ImageDraw.Draw(im); F = lambda n: ImageFont.truetype(here+'/SairaStencilOne-Regular.ttf', n)
for i, t in enumerate(('110 PS OBERURSEL', 'KERBACH ENGINEERING', 'D 2600  P 2220')): D.text((205, 292+i*18), t, font=F(13), fill=(30, 14, 8))
out = np.zeros((S, S, 4)); out[..., :3] = np.asarray(im)/255; out[..., 3] = a
def polar(n, rad): q = np.mgrid[0:n, 0:n]-(n-1)/2; return np.hypot(q[1], q[0])/rad, np.degrees(np.arctan2(q[0], q[1]))
# propeller: two soft smears of wood on a faint veil, thinner outwards as the blades go faster
r, th = polar(512, 250); smear = np.exp(-(((th % 180)-90)/34)**2)
solid = np.interp(r, [0, .09, .2, .4, .8, .97, 1.], [0, .42, .34, .26, .19, .12, 0])*(.5+.95*smear)
out[512:, :512, :3] = (.52, .33, .17); out[512:, :512, 3] = np.clip(solid, 0, 1)
# cylinders: dark haze as dense as nine cylinders fill the circle, with the copper of the intake pipes in it; radius 1 = 0.51 m
r, th = polar(384, 188); solid = np.interp(r, [0, .38, .44, .60, .85, .95, .985, 1.], [.75, .75, .72, .62, .48, .38, .26, 0])*(1+.10*np.cos(np.radians(th)))
pipes = (.75*np.interp(r, [.40, .55, .85, .93, .96], [0, .55, 1, .8, 0]))[..., None]; rings = 1+.10*np.sin(r*110)
out[512:896, 512:896, :3] = np.array((.20, .20, .21))*rings[..., None]*(1-pipes)+np.array((.42, .25, .16))*pipes; out[512:896, 512:896, 3] = np.clip(solid, 0, 1)
Image.fromarray((np.clip(out, 0, 1)*255).astype('u1'), 'RGBA').save(sys.argv[1]+'/kerbach_oberursel.png')
