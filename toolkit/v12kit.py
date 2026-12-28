"""V12 engine block shared by the liquid-cooled engines (Merlin, DB 605): blocks, heads, covers, crankcase, sump, plug leads, exhaust stubs.
Everything is placed from the crankshaft line: crank = its height above the propeller line (the part's centre line).
flip=True turns the engine upside down. All measurements are metres and can be changed per engine.
    e = V12(L, x0=1.07, pitch=.154, crank=-.17)          # Merlin
    e = V12(L, x0=..., pitch=..., crank=+.17, flip=True) # inverted: the crankshaft is then above the propeller line
    y = Mesh(L); e.blocks(y); e.crankcase(y, ...); e.stubs(y)     # y uses the picture made by v12_sheet.py
Points are (x, side, up): x = distance behind the spinner tip, side = to the left (+) or right (-) of the aircraft, up = above the propeller line.
A place on the picture is (u0, u1, v0, v1): own(row0, row1, col0, col1) on the engine's own picture, main('steel') on the shared sheet."""
from propkit import *
def sq(side, up): return math.hypot(side, up), math.degrees(math.atan2(up, side))      # square coordinates -> (r, a) for the Mesh functions
def at(*pts): return [(x, *sq(s, u)) for x, s, u in pts]                               # the same for Mesh.pipe()
def own(y0, y1, x0=0, x1=1024): return x0/R_SIZE, x1/R_SIZE, rv(y0+1), rv(y1-1)
def main(band, t0=0, t1=1, rep=1): return 0, rep, Mesh.bv(band, t0), Mesh.bv(band, t1)
def flat(name): q = Mesh.sw(name, .3, .3)+Mesh.sw(name, .7, .7); return q[0], q[2], q[1], q[3]                 # one plain colour of the shared sheet
def pt(m, x, s, u): return V((s, u, m.L/2-x))
def off(m, up): return M.Translation((0, up, m.L/2))                                   # at= for Mesh.lathe() on a line above or below the propeller line

def skin(m, rings, uv, closed=False):
    """Skin through cross-sections [(x, [(side, up), ...]), ...]. Faces turn away from the middle of the sections. u runs along x, v along the points."""
    x0, x1 = rings[0][0], rings[-1][0]; U = lambda x: uv[0]+(uv[1]-uv[0])*(x-x0)/((x1-x0) or 1)
    for (xa, A), (xb, B) in zip(rings, rings[1:]):
        n = len(A); d = [0]
        for i in range(n if closed else n-1): d.append(d[-1]+max(1e-6, math.dist(A[i], A[(i+1) % n])+math.dist(B[i], B[(i+1) % n])))
        W = lambda k: uv[2]+(uv[3]-uv[2])*d[k]/d[-1]
        c = sum((V((*p, 0)) for p in A+B), V((0, 0, 0)))/(2*n); c = V((c.x, c.y, m.L/2-(xa+xb)/2))
        for i in range(len(d)-1):
            j = (i+1) % n; P = [pt(m, xa, *A[i]), pt(m, xb, *B[i]), pt(m, xb, *B[j]), pt(m, xa, *A[j])]; T = [(U(xa), W(i)), (U(xb), W(i)), (U(xb), W(i+1)), (U(xa), W(i+1))]
            f = (P[2]-P[0]).cross(P[3]-P[1]); f.dot(sum(P, V((0, 0, 0)))/4-c) < 0 and (P.reverse(), T.reverse()); m.quad(P, T)
def cap(m, x, pts, uv, front=True):
    """Flat end of a section, facing forwards or backwards."""
    s0, s1 = min(p[0] for p in pts), max(p[0] for p in pts); u0, u1 = min(p[1] for p in pts), max(p[1] for p in pts)
    P = [pt(m, x, *p) for p in pts]; T = [(uv[0]+(uv[1]-uv[0])*(p[0]-s0)/(s1-s0), uv[3]+(uv[2]-uv[3])*(p[1]-u0)/(u1-u0)) for p in pts]
    area = sum(a[0]*b[1]-b[0]*a[1] for a, b in zip(pts, pts[1:]+pts[:1])); (area > 0) != front and (P.reverse(), T.reverse()); m.quad(P, T)
def block(m, x0, x1, pts, side, ends=None, back=True):
    """Solid bar with the section pts."""
    skin(m, [(x0, pts), (x1, pts)], side, True); cap(m, x0, pts, ends or side); back and cap(m, x1, pts, ends or side, False)
def oval(w, top, bottom, mid=0, n=2., seg=24):           # half width, height above and depth below the propeller line, height of the widest place, squareness
    P = []
    for j in range(seg):
        a = 2*math.pi*j/seg; c, s = math.cos(a), math.sin(a); e = 2/n; P.append((math.copysign(abs(c)**e, c)*w, mid+math.copysign(abs(s)**e, s)*((top-mid) if s > 0 else (mid+bottom))))
    return P

class V12:
    # rows of the picture painted by v12_sheet.py
    SIDE, COVER, CASE, SUMP, END, PIPE = own(0, 128), own(128, 224), own(224, 352), own(352, 416), own(416, 512, 0, 256), own(640, 704, 512, 1024)
    # half section of one bank: (across, away from the crankshaft). across > 0 is the outside of the V
    COVER_PTS = [(.105, .545), (.102, .575), (.072, .600), (-.072, .600), (-.102, .575), (-.105, .545)]
    def __init__(e, L, x0, pitch, crank, bank=30, flip=False, deck=.27, skirt=.085, head=.47, wide=.105, port=.505, margin=.012):
        e.L, e.x0, e.pitch, e.crank, e.bank, e.dir, e.deck, e.skirt, e.head, e.wide, e.port = L, x0, pitch, crank, math.radians(bank), -1 if flip else 1, deck, skirt, head, wide, port
        e.x1 = x0+6*pitch+2*margin; e.cyl = [x0+margin+pitch*(i+.5) for i in range(6)]
    def bp(e, s, across, h):                             # a point of bank s (+1 left, -1 right) -> (side, up)
        c, n = math.cos(e.bank), math.sin(e.bank); return s*(h*n+across*c), e.crank+e.dir*(h*c-across*n)
    def blocks(e, m):
        for s in (1, -1):
            B = lambda q: [e.bp(s, *p) for p in q]
            for k in (1, -1): skin_ = B([(k*e.skirt, e.deck), (k*e.skirt, e.head-.02), (k*e.wide, e.head), (k*e.wide, .545)]); cen = e.bp(s, 0, (e.deck+.545)/2); e.wall(m, e.x0, e.x1, skin_, cen, V12.SIDE)
            q = [(e.skirt, e.deck), (e.skirt, e.head-.02), (e.wide, e.head)]; full = q+e.COVER_PTS+[(-a, h) for a, h in q[::-1]]
            for x, f in ((e.x0, True), (e.x1, False)): cap(m, x, B(full), V12.END, f)
            e.wall(m, e.x0, e.x1, B(e.COVER_PTS), e.bp(s, 0, .5), V12.COVER if e.dir < 0 else V12.COVER[:2]+V12.COVER[:1:-1], mirror=s < 0)      # lettering upright on both sides
    def wall(e, m, x0, x1, pts, ref, uv, mirror=False):
        """Open strip along the engine that faces away from ref. mirror turns lettering the right way round."""
        if mirror: uv = (uv[1], uv[0], uv[2], uv[3])
        d = [0]
        for a, b in zip(pts, pts[1:]): d.append(d[-1]+math.dist(a, b))
        for i, (a, b) in enumerate(zip(pts, pts[1:])):
            v0, v1 = (uv[2]+(uv[3]-uv[2])*d[k]/d[-1] for k in (i, i+1)); P = [pt(m, x0, *a), pt(m, x1, *a), pt(m, x1, *b), pt(m, x0, *b)]; T = [(uv[0], v0), (uv[1], v0), (uv[1], v1), (uv[0], v1)]
            f = (P[2]-P[0]).cross(P[3]-P[1]); c = pt(m, (x0+x1)/2, *ref); f.dot(sum(P, V((0, 0, 0)))/4-c) < 0 and (P.reverse(), T.reverse()); m.quad(P, T)
    def crankcase(e, m, x0, x1, sump, side=((.2217, .184), (.225, .15), (.205, 0), (.192, -.045)), pan=((.175, -.08), (.12, -.19), (.05, -.23))):
        """side and pan: half outlines measured from the crankshaft. sump: [(x, share of the pan's full depth), ...] front to back."""
        Q = lambda s, a, h: (s*a, e.crank+e.dir*h)
        for s in (1, -1): e.wall(m, x0, x1, [Q(s, *p) for p in side], (0, e.crank), V12.CASE)
        top = [Q(1, *side[0]), e.bp(1, -e.skirt, e.deck), e.bp(-1, -e.skirt, e.deck), Q(-1, *side[0])]; e.wall(m, x0, x1, top, (0, e.crank), V12.SUMP)
        low = side[-1]; P = lambda f: [Q(1, *low)]+[Q(1, a, low[1]+(h-low[1])*f) for a, h in pan]+[Q(-1, a, low[1]+(h-low[1])*f) for a, h in pan[::-1]]+[Q(-1, *low)]
        skin(m, [(x, P(f)) for x, f in sump], V12.SUMP)
        for x, f, front in ((x0, sump[0][1], True), (x1, sump[-1][1], False)): cap(m, x, [Q(1, *p) for p in side]+P(f)[1:-1]+[Q(-1, *p) for p in side[::-1]]+top[2:0:-1], V12.END, front)
    def stubs(e, m, path=((-.02, 0, 0), (.038, .008, -.004), (.085, .055, -.006), (.110, .150, -.006)), size=((.028, .032), (.030, .034), (.031, .038), (.030, .044)), seg=10):
        """Six exhaust stubs a side. path: (sideways out of the port, backwards, up); size: half thickness and half height there."""
        for s in (1, -1):
            a, b = e.bp(s, e.wide, e.port)
            for x in e.cyl:
                C = [V((a+s*o, b+e.dir*u, m.L/2-x-bk)) for o, bk, u in path]; R = []
                for i, c in enumerate(C):
                    t = (C[min(i+1, len(C)-1)]-C[max(i-1, 0)]).normalized(); w = V((0, 1, 0)); n = w.cross(t).normalized(); w = t.cross(n)
                    R.append([c+n*size[i][0]*math.cos(q)+w*size[i][1]*math.sin(q) for q in (2*math.pi*j/seg for j in range(seg))])
                u0, u1, v0, v1 = V12.PIPE
                for i in range(len(R)-1):
                    for j in range(seg):
                        k = (j+1) % seg; U = lambda z: u0+(u1-u0)*z/(len(R)-1); W = lambda z: v0+(v1-v0)*z/seg
                        m.quad([R[i][j], R[i][k], R[i+1][k], R[i+1][j]], [(U(i), W(j)), (U(i), W(j+1)), (U(i+1), W(j+1)), (U(i+1), W(j))])
                t = (C[-1]-C[-2]).normalized(); k = (u0+(u1-u0)*.02, v0+(v1-v0)*.5)       # sooty opening
                inn = [C[-1]+(p-C[-1])*.86-t*.004 for p in R[-1]]; rim = [(j, (j+1) % seg) for j in range(seg)]
                for j, l in rim: m.quad([R[-1][j], R[-1][l], inn[l], inn[j]], [(u1, v0), (u1, v0), (u1, v1), (u1, v1)])
                m.quad(inn, [(k[0], k[1])]*seg)
    def leads(e, m, h=.40, rail=.013):
        """Plug lead tube along each block with a branch to every plug. m uses the shared sheet."""
        for s in (1, -1):
            f = lambda x, a, q: (x, *sq(*e.bp(s, a, q))); o = e.skirt+.022
            m.pipe('iron', [f(e.x0+.03, o, h), f(e.x1+.02, o, h)], rail, 7, 1)
            for x in e.cyl: m.pipe('iron', [f(x-.075, o, h), f(x-.070, e.wide+.028, e.port-.05), f(x-.055, e.wide-.005, e.port+.012)], .0065, 5, 2)

def own_mat(name, shader, tex, bumps=False):              # like radial_mat, with the engine's own picture, and its _NRM too if bumps
    m = radial_mat(name, shader); T = m.mumatprop.texture.properties; T[0].tex = tex
    if bumps: i = T.add(); i.name, i.tex, i.type = '_BumpMap', tex+'_NRM', 1
    return m
