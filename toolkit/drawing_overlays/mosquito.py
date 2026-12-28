"""Lays the side and top views of the Mosquito B.IV (cockpit_view.py ... side top: PREFIX0.jpg, PREFIX1.jpg) over the drawing. Usage: python mosquito.py PREFIX MOSK_4.BMP OUTPREFIX. The scan (airwar.ru/other/draw/mosquito.html, 1:72, 164.04 pixels a metre) is in cockpit-research/bombers/mosquito; its side view without the engine looks to the right, so it is mirrored here."""
import sys
from PIL import Image
pre, scan, out = sys.argv[1:4]; L, S = 3.80, 164.04; z = 1800/(L*1.12); D = Image.open(scan).convert('L')
for i, x0, y0, sign, mid in ((0, 2307, 2455, -1, .1), (1, 240, 1782, 1, 0)):      # tip on the scan, 1 = nose to the left
    a = Image.open(f'{pre}{i}.jpg').convert('RGB').resize((1800, 1280)); l = L/2-900/z; u = mid+640/z; X = sorted((x0+sign*l*S, x0+sign*(l+1800/z)*S)); c = D.crop((round(X[0]), round(y0-u*S), round(X[1]), round(y0-(u-1280/z)*S)))
    if sign < 0: c = c.transpose(Image.FLIP_LEFT_RIGHT)
    m = c.resize((1800, 1280), Image.BICUBIC).point(lambda v: 255 if v < 140 else 0); a.paste(Image.new('RGB', a.size, (215, 20, 20)), (0, 0), m); a.save(f'{out}{i}.jpg', quality=88)
