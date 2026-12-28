"""Paints uniforms for the kerbals in the cockpits: one picture per uniform, on the layout of KSP's standard suit (men and women share it). No part of KSP's own picture is used.
Usage: python uniforms.py KSP_x64_Data OUT [name ...]     OUT is GameData/KerbachEngineering/Crew. Needs numpy, pillow, scipy and UnityPy; reads the suit's mesh from KSP's sharedassets0.assets, which never goes into the repository.
Which cockpit wears what goes by the part's tags and stands in OUT/uniforms.cfg (written here from WEAR); plugin/Crew.cs puts it on. Each texel knows the island it is on and its place on the seated kerbal (metres: side, up, ahead), so a uniform is painted from those by suit(), with one entry in UNIFORMS. The plugin leaves the suit's neck ring (parts ring and collar) out, so what is painted there does not show."""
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

def suit(I, P, jacket, trousers=None, neck='tie', shirt=(142, 160, 184), tie=(24, 25, 30), fur=(198, 182, 150), leather=False, waist=.193, belt=None, vest=None, tapes=None, tubes=False, front='zip', strap=(171, 156, 118), cross=None, glove=(104, 68, 41), boot=(60, 43, 33), top=None, wool=None,
         cuffs=(), tabs=None, boards=None, badge=None, sleeve=None, metal=(150, 146, 134), collar=None, seed=1):
    """A flyer's clothes from a few choices. Colors are 0 to 255. neck: tie, open, scarf, closed or fur. front: zip, buttons, double or none. vest: life vest over the chest, sewn in panels with tapes, or in tubes. cross: belt over the shoulder. cuffs: (distance from the cuff, half width, color).
    tabs: color patches on the collar. boards: (cloth, stripe) on the shoulders. badge: (color, half width, half height) on the breast. sleeve: list of (color, radius), largest first, on the upper arms. top: the leg between boot and knee, wool: its edge."""
    x, y, z = np.abs(P[..., 0]), P[..., 1], P[..., 2]; on = lambda *n: np.isin(I, [q for p in n for q in PARTS[p]]); C = np.zeros((S, S, 3)); A = np.full((S, S), .10); seam = np.zeros((S, S), bool); trousers = trousers or jacket; g = .30 if leather else .10
    def put(k, c, gloss=None):
        C[k] = c
        if gloss is not None: A[k] = gloss
    def line(k): seam[k] = True
    dark = tuple(.62*q for q in jacket); chest = on('front'); up = chest & (y > waist)
    put(I >= 0, metal, .5)                                                                         # buckles and other small bits
    put(on('front', 'seat', 'back', 'arm', 'throat', 'pocket', 'ring', 'collar'), jacket, g); put(on('thigh', 'seat') | chest & (y <= waist), trousers, .10); line(chest & (np.abs(y-waist) < .0014))
    v = x-.030-.9*np.clip(y-.315, 0, 1); ahead = on('throat') & (z > -.02); knot = ahead & (x < .010) | np.isin(I, (60, 72, 74, 75, 76))          # the opening of the collar
    if neck in ('tie', 'open', 'scarf'):
        put(ahead & (v < 0), shirt, .10); line(ahead & (np.abs(v) < .0014)); put(np.isin(I, (60, 72, 74, 75, 76)), shirt)
        if neck == 'tie': put(knot, tie, .15)
        elif neck == 'open': line(ahead & (x < .0014))
        else: line(ahead & (v < 0) & (np.abs((x*1.6+y*1.0) % .013-.006) < .0011))                   # folds of the scarf
        if collar: put(ahead & (v >= 0) & (v < .016), collar, g)
    else:
        put(np.isin(I, (60, 72, 74, 75, 76)), jacket if neck == 'closed' else fur); round_ = np.hypot(x, z+.045)
        if neck == 'fur': put(on('throat') | on('front', 'back') & (round_ < .080) & (y > .318), fur, .04)
        else: put(on('throat') & (y > .338), collar or dark, g); line(ahead & (x < .0014)); line(on('throat') & (np.abs(y-.338) < .0010))
    if front in ('zip', 'buttons', 'none') and front != 'none': line(up & (x < .0014))
    if front == 'zip': put(up & (x < .0032) & (x > .0014), metal, .5)
    if front == 'buttons':
        for h in np.arange(waist+.020, .32, .024): put(up & (np.hypot(P[..., 0]-.005, y-h) < .0040), metal, .5)
    if front == 'double':
        line(up & (np.abs(P[..., 0]-.036) < .0012))
        for h in np.arange(waist+.020, .32, .026): put(up & (np.hypot(x-.024, y-h) < .0042), metal, .5)
    if badge: put(up & (np.abs(P[..., 0]-.026) < badge[1]) & (np.abs(y-.292) < badge[2]), badge[0], .2)
    if cross: k = chest & (np.abs((P[..., 0]+.050)*.76+(y-.335)*.65) < .0062) & (y > waist-.004); put(k, cross, .35)
    if vest:
        k = chest & (y > .215); put(k, vest, .16); put(on('pocket'), vest, .16); line(k & (x < .0022) | chest & (np.abs(y-.215) < .0022))
        for q in (.030, .060): line(k & (np.abs(x-q) < .0011))
        if tubes: [line(k & (np.abs(x-q) < .0013)) for q in (.015, .045, .075)]
        for h in (.245, .285): put(k & (np.abs(y-h) < .004) & (x < .034), tapes or strap); line(k & (np.abs(np.abs(y-h)-.0045) < .0008) & (x < .034))          # tapes that close it
    else: line(on('pocket') & (np.abs(y-.293) < .0012))                                            # flap of the breast pocket
    put(on('strap'), strap, .16)
    if belt: put(chest & (np.abs(y-waist) < .008), belt, .3); put(chest & (np.abs(y-waist) < .0055) & (x < .010), metal, .5)
    put(on('glove', 'gauntlet'), glove, .30); put(on('shin'), boot, .12); top_ = on('shin', 'thigh') & (y > .200); put(top_, top or trousers, .10); fleece = top_ & (y < .222) if wool else top_ & False; put(fleece, wool or 0, .04); put(on('boot'), boot, .28); put(on('sole'), (30, 27, 25), .10)
    reach = z+.55*x; a = on('arm'); end = np.nanpercentile(np.where(a, reach, np.nan), 97)          # along the seated kerbal's sleeve, more towards the hand
    for d, w, c in cuffs: put(a & (np.abs(end-d-reach) < w), c)
    if neck == 'fur' and leather: put(a & (end-reach < .012), fur, .04)
    if tabs: put(on('throat') & (np.abs(v-.012 if neck != 'closed' else x-.026) < .007) & (z > .000) & (y > (.322 if neck != 'closed' else .338)), tabs, .12)
    if boards: k = on('front', 'back') & (y > .322) & (x > .066); put(k & (np.abs(z+.036) < .013), boards[0], .12); put(k & (np.abs(z+.036) < .0032), boards[1], .3)
    for n, side in ((1, -1), (5, 1)):
        k = I == n; q = P[k]; d = np.linalg.norm(q-(side*.150, .325, -.045), axis=1); at = q[d.argmin()]; far = np.linalg.norm(P-at, axis=2)
        for c, r in sleeve or (): put(k & (far < r), c, .12)
    # cloth, leather, wear
    soft = noise(seed, 9, 26); fine = noise(2, .7); fold = noise(seed+2, 5); hide = on('glove', 'gauntlet', 'boot', 'sole') | (on('front', 'back', 'arm') & (y > waist) if leather else False); cloth = ~hide & (I >= 0)
    L = 1+.045*soft+np.where(cloth, .035*fine+.03*fold, .02*fine+.05*fold)
    edge = nd.distance_transform_edt(~(nd.maximum_filter(I, 3) != nd.minimum_filter(I, 3))); L *= 1-.28*np.exp(-edge/3.); L *= np.where(seam, .60, 1); L *= 1-.10*np.clip((.16-y)/.10, 0, 1)
    L *= np.where(fleece | (C == np.array(fur)).all(-1) & (neck == 'fur'), 1+.07*noise(4, 1.6), 1)
    grime = np.clip(noise(seed+4, 14, 5)-.6, 0, 1.6)*on('front', 'ring', 'pocket', 'strap', 'arm', 'thigh', 'seat'); C = C*L[..., None]; C = C*(1-.15*grime[..., None])+np.array((58, 50, 40))*.15*grime[..., None]
    scuff = np.clip(noise(seed+5, 1.6, 6)-1.1, 0, 1)*hide; C += scuff[..., None]*np.array((46, 38, 30)); return C, A

BLACK, WHITE, WEB, TAN, RED, GOLD, YELLOW, FLEECE = (32, 30, 30), (206, 202, 190), (171, 156, 118), (122, 78, 44), (150, 34, 30), (196, 158, 72), (212, 164, 44), (198, 182, 150)
RINGS = tuple((d, w, c) for d in (.012, .026) for w, c in ((.0055, (22, 24, 30)), (.0032, (134, 164, 196))))       # two rings: a flight lieutenant
# Simplified from what each air arm wore; painted from general knowledge, no photo or picture used. No political emblems.
UNIFORMS = dict(
    us_ww1=dict(jacket=(98, 86, 56), neck='closed', front='buttons', metal=(120, 92, 48), belt=TAN, cross=TAN, strap=(98, 72, 44), boot=(96, 58, 34), badge=((190, 188, 180), .013, .004)),
    us_interwar=dict(jacket=(104, 64, 38), leather=True, trousers=(168, 146, 104), shirt=(150, 128, 88), tie=BLACK, front='buttons', boot=(92, 56, 34), strap=WHITE),
    us_ww2early=dict(jacket=(92, 54, 33), leather=True, trousers=(160, 138, 96), neck='open', shirt=(164, 142, 100), front='zip', boot=(98, 60, 36), badge=((60, 36, 24), .014, .005), sleeve=(((38, 52, 92), .017), (WHITE, .0095), (RED, .0035))),
    us_ww2late=dict(jacket=(98, 92, 62), trousers=(112, 100, 68), neck='open', shirt=(150, 134, 96), vest=YELLOW, tubes=True, strap=(176, 168, 140), boot=(74, 50, 34), boards=((98, 92, 62), (190, 188, 180))),
    us_navy=dict(jacket=(158, 138, 96), neck='open', shirt=(176, 158, 116), vest=YELLOW, strap=WHITE, boot=(82, 50, 32), glove=(150, 112, 68)),
    us_bomber=dict(jacket=(84, 52, 34), leather=True, trousers=(84, 52, 34), neck='fur', fur=(206, 188, 150), front='zip', vest=None, strap=(178, 170, 142), boot=(70, 46, 32), wool=(206, 188, 150)),
    us_postwar=dict(jacket=(50, 66, 104), trousers=(118, 128, 104), neck='open', shirt=(118, 128, 104), front='zip', strap=(150, 150, 128), boot=(46, 36, 30), glove=(122, 128, 104), sleeve=(((206, 202, 190), .013), ((40, 60, 120), .010)), badge=((30, 30, 34), .013, .005)),
    uk_ww1=dict(jacket=(120, 104, 68), neck='closed', front='double', metal=(104, 78, 44), belt=TAN, cross=TAN, strap=(110, 80, 48), boot=(84, 54, 34), glove=(116, 80, 48), badge=(WHITE, .013, .004)),
    uk_interwar=dict(jacket=(196, 194, 184), neck='tie', shirt=(142, 160, 184), front='zip', strap=(150, 138, 104), boot=(38, 32, 30), glove=(120, 82, 50), badge=((84, 96, 118), .011, .004)),
    raf=dict(jacket=(84, 96, 118), vest=YELLOW, belt=(52, 60, 77), wool=FLEECE, cuffs=RINGS),
    uk_ww2late=dict(jacket=(94, 58, 36), leather=True, trousers=(84, 96, 118), neck='fur', fur=(204, 186, 146), front='zip', strap=WEB, wool=FLEECE),
    uk_navy=dict(jacket=(36, 42, 62), shirt=WHITE, vest=(204, 160, 52), wool=FLEECE, cuffs=((.012, .0032, GOLD), (.024, .0032, GOLD)), boot=(42, 34, 30)),
    uk_postwar=dict(jacket=(112, 124, 138), shirt=(142, 160, 184), vest=(196, 176, 92), tubes=True, strap=(120, 124, 118), boot=(34, 30, 30), glove=(196, 190, 174)),
    de_ww1=dict(jacket=(96, 100, 86), neck='closed', collar=(134, 44, 38), front='double', metal=(170, 140, 74), belt=BLACK, strap=(86, 62, 42), boot=(40, 34, 32), boards=((170, 168, 156), (110, 110, 104)), glove=(92, 64, 42)),
    de_interwar=dict(jacket=(150, 132, 98), neck='open', shirt=(174, 162, 132), front='zip', collar=(74, 56, 42), strap=(150, 146, 124), boot=(48, 38, 32), glove=(66, 48, 36)),
    de_ww2early=dict(jacket=(92, 104, 116), shirt=(176, 172, 156), tie=BLACK, tabs=(214, 168, 40), vest=(206, 166, 52), tubes=True, boards=((168, 172, 172), YELLOW), strap=(148, 146, 126), boot=(38, 33, 32), glove=(56, 46, 40), wool=(150, 138, 116)),
    de_ww2late=dict(jacket=(62, 50, 44), leather=True, trousers=(98, 106, 112), neck='scarf', shirt=(170, 60, 48), collar=(92, 104, 116), tabs=(214, 168, 40), front='zip', boards=((168, 172, 172), YELLOW), strap=(148, 146, 126), boot=(38, 33, 32), glove=(56, 46, 40)),
    ussr_interwar=dict(jacket=(66, 44, 32), leather=True, trousers=(46, 54, 84), neck='closed', front='buttons', metal=(70, 58, 48), belt=TAN, tabs=(92, 140, 190), strap=(150, 138, 104), boot=(34, 30, 30)),
    ussr_ww2early=dict(jacket=(122, 114, 74), trousers=(48, 56, 86), neck='closed', collar=(122, 114, 74), front='buttons', metal=GOLD, belt=TAN, cross=TAN, tabs=(92, 140, 190), strap=(158, 146, 110), boot=(34, 30, 30), sleeve=((GOLD, .010), (RED, .008))),
    ussr_ww2late=dict(jacket=(116, 108, 72), trousers=(48, 56, 86), neck='closed', collar=(116, 108, 72), front='buttons', metal=GOLD, belt=TAN, boards=(GOLD, (92, 140, 190)), badge=(RED, .005, .005), strap=(158, 146, 110), boot=(34, 30, 30)),
    ussr_postwar=dict(jacket=(74, 48, 34), leather=True, trousers=(44, 52, 78), neck='open', shirt=(120, 128, 108), front='zip', boards=(GOLD, (92, 140, 190)), strap=(128, 128, 104), boot=(32, 30, 30), glove=(58, 42, 34)),
    jp_army=dict(jacket=(128, 104, 62), neck='scarf', shirt=WHITE, front='zip', strap=(136, 124, 84), boot=(98, 70, 42), glove=(112, 76, 44), sleeve=((WHITE, .015), (RED, .0085)), collar=(84, 58, 38)),
    jp_navy=dict(jacket=(96, 72, 44), neck='scarf', shirt=WHITE, vest=(112, 116, 76), tubes=True, tapes=(140, 138, 100), strap=(128, 118, 82), boot=(44, 36, 32), glove=(84, 58, 38), sleeve=((WHITE, .015), (RED, .0085))),
    fr_ww1=dict(jacket=(122, 142, 164), neck='closed', front='buttons', metal=(168, 164, 150), belt=TAN, cross=TAN, tabs=(224, 132, 50), strap=(106, 74, 46), boot=(80, 50, 34)),
    fr_ww2=dict(jacket=(88, 56, 38), leather=True, trousers=(42, 48, 72), shirt=(150, 164, 184), front='zip', strap=(162, 150, 116), boot=(40, 34, 32), glove=(100, 66, 42), badge=(GOLD, .010, .005)),
    fr_postwar=dict(jacket=(52, 60, 92), neck='scarf', shirt=(66, 104, 160), front='zip', vest=(208, 146, 48), tubes=True, strap=(140, 140, 116), boot=(34, 30, 30)),
    it_ww1=dict(jacket=(116, 122, 98), neck='closed', front='buttons', metal=(130, 120, 90), belt=TAN, cross=TAN, tabs=(150, 34, 40), strap=(100, 72, 46), boot=(66, 46, 34)),
    it_interwar=dict(jacket=(186, 180, 160), shirt=(150, 164, 184), tie=BLACK, front='zip', strap=(116, 112, 88), boot=(74, 48, 34), glove=(116, 76, 46), badge=(GOLD, .010, .005)),
    it_ww2=dict(jacket=(104, 116, 134), shirt=(158, 172, 190), tie=BLACK, vest=(196, 176, 108), tapes=(120, 110, 80), strap=(140, 134, 104), boot=(60, 42, 32), cuffs=((.012, .0032, GOLD),)),
)
# What decides who wears it: words from a cockpit's tags. The line with the most words wins, so a new cockpit with its fixed tags is dressed without doing anything.
WEAR = dict(us_ww1='us ww1', us_interwar='us interwar', us_ww2early='us ww2early|us', us_ww2late='us ww2late', us_navy='us ww2early navy|us ww2late navy', us_bomber='us ww2early bomber heavy|us ww2late bomber heavy|us ww2early bomber medium|us ww2late bomber medium', us_postwar='us postwar',
            uk_ww1='uk ww1', uk_interwar='uk interwar', raf='uk ww2early|uk', uk_ww2late='uk ww2late', uk_navy='uk ww2early navy|uk ww2late navy', uk_postwar='uk postwar', de_ww1='de ww1', de_interwar='de interwar', de_ww2early='de ww2early|de', de_ww2late='de ww2late|de postwar',
            ussr_interwar='ussr interwar|ussr ww1', ussr_ww2early='ussr ww2early|ussr', ussr_ww2late='ussr ww2late', ussr_postwar='ussr postwar', jp_army='jp', jp_navy='jp navy', fr_ww1='fr ww1', fr_ww2='fr', fr_postwar='fr postwar', it_ww1='it ww1', it_interwar='it interwar', it_ww2='it')
ERAS = 'ww1 interwar ww2early ww2late postwar us uk de ussr jp fr it'.split()
def cfg(out):
    t = "// What the kerbals in our cockpits wear, seen from outside and in their portraits. It replaces KSP's standard suit only: a kerbal who was given another suit in KSP keeps that one.\n// wear = words that must all be among the cockpit part's tags; the line with the most words wins. cockpit = the name of one INTERNAL, which goes before all tags.\n// Written by toolkit/uniforms.py, which also paints the pictures.\n"
    for n in UNIFORMS: t += f"KERBACH_UNIFORM\n{{\n\tname = {n}\n\ttexture = KerbachEngineering/Crew/uniform_{n}\n"+''.join('\twear = '+' '.join('ke_'+w if w in ERAS else w for w in l.split())+'\n' for l in WEAR[n].split('|'))+"}\n"
    open(f'{out}/uniforms.cfg', 'w').write(t)
if __name__ == '__main__':
    data, out = sys.argv[1:3]; I, P = texels(*mesh(data)); os.makedirs(out, exist_ok=True); near = nd.distance_transform_edt(I < 0, return_distances=False, return_indices=True)
    for n in sys.argv[3:] or UNIFORMS:
        C, A = suit(I, P, seed=1+7*list(UNIFORMS).index(n), **UNIFORMS[n]); C, A = C[tuple(near)], A[tuple(near)]                              # colors run on past the islands, so that no gap shows in the distance
        Image.fromarray(np.dstack((np.clip(C, 0, 255), A*255)).astype(np.uint8), 'RGBA').save(f'{out}/uniform_{n}.png'); print(n)
    cfg(out)
