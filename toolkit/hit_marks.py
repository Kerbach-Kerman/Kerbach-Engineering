# The picture sheet for hit marks (plugin/marks): python hit_marks.py OUT.png. Painted by code only, nothing copied.
# 4 looks across; rows from the bottom up as in MarkStyle.cs: hole, torn, plate hole, dent, scrape, burst, exit, jet. In every square the shot of a scrape flies upward.
import sys; import numpy as np; from PIL import Image; from scipy.ndimage import gaussian_filter
C, OUT = 512, 256; Y, X = np.mgrid[0:C, 0:C]; x = (X+.5)/C*2-1; y = (Y+.5)/C*2-1; r = np.hypot(x, y); a = np.arctan2(y, x)
def ring(seed, n0, n1):
    g = np.random.default_rng(seed); o = sum(np.cos(k*a+g.uniform(0, 6.28))*g.normal()/k**.6 for k in range(n0, n1)); return o/np.abs(o).max()
def jag(seed, n0, n1):
    g = np.random.default_rng(seed); o = sum((1-4*np.abs(((k*a+g.uniform(0, 6.28))/6.283185) % 1-.5))*g.uniform(.4, 1)/k**.5 for k in range(n0, n1, 2)); return o/np.abs(o).max()
def noise(seed, f):
    g = np.random.default_rng(seed); o = np.zeros((C, C), 'f4'); amp = 1
    while f < 200: o += amp*(np.asarray(Image.fromarray(g.random((f+1, f+1)).astype('f4')).resize((C, C), Image.BICUBIC))-.5); f *= 2; amp *= .55
    return o/np.abs(o).max()
step = lambda e, w: np.clip(.5-e/w, 0, 1)
grey = lambda v: np.clip(v, 0, 1)[..., None]*np.ones(3)
class Cell:
    def __init__(s): s.c = np.zeros((C, C, 3)); s.a = np.zeros((C, C))
    def over(s, rgb, k): k = np.clip(k, 0, 1); al = k+s.a*(1-k); s.c = (np.asarray(rgb)*k[..., None]+s.c*(s.a*(1-k))[..., None])/np.maximum(al, 1e-6)[..., None]; s.a = al
def soot(c, s, inner, outer, most, rays=0.):
    k = np.clip((outer*(1+rays*ring(s+31, 5, 30))-r)/(outer-inner), 0, 1)**1.5*(.75+.5*noise(s, 6)); c.over((.035, .032, .03), np.clip(k, 0, most))
def chips(c, s, edge, rough, tone=.4):                                      # paint gone, metal bare
    n2 = noise(s+50, 24); e = edge*(1+.16*ring(s+9, 2, 14)+rough*ring(s+5, 9, 40)); c.over(grey(tone+.02+.16*n2), step(r-e, .02)*step(-(n2+.6), .3))
def hole(c, s, size, teeth): e = size*(1+teeth*2*jag(s+3, 3, 14)); c.over((.012, .012, .014), step(r-e, .012)); return e
def petals(c, s, size, teeth, torn, light=.30, swing=.32): e = size*(1+teeth*2*jag(s+3, 3, 14))+torn*(1+.5*jag(s+4, 5, 20)); c.over(grey(light+swing*np.cos(a-2.2)+.12*np.cos(a*9+s)+.1*noise(s+50, 24)), step(r-e, .012)*.95)

def Hole(c, s): chips(c, s, .52, .14); petals(c, s, .24, .03, .05); hole(c, s, .24, .03)
def Torn(c, s):
    soot(c, s, .25, .98, .88); chips(c, s, .44, .14, .34); petals(c, s, .27, .15, .10); e = hole(c, s, .27, .15)
    c.over((.075, .08, .07), step(np.abs(x*np.cos(s)+y*np.sin(s)-.04)-.022, .01)*step(r-e, .012)*.8)     # a rib shows in the dark
def PlateHole(c, s):                                                        # thick plate: a clean round bore with a raised, bright lip
    chips(c, s, .62, .10, .33); lip = .33*(1+.05*ring(s+4, 2, 12)); c.over(grey(.50+.22*np.cos(a-2.2)+.12*noise(s+51, 16)), step(r-lip-.06, .03)); c.over(grey(.16+.10*np.cos(a+.94)), step(r-lip+.01, .02)); hole(c, s, .24, .012)
def Dent(c, s):                                                             # held: a bright bowl with metal smeared outward, no way through
    chips(c, s, .50, .16, .36); streaks = np.clip(ring(s+7, 14, 60), 0, 1)*step(r-.80, .35)*step(.3-r, .1); c.over(grey(np.full((C, C), .50)), streaks*.55)
    b = .30*(1+.06*ring(s+4, 2, 10)); c.over(grey(.56+.14*np.cos(a-2.2)), step(r-b-.05, .03)); bowl = np.clip(r/b, 0, 1)
    c.over(grey(.46-.30*bowl*np.cos(a-2.2)-.10*(1-bowl)+.10*noise(s+53, 20)), step(r-b, .03)); c.over(grey(np.full((C, C), .20)), step(r-.07*(1+.3*ring(s+6, 2, 8)), .05)*.8)
def Scrape(c, s):                                                           # bounced: a long bright groove, deep where it struck, thin where the shot left
    g = np.random.default_rng(s); n2 = noise(s+50, 24); u = np.clip((y+.86)/1.72, 0, 1); bend = x-.03*np.sin(3*y+s); w = .105*np.sin(np.pi*u**.62)**.8*(1+.18*n2)+1e-3; inside = step(np.abs(y)-.86, .06)
    c.over(grey(.34+.14*n2), step(np.abs(bend)-w*1.5-.02*noise(s+3, 30), .03)*inside*step(-(n2+.62), .3))
    c.over(grey(.50+.18*np.tanh(bend/w*2)+.10*np.cos(bend*160+s)), step(np.abs(bend)-w*.85, .025)*inside); c.over(grey(np.full((C, C), .17)), step(np.abs(bend)-w*.35, .05)*step(np.abs(u-.36)-.22, .14)*.75)
    for k in range(6): q, z = g.uniform(-.26, .26), g.uniform(.1, .8); c.over(grey(np.full((C, C), .52)), step(np.abs(x-q*(.5+u)-.02*np.sin(5*y))-.006, .012)*step(np.abs(y-z+.2)-g.uniform(.1, .3), .08)*.7)
def Burst(c, s):                                                            # went off outside, plate held: black star, splinter scratches, a small dent
    soot(c, s, .08, .97, .86, .16); g = np.random.default_rng(s); c.over((.03, .028, .026), np.clip(ring(s+7, 9, 46), 0, 1)*np.clip((.95-r)/.6, 0, 1)*.7)
    for k in range(34): q, z, l = g.uniform(0, 6.28), g.uniform(.25, .75), g.uniform(.03, .10); d = np.abs(np.angle(np.exp(1j*(a-q))))*r; c.over(grey(np.full((C, C), .48)), step(d-.007, .012)*step(np.abs(r-z)-l, .03)*.8)
    chips(c, s, .17, .20, .33); c.over(grey(.22+.12*np.cos(a+.9)), step(r-.09*(1+.12*ring(s+4, 2, 9)), .03))
def Exit(c, s): chips(c, s, .56, .18, .36); petals(c, s, .27, .17, .17, .42, .34); hole(c, s, .27, .17)
def Jet(c, s):                                                              # hollow charge: a hole much smaller than the shell, in a black splash
    soot(c, s, .10, .95, .84, .12); chips(c, s, .22, .16, .30); c.over(grey(.40+.2*np.cos(a-2.2)), step(r-.125*(1+.1*ring(s+4, 2, 10)), .03)); hole(c, s, .085, .03)

rows = Hole, Torn, PlateHole, Dent, Scrape, Burst, Exit, Jet; sheet = np.zeros((len(rows)*OUT, 4*OUT, 4))
for i, paint in enumerate(rows):
    for k in range(4):
        c = Cell(); paint(c, i*10+k+1); c.a *= step(np.maximum(np.abs(x), np.abs(y))-.95, .04)
        # color under the clear part, or smaller copies of the picture get a black rim
        w = gaussian_filter(c.a, 24)+1e-6; far = np.stack([gaussian_filter(c.c[..., j]*c.a, 24)/w for j in range(3)], -1); keep = np.clip(c.a*8, 0, 1)[..., None]; col = c.c*keep+far*(1-keep)
        t = np.dstack([col*np.maximum(c.a, 1e-3)[..., None], np.maximum(c.a, 1e-3)]).reshape(OUT, 2, OUT, 2, 4).mean((1, 3)); t[..., :3] /= t[..., 3:]; t[..., 3] = np.where(t[..., 3] < .004, 0, t[..., 3])
        sheet[i*OUT:(i+1)*OUT, k*OUT:(k+1)*OUT] = t
im = Image.fromarray((np.clip(sheet, 0, 1)[::-1]*255+.5).astype('u1')); im.save(sys.argv[1], optimize=True)
if len(sys.argv) > 2: b = Image.new('RGBA', im.size, (120, 130, 100, 255)); b.alpha_composite(im); b.convert('RGB').save(sys.argv[2])
