"""Paints kerbach_hispano8.png, the Hispano-Suiza 8Be's own picture (1024 px). Usage: python hispano8be_sheet.py OUTDIR
Rows: 0-96 water jacket of a cylinder block, 96-160 cam cover, 160-224 crankcase side, 224-256 plain casting,
256-384 front and 384-512 back of the wooden propeller blade (root left, tip right, leading edge on top),
512-1024 left: the spinning propeller's blurred disc, 512-960 right (512-960 across): face of the radiator,
960-1024: 512-640 end of a block, 640-768 cylinder barrel, 768-1024 free.
In the disc alpha = how solid it is, elsewhere alpha = shine, as on the main sheet."""
import sys, os, numpy as np
from PIL import Image, ImageDraw, ImageFont
S = 1024; here = os.path.dirname(os.path.abspath(__file__)); rng = np.random.default_rng(18)
def noise(cx, cy):                                       # smooth noise, cx and cy = how fine it is along and across the picture
    f = np.fft.fftfreq(S)*S; g = np.fft.rfftfreq(S)*S
    n = np.fft.irfft2(np.fft.rfft2(rng.standard_normal((S, S)))*np.exp(-(f[:, None]/cy)**2-(g/cx)**2), s=(S, S)); return np.clip(n/n.std()*.2, -.5, .5)
soft, fine, grain, streak = noise(14, 14), noise(220, 220), noise(4, 200), noise(3, 50)
F = lambda n: ImageFont.truetype(here+'/SairaStencilOne-Regular.ttf', n)
ENAMEL, ALU = (30, 31, 33), (168, 170, 172); tone = lambda c, k: tuple(int(min(255, max(0, q*k))) for q in c)
im = Image.new('RGB', (S, S), ALU); D = ImageDraw.Draw(im); A = Image.new('L', (S, S), 120); DA = ImageDraw.Draw(A)
def bolt(x, y, r=4, c=(150, 146, 138)): D.ellipse((x-r-2, y-r-2, x+r+2, y+r+2), fill=(22, 22, 24)); D.ellipse((x-r, y-r, x+r, y+r), fill=c); D.ellipse((x-r+1, y-r+1, x, y), fill=(214, 212, 205))
# water jacket, bottom of the block at the top of the row: core plugs, welded seam, plug bosses
D.rectangle((0, 0, S, 95), fill=ENAMEL); DA.rectangle((0, 0, S, 95), fill=130)
for i in range(4):
    c = 128+256*i
    for x, y, r in ((c-62, 34, 13), (c+62, 34, 13), (c, 66, 15)): D.ellipse((x-r, y-r, x+r, y+r), fill=tone(ENAMEL, .6), outline=tone(ENAMEL, 2.5), width=2); D.ellipse((x-r+6, y-r+6, x+r-6, y+r-6), outline=tone(ENAMEL, 1.8), width=2)
    D.line((c+126, 6, c+126, 80), fill=tone(ENAMEL, .4), width=3); D.line((c+129, 6, c+129, 80), fill=tone(ENAMEL, 2.0), width=2); bolt(c-28, 78, 5, (176, 142, 74))
D.line((0, 8, S, 8), fill=tone(ENAMEL, 2.2), width=2); D.line((0, 88, S, 88), fill=tone(ENAMEL, 2.4), width=2)
# cam cover: polished, flange with nuts along both edges, name cast in the middle
for y in (100, 156): D.line((0, y, S, y), fill=tone(ALU, .68), width=4)
for y in (103, 153):
    for x in range(30, S, 107): bolt(x, y, 4, (140, 120, 96))
T = 'KERBACH'; w = D.textlength(T, font=F(26)); m = Image.new('L', (int(w)+4, 32)); ImageDraw.Draw(m).text((2, 0), T, font=F(26), fill=255); m = m.resize((m.width*3, 30)); x0 = (S-m.width)//2
im.paste(tone(ALU, .6), (x0+2, 115), m); im.paste(tone(ALU, 1.28), (x0, 113), m)
# crankcase side
for x in range(0, S, 128): D.line((x+6, 162, x+6, 222), fill=tone(ALU, .66), width=5); D.line((x+10, 162, x+10, 222), fill=tone(ALU, 1.2), width=3); bolt(x+45, 184, 5); bolt(x+94, 184, 5)
D.line((0, 203, S, 203), fill=tone(ALU, .6), width=3)
for x in range(14, S, 32): bolt(x, 213, 4)
# end of a block, cylinder barrel
D.rectangle((512, 960, 639, 1023), fill=ENAMEL); D.rectangle((518, 966, 633, 1017), outline=tone(ENAMEL, 2.3), width=2); D.ellipse((552, 970, 600, 1014), fill=tone(ENAMEL, .6), outline=tone(ENAMEL, 2.3), width=2)
D.rectangle((640, 960, 767, 1023), fill=ENAMEL); D.line((640, 968, 767, 968), fill=tone(ENAMEL, 2.2), width=2)
for x in range(648, 768, 16): bolt(x, 1016, 3)
# radiator: hexagonal tubes with brass edges, dark inside
D.rectangle((512, 512, 1023, 959), fill=(116, 92, 52)); DA.rectangle((512, 512, 1023, 959), fill=70); p = 11
for j in range(48):
    for i in range(-1, 48): x, y = 512+p*(i+.5*(j % 2)), 512+j*9.5; D.polygon([(x+4.6*np.sin(k*np.pi/3), y+4.6*np.cos(k*np.pi/3)) for k in range(6)], fill=(13, 13, 14))
rgb = np.asarray(im)/255.*(1+.22*soft+.08*fine)[..., None]; a = np.asarray(A)/255.
# varnished walnut, glued up from planks: the joints show as curved lines where the blade is carved through them
u, v = np.meshgrid(np.arange(S)/S, np.arange(128)/128)
for y0, k in ((256, 1.), (384, .9)):
    n = slice(y0, y0+128); plank = (v-.5)*(4.2-1.8*u)+1.6*np.sqrt(u+.02)+.25*streak[n]; q = np.floor(plank); edge = np.abs(plank-np.round(plank))
    shade = k*(1+.09*np.sin(q*2.4))*(1+.50*grain[n]+.28*streak[n]+.08*fine[n])*np.where(edge < .03, .7, 1); wood = np.array((.66, .36, .135))*shade[..., None]
    # brass sheath on the leading edge of the outer half, with a scalloped border and rivets
    s = (u-.50)*26; depth = .20+.10*np.sqrt(np.clip(1-(2*(s % 1)-1)**2, 0, 1)); brass = (u > .50) & ((v < depth) | (u > .965)); rim = (u > .50) & (np.abs(v-depth) < .022) & (u < .965)
    wood[brass] = (np.array((.50, .42, .25))*(1+.4*soft[n]+.2*fine[n])[..., None])[brass]; wood[rim] = (.17, .10, .05)
    dot = (u > .5) & (np.hypot(((s % 1)-.5)*39.4/3, (v-.22)*128/3) < 1); wood[dot] = (.72, .66, .48); rgb[n] = wood; a[n] = .5
im = Image.fromarray((np.clip(rgb, 0, 1)*255).astype('u1')); D = ImageDraw.Draw(im)
for i, t in enumerate(('220 HP HISPANO-SUIZA', 'KERBACH ENGINEERING', 'D 2500  P 2150')): D.text((205, 292+i*18), t, font=F(13), fill=(74, 36, 16))
D.rectangle((430, 300, 482, 332), fill=(206, 186, 132), outline=(70, 44, 22)); D.text((437, 304), 'SERIE', font=F(12), fill=(60, 40, 24)); D.text((444, 317), '2223', font=F(12), fill=(60, 40, 24))
out = np.zeros((S, S, 4)); out[..., :3] = np.asarray(im)/255; out[..., 3] = a
# two soft smears of wood on a faint veil, thinner outwards as the blades go faster, brass at the rim
q = np.mgrid[0:512, 0:512]-255.5; r = np.hypot(q[1], q[0])/250; th = np.degrees(np.arctan2(q[0], q[1])); smear = np.exp(-(((th % 180)-90)/34)**2)
solid = np.interp(r, [0, .09, .2, .4, .8, .97, 1.], [0, .42, .34, .26, .19, .13, 0])*(.5+.95*smear); t = np.clip((r-.6)/.4, 0, 1)[..., None]*.6
out[512:, :512, :3] = np.array((.50, .29, .13))*(1-t)+np.array((.46, .38, .24))*t; out[512:, :512, 3] = np.clip(solid, 0, 1)
Image.fromarray((np.clip(out, 0, 1)*255).astype('u1'), 'RGBA').save(sys.argv[1]+'/kerbach_hispano8.png')
