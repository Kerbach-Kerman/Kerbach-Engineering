"""Paints kerbach_db605.png, the DB 605's own picture (1024 px, same layout rules as kerbach_radial.png, see propkit.py).
Usage: python db605_sheet.py OUTDIR
Rows: 0-128 front and 128-256 back of the broad wooden-looking VDM blade in dark green (root left, tip right), 256-512 spare,
512-1024 left: the spinning propeller's blurred disc (alpha = how solid it is). Elsewhere alpha = shine."""
import sys, os, numpy as np
from PIL import Image, ImageDraw, ImageFont
S = 1024; here = os.path.dirname(os.path.abspath(__file__)); rng = np.random.default_rng(605)
out = np.zeros((S, S, 4)); out[...] = (.10, .11, .10, .2)
def grain(h, w):                                        # long streaks along the blade
    n = rng.standard_normal((h, w)); f = np.fft.fftfreq(h)*h; g = np.fft.rfftfreq(w)*w
    n = np.fft.irfft2(np.fft.rfft2(n)*np.exp(-(f[:, None]/40)**2-(g/14)**2), s=(h, w)); return np.clip(n/n.std()*.2, -.5, .5)
for y0, col in ((0, (.150, .185, .150)), (128, (.125, .150, .125))): out[y0:y0+128, :, :3] = np.array(col)*(1+.35*grain(128, S))[..., None]
im = Image.fromarray((np.clip(out[..., :3], 0, 1)*255).astype('u1')); D = ImageDraw.Draw(im); F = lambda n: ImageFont.truetype(here+'/SairaStencilOne-Regular.ttf', n)
for i, (t, n) in enumerate((('KERBACH ENGINEERING', 15), ('PROPELLER  DWG NO 605', 12), ('DIA 3.00 M', 12))): D.text((262, 35+i*19), t, font=F(n), fill=(168, 172, 160))
for y0 in (0, 128):
    for x in range(360, 1020, 3):                       # paint worn off the leading edge
        h = int(rng.integers(0, 2+int(6*(x-360)/660))); D.line((x, y0+1, x, y0+1+h), fill=(118, 120, 116))
out[..., :3] = np.asarray(im)/255
v, u = np.mgrid[0:512, 0:512]; X, Y = (u-255.5)/250, (v-255.5)/250; r = np.hypot(X, Y); th = np.degrees(np.arctan2(Y, X))
smear = np.exp(-(((th % 120)-60)/28)**2); solid = np.interp(r, [.10, .23, .40, .8, .985, 1.0], [0, .32, .27, .17, .12, 0])*(.55+.9*smear)
out[512:, :512, :3] = (.115, .135, .115); out[512:, :512, 3] = solid; out[512:, 512:] = (.10, .11, .10, .2)
Image.fromarray((np.clip(out, 0, 1)*255).astype('u1'), 'RGBA').save(sys.argv[1]+'/kerbach_db605.png')
