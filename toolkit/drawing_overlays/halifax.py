"""Lays the side and top views of the Halifax (cockpit_view.py ... side top) over A. Granger's sheet 2, halifax-3.jpg from airwar.ru (cockpit-research/bombers/halifax).
Usage: python halifax.py SIDE.jpg TOP.jpg DRAWING.jpg OUTPREFIX. The tip lies at pixel 106.5, height 0 at 1300 (side view), the middle at 890 (top view), 116.4 pixels a metre. The other aircraft's engines cover part of the side view."""
import sys
from PIL import Image
L = (757-106.5)/116.4
def one(render, d, y0, out, mid):
    a = Image.open(render).convert('RGB').resize((1800, 1280)); z = 1800/(L*1.12); X0 = L/2-900/z; U1 = mid+640/z; s = 116.4
    c = d.transform((1800, 1280), Image.EXTENT, (106.5+X0*s, y0-U1*s, 106.5+(X0+1800/z)*s, y0-(U1-1280/z)*s), Image.BICUBIC, fillcolor=255); m = c.point(lambda v: 255 if v < 140 else 0)
    a.paste((215, 20, 20), (0, 0, 1800, 1280), m); a.save(out, quality=88)
side, top, src, out = sys.argv[1:5]; d = Image.open(src).convert('L'); one(side, d, 1300, out+'side.jpg', .1); one(top, d, 890, out+'top.jpg', 0)
