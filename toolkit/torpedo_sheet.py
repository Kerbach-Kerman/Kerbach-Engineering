"""Paints the torpedo's picture, kerbach_torpedo.png (alpha = shine) and its _NRM. Usage: python torpedo_sheet.py OUTDIR
Places are in torpedo.RECT; brushes come from gun_sheet.py. The hull is unrolled: nose on the left, one turn from top to bottom."""
import gun_sheet as gs
from gun_sheet import *
from torpedo import RECT, W, H, R, TAIL, SPLIT
COLOR.update(head=(112, 117, 108), after=(120, 123, 126), ring=(66, 69, 72), bronze=(158, 128, 76)); SHINE.update(head=46, after=70, ring=46, bronze=115)
X0, Y0, BW, BH = RECT['body']
px = lambda x: X0+BW*x/TAIL
py = lambda a: Y0+BH*(((a-SPLIT) % 360)/360)            # a = degrees, 90 = top
def around(n, off=.5): return [Y0+BH*(i+off)/n for i in range(n)]
def seam(x, w=2): D['hi'].line([px(x)*K, (Y0-8)*K, px(x)*K, (Y0+BH+8)*K], fill=40, width=(w+2)*K); D['col'].line([px(x)*K, (Y0-8)*K, px(x)*K, (Y0+BH+8)*K], fill=(58, 60, 62), width=w*K)
def slots(x):       # ring of deep bolt holes at a joint
    for y in around(18): D['hi'].rounded_rectangle([(px(x)-12)*K, (y-7)*K, (px(x)+12)*K, (y+7)*K], 6*K, fill=70); fill('rounded_rectangle', (px(x)-10, y-5, px(x)+10, y+5), 'hole', 50, 5); bolt(px(x)-3, y, 3.5, 'iron')
def plate(x, a, w, h, mat, bolts=4):
    cx, cy = px(x), py(a); shade((cx-w-2, cy-h-1, cx+w+3, cy+h+5), 125, 'rounded_rectangle'); shade((cx-w, cy-h, cx+w, cy+h), 255); fill('rounded_rectangle', (cx-w, cy-h, cx+w, cy+h), mat, 155, 5)
    for sx in (-1, 1):
        for sy in (-1, 1): bolt(cx+sx*(w-6), cy+sy*(h-6), 2.8, 'iron')
def hatch(x, a, r, mat, n=8):
    cx, cy = px(x), py(a); shade((cx-r-2, cy-r-1, cx+r+3, cy+r+4), 125, 'ellipse'); shade((cx-r, cy-r, cx+r, cy+r), 255, 'ellipse'); fill('ellipse', (cx-r, cy-r, cx+r, cy+r), mat, 155)
    for i in range(n): t = 2*np.pi*(i+.5)/n; bolt(cx+(r-6)*np.cos(t), cy+(r-6)*np.sin(t), 2.6, 'iron')
def label(x, a, words, size, turn, color=(226, 226, 220)):
    f = ImageFont.truetype(os.path.dirname(os.path.abspath(__file__))+'/SairaStencilOne-Regular.ttf', size*K); b = f.getbbox(words); m = Image.new('L', (b[2]+8, b[3]+8), 0); ImageDraw.Draw(m).text((4, 4), words, font=f, fill=235)
    m = m.rotate(180) if turn else m; IM['col'].paste(color, (int(px(x)*K-m.width/2), int(py(a)*K-m.height/2)), m)

def paint():
    y0, y1 = Y0-10, Y0+BH+10
    for a, b, mat in ((-.01, 1.37, 'head'), (1.37, 2.82, 'steel'), (2.82, TAIL+.02, 'after')): fill('rectangle', (px(a), y0, px(b), y1), mat)
    for x, side in ((1.37, 1), (2.82, -1)): seam(x, 3); slots(x+side*.035)
    for x in (1.90, 3.10, 3.42): seam(x)
    for y in around(24): bolt(px(1.33), y, 2.6, 'iron'); bolt(px(3.07), y, 2.4, 'iron')
    for y in around(12): bolt(px(3.45), y, 2.4, 'iron')
    hatch(.95, 270, 58, 'iron', 14)                     # exploder, in the belly
    hatch(3.26, 20, 24, 'iron'); hatch(3.26, 160, 24, 'iron'); plate(2.98, 60, 22, 15, 'steel'); plate(2.98, 120, 22, 15, 'steel')
    for x in (1.68, 2.32): plate(x, 90, 26, 34, 'iron'); fill('rounded_rectangle', (px(x)-7, py(90)-15, px(x)+7, py(90)+15), 'hole', 50, 4)      # where the bomb rack holds it
    for a in (45, 135): fill('rounded_rectangle', (px(2.62)-14, py(a)-8, px(2.62)+14, py(a)+8), 'hole', 50, 7)
    for a, turn in ((0, True), (180, False)): label(2.12, a, 'MK 13 MOD 6', 40, turn); label(.86, a, 'TORPEX', 34, turn)
    for n, m in (('ring', 'ring'), ('fin', 'after'), ('blade', 'bronze'), ('bronze', 'bronze'), ('steel', 'steel')): x, y, w, h = RECT[n]; fill('rectangle', (x-6, y-6, x+w+6, y+h+6), m)
    x, y, w, h = RECT['ring']; fill('rectangle', (x-6, y+h-10, x+w+6, y+h+6), 'ring', 170)
    for i in range(16): bolt(x+w*(i+.5)/16, y+h*.55, 2.8, 'iron')
    x, y, w, h = RECT['fin']; D['hi'].line([(x+w*.72)*K, (y-6)*K, (x+w*.72)*K, (y+h+6)*K], fill=35, width=3*K); D['col'].line([(x+w*.72)*K, (y-6)*K, (x+w*.72)*K, (y+h+6)*K], fill=(62, 64, 66), width=2*K)      # rudder hinge
    x, y, w, h = RECT['blade']; D['hi'].line([(x-6)*K, (y+h*.5)*K, (x+w)*K, (y+h*.5)*K], fill=165, width=8*K)

if __name__ == '__main__':
    out = sys.argv[1]; paint(); save(out, 'kerbach_torpedo', False)
    for t in ('', '_NRM'): p = f'{out}/kerbach_torpedo{t}.png'; Image.open(p).crop((0, 0, W, H)).save(p)
    for t in ('_MASK', '_MET'): os.remove(f'{out}/kerbach_torpedo{t}.png')
