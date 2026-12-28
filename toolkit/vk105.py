"""Klimov VK-105PF with the Yak-9's three-blade propeller and hollow spinner. Usage: python vk105.py OUTDIR
Needs kerbach_vk105.png (vk105_sheet.py) and kerbach_vk105_cowl.png (vk105_cowl_sheet.py) next to the shared sheet. Cowl sections are in vk105_cowl.py. x = 0 is the tip of the spinner, heights are measured from the propeller line.
Cowl, spinner, stubs, oil cooler and blade are measured from V. Kondratyev's Yak-9 drawings. Engine about 2.03 m long, propeller 3.00 m.
The propeller shaft runs above the crankcase, between the banks, so a cannon can fire through it. x = 2.50 is the firewall. Looks are the same as the R-1830's."""
import sys
from vk105_cowl import *
XP, RP = .40, 1.50
root, mat = start('vk105'); mymat = own_mat('kerbach_vk105', 'KSP/Specular', 'kerbach_vk105'); cowlmat = own_mat('kerbach_vk105_cowl', 'KSP/Bumped Specular', 'kerbach_vk105_cowl', True); blurmat = own_mat('kerbach_vk105_blur', 'KSP/Alpha/Translucent', 'kerbach_vk105')
e = V12(L, x0=.86, pitch=.17, crank=-.28, wide=.095); e.COVER_PTS = [(.095, .545), (.091, .562), (.058, .582), (-.058, .582), (-.091, .562), (-.095, .545)]
BOX, ROUND = own(416, 512, 256, 512), own(416, 512, 512, 768)

def egg(W, T, B, m, nu, nl, n=48):
    P = []
    for j in range(n):
        a = 2*math.pi*j/n; c, s = math.cos(a), math.sin(a); k = 2/(nu if s > 0 else nl); P.append((math.copysign(abs(c)**k, c)*W, m+math.copysign(abs(s)**k, s)*((T-m) if s > 0 else (B+m))))
    return P
def side(x, u, o=.004): return reach(x, u)+o             # half width of the skin at height u

# ---- the engine on its own picture. All of the engine is in the Bare look, because the cowl is closed all round
SL = .090                                                # height of the exhaust slot
y = Mesh(L); e.blocks(y); y.v = [V((v.x*.96, v.y, v.z)) for v in y.v]      # the heads just fit between the cowl's sides
def stubs(m):                                            # six pipes a side in groups of 1, 2, 2, 1, as on the Yak
    cyl = e.cyl
    for i, x in enumerate(cyl):
        d = (0, .042, -.042, .042, -.042, 0)[i]; w = side(x+.08, SL, 0)-e.bp(1, e.wide, e.port)[0]
        e.cyl = [x]; e.stubs(m, path=((-.02, 0, 0), (.6*w, .012+.4*d, 0), (w+.028, .045+.85*d, -.012), (w+.085, .128+d, -.040)))
    e.cyl = cyl
stubs(y)
e.crankcase(y, .85, 1.95, [(.85, .30), (1.00, .50), (1.35, .92), (1.50, 1), (1.85, 1), (1.95, .8)], pan=((.175, -.10), (.13, -.23), (.05, -.29)))
G = [(.675, .105, .105, .105), (.682, .155, .150, .24), (.72, .195, .190, .36), (.80, .222, .212, .425), (.86, .230, .215, .44)]                             # tall reduction gear case: round above, reaching down to the crankshaft
skin(y, [(x, egg(w, t, b, 0, 2, 2.3, 28)) for x, w, t, b in G], V12.SUMP, True); cap(y, .675, egg(.105, .105, .105, 0, 2, 2, 28), ROUND)
cap(y, .86, egg(*G[-1][1:], 0, 2, 2.3, 28), V12.SUMP, False)
# ---- the rest of it on the shared sheet
c, b = Mesh(L), Mesh(L)
b.lathe('steel', [(.53, .0), (.53, .058), (.675, .058)], 14); b.lathe('steel', [(.64, .058), (.645, .092), (.677, .092)], 20); b.bolts(.644, .076, 10, .007); b.bolts(.700, .165, 12, .008)
for a in (30, 90, 150): b.box('cast', .74, .185, a, (.022, .05, .13), .006)                                                                                 # ribs on the gear case
for s in (1, -1): b.cyl('cast', .76, *sq(s*.13, -.40), .042, .13, 'along', 12); b.cyl('black', .685, *sq(s*.13, -.40), .030, .03, 'along', 10)               # pump and compressor under the nose
b.pipe('iron', at((.86, 0, 0), (2.20, 0, 0)), .036, 14, 1); b.pipe('black', at((2.19, 0, 0), (2.202, 0, 0)), .030, 14, 1); b.cyl('iron', 2.08, 0, 0, .055, .16, 'along', 16)     # the cannon's tube between the banks
SU = -.22; sc = off(b, SU)
b.lathe('cast', [(1.94, .16), (1.97, .185), (2.03, .215), (2.10, .218), (2.105, .232), (2.130, .232), (2.135, .212), (2.18, .19), (2.21, .13), (2.24, .12)], 30, at=sc)              # supercharger
for k in range(22): t = 2*math.pi*k/22; b.box('iron', 2.104, *sq(.224*math.cos(t), SU+.224*math.sin(t)), (.013, .013, .014), .002)
b.pipe('iron', at((2.22, 0, SU), (2.31, 0, SU-.02), (2.31, 0, SU-.18)), .092, 14, 3); b.box('cast', 2.31, *sq(0, -.47), (.22, .13, .15), .02); b.box('dark', 2.31, *sq(0, -.537), (.18, .012, .11), .003)       # intake elbow opening downwards
CARB = [(e.cyl[i]+e.cyl[i+1])/2 for i in (0, 2, 4)]
for s in (1, -1):
    b.pipe('iron', at((2.04, s*.13, -.36), (2.03, s*.27, -.31), (1.90, s*.300, -.155), (.98, s*.295, -.140)), .046, 12, 4); b.cyl('iron', .975, *sq(s*.295, -.140), .050, .03, 'along', 12)                      # air from the supercharger along each side
    for x in CARB:                                       # three carburettors a side, each feeding two cylinders
        b.box('cast', x, *sq(s*.300, -.045), (.085, .095, .115), .012); b.cyl('brass', x+.03, *sq(s*.335, -.035), .020, .035, 'along', 8); b.box('steel', x, *sq(s*.300, -.098), (.10, .012, .12), .003)
        for d in (-1, 1): b.pipe('iron', at((x+d*.02, s*.285, .0), (x+d*.055, s*.275, .035), (x+d*.085, s*.245, .062)), .026, 9, 2)
        b.pipe('copper', at((x+.02, s*.345, -.055), (x+.04, s*.355, -.10), (x+.08, s*.352, -.185)), .006, 5, 2)
    b.pipe('copper', at((1.02, s*.352, -.190), (1.95, s*.352, -.190)), .008, 6, 1)                                                                          # fuel rail
    p = e.bp(s, 0, .50); b.cyl('steel', 1.935, *sq(*p), .062, .07, 'along', 14); b.cyl('black', 1.995, *sq(*p), .056, .07, 'along', 14)                     # camshaft drive with the ignition distributor
    for k in range(6): t = math.pi*k/3; q = (p[0]+.036*math.cos(t), p[1]+.036*math.sin(t)); b.pipe('black', at((2.02, *q), (2.06, *q), (2.07, q[0]*.93, q[1]-.05), (1.95, *e.bp(s, e.skirt+.03, .42))), .005, 4, 2)
    b.cyl('steel', .845, *sq(*p), .040, .04, 'along', 12)
    b.pipe('red', at((2.05, s*.10, -.42), (1.95, s*.215, -.36), (1.89, s*.232, -.15), (1.87, s*.225, -.02)), .020, 8, 3)                                     # coolant in at the back
    b.pipe('iron', at((.84, *e.bp(s, -.02, .43)), (.79, *e.bp(s, -.02, .43)), (.77, s*.10, .235), (.84, s*.03, .235)), .020, 8, 3)                           # coolant out at the front
    b.pipe('iron', at((.98, s*.055, .055), (1.86, s*.055, .055)), .010, 6, 1)
    for x in e.cyl[::2]: b.pipe('iron', at((x, s*.055, .055), (x, s*.115, .105)), .007, 5, 1)
b.pipe('iron', at((.84, 0, .235), (1.02, 0, .235), (1.06, 0, .16), (1.86, 0, .13)), .022, 8, 3); b.cyl('steel', .84, *sq(0, .235), .045, .07, 'along', 14)
b.cyl('black', 1.72, *sq(0, .105), .062, .24, 'along', 16)              # generator in the V
b.cyl('steel', 1.86, *sq(0, .105), .050, .05, 'along', 14); b.cyl('cast', 2.03, *sq(0, -.45), .070, .11, 'along', 14); b.cyl('iron', 2.03, *sq(0, -.53), .030, .06, 'out', 10)                                      # coolant pump
b.cyl('brass', 2.24, *sq(.16, -.42), .030, .09, 'out', 10); e.leads(b)
# engine mount
for s in (1, -1):
    b.pipe('iron', at((L-.04, s*.36, -.27), (2.10, s*.325, -.285), (1.80, s*.262, -.285), (1.02, s*.255, -.285)), .022, 8, 2)
    b.pipe('iron', at((L-.04, s*.32, -.58), (1.78, s*.262, -.30)), .019, 8, 1); b.pipe('iron', at((L-.04, s*.36, -.27), (2.12, s*.29, -.44)), .014, 6, 1)
    for x in (1.10, 1.78): b.box('iron', x, *sq(s*.245, -.275), (.06, .07, .09), .01)
    for u, w_ in ((-.27, .36), (-.58, .32)): b.box('iron', L-.025, *sq(s*w_, u), (.09, .09, .05), .008)
    b.pipe('iron', at((L-.06, s*.36, -.27), (L-.06, s*.32, -.58)), .014, 6, 1)
b.pipe('iron', at((L-.06, .32, -.58), (L-.06, -.32, -.58)), .014, 6, 1)
c.lathe('dark', [(.527, .28), (.5275, 0)], 24)           # always there, hidden behind the spinner

# ---- cowl
def front(w, sec):
    top = lambda x, s, o=.004: crown(ring if x < XF else sec, x, s)+o; paint = patch('cooler')
    cap(w, X0+.0005, ring(X0), plain('iron'))
    X = [.885, .90, .93]+[.93+1.10*i/7 for i in range(1, 8)]+[2.075, 2.10]; H = [.35, .75, 1]+[1]*7+[.75, .35]
    for s in (1, -1):                                    # dark slot with a raised rim, stubs come out of it
        skin(w, [(x, [(s*side(x, SL+z*h), SL+z*h) for z in (-.044, 0, .044)]) for x, h in zip(X, H)], plain('black'))
        for z in (.047, -.047): w.pipe('iron', at(*[(x, s*side(x, SL+z*h, .002), SL+z*h) for x, h in zip(X, H)]), .006, 4, 1)
    X = [.68, .70, .75, .90, 1.05, 1.18, 1.215]; H = [.3, .8, 1, 1, 1, .8, .3]; S = .215                                                                    # groove of the machine gun, left side only, its blast tube in it
    skin(w, [(x, [(S+z*h, top(x, S+z*h)) for z in (-.032, 0, .032)]) for x, h in zip(X, H)], plain('black'))
    for z in (-.034, .034): w.pipe('iron', at(*[(x, S+z*h, top(x, S+z*h, .001)) for x, h in zip(X, H)]), .005, 4, 1)
    w.pipe('iron', at((.86, S, top(.86, S, -.004)), (1.20, S, top(1.20, S, -.004))), .016, 8, 1); w.cyl('black', .858, *sq(S, top(.86, S, -.004)), .010, .006, 'along', 8)
    n, m = 8, 8; bx = lambda i: 1.88+.47*(i/n); bw = lambda i: .055*(math.sin(math.pi*(i/n)**.6))**.8 if 0 < i < n else 0                                  # teardrop over the gun's breech
    skin(w, [(bx(i), [(S+bw(i)*q, top(bx(i), S+bw(i)*q, -.004)+.034*(bw(i)/.055)*(1-q*q)) for q in (-1+2*j/m for j in range(m+1))]) for i in range(n+1)], plain('paint'))
    # oil cooler under the nose: x, half width, height of its bottom, how far its upper part lags behind the lip. The upper edges lie inside the cowl.
    I = [(.921, .196, -.636, .19), (.923, .203, -.652, .19), (.937, .208, -.670, .17), (.985, .214, -.690, .12), (1.10, .224, -.712, .05), (1.25, .230, -.721, 0), (1.50, .234, -.722, 0), (1.66, .234, -.721, 0)]; N = 20
    def tub(x, a, z, lag, t=-.44, n=5.):                 # points (x, side, up) from the left edge round below to the right one
        P = []
        for i in range(N+1): c, s = math.cos(math.pi*i/N), math.sin(math.pi*i/N); u = t-(t-z)*s**(2/n); P.append((x+lag*(u-z), a*math.copysign(abs(c)**(2/n), c)*(1+.10*(1-s**(2/n))), u))
        return P
    T = [tub(*q) for q in I]; D_ = [0]
    for p, q in zip(T, T[1:]): D_.append(D_[-1]+math.dist(p[N//2], q[N//2]))
    G = [0]
    for p, q in zip(T[5], T[5][1:]): G.append(G[-1]+math.dist(p, q))
    tex = lambda i, r: (paint[0]+(paint[1]-paint[0])*G[i]/G[-1], paint[2]+(paint[3]-paint[2])*min(1, D_[r]/.80))
    def strip(A, B, uv_, inwards=False):
        for i in range(N):
            P = [(pt(w, *A[i]), uv_(i, 0)), (pt(w, *B[i]), uv_(i, 1)), (pt(w, *B[i+1]), uv_(i+1, 1)), (pt(w, *A[i+1]), uv_(i+1, 0))]; f = (P[2][0]-P[0][0]).cross(P[3][0]-P[1][0]); c = sum((p for p, _ in P), V((0, 0, 0)))/4
            (f.z < 0 if inwards == 'lip' else (f.dot(V((c.x, c.y+.52, 0))) < 0) != inwards) and P.reverse(); w.quad([p for p, _ in P], [t for _, t in P])
    for r in range(len(T)-1): strip(T[r], T[r+1], lambda i, e, r=r: tex(i, r+e))
    lip, deep = tub(.918, .186, -.632, .19), tub(1.06, .182, -.640, .10); dark = lambda i, e: Skin.sw('dark', .2+.6*i/N, .3+.4*e)
    strip(T[0], lip, lambda i, e: Skin.sw('paint', .2+.6*i/N, .3+.4*e), 'lip'); strip(lip, deep, dark, True)
    a, b_, c_, d = patch('matrix'); P = [pt(w, 1.05, q, u) for q, u in ((-.19, -.645), (.19, -.645), (.19, -.47), (-.19, -.47))]; f = (P[2]-P[0]).cross(P[3]-P[1]); q = [(a, d), (b_, d), (b_, c_), (a, c_)]      # the radiator's face
    f.z < 0 and (P.reverse(), q.reverse()); w.quad(P, q)
    cap(w, 1.66, [(q, u) for _, q, u in T[-1]], plain('black'), False)
w = Skin(L); w.wrap('cowl', FRONT, ring); front(w, flare); w.wrap('cowl', [XF, 2.18, 2.25, 2.32, 2.39, 2.45, L], flare); cap(w, L, flare(L), patch('end'), False)

# ---- nacelles: the same front with a long tail, to hang on a wing
def nacelle(lift):
    """lift = height of the tail tip: .27 keeps the top nearly straight and sweeps the belly up, -.135 is straight."""
    n = Skin(L); sec = tail(lift); n.wrap('nacelle', FRONT, ring); front(n, sec); n.wrap('nacelle', [XF, 2.42, 2.74, 3.04, 3.28, 3.54, 3.76, 3.94, 4.08, 4.17, 4.23, TAIL-.0001], sec); return n, sec
n, ring1 = nacelle(.27); z, ring0 = nacelle(-.135)

# ---- propeller: hollow spinner
h, sp = Mesh(L), Skin(L); sp.spinner()
h.lathe('steel', [(.02, BORE), (.004, BORE+.005)], 18); h.lathe('dark', [(.34, 0), (.34, BORE-.004), (.02, BORE)], 18); h.lathe('steel', [(BACK, RS), (.521, .296), (.523, .05)], 40)
for k in range(3): h.cyl('dark', XP, .262, 90+120*k, .088, .040, 'out', 16); h.cyl('steel', XP, .275, 90+120*k, .066, .05, 'out', 14)
p = Mesh(L); pitch = lambda r: math.degrees(math.atan(.75*RP*math.tan(math.radians(27))/r))
blades(p, XP, RP, 3, [(r, ch, t, min(60, pitch(r))) for r, ch, t in ((.24, .110, .100), (.36, .128, .082), (.50, .168, .060), (.68, .220, .044), (.88, .250, .032), (1.08, .243, .023), (1.25, .212, .017), (1.38, .162, .012), (1.46, .098, .009), (RP, .030, .006))], tex=(.501, .999, 513, 577, 62))
q = Mesh(L); disc(q, XP, RP, tex=(256, 768, 249.856))

O = {}
for m, k in ((c, 'Core'), (b, 'Bare'), (w, 'Cowl'), (n, 'AltCowl'), (z, 'StraightCowl')): O[k] = m.obj(k, mat if k in ('Core', 'Bare') else cowlmat, root)
O['Cylinders'] = y.obj('Cylinders', mymat, root)         # always shown: the stubs belong to every look, the cowl hides the rest
hold = empty('PropAnim', parent=root); spin = empty('PropSpin', parent=hold)
O['Hub'] = h.obj('Hub', mat, spin); O['Spinner'] = sp.obj('Spinner', cowlmat, spin); O['Blades'] = p.obj('Blades', mymat, spin); O['Blur'] = q.obj('Blur', blurmat, spin)
for k, o in O.items(): print(k, len(o.data.polygons), 'tris')
# what is always shown must fit inside the cowl, except the stubs
out = {}
for v in y.v:
    x = L/2-v.z; f = inside(x, v.x, v.y)
    if f > .985: out[(round(x, 1), round(v.x, 2), round(v.y, 2))] = round(f, 2)
print('sticks out', len(out), {k: f for k, f in out.items() if not (.02 < k[2] < .14)})
# attachment surfaces. The propeller blades have none, so they cannot hit anything.
R = lambda f, *X, n=16: [pt(c, x, *p) for x in X for p in f(x)[::48//n]]
hull(O['Core'], 'CoreHull1', [(.0, .05), (.10, .138), (.24, .219), (.38, .279), (BACK, RS)], L, 14)
hull(O['Bare'], 'BareHull1', [pt(c, x, *p) for x, w_, t, d in G[1:] for p in egg(w_, t, d, 0, 2, 2.3, 16)], L)
top = [e.bp(s, *a) for s in (1, -1) for a in ((.095, .505), (.091, .562), (.058, .582), (-.058, .582))]+[(s*.355, -.06) for s in (1, -1)]+[(s*.35, -.19) for s in (1, -1)]
hull(O['Bare'], 'BareHull2', [pt(c, x, *a) for x in (.86, 1.95) for a in top]+[pt(c, x, s*a, u) for x, a, u in ((.90, .13, -.45), (1.45, .06, -.57), (1.90, .06, -.57)) for s in (1, -1)], L)
hull(O['Bare'], 'BareHull3', [pt(c, x, s*a, u) for x, a, u in ((1.95, .30, .22), (2.05, .30, .20), (L, .36, -.23), (L, .32, -.62), (1.95, .30, -.32), (1.95, .06, -.56)) for s in (1, -1)], L)
for o, k, g in (('Cowl', 'CowlHull', flare), ('AltCowl', 'AltHull', ring1), ('StraightCowl', 'StraightHull', ring0)):
    hull(O[o], k+'1', R(ring, X0, .75, .953, 1.517, XF), L)
    if o == 'Cowl': hull(O[o], k+'2', R(g, XF, 2.24, 2.38, L), L)
    else: hull(O[o], k+'2', R(g, XF, 2.74, 3.28), L)
    if o != 'Cowl': hull(O[o], k+'3', R(g, 3.28, 3.76, 4.08, 4.23, TAIL-.0001), L)
for s in (1, -1): empty('exhaustTransform', (s*.52, .07, L/2-1.97), 180, root)
f = sys.argv[1]+'/vk105.mu'; finish(root, L, f, XP); animate(f, 'vk105')
