"""Paints the picture of the dome turrets, kerbach_domes.png (alpha = shine), with its _NRM, _MASK and _MET. Usage: python dome_sheet.py OUTDIR
What goes where comes from the DOMES table in dome_turrets.py; brushes come from turret_sheet.py."""
from turret_sheet import *
from dome_turrets import DOMES, RECT_D, panes, slots
def pad(n, m): x, y, w, h = RECT_D[n]; fill('rectangle', (x-6, y-6, x+w+6, y+h+6), m); return x, y, w, h
def slot(pts):
    """Dark opening in a steel rim."""
    q = [(x*K, y*K) for x, y in pts]
    for n, c, w in (('col', COLOR['metal'], 18), ('hi', 170, 18), ('gl', 120, 18), ('col', (112, 114, 118), 6)): D[n].line(q+q[:2], fill=c, width=w*K, joint='curve')
    fill('polygon', pts, 'dark', 50)
def paint_domes():
    for id, k in DOMES.items():
        x0, y0, w, h = pad(id+'_wall', 'paint'); X = lambda t: x0+w*(t+180)/360; Y = lambda v: y0+h*v; low = max(p[3] for p in panes(k))
        fill('rectangle', (x0-6, y0-6, x0+w+6, Y(low)+12), 'metal', 140); seam((x0-6, Y(low)+12), (x0+w+6, Y(low)+12)); [bolt(x, Y(.96), 2.4, 'paint') for x, _ in between((x0, 0), (x0+w, 0), 26)]
        cover = sorted((a, b) for a, b, c, d in panes(k)); edge = -180                                                                       # stretches without windows are painted sheet
        for a, b in cover+[(180, 180)]:
            if a-edge > 9: fill('rectangle', (X(edge)+10 if edge > -180 else x0-6, y0-6, X(a)-10 if a < 180 else x0+w+6, Y(low)+12), 'paint', 145)
            edge = max(edge, b)
        for t in (-179, 179): seam((X(t), Y(.03)), (X(t), y0+h))
        for a, b, c, d in panes(k): pane([(X(a), Y(c)), (X(b), Y(c)), (X(b), Y(d)), (X(a), Y(d))], 20, 5)
        x1, y1, w1, h1 = pad(id+'_roof', 'metal'); cx, cy, r = x1+w1/2, y1+h1/2, w1/2; rad = k.prof[0][1]                                      # roof seen from above, ahead at the top
        ring = lambda f, n=60: [(cx+f*r*np.cos(a), cy+f*r*np.sin(a)) for a in np.linspace(0, 2*np.pi, n, False)]
        if k.cap == 'glass':
            glass(ring(.84)); [fill('rectangle', b, 'metal', 165) for b in ((cx-5, cy-r, cx+5, cy+r), (cx-r, cy-5, cx+r, cy+5))]
        else: fill('polygon', ring(.88), 'paint', 150); fill('polygon', ring(.30), 'paint', 175)
        for q in ring(.93, 24): bolt(*q, 2.6)
        for wall, roof in slots(k):
            slot([(X(a), Y(v)) for a, v in wall])
            if roof: slot([(cx+x/rad*r, cy-z/rad*r) for x, z in roof])
        for wall, roof in slots(k):                     # the rim must not close the opening where wall and roof meet
            if roof: a = [p[0] for p in wall if p[1] == 0]; fill('rectangle', (X(min(a)), y0-6, X(max(a)), y0+10), 'dark', 50); x_ = [cx+x/rad*r for x, _ in roof]; z_ = [cy-z/rad*r for _, z in roof]; fill('rectangle', (min(x_), min(z_)-8, max(x_), min(z_)+12), 'dark', 50)
    x0, y0, w, h = pad('collar', 'paint'); fill('rectangle', (x0-6, y0-6, x0+w+6, y0+9), 'metal', 150); [bolt(x0+w*(i+.5)/25, y0+24, 3, 'paint') for i in range(25)]; [seam((x0+w*i/5, y0+12), (x0+w*i/5, y0+h+6)) for i in (0, 5)]
    pad('dark', 'dark'); pad('metal', 'metal')

if __name__ == '__main__': paint_domes(); save(sys.argv[1], 'kerbach_domes', False)
