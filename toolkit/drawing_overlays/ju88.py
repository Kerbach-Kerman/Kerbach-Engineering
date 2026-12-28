"""Lays the side and top views of the Ju 88 (cockpit_view.py ... side top) over A. Granger's drawing, JU88-3.TIF from airwar.ru (cockpit-research/bombers/ju88).
Usage: python ju88.py SIDE.jpg TOP.jpg JU88-3.TIF OUTPREFIX. The numbers are where the tip and the centre line lie on the scan and its pixels a metre."""
import sys
from PIL import Image
L, S = 3.22, 110.7
def one(render, d, x0, y0, out, mid):
    a = Image.open(render).convert('RGB').resize((1800, 1280)); z = 1800/(L*1.12); X0 = L/2-900/z; U1 = mid+640/z
    c = d.transform((1800, 1280), Image.EXTENT, (x0+X0*S, y0-U1*S, x0+(X0+1800/z)*S, y0-(U1-1280/z)*S), Image.BICUBIC, fillcolor=255); m = c.point(lambda v: 255 if v < 140 else 0)
    a.paste((215, 20, 20), (0, 0, 1800, 1280), m); a.save(out, quality=88)
side, top, src, out = sys.argv[1:5]; d = Image.open(src).convert('L')
one(side, d, 20+50/5, 100+843/5, out+'side.jpg', .1); one(top, d, 20+65/5, 385+473/5-1.5, out+'top.jpg', 0)
