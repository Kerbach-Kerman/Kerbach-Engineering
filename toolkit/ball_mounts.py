"""Guns in a ball for the nose, tail or side of a bomber: only the ball and the barrel show, and the barrel points straight out of the node. The pedestals of ww2_guns.py stand at right angles to it, so on a nose they aimed at the sky (seen by the QA agent, 2026-12-28).
Usage: python ball_mounts.py PARTSDIR [id]   writes <id>_ball.mu and <id>_ball.cfg; the .cfg comes from the same gun's <id>_turret.cfg in PARTSDIR.
The aim is a cone (30 degrees each way), so it doesn't matter which way round the ball is snapped on. Never move a finished one's foot."""
import sys, os, re, math, subprocess
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from collections import namedtuple
Ball = namedtuple('Ball', 'barrel r kg title short text')          # barrel = muzzle to the ball's middle, r = the ball's radius
BALLS = dict(
    anm2=Ball(.625, .066, 48, 'Browning AN/M2 .50 cal Ball Mount', 'AN/M2 Ball', "A .50 caliber gun in a ball, like the one in the glass nose of the B-25 Mitchell. It holds 100 rounds"),
    browning303=Ball(.520, .054, 25, 'Browning .303 Ball Mount', '.303 Ball', "A single .303 in a ball for a bomber's glass nose, like the Halifax's. It holds 200 rounds"),
    mg15=Ball(.460, .054, 14, 'MG 15 Ball Mount', 'MG 15 Ball', "The hand-held gun of the early German bombers, in the ball that let it swing in the glass of the He 111 and the Ju 88. The drum holds 75 rounds, four seconds of fire"))
CONE = 30
def build(id, out):
    import ww2_guns as w
    if id == 'mg15': import guns4; from guns4 import muzzle15 as muzzle, S4 as S; root, mat = guns4.picture(id+'_ball')
    else: S = w.S; muzzle = w.DRAW[id].muzzle; root, mat = w.begin(id+'_ball')
    k = BALLS[id]; r, P = k.r, k.barrel; V, AIM, empty, hull = w.V, w.AIM, w.empty, w.hull; mid = .36*r                       # the ball's middle stands a little ahead of the foot
    base = empty('turretBase', (0, 0, mid), 0, root); base.rotation_euler = (math.pi/2, 0, 0)      # BDArmory's forward (+Z) = out of the node, its up = the cockpit's roof
    yaw = empty('yawTransform', (0, 0, 0), 0, base); pitch = empty('pitchTransform', (0, 0, 0), 0, yaw)
    f = S(0); lip = .52*r; R = 1.05*math.sqrt(r*r-(lip)**2); f.tube('t_cast', [(-lip, R), (-lip+.007, R+.010), (mid, R+.016)], 14); f.cap('black', mid, R+.016, 14, front=False)      # socket, closed behind
    q = [math.radians(a) for a in (14, 34, 56, 78, 100)]; y = S(0); y.tube('t_steel', [(-r*math.cos(a), r*math.sin(a)) for a in q], 14); y.cap('dark', -r*math.cos(q[0]), r*math.sin(q[0]), 14)
    m = S(2*P); muzzle(m, P-.3*r)
    O = [o.make(n, mat, par, AIM) for o, n, par in ((f, 'Core', base), (y, 'Bare', yaw), (m, 'Cowl', pitch))]
    ring = lambda h, a: [AIM@V((a*math.cos(math.pi/6*j), a*math.sin(math.pi/6*j), h)) for j in range(12)]
    hull(O[0], 'CoreHull1', ring(-mid, R+.016)+ring(lip, R), 0); hull(O[1], 'BareHull1', ring(0, r*.95)+ring(r*.9, r*.45), 0); hull(O[2], 'CowlHull1', ring(r, .022)+ring(P, .016), 2*P)
    w.points(pitch, 0, turn=0, L=2*P, eject=(P-r*1.1, -.3*r)); w.export(root, f'{out}/{id}_ball.mu')
def config(id, out):
    k = BALLS[id]; t = open(f'{out}/{id}_turret.cfg').read().replace(f'{id}_turret', f'{id}_ball')
    def put(key, v): nonlocal t; t, c = re.subn(rf'(?m)^(\s*{key} = ).*$', lambda m: m[1]+str(v), t); assert c == 1, (id, key, c)
    kind = '.50 cal' if id == 'anm2' else '.303 / 7.92 mm'
    for a, v in dict(title=k.title, shortName=k.short, mass=f'{k.kg/1000:g}', minPitch=-CONE, maxPitch=CONE, yawRange=2*CONE,
                     description=k.text+f", and it also draws from other {kind} ammunition boxes. Only the ball and the barrel show. The barrel points straight out of the surface or the attach point you put it on, and swings {CONE} degrees each way.").items(): put(a, v)
    t, c = re.subn(r'(node_stack_bottom = .*), 1\n', r'\1, 0\n', t); assert c == 1
    t, c = re.subn(r'(?m)^(\ttags = )', r'\1ball nose ', t); assert c == 1
    open(f'{out}/{id}_ball.cfg', 'w').write(t)
if __name__ == '__main__':                              # the .mu add-on can only be started once per run
    if len(sys.argv) > 2: build(sys.argv[2], sys.argv[1]); config(sys.argv[2], sys.argv[1])
    else: [subprocess.run([sys.executable, __file__, sys.argv[1], i], check=True) for i in BALLS]
