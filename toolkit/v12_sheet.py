"""Paints the extra picture of a V12 engine (1024 px): block castings, exhaust stubs, propeller blade and its blurred disc.
paint(folder, name, ...) can be called by other V12 engines with their own colours and lettering. Usage for the Merlin: python v12_sheet.py OUTDIR
Rows: 0-128 cylinder block and head, 128-224 cam cover with lettering, 224-352 crankcase side, 352-416 sump,
416-512: 0-256 end of a block, 256-512 ribbed box (intercooler), 512-768 round casting with bolts, 768-1024 free.
512-1024 left: blurred disc (alpha = how solid). Right half: 512-576 blade front, 576-640 blade back, 640-704 exhaust stub, 704-1024 free. Elsewhere alpha = shine."""
import os, sys, numpy as np
from PIL import Image, ImageDraw, ImageFont
S = 1024; here = os.path.dirname(os.path.abspath(__file__))
def paint(out, name, enamel=(26, 27, 29), metal=(150, 152, 155), title='KERBACH', ink=(176, 44, 34), blade=((30, 31, 33), (30, 31, 33)), tip=(226, 168, 34), blades=4, stencil=True, seed=61):
    rng = np.random.default_rng(seed); f, g = np.fft.fftfreq(S)*S, np.fft.rfftfreq(S)*S
    def noise(c): n = np.fft.irfft2(np.fft.rfft2(rng.standard_normal((S, S)))*np.exp(-(f[:, None]**2+g**2)/c**2), s=(S, S)); return np.clip(n/n.std()*.2, -.5, .5)
    soft, fine = noise(14), noise(220); im = Image.new('RGB', (S, S), metal); D = ImageDraw.Draw(im); A = Image.new('L', (S, S), 110); DA = ImageDraw.Draw(A)
    F = lambda n: ImageFont.truetype(here+'/SairaStencilOne-Regular.ttf', n); tone = lambda c, k: tuple(int(min(255, max(0, q*k+(k > 1)*14*(k-1)))) for q in c)
    def rect(r, c, shine): D.rectangle(r, fill=c); DA.rectangle(r, fill=shine)
    def bolt(x, y, r=4, c=(170, 171, 173)): D.ellipse((x-r-2, y-r-2, x+r+2, y+r+2), fill=(24, 24, 26)); D.ellipse((x-r, y-r, x+r, y+r), fill=c); D.ellipse((x-r+1, y-r+1, x, y), fill=(222, 223, 225))
    rect((0, 0, S, 224), enamel, 120); rect((0, 416, 256, 512), enamel, 120)
    # block side: rows run from the crankcase (top of the strip) to the cam cover
    for x in range(0, S, 171):
        for k in (.26, .5, .74): cx = x+171*k; D.line((cx, 14, cx, 72), fill=tone(enamel, 2.0), width=5); D.line((cx+4, 14, cx+4, 72), fill=tone(enamel, .4), width=3)
        D.ellipse((x+58, 84, x+112, 122), fill=tone(enamel, .5), outline=tone(enamel, 2.2), width=2)
        for bx in (x+8, x+45, x+125): bolt(bx, 118, 3)
        bolt(x+30, 8, 3); bolt(x+85, 8, 3); bolt(x+140, 8, 3)
    D.line((0, 77, S, 77), fill=tone(enamel, .3), width=3); D.line((0, 80, S, 80), fill=tone(enamel, 2.4), width=2)
    # cam cover: bolted edges, lettering on the outer side (the first third of the strip)
    for y in (136, 216):
        D.line((0, y+6 if y < 180 else y-6, S, y+6 if y < 180 else y-6), fill=tone(enamel, 2.3), width=2)
        for x in range(20, S, 41): bolt(x, y, 3)
    w = D.textlength(title, font=F(34)); T = Image.new('L', (int(w)+4, 44)); ImageDraw.Draw(T).text((2, 0), title, font=F(34), fill=255); T = T.resize((int(T.width*2.4), 42)); im.paste(ink, ((S-T.width)//2, 155), T)
    # crankcase: long ribs, webs, bosses, main bearing bolts
    for x in range(0, S, 146): D.line((x+6, 226, x+6, 330), fill=tone(metal, .62), width=5); D.line((x+10, 226, x+10, 330), fill=tone(metal, 1.25), width=3); bolt(x+44, 262, 5); bolt(x+108, 262, 5); bolt(x+76, 296, 7, (128, 129, 132))
    D.line((0, 240, S, 240), fill=tone(metal, .7), width=3); D.rectangle((0, 330, S, 352), fill=tone(metal, .86)); D.line((0, 330, S, 330), fill=tone(metal, 1.3), width=2)
    for x in range(12, S, 29): bolt(x, 342, 4)
    for x in range(0, S, 64): D.line((x, 356, x, 414), fill=tone(metal, .72), width=3); D.line((x+3, 356, x+3, 414), fill=tone(metal, 1.2), width=2)
    # ends of the blocks, ribbed box, round casting
    D.rectangle((8, 422, 247, 505), outline=tone(enamel, 2.3), width=3)
    for i in range(5): D.rounded_rectangle((34+i*40, 440, 58+i*40, 488), 9, fill=tone(enamel, .5), outline=tone(enamel, 2.2), width=2)
    for x in range(18, 247, 26): bolt(x, 429, 3); bolt(x, 498, 3)
    rect((256, 416, 512, 512), tone(metal, .92), 120)
    for i in range(3):
        a = 264+i*82
        for q in ((a, 424, a+76, 504), (a, 504, a+76, 424)): D.line(q, fill=tone(metal, .55), width=7); D.line((q[0], q[1]-2, q[2], q[3]-2), fill=tone(metal, 1.3), width=3)
    D.rectangle((259, 419, 508, 508), outline=tone(metal, 1.3), width=4)
    for x in range(268, 508, 26): bolt(x, 422, 3); bolt(x, 505, 3)
    D.ellipse((594, 420, 686, 508), fill=tone(metal, .8), outline=tone(metal, 1.3), width=4)
    for k in range(12): bolt(640+38*np.cos(k*np.pi/6), 464+36*np.sin(k*np.pi/6), 3)
    # blade: front, back, coloured tip, stencil near the root
    for y, c in ((512, blade[0]), (576, blade[1])):
        rect((512, y, S, y+63), c, 60); rect((512+478, y, S, y+63), tip, 60)
        if stencil:
            D.ellipse((640, y+20, 662, y+42), fill=tip)
            for i, (t, n) in enumerate((('KERBACH ENGINEERING', 9), ('PROPELLER DWG NO 61', 9))): D.text((672, y+20+i*11), t, font=F(n), fill=(200, 190, 150))
        for x in range(660, 990, 3): h = int(rng.integers(0, 2+int(4*(x-660)/330))); D.line((x, y, x, y+h), fill=(118, 118, 120))
    # exhaust stub: soot at column 512, burnt steel, pale at the open end
    x = np.linspace(0, 1, 512)[None, :, None]; rgb = np.asarray(im, 'f4')/255; rgb = rgb.copy(); q = np.array((.30, .235, .20))*(1-x)+np.array((.50, .44, .39))*x; q = q*(1+.5*soft[640:704, 512:, None]); q[:, :22] = .025; rgb[640:704, 512:] = q; DA.rectangle((512, 640, S, 704), fill=70)
    rgb *= (1+.25*soft+.10*fine)[..., None]; a = np.asarray(A, 'f4')/255; o = np.zeros((S, S, 4)); o[..., :3] = rgb; o[..., 3] = a
    v, u = np.mgrid[0:512, 0:512]; X, Y = (u-255.5)/250, (v-255.5)/250; r = np.hypot(X, Y); th = np.degrees(np.arctan2(Y, X)); step = 360/blades
    smear = np.exp(-(((th % step)-step/2)/(step*.2))**2); solid = np.interp(r, [.18, .22, .4, .8, .985, 1.0], [0, .30, .25, .16, .12, 0])*(.55+.9*smear); t = (np.clip(1-np.abs(r-.965)/.035, 0, 1)**.5*(r < 1))[..., None]
    o[512:, :512, :3] = np.array((.10, .10, .11))*(1-t)+np.array(tip)/255*t; o[512:, :512, 3] = np.clip(solid, 0, 1)
    Image.fromarray((np.clip(o, 0, 1)*255).astype('u1'), 'RGBA').save(f'{out}/{name}.png')
if __name__ == '__main__': paint(sys.argv[1], 'kerbach_merlin')
