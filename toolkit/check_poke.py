"""Does furniture, floor or lining come through a cockpit's skin? Looks at the cockpit from outside, square to its axis: where the first thing seen is an inside mesh with the skin right behind it, it pokes out.
Usage: python check_poke.py PARTSDIR id [id ...]    (the B-26's floor did, and only KSP's own pictures showed it)"""
import sys, math
import crew_fit as c
from mathutils import Matrix, Vector as V
def pokes(d, i, step=.01, turn=360, near=.08):
    out, _ = c.read(f'{d}/cockpit_{i}.mu', Matrix()); names = [n for n in out if 'Hull' not in n]; T, F = [], []
    for n in names: F += [n]*len(out[n][1])
    t = c.tree([out[n] for n in names]); Z = [p.z for p in out['Skin'][0]]; X = [p.x for p in out['Skin'][0]]; Y = [p.y for p in out['Skin'][0]]; mid = V(((min(X)+max(X))/2, (min(Y)+max(Y))/2, 0)); bad = {}
    for k in range(int((max(Z)-min(Z))/step)):
        z = max(Z)-(k+.5)*step
        for j in range(turn):
            a = 2*math.pi*j/turn; w = V((math.cos(a), math.sin(a), 0)); o = V((mid.x, mid.y, z))+w*4; p, _, f, _ = t.ray_cast(o, -w)
            if p is None or F[f] not in ('Office', 'Lining'): continue
            q, _, g, h = t.ray_cast(p-w*1e-4, -w, near)
            while q is not None and F[g] == F[f]: q, _, g, _ = t.ray_cast(q-w*1e-4, -w, near)
            if q is not None and F[g] == 'Skin': bad.setdefault(F[f], []).append((max(Z)-z, p.x, -p.y, (p-q).length))
    return bad
if __name__ == '__main__':
    for i in sys.argv[2:]:
        b = pokes(sys.argv[1], i)
        if not b: print(f'{i:12} nothing comes through')
        for n, q in b.items(): r = [(min(x[k] for x in q), max(x[k] for x in q)) for k in range(4)]; print(f'{i:12} {n}: {len(q)} rays, up to {1000*r[3][1]:.0f} mm; behind the tip %.2f to %.2f, sideways %.2f to %.2f, up %.2f to %.2f' % (*r[0], *r[1], *r[2]))
