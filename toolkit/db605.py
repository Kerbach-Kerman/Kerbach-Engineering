"""Daimler-Benz DB 605 A with the Bf 109 G's three-blade propeller and hollow spinner. Usage: python db605.py OUTDIR
Needs kerbach_db605.png (db605_sheet.py) and kerbach_db605_cowl.png (db605_cowl_sheet.py) next to the shared sheet. y up, z = 0 the propeller's axis.
The tip of the spinner is at x = .034 and the firewall at 2.60. Cowl sections are in db605_cowl.py, off scale drawings of the Bf 109 G-6.
Upside-down V12: crankcase on top, cylinder heads at the bottom, the supercharger on the left side. The propeller shaft is hollow and lies
between the two banks, so a cannon can fire through it. Looks are the same as the R-1830's."""
import sys
from db605_cowl import *
from v12kit import own_mat
XP, RP = .447, 1.50
root, mat = start('db605'); cowlmat = own_mat('kerbach_db605_cowl', 'KSP/Bumped Specular', 'kerbach_db605_cowl', True); bladmat = radial_mat('kerbach_db605', 'KSP/Specular'); blurmat = radial_mat('kerbach_db605_blur', 'KSP/Alpha/Translucent')
for m in (bladmat, blurmat): m.mumatprop.texture.properties[0].tex = 'kerbach_db605'
def pol(x, sx, up): return x, math.hypot(sx, up), math.degrees(math.atan2(up, sx))          # square coordinates: sx = towards the aircraft's left
S_ = lambda *q: [pol(*i) for i in q]

# ---- shown with the cowl. Everything on it is given as on the real aircraft, and L_ = laid(section) puts it on the unmatched cowl
EXX = [.946+.179*i for i in range(6)]; EXU = -.132           # exhaust stubs: distance back and height
def stubs(m, sw='iron'):
    for s in (1, -1):
        for x in EXX:
            r = reach(x+.09, EXU); P = lambda dx, out, du=0: pol(x+dx, s*(r+out), EXU+du)
            m.pipe('iron', [P(.02, -.10, .006), P(.055, -.020), P(.105, .020, -.002), P(.176, .042, -.006)], .041, 8, 2); m.cyl('dark', x+.1748, *P(0, .042, -.006)[1:], .033, .006, 'along', 8)
def front(w, sec, whole):
    """What lies on the skin. sec = the section behind XF; whole = the bumps go on behind the firewall (nacelles)."""
    L_ = laid(sec); T = lambda x, s, u: pt(w, *L_(x, s, u)); mid = lambda m: V((0, 0, m.z))
    w.cap(X0+.0005, ring(X0), 'iron')
    for s in (1, -1):
        X = [.868, .885]+[.885+1.175*i/7 for i in range(1, 8)]+[2.078]                                 # dark slot the stubs come out of
        w.sheet([[T(x, s*(reach(x, u)+.004), u) for u in (-.068, -.13, -.192)] for x in X], mid, 'black')
        out = .108 if s > 0 else .066; x0, x1 = (1.06, 1.895) if s > 0 else (.96, 2.03)                 # sheet over the stubs: keeps the glare from the pilot, and on the left the heat from the air intake
        G = [[T(x, s*(reach(x, u)+o*q), u) for o, u in ((-.01, -.050), (out, -.066), (out, -.080), (-.01, -.074))] for x, q in ((x0, .30), (x0+.05, .85), (x0+.10, 1), (x1-.10, 1), (x1-.03, .85), (x1, .30))]
        w.sheet(G, lambda m: V((s*.30, -.066, m.z))); [w.face(G[k], V((0, 0, d))) for k, d in ((0, 1), (-1, -1))]
        a, d = TROUGH, .030                                                                             # the guns' muzzles at the end of the grooves, and the wall behind them
        P = lambda x, k: (lambda r: (x, s*r*math.cos(math.radians(a)), r*math.sin(math.radians(a))))(real(x, a)-k)
        w.pipe('dark', [(x, math.hypot(p, q), math.degrees(math.atan2(q, p))) for x, p, q in (P(1.94, d), P(1.72, d+.004))], .019, 8, 1); w.cyl('dark', 1.718, *pol(0, *P(1.72, d+.004)[1:])[1:], .023, .05, 'along', 10)
        for x0, u in ((.647, .040), (1.006, .055)):                                                     # small intakes that cool the plugs
            G = [[T(x0+.130*q, s*(reach(x0+.130*q, u+.058*f*t)+(-.004 if abs(t) == 1 else .036*f*math.sqrt(1-t*t))), u+.058*f*t) for t in (-1, -.8, -.4, 0, .4, .8, 1)] for q in (0, .15, .4, .7, 1) for f in (max(.02, math.sqrt(1-q*q)),)]
            w.sheet(G, lambda m: V((s*.30, u, m.z-.03))); o = [v+V((0, 0, .001)) for v in G[0]]; c = V((0, 0, 0))
            for v in o: c += v/len(o)
            w.face([c+(v-c)*.86+V((0, 0, .001)) for v in o], V((0, 0, 1)), 'black'); w.face(o, V((0, 0, 1)))
        for back in (0, 1)[:1+whole]:                                                                   # the bumps over the breeches
            nt, ns = 18, 8; G = []
            for i in range(nt+1):
                t = i/nt; G.append([])
                for j in range(ns+1): q = math.sin(math.pi/2*j/ns); an, h = bump(t, q); x = L+(.205 if back else -.335)*q*bump_end(t); r = (real(x, an) if whole and x > L else fitted(x, an))+h-(.004 if i in (0, nt) or j == ns else 0); G[-1].append(T(x, s*r*math.cos(math.radians(an)), r*math.sin(math.radians(an))))
            w.sheet(G, lambda m: V((s*.20, .30, m.z)))
            if not whole: e = [g[0] for g in G]; c = pt(w, L, s*.05, .10); [w.face([e[i], e[i+1], e[i+1].lerp(c, .3), e[i].lerp(c, .3)], V((0, 0, -1)), 'iron') for i in range(nt)]
    # supercharger's air intake, left side only: distance back, inner and outer edge, half height
    I = [(1.924, .488, .726, .108), (1.945, .486, .732, .112), (2.03, .470, .728, .106), (2.055, .400, .722, .104), (2.13, .390, .698, .095), (2.25, .380, .630, .073), (2.36, .370, .553, .048), (2.46, .365, .490, .027), (2.555, .360, .432, .006)]
    n = 18; E = lambda x, a, b, h, k=0: [T(x, (a+b)/2+(b-a-2*k)/2*math.copysign(abs(math.cos(q))**(2/2.7), math.cos(q)), .138+(h-k)*math.copysign(abs(math.sin(q))**(2/2.7), math.sin(q))) for q in (2*math.pi*j/n for j in range(n+1))]
    G = [E(*q) for q in I]; ax = lambda m: V((max(.40, min(.607, .607-(L/2-m.z-2.05)*.40)), .138, m.z)); w.sheet(G, ax); c = lambda m: V((.607, .138, m.z))
    lip = E(I[0][0]-.004, *I[0][1:], .010); deep = E(2.03, *I[0][1:], .014); w.sheet([lip, G[0]], lambda m: m+V((0, 0, -1))); w.sheet([lip, deep], c, 'dark', -1); w.face(deep[:-1], V((0, 0, 1)), 'black')
    # oil cooler under the chin: distance back, half width, lowest point
    I = [(1.40, .246, -.553), (1.43, .252, -.585), (1.47, .254, -.603), (1.55, .255, -.622), (1.70, .255, -.630), (1.90, .250, -.606), (2.03, .236, -.572), (2.10, .222, -.545), (2.155, .205, -.500)]
    n = 16; low = lambda m: V((0, -.40, m.z))
    def tub(x, a, z, k=0, top=.045, lean=0):
        r = real(x, -60); u = max(z+.02, -r*.866+top); o = []
        for q in (math.pi*j/n for j in range(n+1)): v = u-(u-z-k)*math.sin(q)**(2/3.2); o.append(T(x-lean*(1-min(1, (u-v)/(u-z))), (a-k)*math.copysign(abs(math.cos(q))**(2/4.2), math.cos(q)), v))
        return o
    G = [tub(*I[0], lean=.052)]+[tub(*q) for q in I[1:]]; w.sheet(G, low); lip = [v+V((0, 0, .004)) for v in tub(*I[0], .012, lean=.052)]; deep = tub(1.50, .246, -.553, .016)
    w.sheet([lip, G[0]], lambda m: m+V((0, 0, -1))); w.sheet([lip, deep], low, 'dark', -1); w.face(deep, V((0, 0, 1)), 'black')
w = Skin(L); w.wrap('cowl', FRONT, ring); w.wrap('cowl', BACK_X, flare); w.cap(L, flare(L), 'end', False); front(w, flare, False); stubs(w)

# ---- nacelles: the same front with a long tail, to hang on a wing
def nacelle(lift):
    n = Skin(L); sec = tail(lift); n.wrap('nacelle', FRONT, ring); n.wrap('nacelle', TAIL_X, sec); front(n, sec, True); stubs(n); return n, sec
n, ring1 = nacelle(.24); z, ring0 = nacelle(0)

# ---- propeller: hollow spinner, a cannon muzzle can sit just behind the hole
h = Mesh(L); BORE = .046
sp = Skin(L); sp.spinner(); K_ = SPIN[0][0]
h.lathe('steel', [(K_+.004, .054), (K_-.018, .052), (K_-.020, BORE)], 18); h.lathe('dark', [(.36, 0), (.36, BORE-.004), (K_-.020, BORE)], 18); h.lathe('steel', [(SPIN[-1][0], .378), (BACK, .368), (BACK+.002, .06)], 40)
for k in range(3): h.cyl('dark', XP, .325, 90+120*k, .092, .030, 'out', 16); h.cyl('steel', XP, .336, 90+120*k, .068, .05, 'out', 14)
p = Mesh(L); pitch = lambda r: math.degrees(math.atan(.75*RP*math.tan(math.radians(27))/r))
blades(p, XP, RP, 3, [(r, c, t, min(60, pitch(r))) for r, c, t in ((.27, .112, .110), (.38, .150, .088), (.52, .215, .062), (.72, .268, .042), (.95, .282, .030), (1.15, .262, .022), (1.32, .210, .016), (1.43, .140, .011), (RP, .046, .007))], tex=(0, .999, 2, 130, 124))
blur = Mesh(L); disc(blur, XP, RP, tex=(256, 768, 249.856))

# ---- the engine itself: all of it belongs to the Bare look, because the cowl is closed all round
c, b = Mesh(L), Mesh(L)
OX = [1.075+.158*i for i in range(6)]                       # cylinders, in the engine's own first measure; stretched to the real spacing below
HANG, SLIM = .95, .81
CR = .20                                                          # the crankshaft lies this far above the propeller shaft
c.lathe('steel', [(.690, .06), (.80, .06)], 16)
def place(bm, m, band, x, sx, up, t=90, uo=0.):                   # t = which way the shape's own "up" points
    a = math.radians(t); o = V((math.cos(a), math.sin(a), 0)); k = V((0, 0, 1)); f = M((o.cross(k), o, k)).transposed().to_4x4(); f.translation = V((sx, up, L/2-x)); m.add(bm, band, f, uo)
def kbox(m, band, x, sx, up, size, t=90, bev=.012, uo=0.):        # size = (across, along t, lengthways)
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=size, verts=bm.verts); bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bev, segments=1, affect='EDGES'); place(bm, m, band, x, sx, up, t, uo)
def prism(m, band, pts, x0, x1, bev=.014, uo=0.):                 # outline [(sx, up), ...] drawn out along the engine
    mid = (min(p[1] for p in pts)+max(p[1] for p in pts))/2; bm = bmesh.new(); bot = [bm.verts.new((p[0], p[1]-mid, -(x1-x0)/2)) for p in pts]; f = bm.faces.new(bot); g = bmesh.ops.extrude_face_region(bm, geom=[f]); bmesh.ops.translate(bm, vec=(0, 0, x1-x0), verts=[v for v in g['geom'] if isinstance(v, bmesh.types.BMVert)])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:]); bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bev, segments=1, affect='EDGES'); place(bm, m, band, (x0+x1)/2, 0, mid, 90, uo)
def plate(m, band, pts, sx, th, bev=.010):                        # outline [(x, up), ...] seen from the side, th thick
    bm = bmesh.new(); bot = [bm.verts.new((-th/2, u, L/2-x)) for x, u in pts]; f = bm.faces.new(bot); g = bmesh.ops.extrude_face_region(bm, geom=[f]); bmesh.ops.translate(bm, vec=(th, 0, 0), verts=[v for v in g['geom'] if isinstance(v, bmesh.types.BMVert)])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:]); bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bev, segments=1, affect='EDGES'); place(bm, m, band, L/2, sx, 0)
def turn(m, band, x, sx, up, pts, t, seg=16):                     # lathe along the direction t (degrees, seen from the front): pts = (distance along t, radius)
    a = math.radians(t); f = V((math.cos(a), math.sin(a), 0)); q = f.cross(V((0, 0, 1))); fr = M((q, V((0, 0, 1)), q.cross(V((0, 0, 1))))).transposed().to_4x4()
    if (fr@V((0, 0, 1))-f).length > .1: fr = M((-q, V((0, 0, 1)), (-q).cross(V((0, 0, 1))))).transposed().to_4x4()
    fr.translation = V((sx, up, L/2-x)); m.lathe(band, [(-d, r) for d, r in pts][::-1], seg, at=fr) if band in BANDS else None
def tube(m, sw, pts, rad, seg=7, k=3): m.pipe(sw, S_(*pts), rad, seg, k)
# crankcase, nose and gearcase
prism(b, 'cast', [(-.13, .405), (.13, .405), (.225, .33), (.262, .19), (-.262, .19), (-.225, .33)], 1.00, 2.06, .02, .1)
prism(b, 'cast', [(-.262, .20), (.262, .20), (.262, .17), (.235, .06), (.09, -.07), (-.09, -.07), (-.235, .06), (-.262, .17)], 1.00, 2.06, .02, .6)
prism(b, 'cast', [(-.11, .375), (.11, .375), (.19, .30), (.215, .17), (.20, -.03), (.12, -.15), (-.12, -.15), (-.20, -.03), (-.215, .17), (-.19, .30)], .905, 1.01, .018, .3)
b.lathe('cast', [(.745, .06), (.745, .105), (.775, .118), (.80, .165), (.86, .185), (.91, .19)], 24); b.bolts(.798, .142, 10, .009); b.bolts(.744, .085, 8, .007)
kbox(b, 'cast', 1.53, 0, .413, (.17, .02, .98), uo=.2)
for x in (1.16, 1.45, 1.74): b.cyl('steel', x, .425, 90, .030, .03, 'out', 10)
for s in (-1, 1):
    kbox(b, 'steel', 1.53, s*.262, .185, (.030, .034, 1.05), bev=.006)                                                             # flange where the case is bolted together
    for i in range(14): b.cyl('iron', 1.03+i*.077, *pol(0, s*.268, .206)[1:], .010, .014, 'out', 6)
# two banks of six, 60 degrees apart, hanging down
for s in (-1, 1):
    t = -90+s*30; d = V((math.cos(math.radians(t)), math.sin(math.radians(t)))); o = V((s*math.cos(math.radians(30)), math.sin(math.radians(30)))); P = lambda along, out=0.: (d.x*along+o.x*out, CR+d.y*along+o.y*out)
    kbox(b, 'cast', 1.53, *P(.36), (.180, .30, 1.00), t, .014, .1); kbox(b, 'alu', 1.53, *P(.565), (.225, .125, 1.03), t, .016); kbox(b, 'steel', 1.53, *P(.497), (.235, .016, 1.04), t, .005)
    kbox(b, 'black', 1.53, *P(.655), (.175, .075, 1.01), t, .026); kbox(b, 'iron', 1.53, *P(.625), (.205, .014, 1.03), t, .004)
    for i, x in enumerate(OX):
        x += .06; kbox(b, 'cast', x, *P(.37, .094), (.030, .24, .125), t, .010, i*.13)                                             # the water jacket bulges round each cylinder
        kbox(b, 'iron', x-.02, *P(.515, .118), (.030, .075, .110), t, .006)                                                        # exhaust flange
        r, a = pol(0, *P(.505, .13))[1:]; b.pipe('iron', [(x-.02, r-.02, a), (x-.04, r+.01, a), (x-.073, *pol(0, s*.345, EXU)[1:])], .036, 8, 2)
        for q in (-.035, .035):                                                                                                    # two spark plugs to a cylinder, leads to the conduit below them
            u = P(.585, .115); v = P(.60, .150); y = P(.645, .150); tube(b, 'white', [(x+q, *u), (x+q, *v)], .010, 6, 1); tube(b, 'black', [(x+q, *v), (x+q, *P(.62, .165)), (x+q*.8, *y)], .006, 4, 1)
        b.cyl('iron', x, *pol(0, *P(.697))[1:], .009, .016, 'out', 6)
        tube(b, 'copper', [(1.36+.052*i, s*.05, -.185), (x, s*.085, -.215), (x, *P(.53, -.112))], .006, 4, 1)                       # fuel injection lines
    tube(b, 'iron', [(1.00, *P(.645, .150)), (2.08, *P(.645, .150)), (2.16, s*.20, .10), (2.16, s*.10, .28)], .014, 6)
    # coolant header tank with its straps, and the pipes from and to it
    T = lambda x, r: (x, r); f = b.frame(1.31, *pol(0, s*.345, .055)[1:]); f = M.Translation(V((s*.345, .055, L/2-1.31))); b.lathe('paint', [(-.20, 0), (-.20, .045), (-.175, .072), (.14, .072), (.20, .060), (.34, .024), (.35, 0)], 16, v=(.10, .22), at=f)
    for x in (1.19, 1.38): b.lathe('steel', [(-.012, .073), (-.010, .078), (.010, .078), (.012, .073)], 16, at=M.Translation(V((s*.345, .055, L/2-x))))
    tube(b, 'black', [(1.12, s*.345, .055), (1.02, s*.345, .05), (.985, s*.31, -.08), (.985, *P(.565, .04)), (1.03, *P(.565, .04))], .026, 8); tube(b, 'black', [(1.62, s*.345, .055), (1.80, s*.34, .03), (2.02, s*.30, -.12), (2.12, s*.18, -.18)], .024, 8)
    # forged engine bearer from the firewall to the two rubber mounts, with its strut
    plate(b, 'alu', [(1.27, .245), (1.27, .315), (1.36, .335), (1.62, .312), (2.60, .215), (2.60, .115), (2.30, .165), (1.62, .245), (1.36, .235)], s*.315, .045); plate(b, 'alu', [(1.66, .245), (1.76, .245), (2.08, -.02), (2.60, -.27), (2.60, -.36), (2.02, -.075)], s*.335, .040)
    for x, up in ((1.315, .285), (2.03, -.02)): b.cyl('black', x, *pol(0, s*.335, up)[1:], .050, .06, 'out', 14); b.cyl('steel', x, *pol(0, s*.365, up)[1:], .026, .03, 'out', 10)
    for up in (.165, -.315): kbox(b, 'iron', 2.585, s*.325, up, (.085, .12, .03), bev=.006)
# between the banks: injection pump, manifold; behind: gear case, magneto, starter, the cannon's tube
kbox(b, 'steel', 1.49, 0, -.165, (.105, .085, .40), bev=.012); kbox(b, 'brass', 1.27, 0, -.165, (.060, .060, .05), bev=.008)
tube(b, 'black', [(1.05, 0, -.295), (2.02, 0, -.295), (2.17, .05, -.25), (2.17, .16, -.14)], .058, 10)
for i in range(6): x = OX[i]+.06; tube(b, 'black', [(x, -.115, -.285), (x, .115, -.285)], .034, 8, 1)
prism(b, 'cast', [(-.12, .36), (.12, .36), (.20, .27), (.21, .02), (.13, -.17), (-.13, -.17), (-.21, .02), (-.20, .27)], 2.05, 2.20, .018, .5)
b.lathe('cast', [(2.19, .115), (2.23, .110), (2.24, .075)], 18); b.lathe('steel', [(2.23, .058), (2.40, .058), (2.40, .046)], 16); b.lathe('dark', [(2.34, 0), (2.34, .046), (2.40, .046)][:], 16)
b.cyl('black', 2.25, *pol(0, 0, .27)[1:], .070, .14, 'along', 14); b.cyl('iron', 2.33, *pol(0, 0, .27)[1:], .045, .05, 'along', 12); kbox(b, 'black', 2.12, 0, .395, (.24, .07, .12)); 
for s in (-1, 1): b.cyl('brass', 2.12, *pol(0, s*.09, .435)[1:], .040, .03, 'out', 12)
b.cyl('steel', 2.27, *pol(0, -.15, .10)[1:], .055, .16, 'along', 12); b.cyl('red', 2.26, *pol(0, -.13, -.09)[1:], .034, .12, 'along', 10); tube(b, 'copper', [(2.30, -.13, -.09), (2.36, -.16, -.14), (2.45, -.24, -.10), (2.58, -.24, -.06)], .012, 6)
# supercharger on the left: snail housing standing on edge, round mouth with a wire guard
SC = (2.19, .02); turn(b, 'cast', SC[0], .17, SC[1], [(0, 0), (0, .15), (.02, .172), (.10, .172), (.135, .150), (.150, .115), (.20, .108), (.225, .116), (.235, .108)], 0, 24)
turn(b, 'dark', SC[0], .17, SC[1], [(.235, .108), (.16, .095), (.16, 0)], 0, 20); tube(b, 'iron', [(SC[0]-.108+.0, .395, SC[1]), (SC[0]+.108, .395, SC[1])], .005, 4, 1)
for k in range(-3, 4): e = .026*k; q = math.sqrt(.106**2-e*e); tube(b, 'iron', [(SC[0]-q, .392, SC[1]+e), (SC[0]+q, .392, SC[1]+e)], .004, 4, 1)
tube(b, 'black', [(2.30, .22, .13), (2.24, .24, .20), (2.14, .20, .22)], .024, 7)

# the engine was first drawn 13 % too short: cylinders to their real 179 mm spacing, everything else moved along with them
KNOTS = ((.60, .545), (.69, .592), (1.00, .896), (2.06, 2.097), (2.60, 2.60))
def along(x):
    for (a, p), (d, q) in zip(KNOTS, KNOTS[1:]):
        if x <= d or d == 2.60: return p+(q-p)*(x-a)/(d-a)
for m in (c, b): m.v = [V((v.x, v.y, L/2-along(L/2-v.z))) for v in m.v]
slim = lambda x: lerp(SLIM, 1, ease((x-2.10)/.10))                     # the real engine is 0.76 m wide
b.v = [V((v.x*slim(L/2-v.z), CR+(v.y-CR)*(HANG if v.y < CR else 1), v.z)) for v in b.v]
out = {}
for v in b.v:
    x = L/2-v.z
    if x > BACK+.02 and inside(x, v.x, v.y) > .985: k = (round(x, 1), round(v.x, 1), round(v.y, 1)); out[k] = max(out.get(k, 0), round(inside(x, v.x, v.y), 2))
print('sticks out', out)
stubs(b)

O = {}
for m, k in ((c, 'Core'), (b, 'Bare'), (w, 'Cowl'), (n, 'AltCowl'), (z, 'StraightCowl')): O[k] = m.obj(k, mat if k in ('Core', 'Bare') else cowlmat, root)
hold = empty('PropAnim', parent=root); spin = empty('PropSpin', parent=hold)
O['Hub'] = h.obj('Hub', mat, spin); O['Spinner'] = sp.obj('Spinner', cowlmat, spin); O['Blades'] = p.obj('Blades', bladmat, spin); O['Blur'] = blur.obj('Blur', blurmat, spin)
for k, o in O.items(): print(k, len(o.data.polygons), 'tris')
# attachment surfaces. The propeller blades have none, so they cannot hit anything.
R = lambda f, *X, n=16: [pt(c, x, *p) for x in X for p in f(x)[::max(1, N//n)]]
hull(O['Core'], 'CoreHull1', [(TIP, .058), (.12, .186), (.31, .30), (.58, .379)], L, 12)
box8 = lambda x0, x1, P: [V((s*sx, up, L/2-x)) for x in (x0, x1) for sx, up in P for s in (-1, 1)]
hull(O['Bare'], 'BareHull1', box8(.65, .90, [(.10, .16), (.17, .02), (.10, -.12), (.14, .34)]), L)
hull(O['Bare'], 'BareHull2', box8(.90, 2.10, [(.13, .41), (.22, .33), (.33, .10), (.35, -.12), (.38, -.34), (.22, -.44)]), L); hull(O['Bare'], 'BareHull3', box8(2.10, 2.60, [(.13, .40), (.34, .24), (.36, -.34)]), L)
for o, k, g in (('Cowl', 'CowlHull', flare), ('AltCowl', 'AltHull', ring1), ('StraightCowl', 'StraightHull', ring0)):
    hull(O[o], k+'1', R(ring, X0, .827, 1.221, 1.48), L)
    if o == 'Cowl': hull(O[o], k+'2', R(ring, 1.48, 1.86, XF), L); hull(O[o], k+'3', R(g, XF, 2.30, L, n=20), L)
    else: hull(O[o], k+'2', R(ring, 1.48, XF)+R(g, 2.72), L); hull(O[o], k+'3', R(g, 2.72, 3.17, 3.62, 3.99, 4.24, 4.3499), L)
empty('exhaustTransform', (0, -.13, L/2-2.0), 180, root)
f = sys.argv[1]+'/db605.mu'
finish(root, L, f, XP); animate(f, 'db605')
