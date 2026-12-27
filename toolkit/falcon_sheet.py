"""Paints kerbach_falcon.png, the Falcon III's own picture (1024 px). Usage: python falcon_sheet.py OUTDIR
Rows: 0-96 black water jacket of one cylinder (foot at the top), 96-128 plain cast aluminium, 128-224 crankcase side with name plates,
224-256 plain aluminium with bolts, 256-384 front and 384-512 back of the wooden propeller blade (root left, tip right, dark cloth at the tip),
512-1024 left: the spinning propeller's blurred disc (alpha = how solid it is). The lower right is free. Elsewhere alpha = shine."""
import sys, os, numpy as np
from PIL import Image, ImageDraw, ImageFont
S = 1024; here = os.path.dirname(os.path.abspath(__file__)); rng = np.random.default_rng(275)
def noise(cx, cy):                                       # smooth noise, cx and cy = how fine it is along and across the picture
    f = np.fft.fftfreq(S)*S; g = np.fft.rfftfreq(S)*S
    n = np.fft.irfft2(np.fft.rfft2(rng.standard_normal((S, S)))*np.exp(-(f[:, None]/cy)**2-(g/cx)**2), s=(S, S)); return np.clip(n/n.std()*.2, -.5, .5)
soft, fine, grain, streak = noise(14, 14), noise(220, 220), noise(5, 260), noise(3, 60); rgb = np.zeros((S, S, 3)); a = np.full((S, S), .4)
# jacket: black enamel over welded sheet steel, a seam up each side, bands at foot and head
x = np.arange(S); rgb[:96] = (.055, .057, .062); a[:96] = .55
for c in (0, 256, 512, 768): d = np.minimum(abs(x-c), S-abs(x-c)); rgb[:96] += (np.where(d < 9, .10, 0)-np.where((d >= 9) & (d < 15), .03, 0))[None, :, None]
rgb[4:9] = .22; rgb[88:92] = .17; rgb[9:11] = .02
rgb[96:256] = (.60, .61, .62)
rgb[:256] *= (1+.28*soft[:256]+.10*fine[:256])[..., None]
u, v = np.meshgrid(np.arange(S)/S, np.arange(128)/128)
for y0, tone in ((256, 1.), (384, .9)):                  # varnished walnut, glued up from planks that show as curved lines
    n = slice(y0, y0+128); plank = (v-.5)*(4.6-1.8*u)+1.5*np.sqrt(u+.02)+.25*streak[n]; k = np.floor(plank); edge = np.abs(plank-np.round(plank))
    shade = tone*(1+.10*np.sin(k*2.4))*(1+.75*grain[n]+.35*streak[n]+.10*fine[n])*np.where(edge < .035, .62, 1)
    rgb[n] = np.array((.40, .175, .075))*shade[..., None]; a[n] = .5
    tip = u[0] > .835; rgb[y0:y0+128, tip] = np.array((.085, .10, .085))*(1+.4*fine[n][:, tip]+.3*soft[n][:, tip])[..., None]; a[y0:y0+128, tip] = .12
im = Image.fromarray((np.clip(rgb, 0, 1)*255).astype('u1')); D = ImageDraw.Draw(im); F = lambda n: ImageFont.truetype(here+'/SairaStencilOne-Regular.ttf', n)
def bolt(x, y, r=4): D.ellipse((x-r-2, y-r-1, x+r+2, y+r+3), fill=(66, 67, 69)); D.ellipse((x-r, y-r, x+r, y+r), fill=(178, 180, 182)); D.ellipse((x-r+1, y-r+1, x, y), fill=(226, 227, 229))
# crankcase side: raised frame, two brass plates, bolted joint to the sump along the lower edge
D.rounded_rectangle((60, 138, 964, 196), 10, outline=(108, 109, 111), width=5); D.rounded_rectangle((63, 141, 967, 199), 10, outline=(196, 197, 199), width=2)
for x0, x1 in ((330, 440), (560, 640)): D.rectangle((x0, 150, x1, 186), fill=(158, 126, 62), outline=(84, 66, 34), width=2)
for i, (t, n) in enumerate((('KERBACH', 17), ('FALCON III  275 HP', 9))): D.text((340, 151+i*20), t, font=F(n), fill=(44, 34, 20))
for i, t in enumerate(('B.H.P. 275', 'R.P.M. 2200')): D.text((570, 155+i*14), t, font=F(9), fill=(44, 34, 20))
D.line((0, 205, S, 205), fill=(88, 89, 91), width=2)
for q in range(14, S, 31): bolt(q, 214, 4); bolt(q, 240, 4)
for i, t in enumerate(('BRISTOL FIGHTER', 'KERBACH ENGINEERING', 'D 2950  P 2850')): D.text((215, 290+i*18), t, font=F(13), fill=(40, 18, 10))
out = np.zeros((S, S, 4)); out[..., :3] = np.asarray(im)/255; out[..., 3] = a
q = np.mgrid[0:512, 0:512]-255.5; r = np.hypot(q[1], q[0])/250; th = np.degrees(np.arctan2(q[0], q[1])); smear = np.exp(-(((th % 180)-90)/34)**2)
solid = np.interp(r, [0, .09, .2, .4, .8, .97, 1.], [0, .42, .34, .26, .19, .13, 0])*(.5+.95*smear); t = np.clip((r-.80)/.06, 0, 1)[..., None]
out[512:, :512, :3] = np.array((.31, .15, .07))*(1-t)+np.array((.10, .11, .09))*t; out[512:, :512, 3] = np.clip(solid, 0, 1); out[512:, 512:] = (.1, .1, .1, .2)
Image.fromarray((np.clip(out, 0, 1)*255).astype('u1'), 'RGBA').save(sys.argv[1]+'/kerbach_falcon.png')
