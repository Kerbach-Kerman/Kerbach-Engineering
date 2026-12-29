"""Enclosed bomber turrets. The shell has its own picture, kerbach_turrets.png (painted by turret_sheet.py); the barrels use the guns' picture, so a turret is two meshes and two materials.
The windows are clear glass in a skin with a lining (glazing.py), with the guns' breeches, sight and seat behind them (turret_iva.py builds those for outside and inside).
Usage: python ball_turrets.py OUTDIR [id]   writes <id>.mu and <id>.cfg.
Coordinates: x = metres behind the muzzles, then sideways, then away from the aircraft. The attach point is on the aircraft's skin; "up" here is down on a belly turret."""
from ww2_guns import *
import numpy as np
SIZE_T = 2048
# sperry_ball: the shell unrolled round its sideways axis, 380 px per metre, the middle = straight ahead; sperry_disc: flat side, forward to the left; window: round front glass with its frame
RECT_T = dict(ball_in=(12, 500, 1335, 352), disc_in=(1367, 500, 330, 330), trim=(1530, 384, 64, 64), sperry_ball=(12, 12, 1335, 352), sperry_disc=(1367, 12, 330, 330), window=(1717, 12, 240, 240), bracket=(1717, 272, 240, 160), collar=(12, 384, 900, 90), cheek=(932, 384, 220, 90), t_metal=(1172, 384, 170, 90), metal=(1362, 384, 64, 64), dark=(1446, 384, 64, 64))
class B(S):
    """S on the turrets' picture."""
    rects = RECT_T
    @staticmethod
    def at(name, u, v): x, y, w, h = RECT_T[name]; return (x+u*w)/SIZE_T, 1-(y+v*h)/SIZE_T

R, HALF = .559, .410                                    # the real ball is 44 inches across; half its width between the flat sides
LAT = math.asin(HALF/R)
PANES = ((33, 50, 5, 21, 4), (61, 100, 4, 27, 0), (109, 133, 4, 27, 0), (24, 60, 27, 42, 0))     # windows, two by two: from and to in degrees round the ball (0 ahead, 90 away from the aircraft), from and to in degrees sideways, slope
Ball = namedtuple('Ball', 'title short kg rounds rpm cost tags text pitch_speed yaw_speed')
BALLS = dict(twin50_turret=Ball('Sperry Ball Turret', 'Sperry Ball', 400, 1000, 1600, 900, 'sperry ball turret browning m2 50cal 12.7mm machinegun american b17 b24 belly ww2 kerbach',
    "The ball under the belly of the B-17, with two .50 caliber guns. It turns all the way round and swings from level to straight out, but it can not aim back at the aircraft it hangs from. There is room for one kerbal, who climbs in at the back; the guns also fire without one. It holds 1,000 rounds and also draws from other .50 cal ammunition boxes. Works on the belly, the back or the nose. Needs a supply of .50 cal ammunition.", 30, 45))      # kg is my estimate, without ammunition; speeds from the 1944 handbook

def hatch(yaw, H, a=25, R=R):
    """Way in and out for the gunner: KSP looks for trigger boxes with these tags on layer 21. They sit on the back of the ball, a degrees out from level so that a kerbal clears the aircraft,
    and turn with the turret but not with the guns. Local Z (Blender Y) points into the part, local Y (Blender Z) towards the aircraft, which is up on a belly turret."""
    c, s = math.cos(math.radians(a)), math.sin(math.radians(a)); d, u = V((0, c, -s)), V((0, -s, -c))
    for n in ('Airlock', 'Ladder'):
        e = empty(n.lower(), (0, -R*c, H+R*s), 0, yaw); e.rotation_euler = M((d.cross(u), d, u)).transposed().to_euler(); p = e.muproperties; p.tag, p.layer = n, 21; p.collider = 'MU_COL_BOX'; p.isTrigger = True; p.size = (.40, .40, .24)

def globe(b, panes=None, inside=False):
    """The ball with its windows, unrolled round the sideways axis; t = 0 straight ahead, 90 degrees = away from the aircraft. inside = only what the gunner sees of it."""
    import glazing as z
    from shapely.geometry import Polygon
    n = 60; T = [2*math.pi*j/n-math.pi for j in range(n+1)]; r = R*math.cos(LAT); deg = math.radians; A = [LAT*k for k in np.linspace(-1, 1, 15)]; at = lambda x, y: (R*math.sin(y/R), R*math.cos(y/R)*math.sin(x/R), R*math.cos(y/R)*math.cos(x/R)); trim = lambda u, v: b.at('trim', u, v)
    edge = [(R*t, -R*LAT) for t in T]+[(R*math.pi, R*a) for a in A[1:]]+[(R*t, R*LAT) for t in T[-2::-1]]+[(-R*math.pi, R*a) for a in A[-2:0:-1]]; c = z.Chart(at, lambda x, y: tuple(q/R for q in at(x, y)), edge, .085)
    cuts = [(z.rounded(Polygon([(R*deg(t), q*R*deg(a)) for t, a in ((t0, v0), (t1, v0), (t1, v1), (t0, v1-k))]), .02), 'glass') for t0, t1, v0, v1, k in PANES for q in (1, -1)]
    f = [(math.sin(z.math.pi*i/18), math.cos(math.pi*i/18)) for i in range(36)]; h = .214; cuts.append((Polygon([(R*math.atan2(h*q, math.sqrt(R*R-h*h)), R*math.asin(h*p/R)) for p, q in f]), 'open'))      # behind the round window
    uv = lambda name: lambda x, y: b.at(name, (x/R+math.pi)/(2*math.pi), .5+y/R/LAT/2); c.build(cuts, None if inside else b, b, b, panes, uv('sperry_ball'), uv('ball_in'), trim)
    for m in (1, -1):                                   # flat sides, each with a small window; chart = (ahead, up)
        c = z.Chart(lambda x, y: (m*HALF, y, x), lambda x, y: (m, 0, 0), [(r*math.cos(t), r*math.sin(t)) for t in T[:-1]], .13); uv = lambda name: lambda x, y: b.at(name, .5-.5*x/r, .5-.5*y/r)
        c.build([(z.rounded(Polygon([(-r*x, r*y) for x, y in ((.50, .42), (.68, .36), (.68, .06), (.50, .06))]), .012), 'glass')], None if inside else b, b, b, panes, uv('sperry_disc'), uv('disc_in'), trim)
    # round window: frame standing a little proud of the ball, glass set back in it
    f.append(f[0]); P = 1.130
    for (x0, r0), (x1, r1), k0, k1, side in (((.488, .238), (.580, .226), 1, .96, 1), ((.580, .226), (.584, .222), .96, .94, 1), ((.584, .222), (.584, .200), .94, .84, 1), ((.584, .200), (.500, .196), .84, .80, -1), ((.500, .196), (.500, .217), .80, .84, -1)):
        if inside and side > 0: continue
        for (p0, q0), (p1, q1) in zip(f, f[1:]): b.face([b.p(P-x, r_*p, r_*q) for x, r_, p, q in ((x0, r0, p0, q0), (x1, r1, p0, q0), (x1, r1, p1, q1), (x0, r0, p1, q1))], [b.at('window', .5+k*p/2, .5-k*q/2) for k, p, q in ((k0, p0, q0), (k1, p0, q0), (k1, p1, q1), (k0, p1, q1))], V((side*(p0+p1), side*(q0+q1), .5*side)) if r0 != .222 and x0 != .500 else V((0, 0, side)))
    if panes: panes.face([panes.p(P-.566, .197*p, .197*q) for p, q in f[:-1]], [(.5+.3*p, .5-.3*q) for p, q in f[:-1]], V((0, 0, 1)))

def sperry(out, id='twin50_turret'):
    H, P, G = .120, 1.130, .305; L = 2*P                # height of the axis, muzzle to axis, guns sideways (their shrouds must stay inside HALF)
    root, mat = begin(id); skin = mat.copy(); skin.name = 'kerbach_turrets'
    for i in skin.mumatprop.texture.properties: i.tex = i.tex.replace('kerbach_guns', 'kerbach_turrets')
    base = empty('turretBase', (0, 0, 0), 0, root); base.rotation_euler = (0, 0, math.pi); yaw = empty('yawTransform', (0, 0, 0), 0, base); pitch = empty('pitchTransform', (0, 0, H), 0, yaw)
    # No ring, collar or cup (User 2026-12-29: "the shroud is still far too long and the curve doesnt help"): the ball goes straight into the hull, held by two arms that reach
    # up beside its flat sides. Its upper half ends inside any hull. On a turret spot the fairing has the ring and the floor; SpotRing tells it how wide (the frame of the round window swings out to .613)
    y = B(0)
    # The tilt drive, for show (User 2026-12-29: something on the side has to say that the ball is tilted from there). Real balls hang in elevation bearings on two hangers, with a gear and
    # a hand crank at the side; motor, gearbox and the gear's size are made up. The arm carries them and only turns; the toothed wheel is on the ball and tilts with it.
    # x = metres behind the axis, up = away from the aircraft. All of it stays within .60 m of the middle, inside SpotRing, and 3 cm outside the guns
    A0, A1 = .432, .474                                 # the arm, from and to, sideways
    arm = [(-.120, -.250), (.120, -.250)]+[(.100*math.cos(math.radians(a)), H+.100*math.sin(math.radians(a))) for a in range(-20, 201, 20)]
    box = [(.060, -.115), (.235, -.115), (.255, -.095), (.255, .040), (.205, .095), (.060, .095)]; plate = [(.090, -.090), (.225, -.090), (.225, .030), (.190, .070), (.090, .070)]
    for q in (1, -1):
        def put(mat, pts, a, b, **k): y.slab(mat, pts, (b-a)/2, q*(a+b)/2, own=True, skip='l' if q > 0 else 'r', **k)       # from a to b sideways; its inner face is never seen
        def disc(mat, x, up, r, a, b, seg): put(mat, [(x+r*math.cos(2*math.pi*(j+.5)/seg), up+r*math.sin(2*math.pi*(j+.5)/seg)) for j in range(seg)], a, b)
        def bolts(n_, x, up, r, a, size=.008):
            for j in range(n_): disc('dark', x+r*math.cos(2*math.pi*j/n_), up+r*math.sin(2*math.pi*j/n_), size, a, a+.006, 6)
        put('metal', arm, A0, A1); put('dark', [(-.028, -.220), (.028, -.220), (.022, -.010), (-.022, -.010)], A1, A1+.003)       # with a slot in it
        disc('trim', 0, H, .078, A1, A1+.016, 20); bolts(8, 0, H, .062, A1+.016); disc('metal', 0, H, .042, A1+.016, A1+.040, 16); disc('dark', 0, H, .018, A1+.040, A1+.046, 8)      # bearing cap
        put('metal', box, A0+.004, .520); put('trim', plate, .520, .528)                                                          # gearbox behind the arm
        for x, h in ((.103, -.077), (.212, -.077), (.212, .024), (.103, .057)): disc('dark', x, h, .008, .528, .534, 6)
        disc('metal', .155, -.010, .034, .528, .546, 12); disc('dark', .155, -.010, .014, .546, .552, 8)                         # its shaft
        n0 = len(y.v); m = -.012; y.tube('t_metal', [(-.262, .030), (-.258, .046), (-.212, .046), (-.210, .052), (-.110, .052), (-.108, .040), (-.050, .040)], 14, up=m, side=q*.484); y.cap('dark', -.262, .030, 14, up=m, side=q*.484, k=.4)      # motor ahead of it
        for x in (-.196, -.176, -.156, -.136): y.tube('t_metal', [(x-.004, .0525), (x-.004, .055), (x+.004, .055), (x+.004, .0525)], 14, up=m, side=q*.484)
    empty('SpotRing', (0, .630, 0), 0, root)
    b, w_ = B(L), S(L); globe(b, w_)
    # guns: a cheek on the ball, then the bare barrel
    g = S(L); X = P-.520
    for q in (1, -1):
        b.tube('cheek', [(X, .044), (X+.030, .062), (X+.190, .088)], 8, side=q*G); n0 = len(g.v)
        g.barrel('t_steel', [(0, .0155), (.045, .0155)], .0066, 8); g.tube('t_cast', [(.045, .0155), (.0455, J(.045))], 8); g.tube('jacket50', [(.0455, J(.045)), (X+.004, J(X))], 8)
        for i in range(n0, len(g.v)): g.v[i] = g.v[i]+V((q*G, 0, 0))
        for (p0, q0), (p1, q1) in zip(*[[(math.cos(2*math.pi*(j+k)/8), math.sin(2*math.pi*(j+k)/8)) for j in range(8)] for k in (0, 1)]):      # front of the cheek
            b.face([b.p(X, q*G+r_*p, r_*z) for r_, p, z in ((.044, p0, q0), (.044, p1, q1), (.026, p1, q1), (.026, p0, q0))], [b.at('metal', *z) for z in ((.1, .1), (.9, .1), (.9, .9), (.1, .9))], V((0, 0, 1)))
    for q in (1, -1):                                   # the toothed wheel on the ball's flat side, which the gearbox drives
        def ring(mat, r, a, c, seg): b.slab(mat, [(P+r*math.cos(2*math.pi*j/seg), r*math.sin(2*math.pi*j/seg)) for j in range(seg)], (c-a)/2, q*(a+c)/2, own=True, skip='l' if q > 0 else 'r')
        ring('metal', .166, HALF, HALF+.014, 36); ring('dark', .142, HALF+.014, HALF+.016, 24)
        for j in range(36):
            t = 2*math.pi*(j+.5)/36; e, f_ = (math.cos(t), math.sin(t)), (-math.sin(t), math.cos(t))
            b.slab('metal', [(P+r*e[0]+k*f_[0], r*e[1]+k*f_[1]) for r, k in ((.164, -.0095), (.184, -.0055), (.184, .0055), (.164, .0095))], .007, q*(HALF+.007), own=True, skip='l' if q > 0 else 'r')
    O = [y.make('SperryRing', skin, yaw, AIM), b.make('SperryBall', skin, pitch, AIM), g.make('Cowl', mat, pitch, AIM)]
    import turret_iva as inner, glazing                  # what stands in the ball; as built the gunner's head is towards the aircraft, and KerbachCrew.dll turns GunnerSeat over when the turret sits on top of one
    man = empty('GunnerSeat', (0, 0, 0), 0, pitch); man.rotation_euler = (0, math.pi, 0); br, fit, _, chair = inner.furniture(inner.INTERIORS['sperry']); O += [w_.make('BallGlass', glazing.glass(), O[1], AIM), br.make('Breech', mat, man, AIM), fit.make('Fittings', inner.paint(), man, AIM), chair.make('GunnerChair', inner.paint(), man, AIM)]; print(id, 'total', sum(len(o.data.polygons) for o in O), 'triangles')
    circle = [(math.cos(math.pi/6*j), math.sin(math.pi/6*j)) for j in range(12)]
    hull(O[0], 'RingHull', [AIM@V((r*p, h, r*q)) for h, r in ((-.10, .45), (0, .45)) for p, q in circle], 0)
    pt = lambda t, a: b.p(P-R*math.cos(a)*math.cos(t), R*math.sin(a), R*math.cos(a)*math.sin(t))
    hull(O[1], 'BallHull', [AIM@pt(2*math.pi*j/12, a) for j in range(12) for a in (-LAT, -LAT*.45, LAT*.45, LAT)], L)
    for q in (1, -1): hull(O[2], f'GunHull{q+2}', [AIM@g.p(x, q*G+.028*a, .028*z) for x in (0, X+.10) for a, z in circle[::2]], L)
    for q in (1, -1):
        s_ = q*G
        for n_, x in (('fireTransform', 0), ('muzzleTransform', -.16), ('muzzleTransform', -.30)): empty(n_, (s_, L/2-x, 0), 0, pitch)
        e = empty('shellEject', (s_, 0, .47), 0, pitch); e.rotation_euler = (math.radians(90), 0, 0)      # cases fall away from the aircraft
    hatch(yaw, H)
    export(root, f'{out}/{id}.mu', 2)

def ball_config(id, here):
    k = BALLS[id]; g = Gun(id, k.title, k.short, 0, 0, None, 0, 0, k.kg, 0, k.rpm, .24, 2200, 4000, '50CalAmmo', '50M8Bullet; 12.7mmBullet; 50M2APBullet; 50M1IncBullet', .463, 58, 'anm2', k.cost, k.tags, k.text)
    t = config(g, here)
    for a, b in ((k.text+' Needs a supply of .50 cal ammunition.', k.text), (k.tags+' gun weapon ww2 kerbach', k.tags+' gun weapon'), ('yawSpeedDPS = 90', f'yawSpeedDPS = {k.yaw_speed}'), ('pitchSpeedDPS = 70', f'pitchSpeedDPS = {k.pitch_speed}'), ('minPitch = -22', 'minPitch = 0'), ('maxPitch = 50', 'maxPitch = 90'), ('mount = 100', f'mount = {k.rounds}')):
        assert a in t, a; t = t.replace(a, b)
    t = t.replace('\tdragModelType', '\tCrewCapacity = 1\n\tdragModelType', 1); i = t.rindex('}')
    return t[:i]+'\tINTERNAL\n\t{\n\t\tname = kerbachTurret_sperry\n\t}\n'+t[i:]      # built by turret_iva.py

if __name__ == '__main__':
    sperry(sys.argv[1]); open(f'{sys.argv[1]}/twin50_turret.cfg', 'w').write(tagged(snap(ball_config('twin50_turret', os.path.dirname(os.path.abspath(__file__))))))
