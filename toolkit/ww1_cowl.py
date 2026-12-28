"""The true-to-scale cowls of the Albatros D.Va (Mercedes D.IIIa), the DH-4 (Liberty) and the Bristol F.2B (Falcon): their skins, and where each lies on their shared picture kerbach_ww1_cowl.png.
Used by mercedes_d3a.py, liberty.py and falcon.py (models) and ww1_cowl_sheet.py (paint). Sections come from ww1_shape.py, which the three cockpits use too, so change nothing here to move a joint.
x = the engine part's own measure, metres behind its front; X = the drawing's. The skin is painted true to scale, along the engine and round it from the crown down; left and right share one half."""
from v12kit import *
import ww1_shape as ww1
SIZE_M, PX = 2048, 420                                   # picture, pixels a metre
def ease(t): t = min(1, max(0, t)); return t*t*(3-2*t)
class Cowl:
    def __init__(s, name, A, shift, L, x0, xf, ze, place, re=.625):
        s.name, s.A, s.shift, s.L, s.x0, s.xf, s.ze, s.re = name, A, shift, L, x0, xf, ze, re; assert abs(A.JOINT+shift-L) < 1e-6
        s.rect = (*place, 830, round((L-x0)*PX))
    def half(s, x): return s.A.section(min(s.L, x)-s.shift)
    def around(s, H): return [((1 if j < 12 or j > 36 else -1)*H[24-min((j-12) % 48, (12-j) % 48)][0], H[24-min((j-12) % 48, (12-j) % 48)][1]) for j in range(48)]      # like v12kit's rings: 0 = left, 12 = crown, 36 = belly
    def ring(s, x): return s.around(s.half(x))
    def grown(s, x, o):
        """The ring at x, o metres further out all round."""
        P = s.ring(x); Q = []
        for j, (y, z) in enumerate(P): (a, b), (c, d) = P[j-1], P[(j+1) % 48]; r = max(1e-9, math.hypot(c-a, d-b)); Q.append((y+(d-b)/r*o, z-(c-a)/r*o))
        return Q
    def flare(s, x):
        """Widens to the round flat end; the Match button undoes just that."""
        t = ease((x-s.xf)/(s.L-s.xf)); Q = []
        for y, z in s.ring(x): r = math.hypot(y, z-s.ze); k = (r+(s.re-r)*t)/r; Q.append((y*k, s.ze+(z-s.ze)*k))
        return Q
    def reach(s, x, up):
        """Half the cowl's width at a height."""
        H = s.half(x)
        for (a, u), (b, w) in zip(H[4:], H[5:]):
            if u <= up <= w: return a+(b-a)*(up-u)/max(1e-9, w-u)
        return 0
    def uv(s, d, x): return (s.rect[0]+min(s.rect[2], d*PX))/SIZE_M, 1-(s.rect[1]+min(s.rect[3], max(0, (x-s.x0)*PX)))/SIZE_M
    def down(s, x):
        """Distance from the crown round to each point of the ring."""
        H = s.half(x)[::-1]; d = [0]
        for a, b in zip(H, H[1:]): d.append(d[-1]+math.dist(a, b))
        return [d[min((j-12) % 48, (12-j) % 48)] for j in range(48)]
    def place(s, x, up):
        H = s.half(x)[::-1]; d = 0
        for a, b in zip(H, H[1:]):
            if b[1] <= up <= a[1]: return d+math.dist(a, b)*(a[1]-up)/max(1e-9, a[1]-b[1])
            d += math.dist(a, b)
        return 0 if up > 0 else d
    def wrap(s, w, X, sec, hole=None):
        """Skin through the stations X; hole = (x, x) of the opening over the crown, four points wide on each side."""
        for a, b in zip(X, X[1:]):
            P, Q, d, e = sec(a), sec(b), s.down(a), s.down(b)
            for j in range(48):
                k = (j+1) % 48
                if hole and hole[0]-1e-6 <= a and b <= hole[1]+1e-6 and 8 <= j < 16: continue
                w.quad([pt(w, a, *P[j]), pt(w, b, *Q[j]), pt(w, b, *Q[k]), pt(w, a, *P[k])], [s.uv(d[j], a), s.uv(e[j], b), s.uv(e[k], b), s.uv(d[k], a)])
    def band(s, w, a, P, b, Q, x=None):
        """One strip between two outlines at a and b; x = the place on the skin whose paint it takes, if not its own."""
        d = s.down(max(s.x0, a)); e = s.down(max(s.x0, b)); u, v = (a, b) if x is None else (x, x+.004)
        for j in range(48): k = (j+1) % 48; w.quad([pt(w, a, *P[j]), pt(w, b, *Q[j]), pt(w, b, *Q[k]), pt(w, a, *P[k])], [s.uv(d[j], u), s.uv(e[j], v), s.uv(e[k], v), s.uv(d[k], u)])
    def outside(s, meshes, start, skip=lambda x, a, u: False, near=.006):
        """What sticks out of the cowl: should be nothing."""
        bad = set()
        for m in meshes:
            for v in m.v:
                x = s.L/2-v.z
                if x < start or skip(x, abs(v.x), v.y): continue
                H = s.half(x)
                if not H[0][1]+near < v.y < H[-1][1]-near or abs(v.x) > s.reach(x, v.y)-near: bad.add((round(x, 1), round(abs(v.x), 2), round(v.y, 2)))
        return sorted(bad)
    def end(s, w): F = s.flare(s.L); x, y, a, b = RECT['end']; cap(w, s.L, F, (x/SIZE_M, (x+a)/SIZE_M, 1-y/SIZE_M, 1-(y+b)/SIZE_M), False)
    def line(s, o, *P):                                  # places on the skin for Mesh.pipe(): (x, up) and how far outside
        return [[(x, *sq(m*(s.reach(x, u)+o), u)) for x, u in P] for m in (1, -1)]
SHARK = Cowl('albatros', ww1.albatros, .07, 2.05, .373, 1.80, -.12, (10, 10))
TALL = Cowl('dh4', ww1.dh4, 0, 2.05, .235, 1.65, .14, (860, 10))
BRISFIT = Cowl('bristol', ww1.bristol, 0, 2.15, .245, 1.80, .12, (10, 860))
COWLS = (SHARK, TALL, BRISFIT)
RECT = dict(end=(860, 860, 560, 560)); SWATCH_M = 'iron black dark steel paint brass'.split(); RECT.update({n: (1450+(i % 3)*150, 860+i//3*150, 120, 120) for i, n in enumerate(SWATCH_M)})
class Skin(Mesh):                                        # like Mesh, but its plain colours come from the cowls' picture
    @staticmethod
    def sw(n, u, t): x, y, w, h = RECT[n]; return (x+w*min(1, max(0, u)))/SIZE_M, 1-(y+h*min(1, max(0, t)))/SIZE_M
    def plate(w, n, pts, front=None):                    # flat piece of one colour; front = a direction (side, up, forwards) it faces, None = both sides
        P = [pt(w, *p) for p in pts]; T = [w.sw(n, .1+.8*((i+1)//2 % 2), .1+.8*(i//2 % 2)) for i in range(len(P))]; f = sum(((P[i]-P[0]).cross(P[i+1]-P[0]) for i in range(1, len(P)-1)), V((0, 0, 0)))
        if front is None: o = f.normalized()*.0006; w.quad([p+o for p in P], T); w.quad([p-o for p in P][::-1], T[::-1])      # a hair apart: faces on the same points would be merged into one
        elif f.dot(V(front)) > 0: w.quad(P, T)
        else: w.quad(P[::-1], T[::-1])
def move(m, d, last=9):
    """Moves an engine's pieces forwards by d; what lies behind `last` stays."""
    m.v = [V((v.x, v.y, v.z+d)) if m.L/2-v.z < last else v for v in m.v]      # new points: faces share some of the old ones
def material(): return own_mat('kerbach_ww1_cowl', 'KSP/Bumped Specular', 'kerbach_ww1_cowl', True)
