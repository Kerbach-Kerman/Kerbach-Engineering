"""Paints kerbach_mercedes.png, the Mercedes D.IIIa's own picture (1024 px). Usage: python mercedes_sheet.py OUTDIR
Rows: 0-128 cylinder water jacket (once around, foot of the cylinder at the top), 128-256 side of the crankcase (front left, rear right),
256-384 front and 384-512 back of the wooden propeller blade (root left, tip right).
Below, left half: 512-1024 blurred disc (alpha = how solid). Right half: 512-592 sump, 592-640 valve springs, 640-704 exhaust pipe,
704-832: 512-640 round front cover, 640-768 end of the crankcase, 768-896 cylinder top, 832-896 camshaft tube. Elsewhere alpha = shine."""
import sys, os, numpy as np
from PIL import Image, ImageDraw, ImageFont
S = 1024; here = os.path.dirname(os.path.abspath(__file__)); rng = np.random.default_rng(18); f, g = np.fft.fftfreq(S)*S, np.fft.rfftfreq(S)*S
def noise(cx, cy): n = np.fft.irfft2(np.fft.rfft2(rng.standard_normal((S, S)))*np.exp(-(f[:, None]/cy)**2-(g/cx)**2), s=(S, S)); return np.clip(n/n.std()*.2, -.5, .5)
soft, fine, grain, streak = noise(14, 14), noise(220, 220), noise(5, 260), noise(3, 60)
ENAMEL, ALU = (34, 36, 42), (164, 164, 161)
im = Image.new('RGB', (S, S), ALU); D = ImageDraw.Draw(im); A = Image.new('L', (S, S), 105); DA = ImageDraw.Draw(A); F = lambda n: ImageFont.truetype(here+'/SairaStencilOne-Regular.ttf', n)
tone = lambda c, k: tuple(int(min(255, max(0, q*k))) for q in c)
def bolt(x, y, r=4, c=(120, 116, 108)): D.ellipse((x-r-2, y-r-2, x+r+2, y+r+2), fill=(50, 49, 48)); D.ellipse((x-r, y-r, x+r, y+r), fill=c); D.ellipse((x-r+1, y-r+1, x, y), fill=tone(c, 1.45))
# water jacket: bare steel foot, welded seam, pressed panel lines, plugs
D.rectangle((0, 0, S, 128), fill=ENAMEL); DA.rectangle((0, 0, S, 128), fill=135)
D.rectangle((0, 0, S, 26), fill=(74, 75, 80)); D.line((0, 27, S, 27), fill=(14, 14, 16), width=3); D.line((0, 31, S, 31), fill=tone(ENAMEL, 2.4), width=3); D.line((0, 108, S, 108), fill=tone(ENAMEL, 2.0), width=2); D.line((0, 111, S, 111), fill=(14, 14, 16), width=2)
for x in (128, 640): D.line((x, 32, x, 106), fill=tone(ENAMEL, 1.9), width=3); D.line((x+4, 32, x+4, 106), fill=(16, 16, 18), width=2)
for x in range(0, S, 256): bolt(x+60, 52, 5, (84, 84, 88)); bolt(x+190, 88, 5, (84, 84, 88))
# side of the crankcase: webs, maker's plate, bolted joint
for x in range(0, S, 171): D.line((x+20, 130, x+20, 226), fill=tone(ALU, .68), width=6); D.line((x+25, 130, x+25, 226), fill=tone(ALU, 1.3), width=3); bolt(x+60, 146, 6); bolt(x+150, 146, 6)
D.rectangle((392, 160, 500, 212), fill=(112, 114, 112), outline=(70, 70, 68), width=2)
for i, (t, n) in enumerate((('KERBACH', 17), ('ENGINEERING', 11), ('180 PS', 12))): D.text((446, 170+i*15), t, font=F(n), fill=(34, 34, 32), anchor='mm')
D.rectangle((0, 226, S, 256), fill=tone(ALU, .88)); D.line((0, 240, S, 240), fill=(60, 60, 58), width=2); D.line((0, 226, S, 226), fill=tone(ALU, 1.3), width=2)
for x in range(14, S, 34): bolt(x, 233, 3)
# sump, camshaft tube
for x in range(520, S, 72): D.line((x, 512, x, 592), fill=tone(ALU, .72), width=4); D.line((x+4, 512, x+4, 592), fill=tone(ALU, 1.25), width=2)
D.ellipse((736, 536, 786, 570), fill=(48, 47, 45), outline=tone(ALU, 1.3), width=3)
D.rectangle((512, 832, S, 896), fill=ENAMEL); DA.rectangle((512, 832, S, 896), fill=135)
for x in range(512, S, 85): D.rectangle((x, 832, x+9, 896), fill=tone(ENAMEL, 2.0)); D.line((x+11, 832, x+11, 896), fill=(14, 14, 16), width=2)
# round cover on the nose, crankcase end, cylinder top
D.rectangle((512, 704, 768, 832), fill=ALU)
for r, k in ((62, .92), (44, 1.12), (24, .7)): D.ellipse((576-r, 768-r, 576+r, 768+r), fill=tone(ALU, k), outline=tone(ALU, .6), width=2)
for i in range(16): bolt(576+53*np.cos(i*np.pi/8), 768+53*np.sin(i*np.pi/8), 3, (132, 92, 62))
D.rectangle((646, 710, 762, 826), outline=tone(ALU, .7), width=3)
for x in range(656, 760, 24): bolt(x, 718, 3); bolt(x, 818, 3)
D.rectangle((768, 704, 896, 832), fill=ENAMEL); DA.rectangle((768, 704, 896, 832), fill=135)
for k in range(8): bolt(832+48*np.cos(k*np.pi/4), 768+48*np.sin(k*np.pi/4), 4, (84, 84, 88))
rgb = np.asarray(im, 'f4').copy()/255; a = np.asarray(A, 'f4').copy()/255; y = np.arange(S)
t = ((y[592:640]-592) % 8)/8; rgb[592:640, 512:] = np.where((t < .55)[:, None, None], np.array((.40, .39, .38))*(1.2-t)[:, None, None], .045)      # coils
q = np.linspace(0, 1, 512)[None, :, None]; rgb[640:704, 512:] = (np.array((.27, .20, .165))*(1-q)+np.array((.36, .30, .26))*q)*(1+.9*soft[640:704, 512:, None]); a[640:704, 512:] = .22
rgb *= (1+.28*soft+.10*fine)[..., None]
# varnished walnut and ash, glued up from planks: the joints show as curved lines where the blade is carved through them
u, v = np.meshgrid(np.arange(S)/S, np.arange(128)/128)
for y0, k0 in ((256, 1.), (384, .9)):
    n = slice(y0, y0+128); plank = (v-.5)*(4.6-1.9*u)+1.5*np.sqrt(u+.02)+.25*streak[n]; k = np.floor(plank); edge = np.abs(plank-np.round(plank))
    s = k0*(1+.75*grain[n]+.35*streak[n]+.10*fine[n])*np.where(edge < .035, .65, 1); c = np.where((k % 2 == 0)[..., None], (.27, .135, .068), (.36, .19, .090)); rgb[n] = c*s[..., None]; a[n] = .5
im = Image.fromarray((np.clip(rgb, 0, 1)*255).astype('u1')); D = ImageDraw.Draw(im)
# maker's badge half way out, stamps near the root
cx, cy = 600, 320
for r, c in ((25, (214, 208, 190)), (22, (46, 26, 16)), (13, (214, 208, 190)), (10, (46, 26, 16))): D.ellipse((cx-r, cy-r*.95, cx+r, cy+r*.95), fill=c)
K = Image.new('L', (40, 40)); ImageDraw.Draw(K).text((20, 20), 'K', font=F(17), fill=255, anchor='mm'); K = K.rotate(90); im.paste((214, 208, 190), (cx-20, cy-20), K)
for i in range(16): q = i*np.pi/8; D.ellipse((cx+17.5*np.cos(q)-1.5, cy+17*np.sin(q)-1.5, cx+17.5*np.cos(q)+1.5, cy+17*np.sin(q)+1.5), fill=(214, 208, 190))
for i, t in enumerate(('KERBACH ENGINEERING', '180 PS MERCEDES', 'D 278  ST 205')): D.text((330, 292+i*18), t, font=F(13), fill=(196, 178, 140))
out = np.zeros((S, S, 4)); out[..., :3] = np.asarray(im)/255; out[..., 3] = a
# blurred propeller: two soft smears of wood on a faint veil, thinner outwards as the blades go faster
z = np.mgrid[0:512, 0:512]-255.5; r = np.hypot(z[1], z[0])/250; th = np.degrees(np.arctan2(z[0], z[1])); smear = np.exp(-(((th % 180)-90)/34)**2)
solid = np.interp(r, [0, .2, .4, .8, .97, 1.], [.42, .36, .27, .19, .12, 0])*(.5+.95*smear)
out[512:, :512, :3] = (.25, .145, .085); out[512:, :512, 3] = np.clip(solid, 0, 1)
Image.fromarray((np.clip(out, 0, 1)*255).astype('u1'), 'RGBA').save(sys.argv[1]+'/kerbach_mercedes.png')
