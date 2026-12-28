"""Lays the side and top views of the LeO 451 (cockpit_view.py PARTSDIR leo451 PREFIX side top) over sheet 1 of its drawings (leo-451-1.PCX, airwar.ru; not in this repository).
Usage: python leo451.py SIDE.jpg TOP.jpg leo-451-1.PCX OUTPREFIX"""
import sys
from PIL import Image
def one(r, src, x0, y0, out, mid, L=3.43, s=113.3):
    a = Image.open(r).convert('RGB').resize((1800, 1280)); z = 1800/(L*1.12); d = Image.open(src).convert('L'); left, top = L/2-900/z, mid+640/z
    c = d.crop((int(x0+left*s), int(y0-top*s), int(x0+(left+1800/z)*s), int(y0-(top-1280/z)*s))).resize(a.size, Image.BICUBIC)
    a.paste(Image.new('RGB', a.size, (215, 20, 20)), (0, 0), c.point(lambda v: 255 if v < 140 else 0).convert('L').point(lambda v: v*6//10)); a.save(out, quality=88)
side, top, src, out = sys.argv[1:5]; one(side, src, 23.5, 343, out+'side.jpg', .1); one(top, src, 16.5, 1856, out+'top.jpg', 0)
