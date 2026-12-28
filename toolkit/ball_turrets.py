"""Enclosed bomber turrets. The shell has its own picture, kerbach_turrets.png (painted by turret_sheet.py); the barrels use the guns' picture, so a turret is two meshes and two materials.
Budget: 700 triangles. Glass is painted, not see-through: no interior to build and nothing to sort.
Usage: python ball_turrets.py OUTDIR [id]   writes <id>.mu and <id>.cfg.
Coordinates: x = metres behind the muzzles, then sideways, then away from the aircraft. The attach point is on the aircraft's skin; "up" here is down on a belly turret."""
from ww2_guns import *
SIZE_T = 2048
# sperry_ball: the shell unrolled round its sideways axis, 380 px per metre, the middle = straight ahead; sperry_disc: flat side, forward to the left; window: round front glass with its frame
RECT_T = dict(sperry_ball=(12, 12, 1335, 352), sperry_disc=(1367, 12, 330, 330), window=(1717, 12, 240, 240), bracket=(1717, 272, 240, 160), collar=(12, 384, 900, 90), cheek=(932, 384, 220, 90), t_metal=(1172, 384, 170, 90), metal=(1362, 384, 64, 64), dark=(1446, 384, 64, 64))
class B(S):
    """S on the turrets' picture."""
    rects = RECT_T
    @staticmethod
    def at(name, u, v): x, y, w, h = RECT_T[name]; return (x+u*w)/SIZE_T, 1-(y+v*h)/SIZE_T

R, HALF = .559, .410                                    # the real ball is 44 inches across; half its width between the flat sides
LAT = math.asin(HALF/R)
PANES = ((33, 50, 5, 21, 4), (61, 100, 4, 27, 0), (109, 133, 4, 27, 0))     # windows, two by two: from and to in degrees round the ball (0 ahead, 90 away from the aircraft), from and to in degrees sideways, slope
Ball = namedtuple('Ball', 'title short kg rounds rpm cost tags text pitch_speed yaw_speed')
BALLS = dict(twin50_turret=Ball('Sperry Ball Turret', 'Sperry Ball', 400, 1000, 1600, 900, 'sperry ball turret browning m2 50cal 12.7mm machinegun american b17 b24 belly ww2 kerbach',
    "The ball under the belly of the B-17, with two .50 caliber guns. It turns all the way round and swings from level to straight out, but it can not aim back at the aircraft it hangs from. There is room for one kerbal, who climbs in at the back; the guns also fire without one. It holds 1,000 rounds and also draws from other .50 cal ammunition boxes. Works on the belly, the back or the nose. Needs a supply of .50 cal ammunition.", 30, 45))      # kg is my estimate, without ammunition; speeds from the 1944 handbook

def hatch(yaw, H, a=25, R=R):
    """Way in and out for the gunner: KSP looks for trigger boxes with these tags on layer 21. They sit on the back of the ball, a degrees out from level so that a kerbal clears the aircraft,
    and turn with the turret but not with the guns. Local Z (Blender Y) points into the part, local Y (Blender Z) towards the aircraft, which is up on a belly turret."""
    c, s = math.cos(math.radians(a)), math.sin(math.radians(a)); d, u = V((0, c, -s)), V((0, -s, -c))
    for n in ('Airlock', 'Ladder'):
        e = empty(n.lower(), (0, -R*c, H+R*s), 0, yaw); e.rotation_euler = M((d.cross(u), d, u)).transposed().to_euler(); p = e.muproperties; p.tag, p.layer = n, 21; p.collider = 'MU_COL_BOX'; p.isTrigger = True; p.size = (.40, .40, .24)

def sperry(out, id='twin50_turret'):
    H, P, G = .120, 1.130, .305; L = 2*P                # height of the axis, muzzle to axis, guns sideways (their shrouds must stay inside HALF)
    root, mat = begin(id); skin = mat.copy(); skin.name = 'kerbach_turrets'
    for i in skin.mumatprop.texture.properties: i.tex = i.tex.replace('kerbach_guns', 'kerbach_turrets')
    base = empty('turretBase', (0, 0, 0), 0, root); base.rotation_euler = (0, 0, math.pi); yaw = empty('yawTransform', (0, 0, 0), 0, base); pitch = empty('pitchTransform', (0, 0, H), 0, yaw)
    # collar in the aircraft's skin, with the two brackets that carry the ball
    y = B(0); n = 18; c = [(math.cos(2*math.pi*j/n), math.sin(2*math.pi*j/n)) for j in range(n+1)]
    for (h0, r0), (h1, r1), v0, v1 in ((( .012, .625), (-.170, .625), .12, .98), ((.030, .605), (.012, .625), .0, .10)):
        for j in range(n):
            (p0, q0), (p1, q1) = c[j], c[j+1]; u0, u1 = (j % 6)/6, (j % 6+1)/6; P4 = [V((r*a, h, r*b)) for h, r, a, b in ((h0, r0, p0, q0), (h1, r1, p0, q0), (h1, r1, p1, q1), (h0, r0, p1, q1))]
            y.face(P4, [y.at('collar', *q) for q in ((u0, v0), (u0, v1), (u1, v1), (u1, v0))], V((p0+p1, 0, q0+q1))+V((0, .01, 0)))
    for (a0, b0), (a1, b1) in zip(c, c[1:]): y.face([V((x, h, z)) for x, h, z in ((.605*a0, .030, .605*b0), (.605*a1, .030, .605*b1), (.390*a1, .008, .520*b1), (.390*a0, .008, .520*b0))], [y.at('dark', *q) for q in ((.1, .1), (.9, .1), (.9, .9), (.1, .9))], V((0, 1, 0)))      # dark floor from the collar's lip to the ball; open in the middle, or it would block the gunner's view
    low = [(.36*c[2*j][0], .36*c[2*j][1]) for j in range(n//2+1)]; dk = lambda *z: y.at('dark', .5+.4*z[0], .5+.4*z[1])                      # closed tub underneath: the ball reaches lower than the collar. Seen from inside it is invisible
    for j in range(n//2):
        o3 = [(.625*p, .625*q) for p, q in c[2*j:2*j+3]]; (x0, z0), (x1, z1) = low[j], low[j+1]
        for tri in ([(*o3[0], 0), (*o3[1], 0), (x0, z0, 1)], [(*o3[1], 0), (x1, z1, 1), (x0, z0, 1)], [(*o3[1], 0), (*o3[2], 0), (x1, z1, 1)]): y.face([V((x, -.170-.285*d, z)) for x, z, d in tri], [dk(x, z) for x, z, d in tri], V((x0+x1, -1, z0+z1)))
    y.face([V((x, -.455, z)) for x, z in low[:-1]], [dk(x, z) for x, z in low[:-1]], V((0, -1, 0)))
    arc = [(.125*math.cos(math.radians(a)), H+.125*math.sin(math.radians(a))) for a in (0, 45, 90, 135, 180)]; shape = [(-.165, -.060), (.165, -.060)]+arc
    for q in (1, -1):
        s_ = q*(HALF+.034); w = .024; y.slab('metal', shape, w, s_, own=True, skip='lr'); y.face([y.p(x, s_+q*w, h) for x, h in shape], [y.at('bracket', .5+x/.36, (H+.135-h)/.33) for x, h in shape], V((q, 0, 0)))
    # ball: lathe round the sideways axis; t = 0 straight ahead, 90 degrees = away from the aircraft
    b = B(L); m = 20; T = [2*math.pi*j/m-math.pi for j in range(m+1)]; A = [LAT*k for k in (-1, -.64, -.22, .22, .64, 1)]
    pt = lambda t, a: b.p(P-R*math.cos(a)*math.cos(t), R*math.sin(a), R*math.cos(a)*math.sin(t))
    for a0, a1 in zip(A, A[1:]):
        for t0, t1 in zip(T, T[1:]):
            if math.radians(-163) < t0 and t1 < math.radians(-107): continue      # always under the floor, wherever the guns point
            q = [(t0, a0), (t1, a0), (t1, a1), (t0, a1)]; k = [pt(*z) for z in q]; b.face(k, [b.at('sperry_ball', (t+math.pi)/(2*math.pi), .5+a/LAT/2) for t, a in q], sum(k, V((0, 0, 0)))/4-b.p(P, 0, 0))
    r = R*math.cos(LAT)
    for q in (1, -1): b.face([b.p(P-r*math.cos(t), q*HALF, r*math.sin(t)) for t in T[:-1]], [b.at('sperry_disc', .5-.5*math.cos(t), .5-.5*math.sin(t)) for t in T[:-1]], V((q, 0, 0)))
    # round window: frame standing a little proud of the ball, glass set back in it but still in front of the ball
    m = 14; c = [(math.cos(2*math.pi*(j+.5)/m), math.sin(2*math.pi*(j+.5)/m)) for j in range(m+1)]
    for (x0, r0), (x1, r1), k0, k1 in (((.488, .238), (.584, .226), 1, .96), ((.584, .226), (.584, .196), .96, .82), ((.584, .196), (.563, .192), .82, .78)):
        for (p0, q0), (p1, q1) in zip(c, c[1:]): b.face([b.p(P-x, r_*p, r_*q) for x, r_, p, q in ((x0, r0, p0, q0), (x1, r1, p0, q0), (x1, r1, p1, q1), (x0, r0, p1, q1))], [b.at('window', .5+k*p/2, .5-k*q/2) for k, p, q in ((k0, p0, q0), (k1, p0, q0), (k1, p1, q1), (k0, p1, q1))], V((p0+p1, q0+q1, .5)) if r0 != .196 else V((-p0-p1, -q0-q1, 0)))
    b.face([b.p(P-.563, .192*p, .192*q) for p, q in c[:-1]], [b.at('window', .5+.39*p, .5-.39*q) for p, q in c[:-1]], V((0, 0, 1)))
    # guns: a cheek on the ball, then the bare barrel
    g = S(L); X = P-.520
    for q in (1, -1):
        b.tube('cheek', [(X, .044), (X+.030, .062), (X+.190, .088)], 8, side=q*G); n0 = len(g.v)
        g.barrel('t_steel', [(0, .0155), (.045, .0155)], .0066, 8); g.tube('t_cast', [(.045, .0155), (.0455, J(.045))], 8); g.tube('jacket50', [(.0455, J(.045)), (X+.004, J(X))], 8)
        for i in range(n0, len(g.v)): g.v[i] = g.v[i]+V((q*G, 0, 0))
        for (p0, q0), (p1, q1) in zip(*[[(math.cos(2*math.pi*(j+k)/8), math.sin(2*math.pi*(j+k)/8)) for j in range(8)] for k in (0, 1)]):      # front of the cheek
            b.face([b.p(X, q*G+r_*p, r_*z) for r_, p, z in ((.044, p0, q0), (.044, p1, q1), (.026, p1, q1), (.026, p0, q0))], [b.at('metal', *z) for z in ((.1, .1), (.9, .1), (.9, .9), (.1, .9))], V((0, 0, 1)))
    O = [y.make('SperryRing', skin, yaw, AIM), b.make('SperryBall', skin, pitch, AIM), g.make('Cowl', mat, pitch, AIM)]
    circle = [(math.cos(math.pi/6*j), math.sin(math.pi/6*j)) for j in range(12)]
    hull(O[0], 'RingHull', [AIM@V((.615*p, h, .615*q)) for h in (-.10, .02) for p, q in circle], 0)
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
