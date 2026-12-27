"""Paints kerbach_ammo.png: every ammunition box shares this one small sheet, and all the detail is painted, not modelled.
Usage: python ammo_sheet.py OUTDIR FLAGS/kerbach_k.png"""
import sys, os, numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from ammo_data import BOXES
S = 1024; PX = 800                                      # sheet size; pixels per metre
SW, SH = 336, 164                                       # a whole side of the box
CALIBERS = [(b.big, b.small, b.stripe) for b in BOXES]        # stencil, second line, stripe color; room for 12
def slot(i): return 2+341*(i % 3), 2+167*(i//3)
AREA = dict(top=(2, 674, 336, 144), front=(342, 674, 134, 164), back=(480, 674, 134, 164), lidside=(2, 822, 336, 24), lidend=(2, 850, 144, 24), plain=(620, 674, 60, 60))
if __name__ == '__main__':
    out, logo = sys.argv[1:3]; Q = 4; N = S*Q; rng = np.random.default_rng(7); here = os.path.dirname(os.path.abspath(__file__))      # painted four times larger, then reduced
    def noise(n, w=S): return np.asarray(Image.fromarray((rng.random((n, n))*255).astype('u1')).resize((w, w), Image.BICUBIC), 'f4')/255-.5
    font = lambda z: ImageFont.truetype(here+'/SairaStencilOne-Regular.ttf', round(z*Q))
    img = Image.new('RGB', (N, N), (84, 86, 56)); D = ImageDraw.Draw(img); ink = Image.new('L', (N, N), 0); I = ImageDraw.Draw(ink); stripe = Image.new('RGBA', (N, N), (0, 0, 0, 0)); T = ImageDraw.Draw(stripe); shade = Image.new('L', (N, N), 0); H = ImageDraw.Draw(shade)
    LIT, DARK, RUB = (122, 124, 90), (46, 48, 30), (150, 150, 140)
    q = lambda *a: tuple(round(v*Q) for v in a)
    def ridge(x0, y0, x1, y1, w=4):                      # pressed rib: lit above, dark below
        D.rounded_rectangle(q(x0-1, y0-1, x1+1.5, y1+2), q(w/2)[0], fill=DARK); D.rounded_rectangle(q(x0, y0, x1, y1), q(w/2)[0], fill=(96, 98, 66)); D.line(q(x0+1, y0+.7, x1-1, y0+.7) if x1-x0 > y1-y0 else q(x0+.7, y0+1, x0+.7, y1-1), fill=LIT, width=Q)
    def metal(x0, y0, x1, y1, c=(138, 140, 142)): D.rounded_rectangle(q(x0-1, y0-1, x1+2, y1+2.5), 2*Q, fill=(38, 40, 26)); D.rounded_rectangle(q(x0, y0, x1, y1), 2*Q, fill=c); D.line(q(x0+1, y0+.7, x1-1, y0+.7), fill=(196, 198, 200), width=Q)
    def face(x, y, w, h, foot=False):                    # grime towards the edges, worn rim
        H.rectangle(q(x-1, y-1, x+w+1, y+h+1), fill=150); H.rectangle(q(x+7, y+7, x+w-7, y+h-7), fill=0)
        if foot: ridge(x+1, y+h-13, x+w-1, y+h-4)
    K = Image.open(logo).convert('L').point(lambda v: max(0, min(255, (v-70)*2))); K = K.resize(q(76, 76*K.height/K.width), Image.LANCZOS)
    for i, (a, b, c) in enumerate(CALIBERS):
        x, y = slot(i); face(x, y, SW, SH, True); x0, y0, x1, y1 = x+12, y+12, x+SW-12, y+140
        for r in ((x0, y0, x1, y0+4), (x0, y1-4, x1, y1), (x0, y0, x0+4, y1), (x1-4, y0, x1, y1)): ridge(*r)
        z = 60
        while D.textlength(a, font(z)) > 205*Q: z -= 1
        I.text(q(x+107, y+49), a, 255, font(z), anchor='lm'); z2 = 22
        while D.textlength(b, font(z2)) > 205*Q: z2 -= .5
        I.text(q(x+108, y+84), b, 255, font(z2), anchor='lm')
        ink.paste(K, (round((x+22)*Q), round((y+58)*Q)-K.height//2)); I.text(q(x+SW/2, y+121), 'KERBACH ENGINEERING', 255, font(16), anchor='mm')
        T.rectangle(q(x0+5, y+98, x1-5, y+106), fill=c+(255,))
    for n in ('front', 'back'):
        x, y, w, h = AREA[n]; face(x, y, w, h, True)
        if n == 'front':
            for k in (-36, 0, 36): ridge(x+w/2+k-2.5, y+22, x+w/2+k+2.5, y+136, 5)
        else:
            for k in (-48, 48): ridge(x+w/2+k-2.5, y+22, x+w/2+k+2.5, y+136, 5)
            metal(x+w/2-26, y+4, x+w/2+26, y+13, (104, 106, 108)); metal(x+w/2-20, y+14, x+w/2+20, y+66); metal(x+w/2-20, y+56, x+w/2+20, y+66, (160, 162, 164))        # latch
            for k in (-11, 11): D.ellipse(q(x+w/2+k-3, y+32, x+w/2+k+3, y+38), fill=(74, 76, 78))
    x, y, w, h = AREA['top']; face(x, y, w, h)          # lid: raised panel and carrying handle
    for r in ((x+10, y+10, x+w-10, y+14), (x+10, y+h-14, x+w-10, y+h-10), (x+10, y+10, x+14, y+h-10), (x+w-14, y+10, x+w-10, y+h-10)): ridge(*r)
    H.rounded_rectangle(q(x+105, y+68, x+231, y+90), 6*Q, fill=150); 
    for k in (109, 211): metal(x+k, y+60, x+k+14, y+84, (104, 106, 108))
    metal(x+121, y+69, x+213, y+75, (112, 114, 116)); D.rounded_rectangle(q(x+133, y+64, x+201, y+80), 5*Q, fill=(40, 40, 42)); D.line(q(x+137, y+68, x+197, y+68), fill=(96, 96, 98), width=2*Q)
    for n in ('lidside', 'lidend'): x, y, w, h = AREA[n]; H.rectangle(q(x-1, y+h-6, x+w+1, y+h+2), fill=170)
    small = lambda im: im.resize((S, S), Image.BOX)
    blot, mid, fine = noise(12), noise(110), noise(700); f = lambda im: np.asarray(small(im), 'f4')
    rgb = f(img)*(1+.16*blot+.12*mid+.07*fine)[..., None]; dirt = f(shade.resize((S, S), Image.BOX).filter(ImageFilter.GaussianBlur(4)))/255; rgb *= (1-.42*dirt)[..., None]
    worn = np.clip(1.25-np.clip((mid+.5*fine-.24)*6, 0, 1), 0, 1); b = f(stripe); a = b[..., 3]/255*np.clip(worn, 0, .92); rgb = rgb*(1-a[..., None])+b[..., :3]*a[..., None]
    a = f(ink)/255*np.clip(worn, 0, .95); rgb = rgb*(1-a[..., None])+np.array((218, 188, 88), 'f4')*a[..., None]
    rim = np.zeros((S, S), 'f4')                        # edges rubbed to bare metal
    for r in [slot(i)+(SW, SH) for i in range(len(CALIBERS))]+[v for n, v in AREA.items() if n != 'plain']:
        x, y, w, h = r; yy, xx = np.mgrid[0:h, 0:w]; e = np.minimum.reduce([xx, w-1-xx, yy, h-1-yy]); z = np.clip((mid+.6*fine)[y:y+h, x:x+w]*4+.75, 0, 1)*np.clip(1.15-e/2.2, 0, 1); rim[y:y+h, x:x+w] = z
        for d in (1, 2): rim[y-d:y-d+1, x:x+w] = z[0]; rim[y+h+d-1:y+h+d, x:x+w] = z[-1]; rim[y:y+h, max(0, x-d)] = z[:, 0]; rim[y:y+h, min(S-1, x+w+d-1)] = z[:, -1]
    rgb = rgb*(1-.8*rim[..., None])+np.array(RUB, 'f4')*.8*rim[..., None]
    Image.fromarray(np.clip(rgb, 0, 255).astype('u1')).save(out+'/kerbach_ammo.png')
