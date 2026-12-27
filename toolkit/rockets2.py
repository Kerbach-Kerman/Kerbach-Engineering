"""Four more air-launched rockets for BDArmory: RP-3 (British), RS-132 (Soviet), R4M rack of twelve and Wfr. Gr. 21 tube (German).
Usage: python rockets2.py OUT/Parts [id]   writes <id>.mu (mount plus rockets, the part), <id>_flight.mu (what BDArmory launches) and <id>.cfg.
How BDArmory fires them is at the top of rockets.py. The mount is a child of rocket_1, the LAST rocket to leave (BDArmory fires from the highest number down), so nothing visible stays behind.
Coordinates as in rockets.py: x = metres behind the nose, side, up from the rocket's centre line. All figures are in ROCKETS below."""
import subprocess
from rockets import *
from strategy_tags import tagged
from rocket2_sheet import RECT, W, H, LEN
uv = lambda n, u, v: ((RECT[n][0]+u*RECT[n][2])/W, 1-(RECT[n][1]+v*RECT[n][3])/H)
c_ = lambda j, seg: (math.sin(2*math.pi*j/seg), math.cos(2*math.pi*j/seg))      # j = 0 on top, then towards +side
# profile = (x, radius) from nose to tail; fins = (front at the root, front at the tip, back, half span, root radius, how many, first angle); top = up to the wing's skin
ROCKETS = dict(
    rp3=dict(profile=[(0, 0), (.035, .022), (.100, .054), (.190, .072), (.260, .076), (.500, .076), (.553, .0413), (1.880, .0413)], seg=12, fins=(1.735, 1.735, 1.865, .168, .038, 4, 45), top=.215, dry=.008, puff=1.,
        title='RP-3 60 lb Rocket', short='RP-3', id='KerbachRP3', res='RP3Rocket', count=1, rpm=120, kg=44.6, cal=152, speed=230, burn=1.6, tnt=6.35, armor=60, dev=.07, air=False, flak=False, cost=140, entry=700, rng=2000,
        tags='rp3 rp-3 60lb 3inch rocket unguided british raf typhoon tempest beaufighter ww2 weapon ground attack kerbach',
        text='The "sixty pounder" that British Typhoons, Beaufighters and Swordfish fired at tanks, trains and ships. It hangs under a launching rail, which disappears when it leaves. Four under each wing was the usual load. Hold the trigger and they leave one after the other.'),
    rs132=dict(profile=[(0, 0), (.004, .014), (.050, .024), (.120, .047), (.220, .063), (.300, .066), (.640, .066), (.700, .050), (.845, .046)], seg=12, fins=(.600, .690, .835, .150, .044, 4, 45), top=.185, dry=.006, puff=1.,
        title='RS-132 Rocket', short='RS-132', id='KerbachRS132', res='RS132Rocket', count=1, rpm=120, kg=23.0, cal=132, speed=350, burn=.8, tnt=1.9, armor=30, dev=.12, air=False, flak=False, cost=90, entry=600, rng=2000,
        tags='rs132 rs-132 132mm rocket unguided soviet russian il2 sturmovik ww2 weapon ground attack kerbach',
        text='The larger of the two rockets that Soviet Il-2 ground attack aircraft fired from rails under the wings, and the ancestor of the Katyusha. Not very accurate, so bring several. The rail disappears when the rocket leaves.'),
    r4m=dict(profile=[(0, 0), (.045, .013), (.130, .0275), (.690, .0275), (.715, .019), (.812, .019)], seg=8, fins=(.735, .735, .757, .121, .016, 8, 22.5), top=.085, dry=.020, puff=.45,
        title='R4M Orkan Rack', short='R4M', id='KerbachR4M', res='R4MRocket', count=12, rpm=850, kg=3.85, cal=55, speed=525, burn=.8, tnt=.65, armor=8, dev=.20, air=True, flak=False, cost=400, entry=1200, rng=1500,
        tags='r4m orkan hurricane 55mm rocket unguided german me262 fw190 rack salvo ww2 weapon air interceptor kerbach',
        text='Twelve small rockets under a wooden rack, as the Me 262 carried under each wing against bombers. Hold the trigger and all twelve are gone in under a second. Eight fins flip open on each rocket after launch. The rack disappears with the last rocket.'),
    wgr21=dict(profile=[(0, 0), (.060, .024), (.160, .062), (.280, .090), (.420, .105), (1.180, .105), (1.260, .098)], seg=16, fins=None, top=.300, dry=.020, puff=1.4,
        title='Wfr. Gr. 21 Launcher', short='Wfr. Gr. 21', id='KerbachWGr21', res='WGr21Rocket', count=1, rpm=60, kg=109.55, cal=210, speed=320, burn=1.4, tnt=10.17, armor=30, dev=.20, air=True, flak=True, cost=250, entry=1000, rng=1500,
        tags='wgr21 wfrgr21 br21 werfer granate 210mm 21cm nebelwerfer rocket unguided german fw190 bf109 bf110 tube ww2 weapon air interceptor kerbach',
        text='A heavy army rocket in a tube under the wing, used by Fw 190, Bf 109 and Bf 110 fighters to break up bomber formations. It has no fins and spins instead. The real one had a time fuze; this one bursts when it passes close to a target. The tube disappears when the rocket leaves, as pilots dropped theirs.'))
class R2(R_):
    def __init__(s, n): s.n, s.d = n, ROCKETS[n]; Mesh.__init__(s, LEN[n]); s.P = lambda x, side, up: V((side, s.L/2-x, up))
    def box(s, x0, x1, a0, a1, z0, z1, tex, end='dark', x2=None, x3=None):
        """Box from x0 to x1, a0 to a1 sideways, z0 to z1 up; x2 and x3 are the front and back at the top if they differ."""
        x2, x3 = x0 if x2 is None else x2, x1 if x3 is None else x3; P = s.P; f = [(0, 0), (1, 0), (1, 1), (0, 1)]; T = lambda t: [uv(t, *k) for k in f]
        s.face([P(x0, a0, z0), P(x1, a0, z0), P(x3, a0, z1), P(x2, a0, z1)], T(tex), (-1, 0, 0)); s.face([P(x0, a1, z0), P(x1, a1, z0), P(x3, a1, z1), P(x2, a1, z1)], T(tex), (1, 0, 0))
        s.face([P(x0, a0, z0), P(x0, a1, z0), P(x2, a1, z1), P(x2, a0, z1)], T(end), (0, 1, 0)); s.face([P(x1, a0, z0), P(x1, a1, z0), P(x3, a1, z1), P(x3, a0, z1)], T(end), (0, -1, 0))
        s.face([P(x0, a0, z0), P(x1, a0, z0), P(x1, a1, z0), P(x0, a1, z0)], T(tex), (0, 0, -1)); s.face([P(x2, a0, z1), P(x3, a0, z1), P(x3, a1, z1), P(x2, a1, z1)], T(tex), (0, 0, 1))
    def strut(s, a, b, t, tex='pale'):
        """Thin square bar between two points (x, side, up)."""
        a, b = s.P(*a), s.P(*b); d = (b-a).normalized(); u = d.cross(V((0, 1, 0))).normalized()*t; w = d.cross(u).normalized()*t; q = [u+w, u-w, -u-w, -u+w]
        for i in range(4): m, n = q[i], q[(i+1) % 4]; s.face([a+m, a+n, b+n, b+m], [uv(tex, *k) for k in ((0, 0), (1, 0), (1, 1), (0, 1))], m+n)
    def rocket(s, open_fins):
        d, L, S, P = s.d, s.L, s.d['seg'], s.P; pr = d['profile']
        for (x0, r0), (x1, r1) in zip(pr, pr[1:]):
            for j in range(S):
                k = [(P(x, r*c_(i, S)[0], r*c_(i, S)[1]), uv(s.n, x/L, 1-i/S)) for x, r, i in ((x0, r0, j), (x1, r1, j), (x1, r1, j+1), (x0, r0, j+1))]
                if r0 == 0: k.pop(3)
                a, b = c_(j+.5, S); s.face([v for v, _ in k], [t for _, t in k], (a, (r1-r0)/(x1-x0), b))
        R = pr[-1][1]; s.face([P(L, R*c_(j, S)[0], R*c_(j, S)[1]) for j in range(S)], [uv(s.n+'_tail', .5+.49*c_(j, S)[0], .5-.49*c_(j, S)[1]) for j in range(S)], (0, -1, 0))
        if d['fins'] and open_fins: s.fins()
        return s
    def fins(s):
        f0, f1, back, tip, r0, n, first = s.d['fins']; t = .002 if s.n != 'r4m' else .001; name = s.n+'_fin'
        for k in range(n):
            a = math.radians(first+360/n*k); o, m = V((math.sin(a), 0, math.cos(a))), V((math.cos(a), 0, -math.sin(a))); f = lambda x, r, e: s.P(x, 0, 0)+o*r+m*e*t; g = (f1-f0)/(back-f0)
            for e in (1, -1): s.face([f(f0, r0, e), f(back, r0, e), f(back, tip, e), f(f1, tip, e)], [uv(name, *z) for z in ((0, 1), (1, 1), (1, 0), (g, 0))], m*e)
            if s.n == 'r4m': continue                   # these are blades 2 mm thick; no edges needed
            st = [uv('steel', *z) for z in ((0, 0), (1, 0), (1, 1), (0, 1))]
            s.face([f(f0, r0, 1), f(f0, r0, -1), f(f1, tip, -1), f(f1, tip, 1)], st, V((0, 1, 0))+o*.3); s.face([f(back, r0, 1), f(back, r0, -1), f(back, tip, -1), f(back, tip, 1)], st, (0, -1, 0)); s.face([f(f1, tip, 1), f(f1, tip, -1), f(back, tip, -1), f(back, tip, 1)], st, o)
    def mount(s):
        top = s.d['top']+.010; n = s.n                  # 1 cm into the wing, for curved skins
        if n in ('rp3', 'rs132'):
            x0, x1, lo, hi, w, lugs, legs, r = (.300, 1.700, .086, .136, .016, (.640, 1.500), (.560, 1.330), .0413) if n == 'rp3' else (-.040, .800, .082, .118, .014, (.260, .600), (.160, .560), .066)
            s.box(x0, x1, -w, w, lo, hi, 'rail', x2=x0+.05, x3=x1-.02)
            for x in legs: s.box(x-.035, x+.035, -.009, .009, hi-.004, top, 'pale', 'pale', x2=x-.050, x3=x+.050)
            for x in lugs: s.box(x-.020, x+.020, -.011, .011, r-.006, lo+.004, 'dark')
        elif n == 'r4m':                                # wooden rack; the grooves are painted
            w, x0, x1, lo = .465, .060, .700, .046; s.box(x0+.03, x1-.03, -w+.02, w-.02, lo, lo+.022, 'end', 'end'); P = s.P
            s.v, s.f, s.uv = [], [], []; ring = [(x0+.03, x1-.03, w-.03, lo), (x0, x1, w, lo+.020), (x0-.03, x1+.03, w+.03, top)]
            a, b, e, z = ring[0]; s.face([P(a, -e, z), P(b, -e, z), P(b, e, z), P(a, e, z)], [uv('wood', *k) for k in ((0, 0), (0, 1), (1, 1), (1, 0))], (0, 0, -1))
            for (a, b, e, z), (a1, b1, e1, z1) in zip(ring, ring[1:]):
                T = [uv('end', *k) for k in ((0, 1), (1, 1), (1, 0), (0, 0))]
                s.face([P(a, -e, z), P(a, e, z), P(a1, e1, z1), P(a1, -e1, z1)], T, (0, 1, -.3)); s.face([P(b, -e, z), P(b, e, z), P(b1, e1, z1), P(b1, -e1, z1)], T, (0, -1, -.3))
                for g in (1, -1): s.face([P(a, g*e, z), P(b, g*e, z), P(b1, g*e1, z1), P(a1, g*e1, z1)], T, (g, 0, -.3))
            a, b, e, z = ring[2]; s.face([P(a, -e, z), P(b, -e, z), P(b, e, z), P(a, e, z)], [uv('end', *k) for k in ((0, 0), (1, 0), (1, 1), (0, 1))], (0, 0, 1))
            for y in PLACES: s.box(.200, .600, y-.005, y+.005, .024, lo+.002, 'dark')          # the rail each rocket slides along
        else:
            S, x0, x1, ro, ri = 16, -.020, 1.280, .125, .118
            for j in range(S):
                (a, b), (e, g) = c_(j, S), c_(j+1, S); mid = V((a+e, 0, b+g))
                for r, sign, t in ((ro, 1, 'tube'), (ri, -1, 'bore')): s.face([s.P(x0, r*a, r*b), s.P(x1, r*a, r*b), s.P(x1, r*e, r*g), s.P(x0, r*e, r*g)], [uv(t, *k) for k in ((0, 1-j/S), (1, 1-j/S), (1, 1-(j+1)/S), (0, 1-(j+1)/S))], mid*sign)
                for x, y in ((x0, 1), (x1, -1)): s.face([s.P(x, ri*a, ri*b), s.P(x, ro*a, ro*b), s.P(x, ro*e, ro*g), s.P(x, ri*e, ri*g)], [uv('steel', *k) for k in ((0, 0), (0, 1), (1, 1), (1, 0))], (0, y, 0))
            s.box(.360, .900, -.160, .160, top-.018, top, 'pale', 'pale')                      # plate against the wing, middle post and four bracing struts
            s.box(.600, .660, -.018, .018, ro-.010, top-.014, 'dark')
            for x, f in ((.400, .300), (.860, .960)):
                for g in (1, -1): s.strut((x, g*.140, top-.014), (f, g*.112, .040), .007)
        return s
PLACES = [(-1)**k*(k//2+.5)*.076 for k in range(12)]     # rocket_1 in the middle, the highest numbers outside: they leave from the outside in, left and right in turn
def paint():
    m = material(); m.name = 'kerbach_rockets2'; m.mumatprop.texture.properties[0].tex = 'kerbach_rockets2'; return m
def build(which, out):
    n = which.removesuffix('_flight'); d = ROCKETS[n]; L = LEN[n]; root, _ = start(which); mat = paint(); P = R2(n).P
    if which == n:
        rack = empty('rockets', parent=root); base = empty('Hulls', parent=root); tri = 0
        for i in range(d['count']):
            side = PLACES[i] if d['count'] > 1 else 0; o = R2(n).rocket(n != 'r4m').obj(f'rocket_{i+1}', mat, rack); o.location = (side, 0, 0); tri += len(o.data.polygons)
            if i == 0: p = R2(n).mount().obj('Posts', mat, o); p.location = (-side, 0, 0); tri += len(p.data.polygons)
        print(n, 'triangles', tri)
        if n == 'r4m': hull(base, 'RocketHull', [P(x, a, z) for x in (.02, .80) for a in (-.45, .45) for z in (-.028, .03)], L); hull(base, 'PostHull1', [P(x, a, z) for x in (.05, .71) for a in (-.48, .48) for z in (.03, d['top'])], L)
        else:
            r = .125 if n == 'wgr21' else max(k[1] for k in d['profile']); x0, x1 = (-.02, 1.28) if n == 'wgr21' else (.02, L)
            hull(base, 'RocketHull', [P(x, r*c_(j, 8)[0], r*c_(j, 8)[1]) for x in (x0, x1) for j in range(8)], L)
            a, b, w = dict(rp3=(.30, 1.70, .016), rs132=(.0, .78, .014), wgr21=(.36, .90, .16))[n]; hull(base, 'PostHull1', [P(x, s*w, z) for x in (a, b) for s in (1, -1) for z in (r-.01, d['top'])], L)
        save(root, f'{out}/{n}.mu')
    else:
        R2(n).rocket(True).obj('Rocket', mat, root); empty('Flame', P(L+.05*d['puff'], 0, 0), parent=root); empty('Smoke', P(L+1.0*d['puff'], 0, 0), parent=root); save(root, f'{out}/{which}.mu'); exhaust(f'{out}/{which}.mu', d['puff'])
def penetration(d, v=500):
    """BDArmory's own formula with apMod = 1, in mm, for a hit at v m/s."""
    f = 9.4776185184e-7*v*v; c = d['cal']; L = (d['kg']*1e3*400/(c*c*math.pi*11.34)+1)*10; return (L-c)*(1-math.exp(-f*.656060636))*1.2019093+c*1.77791929*math.log(1+f)
def config(n, out):
    """The .cfg, taken from hvar.cfg with this rocket's figures."""
    d = ROCKETS[n]; s = open(f'{out}/hvar.cfg').read(); part, flight = s.split('// The rocket in flight.')
    def put(s, **k):
        for a, b in k.items(): s, hits = re.subn(rf'(?m)^(\s*){a} = .*$', lambda m: f'{m[1]}{a} = {b}', s); assert hits, a
        return s
    t = f"{d['top']}"; part = part.replace('kerbachRocket_hvar', 'kerbachRocket_'+n).replace('Parts/hvar', 'Parts/'+n).replace('HVARRocket', d['res']).replace('BDArmory fires it as a rocket pod with one rocket: the object "rockets" gives the direction, its child rocket_1 is the rocket that you see.', f'BDArmory fires it as a rocket pod. Written by toolkit/rockets2.py: change the figures there.')
    part = put(part, node_attach=f'0.0, {t}, 0.0, 0.0, 1.0, 0.0, 0', node_stack_top=f'0.0, {t}, 0.0, 0.0, 1.0, 0.0, 0', entryCost=d['entry'], cost=d['cost'], description=d['text'], tags=d['tags'], mass=d['dry'], shortName=d['short'],
        roundsPerMinute=d['rpm'], maxEffectiveDistance=d['rng'], bulletType=d['id'], engageAir=str(d['air']).lower(), amount=d['count'], maxAmount=d['count'], abbreviation=d['short'], density=round(d['kg']/1000, 5))
    part = part.replace('title = 5-inch HVAR Rocket', 'title = '+d['title']).replace('title = 5-inch HVAR\n', f"title = {d['short']} Rocket\n")
    flight = '\n'.join(l for l in ('// The rocket in flight.'+flight).split('\n') if not l.startswith('// 134') and not l.startswith('// apMod'))
    flight = flight.replace('\nROCKET\n', f"\n// {d['kg']} kg, {d['cal']} mm, {d['tnt']} kg of TNT or its equal, {d['speed']} m/s added to the aircraft's speed. Burn time ({d['burn']} s), spread and armor ({d['armor']} mm at 500 m/s) are partly estimates, see rockets2.py.\nROCKET\n")
    flight = put(flight, name=d['id'], DisplayName=d['short']+' HE', rocketMass=round(d['kg']/1000, 5), caliber=d['cal'], apMod=round(d['armor']/penetration(d), 3), thrust=round(d['kg']/1000*d['speed']/d['burn'], 3), thrustTime=d['burn'], flak=d['flak'], tntMass=d['tnt'], thrustDeviation=d['dev'], rocketModelPath=f'KerbachEngineering/Parts/{n}_flight')
    open(f'{out}/{n}.cfg', 'w').write(tagged(part+flight))
import re
if __name__ == '__main__':                              # each model gets its own run, see rockets.py
    if len(sys.argv) > 2 and sys.argv[2].removesuffix('_flight') != sys.argv[2] or len(sys.argv) > 3: build(sys.argv[2], sys.argv[1])
    else:
        for n in sys.argv[2:] or ROCKETS: [subprocess.run([sys.executable, __file__, sys.argv[1], w, 'one'], check=True, stdout=None) for w in (n, n+'_flight')]; config(n, sys.argv[1])
