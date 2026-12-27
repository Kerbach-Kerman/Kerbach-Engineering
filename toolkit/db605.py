"""Daimler-Benz DB 605 A with the Bf 109 G's three-blade propeller and hollow spinner. Usage: python db605.py OUTDIR
Needs kerbach_db605.png (db605_sheet.py) next to the shared sheet. x = 0 is the tip of the spinner, y up, z = 0 the propeller's axis.
Upside-down V12: crankcase on top, cylinder heads at the bottom, the supercharger on the left side. The propeller shaft is hollow and lies
between the two banks, so a cannon can fire through it. x = 2.60 is the firewall. Looks are the same as the R-1830's."""
import sys
from propkit import *
L, XP, RP = 2.60, .50, 1.50
root, mat = start('db605'); bladmat = radial_mat('kerbach_db605', 'KSP/Specular'); blurmat = radial_mat('kerbach_db605_blur', 'KSP/Alpha/Translucent')
for m in (bladmat, blurmat): m.mumatprop.texture.properties[0].tex = 'kerbach_db605'
def pol(x, sx, up): return x, math.hypot(sx, up), math.degrees(math.atan2(up, sx))          # square coordinates: sx = towards the aircraft's left
S_ = lambda *q: [pol(*i) for i in q]

# ---- the cowl's outline: distance behind the spinner tip, height above and depth below the shaft, half width, roundness (2 = ellipse)
ST = [(.72, .345, .345, .345, 2), (.80, .357, .357, .355, 2), (.98, .385, .388, .378, 2.05), (1.30, .428, .445, .405, 2.2), (1.70, .478, .520, .430, 2.3), (2.02, .520, .572, .465, 2.3), (2.32, .565, .597, .535, 2.15), (2.60, .600, .600, .600, 2)]
def at(x):
    x = min(max(x, ST[0][0]), ST[-1][0])
    for p, q in zip(ST, ST[1:]):
        if x <= q[0]: t = (x-p[0])/(q[0]-p[0]); return [a+(b-a)*t for a, b in zip(p[1:], q[1:])]
def rad(x, a, s=None):
    up, dn, w, n = s or at(x); c, t = abs(math.cos(math.radians(a))), math.sin(math.radians(a))
    return ((c/w)**n+(abs(t)/(up if t > 0 else dn))**n)**(-1/n)
TROUGH = (72, 108); TX = (1.22, 1.78)                             # the two gun grooves
def skin(x, a):
    r = rad(x, a)
    for t in TROUGH:
        if abs(a % 360-t) < .1 and TX[0]-.13 < x < TX[1]+.02: r -= .034*min(1, max(0, (x-TX[0]+.12)/.2))
    return x, r
def dome(w, x, a, lx, wd, h, band='paint', n=7, m=10, sink=.02):  # smooth swelling on the cowl: lx = length, wd = width, h = height
    P = lambda i, j: (lambda s, t: (lambda X, A: w.p(X, rad(X, A)-sink+(h+sink)*max(0, (1-s*s)*(1-t*t))**.6, A))(x+lx/2*s, a+math.degrees(wd/2*t/rad(x, a))))(-1+2*i/n, -1+2*j/m)
    for i in range(n):
        for j in range(m): w.quad([P(i, j), P(i+1, j), P(i+1, j+1), P(i, j+1)], [(.6+.012*q, w.bv(band, .42+.02*k)) for k, q in ((i, j), (i+1, j), (i+1, j+1), (i, j+1))])
def scoop(w, x0, x1, sx, up, r0, squash=1., tail=.25, inside=.035):   # round intake that opens forwards and fades away backwards; sx, up = its centre
    seg = 14; C = [(x0+.012, .80), (x0, .90), (x0+.012, 1.0), (x0+.10, 1.06), (x0+.22, .95), ((x0+x1)/2+.06, .66), (x1, tail*.4)]
    out = 1 if sx > 0 else -1
    P = lambda x, k, t: w.p(*pol(x, sx-out*(1-min(1, k))*r0*1.05*squash+r0*squash*k*math.cos(t), up+r0*k*math.sin(t)))
    T = lambda j: 2*math.pi*j/seg
    for i in range(len(C)-1):
        for j in range(seg): w.quad([P(*C[i], T(j)), P(*C[i+1], T(j)), P(*C[i+1], T(j+1)), P(*C[i], T(j+1))], [(.55+j/seg*.25, w.bv('paint', .36+.03*i)), (.55+j/seg*.25, w.bv('paint', .39+.03*i)), (.55+(j+1)/seg*.25, w.bv('paint', .39+.03*i)), (.55+(j+1)/seg*.25, w.bv('paint', .36+.03*i))])
    q = [(x0+inside, .72), (x0+.012, .80)]
    for j in range(seg):
        w.quad([P(*q[0], T(j)), P(*q[1], T(j)), P(*q[1], T(j+1)), P(*q[0], T(j+1))], [(j/seg, w.bv('dark', .1)), (j/seg, w.bv('dark', .9)), ((j+1)/seg, w.bv('dark', .9)), ((j+1)/seg, w.bv('dark', .1))])
        w.quad([w.p(*pol(q[0][0], sx-out*.28*r0*1.05*squash, up)), P(*q[0], T(j)), P(*q[0], T(j+1))], [w.sw('black', .5, .5)]*3)

EXA = 17; EXX = [1.075+.158*i for i in range(6)]                  # exhaust stubs: angle below the shaft, distance back
def stubs(m, off=0.):
    for s in (0, 1):
        for x in EXX:
            r = rad(x, -EXA)+off; A = lambda d: -EXA-d if not s else 180+EXA+d
            m.pipe('iron', [(x-.035, r-.12, A(-2)), (x, r-.03, A(0)), (x+.055, r+.022, A(1)), (x+.135, r+.036, A(3))], .034, 8, 2); m.cyl('dark', x+.1335, r+.036, A(3), .027, .006, 'along', 8)

# ---- shown with the cowl
def front(w, xs):
    w.loft('paint', skin, xs, (0, .97), seg=60)
    w.lathe('dark', [(.80, .335), (.722, .335)][::1], 40); w.lathe('steel', [(.722, .335), (.72, .345)], 40)
    w.lathe('dark', [(.735, .335), (.735, .10)][::-1], 40)
    for t in TROUGH:                                              # blast tubes of the guns in the cowl, dark ends of the grooves
        w.pipe('black', [(TX[0]+.30, rad(TX[0]+.30, t)-.026, t), (TX[1]+.03, rad(TX[1], t)-.028, t)], .021, 8, 1); w.cyl('dark', TX[0]+.297, rad(TX[0]+.30, t)-.026, t, .014, .006, 'along', 8)
    for s in (0, 1):                                              # long dark slot with the stubs in it, a strip above to keep the glare out of the pilot's eyes
        A = lambda d: -EXA-d if not s else 180+EXA+d
        n = 6; X = [1.0+i*(2.03-1.0)/n for i in range(n+1)]
        for i in range(n):
            for d0, d1, o0, o1, band in ((-5.2, 6.5, .004, .004, 'dark'), (-6.6, -4.6, .003, .030, 'paint'), (-4.6, -6.6, .024, -.003, 'dark')):
                q = [w.p(X[i], rad(X[i], A(d0))+o0, A(d0)), w.p(X[i+1], rad(X[i+1], A(d0))+o0, A(d0)), w.p(X[i+1], rad(X[i+1], A(d1))+o1, A(d1)), w.p(X[i], rad(X[i], A(d1))+o1, A(d1))]
                v0, v1 = (.1, .9) if band == 'dark' else (.45, .48); uv = [(i/n, w.bv(band, v0)), ((i+1)/n, w.bv(band, v0)), ((i+1)/n, w.bv(band, v1)), (i/n, w.bv(band, v1))]
                w.quad(q[::-1] if not s else q, uv[::-1] if not s else uv)
    stubs(w)
    dome(w, 2.03, 52, .50, .30, .060); dome(w, 2.03, 128, .50, .30, .060)                           # the bulges over the breeches of the heavy machine guns
    scoop(w, 1.80, 2.30, .490, .095, .098)                                                          # supercharger intake, left side only
    scoop(w, 1.07, 1.27, .385, -.030, .026, tail=.5, inside=.02); scoop(w, 1.07, 1.27, -.385, -.030, .026, tail=.5, inside=.02)       # cooling air for the spark plugs
    # oil cooler under the chin
    X = [1.27, 1.29, 1.42, 1.62, 1.82, 1.96, 2.06]; D = [.090, .108, .118, .112, .088, .055, .020]; m = 12; hw = .225
    def lip(i, j, k=1.):
        t = -1+2*j/m; sx = hw*k*math.copysign(abs(t)**.8, t); a = math.degrees(math.atan2(-1, sx/at(X[i])[1])); b = rad(X[i], a)*math.sin(math.radians(a)); e = (1-abs(t)**6)
        return w.p(*pol(X[i], sx, b+.012-(D[i]+.012)*e*k))
    for i in range(len(X)-1):
        for j in range(m): w.quad([lip(i, j), lip(i+1, j), lip(i+1, j+1), lip(i, j+1)], [(.70+.02*q, w.bv('paint', .5+.04*k)) for k, q in ((i, j), (i+1, j), (i+1, j+1), (i, j+1))])
    y0 = at(1.27)[1]
    for k in range(m):                                            # mouth
        a, b = lip(0, k, .94), lip(0, k+1, .94); up = lambda v: V((v.x, (lambda a: rad(1.27, a)*math.sin(math.radians(a))+.010)(math.degrees(math.atan2(-1, v.x/y0))), v.z)); f = lambda v: v+V((0, 0, .0015)); w.quad([f(up(a)), f(a), f(b), f(up(b))], [(k/m, w.bv('dark', .1)), (k/m, w.bv('dark', .9)), ((k+1)/m, w.bv('dark', .9)), ((k+1)/m, w.bv('dark', .1))])
        a, b = lip(0, k), lip(0, k+1); w.quad([up(a), a, b, up(b)], [w.sw('iron', .5, .5)]*4)
XS = [.72, .80, .98, 1.10, 1.16, 1.22, 1.30, 1.45, 1.60, 1.70, 1.78, 1.81, 2.02]
w = Mesh(L); front(w, XS+[2.17, 2.32, 2.46, 2.60]); w.lathe('steel', [(2.60, .600), (2.601, 0)], 60)

# ---- nacelles: the same front with a long tail, to hang on a wing
X0, TAIL = 2.02, 4.35
def nacelle(lift):
    """lift = how far the tail tip sits above the centre line: about half the height keeps the top straight and sweeps the belly up, 0 is straight."""
    n = Mesh(L); front(n, XS); up, dn, wd, e = at(X0)
    def ring(x, m=60):
        t = max(0, (x-X0)/(TAIL-X0)); k = math.sqrt(max(0, 1-t**2.3))*(1-.12*t)*(1+.02*math.sin(math.pi*min(1, t/.5))**2); g = (up, dn, wd*(1+.09*math.sin(math.pi*min(1, t/.6))), e-(e-2)*min(1, t*2))
        # grows out of the front smoothly: the front is still widening where the tail begins
        return [V((k*rad(0, a, g)*math.cos(math.radians(a)), lift*t**1.6+k*rad(0, a, g)*math.sin(math.radians(a)), L/2-x)) for a in (360*j/m for j in range(m))]
    def sk(X, v):
        R = [ring(x) for x in X]
        for i in range(len(X)-1):
            v0, v1 = (n.bv('paint', v[0]+(v[1]-v[0])*(x-X[0])/(X[-1]-X[0])) for x in X[i:i+2])
            for j in range(60):
                k = (j+1) % 60; P = [R[i][j], R[i+1][j], R[i+1][k], R[i][k]]; T = [(.3+j/60, v0), (.3+j/60, v1), (.3+(j+1)/60, v1), (.3+(j+1)/60, v0)]
                if X[i+1] == TAIL: P.pop(2); T.pop(2)
                n.quad(P, T)
    sk([X0, 2.17, 2.32, 2.50, 2.70, 2.92, 3.15, 3.38, 3.60], (0, 1)); sk([3.60, 3.80, 3.98, 4.13, 4.24, 4.31, 4.34, TAIL], (.72, .97)); return n, ring
n, ring = nacelle(.30); z, ring0 = nacelle(0)

# ---- propeller: hollow spinner, a cannon muzzle can sit just behind the hole
h = Mesh(L); BORE = .046
h.lathe('paint', [(.004, BORE+.006), (.0, BORE+.012), (.008, .070), (.05, .118), (.12, .168), (.21, .216), (.32, .262), (.43, .300), (.55, .328), (.64, .341), (.700, .345)], 36, v=(.05, .30))
h.lathe('steel', [(.02, BORE), (.004, BORE+.006)], 18); h.lathe('dark', [(.36, 0), (.36, BORE-.004), (.02, BORE)], 18); h.lathe('steel', [(.700, .345), (.706, .335), (.708, .06)], 36)
for k in range(3): h.cyl('dark', XP, .306, 90+120*k, .100, .020, 'out', 16); h.cyl('steel', XP, .312, 90+120*k, .070, .05, 'out', 14)
p = Mesh(L); pitch = lambda r: math.degrees(math.atan(.75*RP*math.tan(math.radians(27))/r))
blades(p, XP, RP, 3, [(r, c, t, min(60, pitch(r))) for r, c, t in ((.27, .112, .110), (.38, .150, .088), (.52, .215, .062), (.72, .268, .042), (.95, .282, .030), (1.15, .262, .022), (1.32, .210, .016), (1.43, .140, .011), (RP, .046, .007))], tex=(0, .999, 2, 130, 124))
blur = Mesh(L); disc(blur, XP, RP, tex=(256, 768, 249.856))

# ---- the engine itself: all of it belongs to the Bare look, because the cowl is closed all round
c, b = Mesh(L), Mesh(L)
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
    for i, x in enumerate(EXX):
        x += .06; kbox(b, 'cast', x, *P(.37, .094), (.030, .24, .125), t, .010, i*.13)                                             # the water jacket bulges round each cylinder
        kbox(b, 'iron', x-.02, *P(.515, .118), (.030, .075, .110), t, .006)                                                        # exhaust flange
        r, a = pol(0, *P(.505, .13))[1:]; g = rad(x-.06, -EXA)-.10; e = -EXA if s > 0 else 180+EXA; b.pipe('iron', [(x-.02, r-.02, a), (x-.03, r+.01, a), (x-.05, g+.03, e)], .036, 8, 2)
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
stubs(b)
# between the banks: injection pump, manifold; behind: gear case, magneto, starter, the cannon's tube
kbox(b, 'steel', 1.49, 0, -.165, (.105, .085, .40), bev=.012); kbox(b, 'brass', 1.27, 0, -.165, (.060, .060, .05), bev=.008)
tube(b, 'black', [(1.05, 0, -.295), (2.02, 0, -.295), (2.17, .05, -.25), (2.17, .16, -.14)], .058, 10)
for i in range(6): x = EXX[i]+.06; tube(b, 'black', [(x, -.115, -.285), (x, .115, -.285)], .034, 8, 1)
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

O = {}
for m, k in ((c, 'Core'), (b, 'Bare'), (w, 'Cowl'), (n, 'AltCowl'), (z, 'StraightCowl')): O[k] = m.obj(k, mat, root)
hold = empty('PropAnim', parent=root); spin = empty('PropSpin', parent=hold)
O['Hub'] = h.obj('Hub', mat, spin); O['Blades'] = p.obj('Blades', bladmat, spin); O['Blur'] = blur.obj('Blur', blurmat, spin)
for k, o in O.items(): print(k, len(o.data.polygons), 'tris')
# attachment surfaces. The propeller blades have none, so they cannot hit anything.
skinpts = lambda X, k=16: [w.p(x, rad(x, 360*j/k), 360*j/k) for x in X for j in range(k)]
hull(O['Core'], 'CoreHull1', [(.0, .058), (.12, .168), (.32, .262), (.70, .345)], L, 12)
box8 = lambda x0, x1, P: [V((s*sx, up, L/2-x)) for x in (x0, x1) for sx, up in P for s in (-1, 1)]
hull(O['Bare'], 'BareHull1', box8(.75, 1.0, [(.10, .16), (.17, .02), (.10, -.12), (.14, .34)]), L)
hull(O['Bare'], 'BareHull2', box8(1.0, 2.06, [(.13, .41), (.26, .33), (.40, .10), (.41, -.12), (.44, -.36), (.26, -.47)]), L); hull(O['Bare'], 'BareHull3', box8(2.06, 2.60, [(.13, .40), (.34, .24), (.36, -.34)]), L)
FH = (skinpts([.72, .98, 1.30, 1.70]), skinpts([1.70, 2.02, 2.32]), skinpts([2.32, 2.60]))
for i, q in enumerate(FH): hull(O['Cowl'], f'CowlHull{i+1}', q, L)
for o, k, g in (('AltCowl', 'AltHull', ring), ('StraightCowl', 'StraightHull', ring0)):
    hull(O[o], k+'1', FH[0], L); hull(O[o], k+'2', skinpts([1.70, X0])+g(2.70, 16), L); hull(O[o], k+'3', [v for x in (2.70, 3.15, 3.60, 4.00, 4.24, TAIL) for v in g(x, 16)], L)
empty('exhaustTransform', (0, -.13, L/2-2.0), 180, root)
f = sys.argv[1]+'/db605.mu'
finish(root, L, f, XP); animate(f, 'db605')
