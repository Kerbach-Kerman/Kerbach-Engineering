"""Does a ground radar stand still? Drops every ground radar's colliders, read back from its .mu with the weight and balance point of its .cfg, in MuJoCo (pip install mujoco), and watches it.
Usage: python stand_test.py RADARSDIR. Not KSP's own physics (PhysX): it checks shape, feet and balance, not KSP's joints or terrain.
First: the part's origin must be well above its feet (radars.py, raised()).
Cases: 0.3 m drop on level ground; a hard 2 m/s sideways landing; landing 10 degrees askew; a 15 cm stone under one foot; slopes of 5, 10 and 15 degrees in four directions; its aerial turning at the .cfg's speed for as long as it stands."""
import sys, os, re, glob, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, numpy as np, mujoco
from mathutils import Vector as V, Quaternion as Q, Matrix as M
from io_object_mu.mu import Mu
G, FRICTION = 9.81, .6                                                      # Unity's default friction
def hulls(f):
    """[(name, vertices, turns with the aerial)] in metres, z up."""
    out = []; axis = [0, 0]
    def walk(m, up, spin):
        x = m.transform; w = up@M.Translation(x.localPosition)@Q(x.localRotation).to_matrix().to_4x4(); spin = spin or x.name in ('yawTransform', 'rotationTransform')
        if x.name in ('yawTransform', 'rotationTransform'): axis[:] = w.translation[:2]
        c = getattr(m, 'collider', None)
        if c: out.append((x.name, np.array([w@V(v) for v in c.mesh.verts]), spin))
        for k in m.children: walk(k, w, spin)
    walk(Mu().read(f).obj, M(), False); return out, axis
def run(H, axis, kg, com, slope=0, way=0, push=0, turn=0, lean=0, bump=0, secs=12):
    lo = min(v[:, 2].min() for _, v, _ in H); P = np.vstack([v for _, v, _ in H]); d = P.max(0)-P.min(0); I = kg/12*np.array([d[1]**2+d[2]**2, d[0]**2+d[2]**2, d[0]**2+d[1]**2])*.5
    a = math.radians(slope); b = math.radians(way); g = [G*math.sin(a)*math.cos(b), G*math.sin(a)*math.sin(b), -G*math.cos(a)]   # tilting gravity = tilting the ground
    c = H[[n for n, _, _ in H].index('Foot0')][1].mean(0); rock = f'<geom type="box" size=".4 .4 {bump/2}" pos="{c[0]} {c[1]} {bump/2}" contype="2" conaffinity="1" friction="{FRICTION} .005 .0001"/>' if bump else ''      # stone under one foot
    mesh = ''.join(f'<mesh name="{n}" vertex="{" ".join("%.5f" % k for k in v.ravel())}"/>' for n, v, _ in H)
    geom = lambda s: ''.join(f'<geom type="mesh" mesh="{n}" contype="1" conaffinity="2" mass="0" friction="{FRICTION} .005 .0001"/>' for n, _, t in H if t == s)
    # MuJoCo moves a mesh to its own middle; refpos puts it back only through the geom, so positions are given by hand below
    m = mujoco.MjModel.from_xml_string(f'''<mujoco><compiler inertiafromgeom="false"/><option timestep="0.004" gravity="{g[0]} {g[1]} {g[2]}" cone="elliptic" impratio="20" integrator="implicitfast"/><asset>{mesh}</asset><worldbody>
      <geom type="plane" size="60 60 1" contype="2" conaffinity="1" friction="{FRICTION} .005 .0001"/>
      {rock}<body name="r" pos="0 0 {.3-lo}"><freejoint/><inertial pos="{com[0]} {com[1]} {com[2]}" mass="{kg}" diaginertia="{I[0]} {I[1]} {I[2]}"/>{geom(False)}
        <body name="t" pos="{axis[0]} {axis[1]} 0"><joint name="t" type="hinge" axis="0 0 1" damping="0"/><inertial pos="0 0 2" mass="1" diaginertia="1 1 1"/>{geom(True).replace('mass="0"', f'mass="0" pos="{-axis[0]} {-axis[1]} 0"')}</body></body></worldbody></mujoco>''')
    s = mujoco.MjData(m); s.qvel[0] = push; s.qpos[2] += 3*math.sin(math.radians(lean)); s.qpos[3:7] = [math.cos(math.radians(lean/2)), math.sin(math.radians(lean/2))*math.sin(b), math.sin(math.radians(lean/2))*math.cos(b), 0]; s.qvel[6] = math.radians(turn); T = m.opt.timestep; mid = None; tip = 0
    for i in range(int(secs/T)):
        s.qvel[6] = math.radians(turn); mujoco.mj_step(m, s); q = s.qpos[3:7]; tip = max(tip, math.degrees(math.acos(max(-1, min(1, 1-2*(q[1]**2+q[2]**2))))))
        if i == int(4/T): mid = s.qpos[:7].copy()
    feet = {mujoco.mj_id2name(m, mujoco.mjtObj.mjOBJ_MESH, m.geom_dataid[g]) for c in s.contact[:s.ncon] for g in c.geom if m.geom_type[g] == mujoco.mjtGeom.mjGEOM_MESH}
    return tip, float(np.linalg.norm(s.qpos[:3]-mid[:3]))*1000, float(np.linalg.norm(s.qpos[3:7]-mid[3:7]))*114.6, feet, math.degrees(math.acos(max(-1, min(1, 1-2*(s.qpos[4]**2+s.qpos[5]**2))))), float(s.qpos[2])
def main(D):
    bad = 0
    for f in sorted(glob.glob(D+'/*.cfg')):
        t = open(f).read(); o = re.search(r'CoMOffset = (\S+), (\S+), (\S+)', t)
        if not o: continue
        H, axis = hulls(f[:-4]+'.mu'); x, y, z = map(float, o.groups()); kg = float(re.search(r'\tmass = (\S+)', t)[1])*1000; lift = -float((re.search(r'\tposition = \S+, (\S+),', t) or [0, 0])[1]); y += lift; com = (x, z, y); turn = float((re.search(r'scanRotationSpeed = (\S+)', t) or [0, 0])[1])
        F = np.vstack([v for n, v, _ in H if n.startswith('Foot')]); low = min((v[:, 2].min(), n) for n, v, _ in H if not n.startswith('Foot'))
        high = lift-F[:, 2].min(); bad += high < .5; print(f'{os.path.basename(f)[:-4]}: the part\'s origin is {high:.2f} m above its feet  {"ok" if high >= .5 else "PROBLEM: KSP can destroy it after a quickload"}')
        edge = min(F[:, 0].max()-x, x-F[:, 0].min(), F[:, 1].max()-z, z-F[:, 1].min()); print(f'{os.path.basename(f)[:-4]}: tips over beyond {math.degrees(math.atan2(edge, y)):.0f} degrees; lowest other collider {low[1]} at {low[0]:.2f} m')
        cases = [('level', {}), ('level, aerial turning', dict(turn=turn)), ('2 m/s sideways', dict(push=2)), *(('landing 10 degrees askew', dict(lean=10, way=w)) for w in (0, 90, 180, 270)), ('15 cm stone, one foot', dict(bump=.15, turn=turn)), *((f'{a} degree slope', dict(slope=a, way=w, turn=turn)) for a in (5, 10, 15) for w in (0, 90, 180, 270))]; worst = {}
        for n, k in cases:
            tip, slid, turned, feet, end, height = run(H, axis, kg, com, **k); only = all(q.startswith('Foot') for q in feet) and len(feet) == 4 and end < .5 and abs(height) < .02 or 'bump' in k and all(q.startswith('Foot') for q in feet); w = worst.setdefault(n, [0, 0, 0, True]); worst[n] = [max(w[0], tip), max(w[1], slid), max(w[2], turned), w[3] and only]
        # the test must be able to fail: on a slope steeper than the friction holds it slides, and with its weight up high it falls over
        slides = run(H, axis, kg, com, slope=35, secs=6)[1] > 100; falls = run(H, axis, kg, (x, z, 9), lean=25, secs=6)[4] > 45; bad += not (slides and falls); print(f'   check of the test itself: slides on 35 degrees {slides}, falls when top-heavy {falls}')
        for n, (tip, slid, turned, only) in worst.items():
            ok = tip < 14 and slid < 5 and turned < .2 and only; bad += not ok; print(f'   {n:25} tilted at most {tip:5.2f} degrees; in the last 8 s moved {slid:6.2f} mm, turned {turned:5.3f} degrees; on its four feet {only}  {"ok" if ok else "PROBLEM"}')
    sys.exit(bool(bad))
if __name__ == '__main__': main(sys.argv[1])
