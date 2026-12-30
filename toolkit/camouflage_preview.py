"""Draws the camouflage of the procedural parts before (the 4 m picture laid end to end) and after (a mask for each stretch, Camouflage.cs), without KSP.
First: tests/CamouflageTests.cs built as in build.sh and run with a folder name, which writes disruptive.bin and mottle.bin there.
Usage: python camouflage_preview.py FOLDER GameData/KerbachEngineering/Shapes OUT.jpg"""
import sys, numpy as np
from PIL import Image, ImageDraw, ImageFont
SRC, PICS, OUT = sys.argv[1:4]; M = 512
def picture(n):
    a = np.asarray(Image.open(f'{PICS}/kerbach_skin_{n}.png').convert('RGB').resize((1024, 1024), Image.BOX), 'f4')/255
    return a[::-1]                                                                      # row 0 is the bottom, as in the game
def sample(t, u, v):
    s = t.shape[0]; x, y = (u % 1)*s-.5, (v % 1)*s-.5; i, j = np.floor(x).astype(int), np.floor(y).astype(int); fx, fy = (x-i)[:, None], (y-j)[:, None]
    g = lambda a, b: t[b % s, a % s]
    return (g(i, j)*(1-fx)+g(i+1, j)*fx)*(1-fy)+(g(i, j+1)*(1-fx)+g(i+1, j+1)*fx)*fy
def load(name):
    raw = open(f'{SRC}/{name}.bin', 'rb').read(); at = 0; out = []
    while at < len(raw):
        n = int(np.frombuffer(raw, 'i4', 1, at)[0]); at += 4; mask = np.frombuffer(raw, 'u1', M*M*3, at).reshape(M, M, 3).astype('f4')/255; at += M*M*3
        out.append((mask, np.frombuffer(raw, 'f4', n*8, at).reshape(-1, 3, 8))); at += n*32
    return out
def view(name, paint):
    """A look from the front left and a little above. paint(mask, u, v) gives the colors."""
    W, H, px = 3000, 560, 160.; turn = np.radians(24); tilt = np.radians(14)
    img = np.full((H, W, 3), .80, 'f4'); deep = np.full((H, W), 1e9, 'f4')
    # nose to the left; X sideways, +Z belly
    R = np.array([[-np.sin(turn)*.55, -np.cos(turn*.55), 0], [np.sin(tilt)*.9, 0, np.cos(tilt)], [-np.cos(tilt), 0, np.sin(tilt)]], 'f4'); light = np.array((.62, .15, -.77), 'f4')
    for mask, tri in load(name):
        q = tri[..., :3]@R.T; xy = q[..., :2]*px+np.array((60., H/2+20)); z = q[..., 2]
        for k in range(len(tri)):
            a, b, c = xy[k]; area = (b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])
            if abs(area) < 1e-6: continue
            x0, x1 = max(0, int(xy[k, :, 0].min())), min(W-1, int(xy[k, :, 0].max())+1); y0, y1 = max(0, int(xy[k, :, 1].min())), min(H-1, int(xy[k, :, 1].max())+1)
            if x0 > x1 or y0 > y1: continue
            Y, X = np.mgrid[y0:y1+1, x0:x1+1]; X = X+.5; Y = Y+.5
            wb = ((X-a[0])*(c[1]-a[1])-(Y-a[1])*(c[0]-a[0]))/area; wc = ((b[0]-a[0])*(Y-a[1])-(b[1]-a[1])*(X-a[0]))/area; wa = 1-wb-wc
            d = wa*z[k, 0]+wb*z[k, 1]+wc*z[k, 2]; ok = (wa >= 0) & (wb >= 0) & (wc >= 0) & (d < deep[y0:y1+1, x0:x1+1])
            if not ok.any(): continue
            w = np.stack([wa[ok], wb[ok], wc[ok]], 1); f = w@tri[k]; n = f[:, 3:6]; n = n/np.linalg.norm(n, axis=1, keepdims=True)
            col = paint(mask, f[:, 6], f[:, 7])*(.45+.75*np.clip(n@light, 0, 1))[:, None]
            yy, xx = np.nonzero(ok); img[y0+yy, x0+xx] = col; deep[y0+yy, x0+xx] = d[ok]
    im = Image.fromarray((np.clip(img, 0, 1)*255).astype('u1')); return im.resize((W//2, H//2), Image.LANCZOS)
def after(colors, norm):
    worn = picture('worn'); colors = np.array(colors, 'f4')/255; norm = np.array(norm, 'f4')
    def paint(mask, u, v):                                                              # as Textures Unlimited's shader does it (recolorStandard)
        m = sample(mask, np.clip(u, .001, .999), np.clip(v, .001, .999)); t = sample(worn, u, v); rest = np.clip(1-m.sum(1, keepdims=True), 0, 1)
        return np.clip(m@colors*(1+((t@np.array((.22, .707, .071), 'f4'))[:, None]-m@norm[:, None])*(1-rest)*1.14), 0, 1)+rest*t
    return paint
def before(name): t = picture(name); return lambda mask, u, v: sample(t, u, v)
rows = [('Now: the same 4 m of paint again and again', 'disruptive', before('disruptive')), ('New: the patches never repeat and run on over the joints and the wing', 'disruptive', after([(126, 106, 80), (76, 84, 66), (112, 114, 114)], (.878, .897, .887))),
        ('Mottled grey, now', 'mottle', before('mottle')), ('Mottled grey, new', 'mottle', after([(150, 161, 163), (88, 95, 90), (112, 114, 114)], (.867, .934, .913)))]
views = [view(n, p) for _, n, p in rows]; h = views[0].height+34; sheet = Image.new('RGB', (views[0].width, h*len(rows)), (250, 250, 250)); D = ImageDraw.Draw(sheet)
for i, (r, v) in enumerate(zip(rows, views)): sheet.paste(v, (0, i*h+34)); D.text((14, i*h+6), r[0], fill=(20, 24, 40), font=ImageFont.load_default(20))
sheet.save(OUT, quality=90)
