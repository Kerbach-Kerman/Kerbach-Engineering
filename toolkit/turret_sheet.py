"""Paints the picture of the enclosed turrets, kerbach_turrets.png (alpha = shine), with its _NRM, _MASK and _MET. Usage: python turret_sheet.py OUTDIR
Places are in ball_turrets.RECT_T; brushes come from gun_sheet.py."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from gun_sheet import *
from ball_turrets import RECT_T, LAT, R
COLOR.update(metal=(158, 160, 162), glass=(38, 46, 55)); SHINE.update(metal=120, glass=235); METAL.update(metal=170); REGION.update(metal=(0, 255, 0))
def pad(n, m): x, y, w, h = RECT_T[n]; fill('rectangle', (x-6, y-6, x+w+6, y+h+6), m); return x, y, w, h
def seam(*p, c=(126, 128, 132)): q = [(x*K, y*K) for x, y in p]; D['hi'].line(q, fill=40, width=3*K, joint='curve'); D['col'].line(q, fill=c, width=2*K, joint='curve')
def between(p, q, step): n = max(1, round(np.hypot(q[0]-p[0], q[1]-p[1])/step)); return [(p[0]+(q[0]-p[0])*(i+.5)/n, p[1]+(q[1]-p[1])*(i+.5)/n) for i in range(n)]
def glass(pts):
    """Dark pane with a painted reflection, clipped to its outline."""
    fill('polygon', pts, 'glass', 95); xs, ys = zip(*pts); x0, x1, y0, y1 = min(xs), max(xs), min(ys), max(ys); w, h = x1-x0, y1-y0
    clip = Image.new('L', IM['col'].size, 0); ImageDraw.Draw(clip).polygon([(x*K, y*K) for x, y in pts], fill=255); lay = IM['col'].copy(); d = ImageDraw.Draw(lay)
    for i in range(24): v = 1-i/24; d.rectangle([x0*K, (y0+h*i/24)*K, x1*K, (y0+h*(i+1)/24)*K+1], fill=tuple(int(a+b*v) for a, b in zip((26, 32, 39), (44, 52, 60))))
    for a, b, c in ((.12, .30, (112, 126, 138)), (.36, .43, (92, 105, 117))): d.polygon([((x0+w*u)*K, y*K) for u, y in ((a+.22, y0), (b+.22, y0), (b-.10, y1), (a-.10, y1))], fill=c)
    IM['col'].paste(lay, (0, 0), clip)
def pane(pts, bolts=17, edge=9):
    """Glass in a raised frame with a row of screws."""
    cx, cy = (sum(p[i] for p in pts)/len(pts) for i in (0, 1)); out = lambda d: [(x+np.sign(x-cx)*d, y+np.sign(y-cy)*d) for x, y in pts]; o = out(edge+5)
    shade(out(edge+7), 150, 'polygon'); shade(o, 255, 'polygon'); fill('polygon', o, 'metal', 165); worn(o, 'metal', 2)
    for p, q in zip(out(edge-2), out(edge-2)[1:]+out(edge-2)[:1]): [bolt(*z, 2.3, 'iron') for z in between(p, q, bolts)]
    glass(pts)

def paint_turrets():
    x0, y0, w, h = pad('sperry_ball', 'paint'); U = lambda deg: x0+w*(deg+180)/360; Vv = lambda a: y0+h*(.5+a/np.degrees(LAT)/2)      # degrees round the ball (0 ahead, 90 away from the aircraft), degrees sideways
    row = lambda a, t0, t1, side=1: [bolt(x, y+side*8, 2.2, 'paint') for x, y in between((U(t0), Vv(a)), (U(t1), Vv(a)), 30)]
    for a in (-33, 33): seam((x0, Vv(a)), (x0+w, Vv(a))); row(a, -180, 180, 1 if a > 0 else -1)
    for t in (-150, -90, -38, 143): seam((U(t), y0), (U(t), y0+h)); [bolt(U(t)+q, y, 2.2, 'paint') for q in (-8, 8) for _, y in between((0, y0), (0, y0+h), 30)]
    for t0, t1, a0, a1 in ((33, 50, 5, 21), (61, 100, 4, 27), (109, 133, 4, 27)):      # the windows below the big one, two by two
        for q in (1, -1): k = 4 if t0 == 33 else 0; pane([(U(t0), Vv(q*a0)), (U(t1), Vv(q*a0)), (U(t1), Vv(q*a1)), (U(t0), Vv(q*(a1-k)))])
    for t0, t1, s in ((-180, -156, 1), (148, 180, 1)): fill('rectangle', (U(t0), Vv(-28), U(t1), Vv(28)), 'paint', 142)      # entry door at the back
    for t in (-172,): [fill('rectangle', (U(t)-9, Vv(a)-7, U(t)+9, Vv(a)+7), 'metal', 190) for a in (-24, 24)]
    [bolt(U(t), Vv(a), 5, 'steel') for t in (-168,) for a in (-12, 12)]
    fill('rounded_rectangle', (U(155)-6, Vv(-9), U(155)+6, Vv(9)), 'iron', 195, 5); D['hi'].rounded_rectangle([U(147)*K, Vv(-28)*K, (x0+w+6)*K, Vv(28)*K], 10*K, outline=40, width=3*K); D['col'].rounded_rectangle([U(147)*K, Vv(-28)*K, (x0+w+6)*K, Vv(28)*K], 10*K, outline=(112, 114, 118), width=2*K)      # handle and edge of the door
    for q in (1, -1): fill('rounded_rectangle', (U(-78), Vv(q*16)-26, U(-50), Vv(q*16)+26), 'paint', 150, 8); [bolt(U(t), Vv(q*16)+z, 2.4, 'steel') for t in (-75, -53) for z in (-18, 18)]
    x0, y0, w, h = pad('sperry_disc', 'metal'); cx, cy, r = x0+w/2, y0+h/2, w/2                                             # flat side
    fill('ellipse', (cx-r*.86, cy-r*.86, cx+r*.86, cy+r*.86), 'paint', 150); D['hi'].ellipse([(cx-r*.86)*K, (cy-r*.86)*K, (cx+r*.86)*K, (cy+r*.86)*K], outline=45, width=3*K); D['col'].ellipse([(cx-r*.86)*K, (cy-r*.86)*K, (cx+r*.86)*K, (cy+r*.86)*K], outline=(118, 120, 124), width=2*K)
    for i in range(36): t = 2*np.pi*i/36; bolt(cx+.925*r*np.cos(t), cy+.925*r*np.sin(t), 2.8)
    pane([(cx+r*.50, cy-r*.42), (cx+r*.68, cy-r*.36), (cx+r*.68, cy-r*.06), (cx+r*.50, cy-r*.06)], 14, 7)
    seam((cx-r*.80, cy-r*.28), (cx+r*.36, cy-r*.74)); [bolt(cx+r*a, cy+r*b, 3, 'steel') for a, b in ((-.5, .5), (.5, .5), (-.6, .1), (0, .7))]
    x0, y0, w, h = pad('window', 'metal'); cx, cy, r = x0+w/2, y0+h/2, w/2                                                   # frame from .78 to 1
    for i in range(20): t = 2*np.pi*(i+.5)/20; bolt(cx+.89*r*np.cos(t), cy+.89*r*np.sin(t), 3.2)
    glass([(cx+.79*r*np.cos(a), cy+.79*r*np.sin(a)) for a in np.linspace(0, 2*np.pi, 60, False)]); D['ao'].ellipse([(cx-.80*r)*K, (cy-.80*r)*K, (cx+.80*r)*K, (cy+.80*r)*K], outline=110, width=5*K)
    x0, y0, w, h = pad('bracket', 'metal'); cx, cy = x0+w/2, y0+h*.135/.33; k = w/.36                                         # yoke: raised rim, hub with bolts, dark openings
    for a, b, c, d in ((-.105, .035, -.055, .150), (.055, .035, .105, .150), (-.030, .105, .030, .160)): fill('rounded_rectangle', (cx+a*k, cy+b*h/.33, cx+c*k, cy+d*h/.33), 'dark', 60, 8)
    f = h/.33/k; fill('ellipse', (cx-.085*k, cy-.085*k*f, cx+.085*k, cy+.085*k*f), 'metal', 185); D['col'].ellipse([(cx-.085*k)*K, (cy-.085*k*f)*K, (cx+.085*k)*K, (cy+.085*k*f)*K], outline=(96, 98, 101), width=3*K)
    for i in range(8): t = 2*np.pi*(i+.5)/8; bolt(cx+.062*k*np.cos(t), cy+.062*k*f*np.sin(t), 3.6)
    fill('ellipse', (cx-.022*k, cy-.022*k*f, cx+.022*k, cy+.022*k*f), 'iron', 200)
    x0, y0, w, h = pad('collar', 'paint'); fill('rectangle', (x0-6, y0-6, x0+w+6, y0+9), 'metal', 150)
    for i in range(24): bolt(x0+w*(i+.5)/24, y0+24, 3, 'paint')
    for i in range(0, 6, 3): seam((x0+w*i/6, y0+12), (x0+w*i/6, y0+h+6))
    x0, y0, w, h = pad('cheek', 'paint'); fill('rectangle', (x0-6, y0-6, x0+44, y0+h+6), 'metal', 160); [bolt(x0+w-34, y0+h*(i+.5)/8, 2.4, 'paint') for i in range(8)]
    pad('t_metal', 'metal'); pad('dark', 'dark'); x0, y0, w, h = pad('metal', 'metal')

if __name__ == '__main__': paint_turrets(); save(sys.argv[1], 'kerbach_turrets', False)
