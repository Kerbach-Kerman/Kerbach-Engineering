"""Rolls-Royce Merlin 61 with the Spitfire IX's four-blade propeller and spinner. Usage: python merlin.py OUTDIR
Needs kerbach_merlin.png (v12_sheet.py) and kerbach_merlin_cowl.png (merlin_sheet.py) next to the shared sheet. Heights are measured from the propeller line.
The tip of the spinner is at x = .22 and the firewall at 2.95: the engine was first built 22 cm too long and got shorter at the nose, so that its attach points stayed. Cowl sections are in merlin_cowl.py.
Engine 2.25 m long, 0.78 m wide; propeller 3.28 m (10 ft 9 in). Looks are the same as the R-1830's, and the P-51D's cowl (us_cowls.py)."""
import sys
from merlin_cowl import *
XP, RP, S, D = .72, 1.6385, .09, -.065                   # propeller; the engine sits S further back and D higher than its numbers below say
root, mat = start('merlin'); mymat = own_mat('kerbach_merlin', 'KSP/Specular', 'kerbach_merlin'); cowlmat = own_mat('kerbach_merlin_cowl', 'KSP/Bumped Specular', 'kerbach_merlin_cowl', True); blurmat = own_mat('kerbach_merlin_blur', 'KSP/Alpha/Translucent', 'kerbach_merlin')
e = V12(L, x0=1.07, pitch=.154, crank=-.17+D)
NARROW = .94; BOX, ROUND = own(416, 512, 256, 512), own(416, 512, 512, 768)

# ---- always shown, on the engine's own picture: block, crankcase, stubs, intercooler
y = Mesh(L); e.blocks(y); e.stubs(y, ((-.02, 0, 0), (.038, .010, -.016), (.080, .055, -.036), (.105, .140, -.046)), ((.028, .032), (.030, .036), (.028, .044), (.024, .050)))
e.crankcase(y, 1.00, 2.10, [(1.00, .45), (1.20, .62), (1.55, .95), (1.70, 1), (2.02, 1), (2.10, .7)])
Q = [(.15, .20+D), (.15, .455+D), (-.15, .455+D), (-.15, .20+D)]
for a, b_ in zip(Q, Q[1:]): e.wall(y, 2.085, 2.30, [a, b_], (0, .33), BOX)
cap(y, 2.085, Q, BOX); cap(y, 2.30, Q, BOX, False)
for s in (1, -1): block(y, 2.045, 2.12, [e.bp(s, a, h) for a, h in ((.075, .34), (.075, .57), (-.075, .57), (-.075, .34))], V12.SUMP, V12.END)                # camshaft drives behind the heads

# ---- always shown, on the shared sheet: gear case, supercharger, plumbing
c = Mesh(L); shaft = off(c, 0); sc = off(c, -.08)
c.lathe('steel', [(.60, 0), (.60, .058), (.85, .058)], 14)
G = [(.835, .115, 0), (.840, .165, 0), (.875, .205, 0), (.94, .212, -.015), (1.01, .222, -.05)]                                                             # reduction gear case, sagging towards the crankshaft
skin(c, [(x, oval(r, r+u, r-u-u*.6, u, 2, 28)) for x, r, u in G], main('steel'), True); cap(c, .835, oval(.115, .115, .115, 0, 2, 28), flat('iron'))
c.bolts(.868, .188, 18, .009); c.bolts(.838, .135, 10, .008)
for s, u in ((.15, -.25), (-.16, -.24)): c.cyl('cast', .93, *sq(s, u), .048, .13, 'along', 12)                                                              # governor and pump under the nose
c.cyl('black', .86, *sq(-.16, -.24), .034, .10, 'along', 10); drop = len(c.v)      # all that follows hangs on the crankcase
c.lathe('steel', [(2.09, .16), (2.15, .215), (2.24, .262), (2.29, .270), (2.295, .292), (2.325, .292), (2.33, .268), (2.42, .262), (2.425, .280), (2.45, .280), (2.455, .245), (2.52, .225), (2.555, .15), (2.60, .14), (2.605, 0)], 30, at=sc)       # two-stage supercharger
for x, r, n in ((2.294, .281, 26), (2.424, .271, 24)):
    for k in range(n): t = 2*math.pi*k/n; f = c.frame(x, *sq(r*math.cos(t), -.08+r*math.sin(t))); q = [f@V((.008*a, .008*b, .008)) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]; c.quad(q, [c.sw('iron', .5+.1*a, .5+.1*b) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
c.pipe('iron', at((2.40, .10, .13), (2.42, .06, .28), (2.40, 0, .37), (2.28, 0, .37)), .068, 12, 3)                                                       # air trunk up to the intercooler
c.pipe('iron', at((2.57, 0, -.08), (2.66, 0, -.12), (2.66, 0, -.34)), .085, 12, 3); c.box('cast', 2.62, *sq(0, -.40), (.24, .14, .17), .02); c.box('dark', 2.62, *sq(0, -.475), (.19, .012, .12), .003)      # intake elbow and carburettor
for s in (1, -1):
    c.cyl('black', 2.10, *sq(s*.235, .035), .058, .13, 'along', 14); c.cyl('black', 2.02, *sq(s*.255, .02), .040, .06, 'along', 12)                           # magnetos
    c.cyl('steel', 1.055, *sq(s*.155, .345), .030, .07, 'along', 12); c.cyl('black', 1.018, *sq(s*.155, .345), .022, .02, 'along', 10)                        # covers in front of the camshafts
    c.pipe('iron', at((2.07, s*.10, -.38), (1.92, s*.20, -.32), (1.84, s*.245, -.10), (1.80, s*.232, .03)), .020, 7, 3)                                       # coolant into the blocks
    c.pipe('iron', at((1.05, s*.10, .33), (1.00, s*.12, .26), (1.00, s*.19, .12), (.97, s*.20, .04)), .011, 6, 2)
    c.pipe('copper', at((1.10, s*.062, .335), (2.03, s*.062, .335)), .012, 6, 1)                                                                              # coolant rail in the V
    for x in e.cyl[::2]: c.pipe('copper', at((x, s*.062, .335), (x, s*.13, .372)), .008, 5, 1)
    for x in (1.30, 1.92): c.box('cast', x, *sq(s*.215, -.165), (.10, .05, .09), .01)                                                                         # engine feet
c.cyl('cast', 2.08, *sq(0, -.40), .070, .10, 'along', 14); c.cyl('iron', 2.08, *sq(0, -.475), .030, .06, 'out', 10)                                          # coolant pump
skin(c, [(1.08, [(.075, .10), (.075, .215), (.045, .245), (-.045, .245), (-.075, .215), (-.075, .10)]), (2.09, [(.075, .10), (.075, .225), (.045, .255), (-.045, .255), (-.075, .225), (-.075, .10)])], main('alu')); cap(c, 1.08, [(.075, .10), (.075, .215), (.045, .245), (-.045, .245), (-.075, .215), (-.075, .10)], flat('iron'))      # inlet trunk in the V
c.cyl('blue', 1.40, *sq(.262, -.085), .062, .26, 'along', 16); c.cyl('steel', 1.575, *sq(.262, -.085), .054, .09, 'along', 14); c.cyl('iron', 1.68, *sq(.250, -.085), .032, .13, 'along', 10)            # generator, on the left
c.cyl('steel', 1.98, *sq(-.265, -.10), .042, .16, 'along', 12); c.pipe('brass', at((1.95, -.25, -.20), (1.75, -.24, -.27), (1.40, -.20, -.30), (1.20, -.17, -.26)), .010, 6, 2)
c.pipe('red', at((2.13, .10, -.36), (2.30, .22, -.36), (2.52, .20, -.36), (2.60, .11, -.38)), .018, 7, 3)
e.leads(c)

c.v = [v+V((0, D if i >= drop else 0, 0)) for i, v in enumerate(c.v)]
for m in (y, c): m.v = [v-V((0, 0, S)) for v in m.v]
y.v = [V((v.x*NARROW, v.y, v.z)) for v in y.v]           # the real heads just fit between the cowl's sides
e.x0 += S; e.x1 += S; e.cyl = [x+S for x in e.cyl]

# ---- shown without the cowl: the engine mount
b = Mesh(L)
for s in (1, -1):
    b.pipe('iron', at((L-.04, s*.40, -.19), (2.29, s*.335, -.20), (2.01, s*.272, -.20), (1.37, s*.255, -.20)), .022, 8, 2)
    b.pipe('iron', at((L-.04, s*.36, -.52), (2.02, s*.272, -.21)), .019, 8, 1); b.pipe('iron', at((L-.04, s*.40, -.19), (2.40, s*.36, -.355)), .014, 6, 1)
    for x in (1.39, 2.01): b.box('iron', x, *sq(s*.25, -.19), (.07, .07, .09), .01)
    for u, w in ((-.19, .40), (-.52, .36)): b.box('iron', L-.025, *sq(s*w, u), (.09, .09, .05), .008)
b.pipe('iron', at((L-.06, .36, -.52), (L-.06, -.36, -.52)), .014, 6, 1); b.pipe('iron', at((L-.06, .40, -.19), (L-.06, .36, -.52)), .014, 6, 1); b.pipe('iron', at((L-.06, -.40, -.19), (L-.06, -.36, -.52)), .014, 6, 1)
b.v = [v+V((0, D, 0)) for v in b.v]

# ---- cowl: round behind the spinner, slim along the engine with a deep chin; the flat end is a 1.25 m circle
def front(w, sec):
    cap(w, X0+.0005, ring(X0), plain('iron'))
    for s in (1, -1):                                    # dark slot the stubs come out of, lying on the skin
        up = e.bp(s, e.wide, e.port)[1]-.022; X = [S+x for x in [1.095, 1.12]+[1.12+.94*i/6 for i in range(1, 7)]+[2.085]]
        edge = lambda x, u, o=.004: (s*(reach(x, u)+o), u)
        S_ = [(x, [edge(x, up-.050*h), edge(x, up, .007), edge(x, up+.040*h)]) for x, h in zip(X, [.45]+[1]*7+[.45])]; skin(w, S_, plain('black'))
        for z in (.052, -.062): w.pipe('iron', at(*[(x, *edge(x, up+z, .002)) for x in X]), .006, 4, 1)
    # air intake with its filter housing under the belly: x, half width, depth below the skin. Length and depth off the drawing, the width is an estimate; it closes at the flat end
    I = [(1.745, .125, .118), (1.765, .140, .142), (1.82, .150, .165), (1.93, .155, .182), (2.10, .155, .190), (2.35, .150, .180), (2.55, .138, .150), (2.72, .118, .105), (2.85, .092, .055), (2.93, .070, .004)]
    N = 16; belly = lambda x: sec(x)[36][1] if x > XF else ring(x)[36][1]
    def tub(x, a, d, top=.05, n=2.7):                    # from the left edge round below to the right one; the edges lie inside the cowl
        u = belly(x)+top; H = u-belly(x)+d; return [(a*math.copysign(abs(math.cos(q))**(2/n), math.cos(q)), u-H*math.sin(q)**(2/n)) for q in (math.pi*i/N for i in range(N+1))]
    u0, u1, v0, v1 = patch('intake'); skin(w, [(x, tub(x, a, d)) for x, a, d in I], (u0, u1, v0, v1))
    x, a, d = I[0]; out, lip, deep = tub(x, a, d), tub(x-.004, a-.016, d-.016, -.010), tub(x+.16, a-.030, d-.030, -.012); eye = V((0, belly(x)-d/2, 0))
    for A, B, xa, xb, c_ in ((out, lip, x, x-.004, 'paint'), (lip, deep, x-.004, x+.16, 'dark')):       # rounded lip, then the duct behind it, seen from inside
        for i in range(N):
            P = [pt(w, xa, *A[i]), pt(w, xb, *B[i]), pt(w, xb, *B[i+1]), pt(w, xa, *A[i+1])]; f = (P[2]-P[0]).cross(P[3]-P[1]); m_ = sum(P, V((0, 0, 0)))/4
            (f.z < 0 if c_ == 'paint' else f.dot(V((eye.x-m_.x, eye.y-m_.y, 0))) < 0) and P.reverse(); w.quad(P, [Skin.sw(c_, .2+.6*(k > 1), .2+.6*(k in (1, 2))) for k in range(4)])
    for A, xa, c_ in ((deep, x+.16, 'black'),): cap(w, xa, A, plain(c_))
    roof = [lip[0], lip[-1], deep[-1], deep[0]]; P = [pt(w, x-.004, *roof[0]), pt(w, x-.004, *roof[1]), pt(w, x+.16, *roof[2]), pt(w, x+.16, *roof[3])]; (P[2]-P[0]).cross(P[3]-P[1]).y > 0 and P.reverse(); w.quad(P, [Skin.sw('dark', .2+.6*(k > 1), .5) for k in range(4)])
w = Skin(L); w.wrap('cowl', FRONT, ring); front(w, flare); w.wrap('cowl', [XF, 2.30, 2.42, 2.55, 2.70, 2.83, L], flare); cap(w, L, flare(L), patch('end'), False)

# ---- nacelles: the same front with a long tail, to hang on a wing
def nacelle(lift):
    n = Skin(L); sec = tail(lift); n.wrap('nacelle', FRONT, ring); front(n, sec); n.wrap('nacelle', [XF, 2.45, 2.75, 3.06, 3.36, 3.64, 3.92, 4.16, 4.36, 4.52, 4.62, 4.68, 4.6999], sec); return n, sec
n, ring1 = nacelle(.30); z, ring0 = nacelle(-.06)

# ---- propeller
h, sp = Mesh(L), Skin(L); sp.spinner(); h.lathe('steel', [(BACK, RS), (BACK+.005, RS-.01), (BACK+.007, .06)], 40)
for k in range(4): h.cyl('dark', XP, .272, 90+90*k, .098, .036, 'out', 16); h.cyl('steel', XP, .292, 90+90*k, .064, .05, 'out', 14)
p = Mesh(L); pitch = lambda r: math.degrees(math.atan(.75*RP*math.tan(math.radians(27))/r))
blades(p, XP, RP, 4, [(r, ch, t, min(62, pitch(r))) for r, ch, t in ((.27, .105, .100), (.40, .150, .078), (.56, .215, .055), (.78, .258, .040), (1.02, .272, .029), (1.24, .255, .021), (1.42, .212, .015), (1.55, .150, .011), (1.61, .090, .009), (RP, .030, .006))], tex=(.501, .999, 513, 577, 62))
q = Mesh(L); disc(q, XP, RP, tex=(256, 768, 249.856))

# ---- the P-51D's cowl with its larger spinner, a fifth look (us_cowls.py)
import us_cowls
us, u, su = us_cowls.mustang(L); usmat = own_mat('kerbach_mustang_cowl', 'KSP/Bumped Specular', 'kerbach_mustang_cowl', True)

O = {}
for m, k in ((c, 'Core'), (b, 'Bare'), (w, 'Cowl'), (n, 'AltCowl'), (z, 'StraightCowl')): O[k] = m.obj(k, mat if k in ('Core', 'Bare') else cowlmat, root)
O['Cylinders'] = y.obj('Cylinders', mymat, root)
hold = empty('PropAnim', parent=root); spin = empty('PropSpin', parent=hold)
O['ExtraCowl'] = u.obj('ExtraCowl', usmat, root); O['SpinnerUS'] = su.obj('SpinnerUS', usmat, spin); O['Hub'] = h.obj('Hub', mat, spin); O['Spinner'] = sp.obj('Spinner', cowlmat, spin); O['Blades'] = p.obj('Blades', mymat, spin); O['Blur'] = q.obj('Blur', blurmat, spin)
for k, o in O.items(): print(k, len(o.data.polygons), 'tris')
# everything always shown must fit inside the cowl, except the stubs
for name, m in (('Core', c), ('Cylinders', y)):
    out = {}
    for v in m.v:
        x = L/2-v.z
        if x < BACK+.03: continue
        f = inside(x, v.x, v.y)
        if f > .985: out[(round(x, 1), round(v.x, 2), round(v.y, 2))] = round(f, 2)
    print('sticks out', name, len(out), dict(list(out.items())[:400 if name == 'Core' else 12]))
# attachment surfaces. The propeller blades have none, so they cannot hit anything.
R = lambda f, *X, n=18: [pt(c, x, *p) for x in X for p in f(x)[::max(1, 48//n)]]
hull(O['Core'], 'CoreHull1', [(max(x, TIP), max(r, .02)) for x, r in SPIN[::2]], L, 14); hull(O['Core'], 'CoreHull2', [(S+x, r) for x, r in ((.835, .165), (.875, .205), (1.01, .222))], L)
top = [(e.bp(s, *a)[0]*NARROW, e.bp(s, *a)[1]) for s in (1, -1) for a in ((.105, .505), (.102, .575), (.072, .600), (-.072, .600))]+[(s*.205, -.17+D) for s in (1, -1)]+[(s*.12, -.36+D) for s in (1, -1)]
hull(O['Bare'], 'BareHull1', [pt(c, x, *a) for x in (S+1.02, S+2.10) for a in top], L); hull(O['Bare'], 'BareHull2', [pt(c, x, a[0], a[1]+D) for x in (S+2.10, S+2.31) for a in ((.15, .455), (-.15, .455), (.28, .0), (-.28, .0), (.2, -.36), (-.2, -.36))], L)
hull(O['Bare'], 'BareHull3', [pt(c, x, a[0], a[1]+D) for x in (S+2.31, L) for a in ((.28, .16), (-.28, .16), (.40, -.19), (-.40, -.19), (.36, -.52), (-.36, -.52))], L)
for o, k, g in (('Cowl', 'CowlHull', flare), ('AltCowl', 'AltHull', ring1), ('StraightCowl', 'StraightHull', ring0)):
    hull(O[o], k+'1', R(ring, X0, 1.00, 1.134, 1.528, XF), L)
    if o == 'Cowl': hull(O[o], k+'2', R(g, XF, 2.42, 2.70, L), L)
    else: hull(O[o], k+'2', R(g, XF, 2.75, 3.36), L); hull(O[o], k+'3', R(g, 3.36, 3.92, 4.36, 4.62, 4.6999, n=16), L)
for k, X in (('ExtraHull1', (.7001, .85, 1.17, 1.60, 2.05)), ('ExtraHull2', (2.05, 2.75))): hull(O['ExtraCowl'], k, [v+V((0, 0, us_cowls.SHIFT['mustang'])) for x in X for v in (pt(u, x, *p) for p in us.ring(x)[::3])], L)
for name, m in (('Core', c), ('Cylinders', y)):          # the same check for the Mustang's cowl
    q = {(round(x, 1), round(v.x, 2), round(v.y, 2)): round(f, 2) for v in m.v for x in (L/2-v.z-.20,) if x > .70 for f in (us_cowls.inside(us.ring(x), v.x, v.y, 0),) if f > .985}; print('sticks out of the Mustang', name, len(q), dict(list(q.items())[:12]))
for s in (1, -1): empty('exhaustTransform', (s*.48, .10, L/2-1.95-S), 180, root)
f = sys.argv[1]+'/merlin.mu'; finish(root, L, f, XP)
animate(f, 'merlin')
