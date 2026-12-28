"""Lays the side and top views of the SM.79 (cockpit_view.py PARTSDIR sm79 v side top) over its drawing and puts them with photo views on one sheet. Usage: python sm79.py DRAWINGS VIEWS OUT.jpg
DRAWINGS holds the scans of airwar.ru/other/draw/sm79.zip (SM79-1.pcx and SM79-2.pcx, never in this repository); VIEWS holds v0.jpg (side), v1.jpg (top) and p0 to p3.jpg. The top view stands askew on its scan: 38.8 degrees."""
import sys, math
import numpy as np
from PIL import Image
from scipy.ndimage import map_coordinates
D, W, out = sys.argv[1:4]; L = 4.25; N = (1500, 1067); z = N[0]/(L*1.12); s = 329
def lay(photo, scan, origin, back, right, mid):
    X, Y = np.meshgrid(np.arange(N[0]), np.arange(N[1])); x, y = L/2+(X-N[0]/2)/z, mid-(Y-N[1]/2)/z; d = np.asarray(Image.open(f'{D}/{scan}').convert('L'))
    r = map_coordinates(d, [origin[1]+s*(x*back[1]+y*right[1]), origin[0]+s*(x*back[0]+y*right[0])], order=1, cval=255, output='u1')
    a = np.asarray(Image.open(f'{W}/{photo}').convert('RGB').resize(N, Image.BICUBIC)).copy(); a[r < 110] = (215, 20, 20); return Image.fromarray(a)
turn = lambda t: (math.cos(math.radians(t)), math.sin(math.radians(t)))
w, h = 6218, 4640; W2, H2 = 7758, 7486; c, n = turn(38); p = (5290-W2/2, 3399-H2/2); o = (w/2+c*p[0]+n*p[1], h/2-n*p[0]+c*p[1])      # the firewall's middle, found on the scan turned by 38 degrees
b = turn(180-38-.83); P = [lay('v0.jpg', 'SM79-1.pcx', (706, 2655), turn(-.24), (0, -1), .1), lay('v1.jpg', 'SM79-2.pcx', o, b, (b[1], -b[0]), 0)]
P += [Image.open(f'{W}/p{i}.jpg').convert('RGB').resize(N, Image.BICUBIC) for i in range(4)]
q = Image.new('RGB', (2*N[0]+12, 3*N[1]+24), 'white'); [q.paste(p, (i % 2*(N[0]+12), i//2*(N[1]+12))) for i, p in enumerate(P)]; q.save(out, quality=88)
