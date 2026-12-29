"""The two small pictures of the fuselage's windows, blisters and turret spots (plugin/shapes/Fittings.cs): what is behind the glass, 1 m a picture, in the
interior green of the cockpits with frames and stringers, and the glass, the same as the cockpits'.   Usage: python fitting_sheet.py GameData/KerbachEngineering/Shapes"""
import sys, numpy as np
from PIL import Image, ImageDraw, ImageFilter
out, N = sys.argv[1], 512; g = np.random.default_rng(3); c = (88, 104, 82)
im = Image.new('RGB', (2*N, 2*N), c); d = ImageDraw.Draw(im); lit = lambda f: tuple(min(255, int(v*f)) for v in c)
for k in range(4):                                      # frames across, a quarter of a metre apart, and thinner stringers along
    y = int((k+.5)*N/2); d.rectangle((0, y+17, 2*N, y+27), fill=lit(.72)); d.rectangle((0, y-15, 2*N, y+16), fill=lit(1.13)); [d.ellipse((x-3, y-3, x+3, y+3), fill=lit(.8)) for x in range(16, 2*N, 32)]
for k in range(4): x = int((k+.5)*N/2); d.rectangle((x+9, 0, x+15, 2*N), fill=lit(.78)); d.rectangle((x-7, 0, x+8, 2*N), fill=lit(1.06))
a = np.asarray(im.resize((N, N), Image.LANCZOS)).astype(float)
spots = np.asarray(Image.fromarray(g.integers(0, 256, (16, 16)).astype('u1')).resize((N, N), Image.BICUBIC)).astype(float)/255
Image.fromarray(np.clip(a*(.94+.12*spots)[..., None], 0, 255).astype('u1')).save(out+'/kerbach_inside.png')
q = np.zeros((64, 64, 4), 'u1'); q[..., :3] = (196, 212, 218); q[..., 3] = 46; Image.fromarray(q, 'RGBA').save(out+'/kerbach_glass.png')
