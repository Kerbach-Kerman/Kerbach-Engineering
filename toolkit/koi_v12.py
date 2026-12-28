"""Early V12 engines of Kerbals of Iron, one adjustable model for all: AM-38, AM-42, Merlin III, Jumo 211, Jumo 213, BMW VI and Kestrel, each in the cowl of its aircraft.
Usage: python koi_v12.py OUTDIR id   (am38 am42 merlin3 jumo211 jumo213 bmw6 kestrel; OUTDIR = GameData/KerbachEngineering/Parts) writes <id>.mu; koi_v12_cfg.py writes the .cfg, koi_v12_sheet.py the pictures.
x = 0 is the tip of the spinner, heights are measured from the propeller line. Looks and object names are those of r1830.py. The engine itself is v12kit.py's, scaled by k:
crank = height of the crankshaft, chosen so that the exhausts come out where the aircraft's drawing has them; flip = inverted; six = separate cylinders. New engine = a Body, a SPECS entry and an ENGINES entry."""
import sys
from koi_v12_cowl import *
E_ = lambda **k: k
ENGINES = dict(
 # prop: x, radius, blades, widest chord, root chord, thickness at the root; exhaust: kind
 am38=E_(k=1.08, x0=1.202, pitch=.172, crank=-.335, prop=(.43, 1.70, 3, .285, .15, .115), exhaust='swept', pipes=.60),
 am42=E_(k=1.08, x0=1.245, pitch=.172, crank=-.270, prop=(.47, 1.80, 3, .300, .15, .115), exhaust='swept', pipes=.60),
 merlin3=E_(k=.97, x0=.881, pitch=.154, crank=-.29, prop=(.42, 1.635, 3, .270, .15, .110), exhaust='ejector', pipes=.50),
 jumo211=E_(k=1., x0=1.075, pitch=.168, crank=.20, flip=True, prop=(.44, 1.70, 3, .260, .15, .110), exhaust='low', pipes=.52),
 jumo213=E_(k=1., x0=1.43, pitch=.168, crank=.255, flip=True, prop=(.50, 1.75, 3, .350, .17, .125), exhaust='low', pipes=.62),
 bmw6=E_(k=1.08, x0=.645, pitch=.188, crank=0., six=True, prop=(.27, 1.55, 2, .250, .17, .110), exhaust='down', pipes=.55),
 kestrel=E_(k=.86, x0=.773, pitch=.141, crank=-.165, prop=(.30, 1.64, 2, .275, .20, .120), exhaust='flush', pipes=.46))
if __name__ == '__main__':
    out, id = sys.argv[1:3]; q = ENGINES[id]; c = Cowl(id); B = c.body; L, X0, BACK, RS, XF, ZE = c.L, c.X0, B.BACK, B.RS, c.XF, B.ZE; k = q['k']; XP, RP, NB, CH, CR, TH = q['prop']; G_ = c.spec
    root, mat = start(id); mymat = own_mat('kerbach_'+id, 'KSP/Specular', 'kerbach_'+id); cowlmat = own_mat(f'kerbach_{id}_cowl', 'KSP/Bumped Specular', f'kerbach_{id}_cowl', True); blurmat = own_mat(f'kerbach_{id}_blur', 'KSP/Alpha/Translucent', 'kerbach_'+id)
    e = V12(L, q['x0'], q['pitch'], q['crank'], flip=q.get('flip', False), deck=.27*k, skirt=.085*k, head=.47*k, wide=.105*k, port=.505*k); e.COVER_PTS = [(a*k, h*k) for a, h in V12.COVER_PTS]; D, CK, x0, x1 = e.dir, e.crank, e.x0, e.x1
    H = lambda h: CK+D*h*k                                   # height h of the engine, measured from the crankshaft towards the cylinders
    BOX, ROUND = own(416, 512, 256, 512), own(416, 512, 512, 768)
    def egg(W, T, b, m, nu, nl, n=48):
        P = []
        for j in range(n): a = 2*math.pi*j/n; s = math.sin(a); r = 2/(nu if s > 0 else nl); P.append((math.copysign(abs(math.cos(a))**r, math.cos(a))*W, m+math.copysign(abs(s)**r, s)*((T-m) if s > 0 else (b+m))))
        return P
    # ---- the engine on its own picture, shown in every look
    y, b, C_ = Mesh(L), Mesh(L), Mesh(L)
    if q.get('six'):                                         # twelve separate cylinders in black water jackets, one long cam housing a side
        for s in (1, -1):
            for x in e.cyl:
                P = lambda h, r, n=16: [(x+r*math.cos(2*math.pi*j/n), r*math.sin(2*math.pi*j/n), h) for j in range(n)]; R = [P(h*k, r*k) for h, r in ((.262, .070), (.275, .080), (.30, .080), (.31, .086), (.46, .086), (.475, .082), (.525, .082), (.53, .06))]; g = lambda p: pt(y, p[0], *e.bp(s, p[1], p[2])); ax = lambda h: pt(y, x, *e.bp(s, 0, h))
                for i, (A, F) in enumerate(zip(R, R[1:])):
                    for j in range(16):
                        l = (j+1) % 16; Q = [g(A[j]), g(F[j]), g(F[l]), g(A[l])]; u0, u1, v0, v1 = V12.SIDE; T = [(u0+.15*(j+a)/16, lerp(v0, v1, .1+.7*(i+h)/7)) for a, h in ((0, 0), (0, 1), (1, 1), (1, 0))]; f = (Q[2]-Q[0]).cross(Q[3]-Q[1]); f.dot(sum(Q, V((0, 0, 0)))/4-ax((A[0][2]+F[0][2])/2)) < 0 and (Q.reverse(), T.reverse()); y.quad(Q, T)
            box = [e.bp(s, a*k, h*k) for a, h in ((-.055, .52), (.055, .52), (.062, .56), (.045, .592), (-.045, .592), (-.062, .56))]; e.wall(y, x0, x1, box, e.bp(s, 0, .55*k), V12.COVER[:2]+V12.COVER[:1:-1], s < 0); [cap(y, x, box, V12.END, f) for x, f in ((x0, True), (x1, False))]
            e.wall(y, x0, x1, [box[-1], box[0]], e.bp(s, 0, .55*k), V12.SUMP)
    else: e.blocks(y); 
    if id == 'jumo211': y.v = [V((v.x*.97, v.y, v.z)) for v in y.v]
    def stubs(m):
        PO = e.bp(1, e.wide, e.port); out_, wide = q['pipes'], q['exhaust']; keep = e.cyl
        def w_(x): return reach(c.ring(x), PO[1])-PO[0]
        S1 = ((.028, .032), (.030, .034), (.031, .038), (.030, .044))
        if wide == 'swept':
            for x in keep: w = w_(x+.05); e.cyl = [x]; e.stubs(m, ((-.02, 0, 0), (.6*w, .0, 0), (w+.02, .020, -.004), (out_-PO[0], .100, -.006)), ((.028, .034), (.034, .036), (.040, .038), (.036, .040)))
        if wide == 'low':
            for x in keep: w = w_(x+.05); e.cyl = [x]; e.stubs(m, ((-.02, 0, 0), (.6*w, .0, 0), (w+.012, .020, 0), (out_-PO[0], .105, .012)), ((.028, .034), (.034, .044), (.040, .050), (.032, .056)))
        if wide == 'ejector':
            for i in (0, 2, 4):
                m_ = (keep[i]+keep[i+1])/2; w = w_(m_)
                for x, t in ((keep[i], .055), (keep[i+1], -.055)): e.cyl = [x]; e.stubs(m, ((-.02, 0, 0), (.5*w, .3*t, 0), (w+.022, t, 0)), S1[:3])
                e.cyl = [m_]; e.stubs(m, ((w-.02, -.085, 0), (w+.030, -.055, 0), (w+.050, .02, 0), (out_-PO[0], .165, 0)), ((.030, .038), (.040, .042), (.040, .044), (.028, .046)))
        if wide == 'down':
            for x in keep: w = w_(x); e.cyl = [x]; e.stubs(m, ((-.02, 0, 0), (.6*w, 0, .0), (w+.035, .005, -.012), (w+.085, .015, -.085), (out_-PO[0], .035, -.24), (out_-PO[0], .075, -.40)), ((.030, .034), (.032, .034), (.034, .034), (.034, .034), (.032, .032), (.030, .030)))
        if wide == 'flush':
            for x, X in zip(keep, G_['holes']): t = X[0]-x; u = X[1]-PO[1]; w = reach(c.ring(X[0]), X[1])-PO[0]; e.cyl = [x]; e.stubs(m, ((-.02, 0, 0), (.6*w, .5*t, .5*u), (w+.010, t, u)), ((.028, .026), (.044, .024), (.058, .022)))
        e.cyl = keep
    a_ = len(y.v); stubs(y); b_ = len(y.v)                   # the exhausts are the only thing that may stand out of the cowl
    side = [(a*k, h*k) for a, h in ((.2217, .184), (.225, .15), (.205, 0), (.192, -.045))]; pan = [(a*k, h*k) for a, h in ((.175, -.08), (.12, -.19), (.05, -.23))]; e.crankcase(y, x0-.01, x1, [(x0-.01, .30), (x0+.12, .55), (x0+.42, .95), (x0+.6, 1), (x1-.1, 1), (x1, .8)], side, pan)
    xg = BACK+.075; hi, lo = max(0, CK), min(0, CK); n_ = [.12, .55, .95, 1.]      # reduction gear case, reaching from the propeller shaft to the crankshaft; the ungeared BMW has a slim nose
    r0 = .085*k; G = [(xg+(x0-.01-xg)*t, lerp(r0, .205*k, f), lerp(r0, hi+(.15 if CK < .01 else .17)*k, f), lerp(r0, -lo+.17*k, f)) for t, f in zip((0, .06, .40, 1), n_)]
    G = [(x, w, t, min(d, -c.ring(max(X0, x))[36][1]-.025)) for x, w, t, d in G]
    skin(y, [(x, egg(w, t, d, 0, 2, 2.2, 28)) for x, w, t, d in G], V12.SUMP, True); cap(y, G[0][0], egg(*G[0][1:], 0, 2, 2.2, 28), ROUND); cap(y, G[-1][0], egg(*G[-1][1:], 0, 2, 2.2, 28), V12.SUMP, False)
    # ---- the rest of it on the shared sheet, only in the Bare look
    b.lathe('steel', [(BACK+.012, .0), (BACK+.012, .055), (xg, .055)], 14); b.lathe('steel', [(xg-.035, .055), (xg-.03, r0-.006), (xg+.004, r0-.006)], 20); b.bolts(xg-.031, r0-.022, 10, .007)
    for a in (30, 90, 150, 210, 270, 330): g = G[2]; P = egg(*g[1:], 0, 2, 2.2, 48)[round(a/7.5) % 48]; b.box('cast', g[0], *sq(P[0]*.97, P[1]*.97), (.022, .04, .10), .006)
    SU = CK+D*.03*k; sc = off(b, SU); xs = x1+.02
    if q.get('six'):                                         # no supercharger: gear case with two magnetos, carburettors in the V
        b.lathe('cast', [(xs-.03, .15), (xs, .185), (xs+.08, .185), (xs+.13, .14), (xs+.15, .05), (xs+.15, 0)], 26, at=sc)
        for s in (1, -1): b.cyl('black', xs+.10, *sq(s*.13, SU+.13), .055, .17, 'along', 14); b.cyl('steel', xs+.03, *sq(s*.13, SU+.13), .035, .05, 'along', 12)
        for x in (e.cyl[1], e.cyl[4]):
            b.box('cast', x, *sq(0, H(.36)), (.13, .13, .20), .02); b.cyl('brass', x, *sq(.075, H(.37)), .028, .05, 'around', 10); b.pipe('iron', at((x, 0, H(.42)), (x, 0, H(.475))), .035, 10, 1)
            for s in (1, -1): b.pipe('iron', at((x-.21, s*.115*k, H(.40)), (x+.21, s*.115*k, H(.40))), .032, 9, 1); b.pipe('iron', at((x, 0, H(.40)), (x, s*.115*k, H(.40))), .032, 9, 1)
    else:
        b.lathe('cast', [(xs-.03, .14*k), (xs, .17*k), (xs+.06, .205*k), (xs+.13, .208*k), (xs+.135, .222*k), (xs+.160, .222*k), (xs+.165, .20*k), (xs+.21, .18*k), (xs+.24, .12*k), (xs+.27, .11*k)], 30, at=sc)
        for i in range(22): t = 2*math.pi*i/22; b.box('iron', xs+.134, *sq(.214*k*math.cos(t), SU+.214*k*math.sin(t)), (.013, .013, .014), .002)
        b.pipe('iron', at((xs+.25, 0, SU), (xs+.33, 0, SU), (xs+.33, 0, SU-D*.20)), .080*k, 14, 3); b.box('cast', xs+.33, *sq(0, SU-D*.26), (.20*k, .11, .14), .02)
        b.pipe('iron', at((xs+.10, 0, H(.20)), (xs+.08, 0, H(.36)), (x1-.03, 0, H(.40)), (x0+.05, 0, H(.40))), .050*k, 14, 3); b.cyl('iron', x0+.05, *sq(0, H(.40)), .054*k, .03, 'along', 14)      # induction pipe in the V, a branch to every cylinder
        for s in (1, -1):
            for x in e.cyl: b.pipe('iron', at((x, 0, H(.40)), (x, s*.09*k, H(.425)), (x, *e.bp(s, -.10*k, .505*k))), .024*k, 8, 2)
        b.cyl('black', xs+.02, *sq(.15*k, H(.24)), .042, .10, 'along', 14); b.cyl('black', xs+.02, *sq(-.15*k, H(.24)), .042, .10, 'along', 14)
    e.leads(b, .40*k)
    b.cyl('cast', x1+.05, *sq(0, H(-.17)), .060*k, .12, 'along', 14); b.cyl('iron', x1+.05, *sq(0, H(-.235)), .028, .06, 'out', 10)                            # coolant pump and its pipes
    for s in (1, -1):
        b.pipe('red' if D > 0 else 'copper', at((x1+.05, s*.05, H(-.17)), (x1+.04, s*.20*k, H(-.13)), (x1+.015, s*.235*k, H(.06)), (x1-.03, *e.bp(s, e.skirt+.02, .31*k))), .020, 8, 3)
        b.pipe('iron', at((x0-.02, *e.bp(s, 0, .56*k)), (x0-.055, *e.bp(s, 0, .54*k)), (x0-.055, s*.05, H(.42)), (x0-.02, 0, H(.42))), .020, 8, 3); b.cyl('steel', x0-.015, *sq(*e.bp(s, 0, .53*k)), .038*k, .035, 'along', 12)
        b.pipe('iron', at((x0+.10, s*.21*k, H(-.03)), (x1-.05, s*.21*k, H(-.03))), .011, 6, 1)
        # engine mount
        m0, m1 = reach(c.ring(L), CK*.6)-.09, .245*k; u0, u1 = CK-D*.02, max(CK-.30, B.belly[-1][1]+.12) if D > 0 else B.belly[-1][1]+.16
        b.pipe('iron', at((L-.04, s*m0, u0), (min(L-.10, x1+.10), s*(m1+.035), u0), (x1-.15, s*m1, u0), (x0+.10, s*m1, u0)), .022, 8, 2); b.pipe('iron', at((L-.04, s*(m0-.05), u1), (x1-.25, s*m1, u0-.02)), .019, 8, 1)
        for x in (x0+.18, x1-.17): b.box('iron', x, *sq(s*(m1-.02), u0), (.06, .07, .09), .01)
        for u, w in ((u0, m0), (u1, m0-.05)): b.box('iron', L-.025, *sq(s*w, u), (.09, .09, .05), .008)
        b.pipe('iron', at((L-.06, s*m0, u0), (L-.06, s*(m0-.05), u1)), .014, 6, 1)
    b.pipe('iron', at((L-.06, m0-.05, u1), (L-.06, -m0+.05, u1)), .014, 6, 1)
    C_.lathe('dark', [(BACK+.006, RS*.92), (BACK+.0065, 0)], 24)
    # ---- cowls
    def ring_nose(w):                                        # round radiator behind an open lip
        def turn(A, B, tex, out):                            # band between two circles (x, radius); out: faces away from the axis, forwards (0) or towards it (-1)
            for j in range(48):
                q = [(x, r*math.cos(math.pi*i/24), r*math.sin(math.pi*i/24)) for (x, r), i in ((A, j), (B, j), (B, j+1), (A, j+1))]; P = [pt(w, *p) for p in q]; T = [tex(j, 0), tex(j, 1), tex(j+1, 1), tex(j+1, 0)]
                m = sum(P, V((0, 0, 0)))/4; f = (P[2]-P[0]).cross(P[3]-P[1]); f.dot(V((0, 0, 1)) if out == 0 else V((m.x, m.y, 0))*out) < 0 and (P.reverse(), T.reverse()); w.quad(P, T)
        for A, B, col, o in (((X0, .470), (X0-.006, .456), 'paint', 0), ((X0-.006, .456), (X0+.004, .440), 'paint', 0), ((X0+.004, .440), (X0+.05, .430), 'paint', -1), ((X0+.05, .430), (X0+.15, .435), 'dark', -1), ((X0+.15, .27), (X0-.03, .27), 'dark', 1), ((X0-.03, .27), (X0-.03, .05), 'dark', 0)): turn(A, B, lambda j, t: w.sw(col, .3+.4*t, .5), o)
        u0, u1, v0, v1 = c.patch('matrix'); turn((X0+.15, .27), (X0+.15, .435), lambda j, t: (lerp(u0, u1, abs(1-(j/6) % 2)), lerp(v0, v1, t)), 0)
        for a in range(0, 360, 30): w.pipe('iron', at(*[(X0+.145, r*math.cos(math.radians(a)), r*math.sin(math.radians(a))) for r in (.27, .435)]), .006, 4, 1)
    def intake(w, sec):                                      # the supercharger's round mouth, on the right side only
        T = [(2.36, .185, .128), (2.39, .205, .145), (2.50, .210, .152), (2.65, .185, .150), (2.80, .130, .125), (2.94, .060, .088), (3.05, .004, .045)]; n = 14; cu = .115
        rim = lambda x, p, h, e=0: [(-(reach(sec(x), cu+(h-e)*math.sin(a))-.006+(p-e)*max(0, math.cos(a))**.8), cu+(h-e)*math.sin(a)) for a in (math.pi*(i/n-.5) for i in range(n+1))]
        skin(w, [(x, rim(x, p, h)) for x, p, h in T], c.plain('paint')); x, p, h = T[0]; R = rim(x, p, h); w.pipe('paint', at(*[(x+.004, *q) for q in R], (x+.004, *R[0])), .010, 6, 1); cap(w, x+.006, R, c.plain('black'))
    def front(w, sec):
        (ring_nose if id == 'jumo213' else lambda w: cap(w, X0+.0005, c.ring(X0), c.plain('iron')))(w); G_['slot'] and w.slot(sec, *G_['slot'])
        for s in G_['scoops']: w.scoop(sec, *s)
        if id == 'bmw6':                                     # the two air inlets in the blunt nose
            fx = lambda s, u: next(x for x in (X0+i*.002 for i in range(200)) if inside(c.ring(x), s, u, .1) <= 1.)-.004
            for s in (1, -1):
                O = [(s*(.115+.075*abs(math.cos(a))**.75*math.copysign(1, math.cos(a))), .475+.088*abs(math.sin(a))**.75*math.copysign(1, math.sin(a))) for a in (2*math.pi*i/20 for i in range(20))]; P = [(fx(*p), *p) for p in O]; M_ = (sum(p[0] for p in P)/20, s*.115, .475)
                for (a, d) in zip(P, P[1:]+P[:1]): F = [pt(w, *v) for v in (M_, a, d)]; (F[1]-F[0]).cross(F[2]-F[0]).z < 0 and F.reverse(); w.quad(F, [w.sw('black', .5, .5)]*3)
                w.pipe('paint', at(*P, P[0]), .008, 5, 1)
                for t in (-.05, 0, .05): w.pipe('iron', at(*[(fx(s*.115+t, u)-.003, s*.115+t, u) for u in (.40, .44, .475, .51, .55)]), .005, 4, 1)
        if id == 'jumo213': intake(w, sec)
        if id == 'am42':                                     # air intakes on the cheeks right behind the spinner, fading into the skin
            m, X = 8, [.672, .678, .74, .85, .96, 1.06, 1.10]; hs = [.108, .112, .118, .118, .112, .100, .09]; o_ = [.040, .047, .047, .038, .023, .008, -.004]; vv = [-1+2*j/m for j in range(m+1)]
            for s in (1, -1):
                R = [(x, [(s*(reach(sec(x), .085+h*v)-.004+(o+.004)*(1-v**6)), .085+h*v) for v in vv]) for x, h, o in zip(X, hs, o_)]; skin(w, R, c.plain('paint'))
                F = [(s*(reach(sec(X[0]), .085+hs[0]*v)-.006), .085+hs[0]*v) for v in vv]; cap(w, X[0]+.0005, R[0][1]+F[::-1], c.plain('black'))
        if id == 'merlin3':                                  # teardrop over the end of the camshaft cover
            n, m = 8, 8; bx = lambda i: .845+.31*i/n; bw = lambda i: .045*max(0, math.sin(math.pi*(i/n)**.62))**.7
            for s in (1, -1): skin(w, [(bx(i), [(s*(reach(sec(bx(i)), .265+bw(i)*v)-.003+.030*(bw(i)/.045)*(1-v*v)), .265+bw(i)*v) for v in (-1+2*j/m for j in range(m+1))]) for i in range(n+1)], c.plain('paint'))
    w = Skin(c); w.wrap('cowl', c.FRONT, c.ring); front(w, c.ring); w.wrap('cowl', c.BACKS, c.ring); cap(w, L, c.ring(L), c.patch('end'), False)
    def nacelle(lift): n = Skin(c); sec = c.nac[lift]; n.wrap('nacelle', c.FRONT, c.ring); front(n, sec); n.wrap('nacelle', c.TAILS, sec); return n, sec
    n, ring1 = nacelle(.27); z, ring0 = nacelle(-.10)
    # ---- propeller
    h, sp = Mesh(L), Skin(c); sp.spinner(); h.lathe('steel', [(BACK, RS), (BACK+.006, RS-.007), (BACK+.008, .05)], 40); rs = linear(B.spin, XP)
    for i in range(NB): h.cyl('dark', XP, rs-.022, 90+360/NB*i, .080, .040, 'out', 16); h.cyl('steel', XP, rs-.010, 90+360/NB*i, .060, .05, 'out', 14)
    p = Mesh(L); pitch = lambda r: math.degrees(math.atan(.75*RP*math.tan(math.radians(26))/r)); r1 = rs-.03
    blades(p, XP, RP, NB, [(r1+(RP-r1)*t, lerp(CR, CH, f), TH*d, min(60, pitch(r1+(RP-r1)*t))) for t, f, d in ((0, -.35, .95), (.09, .05, .75), (.20, .45, .52), (.34, .85, .38), (.50, 1., .28), (.66, .97, .20), (.80, .72, .145))]+[(RP*r, CH*f, TH*d, pitch(RP*r)) for r, f, d in ((.915, .66, .11), (.97, .38, .08), (1, .12, .05))], tex=(.501, .999, 513, 577, 62))
    u = Mesh(L); disc(u, XP, RP, tex=(256, 768, 249.856))
    for v in y.v[:a_]+y.v[b_:]:                              # corners that would touch the cowl from inside are drawn in a little
        x = L/2-v.z; R = c.ring(x); m = (R[12][1]+R[36][1])/2; f = inside(R, v.x, v.y, m)
        if f > .955: v.x *= .955/f; v.y = m+(v.y-m)*.955/f
    O = {}
    for m, o in ((C_, 'Core'), (b, 'Bare'), (w, 'Cowl'), (n, 'AltCowl'), (z, 'StraightCowl')): O[o] = m.obj(o, mat if o in ('Core', 'Bare') else cowlmat, root)
    O['Cylinders'] = y.obj('Cylinders', mymat, root); hold = empty('PropAnim', parent=root); spin = empty('PropSpin', parent=hold)
    O['Hub'] = h.obj('Hub', mat, spin); O['Spinner'] = sp.obj('Spinner', cowlmat, spin); O['Blades'] = p.obj('Blades', mymat, spin); O['Blur'] = u.obj('Blur', blurmat, spin)
    print({o: len(v.data.polygons) for o, v in O.items()}, sum(len(v.data.polygons) for o, v in O.items() if o not in ('Bare', 'AltCowl', 'StraightCowl')), 'shown'); far = {}
    for v in y.v[:a_]+y.v[b_:]:
        x = L/2-v.z; f = inside(c.ring(x), v.x, v.y, (c.ring(x)[12][1]+c.ring(x)[36][1])/2)
        if f > .985: far[(round(x, 1), round(abs(v.x), 2), round(v.y, 2))] = round(f, 2)
    print('port at', [round(t, 3) for t in e.bp(1, e.wide, e.port)], 'sticks out', len(far), dict(list(far.items())[:60]))
    # attachment surfaces. The propeller blades have none, so they cannot hit anything.
    R = lambda f, *X, n=16: [pt(C_, x, *P) for x in X for P in f(x)[::48//n]]; F = c.FRONT
    hull(O['Core'], 'CoreHull1', B.spin[1:] if len(B.spin) < 11 else B.spin[1::2], L, 12)
    hull(O['Bare'], 'BareHull1', [pt(C_, x, *P) for x, w_, t, d in G[1:] for P in egg(w_, t, d, 0, 2, 2.2, 16)], L)
    top = [e.bp(s, a*k, v*k) for s in (1, -1) for a, v in ((.105, .505), (.072, .60), (-.072, .60))]; low = [(s*a*k, H(v)) for s in (1, -1) for a, v in ((.225, .15), (.19, -.05), (.05, -.23))]
    hull(O['Bare'], 'BareHull2', [pt(C_, x, *a) for x in (x0, x1) for a in top+low], L); hull(O['Bare'], 'BareHull3', [pt(C_, x, s*a, v) for x, a, v in ((x1, .22*k, H(.2)), (x1, .22*k, H(-.12)), (xs+.16, .2*k, SU+.2*k), (xs+.16, .2*k, SU-.2*k), (L, m0, u0), (L, m0-.05, u1)) for s in (1, -1)], L)
    pick = [F[0], F[len(F)//4], F[len(F)//2], F[-1]]
    for o, K, g in (('Cowl', 'CowlHull', c.ring), ('AltCowl', 'AltHull', ring1), ('StraightCowl', 'StraightHull', ring0)):
        hull(O[o], K+'1', R(c.ring, *pick), L)
        if o == 'Cowl': hull(O[o], K+'2', R(g, *c.BACKS[::2]), L)
        else: hull(O[o], K+'2', R(g, *c.TAILS[:5:2]), L); hull(O[o], K+'3', R(g, *c.TAILS[4::2], c.TAILS[-1]), L)
    for s in (1, -1): empty('exhaustTransform', (s*q['pipes'], e.bp(1, e.wide, e.port)[1], L/2-e.cyl[-1]-.1), 180, root)
    f = f'{out}/{id}.mu'; finish(root, L, f, XP); animate(f, id)
