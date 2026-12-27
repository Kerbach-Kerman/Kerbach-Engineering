"""Paints kerbach_a74.png, the Fiat A.74's own picture (1024 px). Usage: python a74_sheet.py OUTDIR (kerbach_radial.png must be in OUTDIR)
Rows: 0-128 barrel fins, 128-256 head fins, 384-512 rocker box castings (all three from kerbach_radial.png, darkened), 256-384 front of the
blue-grey propeller blade (root left, tip right), 512-640 its black back, 640-1024 left: the blurred disc (alpha = how solid it is),
640-1024 right: grey-green nose case. Elsewhere alpha = shine, as on the main sheet."""
import sys, os, numpy as np
from PIL import Image, ImageDraw, ImageFont
S = 1024; here = os.path.dirname(os.path.abspath(__file__)); rng = np.random.default_rng(74)
f = np.fft.fftfreq(S)*S; g = np.fft.rfftfreq(S)*S
def noise(c): n = np.fft.irfft2(np.fft.rfft2(rng.standard_normal((S, S)))*np.exp(-(f[:, None]**2+g**2)/c**2), s=(S, S)); return np.clip(n/n.std()*.2, -.5, .5)
soft, fine = noise(14), noise(220); src = np.asarray(Image.open(sys.argv[1]+'/kerbach_radial.png').convert('RGBA'), 'f4')/255
rgb = np.zeros((S, S, 3)); a = np.full((S, S), .25); rgb[:512] = src[:512, :, :3]; a[:512] = src[:512, :, 3]
rgb[:256] *= .62; rgb[384:512] *= .42
rgb[256:384] = np.array((.47, .56, .62))*(1+.07*soft[256:384]+.05*fine[256:384])[..., None]; a[256:384] = .32
rgb[512:640] = np.array((.075, .077, .082))*(1+.3*soft[512:640]+.1*fine[512:640])[..., None]; a[512:640] = .15
rgb[640:, 400:] = np.array((.40, .43, .37))*(1+.15*soft[640:, 400:]+.10*fine[640:, 400:])[..., None]; a[640:, 400:] = .3
im = Image.fromarray((np.clip(rgb, 0, 1)*255).astype('u1')); D = ImageDraw.Draw(im); F = lambda n: ImageFont.truetype(here+'/SairaStencilOne-Regular.ttf', n)
ink = (28, 32, 36); cx, cy = 500, 322                      # maker's badge halfway out, an oval with the company's name
D.ellipse((cx-66, cy-31, cx+66, cy+31), outline=ink, width=3); D.ellipse((cx-59, cy-25, cx+59, cy+25), outline=ink, width=1); D.text((cx, cy), 'KERBACH', font=F(23), fill=ink, anchor='mm')
D.text((330, cy), '3D.41', font=F(13), fill=ink, anchor='mm')
for x in range(380, 1020, 3): D.line((x, 257, x, 257+int(rng.integers(0, 2+int(6*(x-380)/640)))), fill=(176, 180, 183))      # worn leading edge
rgb = np.asarray(im, 'f4')/255
v, u = np.mgrid[0:384, 0:384]; X, Y = (u-191.5)/188, (v-191.5)/188; r = np.hypot(X, Y); th = np.degrees(np.arctan2(Y, X)); smear = np.exp(-(((th % 120)-60)/26)**2)
solid = np.interp(r, [.10, .16, .35, .8, .97, 1.0], [0, .28, .21, .13, .11, 0])*(.55+.9*smear)
rgb[640:, :384] = (.30, .34, .37); a[640:, :384] = np.clip(solid, 0, 1)
Image.fromarray((np.clip(np.dstack((rgb, a)), 0, 1)*255).astype('u1'), 'RGBA').save(sys.argv[1]+'/kerbach_a74.png')
