"""Paints kerbach_torpedo2.png (alpha = shine) and its _NRM for torpedoes2.py. Usage: python torpedoes2_sheet.py OUTDIR
The brushes are torpedo_sheet.py's, pointed at one hull after the other."""
import torpedo_sheet as ts
from torpedo_sheet import *
from torpedoes2 import KIND, SMALL, TEX
COLOR.update(bright=(150, 153, 156), black=(38, 39, 41), sea=(66, 82, 88), copper=(136, 62, 44), fin=(84, 87, 90)); SHINE.update(bright=125, black=60, sea=95, copper=90, fin=60)

def aim(name): k = KIND[name]; ts.X0, ts.Y0, ts.BW, ts.BH = k['body']; ts.TAIL = k['hull'][-1][0]
def coat(*parts):
    for a, b, mat in parts: fill('rectangle', (max(px(a), 2), ts.Y0-9, min(px(b), W-2), ts.Y0+ts.BH+9), mat)
def bolts(x, n, mat='iron'): [bolt(px(x), y, 2.4, mat) for y in around(n)]
def lug(x, mat): plate(x, 90, 24, 22, mat); fill('rounded_rectangle', (px(x)-7, py(90)-10, px(x)+7, py(90)+10), 'hole', 50, 4)

def paint():
    aim('type91'); coat((-.02, 1.158, 'black'), (1.158, 5.30, 'bright'))
    seam(1.158, 3); slots(1.20); seam(.30); seam(3.42, 3); slots(3.39)
    for x in (2.05, 4.05, 4.62): seam(x)
    bolts(1.12, 18); bolts(4.01, 16); bolts(4.58, 12); hatch(.62, 90, 20, 'iron'); hatch(3.72, 60, 18, 'iron'); hatch(3.72, 120, 18, 'iron'); hatch(4.25, 270, 24, 'iron')
    for x in (2.35, 2.85): lug(x, 'bright')
    for a, turn in ((0, True), (180, False)): label(2.70, a, 'TYPE 91', 30, turn, (44, 45, 47))
    aim('mark12'); coat((-.02, 1.27, 'copper'), (1.27, 4.66, 'sea'))
    seam(1.27, 3); slots(1.31); seam(3.45, 3); slots(3.42)
    for x in (.36, 1.80, 4.18): seam(x)
    bolts(1.23, 18); bolts(3.50, 16); bolts(4.22, 12); hatch(.80, 60, 22, 'copper'); hatch(.80, 240, 22, 'copper'); hatch(3.68, 40, 20, 'iron'); hatch(3.68, 140, 20, 'iron')
    for x in (2.05, 2.60): lug(x, 'sea')
    for a, turn in ((0, True), (180, False)): label(2.32, a, '18 IN MK XII', 30, turn)
    for n, m in (('fin', 'fin'), ('blade', 'bronze'), ('bronze', 'bronze'), ('steel', 'steel'), ('dark', 'fin')): x, y, w, h = SMALL[n]; fill('rectangle', (x-6, y-6, x+w+6, y+h+6), m)
    x, y, w, h = SMALL['fin']; D['hi'].line([(x+w*.72)*K, (y-6)*K, (x+w*.72)*K, (y+h+6)*K], fill=35, width=3*K); D['col'].line([(x+w*.72)*K, (y-6)*K, (x+w*.72)*K, (y+h+6)*K], fill=(48, 50, 52), width=2*K)      # rudder hinge
    x, y, w, h = SMALL['blade']; D['hi'].line([(x-6)*K, (y+h*.5)*K, (x+w)*K, (y+h*.5)*K], fill=165, width=8*K)

if __name__ == '__main__':
    out = sys.argv[1]; paint(); save(out, TEX, False)
    for t in ('', '_NRM'): p = f'{out}/{TEX}{t}.png'; Image.open(p).crop((0, 0, W, H)).save(p)
    for t in ('_MASK', '_MET'): os.remove(f'{out}/{TEX}{t}.png')
