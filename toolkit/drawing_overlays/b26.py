"""Lays the side and top views of the B-26 (cockpit_view.py PARTSDIR b26 v side top) over the three-sheet drawing and puts them with photo views on one sheet. Usage: python b26.py DRAWINGS VIEWS OUT.jpg
DRAWINGS holds the scans of airwar.ru/other/draw/b26.zip as 2.png and 3.png; VIEWS holds v0.jpg (side), v1.jpg (top) and p0 to p3.jpg. The top view stands askew on its scan: 43.5 degrees."""
import sys, math
import numpy as np
from PIL import Image
from scipy.ndimage import map_coordinates
D, W, out = sys.argv[1:4]; L = 3.91; N = (1500, 1067); z = N[0]/(L*1.12)
def lay(photo, scan, tip, back, right, s, mid):
    X, Y = np.meshgrid(np.arange(N[0]), np.arange(N[1])); x, y = L/2+(X-N[0]/2)/z, mid-(Y-N[1]/2)/z; d = np.asarray(Image.open(f'{D}/{scan}').convert('L'))
    r = map_coordinates(d, [tip[1]+s*(x*back[1]+y*right[1]), tip[0]+s*(x*back[0]+y*right[0])], order=1, cval=255, output='u1'); solid = r < 128
    e = np.zeros_like(solid); e[2:-2, 2:-2] = solid[2:-2, 2:-2] & ~(solid[:-4, 2:-2] & solid[4:, 2:-2] & solid[2:-2, :-4] & solid[2:-2, 4:])      # only the edge of black panes
    a = np.asarray(Image.open(f'{W}/{photo}').convert('RGB').resize(N, Image.BICUBIC)).copy(); a[e] = (215, 20, 20); return Image.fromarray(a)
t = math.radians(43.5); back = (-math.cos(t), -math.sin(t)); tip = (3522-back[0]*272*.895, 3676.5-back[1]*272*.895)
P = [lay('v0.jpg', '3.png', (5675, 699), (-1, 0), (0, -1), 268.5, .1), lay('v1.jpg', '2.png', tip, back, (math.sin(t), -math.cos(t)), 272, 0)]+[Image.open(f'{W}/p{i}.jpg').convert('RGB').resize(N, Image.BICUBIC) for i in range(4)]
s = Image.new('RGB', (2*N[0]+12, 3*N[1]+24), 'white'); [s.paste(p, (i % 2*(N[0]+12), i//2*(N[1]+12))) for i, p in enumerate(P)]; s.save(out, quality=88)
