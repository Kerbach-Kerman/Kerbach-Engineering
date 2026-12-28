"""Paints the cowls of the five early nine-cylinder radials, kerbach_radial9.png (alpha = shine) with _NRM, _MASK and _MET, and writes KerbachEngineering_Recolor_Radial9.cfg.
Usage: python radial9_sheet.py OUTDIR   (GameData/KerbachEngineering/Parts). Places come from radial9_shapes.py; panel lines were measured off the side views named there.
Both sides share one half, so nothing here may have a left and a right."""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import radial9_shapes as rs
from turret_sheet import fill, seam, bolt, save, D, K, np
from PIL import Image
LINE = (118, 120, 124)
def pad(n, c, hi=128): x, y, w, h = rs.RECT[n]; fill('rectangle', (x-5, y-5, x+w+5, y+h+5), c, hi); return x, y, w, h
def dot(x, y, r=1.0): b = [(x-r)*K, (y-r)*K, (x+r)*K, (y+r)*K]; D['hi'].ellipse(b, fill=150); D['col'].ellipse(b, fill=(196, 198, 201))
def stud(x, y, r=3.4): b = [(x-r)*K, (y-r)*K, (x+r)*K, (y+r)*K]; D['col'].ellipse(b, fill=(200, 202, 205), outline=(120, 122, 126), width=K); D['hi'].ellipse(b, outline=70, width=2*K); D['col'].line([(x-r*.55)*K, y*K, (x+r*.55)*K, y*K], fill=(96, 98, 102), width=K)
def rivets(q, side=0, gap=9.):
    for a, b in zip(q, q[1:]):
        l = math.dist(a, b); n = max(1, round(l/gap)); dx, dy = (b[0]-a[0])/max(l, 1e-6), (b[1]-a[1])/max(l, 1e-6); [dot(a[0]+dx*l*(i+.5)/n-dy*side, a[1]+dy*l*(i+.5)/n+dx*side) for i in range(n)]
def rows(name):
    """Where the rings of a skin lie on the picture, as Skin.wrap in radial9.py lays them: (x, metres from the top of its place)."""
    e, kind = name.rsplit('_', 1); P = rs.ENGINES[e][kind]; d = [(P[0][0], 0)]
    for p, q in zip(P, P[1:]): d.append((q[0], d[-1][1]+max(abs(q[0]-p[0]), 0 if kind == 'skin' else .7*math.dist(p, q))))
    k = next((i for i in range(len(d)-1) if d[i+1][0] > d[i][0]), 0); return d[k:], max(r for _, r in P)
def at(name, x, a):
    """Place of a point: metres behind the tip, degrees down from the crown."""
    x0, y0, w, h = rs.RECT[name]
    if name == 'tail': return x0+.56*math.radians(a)*rs.PX, y0+x*rs.PX
    d, r = rows(name); return x0+r*math.radians(a)*rs.PX, y0+rs.lerp(d, x)[0]*rs.PX
def line(name, *pts, sides=()): q = [at(name, *p) for p in pts]; seam(*q, c=LINE); [rivets(q, s) for s in sides]
def ring(name, x, *sides): line(name, (x, 0), (x, 180), sides=sides)
def studs(name, X, A): [stud(*at(name, x, a)) for x in X for a in A]

if __name__ == '__main__':
    for e in rs.ENGINES:
        for k in ('_cowl', '_skin'): pad(e+k, 'paint')
    # Jupiter: nose ring; skin with a seam behind every cylinder
    c, s = 'jupiter7_cowl', 'jupiter7_skin'; ring(c, .60, 5); studs(c, (.55,), range(10, 180, 20)); ring(s, 1.02, 5, -5); ring(s, 1.505, -5)
    for a in (20, 60, 100, 140): line(s, (.64, a), (1.02, a))
    for a in (32, 90, 129): line(s, (1.02, a), (1.53, a), sides=(5,))
    studs(s, (1.10, 1.25, 1.40), (36, 86, 94, 125))
    # Wasp: ring of three pieces; access panels with louvres behind it
    c, s = 'r1340_cowl', 'r1340_skin'; ring(c, .32, 5); ring(c, .655, -5); [line(c, (.32, a), (.655, a), sides=(5, -5)) for a in (60, 180)]; ring(s, .755, 5); ring(s, 1.335, -5)
    for a in (22, 52, 110, 150): line(s, (.755, a), (1.36, a)); studs(s, (.82, .98, 1.14, 1.28), (a-3, a+3))
    for a0, a1 in ((60, 80), (90, 104)):
        for i in range(11): x = .80+.035*i; q = [at(s, x, a0), at(s, x, a1), at(s, x+.012, a1), at(s, x+.012, a0)]; fill('polygon', q, 'dark', 80)
    # M-62: strap, panels between the exhausts
    c, s = 'm62_cowl', 'm62_skin'; ring(c, .50, 5); ring(c, .67, 5, -5); ring(c, .71, 5); ring(c, 1.34, -5); ring(s, 1.42); ring(s, 1.53, -5)
    for a in (48, 106, 156): line(c, (.71, a), (1.37, a), sides=(5, -5)); studs(c, (.80, .95, 1.10, 1.25), (a-3.2, a+3.2))
    # BMW 132: nose ring, three long panels
    c, s = 'bmw132_cowl', 'bmw132_skin'; ring(c, .43, 5); ring(c, .475, 5); ring(c, .92, 5, -5); ring(c, 1.20, -5); ring(s, 1.635, -5)
    for a in (0, 62, 118, 180): line(c, (.475, a), (1.23, a), sides=(5,)); studs(c, (.98, 1.08, 1.17), (a+4, a-4))
    for a in (40, 90, 140): line(s, (1.26, a), (1.66, a), sides=(5,))
    for a in range(48, 86, 9): q = [at(s, 1.38, a), at(s, 1.38, a+3), at(s, 1.60, a+3), at(s, 1.60, a)]; fill('polygon', q, 'dark', 80)
    # Mercury: joint with the collector, gills
    c, s = 'mercury_cowl', 'mercury_skin'; ring(c, .665, 5); ring(c, .99, 5, -5); ring(s, 1.27, 5); ring(s, 1.595, -5)
    for a in (0, 58, 122, 180): line(c, (.665, a), (.99, a), sides=(5,)); studs(c, (.70, .82, .94), (a+4, a-4))
    for a in range(10, 180, 10): line(c, (1.0, a), (1.11, a))
    for a in (32, 66, 96, 140): line(s, (1.27, a), (1.62, a), sides=(5,)); studs(s, (1.34, 1.52), (a+4,))
    pad('tail', 'paint'); [ring('tail', x, 5, -5) for x in (.50, 1.0, 1.45, 1.80)]; [line('tail', (.40, a), (1.45, a), sides=(5,)) for a in (25, 90, 145)]; line('tail', (.62, 40), (.62, 72), (.88, 72), (.88, 40), (.62, 40)); studs('tail', (.64, .75, .86), (43, 69))
    x0, y0, w, h = pad('end', 'metal', 140)
    for q in range(-3, 4): X = x0+w/2+q*60; seam((X, y0), (X, y0+h)); [bolt(X+8, y0+6+i*17, 1.8, 'iron') for i in range(28)]
    for n in rs.SWATCH_M: pad(n, {'steel': 'metal', 'black': 'dark'}.get(n, n))
    save(sys.argv[1], 'kerbach_radial9', False)

    T = f'{sys.argv[1]}/kerbach_radial9'; G = 'KerbachEngineering/Parts/'; a = np.asarray(Image.open(T+'.png').resize((1024, 1024), Image.BOX), 'f4')/255; mask = np.asarray(Image.open(T+'_MASK.png').convert('RGB'), 'f4')/255; met = np.asarray(Image.open(T+'_MET.png'), 'f4')[..., 0]/255
    mean = lambda v: ','.join(f'{float((v*mask[..., i]).sum()/max(1e-6, mask[..., i].sum())):.3f}' for i in range(3))
    t = open(os.path.dirname(os.path.abspath(__file__))+'/../GameData/KerbachEngineering/KerbachEngineering_Recolor_A74.cfg').read()      # the A.74's file with this picture's names and figures
    own = [mean(a[..., :3]@np.array((.299, .587, .114), 'f4')), mean(met), mean(a[..., 3])]; i = t.rindex('\tMATERIAL'); tail = t[i:]
    for n, v in zip(('_DiffuseNorm', '_MetalNorm', '_SmoothnessNorm'), own): j = tail.index(n+','); tail = tail[:j]+n+','+v+tail[tail.index('\n', j):]
    t = (t[:i]+tail).replace('Fiat A.74, whose cowls have', 'five early nine-cylinder radials (Jupiter VII, R-1340, M-62, BMW 132, Mercury), whose cowls have').replace('a74_cowl_sheet.py', 'radial9_sheet.py').replace('@PART[kerbach_a74]', '@PART['+'|'.join('kerbach_'+e for e in rs.ENGINES)+']').replace('kerbach_a74_cowl', 'kerbach_radial9').replace('Kerbach_A74', 'Kerbach_Radial9')
    assert 'a74' not in t.lower(), t; open(f'{sys.argv[1]}/../KerbachEngineering_Recolor_Radial9.cfg', 'w').write(t)
