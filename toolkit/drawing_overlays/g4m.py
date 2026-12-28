"""Lays the side and top views of the G4M (cockpit_view.py ... side top, saved as PREFIX0.jpg and PREFIX1.jpg) over their drawings. Usage: g4m.py PREFIX SCANS OUT.jpg; the scans (airwar.ru, draw2/g4m) stay out of the repository.
Sheet 1, lower side view: tip at pixel 248, 1222, 88.8 points a metre. Sheet 3 lies at an angle: turned round its own tip so that the nose points left."""
import sys, math
from PIL import Image
pre, scans, out = sys.argv[1:4]; L = 5.676
side = Image.open(scans+'/draws_1-4.gif').convert('L'); s3 = Image.open(scans+'/draws_3-1.gif').convert('L'); k = 1486/1114.5; tip, tail = (1027*k, 424*k), (633*k, 848*k); d = math.dist(tip, tail); u = ((tail[0]-tip[0])/d, (tail[1]-tip[1])/d); v = (-u[1], u[0])
top = s3.transform((1920, 780), Image.AFFINE, (u[0]/3, v[0]/3, tip[0]-20*u[0]-130*v[0], u[1]/3, v[1]/3, tip[1]-20*u[1]-130*v[1]), Image.BICUBIC, fillcolor=255)
def one(r, src, x0, y0, s, mid):
    a = Image.open(r).convert('RGB').resize((1800, 1280)); z = 1800/(L*1.12); X0 = L/2-900/z; U1 = mid+640/z
    c = src.transform((1800, 1280), Image.AFFINE, (s/z, 0, x0+X0*s, 0, s/z, y0-U1*s), Image.BICUBIC, fillcolor=255); a.paste((215, 20, 20), (0, 0), c.point(lambda q: 255 if q < 140 else 0)); return a.crop((0, 150, 1800, 1130))
a, b = one(pre+'0.jpg', side, 248, 1222, 88.8, .1), one(pre+'1.jpg', top, 69, 390, 263.2, 0); o = Image.new('RGB', (1800, 1960)); o.paste(a, (0, 0)); o.paste(b, (0, 980)); o.save(out, quality=88)
