"""Two rockets in launchers that stay on the wing, for Kerbals of Iron: the American 4.5-inch M8 in its M10 three-tube launcher and the Soviet S-5 in its ORO-57K pod of eight.
Usage: python koi_rockets.py OUT/Parts [id]   paints kerbach_rockets_koi.png and writes <id>.mu, <id>_flight.mu and <id>.cfg like rockets2.py, whose rocket() and config() it uses.
Difference from rockets2.py: the launcher is an object called Pod under the root, so it stays when the rockets are gone, as the real ones did.
Launcher coordinates: p = metres behind the muzzles, side, up from the launcher's centre line. The part's origin is ORIGIN metres behind the muzzles, on that line.
Sources: M8 and M10: Wikipedia (33 in, 4.5 in, 38 lb, 4.3 lb of TNT, 865 ft/s, 1 in of armor, two launchers 196 lb), mapsairmuseum.org (photos, 1/4 inch plastic tubes; its "1-foot tubes" is a slip for 10 feet).
S-5 and ORO-57K: Wikipedia (0.915 m, 3.99 kg, 1.1 s of burning, 3.5 mrad; pod 1,447 x 220 mm, 33 kg) and the drawing of the ORO-57K of 1954 in a Russian book on unguided rockets on ukr.bulletpicker.com (S-5M 480 m/s, fins 232 mm across)."""
import subprocess, re, sys, math
import rockets2 as B
from rockets2 import *
from koi_rocket_sheet import RECT, LEN, W, H
B.RECT, B.LEN, B.W, B.H = RECT, LEN, W, H; SHEET = 'kerbach_rockets_koi'
RING = [(0, 0)]+[(.068*math.sin(2*math.pi*k/7), .068*math.cos(2*math.pi*k/7)) for k in (0, 3, 6, 2, 5, 1, 4)]     # one tube in the middle, seven round it; rocket_1, the middle one, leaves last and neighbours never leave one after the other
TRIO = [(0, .0757), (-.0655, -.0378), (.0655, -.0378)]
B.ROCKETS = ROCKETS = dict(
    m8=dict(profile=[(0, .010), (.012, .022), (.058, .037), (.110, .050), (.160, .0565), (.700, .0565), (.742, .034), (.838, .034)], seg=12, fins=(.790, .815, .832, .146, .030, 6, 30), top=.235, dry=.0445, puff=1.,
        title='4.5-inch M8 Rocket Launcher', short='4.5-inch M8', id='KerbachM8', res='M8Rocket', count=3, rpm=120, kg=17.2, cal=114, speed=264, burn=.3, tnt=1.95, armor=25, dev=.25, air=False, flak=False, cost=220, entry=800, rng=1500,
        places=TRIO, nose=2.19, origin=1.60, keep=.838, tags='m8 m10 4.5inch 114mm rocket unguided american usa p47 p51 p38 p40 thunderbolt launcher tubes bazooka ww2 weapon ground attack kerbach',
        text='Three long plastic tubes under the wing of a Thunderbolt or Mustang, each with one rocket. The first rocket the American fighters had, and not an accurate one, so get close. The launcher stays on the wing when the rockets are gone.'),
    s5=dict(profile=[(0, .003), (.045, .012), (.075, .017), (.195, .0275), (.840, .0275), (.846, .013), (.915, .013)], seg=8, fins=(.892, .892, .910, .116, .010, 8, 22.5), top=.197, dry=.033, puff=.45,
        title='S-5 Rocket Pod ORO-57K', short='S-5', id='KerbachS5', res='S5Rocket', count=8, rpm=600, kg=3.99, cal=55, speed=480, burn=1.1, tnt=.285, armor=10, dev=.20, air=True, flak=False, cost=420, entry=1600, rng=2000,
        places=RING, nose=.012, origin=.55, keep=.195, tags='s5 s-5 ars57 oro57 oro-57k 57mm 55mm rocket pod unguided soviet russian ussr mig15 mig17 mig19 mig21 salvo postwar cold war weapon air interceptor ground attack kerbach',
        text='The Soviet Union\'s first jet age rocket, worked out from the German R4M and meant for bombers before it was turned on ground targets. Eight in a pod, gone in under a second. Eight fins flip open on each rocket after launch. The pod stays on the wing.'))
class Pod(R2):
    def __init__(s, n): super().__init__(n); o = s.d['origin']; s.P = lambda p, side, up: V((side, o-p, up))
    def turn(s, tex, pts, seg, at=(0, 0), sign=1, u=None, clip=None):
        """Surface of revolution round (side, up) = at, wrapped once round the picture. sign = -1: seen from inside."""
        p0, p1 = u or (pts[0][0], pts[-1][0])
        for (a, ra), (b, rb) in zip(pts, pts[1:]):
            for j in range(seg):
                q = [(p, r, k) for p, r, k in ((a, ra, j), (b, rb, j), (b, rb, j+1), (a, ra, j+1))]; m = c_(j+.5, seg)
                s.face([s.P(p, at[0]+r*c_(k, seg)[0], at[1]+r*c_(k, seg)[1]) for p, r, k in q], [B.uv(tex, (p-p0)/(p1-p0), 1-k/seg) for p, r, k in q], V((m[0]*(b-a), rb-ra, m[1]*(b-a)))*sign)
    def disc(s, tex, p, r, seg, at=(0, 0), front=True): s.face([s.P(p, at[0]+r*c_(j, seg)[0], at[1]+r*c_(j, seg)[1]) for j in range(seg)], [B.uv(tex, .5+.49*c_(j, seg)[0], .5-.49*c_(j, seg)[1]) for j in range(seg)], (0, 1 if front else -1, 0))
    def rim(s, p, ri, ro, seg, at, front=True):
        for j in range(seg): a, b = c_(j, seg), c_(j+1, seg); s.face([s.P(p, at[0]+r*k[0], at[1]+r*k[1]) for r, k in ((ri, a), (ro, a), (ro, b), (ri, b))], [B.uv('steel', *k) for k in ((0, 0), (0, 1), (1, 1), (1, 0))], (0, 1 if front else -1, 0))
    def strap(s, p, w, r):                              # steel band round all three tubes
        pts = [(x+r*math.sin(math.radians(a)), z+r*math.cos(math.radians(a))) for (x, z), aa in ((TRIO[0], (-60, -20, 20, 60)), (TRIO[2], (60, 100, 140, 180)), (TRIO[1], (180, 220, 260, 300))) for a in aa]
        for (a, b), (c, d) in zip(pts, pts[1:]+pts[:1]):
            m = V((a+c, 0, b+d)); s.face([s.P(p, a, b), s.P(p+w, a, b), s.P(p+w, c, d), s.P(p, c, d)], [B.uv('strap', *k) for k in ((0, 0), (0, 1), (1, 1), (1, 0))], m)
            for q, y in ((p, 1), (p+w, -1)): s.face([s.P(q, a, b), s.P(q, c, d), s.P(q, c*.975, d*.975), s.P(q, a*.975, b*.975)], [B.uv('strap', .5, .5)]*4, (0, y, 0))
    def launcher(s):
        top = s.d['top']+.010                           # 1 cm into the wing, for curved skins
        if s.n == 's5':
            body = [(.025, .070), (.080, .110), (.970, .110), (1.150, .098), (1.270, .070), (1.447, .022)]; s.turn('pod', body, 14, u=(0, 1.447)); s.disc('dark', .025, .070, 14); s.disc('dark', 1.447, .022, 14, front=False)
            for at in RING: s.turn('tube', [(0, .0305), (.080, .0305)], 8, at); s.turn('bore', [(0, .0285), (.240, .0285)], 8, at, -1); s.rim(0, .0285, .0305, 8, at); s.disc('dark', .240, .0285, 8, at)
            s.box(.068, 1.040, -.033, .033, .098, .158, 'saddle', 'saddle_end'); q = [(1.040, .098), (1.153, .092), (1.120, .125), (1.040, .158)]       # saddle along the top with its sloping rear end
            for e in (1, -1): s.face([s.P(a, e*.033, z) for a, z in q], [B.uv('saddle_end', *k) for k in ((0, 1), (1, 1), (.8, .5), (0, 0))], (e, 0, 0))
            for (a, z), (b, w) in zip(q[1:], q[2:]): s.face([s.P(a, -.033, z), s.P(b, -.033, w), s.P(b, .033, w), s.P(a, .033, z)], [B.uv('saddle_end', *k) for k in ((0, 0), (1, 0), (1, 1), (0, 1))], (0, -.5, 1))
            s.box(.140, .165, -.010, .010, .150, top, 'steel', 'steel'); s.box(.285, .340, -.016, .016, .150, top, 'steel', 'steel'); s.box(.485, .515, -.010, .010, .150, top, 'steel', 'steel'); s.box(.800, .850, -.024, .024, .150, top, 'steel', 'steel')      # hooks and the plug, as in the drawing
        else:
            for at in TRIO: s.turn('tube', [(0, .0645), (3.048, .0645)], 12, at); s.turn('bore', [(0, .0585), (3.048, .0585)], 12, at, -1); s.rim(0, .0585, .0645, 12, at); s.rim(3.048, .0585, .0645, 12, at, False)
            for p in (.03, .95, 1.50, 2.10, 2.92): s.strap(p, .045, .067)
            s.box(.90, 2.20, -.014, .014, .138, .160, 'steel', 'steel')                          # slide bar, front hanger with its two arms, rear hanger with its sway brace
            for p, w in ((1.15, .020), (2.05, .020)): s.box(p-.03, p+.03, -w, w, .150, top, 'steel', 'steel'); s.box(p-.05, p+.05, -.075, .075, top-.018, top, 'steel', 'steel')
            for e in (1, -1): s.strut((1.15, e*.070, top-.014), (.975, e*.112, .010), .008, 'steel'); s.strut((2.05, e*.070, top-.014), (2.12, e*.066, .090), .008, 'steel')
        return s
class Seen(R2):
    """Only as much of a rocket as can be seen in its tube: the profile up to keep, without the end if that lies further back."""
    def rocket(s, open_fins):
        d = s.d; s.d = dict(d, profile=[k for k in d['profile'] if k[0] <= d['keep']]); super().rocket(open_fins); s.d = d
        if d['keep'] < s.L: k = len(s.f.pop()); del s.v[-k:], s.uv[-k:]
        return s
def paint(): m = material(); m.name = SHEET; m.mumatprop.texture.properties[0].tex = SHEET; return m
def build(which, out):
    n = which.removesuffix('_flight'); d = ROCKETS[n]; L = LEN[n]; root, _ = start(which); mat = paint()
    if which == n:
        rack = empty('rockets', parent=root); base = empty('Hulls', parent=root); q = Pod(n); p = q.launcher().obj('Pod', mat, root); tri = len(p.data.polygons)
        for i, (side, up) in enumerate(d['places']):
            r = Seen(n); o = r.rocket(False).obj(f'rocket_{i+1}', mat, rack); o.location = (side, d['origin']-d['nose']-L/2, up); tri += len(o.data.polygons)
        print(n, 'triangles', tri)
        if n == 's5': hull(base, 'PodHull', [q.P(p, r*c_(j, 8)[0], r*c_(j, 8)[1]) for p, r in ((0, .1), (.08, .11), (.97, .11), (1.27, .07), (1.447, .022)) for j in range(8)], L); hull(base, 'PostHull1', [q.P(p, e*.033, z) for p in (.068, 1.12) for e in (1, -1) for z in (.09, d['top'])], L)
        else:
            hull(base, 'PodHull', [q.P(p, x+.0645*c_(j, 8)[0], z+.0645*c_(j, 8)[1]) for p in (0, 3.048) for x, z in TRIO for j in range(8)], L)
            for i, p in enumerate((1.15, 2.05)): hull(base, f'PostHull{i+1}', [q.P(p+a, e*.07, z) for a in (-.05, .05) for e in (1, -1) for z in (.13, d['top'])], L)
        save(root, f'{out}/{n}.mu')
    else:
        r = R2(n); r.rocket(True).obj('Rocket', mat, root); empty('Flame', r.P(L+.05*d['puff'], 0, 0), parent=root); empty('Smoke', r.P(L+1.0*d['puff'], 0, 0), parent=root); save(root, f'{out}/{which}.mu'); exhaust(f'{out}/{which}.mu', d['puff'])
if __name__ == '__main__':                              # each model gets its own run, see rockets.py
    if len(sys.argv) > 3: build(sys.argv[2], sys.argv[1])
    else:
        import koi_rocket_sheet; koi_rocket_sheet.main(sys.argv[1])
        for n in sys.argv[2:] or ROCKETS:
            [subprocess.run([sys.executable, __file__, sys.argv[1], w, 'one'], check=True) for w in (n, n+'_flight')]; B.config(n, sys.argv[1]); p = f'{sys.argv[1]}/{n}.cfg'; t = open(p).read().replace('toolkit/rockets2.py', 'toolkit/koi_rockets.py').replace('see rockets2.py', 'see koi_rockets.py'); open(p, 'w').write(t)
