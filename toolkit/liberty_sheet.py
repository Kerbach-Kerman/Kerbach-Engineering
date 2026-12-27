"""Paints kerbach_liberty.png, the Liberty L-12's own picture (1024 px). Usage: python liberty_sheet.py OUTDIR
Rows: 0-128 cylinder with its welded water jacket (base at the top of the strip, head at the bottom), 128-192 valve springs, 192-320 crankcase side,
320-416 ash engine bearers, 416-512: 0-512 radiator core, 512-768 end of the crankcase, 768-1024 plain cast aluminium.
512-1024 left: the spinning propeller's blurred disc (alpha = how solid). Right half: 512-640 front and 640-768 back of the wooden blade with its brass tip
(root left, tip right), 768-832 camshaft housing, 832-896 the wood of the propeller's boss, 896-1024 free. Elsewhere alpha = shine."""
import os, sys, numpy as np
from PIL import Image, ImageDraw, ImageFont
S = 1024; here = os.path.dirname(os.path.abspath(__file__)); rng = np.random.default_rng(12)
def noise(cx, cy):                                       # smooth noise, cx and cy = how fine it is along and across the picture
    f = np.fft.fftfreq(S)*S; g = np.fft.rfftfreq(S)*S
    n = np.fft.irfft2(np.fft.rfft2(rng.standard_normal((S, S)))*np.exp(-(f[:, None]/cy)**2-(g/cx)**2), s=(S, S)); return np.clip(n/n.std()*.2, -.5, .5)
soft, fine, grain, streak = noise(14, 14), noise(220, 220), noise(5, 260), noise(3, 60)
METAL, OLIVE, CAM = (158, 160, 160), (62, 65, 48), (120, 121, 118)
im = Image.new('RGB', (S, S), METAL); D = ImageDraw.Draw(im); A = Image.new('L', (S, S), 100); DA = ImageDraw.Draw(A)
F = lambda n: ImageFont.truetype(here+'/SairaStencilOne-Regular.ttf', n); tone = lambda c, k: tuple(int(min(255, max(0, q*k+(k > 1)*14*(k-1)))) for q in c)
def rect(r, c, shine): D.rectangle(r, fill=c); DA.rectangle(r, fill=shine)
def bolt(x, y, r=4, c=(170, 171, 173)): D.ellipse((x-r-2, y-r-2, x+r+2, y+r+2), fill=(40, 40, 40)); D.ellipse((x-r, y-r, x+r, y+r), fill=c); D.ellipse((x-r+1, y-r+1, x, y), fill=(222, 223, 225))
# cylinder: studded flange, bare steel barrel, olive drab jacket with weld seams
rect((0, 0, S, 127), OLIVE, 70); rect((0, 0, S, 14), (112, 112, 110), 120)
for x in range(26, S, 102): bolt(x, 7, 5)
for y in (17, 44, 92): D.line((0, y, S, y), fill=tone(OLIVE, .5), width=3); D.line((0, y+3, S, y+3), fill=tone(OLIVE, 1.9), width=2)
for x in (0, 256, 512, 768): D.line((x+1, 20, x+1, 127), fill=tone(OLIVE, .6), width=3); D.line((x+5, 20, x+5, 127), fill=tone(OLIVE, 1.7), width=2)
# valve springs: coils
rect((0, 128, S, 191), (38, 38, 38), 60)
for y in range(130, 190, 10): D.rectangle((0, y, S, y+5), fill=(128, 128, 126)); D.line((0, y+1, S, y+1), fill=(196, 196, 194), width=2)
# crankcase: a web between every two cylinders, bolted flange below
for x in range(0, S, 171):
    D.line((x+8, 194, x+8, 292), fill=tone(METAL, .6), width=6); D.line((x+13, 194, x+13, 292), fill=tone(METAL, 1.25), width=4)
    D.rounded_rectangle((x+36, 214, x+152, 276), 14, outline=tone(METAL, .75), width=4); D.rounded_rectangle((x+38, 217, x+152, 277), 14, outline=tone(METAL, 1.2), width=2); bolt(x+94, 246, 7, (132, 133, 134))
D.rectangle((0, 294, S, 320), fill=tone(METAL, .88)); D.line((0, 294, S, 294), fill=tone(METAL, 1.3), width=2)
for x in range(14, S, 34): bolt(x, 307, 5)
# radiator core: small dark cells
rect((0, 416, 511, 511), (40, 40, 41), 40)
for x in range(0, 512, 8): D.line((x, 416, x, 511), fill=(104, 101, 92), width=2)
for y in range(416, 512, 8): D.line((0, y, 511, y), fill=(104, 101, 92), width=2)
# end of the crankcase
D.rectangle((518, 422, 761, 505), outline=tone(METAL, .7), width=3)
for x in range(530, 760, 26): bolt(x, 426, 4); bolt(x, 502, 4)
D.polygon([(640, 440), (612, 484), (668, 484)], fill=tone(METAL, .75), outline=tone(METAL, 1.3)); bolt(640, 470, 5)
# camshaft housing: a bolted carrier over each cylinder
rect((512, 768, S, 831), CAM, 110)
for i in range(6):
    x = 512+i*85.33; D.rectangle((x+16, 770, x+70, 829), fill=tone(CAM, 1.18), outline=tone(CAM, .6), width=2)
    for bx in (x+24, x+62): bolt(bx, 780, 4); bolt(bx, 819, 4)
rgb = np.asarray(im, 'f4').copy()/255; a = np.asarray(A, 'f4').copy()/255
rgb *= (1+.28*soft+.10*fine)[..., None]
# wood: planks glued together, the joints show as curved lines where the blade is carved through them
def wood(y0, h, x0, w, colour, planks, curve, shade=1.):
    u, v = np.meshgrid(np.arange(w)/w, np.arange(h)/h); n = np.s_[y0:y0+h, x0:x0+w]; p = (v-.5)*planks+curve*np.sqrt(u+.02)+.22*streak[n]; k = np.floor(p); edge = np.abs(p-np.round(p))
    rgb[n] = np.array(colour)*(shade*(1+.10*np.sin(k*2.4))*(1+.6*grain[n]+.3*streak[n]+.08*fine[n])*np.where(edge < .03, .66, 1))[..., None]; a[n] = .5
MAHOG = (.60, .325, .135)
wood(320, 96, 0, S, (.62, .49, .31), 1.2, .1); wood(832, 64, 512, 512, MAHOG, 5, 0)
for y0, k in ((512, 1.), (640, .9)):
    wood(y0, 128, 512, 512, MAHOG, 4, 1.5, k); u, v = np.meshgrid(np.arange(512)/512, np.arange(128)/128); n = np.s_[y0:y0+128, 512:]
    lead = v                                             # 0 = leading edge, as propkit.blades() lays it out
    brass = (u > .80+.16*np.clip(lead, 0, 1)**.8) | ((lead < .15) & (u > .42)); m = brass[..., None]
    gap = (lead < .15) & (u < .80) & ((u*512 % 48) < 2)
    rgb[n] = np.where(m, np.array((.47, .40, .22))*(1+.5*soft[n]+.2*fine[n]+.1*k)[..., None]*np.where(gap, .5, 1)[..., None], rgb[n]); a[n] = np.where(brass, .6, .5)
im = Image.fromarray((np.clip(rgb, 0, 1)*255).astype('u1')); D = ImageDraw.Draw(im)
for y0 in (512, 640):
    for x in range(730, 920, 12): D.ellipse((x, y0+13, x+3, y0+16), fill=(168, 164, 150))
    for x, y in ((948, 30), (962, 50), (976, 72), (985, 94), (985, 28), (1000, 50), (1002, 78)): D.ellipse((x-3, y0+y-3, x+3, y0+y+3), fill=(170, 110, 70), outline=(176, 174, 166))
for i, t in enumerate(('ENG USA 12', 'KERBACH ENGINEERING', 'STANDING RPM 1470')): D.text((622, 556+i*14), t, font=F(11), fill=(56, 26, 12))
out = np.zeros((S, S, 4)); out[..., :3] = np.asarray(im)/255; out[..., 3] = a
q = np.mgrid[0:512, 0:512]-255.5; r, th = np.hypot(q[1], q[0])/250, np.degrees(np.arctan2(q[0], q[1])); smear = np.exp(-(((th % 180)-90)/34)**2)
tip = np.clip((r-.84)/.05, 0, 1)[..., None]
out[512:, :512, :3] = np.array((.44, .25, .12))*(1-tip)+np.array((.45, .38, .20))*tip; out[512:, :512, 3] = np.clip(np.interp(r, [0, .09, .2, .4, .8, .97, 1.], [0, .42, .34, .26, .19, .13, 0])*(.5+.95*smear), 0, 1)
Image.fromarray((np.clip(out, 0, 1)*255).astype('u1'), 'RGBA').save(sys.argv[1]+'/kerbach_liberty.png')
