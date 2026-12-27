"""Checks a .mu numerically: winding, tangents, bounds, textures, colliders, transform directions, and the nozzle clips: that every
path exists, that the flaps meet without gaps all through the travel, and where the throat and exit end up. Run: yj93_check.py FILE.mu"""
import sys, os, math, numpy as np; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import yj93_mufile as mufile
def q(v, r):
    r = np.array(r); r = r/np.linalg.norm(r); u, w = r[:3], r[3]; v = np.atleast_2d(np.array(v, float)); return v + 2*np.cross(u, np.cross(u, v) + w*v)
path = sys.argv[1]; F = mufile.read(path); print('##', os.path.basename(path), 'version', F['version'], 'unread bytes', F['leftover']); assert F['leftover'] == 0
N = {}
def visit(n, par, p): N[p] = (n, par); [visit(c, p, (p+'/' if p else '')+c['name']) for c in n['children']]
visit(F['root'], None, ''); tot = 0; bad = 0
for p, (n, _) in N.items():
    if 'mesh' in n:
        m = n['mesh']; P, Nn, U, T = (np.array(m[k]) for k in ('verts', 'normals', 'uv', 'tangents')); t = np.array(m['tris']); tot += len(t)
        assert t.max() < len(P) < 65000 and np.isfinite(P).all() and np.isfinite(T).all() and n['materials'][0] < len(F['materials'])
        e1, e2 = P[t[:, 1]]-P[t[:, 0]], P[t[:, 2]]-P[t[:, 0]]; g = np.cross(e1, e2); ok = np.linalg.norm(g, axis=1) > 1e-9; wind = (np.einsum('ij,ij->i', g, Nn[t].mean(1)) > 0)[ok].mean()
        u1, u2 = U[t[:, 1]]-U[t[:, 0]], U[t[:, 2]]-U[t[:, 0]]; det = u1[:, 0]*u2[:, 1]-u1[:, 1]*u2[:, 0]; k = ok & (abs(det) > 1e-10) & (U[t].min(1)[:, 1] > .0625); dv = (e2*u1[:, :1] - e1*u2[:, :1])/np.where(k, det, 1)[:, None]; bt = np.cross(Nn[t[:, 0]], T[t[:, 0], :3])*T[t[:, 0], 3:]; tan = (np.einsum('ij,ij->i', bt, dv) > 0)[k].mean() if k.any() else 1.
        bad += wind < .995 or tan < .97
        if not n['name'][-2:].isdigit() or n['name'][-2:] in ('00','01'): print(f"  {n['name']}: verts {len(P)}, tris {len(t)}, winding ok {wind:.3f}, tangent sign ok {tan:.3f}, size {(P.max(0)-P.min(0)).round(3)}, uv {U.min():.3f} to {U.max():.3f}")
    if 'collider' in n:
        m = n['collider']; P = np.array(m['verts']); t = np.array(m['tris']); g = np.cross(P[t[:, 1]]-P[t[:, 0]], P[t[:, 2]]-P[t[:, 0]]); g /= np.linalg.norm(g, axis=1)[:, None]; w = max((P @ g[i] - P[t[i, 0]] @ g[i]).max() for i in range(len(t))); assert w < .004 and len(t) < 256; print('  collider', n['name'], 'convex to %.1f mm, tris' % (w*1000), len(t), 'from', P.min(0).round(2), 'to', P.max(0).round(2))
    if n['name'] in ('thrustTransform', 'flamePoint'): d = q((0, 0, 1), n['rot'])[0]; print('  ', n['name'], 'at', np.round(n['pos'], 3), 'points', d.round(3)); assert np.allclose(d, (0, -1, 0), atol=1e-5)
for t, k in F['textures']: assert os.path.exists(os.path.join(os.path.dirname(path), t+'.png')), t
print('total triangles', tot, 'meshes with faults', bad)
# ---- clips
def value(K, t):
    for a, b in zip(K, K[1:]):
        if t <= b[0]: h = b[0]-a[0]; x = (t-a[0])/h; return (2*x**3-3*x*x+1)*a[1]+(x**3-2*x*x+x)*h*a[3]+(-2*x**3+3*x*x)*b[1]+(x**3-x*x)*h*b[2]
    return K[-1][1]
def world(P, p, v):
    while p is not None: v = q(v, P[p]['rot']) + np.array(P[p]['pos']); p = N[p][1]
    return v
CL = {c['name']: (p, c) for p, (n, _) in N.items() for c in n.get('anim', [])}; print('clips', {k: len(c['curves']) for k, (_, c) in CL.items()})
rest = {p: dict(pos=list(n['pos']), rot=list(n['rot'])) for p, (n, _) in N.items()}
for name, (base, c) in CL.items():
    for cv in c['curves']:
        assert f"{base}/{cv['path']}" in N, cv['path']; assert cv['type'] == (1 if 'Emissive' in cv['prop'] else 0)
def covered(P, key, frac, inward):
    """largest open angle between neighbours at a given place along the flaps, in degrees, and the mean radius there"""
    iv, R = [], []
    for p, (n, _) in N.items():
        if n['name'].startswith(key):
            V = np.array(n['mesh']['verts']); y = V[:, 1]; lo, hi = y.min(), y.max(); at = hi-(hi-lo)*frac; band = V[abs(y-at) < (hi-lo)*.09]; w = world(P, p, band); a = np.degrees(np.arctan2(w[:, 2], w[:, 0])); c0 = math.degrees(math.atan2(np.sin(np.radians(a)).mean(), np.cos(np.radians(a)).mean())); d = (a-c0+180) % 360-180; iv.append((c0+d.min(), c0+d.max())); R.append(np.hypot(w[:, 0], w[:, 2]))
    iv.sort(); gaps = [b[0]-a[1] for a, b in zip(iv, iv[1:]+[(iv[0][0]+360, 0)])]; r = np.concatenate(R); return max(gaps), r.min(), r.max()
for name in ('YJ93NozzleDry', 'YJ93NozzleWet'):
    base, c = CL[name]; worst = -99; line = []
    for t in np.linspace(0, 1, 11):
        P = {k: dict(pos=list(v['pos']), rot=list(v['rot'])) for k, v in rest.items()}
        for cv in c['curves']: a, b = cv['prop'].split('.'); P[f"{base}/{cv['path']}"]['pos' if 'Pos' in a else 'rot']['xyzw'.index(b)] = value(cv['keys'], t)
        if t == 0 and name.endswith('Dry'): print('  rest pose equals dry clip start:', all(np.allclose(P[k]['pos'], rest[k]['pos'], atol=1e-5) and np.allclose(P[k]['rot'], rest[k]['rot'], atol=1e-5) for k in P))
        g = {(k, f): covered(P, k, f, k != 'NozzleFlap') for k in ('NozzleFlap', 'HotThroat', 'HotFlap') for f in (.08, .92)}; worst = max(worst, max(x[0] for x in g.values()))
        # flap tips: the inner ring must stay inside the outer one, and start at the throat
        tips = lambda k: np.concatenate([world(P, p, np.array(n['mesh']['verts'])[np.array(n['mesh']['verts'])[:, 1] < min(v[1] for v in n['mesh']['verts'])+.004]) for p, (n, _) in N.items() if n['name'].startswith(k)])
        ti, to = tips('HotFlap'), tips('NozzleFlap'); clear = np.hypot(to[:, 0], to[:, 2]).min() - np.hypot(ti[:, 0], ti[:, 2]).max(); line.append((round(float(t), 1), round(g['HotThroat', .92][1]*2, 3), round(g['NozzleFlap', .92][2]*2, 3), round(clear, 4)))
        assert clear > 0, ('inner flaps poke through the outer ones', t, clear)
    print(' ', name, 'widest gap between flaps (negative = overlap) %.2f deg' % worst, '\n    travel, throat width, exit width, clearance of the tips:', line[0], line[5], line[10]); assert worst < 0
assert not bad; print('ALL OK')
