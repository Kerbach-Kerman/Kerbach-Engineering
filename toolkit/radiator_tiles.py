"""Radiator cores for designed engines, painted into the free corner of kerbach_radial.png. Usage: python radiator_tiles.py PARTS     (run after radial_sheet.py)
Three tiles of 128 x 128 pixels that repeat in both directions, from (896, 640) downwards: honeycomb tubes, fins with flat tubes, wire mesh. plugin/engines/EngineRadiators.cs uses them."""
import sys, numpy as np
from PIL import Image
P = sys.argv[1]+'/kerbach_radial.png'; im = np.asarray(Image.open(P).convert('RGBA')).copy(); Z = 128; Q = 4; rng = np.random.default_rng(7)
v, u = (np.mgrid[0:Z*Q, 0:Z*Q]+.5)/(Z*Q)
def small(rgb, shine):
    a = np.dstack([rgb, shine]).reshape(Z, Q, Z, Q, 4).mean((1, 3)); a[..., :3] *= (1+.05*rng.standard_normal((Z, Z)))[..., None]; return (np.clip(a, 0, 1)*255).astype('u1')
mix = lambda t, a, b: np.array(a)*(1-t[..., None])+np.array(b)*t[..., None]
# honeycomb: 8 tubes across, 10 rows; distance to the nearest middle, with the tile wrapped round
best = np.full(u.shape, 9.); second = best.copy(); tone = np.zeros(u.shape); near = np.zeros(u.shape); high = np.zeros(u.shape)
for j in range(-1, 11):
    for i in range(-1, 9):
        dx, dy = (u-(i+.5*(j % 2)+.25)/8)*8, (v-(j+.5)/10)*8*1.0; r = np.hypot(dx, dy); c = np.sin((i % 8)*12.9+(j % 10)*78.2)*.5+.5
        m = r < best; second = np.where(m, best, np.minimum(second, r)); high = np.where(m, dy, high); tone = np.where(m, c, tone); best = np.where(m, r, best)
wall = np.clip(1-(second-best)/.26, 0, 1); light = .62+.38*np.clip(-high*2, -1, 1)
comb = mix(wall**.6, (.030, .024, .020), (.62, .46, .27))*np.where(wall > .1, light+.25*tone, 1)[..., None]
# fins: fine upright fins between flat tubes
f = (u*32) % 1; t = (v*4) % 1; tube = t < .16; fin = np.where(f < .42, 1-.5*f/.42, .10)
fins = mix(fin, (.03, .03, .03), (.50, .47, .42)); fins[tube] = (np.array((.58, .42, .25))*(1.15-2.4*np.abs(t-.06))[..., None])[tube]
# wire mesh in front of a dark core
w = np.minimum(np.abs((u*12) % 1-.5), np.abs((v*12) % 1-.5)); wire = np.clip((w-.33)/.10, 0, 1)*0+np.clip(1-w/.13, 0, 1)**.5
mesh = mix(wire, (.045, .038, .032), (.46, .47, .48))
for n, (a, s) in enumerate(((comb, .15+.35*wall), (fins, .1+.3*fin), (mesh, .1+.4*wire))): im[640+n*Z:640+(n+1)*Z, 896:] = small(a, s)
Image.fromarray(im, 'RGBA').save(P)
