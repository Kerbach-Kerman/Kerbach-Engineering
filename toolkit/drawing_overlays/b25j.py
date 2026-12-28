"""Lays the side and top views of the B-25J (cockpit_view.py ... side top) over its drawings, b25_02.bmp and b25_01.bmp from airwar.ru (cockpit-research/bombers/b25j).
Usage: python b25j.py SIDE.jpg TOP.jpg RESEARCHDIR OUTPREFIX. The numbers are where the tip and the zero height lie on each scan; 124.75 pixels a metre by the scale bar.
The top view stands at an angle on sheet 1 and is turned straight first; the nose guns and the gun packs on the cheeks belong to the drawing only."""
import sys
from PIL import Image
L = 3.66
def one(render, d, x0, y0, s, out, mid):
    a = Image.open(render).convert('RGB').resize((1800, 1280)); z = 1800/(L*1.12); X0 = L/2-900/z; U1 = mid+640/z
    c = d.transform((1800, 1280), Image.EXTENT, (x0+X0*s, y0-U1*s, x0+(X0+1800/z)*s, y0-(U1-1280/z)*s), Image.BICUBIC, fillcolor=255); m = c.point(lambda v: 255 if v < 140 else 0)
    a.paste((215, 20, 20), (0, 0, 1800, 1280), m); a.save(out, quality=88)
if __name__ == '__main__':
    side, top, src, out = sys.argv[1:5]; A, B = (Image.open(f'{src}/b25_0{i}.bmp').convert('L') for i in (2, 1))
    one(side, A, 130.5, 345, 124.75, out+'side.jpg', .1); one(top, B.rotate(56.02, Image.BICUBIC, center=(720, 690), fillcolor=255).rotate(-.75, Image.BICUBIC, center=(720, 684), fillcolor=255), 716, 684, 124.75, out+'top.jpg', 0)
