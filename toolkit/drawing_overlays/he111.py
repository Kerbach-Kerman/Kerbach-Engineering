"""Lays the side and top views of the He 111 H (cockpit_view.py ... side top) over its drawings, He111-1.gif and He111-2.gif from airwar.ru (cockpit-research/bombers/he111).
Usage: python he111.py SIDE.jpg TOP.jpg RESEARCHDIR OUTPREFIX. The numbers are where the tip and the zero height lie on each scan and its pixels a metre. The side view is the left one, without the engine in the lower inset and behind it in the full view;
the top view is drawn 1.25 degrees askew and is turned straight first."""
import sys
from PIL import Image
L = 2.88
def one(render, d, x0, y0, s, out, mid):
    a = Image.open(render).convert('RGB').resize((1800, 1280)); z = 1800/(L*1.12); X0 = L/2-900/z; U1 = mid+640/z
    c = d.transform((1800, 1280), Image.EXTENT, (x0+X0*s, y0-U1*s, x0+(X0+1800/z)*s, y0-(U1-1280/z)*s), Image.BICUBIC, fillcolor=255); m = c.point(lambda v: 255 if v < 140 else 0)
    a.paste((215, 20, 20), (0, 0, 1800, 1280), m); a.save(out, quality=88)
side, top, src, out = sys.argv[1:5]; A, B = (Image.open(f'{src}/He111-{i}.gif').convert('L') for i in (1, 2))
one(side, A, 40+248/5, 655+395/5, 82.5, out+'side.jpg', .1); one(side, A, 210+50/6, 455+613/6, 82.5, out+'side2.jpg', .1)
one(top, B.rotate(1.25, Image.BICUBIC, center=(314, 807), fillcolor=255), 77, 807, 82.5, out+'top.jpg', 0)
