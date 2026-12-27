"""Paints the picture of the big cannons, kerbach_guns2.png, with its _NRM, _MASK, _MET and recolor file. Usage: python big_sheet.py OUTDIR
Skin, barrels and plain metal are painted for the guns' picture first and copied; the receivers paint themselves like the other guns (Painter in gun_sheet.py)."""
import gun_sheet as gs, big_guns as big
from gun_sheet import *
class Painter2(gs.Painter):
    def __init__(s, gun): s.k = 1000*big.SCALE; s.v = big.VIEW2[gun]; s.S, s.T = big.RECT2[gun+'_side'], big.RECT2[gun+'_top']; [fill('rectangle', (r[0]-5, r[1]-5, r[0]+r[2]+5, r[1]+r[3]+5), 'black') for r in (s.S, s.T)]
def paint2():
    gs.paint(); cuts = {n: {k: im.crop([(v-5)*K if i < 2 else (v+5)*K for i, v in enumerate((x, y, x+w, y+h))]) for k, im in IM.items()} for n in big.COPIED for x, y, w, h in [RECT[n]]}
    for k, c in dict(col=(90, 90, 92), hi=128, gl=60, ao=255, met=0, mask=(0, 0, 0)).items(): D[k].rectangle((0, 0, S, S), fill=c)
    for n, q in cuts.items():
        for k, im in q.items(): IM[k].paste(im, ((big.RECT2[n][0]-5)*K, (big.RECT2[n][1]-5)*K))
    for g, body in big.BODY.items(): body(Painter2(g))
if __name__ == '__main__': paint2(); save(sys.argv[1], 'kerbach_guns2')
