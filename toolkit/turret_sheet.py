"""Paints the picture of the enclosed turrets, kerbach_turrets.png (alpha = shine), with its _NRM, _MASK and _MET. Usage: python turret_sheet.py OUTDIR
Places are in ball_turrets.RECT_T; brushes come from gun_sheet.py."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from gun_sheet import *
from ball_turrets import RECT_T, LAT, R, PANES
COLOR.update(metal=(158, 160, 162), glass=(38, 46, 55)); SHINE.update(metal=120, glass=235); METAL.update(metal=170); REGION.update(metal=(0, 255, 0))
def pad(n, m): x, y, w, h = RECT_T[n]; fill('rectangle', (x-6, y-6, x+w+6, y+h+6), m); return x, y, w, h
def seam(*p, c=(126, 128, 132)): q = [(x*K, y*K) for x, y in p]; D['hi'].line(q, fill=40, width=3*K, joint='curve'); D['col'].line(q, fill=c, width=2*K, joint='curve')
def between(p, q, step): n = max(1, round(np.hypot(q[0]-p[0], q[1]-p[1])/step)); return [(p[0]+(q[0]-p[0])*(i+.5)/n, p[1]+(q[1]-p[1])*(i+.5)/n) for i in range(n)]
def rivets(p, gap=9, r=1.25, c=(194, 196, 199)):
    """Fine rivets along a line, as on the cockpits."""
    d = np.r_[0, np.cumsum([np.hypot(b[0]-a[0], b[1]-a[1]) for a, b in zip(p, p[1:])])]; n = max(2, round(d[-1]/gap))
    for z in (np.arange(n)+.5)*d[-1]/n: x, y = (float(np.interp(z, d, [q[i] for q in p])) for i in (0, 1)); b = [(x-r)*K, (y-r)*K, (x+r)*K, (y+r)*K]; D['hi'].ellipse(b, fill=152); D['col'].ellipse(b, fill=c)
def line(p, c=(132, 134, 138)): q = [(x*K, y*K) for x, y in p]; D['hi'].line(q, fill=70, width=3, joint='curve'); D['col'].line(q, fill=c, width=3, joint='curve')
def frames(polys, wide, ink=(230, 231, 233), out=True):
    """A slightly brighter band round windows (shapely polygons in pixels), frames that touch run together."""
    from shapely.ops import unary_union
    u = unary_union(polys).buffer(wide*1.6).buffer(-wide*.6)
    for q in ([u] if u.geom_type == 'Polygon' else u.geoms): o = list(q.exterior.coords); fill('polygon', o, ink, 150); D['gl'].polygon([(x*K, y*K) for x, y in o], fill=54); D['mask'].polygon([(x*K, y*K) for x, y in o], fill=REGION['paint'] if out else (0, 0, 0)); line(o, (132, 134, 138) if out else tuple(int(c*.72) for c in LINING))
    for p in polys: rivets(list(p.buffer(wide*.45).exterior.coords), 10, 1.25, (194, 196, 199) if out else tuple(int(c*.72) for c in LINING))
LINING = (140, 152, 108); LIT, LOW = tuple(int(c*1.16) for c in LINING), tuple(int(c*.72) for c in LINING)

def paint_turrets():
    from shapely.geometry import Polygon
    lat = np.degrees(LAT); disc = ((.50, .42), (.68, .36), (.68, .06), (.50, .06))
    for name, skin in (('sperry_ball', True), ('ball_in', False)):
        x0, y0, w, h = pad(name, 'paint' if skin else LINING); U = lambda deg: x0+w*(deg+180)/360; Vv = lambda a: y0+h*(.5+a/lat/2)      # degrees round the ball (0 ahead, 90 away from the aircraft), degrees sideways
        win = [Polygon([(U(t0), Vv(q*a0)), (U(t1), Vv(q*a0)), (U(t1), Vv(q*a1)), (U(t0), Vv(q*(a1-k)))]).buffer(-7).buffer(7) for t0, t1, a0, a1, k in PANES for q in (1, -1)]
        if not skin:
            for t in range(-165, 180, 30): line([(U(t), y0), (U(t), y0+h)], LOW)
            for a in (-33, 33): line([(x0, Vv(a)), (x0+w, Vv(a))], LOW); rivets([(x0, Vv(a)+5), (x0+w, Vv(a)+5)], 13, 1.4, LOW)
            frames(win, 9, LIT, False); continue
        for a in (-33, 33): line([(x0, Vv(a)), (x0+w, Vv(a))]); rivets([(x0, Vv(a)+np.sign(a)*5), (x0+w, Vv(a)+np.sign(a)*5)]); rivets([(x0, y0+h/2+np.sign(a)*(h/2-5)), (x0+w, y0+h/2+np.sign(a)*(h/2-5))])
        for t in (-150, -90, -38, 143): line([(U(t), y0), (U(t), y0+h)]); [rivets([(U(t)+q, y0), (U(t)+q, y0+h)]) for q in (-5, 5)]
        frames(win, 10)
        D['hi'].rounded_rectangle([U(147)*K, Vv(-28)*K, (x0+w+6)*K, Vv(28)*K], 10*K, outline=60, width=3); D['col'].rounded_rectangle([U(147)*K, Vv(-28)*K, (x0+w+6)*K, Vv(28)*K], 10*K, outline=(122, 124, 128), width=3)      # entry door at the back, with handle and hinges
        line([(x0-4, Vv(-28)), (U(-156), Vv(-28)), (U(-156), Vv(28)), (x0-4, Vv(28))]); fill('rounded_rectangle', (U(155)-3, Vv(-6), U(155)+3, Vv(6)), 'iron', 180, 3); [fill('rectangle', (U(-158), Vv(a)-6, U(-153), Vv(a)+6), 'metal', 170) for a in (-20, 20)]
        for q in (1, -1): D['col'].rounded_rectangle([U(-78)*K, (Vv(q*16)-22)*K, U(-50)*K, (Vv(q*16)+22)*K], 8*K, outline=(132, 134, 138), width=3); D['hi'].rounded_rectangle([U(-78)*K, (Vv(q*16)-22)*K, U(-50)*K, (Vv(q*16)+22)*K], 8*K, outline=70, width=3)
    for name, skin in (('sperry_disc', True), ('disc_in', False)):
        x0, y0, w, h = pad(name, 'paint' if skin else LINING); cx, cy, r = x0+w/2, y0+h/2, w/2; ring = lambda f: [(cx+f*r*np.cos(a), cy+f*r*np.sin(a)) for a in np.linspace(0, 2*np.pi, 61)]; ink, dot = ((132, 134, 138), (194, 196, 199)) if skin else (LOW, LOW)
        line(ring(.88), ink); [rivets(ring(f), 9, 1.25, dot) for f in (.94, .85)]
        if skin: line([(cx-r*.82, cy-r*.32), (cx+r*.34, cy-r*.81)]); line([(cx-r*.88, cy+r*.35), (cx+r*.80, cy+r*.35)]); rivets([(cx-r*.84, cy+r*.38), (cx+r*.78, cy+r*.38)])
        else: [line([(cx+r*.2*np.cos(a), cy+r*.2*np.sin(a)), (cx+r*.88*np.cos(a), cy+r*.88*np.sin(a))], LOW) for a in np.arange(8)*np.pi/4]
        frames([Polygon([(cx+r*x, cy-r*y) for x, y in disc]).buffer(-4).buffer(4)], 8, (230, 231, 233) if skin else LIT, skin)
    x0, y0, w, h = pad('window', 'metal'); cx, cy, r = x0+w/2, y0+h/2, w/2; rivets([(cx+.89*r*np.cos(a), cy+.89*r*np.sin(a)) for a in np.linspace(0, 2*np.pi, 61)], 14, 1.7, (108, 110, 113))      # frame of the round window
    x0, y0, w, h = pad('bracket', 'metal'); cx, cy = x0+w/2, y0+h*.135/.33; k = w/.36                                         # yoke: raised rim, hub with bolts, dark openings
    for a, b, c, d in ((-.105, .035, -.055, .150), (.055, .035, .105, .150), (-.030, .105, .030, .160)): fill('rounded_rectangle', (cx+a*k, cy+b*h/.33, cx+c*k, cy+d*h/.33), 'dark', 60, 8)
    f = h/.33/k; fill('ellipse', (cx-.085*k, cy-.085*k*f, cx+.085*k, cy+.085*k*f), 'metal', 185); D['col'].ellipse([(cx-.085*k)*K, (cy-.085*k*f)*K, (cx+.085*k)*K, (cy+.085*k*f)*K], outline=(96, 98, 101), width=3*K)
    for i in range(8): t = 2*np.pi*(i+.5)/8; bolt(cx+.062*k*np.cos(t), cy+.062*k*f*np.sin(t), 3.6)
    fill('ellipse', (cx-.022*k, cy-.022*k*f, cx+.022*k, cy+.022*k*f), 'iron', 200)
    x0, y0, w, h = pad('collar', 'paint'); fill('rectangle', (x0-6, y0-6, x0+w+6, y0+9), 'metal', 150)
    rivets([(x0, y0+17), (x0+w, y0+17)]); rivets([(x0, y0+h-9), (x0+w, y0+h-9)]); [line([(x0+w*i/6, y0+10), (x0+w*i/6, y0+h+6)]) for i in (0, 3, 6)]
    x0, y0, w, h = pad('cheek', 'paint'); fill('rectangle', (x0-6, y0-6, x0+44, y0+h+6), 'metal', 160); [bolt(x0+w-34, y0+h*(i+.5)/8, 2.4, 'paint') for i in range(8)]
    pad('trim', 'metal'); pad('t_metal', 'metal'); pad('dark', 'dark'); x0, y0, w, h = pad('metal', 'metal')

if __name__ == '__main__': paint_turrets(); save(sys.argv[1], 'kerbach_turrets', False); turret_shells(sys.argv[1])
