"""Paints kerbach_radial.png, the extra picture for radial engines and propellers (1024 px, shared by all of them).
Usage: python radial_sheet.py OUTDIR [KERBACH_K.png]
Rows: 0-128 cylinder barrel fins, 128-256 cylinder head fins, 256-384 propeller blade (root left, tip right),
384-512 rocker box castings, 512-1024 left: the spinning propeller's blurred disc (alpha = how solid it is).
Right of the disc, for the Sakae: 512-576 front of a bare metal blade with two red bands, 576-640 its brown back, then its blurred disc.
Elsewhere alpha = shine, as on the main sheet."""
import sys, os, numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
S = 1024; here = os.path.dirname(os.path.abspath(__file__)); rng = np.random.default_rng(1830)
def noise(c):
    f = np.fft.fftfreq(S)*S; g = np.fft.rfftfreq(S)*S
    n = np.fft.irfft2(np.fft.rfft2(rng.standard_normal((S, S)))*np.exp(-(f[:, None]**2+g**2)/c**2), s=(S, S)); return np.clip(n/n.std()*.2, -.5, .5)
soft, fine = noise(14), noise(220); rgb = np.zeros((S, S, 3)); a = np.zeros((S, S)); y = np.arange(S)
def fins(y0, y1, step, dark, light):                    # painted cooling fins: lit edge, dark gap
    t = ((y[y0:y1]-y0) % step)/step; k = np.where(t < .45, 1-.35*t/.45, .12+.25*(t-.45))[:, None, None]
    rgb[y0:y1] = np.array(dark)+(np.array(light)-dark)*k; a[y0:y1] = .3*np.where(t < .45, 1, .2)[:, None]
fins(0, 128, 8, (.05, .05, .055), (.50, .51, .53)); fins(128, 256, 8, (.05, .05, .055), (.62, .63, .65))
rgb[256:384] = (.075, .077, .082); a[256:384] = .22; rgb[384:512] = (.60, .61, .62); a[384:512] = .4
rgb[:512] *= (1+.35*soft[:512]+.12*fine[:512])[..., None]
im = Image.fromarray((np.clip(rgb, 0, 1)*255).astype('u1')); D = ImageDraw.Draw(im)
# blade: yellow tip, stencil near the root, worn leading edge (top row)
D.rectangle((950, 256, S, 384), fill=(226, 168, 34))
F = lambda n: ImageFont.truetype(here+'/SairaStencilOne-Regular.ttf', n)
for i, (t, n) in enumerate((('KERBACH ENGINEERING', 15), ('PROPELLER  DWG NO 512', 12), ('LOW 24.0  HIGH 52.0', 12))): D.text((250, 291+i*19), t, font=F(n), fill=(214, 164, 48))
for x in range(330, 950, 3):
    h = rng.integers(0, 2+int(7*(x-330)/620)); D.line((x, 257, x, 257+h), fill=(120, 120, 122))
# castings: grooves and bolts, repeated along the row
for i in range(8):
    x = i*128; D.rectangle((x+3, 390, x+124, 505), outline=(74, 75, 78), width=3); D.rectangle((x+12, 399, x+115, 496), outline=(190, 191, 193), width=1)
    for bx, by in ((x+14, 401), (x+114, 401), (x+14, 494), (x+114, 494), (x+64, 401), (x+64, 494)): D.ellipse((bx-6, by-6, bx+6, by+6), fill=(66, 67, 70)); D.ellipse((bx-4, by-5, bx+3, by+2), fill=(178, 179, 181))
rgb = np.asarray(im, 'f4')/255
# blurred disc: three soft smears on a faint veil, thinner outwards as the blades go faster, yellow ring at the tip
v, u = np.mgrid[0:512, 0:512]; X, Y = (u-255.5)/250, (v-255.5)/250; r = np.hypot(X, Y); th = np.degrees(np.arctan2(Y, X))
smear = np.exp(-(((th % 120)-60)/26)**2); solid = np.interp(r, [.10, .16, .35, .8, .985, 1.0], [0, .30, .24, .15, .12, 0])*(.55+.9*smear)
tip = np.clip(1-np.abs(r-.955)/.045, 0, 1)**.5*(r < 1); d = np.array((.10, .10, .11))*np.ones((512, 512, 1)); d = d*(1-tip[..., None])+np.array((.80, .60, .14))*tip[..., None]
out = np.zeros((S, S, 4)); out[..., :3] = rgb; out[..., 3] = a; out[512:, :512, :3] = d; out[512:, :512, 3] = np.clip(solid, 0, 1)
out[512:, 512:] = (.10, .10, .11, 0)
# the Zero's propeller: bare metal in front, brown at the back, two red bands at the tip
g = np.linspace(0, 1, 512); z = (np.abs(g-.90) < .014) | (np.abs(g-.955) < .014); red = np.array((.60, .10, .08))
for y0, col, shine in ((512, (.70, .71, .73), .55), (576, (.25, .13, .10), .2)):
    q = np.array(col)*(1+.10*soft[:64, :512]+.08*fine[:64, :512])[..., None]; q[:, z] = red; out[y0:y0+64, 512:, :3] = q; out[y0:y0+64, 512:, 3] = np.where(z, .25, shine)
v, u = np.mgrid[0:384, 0:384]; X, Y = (u-191.5)/188, (v-191.5)/188; r = np.hypot(X, Y); th = np.degrees(np.arctan2(Y, X)); smear = np.exp(-(((th % 120)-60)/26)**2)
solid = np.interp(r, [.10, .16, .35, .8, .985, 1.0], [0, .28, .21, .13, .12, 0])*(.55+.9*smear); tip = np.clip(np.maximum(1-np.abs(r-.90)/.022, 1-np.abs(r-.955)/.022), 0, 1)**.5
out[640:, 512:896, :3] = np.array((.34, .33, .34))*(1-tip[..., None])+np.array((.62, .12, .10))*tip[..., None]; out[640:, 512:896, 3] = np.clip(solid, 0, 1)
Image.fromarray((np.clip(out, 0, 1)*255).astype('u1'), 'RGBA').save(sys.argv[1]+'/kerbach_radial.png')
