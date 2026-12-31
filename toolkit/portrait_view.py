"""Pictures of what KSP's portrait camera sees of every seat: portrait_view.py GAMEDATA/KerbachEngineering OUT.jpg [layers] [id ...]
Needs numpy, Pillow and mu.py of io_object_mu (linked into toolkit/, or its folder in PYTHONPATH). No Blender.
KSP draws a portrait with the camera kerbalCam inside the kerbal's own prefab (numbers below, read from sharedassets0.assets of KSP 1.12.5). It draws only layer 16;
our interiors are on layer 20, so KerbachCrew.dll (plugin/Crew.cs, Portraits) lets it draw that layer too and moves its near edge to NEAR, which leaves out sights and panels in front of the face.
Layers 16 alone (second argument '16') shows KSP's own black picture. The head and body here are stand-ins (the real mesh is KSP's).
'hidden' = share of the face that something in the cockpit covers; above 5 % move the thing or make Before in Crew.cs smaller."""
import sys, os, re, glob
import numpy as np
from PIL import Image, ImageDraw
here = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [here, os.path.join(here, 'io_object_mu')]
from mu import Mu
CAM, TURN, NEAR, FOV, EYES = np.array((-.05, .458, .648)), (-.004, .995, .096, .041), .38, 60., np.array((0, .565, .08))
N = 160
def rot(q):
    x, y, z, w = np.array(q)/np.linalg.norm(q)
    return np.array(((1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)), (2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)), (2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y))))
def unity(v): return np.array((v[0], v[2], v[1]), float)
def load(path):
    """All meshes (name, layer, corners, uv, triangles, material) and all empties {name: (place, turn)} in the interior's own axes."""
    m = Mu().read(path); M, E = [], {}
    def walk(o, R, p):
        t = o.transform; q = t.localRotation; p = p+R@unity(t.localPosition); R = R@rot((-q[1], -q[3], -q[2], q[0]))@np.diag(unity(t.localScale)); E[t.name] = (p, R)
        if hasattr(o, 'shared_mesh') and hasattr(o, 'renderer'):
            s = o.shared_mesh; v = np.array([unity(x) for x in s.verts])@R.T+p
            for tri, mat in zip(s.submeshes, o.renderer.materials): M.append((t.name, o.tag_and_layer.layer, v, np.array(s.uvs), np.array(tri), m.materials[mat]))
        for c in o.children: walk(c, R, p)
    walk(m.obj, np.eye(3), np.zeros(3)); return m, M, E
PICT = {}
def picture(folder, m, mat):
    t = mat.textureProperties.get('_MainTex')
    n = os.path.splitext(m.textures[t.index].name)[0] if t and t.index >= 0 else None
    if n not in PICT:
        f = [os.path.join(folder, n+e) for e in ('.png', '.dds') if n and os.path.exists(os.path.join(folder, n+e))]
        PICT[n] = np.asarray(Image.open(f[0]).convert('RGB').resize((1024, 1024)))/255. if f else np.full((1, 1, 3), .5)
    return PICT[n]
def draw(tris, uvs, tex, c, R, img, dep, tag, ids, one=True):
    """Triangles into the picture, z-buffered; faces are seen from their front only, as in KSP."""
    f = .5*N/np.tan(np.radians(FOV/2)); n = np.cross(tris[:, 1]-tris[:, 0], tris[:, 2]-tris[:, 0]); L = np.linalg.norm(n, axis=1)+1e-12; face = ((c-tris[:, 0])*n).sum(1)
    if one: keep = face > 0; tris, n, L = tris[keep], n[keep], L[keep]; uvs = uvs[keep] if uvs is not None else None
    P = (tris-c)@R
    for i in range(len(P)):
        a = P[i]; u = uvs[i] if uvs is not None else np.zeros((3, 2)); poly = [(a[k], u[k]) for k in range(3)]
        if (a[:, 2] < NEAR).all(): continue
        if (a[:, 2] < NEAR).any():                              # cut at the camera's near plane
            o = []
            for k in range(3):
                (p, s), (q, t) = poly[k], poly[(k+1) % 3]
                if p[2] >= NEAR: o.append((p, s))
                if (p[2] >= NEAR) != (q[2] >= NEAR): w = (NEAR-p[2])/(q[2]-p[2]); o.append((p+(q-p)*w, s+(t-s)*w))
            poly = o
        light = .35+.65*abs(n[i]@R[:, 2])/L[i]
        for k in range(1, len(poly)-1):
            q = np.array([poly[0][0], poly[k][0], poly[k+1][0]]); s = np.array([poly[0][1], poly[k][1], poly[k+1][1]]); w = 1/q[:, 2]; x = N/2+f*q[:, 0]*w; y = N/2-f*q[:, 1]*w
            x0, x1, y0, y1 = max(0, int(np.ceil(x.min()-.5))), min(N-1, int(x.max()-.5)), max(0, int(np.ceil(y.min()-.5))), min(N-1, int(y.max()-.5))
            if x0 > x1 or y0 > y1: continue
            X, Y = np.meshgrid(np.arange(x0, x1+1)+.5, np.arange(y0, y1+1)+.5); d = (x[1]-x[0])*(y[2]-y[0])-(x[2]-x[0])*(y[1]-y[0])
            if abs(d) < 1e-9: continue
            b1 = ((X-x[0])*(y[2]-y[0])-(x[2]-x[0])*(Y-y[0]))/d; b2 = ((x[1]-x[0])*(Y-y[0])-(X-x[0])*(y[1]-y[0]))/d; b0 = 1-b1-b2; iz = b0*w[0]+b1*w[1]+b2*w[2]
            D = dep[y0:y1+1, x0:x1+1]; ok = (b0 >= 0) & (b1 >= 0) & (b2 >= 0) & (iz > D)
            if not ok.any(): continue
            U = (b0[..., None]*s[0]*w[0]+b1[..., None]*s[1]*w[1]+b2[..., None]*s[2]*w[2])/iz[..., None]; H, W = tex.shape[:2]; col = tex[((1-U[..., 1]) % 1*(H-1)).astype(int), (U[..., 0] % 1*(W-1)).astype(int)]*light
            D[ok] = iz[ok]; img[y0:y1+1, x0:x1+1][ok] = col[ok]; ids[y0:y1+1, x0:x1+1][ok] = tag
def ball(mid, r, n=14):
    p = [[np.array((r[0]*np.sin(a)*np.cos(b), r[1]*np.cos(a), r[2]*np.sin(a)*np.sin(b)))+mid for b in np.linspace(0, 2*np.pi, n+1)] for a in np.linspace(0, np.pi, n+1)]
    return np.array([t for i in range(n) for j in range(n) for t in ((p[i][j], p[i+1][j], p[i+1][j+1]), (p[i][j], p[i+1][j+1], p[i][j+1]))])
BODY = [(ball(EYES+(0, .02, -.10), (.155, .19, .15)), (.55, .75, .35)), (ball(np.array((0, .19, -.02)), (.20, .22, .13)), (.45, .33, .22))]+[(ball(EYES+(s*.065, .0, .035), (.035, .04, .03)), (1, 1, 1)) for s in (1, -1)]
SKY = (.42, .58, .78)
def seats(cfg):
    for block in re.split(r'(?m)^INTERNAL', open(cfg).read())[1:]:
        name = re.search(r'name = (\S+)', block)[1]; model = re.search(r'model = \S+/(\S+)', block)[1]
        for s in re.findall(r'name = InternalSeat(.*?)\}', block, re.S):
            o = re.search(r'kerbalOffset = (.*)', s); yield name, model, re.search(r'seatTransformName = (\S+)', s)[1], np.array([float(x) for x in o[1].split(',')]) if o else np.zeros(3)
def portrait(mod, name, model, seat, offset, layers=(16, 20)):
    m, M, E = load(f'{mod}/Parts/{model}.mu'); p, S = E[seat]; p = p+S@offset; eyes = E.get('Eyes'+seat[4:])
    if name.startswith('kerbachTurret_') and seat == 'Seat' and eyes: p = eyes[0]-S@EYES          # KerbachTurretView moves the seat until the kerbal's eyes are at Eyes
    c = p+S@CAM; R = S@rot(TURN); img = np.ones((N, N, 3))*SKY; dep = np.zeros((N, N)); ids = np.zeros((N, N), int); alone = np.zeros((N, N), int)
    for i, (t, col) in enumerate(BODY):
        for im, de, idd in ((img, dep, ids), (img.copy(), dep if False else np.zeros((N, N)), alone)): draw(t@S.T+p, None, np.array(col).reshape(1, 1, 3), c, R, im, de, 1 if i != 1 else 2, idd, False)
    for n, layer, v, uv, tri, mat in M:
        if layer in layers and 'Translucent' not in mat.shaderName and 'Unlit/Transparent' not in mat.shaderName and len(tri): draw(v[tri], uv[tri], picture(mod+'/Parts', m, mat), c, R, img, dep, 3, ids)
    face = alone == 1; return img, 1-(ids[face] == 1).mean(), (ids == 0).mean()/max(1e-9, (alone == 0).mean())
def one(a): mod, job, layers = a; return (job, *portrait(mod, *job, layers))
if __name__ == '__main__':
    from multiprocessing import Pool
    mod, out = sys.argv[1:3]; rest = sys.argv[3:]; layers = tuple(int(x) for x in rest.pop(0).split(',')) if rest and re.fullmatch(r'[\d,]+', rest[0]) else (16, 20)
    jobs = [j for f in sorted(glob.glob(mod+'/Spaces/*.cfg')) for j in seats(f) if not rest or j[0].split('_', 1)[1] in rest]
    with Pool() as pool: R = pool.map(one, [(mod, j, layers) for j in jobs], 1)
    W = 12; sheet = Image.new('RGB', (W*N, -(-len(R)//W)*(N+14))); d = ImageDraw.Draw(sheet); bad = 0
    for i, (j, img, hidden, sky) in enumerate(R):
        x, y = i % W*N, i//W*(N+14); sheet.paste(Image.fromarray((img.clip(0, 1)*255).astype('uint8')), (x, y+14)); s = f'{j[0].split("_", 1)[1]} {j[2][4:]} h{hidden:.0%} s{sky:.0%}'; d.text((x+2, y+1), s, fill=(255, 90, 90) if hidden > .05 else (255, 255, 255))
        if hidden > .05 or sky > .999: bad += 1; print('LOOK', s)
    sheet.save(out, quality=88); print(len(R), 'seats,', bad, 'to look at')
