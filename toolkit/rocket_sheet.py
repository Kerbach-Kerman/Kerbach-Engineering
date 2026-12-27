"""Paints kerbach_rockets.png, the picture of the air-launched rockets (alpha = gloss). Usage: python rocket_sheet.py OUT/Parts
Every rocket is unrolled along a strip: nose on the left, u along the body, v once round it, starting and ending on top. Two more strips fit below."""
import sys, os, numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
W, H = 2048, 1024
RECT = dict(hvar_body=(10, 10, 2028, 464), hvar_fin=(10, 490, 232, 160), hvar_tail=(262, 490, 160, 160), hvar_post=(442, 490, 150, 150), hvar_steel=(612, 490, 80, 80))
L = 1.73                                                # length of the HVAR, m
if __name__ == '__main__':
    Q = 2; here = os.path.dirname(os.path.abspath(__file__)); rng = np.random.default_rng(5)
    img = Image.new('RGB', (W*Q, H*Q), (96, 98, 100)); D = ImageDraw.Draw(img); gl = Image.new('L', (W*Q, H*Q), 70); G = ImageDraw.Draw(gl)
    q = lambda *a: tuple(round(v*Q) for v in a); font = lambda z: ImageFont.truetype(here+'/SairaStencilOne-Regular.ttf', round(z*Q))
    GREY, OLIVE, YELLOW, STEEL, DARK = (150, 155, 158), (82, 86, 54), (222, 184, 60), (176, 178, 180), (44, 46, 48)
    x0, y0, w, h = RECT['hvar_body']; X = lambda m: x0+w*m/L; Y = lambda t: y0+h*t
    def band(a, b, c, gloss=70, pad=0): D.rectangle(q(X(a)-(10 if a == 0 else 0), y0-8, X(b)+(10 if b == L else 0), y0+h+8), fill=c); G.rectangle(q(X(a), y0-8, X(b), y0+h+8), fill=gloss)
    def seam(m, wide=3): band(m-wide/w*L/2, m+wide/w*L/2, DARK); band(m+wide/w*L/2, m+wide/w*L, (190, 194, 196))
    band(0, .100, STEEL, 190); band(.100, .430, OLIVE); band(.430, L, GREY)
    seam(.030, 2); seam(.100); seam(.430, 4); seam(1.700)
    band(.372, .392, YELLOW)                            # high explosive
    for m in (.520, 1.440):                             # suspension bands with their clamp bolt
        band(m-.016, m+.016, STEEL, 180); seam(m-.016, 2); seam(m+.016, 2)
        for t in (.03, .97): D.ellipse(q(X(m)-6, Y(t)-6, X(m)+6, Y(t)+6), fill=DARK)
    for t in (.27, .73):                                # both sides, right way up
        def text(m, s, z, c, dy=0):
            t_ = Image.new('L', q(900, 90), 0); ImageDraw.Draw(t_).text(q(450, 45), s, 255, font(z), anchor='mm')
            if t > .5: t_ = t_.rotate(180)              # the other side runs the other way round
            img.paste(c, (round(X(m)*Q-t_.width/2), round((Y(t)+(dy if t < .5 else -dy))*Q-t_.height/2)), t_)
        text(.240, '5 IN HE', 46, YELLOW, -20); text(.240, 'HVAR', 26, YELLOW, 22)
        text(.950, 'KERBACH ENGINEERING', 50, DARK, -22); text(.950, 'DO NOT STAND BEHIND ROCKET', 32, DARK, 24)
        for k in (.60, 1.33): text(k, 'ARM', 18, (150, 40, 34), 0)
    def panel(n, c, gloss=70): x, y, a, b = RECT[n]; D.rectangle(q(x-6, y-6, x+a+6, y+b+6), fill=c); G.rectangle(q(x-6, y-6, x+a+6, y+b+6), fill=gloss); return x, y, a, b
    x, y, a, b = panel('hvar_fin', GREY); D.line(q(x, y+b-10, x+a, y+b-10), fill=DARK, width=2*Q)              # root at the bottom, front on the left
    for k in range(6): D.ellipse(q(x+18+k*39-4, y+b-26, x+18+k*39+4, y+b-18), fill=(96, 100, 104))
    D.line(q(x, y+b*.45, x+a, y+b*.45), fill=(184, 188, 190), width=3*Q); D.line(q(x, y+b*.45+3, x+a, y+b*.45+3), fill=(104, 108, 110), width=Q)          # stiffening rib
    x, y, a, b = panel('hvar_tail', (92, 94, 96)); cx, cy = x+a/2, y+b/2
    dot = lambda u, v, r, c: D.ellipse(q(u-r, v-r, u+r, v+r), fill=c)
    dot(cx, cy, 78, (120, 122, 124)); dot(cx, cy, 68, (70, 72, 74))
    for k in range(8):                                  # eight nozzles round a central one
        u, v = cx+46*np.cos(k*np.pi/4), cy+46*np.sin(k*np.pi/4); dot(u, v, 15, (156, 142, 122)); dot(u, v, 11, (20, 18, 18))
    dot(cx, cy, 19, (156, 142, 122)); dot(cx, cy, 14, (20, 18, 18))
    x, y, a, b = panel('hvar_post', GREY); D.rectangle(q(x, y+b-26, x+a, y+b+6), fill=STEEL); D.line(q(x, y+b-26, x+a, y+b-26), fill=DARK, width=2*Q)
    for k in (.3, .7): D.ellipse(q(x+a*k-5, y+b-18, x+a*k+5, y+b-8), fill=DARK)
    panel('hvar_steel', STEEL, 180)
    small = lambda im: np.asarray(im.resize((W, H), Image.BOX), 'f4')
    noise = lambda n: np.asarray(Image.fromarray((rng.random((n//2, n))*255).astype('u1')).resize((W, H), Image.BICUBIC), 'f4')/255-.5
    big, mid, fine = noise(24), noise(260), noise(1400); c = small(img)*(1+.10*big+.045*mid+.03*fine)[..., None]
    y, x = np.mgrid[0:H, 0:W]; soot = np.clip((x-X(1.56))/(X(L)-X(1.56)), 0, 1)*(y < 480)*(.45+.5*mid); c *= (1-np.clip(soot, 0, .6))[..., None]        # soot at the tail
    chip = (np.clip((mid+.6*fine-.50)*9, 0, 1)*.6)[..., None]; c = c*(1-chip)+np.array((176, 176, 172), 'f4')*chip
    Image.fromarray(np.dstack([np.clip(c, 0, 255), np.clip(small(gl)*(1+.3*mid), 0, 255)]).astype('u1'), 'RGBA').save(sys.argv[1]+'/kerbach_rockets.png')
