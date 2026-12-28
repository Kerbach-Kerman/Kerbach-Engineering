"""Lays the side and top views of the TB-3 (cockpit_view.py ... side top) over its drawings, Tb3-2.tif and Tb3-3.tif from airwar.ru (cockpit-research/bombers/tb3).
Usage: python tb3.py SIDE.jpg TOP.jpg RESEARCHDIR OUTPREFIX. The numbers are where the tip and the zero height lie on each scan and its pixels a metre."""
import sys
from PIL import Image
L = 4.9
def one(render, d, x0, y0, s, out, mid):
    a = Image.open(render).convert('RGB').resize((1800, 1280)); z = 1800/(L*1.12); X0 = L/2-900/z; U1 = mid+640/z
    c = d.crop((int(x0+X0*s), int(y0-U1*s), int(x0+(X0+1800/z)*s), int(y0-(U1-1280/z)*s))).resize((1800, 1280), Image.BICUBIC); m = c.point(lambda v: 255 if v < 140 else 0)
    if x0+X0*s < 0: m.paste(0, (0, 0, int(-(x0+X0*s)*z/s)+2, 1280))
    if y0-U1*s < 0: m.paste(0, (0, 0, 1800, int(-(y0-U1*s)*z/s)+2))
    a.paste((215, 20, 20), (0, 0, 1800, 1280), m); a.save(out, quality=88)
side, top, src, out = sys.argv[1:5]
one(side, Image.open(src+'/Tb3-2.tif').convert('L'), 56, 793, 480, out+'side.jpg', .1)
d = Image.open(src+'/Tb3-3.tif').convert('L'); one(top, d.transpose(Image.ROTATE_90), 62.5, d.width-1520, 241, out+'top.jpg', 0)
