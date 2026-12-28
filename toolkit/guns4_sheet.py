"""Paints the picture of the Kerbals of Iron guns, kerbach_guns4.png, with its _NRM, _MASK, _MET and recolor file. Usage: python guns4_sheet.py OUTDIR
Skin, barrels and plain metal are painted for the guns' picture first and copied; the receivers paint themselves (Painter in gun_sheet.py); jackets, drums, grips and the B-36 turret's sheet metal are painted here."""
import gun_sheet as gs
from gun_sheet import *
import guns4 as new
COLOR['grip'] = (92, 50, 34); SHINE['grip'] = 80
BODY4 = {**{k: v.body for k, v in new.DRAW4.items()}, 'mg15': new.body15}
class Painter4(gs.Painter):
    def __init__(s, gun): s.k = 1000*new.SCALE4.get(gun, 1); s.v = new.VIEW4[gun]; s.S, s.T = new.RECT4[gun+'_side'], new.RECT4[gun+'_top']; [fill('rectangle', (r[0]-5, r[1]-5, r[0]+r[2]+5, r[1]+r[3]+5), 'black') for r in (s.S, s.T)]
def area(n, mat, h=128): x, y, w, h_ = new.RECT4[n]; fill('rectangle', (x-5, y-5, x+w+5, y+h_+5), mat, h); return x, y, w, h_
def slot(x0, y0, x1, y1, r): D['hi'].rounded_rectangle([(x0-2)*K, (y0-2)*K, (x1+2)*K, (y1+2)*K], (r+2)*K, fill=165); fill('rounded_rectangle', (x0, y0, x1, y1), 'hole', 50, r); D['col'].arc([x0*K, y0*K, x1*K, y1*K], 60, 120, fill=(90, 92, 95), width=K)
def seam(*b): D['hi'].line([q*K for q in b], fill=40, width=2*K); D['col'].line([q*K for q in b], fill=(128, 130, 134), width=2*K)
def paint4():
    gs.guns.DRAW = {k: v for k, v in gs.guns.DRAW.items() if k not in new.DRAW4}; gs.paint(); cuts = {n: {k: im.crop([(v-5)*K if i < 2 else (v+5)*K for i, v in enumerate((x, y, x+w, y+h))]) for k, im in IM.items()} for n in new.COPIED for x, y, w, h in [RECT[n]]}
    for k, c in dict(col=(90, 90, 92), hi=128, gl=60, ao=255, met=0, mask=(0, 0, 0)).items(): D[k].rectangle((0, 0, S, S), fill=c)
    for n, q in cuts.items():
        for k, im in q.items(): IM[k].paste(im, ((new.RECT4[n][0]-5)*K, (new.RECT4[n][1]-5)*K))
    x, y, w, h = area('holes17', 'dark')                # MG 17: round holes, six rows, staggered
    for i in range(6):
        q = y+h*(i+.5)/6; a = 14+(13 if i % 2 else 0)
        while a+10 < w: slot(x+a, q-5, x+a+10, q+5, 5); a += 26
    x, y, w, h = area('slots15', 'dark')                # MG 15: long narrow slots
    for i in range(6):
        q = y+h*(i+.5)/6; a = 14+(14 if i % 2 else 0)
        while a+19 < w: slot(x+a, q-3.5, x+a+19, q+3.5, 3.5); a += 28
    x, y, w, h = area('flutes', 'dark')                 # ShKAS: flutes over the drum
    for i in range(12): q = y+h*(i+.5)/12; shade((x+60, q-3, x+w-50, q+3), 120); D['hi'].line([(x+60)*K, q*K, (x+w-50)*K, q*K], fill=60, width=5*K); D['col'].line([(x+60)*K, (q+3)*K, (x+w-50)*K, (q+3)*K], fill=(78, 79, 83), width=K)
    for a in (0, w-22): fill('rectangle', (x+a, y-5, x+a+22, y+h+5), 'iron', 180)
    x, y, w, h = area('saddle', 'dark'); n = 30         # MG 15's drum: ribs along the gun
    for i in range(n): q = y+h*i/n; shade((x-5, q, x+w+5, q+4), 110); shade((x-5, q+4, x+w+5, q+h/n), 255); fill('rectangle', (x-5, q+5, x+w+5, q+h/n-1), 'dark', 190); D['col'].line([x*K, (q+6)*K, (x+w)*K, (q+6)*K], fill=(78, 79, 84), width=2*K)
    for a in (0, w-9): fill('rectangle', (x+a, y-5, x+a+9, y+h+5), 'iron', 190)
    x, y, w, h = area('grip', 'grip')
    for i in range(16): D['hi'].line([(x-5)*K, (y+h*i/16)*K, (x+w+5)*K, (y+h*i/16)*K], fill=70, width=2*K); D['col'].line([(x-5)*K, (y+h*i/16)*K, (x+w+5)*K, (y+h*i/16)*K], fill=(58, 30, 20), width=2*K)
    x, y, w, h = area('cheek', 'paint'); seam(x, y+h*.72, x+w, y+h*.72); seam(x+w*.30, y, x+w*.30, y+h); seam(x+w*.70, y, x+w*.70, y+h)      # sheet metal of the B-36 turret
    for i in range(24): bolt(x+w*(i+.5)/24, y+h*.72+7, 1.9, 'paint'); bolt(x+w*(i+.5)/24, y+h*.95, 2.4, 'steel')
    for i in range(18): bolt(x+w*.30-7, y+h*(i+.5)/25, 1.9, 'paint'); bolt(x+w*.70+7, y+h*(i+.5)/25, 1.9, 'paint')
    q = [(x+w*.36)*K, (y+h*.34)*K, (x+w*.64)*K, (y+h*.62)*K]; D['hi'].rounded_rectangle(q, 12*K, outline=36, width=3*K); D['col'].rounded_rectangle(q, 12*K, outline=(122, 124, 128), width=2*K)
    x, y, w, h = area('roll', 'paint')                  # housing round the guns
    for i in range(0, 14, 2): seam(x, y+h*i/14, x+w, y+h*i/14); [bolt(x+w*(j+.5)/16, y+h*i/14+7, 1.9, 'paint') for j in range(16)]
    for a in (10, w-10): seam(x+a, y, x+a, y+h)
    for g, body in BODY4.items(): body(Painter4(g))
if __name__ == '__main__': paint4(); save(sys.argv[1], 'kerbach_guns4')
