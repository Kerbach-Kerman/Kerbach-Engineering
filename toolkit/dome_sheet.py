"""Paints the picture of the dome turrets, kerbach_domes.png (4096 x 2048, alpha = shine), with its _NRM, _MASK and _MET. Usage: python dome_sheet.py OUTDIR
What goes where comes from the DOMES table in dome_turrets.py; the style is the bombers' (big_cockpit_sheet.py): fine rivets, thin panel lines, a slightly brighter band round each window. Windows are real holes in the model."""
import gun_bands; gun_bands.SIZE = 4096                  # the brushes paint a square, of which the upper half is kept
import sys, turret_sheet as t, numpy as np
from turret_sheet import fill, seam, D, K
from dome_turrets import DOMES, RECT_D, CELL, INNER, Shell, slots, math
from glazing import parts, unary_union
GREEN = (140, 152, 108); LIT, LOW = tuple(int(c*1.16) for c in GREEN), tuple(int(c*.72) for c in GREEN)
def pad(n, m, e=4): x, y, w, h = RECT_D[n]; fill('rectangle', (x-e, y-e, x+w+e, y+h+e), m); return x, y, w, h
class Paint:
    """Paints in the chart's own metres. Far from the middle the chart is wider round the dome than the real skin, so a rivet is drawn wider there too."""
    def __init__(s, id, part): s.s = Shell(DOMES[id]); x, y, w, _ = RECT_D[id+part]; s.cx, s.cy, s.k = x+w/2, y+w/2, w*.98/2/s.s.S
    def at(s, p): return s.cx+p[0]*s.k, s.cy-p[1]*s.k
    def poly(s, p, m, h=128, gloss=None):
        for q in parts(p):
            o = [s.at(z) for z in q.exterior.coords]; fill('polygon', o, m, h)
            if gloss: D['gl'].polygon([(x*K, y*K) for x, y in o], fill=gloss); D['mask'].polygon([(x*K, y*K) for x, y in o], fill=t.REGION['paint'])      # window frames take the paint, as on the cockpits
    def line(s, p, c=(132, 134, 138)): o = [(x*K, y*K) for x, y in map(s.at, p)]; D['hi'].line(o, fill=70, width=3, joint='curve'); D['col'].line(o, fill=c, width=3, joint='curve')
    def rivets(s, p, gap=.026, r=.0031, col=(194, 196, 199)):
        """Evenly spaced on the real skin along a line of the chart."""
        X = [s.s.at(*q) for q in p]; d = np.r_[0, np.cumsum([math.dist(a, b) for a, b in zip(X, X[1:])])]
        for z in np.linspace(0, d[-1], max(2, round(d[-1]/gap)), endpoint=False)+gap/2:
            if z > d[-1]: continue
            i = min(len(p)-2, max(0, int(np.searchsorted(d, z))-1)); f = (z-d[i])/max(1e-6, d[i+1]-d[i]); x, y = p[i][0]+(p[i+1][0]-p[i][0])*f, p[i][1]+(p[i+1][1]-p[i][1])*f; e = math.hypot(x, y); w = max(1, e/max(.02, s.s.rh(e)[0])); a = math.atan2(x, y)
            o = [s.at((x+r*(math.cos(b)*w*math.cos(a)+math.sin(b)*math.sin(a)), y+r*(-math.cos(b)*w*math.sin(a)+math.sin(b)*math.cos(a)))) for b in (2*math.pi*j/8 for j in range(8))]; o = [(u*K, v*K) for u, v in o]; D['hi'].polygon(o, fill=152); D['col'].polygon(o, fill=col)
    def ring(s, v, a=0, b=360): return [s.s.wall(a+(b-a)*i/90, v) for i in range(91)]
    def spoke(s, t, v0, v1): return [s.s.wall(t, v0+(v1-v0)*i/12) for i in range(13)]
def around(c, r): q = c.buffer(r).exterior; return list(q.coords)
def paint():
    for id, k in DOMES.items():
        cuts = Shell(k).cuts(); glass = [c for c, q in cuts if q == 'glass']; gap = [c for c, q in cuts if q == 'open']; low = max(p[3] for p in list(k.panes)+list(k.both)); wide = unary_union(glass)
        pad(id+'_out', 'paint'); P = Paint(id, '_out'); frame = wide.buffer(.040).buffer(-.016)      # frames that touch run together into one glazing
        P.poly(frame, (230, 231, 233), 150, 54); [P.line(q.exterior.coords) for q in parts(frame.simplify(.002))]
        for c in glass: P.rivets(around(c, .012), .030)
        for c in gap: P.poly(c.buffer(.024), 'metal', 150); P.line(around(c, .024)); P.rivets(around(c, .015), .030, col=(120, 122, 125))
        v = (low+1)/2+.02; P.rivets(P.ring(.965)); P.line(P.ring(low+(1-low)*.36)); P.rivets(P.ring(low+(1-low)*.36+.035))
        for t_ in (-150, -90, -30, 30, 90, 150): l = P.spoke(t_, low+(1-low)*.36, 1); P.line(l); [P.rivets(P.spoke(t_+d, low+(1-low)*.40, .96)) for d in (-2, 2)]
        for t0, t1 in ((166, 194),): l = [P.s.wall(t0, low+(1-low)*.50), P.s.wall(t0, .93), P.s.wall(t1, .93), P.s.wall(t1, low+(1-low)*.50)]; P.line(l+l[:1])      # way in at the back
        if k.cap != 'glass': r = P.s.stations[1]*.9; [(P.line(q), P.rivets(q)) for q in ([(f*r*math.sin(i*math.pi/30), f*r*math.cos(i*math.pi/30)) for i in range(61)] for f in (1, .42))]
        x, y, w, h = pad(id+'_in', GREEN); P = Paint(id, '_in')                                       # lining: darker sheet, light frames round the windows, ribs
        P.poly(unary_union([c.buffer(.026) for c in glass+gap]).buffer(.012).buffer(-.012), LIT, 190)
        for c in glass: P.rivets(around(c, .013), .032, .0036, LOW)
        for t_ in range(0, 360, 30): l = P.spoke(t_, low+.03, 1); P.line(l, LOW)
        P.line(P.ring(low+.05), LOW); P.rivets(P.ring(.95), .035, .0036, LOW)
    x, y, w, h = pad('collar', 'paint'); [t.seam((x+w*i/10, y), (x+w*i/10, y+h+4)) for i in (0, 5, 10)]; seam((x-4, y+h*.11), (x+w+4, y+h*.11))
    for i in range(120):
        for f in (.19, .90): D['hi'].ellipse([(x+w*(i+.5)/120-1.6)*K, (y+h*f-1.6)*K, (x+w*(i+.5)/120+1.6)*K, (y+h*f+1.6)*K], fill=152); D['col'].ellipse([(x+w*(i+.5)/120-1.6)*K, (y+h*f-1.6)*K, (x+w*(i+.5)/120+1.6)*K, (y+h*f+1.6)*K], fill=(194, 196, 199))
    for n, m in (('plain', 'paint'), ('metal', 'metal'), ('dark', 'dark'), ('trim', 'metal'), ('deck', LOW)): pad(n, m, 6)
if __name__ == '__main__':
    from PIL import Image
    paint(); t.save(sys.argv[1], 'kerbach_domes', False)
    for n in ('', '_NRM', '_MASK', '_MET'): f = f'{sys.argv[1]}/kerbach_domes{n}.png'; i = Image.open(f); i.crop((0, 0, i.width, i.height//2)).save(f)
    t.turret_shells(sys.argv[1])
