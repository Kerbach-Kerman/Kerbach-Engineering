"""Paints kerbach_rockets2.png, the picture of the RP-3, RS-132, R4M and Wfr. Gr. 21 (alpha = gloss). Usage: python rocket2_sheet.py OUT/Parts
Every body is unrolled along a strip: nose on the left, u along the body, v once round it, starting and ending on top. SIZE = length, radius where the lettering is."""
import sys, os, math, numpy as np
from PIL import Image, ImageDraw, ImageFont
W, H = 2048, 1024
RECT = dict(rp3=(10, 10, 2028, 300), rs132=(10, 330, 980, 300), wgr21=(10, 650, 980, 360), r4m=(1010, 330, 1028, 130), tube=(1010, 480, 500, 200), wood=(1530, 480, 508, 200),
            rp3_fin=(1010, 700, 120, 110), rs132_fin=(1150, 700, 200, 110), r4m_fin=(1370, 700, 110, 40), rail=(1010, 830, 500, 60), rp3_tail=(1540, 700, 120, 120), rs132_tail=(1680, 700, 120, 120),
            wgr21_tail=(1820, 700, 160, 160), r4m_tail=(1540, 840, 90, 90), steel=(1650, 840, 60, 60), dark=(1730, 840, 60, 60), pale=(1650, 920, 60, 60), end=(1820, 880, 160, 50), bore=(1010, 910, 500, 100))
LEN = dict(rp3=1.880, rs132=.845, r4m=.812, wgr21=1.260)
if __name__ == '__main__':
    Q = 2; here = os.path.dirname(os.path.abspath(__file__)); rng = np.random.default_rng(8)
    img = Image.new('RGB', (W*Q, H*Q), (90, 92, 90)); D = ImageDraw.Draw(img); gl = Image.new('L', (W*Q, H*Q), 70); G = ImageDraw.Draw(gl)
    q = lambda *a: tuple(round(v*Q) for v in a); font = lambda z: ImageFont.truetype(here+'/SairaStencilOne-Regular.ttf', round(z*Q))
    GREEN, SOVIET, FIELD, OCHRE = (56, 68, 48), (84, 96, 66), (92, 98, 84), (158, 142, 98)
    RED, YELLOW, WHITE, STEEL, DARK, PALE, BLUE = (176, 46, 36), (214, 178, 62), (214, 212, 202), (172, 174, 176), (42, 44, 44), (166, 170, 168), (150, 164, 168)
    def body(n):
        x0, y0, w, h = RECT[n]; L = LEN[n]; X = lambda m: x0+w*m/L
        def band(a, b, c, gloss=70):
            z = (X(a)-(8 if a == 0 else 0), y0-7, X(b)+(8 if b == L else 0), y0+h+7); D.rectangle(q(*z), fill=c); G.rectangle(q(*z), fill=gloss)
        def seam(m, wide=2): D.rectangle(q(X(m)-wide/2, y0-7, X(m)+wide/2, y0+h+7), fill=DARK); D.rectangle(q(X(m)+wide/2, y0-7, X(m)+wide/2+1, y0+h+7), fill=(130, 134, 128))
        def text(m, s, z, c, r, dy=0):                  # z = letter height in pixels along the body; squeezed round the body so that it looks right on radius r
            k = (h/(2*math.pi*r))/(w/L); f = font(z)
            for t in (.27, .73):                        # both sides, right way up
                t_ = Image.new('L', q(900, 90), 0); ImageDraw.Draw(t_).text(q(450, 45), s, 255, f, anchor='mm'); t_ = t_.resize((t_.width, max(1, round(t_.height*k))), Image.LANCZOS)
                if t > .5: t_ = t_.rotate(180)
                img.paste(c, (round(X(m)*Q-t_.width/2), round((y0+h*t+(dy if t < .5 else -dy)*k)*Q-t_.height/2)), t_)
        return band, seam, text, L
    band, seam, text, L = body('rp3')                   # museum rocket: dark green, red filling band with green edges, white and red rings at the nose
    band(0, L, GREEN); band(0, .035, DARK); band(.035, .046, WHITE); band(.046, .057, RED); band(.170, .192, RED); band(.192, .200, (74, 122, 66)); band(.162, .170, (74, 122, 66)); seam(.553, 4); seam(.600); seam(1.845)
    for m in (.640, 1.500): band(m-.022, m+.022, DARK, 120)
    text(.360, '60 LB', 74, YELLOW, .076, -26); text(.360, 'S.A.P.', 48, YELLOW, .076, 40)
    text(1.070, 'KERBACH ENGINEERING', 46, YELLOW, .0413, -20); text(1.070, 'POINT OTHER END AT ENEMY', 28, YELLOW, .0413, 26)
    band, seam, text, L = body('rs132')
    band(0, L, SOVIET); band(0, .050, STEEL, 180); seam(.050); seam(.330, 3); band(.300, .312, RED); seam(.640, 3); band(.790, L, DARK)
    for m in (.225, .245, .265): seam(m, 2)             # fragmentation grooves
    text(.180, 'RS-132', 48, WHITE, .064); text(.480, 'KERBACH', 60, WHITE, .066, -34); text(.480, 'ENGINEERING', 44, WHITE, .066, 32)
    band, seam, text, L = body('r4m')
    band(0, L, FIELD); band(0, .045, STEEL, 180); seam(.045); band(.110, .122, YELLOW); seam(.250, 3); band(.690, L, DARK); text(.180, 'R4M', 38, WHITE, .0275); text(.470, 'KERBACH ENGINEERING', 38, WHITE, .0275)
    x0, y0, w, h = RECT['r4m']
    for k in range(8): D.rectangle(q(x0+w*.700/L, y0+h*(k+.18)/8, x0+w*.800/L, y0+h*(k+.82)/8), fill=(120, 124, 120))          # the eight fins, folded back
    band, seam, text, L = body('wgr21')
    band(0, L, OCHRE); band(0, .060, STEEL, 180); seam(.060); band(.240, .262, YELLOW); seam(.555, 5); seam(.580, 3); seam(1.180, 3); band(1.180, L, DARK)
    text(.400, '21 CM', 56, DARK, .10); text(.880, 'KERBACH', 80, DARK, .105, -46); text(.880, 'ENGINEERING', 54, DARK, .105, 34)
    def panel(n, c, gloss=70, e=6): x, y, a, b = RECT[n]; D.rectangle(q(x-e, y-e, x+a+e, y+b+e), fill=c); G.rectangle(q(x-e, y-e, x+a+e, y+b+e), fill=gloss); return x, y, a, b
    x, y, a, b = panel('tube', BLUE)                    # u along the tube, v round it
    for u in (.03, .5, .97): D.rectangle(q(x+a*u-7, y-6, x+a*u+7, y+b+6), fill=(128, 142, 146)); [D.ellipse(q(x+a*u-3, y+b*k/8-3, x+a*u+3, y+b*k/8+3), fill=DARK) for k in range(9)]
    for t in (.27, .73):
        t_ = Image.new('L', q(220, 40), 0); ImageDraw.Draw(t_).text(q(110, 20), 'KEEP CLEAR BOTH ENDS', 255, font(17), anchor='mm'); t_ = t_.rotate(180) if t > .5 else t_; img.paste(RED, q(x+a*.26-110, y+b*t-20), t_)
    x, y, a, b = panel('wood', (126, 84, 48))           # the rack from below: u across, v front to back; twelve grooves
    for k in range(180): v = rng.integers(-16, 16); u = x+rng.random()*a; D.line(q(u, y-6, u+rng.normal(0, 2), y+b+6), fill=(122+int(v), 80+int(v*.8), 46+int(v*.6)), width=Q)
    for k in range(12):
        u = x+a*(k+.5)/12; D.rectangle(q(u-7, y-6, u+7, y+b+6), fill=(82, 52, 30)); D.rectangle(q(u-2, y+b*.10, u+2, y+b*.90), fill=STEEL)
    for v in (.12, .88): [D.ellipse(q(x+a*k/12-3, y+b*v-3, x+a*k/12+3, y+b*v+3), fill=DARK) for k in range(1, 12)]
    for n, c in (('rp3_fin', GREEN), ('rs132_fin', SOVIET), ('r4m_fin', (120, 124, 120))):
        x, y, a, b = panel(n, c); D.line(q(x, y+b-6, x+a, y+b-6), fill=DARK, width=2*Q)
        if n != 'r4m_fin': [D.ellipse(q(x+a*(k+.5)/5-3, y+b-20, x+a*(k+.5)/5+3, y+b-14), fill=tuple(int(v*.6) for v in c)) for k in range(5)]; D.line(q(x+a*.12, y, x+a*.12, y+b), fill=tuple(int(v*1.3) for v in c), width=2*Q)
    x, y, a, b = panel('rail', PALE); D.line(q(x, y+b*.5, x+a, y+b*.5), fill=(120, 124, 124), width=6*Q); [D.ellipse(q(x+a*(k+.5)/12-4, y+b*.5-4, x+a*(k+.5)/12+4, y+b*.5+4), fill=DARK) for k in range(12)]
    dot = lambda u, v, r, c: D.ellipse(q(u-r, v-r, u+r, v+r), fill=c)
    for n, c in (('rp3_tail', GREEN), ('rs132_tail', SOVIET), ('r4m_tail', DARK), ('wgr21_tail', DARK)):
        x, y, a, b = panel(n, c); cx, cy, r = x+a/2, y+b/2, a/2
        if n != 'wgr21_tail': dot(cx, cy, r*.80, (150, 138, 118)); dot(cx, cy, r*.68, (18, 16, 16)); dot(cx, cy, r*.30, (52, 40, 32))
        else:
            dot(cx, cy, r*.62, (74, 76, 74)); dot(cx, cy, r*.12, STEEL)
            for k in range(22): u, v = cx+r*.80*np.cos(k*np.pi/11), cy+r*.80*np.sin(k*np.pi/11); dot(u, v, r*.085, (156, 142, 122)); dot(u, v, r*.06, (18, 16, 16))          # 22 slanted nozzles make it spin
    panel('steel', STEEL, 180); panel('dark', DARK, 120); panel('pale', PALE); panel('bore', (62, 66, 68), 90); panel('end', (112, 74, 42))
    small = lambda im: np.asarray(im.resize((W, H), Image.BOX), 'f4')
    noise = lambda n: np.asarray(Image.fromarray((rng.random((n//2, n))*255).astype('u1')).resize((W, H), Image.BICUBIC), 'f4')/255-.5
    big, mid, fine = noise(24), noise(260), noise(1400); c = small(img)*(1+.10*big+.045*mid+.03*fine)[..., None]
    chip = (np.clip((mid+.6*fine-.52)*9, 0, 1)*.5)[..., None]; c = c*(1-chip)+np.array((168, 168, 162), 'f4')*chip
    Image.fromarray(np.dstack([np.clip(c, 0, 255), np.clip(small(gl)*(1+.3*mid), 0, 255)]).astype('u1'), 'RGBA').save(sys.argv[1]+'/kerbach_rockets2.png')
