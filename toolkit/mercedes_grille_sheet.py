"""Paints kerbach_mercedes_grille.png (1024 px = 0.56 m): the honeycomb radiator of the Fokker D.VII look. Usage: python mercedes_grille_sheet.py OUTDIR
Alpha = shine."""
import sys, numpy as np
from PIL import Image
S, CELL = 1024, 64/3                                       # 48 cells across, about 12 mm each
v, u = np.mgrid[0:S, 0:S].astype('f4'); H = CELL*np.sqrt(3)
def centre(ox, oy): return u-(np.round((u-ox)/CELL)*CELL+ox), v-(np.round((v-oy)/H)*H+oy)
(a, b), (c, d) = centre(0, 0), centre(CELL/2, H/2); near = a*a+b*b < c*c+d*d; x, y = np.where(near, a, c), np.where(near, b, d)
e = np.maximum(np.abs(x), np.abs(x)/2+np.abs(y)*np.sqrt(3)/2)/(CELL/2)                                       # 1 on the wall between two tubes
wall = np.clip((e-.74)/.10, 0, 1); lit = .5-.5*(x+y)/CELL                                                 # tubes catch the light on one side
rng = np.random.default_rng(7); f, g = np.fft.fftfreq(S)*S, np.fft.rfftfreq(S)*S
n = np.fft.irfft2(np.fft.rfft2(rng.standard_normal((S, S)))*np.exp(-(f[:, None]**2+g**2)/64), s=(S, S)); n /= n.std()
tube = .025+.055*np.clip(e, 0, 1)**3; metal = (.40+.22*lit)*(1+.07*n)
rgb = np.array((1, .97, .90))*(tube*(1-wall)+metal*wall)[..., None]; o = np.dstack((rgb, .1+.45*wall))
Image.fromarray((np.clip(o, 0, 1)*255).astype('u1'), 'RGBA').save(sys.argv[1]+'/kerbach_mercedes_grille.png')
