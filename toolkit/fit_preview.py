"""Writes OUT.mu, an engine with its cowling bent to a cockpit by the plugin's own code, for cockpit_view.py's engine: view.
Usage: python fit_preview.py PARTS engine cockpit MANAGED OUT.mu [mesh] [lengths]   (needs Mono; MANAGED = KSP_x64_Data/Managed; reads the joint and reach from engine.cfg)
lengths = old:new,old:new... tries other lengths: distances behind the spinner tip, moved with everything on the engine, the flat end staying where it is."""
import sys, os, re, subprocess, tempfile, shutil
import bpy
from mathutils import Vector as V, Quaternion as Q, Matrix
H = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, H)
from io_object_mu.mu import Mu
from check_upright import turned
d, eng, cock, managed, out = sys.argv[1:6]; mesh = sys.argv[6] if len(sys.argv) > 6 else 'Cowl'
def meshes(f, turn=Matrix()):
    mu = Mu().read(f); r = {}
    def walk(m, up):
        t = m.transform; w = up@Matrix.Translation(t.localPosition)@Q(t.localRotation).to_matrix().to_4x4(); s = getattr(m, 'shared_mesh', None)
        if s: r[t.name] = (s, w)
        for c in m.children: walk(c, w)
    walk(mu.obj, turn); return mu, r
cfg = open(f'{d}/{eng}.cfg').read(); mod = cfg[cfg.index('KerbachFittedCowl'):]; get = lambda k: re.search(k+r'\s*=\s*(.+)', mod).group(1).split('//')[0].strip()
J, belly = ([float(v) for v in get(k).split(',')] for k in ('joint', 'belly')); top = float(re.search(r'node_stack_top\s*=\s*[^,]+,\s*([^,]+)', open(f'{d}/cockpit_{cock}.cfg').read()).group(1))
mu, E = meshes(f'{d}/{eng}.mu', turned(cfg)); _, C = meshes(f'{d}/cockpit_{cock}.mu')
uni = lambda p: (p.x, p.z, p.y)                         # Blender's axes to Unity's; that also turns the faces over, which does not matter here
def faces(s, w, f): return [f(uni(w@V(s.verts[i]))) for sub in s.submeshes for t in sub for i in t]
if len(sys.argv) > 7:
    K = [tuple(map(float, k.split(':'))) for k in sys.argv[7].split(',')]
    def remap(x):
        for (a, p), (b, q) in zip(K, K[1:]):
            if x <= b: break
        return p+(q-p)*(x-a)/(b-a)
    for s, w in E.values():
        i = w.inverted(); v = [w@V(p) for p in s.verts]; s.verts = [tuple(i@V((p.x, p.y, J[1]+K[-1][1]-remap(J[1]+K[-1][0]-p.z)))) for p in v]
cs, cw = E[mesh]; A = faces(cs, cw, lambda p: p)
B = [q for s, w in C.values() for q in faces(s, w, lambda p: (p[0], p[1]-top+J[1], p[2]+J[2]))]      # node on node, neither part turned
pts = [(*uni(cw@V(v)), *uni(cw.to_3x3()@V(n))) for v, n in zip(cs.verts, cs.normals)]
t = tempfile.mkdtemp()
for l in ('UnityEngine.CoreModule', 'UnityEngine.SharedInternalsModule'): shutil.copy(f'{managed}/{l}.dll', t)
P = f'{H}/plugin/shapes'; subprocess.run(['mcs', '-optimize+', f'-out:{t}/bend.exe', f'-r:{t}/UnityEngine.CoreModule.dll', f'{P}/ShapeBuilder.cs', f'{P}/BayBuilder.cs', f'{P}/EndDoorBuilder.cs', f'{P}/CowlFit.cs', f'{P}/tests/BendTool.cs'], check=True)
txt = '\n'.join([' '.join(map(str, [get('sides'), get('under'), get('chin'), *J, belly[0], belly[2]]))]+[l for L in (A, B, pts) for l in [str(len(L))]+[' '.join(map(repr, p)) for p in L]])
r = subprocess.run(['mono', f'{t}/bend.exe'], input=txt, text=True, capture_output=True); assert r.returncode == 0, r.stderr+r.stdout
R = [list(map(float, l.split())) for l in r.stdout.split('\n') if l]; back = cw.inverted(); shutil.rmtree(t)
cs.verts = [tuple(back@V((a[0], a[2], a[1]))) for a in R]; cs.normals = [tuple(back.to_3x3()@V((a[3], a[5], a[4]))) for a in R]
mu.write(out)
end = [a for a in R if abs(a[1]-J[1]) < .002]; print('flat end: half width %.3f, z %.3f to %.3f; furthest move %.3f' % (max(a[0] for a in end), min(a[2] for a in end), max(a[2] for a in end), max((V(a[:3])-V(b[:3])).length for a, b in zip(R, pts))))
