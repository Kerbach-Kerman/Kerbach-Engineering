"""Paints kerbach_v1710.png, the Allison V-1710's own picture. Usage: python v1710_sheet.py OUTDIR
Same rows as v12_sheet.py, in Allison's grey-blue and black, with three black Curtiss blades. In the corner that v12_sheet.py leaves free:
columns 512-768, rows 704-960: honeycomb of a radiator (alpha = shine)."""
import sys, numpy as np
from PIL import Image, ImageDraw
from v12_sheet import paint
out = sys.argv[1]; name = 'kerbach_v1710'
paint(out, name, enamel=(29, 30, 33), metal=(94, 108, 122), ink=(196, 198, 200), blade=((27, 28, 29), (24, 25, 26)), tip=(228, 176, 40), blades=3, seed=1710)
im = Image.open(f'{out}/{name}.png'); K = 4; h = Image.new('RGB', (256*K, 256*K), (168, 132, 72)); D = ImageDraw.Draw(h); s = 9*K; rng = np.random.default_rng(1710)
for j in range(-1, 34):
    for i in range(-1, 30):
        x, y, k = (i+.5*(j % 2))*s, j*s*.866, int(rng.integers(0, 12)); D.regular_polygon((x, y, s*.47), 6, rotation=0, fill=(20+k, 18+k, 15+k))
h = h.resize((256, 256), Image.LANCZOS).convert('RGBA'); h.putalpha(120); im.paste(h, (512, 704)); im.save(f'{out}/{name}.png')
