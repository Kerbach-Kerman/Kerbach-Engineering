"""Paints uniforms for the kerbals in the cockpits: one picture per uniform, on the layout of KSP's standard suit (men and women share it). No part of KSP's own picture is used.
Usage: python uniforms.py KSP_x64_Data OUT [name ...]     OUT is GameData/KerbachEngineering/Crew. Needs numpy, pillow, scipy and UnityPy; reads the suit's mesh from KSP's sharedassets0.assets, which never goes into the repository.
Which cockpit wears what stands in OUT/uniforms.cfg; plugin/Crew.cs puts it on. Each texel knows the island it is on and its place on the seated kerbal (metres: side, up, ahead), so a uniform is a function of those. The plugin leaves the suit's neck ring (parts ring and collar) out, so what is painted there does not show."""
import sys, os
import numpy as np
from PIL import Image
from scipy import ndimage as nd
S = 1024
# islands of the suit mesh, largest first, by what they are on the kerbal
PARTS = dict(front=(0, 42), seat=(2,), back=(17, 18, 24), arm=(1, 5, 32), glove=(6, 8, 13, 14), gauntlet=(34, 35), strap=(7, 16, 33, 41, 49), pocket=(40,), throat=(15, 50), thigh=(25, 26, 55, 57), shin=(9, 10),
             boot=(3, 4, 11, 12, 21, 22, 27, 28, 36, 37, 38, 39), sole=(19, 20, 43, 44, 45, 46, 53, 54), ring=(23, 30, 31), collar=(29,))
def mesh(data):
    import UnityPy
    from UnityPy.helpers.MeshHelper import MeshHandler
    E = UnityPy.load(os.path.join(data, 'sharedassets0.assets')); O = {o.path_id: o for o in E.objects}
    def trs(t):
        p, q, k = t.m_LocalPosition, t.m_LocalRotation, t.m_LocalScale; x, y, z, w = q.x, q.y, q.z, q.w; M = np.eye(4)
        M[:3, :3] = np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]])*np.array([k.x, k.y, k.z]); M[:3, 3] = p.x, p.y, p.z; return M
    W, skin = {}, {}
    def walk(go, up):
        g = O[go].read(); at = None
        for c in g.m_Component:
            o = O[c.component.path_id]
            if o.type.name == 'Transform': t = o.read(); at = W[o.path_id] = np.eye(4) if up is None else up@trs(t)
            if o.type.name == 'SkinnedMeshRenderer': skin[g.m_Name] = o.read()
        for c in t.m_Children: walk(O[c.path_id].read().m_GameObject.path_id, at)
    walk(next(o.path_id for o in E.objects if o.type.name == 'GameObject' and o.peek_name() == 'kerbalMale'), None)
    s = skin['body01']; m = O[s.m_Mesh.path_id].read(); h = MeshHandler(m); h.process(); v = np.c_[np.array(h.m_Vertices)[:, :3], np.ones(h.m_VertexCount)]; bi = np.array(h.m_BoneIndices).astype(int); bw = np.array(h.m_BoneWeights, float)
    B = np.array([W[b.path_id]@np.array([[getattr(p, f'e{r}{c}') for c in range(4)] for r in range(4)]) for b, p in zip(s.m_Bones, m.m_BindPose)])
    pos = sum(bw[:, k:k+1]*np.einsum('nij,nj->ni', B[bi[:, k]], v)[:, :3] for k in range(bi.shape[1])); tri = np.array([x for q in h.get_triangles() for x in q]).reshape(-1, 3)
    root = list(range(len(v)))
    def f(a):
        while root[a] != a: a = root[a]
        return a
    for a, b, c in tri: root[f(b)] = f(a); root[f(c)] = f(a)
    r = np.array([f(i) for i in range(len(v))]); ids = {q: i for i, q in enumerate(sorted(set(r), key=lambda q: -(r == q).sum()))}
    return pos, tri, np.array(h.m_UV0)[:, :2], np.array([ids[q] for q in r])
def texels(pos, tri, uv, isl):
    """For every pixel: island (-1 = none) and place on the kerbal."""
    I = np.full((S, S), -1); P = np.zeros((S, S, 3)); xy = np.c_[uv[:, 0]*S, (1-uv[:, 1])*S]-.5
    for t in tri[np.argsort(-isl[tri[:, 0]], kind='stable')]:
        a, b, c = xy[t]; lo = np.floor(np.minimum(np.minimum(a, b), c)).astype(int); hi = np.ceil(np.maximum(np.maximum(a, b), c)).astype(int); d = (b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])
        if abs(d) < 1e-9: continue
        x, y = np.meshgrid(np.arange(max(lo[0], 0), min(hi[0], S-1)+1), np.arange(max(lo[1], 0), min(hi[1], S-1)+1)); v = ((x-a[0])*(c[1]-a[1])-(y-a[1])*(c[0]-a[0]))/d; w = ((b[0]-a[0])*(y-a[1])-(b[1]-a[1])*(x-a[0]))/d; k = (v > -.02) & (w > -.02) & (v+w < 1.02)
        I[y[k], x[k]] = isl[t[0]]; P[y[k], x[k]] = pos[t[0]]*(1-v-w)[k][:, None]+pos[t[1]]*v[k][:, None]+pos[t[2]]*w[k][:, None]
    return I, P
def noise(seed, *sizes):
    r = np.random.default_rng(seed); o = 0
    for s in sizes: q = nd.gaussian_filter(r.standard_normal((S, S)), s, mode='wrap'); o = o+q/q.std()
    return o/len(sizes)

def raf(I, P):
    """Royal Air Force, 1941: blue-grey battledress, yellow life vest, webbing harness, brown gauntlets, sheepskin-topped boots."""
    x, y, z = np.abs(P[..., 0]), P[..., 1], P[..., 2]; on = lambda *n: np.isin(I, [q for p in n for q in PARTS[p]]); C = np.zeros((S, S, 3)); A = np.full((S, S), .10)
    def put(k, c, gloss=None):
        C[k] = c
        if gloss is not None: A[k] = gloss
    blue, dark, yellow, web, glove, boot, fleece, metal = (84, 96, 118), (52, 60, 77), (212, 164, 44), (171, 156, 118), (104, 68, 41), (60, 43, 33), (198, 182, 150), (150, 146, 134)
    put(I >= 0, metal, .5)                                                                         # buckles and other small bits
    put(on('front', 'seat', 'back', 'arm', 'thigh'), blue); put(on('throat'), (142, 160, 184)); put(on('throat') & (z < -.02), blue); put(on('throat') & (z > -.02) & (x > .030+.9*np.clip(y-.315, 0, 1)), blue); put(on('throat') & (x < .010) & (z > -.02) | np.isin(I, (60, 72, 74, 75, 76)), (24, 25, 30), .15); put(on('collar'), dark)
    vest = on('front') & (y > .215); put(vest, yellow, .16); put(on('ring', 'pocket'), yellow, .16)
    seam = np.zeros((S, S), bool)
    seam |= vest & (x < .0022) | on('front') & (np.abs(y-.215) < .0022); [seam.__ior__(vest & (np.abs(x-q) < .0011)) for q in (.030, .060)]
    for h in (.245, .285): put(vest & (np.abs(y-h) < .004) & (x < .034), web); seam |= vest & (np.abs(np.abs(y-h)-.0045) < .0008) & (x < .034)          # tapes that close it
    put(on('strap'), web); put(on('front') & (np.abs(y-.193) < .008), dark)                          # belt of the blouse
    put(on('front') & (np.abs(y-.193) < .0055) & (x < .010), metal, .5)
    put(on('glove', 'gauntlet'), glove, .30); put(on('shin'), boot, .12); top_ = on('shin', 'thigh') & (y > .200); put(top_, blue, .10); wool = top_ & (y < .222); put(wool, fleece, .04); put(on('boot'), boot, .28); put(on('sole'), (30, 27, 25), .10)
    reach = z+.55*x                                                                                # along the seated kerbal's sleeve, more towards the hand
    a = on('arm'); r = np.where(a, reach, np.nan); top = np.nanpercentile(r, 97)
    for d, w, c in ((.012, .0055, (22, 24, 30)), (.012, .0032, (134, 164, 196)), (.026, .0055, (22, 24, 30)), (.026, .0032, (134, 164, 196))): put(a & (np.abs(top-d-reach) < w), c)      # two rings: a flight lieutenant
    lapel = on('throat') & (z > -.02) & (np.abs(x-.030-.9*np.clip(y-.315, 0, 1)) < .0014); seam |= lapel
    # cloth, leather, wear
    soft = noise(1, 9, 26); fine = noise(2, .7); fold = noise(3, 5); cloth = ~on('glove', 'gauntlet', 'boot', 'sole') & (I >= 0)
    L = 1+.045*soft+np.where(cloth, .035*fine+.03*fold, .02*fine+.05*fold)
    edge = nd.distance_transform_edt(~(nd.maximum_filter(I, 3) != nd.minimum_filter(I, 3))); L *= 1-.28*np.exp(-edge/3.); L *= np.where(seam, .60, 1); L *= 1-.10*np.clip((.16-y)/.10, 0, 1)
    L *= np.where(wool, 1+.05*noise(4, 1.6), 1)
    grime = np.clip(noise(5, 14, 5)-.6, 0, 1.6)*on('front', 'ring', 'pocket', 'strap', 'arm', 'thigh', 'seat'); C = C*L[..., None]; C = C*(1-.15*grime[..., None])+np.array((58, 50, 40))*.15*grime[..., None]
    scuff = np.clip(noise(6, 1.6, 6)-1.1, 0, 1)*on('glove', 'boot', 'gauntlet'); C += scuff[..., None]*np.array((46, 38, 30)); return C, A
UNIFORMS = dict(raf=raf)
if __name__ == '__main__':
    data, out = sys.argv[1:3]; I, P = texels(*mesh(data)); os.makedirs(out, exist_ok=True); near = nd.distance_transform_edt(I < 0, return_distances=False, return_indices=True)
    for n in sys.argv[3:] or UNIFORMS:
        C, A = UNIFORMS[n](I, P); C, A = C[tuple(near)], A[tuple(near)]                              # colors run on past the islands, so that no gap shows in the distance
        Image.fromarray(np.dstack((np.clip(C, 0, 255), A*255)).astype(np.uint8), 'RGBA').save(f'{out}/uniform_{n}.png'); print(n)
