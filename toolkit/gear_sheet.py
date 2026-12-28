"""Paints kerbach_gear.png for the procedural landing gear: two wheel faces in the upper half (left a metal wheel, right a spoked one under fabric, as in
the first war), below them bands of material that run from left to right: polished steel, painted steel, dark steel, tread, the dark of a wheel well.
Where each is stands at the top of the meshes part of plugin/shapes/GearShape.cs. Alpha = shine.  Usage: python gear_sheet.py GameData/KerbachEngineering/Shapes"""
import sys, os, numpy as np
from PIL import Image
S = 1024; rng = np.random.default_rng(3)
y, x = np.mgrid[0:S, 0:S].astype('f4'); u = (x+.5)/S; v = 1-(y+.5)/S
def noise(n):
    a = np.asarray(Image.fromarray((rng.random((n, n))*255).astype('u1')).resize((S, S), Image.BICUBIC), 'f4')/255
    return a
grain, blot = noise(512), noise(24)
rgb = np.zeros((S, S, 3), 'f4')+.2; shine = np.zeros((S, S), 'f4')+.1
def put(mask, color, gloss, amount=.06):
    rgb[mask] = (np.array(color, 'f4')*(1+amount*(grain-.5)*2+amount*(blot-.5)*2)[..., None])[mask]; shine[mask] = gloss
smooth = lambda a, b, t: np.clip((t-a)/(b-a), 0, 1)**2*(3-2*np.clip((t-a)/(b-a), 0, 1))
for middle, old in ((.25, False), (.75, True)):
    dx, dy = (u-middle)/.245, (v-.75)/.245; r = np.hypot(dx, dy); a = np.arctan2(dy, dx)
    here = (np.abs(u-middle) <= .25) & (v > .5)
    rubber = (.052, .052, .055); put(here, rubber, .08, .1)
    groove = here & ((np.abs(r-.80) < .006) | (np.abs(r-.90) < .006)); rgb[groove] *= .55
    if not old:
        put(here & (r < .575), (.50, .51, .52), .35)                                     # the wheel, painted aluminium
        rgb[here & (np.abs(r-.565) < .012)] *= .45
        dish = here & (r < .50); rgb[dish] *= (.72+.28*smooth(.16, .5, r))[dish][:, None]
        for k in range(8):                                                             # lightening holes
            t = k*np.pi/4; q = np.hypot(dx-.35*np.cos(t), dy-.35*np.sin(t)); m = here & (q < .062); rgb[m] = .035; shine[m] = .03
            m = here & (np.abs(q-.066) < .007); rgb[m] *= 1.25
        put(here & (r < .17), (.36, .37, .38), .4); rgb[here & (np.abs(r-.165) < .01)] *= .4
        for k in range(6):
            t = k*np.pi/3+.3; m = here & (np.hypot(dx-.115*np.cos(t), dy-.115*np.sin(t)) < .02); rgb[m] = (.62, .62, .60); shine[m] = .5
        put(here & (r < .06), (.55, .55, .54), .5)
    else:
        put(here & (r < .86), (.72, .68, .57), .1, .05)                                    # doped linen over the spokes
        spoke = np.abs(((a/(2*np.pi)*32) % 1)-.5); m = here & (r < .84) & (r > .12); rgb[m] *= (.93+.1*smooth(.1, .45, spoke))[m][:, None]
        rgb[here & (np.abs(r-.86) < .012)] *= .4; rgb[here & (np.abs(r-.80) < .006)] *= .75
        put(here & (r < .10), (.30, .30, .31), .35)
for mid, color, gloss, amount in ((.465, (.74, .75, .77), .85, .03), (.40, (.40, .415, .42), .3, .07), (.335, (.17, .175, .18), .3, .08), (.27, (.055, .055, .058), .08, .12), (.205, (.045, .05, .045), .02, .15)):
    put(np.abs(v-mid) < .0325, color, gloss, amount)
tread = np.abs(v-.27) < .0325                                                          # three grooves round the tire
rgb[tread & (np.abs(np.abs(v-.27)-.009) < .0018)] *= .45; rgb[tread & (np.abs(v-.27) < .0012)] *= .45
out = sys.argv[1]; os.makedirs(out, exist_ok=True)
Image.fromarray((np.clip(np.dstack([rgb, shine]), 0, 1)*255).astype('u1'), 'RGBA').save(out+'/kerbach_gear.png')
