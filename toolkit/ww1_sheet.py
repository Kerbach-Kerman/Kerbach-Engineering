"""Paints the picture of the First World War guns, kerbach_guns3.png, with its _NRM, _MASK, _MET and recolor file. Usage: python ww1_sheet.py OUTDIR
Skin, barrels and plain metal are painted for the guns' picture first and copied; the receivers paint themselves like the other guns (Painter in gun_sheet.py); jackets, ammunition pan and wood are painted here."""
import gun_sheet as gs, ww1_guns as old
from gun_sheet import *
COLOR['wood'] = (104, 66, 38); SHINE['wood'] = 70
class Painter3(gs.Painter):
    def __init__(s, gun): s.k = 1000; s.v = old.VIEW3[gun]; s.S, s.T = old.RECT3[gun+'_side'], old.RECT3[gun+'_top']; [fill('rectangle', (r[0]-5, r[1]-5, r[0]+r[2]+5, r[1]+r[3]+5), 'black') for r in (s.S, s.T)]
def area(n, mat, h=128): x, y, w, h_ = old.RECT3[n]; fill('rectangle', (x-5, y-5, x+w+5, y+h_+5), mat, h); return x, y, w, h_
def slot(x0, y0, x1, y1, r):
    D['hi'].rounded_rectangle([(x0-2)*K, (y0-2)*K, (x1+2)*K, (y1+2)*K], (r+2)*K, fill=165); fill('rounded_rectangle', (x0, y0, x1, y1), 'hole', 50, r); D['col'].arc([x0*K, y0*K, x1*K, y1*K], 60, 120, fill=(90, 92, 95), width=K)
def jacket(n, mat, first, last, long, step, wide, rows, bands):
    """Unrolled jacket with staggered cooling slots; bands = solid rings (from, to). All along the gun in px = mm."""
    x, y, w, h = area(n, mat)
    for i in range(rows):
        q = y+h*(i+.5)/rows; a = first+(step/2 if i % 2 else 0)
        while a+long <= last: slot(x+a, q-wide/2, x+a+long, q+wide/2, wide/2); a += step
    for a, b in bands: shade((x+a-3, y-5, x+b+4, y+h+5), 150); shade((x+a, y-5, x+b, y+h+5), 255); fill('rectangle', (x+a, y-5, x+b, y+h+5), mat, 175)
def paint3():
    gs.paint(); cuts = {n: {k: im.crop([(v-5)*K if i < 2 else (v+5)*K for i, v in enumerate((x, y, x+w, y+h))]) for k, im in IM.items()} for n in old.COPIED for x, y, w, h in [RECT[n]]}
    for k, c in dict(col=(90, 90, 92), hi=128, gl=60, ao=255, met=0, mask=(0, 0, 0)).items(): D[k].rectangle((0, 0, S, S), fill=c)
    for n, q in cuts.items():
        for k, im in q.items(): IM[k].paste(im, ((old.RECT3[n][0]-5)*K, (old.RECT3[n][1]-5)*K))
    # Vickers: pressed ribs along the jacket, louvres in every second one near both ends
    x, y, w, h = area('louvres', 'cast'); n = 20
    for i in range(n):
        q = y+h*(i+.5)/n; t = h/n*.30; shade((x+20, q+t-1, x+w-26, q+t+3), 120); shade((x+20, q-t, x+w-26, q+t), 255); fill('rectangle', (x+18, q-t, x+w-24, q+t), 'cast', 185); D['col'].line([(x+20)*K, (q-t+1)*K, (x+w-26)*K, (q-t+1)*K], fill=(150, 153, 156), width=2*K)
        if i % 2:
            for a in [60+12*j for j in range(7)]+[w-150+12*j for j in range(9)]: slot(x+a, q-t*1.5, x+a+5, q+t*1.5, 2)
    for a, b in ((0, 10), (w-16, w)): shade((x+a-3, y-5, x+b+4, y+h+5), 150); shade((x+a, y-5, x+b, y+h+5), 255); fill('rectangle', (x+a, y-5, x+b, y+h+5), 'cast', 170)
    jacket('slots08', 'cast', 48, 505, 42, 58, 13, 10, ((0, 34), (512, 530)))                                                   # LMG 08/15: broad slots, solid collar at both ends
    x, y, w, h = old.RECT3['slots08']
    for i in range(5): slot(x+538, y+h*(i+.5)/5-7, x+562, y+h*(i+.5)/5+7, 5)
    jacket('slots14', 'cast', 28, 600, 52, 78, 11, 8, ((0, 18), (604, 618)))                                                    # Parabellum: long narrow slots
    x, y, w, h = area('panrim', 'dark'); n = 25
    for i in range(n): a = y+h*i/n; shade((x-5, a, x+w+5, a+6), 110); shade((x-5, a+6, x+w+5, a+h/n), 255); fill('rectangle', (x-5, a+7, x+w+5, a+h/n-1), 'dark', 190); D['col'].line([(x+2)*K, (a+9)*K, (x+w-2)*K, (a+9)*K], fill=(74, 75, 80), width=2*K)
    x, y, w, h = area('pantop', 'dark'); cx, cy = x+w/2, y+h/2
    for i in range(n): t = 2*np.pi*i/n; D['hi'].line([(cx+78*np.cos(t))*K, (cy+78*np.sin(t))*K, (cx+114*np.cos(t))*K, (cy+114*np.sin(t))*K], fill=70, width=5*K); D['col'].line([(cx+78*np.cos(t))*K, (cy+78*np.sin(t))*K, (cx+114*np.cos(t))*K, (cy+114*np.sin(t))*K], fill=(20, 20, 22), width=4*K)
    for r, c, hh in ((74, (58, 59, 63), 170), (68, COLOR['dark'], 120), (30, (70, 71, 75), 200), (24, COLOR['dark'], 150), (12, COLOR['steel'], 220), (5, COLOR['hole'], 60)): fill('ellipse', (cx-r, cy-r, cx+r, cy+r), c, hh)
    x, y, w, h = area('wood', 'wood')
    for i in range(46): a = y-4+(h+8)*rng.random(); v = rng.uniform(.72, 1.22); b = 6*rng.random(); D['col'].line([(x-5)*K, a*K, (x+w*.5)*K, (a+b)*K, (x+w+5)*K, (a+b*.4)*K], fill=tuple(int(q*v) for q in COLOR['wood']), width=int(rng.integers(1, 5)))
    for g, body in old.BODY3.items(): body(Painter3(g))
if __name__ == '__main__': paint3(); save(sys.argv[1], 'kerbach_guns3')
