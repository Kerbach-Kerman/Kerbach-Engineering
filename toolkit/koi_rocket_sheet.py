"""Paints kerbach_rockets_koi.png, the picture of the M8 with its M10 launcher and the S-5 with its ORO-57K pod (alpha = gloss). koi_rockets.py calls main(). Bodies as in rocket2_sheet.py: nose on the left, v once round, starting and ending on top."""
import os, math, numpy as np
from PIL import Image, ImageDraw, ImageFont
W, H = 2048, 1024
RECT = dict(pod=(10, 10, 1300, 400), m8=(10, 430, 900, 300), s5=(930, 430, 1108, 130), tube=(1330, 10, 700, 120), bore=(1330, 150, 700, 60), saddle=(1330, 230, 700, 60), saddle_end=(1330, 310, 120, 60), strap=(1470, 310, 120, 60),
            steel=(1610, 310, 60, 60), dark=(1690, 310, 60, 60), pale=(1770, 310, 60, 60), rail=(1850, 310, 60, 60), m8_tail=(930, 580, 140, 140), s5_tail=(1090, 580, 90, 90), m8_fin=(1200, 580, 160, 60), s5_fin=(1380, 580, 160, 40))
LEN = dict(m8=.838, s5=.915)
def main(out):
    Q = 2; rng = np.random.default_rng(45); img = Image.new('RGB', (W*Q, H*Q), (90, 92, 90)); D = ImageDraw.Draw(img); gl = Image.new('L', (W*Q, H*Q), 70); G = ImageDraw.Draw(gl)
    q = lambda *a: tuple(round(v*Q) for v in a); font = lambda z: ImageFont.truetype(os.path.dirname(os.path.abspath(__file__))+'/SairaStencilOne-Regular.ttf', round(z*Q))
    OLIVE, TUBE, SILVER, GREY, STEEL, DARK, WHITE, YELLOW, RED, BROWN = (84, 86, 56), (62, 64, 50), (178, 182, 182), (150, 156, 158), (140, 143, 142), (38, 40, 40), (212, 210, 200), (206, 166, 48), (170, 46, 36), (120, 52, 34)
    def panel(n, c, gloss=70, e=6): x, y, a, b = RECT[n]; D.rectangle(q(x-e, y-e, x+a+e, y+b+e), fill=c); G.rectangle(q(x-e, y-e, x+a+e, y+b+e), fill=gloss); return x, y, a, b
    dim = lambda c, k: tuple(min(255, int(v*k)) for v in c)
    def body(n, L):
        x0, y0, w, h = RECT[n]; X = lambda m: x0+w*m/L
        def band(a, b, c, gloss=70): z = q(X(a)-(6 if a == 0 else 0), y0-6, X(b)+(6 if b == L else 0), y0+h+6); D.rectangle(z, fill=c); G.rectangle(z, fill=gloss)
        def seam(m, wide=2): D.rectangle(q(X(m)-wide/2, y0-6, X(m)+wide/2, y0+h+6), fill=DARK)
        def rivets(m, count, c): [D.ellipse(q(X(m)-1.6, y0+h*(k+.5)/count-1.6, X(m)+1.6, y0+h*(k+.5)/count+1.6), fill=c) for k in range(count)]
        def text(m, s, z, c, r, dy=0):
            k = (h/(2*math.pi*r))/(w/L); f = font(z)
            for t in (.27, .73):                        # both sides, right way up
                t_ = Image.new('L', q(900, 90), 0); ImageDraw.Draw(t_).text(q(450, 45), s, 255, f, anchor='mm'); t_ = t_.resize((t_.width, max(1, round(t_.height*k))), Image.LANCZOS); t_ = t_.rotate(180) if t > .5 else t_
                img.paste(c, (round(X(m)*Q-t_.width/2), round((y0+h*t+(dy if t < .5 else -dy)*k)*Q-t_.height/2)), t_)
        return band, seam, rivets, text, X
    L = LEN['m8']; band, seam, rivets, text, X = body('m8', L)                   # olive with a bare metal fuze and yellow lettering, folded fins painted round the nozzle
    band(0, L, OLIVE); band(0, .058, STEEL, 170); seam(.058, 3); seam(.030); seam(.215); seam(.285, 4); seam(.325, 4); seam(.700, 2); band(.105, .118, YELLOW); band(.742, L, dim(OLIVE, .6))
    text(.250, '4.5 IN', 30, YELLOW, .0565); text(.515, 'KERBACH ENGINEERING', 30, WHITE, .0565, -20); text(.515, 'SAFE TEMPERATURE: ASK CHIEF', 19, WHITE, .0565, 22)
    x, y, a, b = RECT['m8']
    for k in range(6): D.rectangle(q(X(.748), y+b*(k+.12)/6, X(.830), y+b*(k+.88)/6), fill=dim(OLIVE, 1.05), outline=DARK, width=2*Q)
    L = LEN['s5']; band, seam, rivets, text, X = body('s5', L)                   # after the photo of an S-5M: silver, black bands, red-brown fuze
    band(0, L, SILVER, 150); band(0, .045, BROWN); band(.045, .052, YELLOW); band(.052, .078, STEEL, 180); band(.315, .375, DARK, 120); band(.820, L, DARK, 110); seam(.196); text(.255, 'S-5', 26, DARK, .0275); text(.600, 'KERBACH ENGINEERING', 24, DARK, .0275)
    L = 1.447; band, seam, rivets, text, X = body('pod', L)                      # panel lines, rivets and slots from the drawing
    band(0, L, GREY, 110); band(0, .078, dim(GREY, .85), 110); seam(.155, 3); seam(.830, 3); seam(.970, 3); seam(1.270)
    for m in (.140, .172, .500, .815, .845, .960, .982, 1.258, 1.282): rivets(m, 16, dim(GREY, .55))
    x, y, a, b = RECT['pod']
    for k in range(8): D.rounded_rectangle(q(X(.948), y+b*(k+.5)/8-9, X(.962), y+b*(k+.5)/8+9), 5*Q, fill=DARK)
    for t in (.25, .75): D.rounded_rectangle(q(X(1.205), y+b*t-26, X(1.232), y+b*t+26), 10*Q, fill=DARK)
    text(.330, 'S-5', 60, RED, .11); text(.640, 'KERBACH', 46, DARK, .11, -26); text(.640, 'ENGINEERING', 32, DARK, .11, 20)
    x, y, a, b = panel('tube', TUBE)
    for v in np.linspace(.04, .96, 24): D.line(q(x, y+b*v, x+a, y+b*v), fill=dim(TUBE, 1.08 if int(v*100) % 2 else .94), width=2*Q)
    panel('bore', (46, 48, 46), 60); x, y, a, b = panel('saddle', GREY, 110)
    for u in (.10, .33, .62, .80): D.line(q(x+a*u, y-6, x+a*u, y+b+6), fill=DARK, width=2*Q); [D.ellipse(q(x+a*u+e-2, y+b*v-2, x+a*u+e+2, y+b*v+2), fill=dim(GREY, .55)) for e in (-8, 8) for v in (.2, .5, .8)]
    panel('saddle_end', GREY, 110); x, y, a, b = panel('strap', dim(STEEL, .72), 150); D.line(q(x-6, y+4, x+a+6, y+4), fill=DARK, width=3*Q); D.line(q(x-6, y+b-4, x+a+6, y+b-4), fill=DARK, width=3*Q)
    panel('steel', dim(STEEL, .9), 160); panel('dark', DARK, 90); panel('pale', GREY); panel('rail', GREY); panel('m8_fin', OLIVE); panel('s5_fin', SILVER, 150)
    for n, c in (('m8_tail', dim(OLIVE, .7)), ('s5_tail', DARK)):
        x, y, a, b = panel(n, c); cx, cy, r = x+a/2, y+b/2, a/2
        for k, col in ((.82, (150, 138, 118)), (.70, (18, 16, 16)), (.30, (52, 40, 32))): D.ellipse(q(cx-r*k, cy-r*k, cx+r*k, cy+r*k), fill=col)
    small = lambda im: np.asarray(im.resize((W, H), Image.BOX), 'f4'); noise = lambda n: np.asarray(Image.fromarray((rng.random((n//2, n))*255).astype('u1')).resize((W, H), Image.BICUBIC), 'f4')/255-.5
    big, mid, fine = noise(24), noise(260), noise(1400); c = small(img)*(1+.10*big+.045*mid+.03*fine)[..., None]; chip = (np.clip((mid+.6*fine-.52)*9, 0, 1)*.4)[..., None]; c = c*(1-chip)+np.array((168, 168, 162), 'f4')*chip
    Image.fromarray(np.dstack([np.clip(c, 0, 255), np.clip(small(gl)*(1+.3*mid), 0, 255)]).astype('u1'), 'RGBA').save(out+'/kerbach_rockets_koi.png')
