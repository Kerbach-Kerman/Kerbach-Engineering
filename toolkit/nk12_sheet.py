"""Paints kerbach_nk12.png, the NK-12's own picture (1024 px): its propeller blade and the blurred disc of four blades.
Usage: python nk12_sheet.py OUTDIR
Rows: 0-128 front of the blade, 128-256 its back (root left, tip right), 256-384 front of the rear propeller's blade (lettering
upside down, because that blade is a mirror image), 384-512 free. 512-1024 left: blurred disc (alpha = how solid it is).
Elsewhere alpha = shine, as on the main sheet."""
import sys, os, numpy as np
from PIL import Image, ImageDraw, ImageFont
S = 1024; here = os.path.dirname(os.path.abspath(__file__)); rng = np.random.default_rng(12)
f = np.fft.fftfreq(S)*S; g = np.fft.rfftfreq(S)*S
def noise(c): n = np.fft.irfft2(np.fft.rfft2(rng.standard_normal((S, S)))*np.exp(-(f[:, None]**2+g**2)/c**2), s=(S, S)); return np.clip(n/n.std()*.2, -.5, .5)
soft, fine = noise(14), noise(220); rgb = np.zeros((S, S, 3)); a = np.full((S, S), .22)
rgb[:128] = (.085, .088, .094); rgb[128:512] = (.105, .108, .115); rgb[:512] *= (1+.35*soft[:512]+.12*fine[:512])[..., None]
im = Image.fromarray((np.clip(rgb, 0, 1)*255).astype('u1')); D = ImageDraw.Draw(im); F = lambda n: ImageFont.truetype(here+'/SairaStencilOne-Regular.ttf', n)
for y0 in (0, 128):
    D.rectangle((968, y0, S, y0+127), fill=(222, 170, 36))                                    # yellow tip
    D.rectangle((230, y0, 700, y0+15), fill=(58, 59, 62)); D.line((230, y0+16, 700, y0+16), fill=(24, 24, 26), width=2)      # de-icing strip on the leading edge
    for x in range(700, 966, 3): D.line((x, y0+1, x, y0+1+int(rng.integers(0, 3+int(7*(x-700)/266)))), fill=(128, 128, 130))    # worn paint
for i, (t, n) in enumerate((('KERBACH ENGINEERING', 17), ('PROPELLER  5.6 M', 13), ('FRONT AND REAR ARE NOT ALIKE', 11))): D.text((270, 44+i*20), t, font=F(n), fill=(205, 206, 208))
t = im.crop((262, 24, 700, 128)).transpose(Image.Transpose.FLIP_TOP_BOTTOM)           # before pasting: the same blade with its lettering turned
im.paste(im.crop((0, 0, S, 128)), (0, 256)); im.paste(t, (262, 280)); rgb = np.asarray(im, 'f4')/255
v, u = np.mgrid[0:512, 0:512]; X, Y = (u-255.5)/250, (v-255.5)/250; r = np.hypot(X, Y); th = np.degrees(np.arctan2(Y, X))
smear = np.exp(-(((th % 90)-45)/20)**2); solid = np.interp(r, [.13, .17, .35, .8, .985, 1.0], [0, .26, .20, .12, .10, 0])*(.55+.9*smear)      # thin, because two discs overlap
tip = np.clip(1-np.abs(r-.972)/.028, 0, 1)**.5*(r < 1); d = np.array((.10, .10, .11))*(1-tip[..., None])+np.array((.80, .61, .14))*tip[..., None]
out = np.zeros((S, S, 4)); out[..., :3] = rgb; out[..., 3] = a; out[512:, :512, :3] = d; out[512:, :512, 3] = np.clip(solid, 0, 1); out[512:, 512:] = (.10, .10, .11, 0)
Image.fromarray((np.clip(out, 0, 1)*255).astype('u1'), 'RGBA').save(sys.argv[1]+'/kerbach_nk12.png')
