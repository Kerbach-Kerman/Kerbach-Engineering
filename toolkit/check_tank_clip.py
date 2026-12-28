"""Looks for parts of a tank gun that cut into its shield, level and at every elevation: check_tank_clip.py PARTS [id]. Run it after changing a gun or a shield.
Expected and left out: the barrel through the mantlet, the trunnions in the cheeks, and the M1916, whose recoil cylinder goes through beside the barrel."""
import sys, os, re, subprocess
HERE = os.path.dirname(os.path.abspath(__file__)); T = open(f'{HERE}/tank_guns.py').read()
if len(sys.argv) < 3:
    ids = re.findall(r"^ Tank\('(\w+)'", T, re.M); bad = 0
    for i in range(0, len(ids), 4):
        for g, p in [(g, subprocess.Popen([sys.executable, __file__, sys.argv[1], g], stdout=subprocess.PIPE, stderr=subprocess.DEVNULL, text=True)) for g in ids[i:i+4]]:
            out = p.communicate()[0]; found = [l for l in out.split('\n') if l.startswith('CUTS')]; bad += bool(found) or p.returncode != 0; print(g, 'ok' if not found and p.returncode == 0 else 'FAILED', *found, sep='\n  ' if found else ' ')
    sys.exit(bad)
parts, gid = sys.argv[1:3]; lo, hi = map(float, re.search(rf"^ Tank\('{gid}', '[^']*', '[^']*', [\d.]+, [\d.]+, [\d.]+, (-?[\d.]+), ([\d.]+)", T, re.M).groups())
sys.argv = ['x', f'{parts}/{gid}.mu', parts, '', 'gun']; src = open(f'{HERE}/preview.py').read(); __file__ = f'{HERE}/preview.py'; exec(src[:src.index('SPIN = ')])
from mathutils.bvhtree import BVHTree
def comps(ob):
    me=ob.data; key={}; par={}
    def f(a):
        while par[a]!=a: par[a]=par[par[a]]; a=par[a]
        return a
    vid=[key.setdefault(tuple(round(c,4) for c in v.co),i) for i,v in enumerate(me.vertices)]
    for i in vid: par.setdefault(i,i)
    for p in me.polygons:
        q=[vid[i] for i in p.vertices]
        for a in q[1:]: par[f(a)]=f(q[0])
    G={}
    for p in me.polygons: G.setdefault(f(vid[p.vertices[0]]),[]).append(list(p.vertices))
    return list(G.values())
C={n:comps(o) for n,o in objs.items()}
def tree(ob,polys): return BVHTree.FromPolygons([ob.matrix_world@v.co for v in ob.data.vertices],polys)
seen={}
A=[lo+(hi-lo)*i/8 for i in range(9)]+[0]
for a in A:
    pose(0,a); bpy.context.view_layer.update()
    T={n:[tree(objs[n],p) for p in c] for n,c in C.items()}
    for n,m in (('Cowl','Shield'),('Cowl','Mantlet'),('Mantlet','Shield'),('Shield','Core'),('Cowl','Bare'),('Mantlet','Bare'),('Cowl','Core')):
        for i,t in enumerate(T[n]):
            for j,u in enumerate(T[m]):
                k=t.overlap(u)
                if k: seen.setdefault((n,i,m,j),[]).append(a)
pose(0,0); bpy.context.view_layer.update()
def desc(n,i):
    ob=objs[n]; v=[ob.matrix_world@ob.data.vertices[q].co for p in C[n][i] for q in p]; return n+' '+' '.join(f'{min(c)*1:.2f}..{max(c):.2f}' for c in zip(*v))
length = lambda n, i: max(max(c)-min(c) for c in zip(*[objs[n].data.vertices[q].co for p in C[n][i] for q in p]))
longest = max(range(len(C['Cowl'])), key=lambda i: length('Cowl', i))        # the barrel
for (n, i, m, j), a in seen.items():
    if (n, m) == ('Cowl', 'Mantlet') and (i == longest or gid == 'm1916'): continue
    if (n, m) == ('Cowl', 'Bare') and desc(n, i).split()[1].split('..')[0] == '-'+desc(n, i).split()[1].split('..')[1]: continue      # trunnions
    print('CUTS', desc(n, i), '|', desc(m, j), '|', f'{min(a):.0f} to {max(a):.0f} degrees')
