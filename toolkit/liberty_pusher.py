"""Low-compression Navy Liberty L-12 as a pusher, after the Curtiss HS-2L flying boat. Usage: python liberty_pusher.py OUTDIR
The engine itself comes from liberty.py: everything up to its line '# ---- shown without the cowl' is run from there. Uses the same picture, kerbach_liberty.png.
Measurements stay as in liberty.py, x = distance from the propeller's end, so here x grows FORWARDS; solid() turns each finished mesh round, which puts the
propeller at the back. Only the blades are made facing the right way at once, because they must still push air backwards.
Measured on the scale drawing in Flight, 1919 (its propeller comes out at 2.52 m, the marking says 8 ft 4 in = 2.54 m): radiator 0.99 x 0.78 x 0.13 m, its
front 1.74 m ahead of the propeller, bearers from there to the propeller, feet of the struts. Exhaust pipes as on the Boeing B-1's Liberty.
Looks: Cowl = radiator and exhaust pipes, AltCowl = struts to stand on a hull (with Cowl), Bare = short stubs."""
import os
SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'liberty.py'); exec(compile(open(SRC).read().split('# ---- shown without the cowl')[0], SRC, 'exec'))
root.name = 'liberty_pusher'; RP = 1.27; RB, RF, RW, RL, RT = 1.735, 1.865, .495, .030, .810      # radiator: back, front, half width, bottom, top
turn = lambda v: V((-v.x, v.y, -v.z))
def solid(m, name, mt, parent): m.v = [turn(v) for v in m.v]; return m.obj(name, mt, parent)
def shape(parent, name, pts): return hull(parent, name, [turn(pt(c, *q)) for q in pts], L)
PORT = e.bp(1, .10, .555)
def mouth(m, P, q, r):                                   # sooty open end of a pipe that leaves P towards q
    P, q = m.p(*at(P)[0]), m.p(*at(q)[0]); t = (P-q).normalized(); n = t.orthogonal().normalized(); k = t.cross(n); m.quad([P+(n*math.cos(i)+k*math.sin(i))*r+t*.0006 for i in (2*math.pi*j/12 for j in range(12))], [m.sw('black', .5, .5)]*12)

# ---- always shown: laminated ash bearers from the propeller's end to the radiator
by = Mesh(L); low, high = -.105, -.014
for s in (1, -1):
    block(by, .44, RF, [(s*.215, low), (s*.215, high), (s*.285, high), (s*.285, low)], ASH)
    for k in range(6): c.cyl('steel', e.x0+.054+.168*k, *sq(s*.268, .018), .010, .016, 'out', 6)
    for x in (.50, 1.84): kbox(c, 'iron', c.frame(x, 0, 90)@M.Translation((s*.25, (low+high)/2, 0)), (.078, .10, .035), .004)
for x0, x1 in ((.45, .51), (1.76, 1.82)): block(by, x0, x1, [(.285, low-.075), (.285, low), (-.285, low), (-.285, low-.075)], ASH)

# ---- Bare: short stubs that point back towards the propeller
b = Mesh(L)
for s in (1, -1):
    for x in e.cyl:
        P = [(x, s*(PORT[0]-.015), PORT[1]), (x-.02, s*(PORT[0]+.10), PORT[1]-.030), (x-.06, s*(PORT[0]+.24), PORT[1]-.075)]; b.pipe('iron', at(*P), .026, 9, 1); mouth(b, P[2], P[1], .0245)
        kbox(b, 'iron', bank(b, x, s, .108, .555), (.010, .066, .070), .003)

# ---- Cowl: flat radiator with slats, water pipes, one straight exhaust pipe a side, open just ahead of the propeller
w, wy = Mesh(L), Mesh(L); bar = lambda s0, s1, u0, u1, x0=RB, x1=RF: kbox(w, 'white', w.frame((x0+x1)/2, 0, 90)@M.Translation(((s0+s1)/2, (u0+u1)/2, 0)), (abs(s1-s0), u1-u0, x1-x0), .010)
bar(-RW, RW, RT-.075, RT); bar(-RW, RW, RL, RL+.055)     # header tank and bottom tank
for s in (1, -1): bar(s*(RW-.035), s*RW, RL+.045, RT-.065)
I = RW-.036; core = [(I, RL+.05), (I, RT-.07), (-I, RT-.07), (-I, RL+.05)]; cap(wy, RF-.035, core, CORE, False); cap(wy, RB+.012, core, CORE, True)
N = 17
for i in range(N):                                       # slats across the front, seen from both sides
    u = RL+.075+(RT-RL-.165)*i/(N-1); P = [pt(w, *q) for q in ((RF-.030, I, u+.010), (RF-.030, -I, u+.010), (RF-.006, -I, u-.010), (RF-.006, I, u-.010))]; T = [(0, w.bv('steel', .1)), (.6, w.bv('steel', .1)), (.6, w.bv('steel', .2)), (0, w.bv('steel', .2))]
    w.quad(P, T); w.quad(P[::-1], T[::-1])
for s in (1, -1): w.pipe('white', at((RF-.004, s*.17, RL+.05), (RF-.004, s*.17, RT-.07)), .007, 6, 1)
w.cyl('brass', (RB+RF)/2, *sq(0, RT+.012), .036, .030, 'out', 14); w.cyl('black', (RB+RF)/2, *sq(0, RT+.030), .026, .014, 'out', 10)
w.pipe('iron', at((1.50, 0, .640), (1.60, 0, .650), (1.66, 0, .765), (RB+.02, 0, .770)), .026, 10, 4); w.pipe('iron', at((1.66, 0, -.20), (1.80, 0, -.20), (1.80, 0, RL+.01)), .026, 10, 4)
for s in (1, -1):
    kbox(w, 'iron', w.frame(1.80, 0, 90)@M.Translation((s*.25, (high+RL)/2, 0)), (.07, RL-high+.012, .10), .004)
    w.pipe('black', at((RB+.01, s*.44, RT-.10), (1.56, s*.262, high)), .011, 7, 1); w.cyl('iron', 1.56, *sq(s*.262, high+.008), .022, .016, 'out', 8)
    a, h = PORT[0]+.075, PORT[1]-.004; END = (.345, s*(a+.012), h-.012)
    w.pipe('iron', at((e.cyl[5]+.070, s*a, h), END), .043, 14, 1); mouth(w, END, (e.cyl[5], s*a, h), .039); w.cyl('iron', e.cyl[5]+.072, *sq(s*a, h), .046, .014, 'along', 14); w.cyl('iron', .352, *sq(s*(a+.012), h-.012), .046, .012, 'along', 14)
    for x in e.cyl: w.pipe('iron', at((x, s*(PORT[0]-.015), PORT[1]), (x, s*a, h)), .027, 9, 1); kbox(w, 'iron', bank(w, x, s, .108, .555), (.010, .066, .070), .003)

# ---- AltCowl: struts down to the hull. One foot in front in the middle, two behind; they reach a little deeper at the sides, for a round hull
g = Mesh(L); FOOT = -1.34; F = (1.60, 0, FOOT-.02); R = lambda s: (.44, s*.30, FOOT-.075)
def strut(P, Q, chord=.090, thick=.036, n=12):           # streamlined tube
    A, B = pt(g, *P), pt(g, *Q); d = (B-A).normalized(); z = V((0, 0, 1)); z = (z-d*z.dot(d)).normalized(); o = d.cross(z); S = []
    for j in range(n): t = 2*math.pi*j/n; S.append(z*(math.cos(t)*chord/2)+o*(math.sin(t)*thick/2*(1+.35*math.cos(t))))
    for j in range(n):
        k = (j+1) % n; u, v = .10+.02*j, .10+.02*(j+1); T = [(u, g.bv('paint', .30)), (u, g.bv('paint', .60)), (v, g.bv('paint', .60)), (v, g.bv('paint', .30))]; q = [A+S[j], B+S[j], B+S[k], A+S[k]]
        f = (q[2]-q[0]).cross(q[3]-q[1]); f.dot(S[j]+S[k]) < 0 and (q.reverse(), T.reverse()); g.quad(q, T)
UP = low-.02; TOPS = []
for s in (1, -1):
    for foot, x in ((F, 1.42), (F, .98), (R(s), 1.12), (R(s), .56)):
        q = (x, s*.25, UP); strut(foot, q); TOPS.append(q); kbox(g, 'iron', g.frame(x, 0, 90)@M.Translation((s*.25, low-.012, 0)), (.085, .030, .12), .005)
    kbox(g, 'iron', g.frame(.44, 0, 90)@M.Translation((s*.30, FOOT-.040, 0)), (.12, .07, .17), .008)
kbox(g, 'iron', g.frame(1.60, 0, 90)@M.Translation((0, FOOT+.012, 0)), (.16, .05, .20), .008)

# ---- propeller: two wooden two-blade ones, one bolted on the other
h, w0 = Mesh(L), Mesh(L)
h.lathe('steel', [(-.012, 0), (-.012, .030), (.004, .034), (.004, .050), (.012, .052), (.012, .108), (.024, .112)], 24)
for k in range(8): h.cyl('iron', .006, .084, 45*k, .013, .018, 'along', 6)
h.cyl('black', -.002, 0, 90, .046, .036, 'along', 8); h.lathe('steel', [(.222, .112), (.236, .108), (.238, .050)], 24)
u0, u1, v0, v1 = WOOD
for (x0, r0), (x1, r1), a, z in (((.024, .105), (.028, .142), 0, .1), ((.028, .142), (.034, .148), .1, .12), ((.034, .148), (.118, .148), .12, .5), ((.118, .148), (.123, .143), .5, .52), ((.123, .143), (.128, .148), .5, .52), ((.128, .148), (.212, .148), .5, .88), ((.212, .148), (.218, .142), .88, .9), ((.218, .142), (.222, .105), .9, 1)):
    for j in range(24):
        t0, t1 = 360*j/24, 360*(j+1)/24; f = lambda i: u0+(u1-u0)*abs((i/12) % 2-1); W = lambda q: v0+(v1-v0)*q
        w0.quad([w0.p(x0, r0, t0), w0.p(x1, r1, t0), w0.p(x1, r1, t1), w0.p(x0, r0, t1)], [(f(j), W(a)), (f(j), W(z)), (f(j+1), W(z)), (f(j+1), W(a))])
p, q = Mesh(L), Mesh(L); pitch = lambda r: math.degrees(math.atan(2.59/(2*math.pi*r)))
for x, a0 in ((.077, 90), (.169, 0)):                    # chords measured on a photo of the real propeller's half
    blades(p, L-x, RP, 2, [(r, ch, t, w_ or pitch(r)) for r, ch, t, w_ in ((.04, .150, .080, 8), (.13, .150, .078, 20), (.22, .150, .068, 40), (.34, .160, .054, 0), (.50, .176, .042, 0), (.68, .194, .032, 0), (.86, .204, .024, 0),
        (1.00, .200, .019, 0), (1.12, .180, .015, 0), (1.20, .148, .011, 0), (1.245, .100, .008, 0), (RP, .036, .006, 0))], a0=a0, tex=(.501, .999, 513, 641, 126), mirror=True)
    d = Mesh(L); disc(d, L-x, RP, tex=(256, 768, 249.856)); t = M.Rotation(math.radians(a0), 3, 'Z'); i = len(q.v); q.v += [t@v for v in d.v]; q.f += [tuple(k+i for k in f_) for f_ in d.f]; q.uv += d.uv

O = {'Core': solid(c, 'Core', mat, root), 'Cylinders': solid(y, 'Cylinders', mymat, root), 'BareWood': solid(by, 'BareWood', mymat, root)}
for m, k in ((b, 'Bare'), (w, 'Cowl'), (g, 'AltCowl')): O[k] = solid(m, k, mat, root)
O['CowlRad'] = solid(wy, 'CowlRad', mymat, O['Cowl'])
hold = empty('PropAnim', parent=root); spin = empty('PropSpin', parent=hold); O['Hub'] = solid(h, 'Hub', mat, spin); O['Boss'] = solid(w0, 'Boss', mymat, spin); O['Blades'] = p.obj('Blades', mymat, spin); O['Blur'] = q.obj('Blur', blurmat, spin)
for k, o in O.items(): print(k, len(o.data.polygons), 'tris')
# attachment surfaces; the blades have none
ring = lambda x, r: [(x, r*math.cos(2*math.pi*j/14), r*math.sin(2*math.pi*j/14)) for j in range(14)]
shape(O['Core'], 'CoreHull1', [q for x, r in ((-.01, .05), (.012, .148), (.236, .148)) for q in ring(x, r)])
eng = [e.bp(s, *a) for s in (1, -1) for a in ((.10, .555), (.03, .72), (-.04, .775))]+[(s*.285, z) for s in (1, -1) for z in (high, low)]
shape(O['Core'], 'CoreHull2', [(x, *a) for x in (.50, 1.60) for a in eng+[(.07, -.30), (-.07, -.30)]])
shape(O['Core'], 'CoreHull3', [(x, s*.285, z) for x in (1.60, RF) for s in (1, -1) for z in (high, low-.07)])
shape(O['Cowl'], 'CowlHull1', [(x, s*RW, z) for x in (RB, RF) for s in (1, -1) for z in (RL, RT)])
for i, (foot, xs) in enumerate((((F,), (1.42, .98)), ((R(1), R(-1)), (1.12, .56)))): shape(O['AltCowl'], f'AltHull{i+1}', [(q[0]+dx, q[1]+ds, q[2]) for q in foot for dx in (.05, -.05) for ds in (.03, -.03)]+[(x, s*.25, low) for x in xs for s in (1, -1)])
for s in (1, -1): empty('exhaustTransform', (-s*(PORT[0]+.087), PORT[1]-.02, -(L/2-.34)), 180, root)
def reverse(path):                                       # the crankshaft turns as always, so seen from behind the propeller now turns to the left
    mu = Mu().read(path); hold = next(o for o in mu.obj.children if o.transform.name == 'PropAnim'); clip = next(k for k in hold.animation.clips if k.name.endswith('Spin'))
    for cu in clip.curves:
        if cu.property.endswith('.y'):
            for k in cu.keys: k.value = -k.value; k.tangent = tuple(-t for t in k.tangent)
    mu.write(path)
f = sys.argv[1]+'/liberty_pusher.mu'; finish(root, L, f, L-.123); animate(f, 'libertyPusher'); reverse(f)
