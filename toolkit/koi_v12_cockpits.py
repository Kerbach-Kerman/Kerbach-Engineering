"""Cockpits of the early V12s: Il-2, Hurricane I, Ju 87 B (two seats), He 51 and Fury. cockpits.py adds them to its COCKPITS table.
Everything here is written in the drawings' own measures, x behind the spinner's tip and heights from the propeller line, and moved to the cockpit's own zero (the joint) at the end.
The skin is the same Body as the engine's cowl (koi_v12_shapes.py), so the two always meet. Hoods are cut out of that skin: follow() walks up a section."""
from koi_v12_shapes import BODIES, linear
def width(b, x, u):
    """Half width of the skin at a height, above the widest place."""
    h = b.half(x); i = max(range(25), key=lambda i: h[i][0]); P = h[:i+1]
    for (s0, u0), (s1, u1) in zip(P, P[1:]):
        if u1 <= u <= u0: return s0+(s1-s0)*(u0-u)/max(1e-9, u0-u1)
    return 0 if u > h[0][1] else h[i][0]
def above(b, x, s):
    """Height of the upper skin at a distance from the middle."""
    for (s0, u0), (s1, u1) in zip(b.half(x), b.half(x)[1:]):
        if s0 <= s <= s1: return u0+(u1-u0)*(s-s0)/max(1e-9, s1-s0)
def follow(b, x, u0, u1=None, x1=None, n=8):
    """Points (x, side, up) up the section from one height to another or to the crown; x1 = where a slanted hoop ends."""
    P = []; t = b.half(x if x1 is None else x1)[0][1]; top = t if u1 is None else u1
    for i in range(n+1):
        f = i/n; f = 1-(1-f)**1.7 if u1 is None else f; u = u0+(top-u0)*f; X = x if x1 is None else x+(x1-x)*(u-u0)/(t-u0); h = b.half(X)[0][1]; P.append((X, 0 if u1 is None and i == n else width(b, X, min(u, h-.0005)), u if u1 is not None or i < n else h))
    return tuple(P)
def bays(b, hoops, sill, rail, m=(.018, .018), glass=(True, True)):
    """A framed hood between hoops (x at the sill, x at the crown or None): side panes from the sill to the rail, and panes across above it."""
    o = []
    for (a, a1), (c, c1) in zip(hoops, hoops[1:]):
        sl = lambda x, x1, u, v: follow(b, x, u, v, x1)
        up = lambda x, x1: (lambda F: tuple(p for p in F if p[2] >= rail-1e-6))(follow(b, x, sill, None, x1, 24)); lo = lambda x, x1: (lambda F: tuple(p for p in F if p[2] < rail-1e-6))(follow(b, x, sill, None, x1, 24))
        A, B = up(a, a1), up(c, c1); n = min(len(A), len(B)); A, B = A[-n:], B[-n:]
        o += [(lo(a, a1)+A[:1], lo(c, c1)+B[:1], (*m, .030, .010), glass[0], 'both'), (A, B, (*m, .010, 0), glass[1], 'across')]
    return o
def entry(Cockpit, id, **k):
    b = BODIES[id]; L, Z = b.L, b.ZE; X = lambda x: round(x-L, 5); U = lambda u: None if u is None else round(u-Z, 5); P3 = lambda p: (X(p[0]), p[1], U(p[2])); end = b.rooms[-1][0]
    cuts = tuple((X(x), tuple((round(s, 5), round(u-Z, 5)) for s, u in h[::-1])) for x, h in b.rooms); body = tuple((x, max(p[0] for p in c), max(c)[1], c[-1][1], c[0][1], 3, 2.3) for x, c in cuts)
    sill = tuple((X(x), s, U(u)) for x, s, u in k['sill']); line = lambda P: [(X(x), U(u)) for x, u in P]; pit = k.get('pit')
    if pit: pit = {**pit, **{n: tuple(P3(p) for p in pit[n]) for n in ('arch', 'rest') if n in pit}, 'start': X(pit['start'])}
    bits = tuple(('scoop', *[P3(p) for p in q[1:]]) if q[0] == 'scoop' else ('mast', X(q[1]), *q[2:]) if q[0] == 'mast' else ('step', [P3(p) for p in q[1]]) if q[0] == 'step' else ('gunner', X(q[1]), U(q[2]), X(q[3]), X(q[4])) if q[0] == 'gunner' else ('rail', X(q[1]), X(q[2])) if q[0] == 'rail' else ('headplate', U(q[1])) if q[0] == 'headplate' else q for q in k['bits'])+(('ribs',),)
    hood = tuple((X(x), tuple((q[-2], U(q[-1])) for q in P)) for x, P in k['hood']); panes = tuple(tuple(tuple(P3(q) for q in c) if isinstance(c, tuple) and isinstance(c[0], tuple) else c for c in p) for p in k['panes'])
    return Cockpit(k['title'], k['era'], k['country'], X(end), body, sill, P3(k['foot']), P3(k['brow']) if k.get('brow') else None, tuple(P3(p) for p in k['arch']) if k.get('arch') else None, hood, tuple(X(x) for x in k['tail']) if k.get('tail') else None,
        tuple((line(P), n) for P, n in k['lines']), [line(P) for P in k['rivets']], tuple(line(k['studs'])), tuple(line(k.get('caps', ()))), bits, X(k['panel']), (X(k['eye'][0]), U(k['eye'][1])), k['kg'], k['fuel'], k['cost'], k['tags'], k['text'], k['wall'], None, None, None, None, cuts, panes, pit)

def entries(Cockpit):
    o = {}; S = lambda b: (lambda x, u: (x, width(b, x, u), u)); T = lambda b: (lambda x, s: (x, s, above(b, x, s)))
    # ---- Il-2, single seat, 1941: the armoured body from the firewall to its rear edge
    b = BODIES['il2']; w, t = S(b), T(b); F = lambda x, u0, u1=None: follow(b, x, u0, u1); top = ((3.88, .150, 1.075), (3.88, .075, 1.088), (3.88, 0, 1.092)); low = ((3.50, .165, above(b, 3.5, .165)+.004), (3.50, .08, above(b, 3.5, .08)+.004), (3.50, 0, .794)); on = lambda f: tuple(p+(q-p)*f for p, q in zip(low[0], top[0]))
    o['il2'] = entry(Cockpit, 'il2', title='Ilyushin Il-2 Cockpit', era='ww2early', country='ussr', sill=((3.50, .165, None), (3.62, None, .705), (3.77, None, .59), (3.90, None, .43), (4.03, None, .43), (4.32, None, .43), (4.60, None, .43), (4.86, None, .425), (5.12, None, .42), (5.126, .04, None)),
        foot=low[0], brow=top[0], arch=(w(4.03, .43), w(4.03, 1.03), (4.03, 0, 1.12)), hood=((4.04, F(4.04, .43)), (4.60, F(4.60, .43))), tail=(4.60, 5.12),
        panes=[(low, top, (.034, .030, .026, 0), True, 'across'),
               ((low[0], tuple(v+.0001 for v in low[0])), (w(3.62, .705), on(.33)), (w(3.77, .59), on(.72)), (w(3.90, .43), top[0]), F(4.03, .43, 1.06), (.004, .045, .034, .020), True, 'both'),
               (top, F(4.03, 1.06), (.012, .030, .012, 0), False, 'across'),
               (F(4.03, .43, 1.0), F(4.32, .43, 1.0), (.050, .014, .100, .075), True, 'both'), (F(4.32, .43, 1.0), F(4.60, .43, 1.0), (.014, .050, .100, .075), True, 'both'),
               (F(4.03, 1.0), F(4.60, 1.0), (.050, .050, .012, 0), True, 'across'),
               (F(4.60, .43, .87), F(4.86, .425, .85), F(5.137, .42, .775), (.025, .030, .085, .030), True, 'both'), (F(4.60, .87), F(4.86, .85), F(5.137, .775), (.01, .01, .01, 0), False, 'across')],
        lines=(([(2.90, .72), (2.90, -.63)], 1), ([(3.50, .77), (3.50, -.62)], 2), ([(2.84, .165), (3.50, .16), (5.70, .10)], 1), ([(5.70, .67), (5.70, -.55)], 2), ([(5.12, .90), (5.12, .42), (5.70, .42)], 1), ([(2.84, -.40), (3.3, -.33), (4.4, -.33), (5.2, -.41), (5.83, -.45)], 1), ([(4.60, .16), (4.60, -.33)], 1),
               ([(2.94, .30), (3.12, .30), (3.12, .50), (2.94, .50), (2.94, .30)], 0), ([(4.03, .40), (5.45, .40)], 0)),
        rivets=[[(3.20, .72), (3.20, .20)], [(3.85, .12), (3.85, -.31)], [(4.22, .12), (4.22, -.31)], [(5.05, .10), (5.05, -.37)], [(5.40, .60), (5.40, -.40)], [(3.55, .60), (3.55, .20)]], studs=((2.97, .33), (3.09, .33), (2.97, .47), (3.09, .47)), caps=((4.95, .27),),
        bits=(('mast', 5.66, .95), ('grip',)), panel=3.80, eye=(4.30, .880), kg=640, fuel=300, cost=300, wall='grey', tags='il-2 il2 ilyushin sturmovik am-38 am38 ground attack soviet russian vvs armoured armored cockpit canopy pilot command',
        text="The pilot's end of the Il-2 Sturmovik, first version with one seat. The whole piece is the real one's armoured bathtub, from the firewall to the rear edge of the plating, which is why it weighs more than twice as much as a fighter's cockpit and shrugs off rifle fire. Thick glass in front, thick glass behind the headrest. One of its fuel tanks sits under the seat. Attach an AM-38: both ends are the Il-2's own fuselage and meet without a step.")
    # ---- Hurricane Mk I
    b = BODIES['hurricane']; w, t = S(b), T(b); low = ((2.88, .115, above(b, 2.88, .115)+.004), (2.88, .055, above(b, 2.88, .055)+.004), (2.88, 0, .590)); top = ((3.19, .100, .845), (3.19, .05, .857), (3.19, 0, .861)); on = lambda f: tuple(p+(q-p)*f for p, q in zip(low[0], top[0])); H = ((3.16, 3.27), (3.43, 3.54), (3.74, 3.82), (4.05, None)); h0 = follow(b, 3.16, .49, None, 3.27, 24)
    o['hurricane'] = entry(Cockpit, 'hurricane', title='Hawker Hurricane Mk I Cockpit', era='ww2early', country='uk', sill=((2.88, .115, None), (2.95, None, .555), (3.05, None, .52), (3.16, None, .49), (3.43, None, .49), (3.74, None, .49), (4.05, None, .49)),
        foot=low[0], brow=top[0], arch=(h0[0], h0[12], h0[-1]), hood=((3.20, follow(b, 3.20, .49)), (4.05, follow(b, 4.05, .49))), tail=None,
        panes=[(low, top, (.022, .020, .020, 0), True, 'across'), ((low[0], tuple(v+.0001 for v in low[0])), (w(2.95, .555), on(.24)), (w(3.05, .52), on(.58)), tuple(p for p in h0 if p[2] < .845), (.004, .026, .024, .018), True, 'both'), (top, tuple(p for p in h0 if p[2] >= .82), (.01, .01, .01, 0), False, 'across')]+bays(b, H, .49, .745),
        lines=(([(2.32, .175), (2.88, .165)], 2), ([(2.88, .57), (2.88, -.40)], 2), ([(2.88, .135), (3.96, .20)], 1), ([(3.96, .20), (3.96, -.36)], 1), ([(2.32, -.29), (2.9, -.27), (3.5, -.33), (3.96, -.42), (4.51, -.52)], 1), ([(3.0, .455), (4.51, .455)], 1), ([(4.05, .86), (4.05, .46)], 1), ([(4.50, .84), (4.50, -.72)], 1), ([(3.70, .12), (3.83, .12), (3.83, .02), (3.70, .02), (3.70, .12)], 0))+tuple(([(3.98, u), (4.51, u-.01)], 0) for u in (.33, .22, .10, -.02, -.14, -.26, -.38)),
        rivets=[[(2.55, .50), (2.55, .20)], [(2.59, .50), (2.59, .20)], [(2.55, .14), (2.55, -.26)], [(2.59, .14), (2.59, -.26)], [(3.10, .11), (3.10, -.26)], [(3.40, .13), (3.40, -.30)], [(3.62, .14), (3.62, -.33)]], studs=((2.84, .205), (2.84, .125), (2.92, .105), (2.36, .205), (3.90, .155), (3.90, -.30), (2.92, -.23), (2.84, -.24)), caps=(),
        bits=(('mirror',), ('spine',), ('rail', 3.46, 4.04), ('scoop', (3.18, .255, -1.00), (3.186, .268, -1.02), (3.25, .280, -1.045), (3.50, .285, -1.085), (3.85, .285, -1.085), (4.18, .275, -1.02), (4.46, .255, -.84))), panel=3.10, eye=(3.62, .715), kg=280, fuel=165, cost=255, wall='green',
        tags='hurricane hawker merlin fighter british raf battle of britain cockpit canopy pilot command',
        text="The pilot's office of the Hurricane Mk I: a framed hood that slides back over the hump, a flat bulletproof windscreen and fabric over stringers behind the pilot. The radiator bath hangs under the seat, as on the real aircraft, and the reserve tank sits in front of the instrument panel. Attach a Merlin III: both ends are the Hurricane's own fuselage and meet without a step.")
    # ---- Ju 87 B: pilot and gunner under one long glasshouse
    b = BODIES['ju87']; w, t = S(b), T(b); F = lambda x, u0, u1=None: follow(b, x, u0, u1); low = ((3.18, .150, above(b, 3.18, .15)+.004), (3.18, .07, above(b, 3.18, .07)+.004), (3.18, 0, .80)); top = ((3.41, .150, 1.030), (3.41, .075, 1.040), (3.41, 0, 1.043)); on = lambda f: tuple(p+(q-p)*f for p, q in zip(low[0], top[0])); f36 = F(3.60, .59, None)
    o['ju87'] = entry(Cockpit, 'ju87', title='Junkers Ju 87 B Stuka Cockpit', era='ww2early', country='de', sill=((3.18, .150, None), (3.32, None, .70), (3.46, None, .645), (3.60, None, .59), (3.605, None, .55), (3.88, None, .55), (4.14, None, .55), (4.41, None, .55), (4.67, None, .55), (4.98, None, .55), (5.28, None, .55), (5.55, None, .55), (5.80, None, .50)),
        foot=low[0], brow=top[0], arch=(w(3.60, .59), w(3.60, 1.04), (3.60, 0, 1.117)), hood=((3.61, F(3.61, .55)), (5.68, ((.29, .62), (.15, .72), (0, .74)))), tail=None,
        panes=[(low, top, (.028, .024, .022, 0), True, 'across'), ((low[0], tuple(v+.0001 for v in low[0])), (w(3.32, .70), on(.42)), (w(3.46, .645), top[0]), F(3.60, .59, 1.05), (.004, .030, .030, .022), True, 'both'), (top, F(3.60, 1.05), (.012, .022, .012, 0), True, 'across')]
              +bays(b, ((3.60, None), (3.88, None), (4.14, None), (4.41, None), (4.67, None), (4.98, None), (5.28, None), (5.55, None)), .55, .91)+[(F(5.55, .55), F(5.80, .505), (.022, .030, .022, 0), True, 'across')],
        lines=(([(2.72, .47), (3.60, .47)], 1), ([(2.76, .73), (2.76, .47)], 1), ([(3.12, .77), (3.15, .47)], 0), ([(2.72, .10), (5.80, .07), (6.0, .068)], 1), ([(3.60, .41), (5.99, .40)], 1), ([(5.0, .52), (5.0, .40)], 1), ([(4.30, .52), (4.30, .41)], 1), ([(5.75, .47), (5.75, .07)], 2), ([(5.16, .07), (5.16, -.42)], 1), ([(2.72, -.42), (3.4, -.36), (4.5, -.36), (5.4, -.45), (6.0, -.50)], 1), ([(4.32, .465), (4.89, .455), (4.89, .435), (4.32, .445), (4.32, .465)], 0),
               ([(4.42, .33), (4.53, .33), (4.53, .295), (4.42, .295), (4.42, .33)], 0), ([(5.20, .32), (5.31, .32), (5.31, .285), (5.20, .285), (5.20, .32)], 0)),
        rivets=[[(3.32, .45), (3.32, .11)], [(3.62, .39), (3.62, .10)], [(4.36, .39), (4.36, .10)], [(4.72, .39), (4.72, .10)], [(5.38, .38), (5.38, -.42)], [(5.73, .06), (5.73, -.46)], [(3.0, .06), (3.0, -.36)], [(4.0, .06), (4.0, -.33)], [(2.8, .28), (5.7, .25)]], studs=((2.79, .50), (3.07, .50), (4.29, .34), (2.75, .345)), caps=((2.76, .27),),
        bits=(('mast', 4.89, .62), ('gunner', 5.02, .885, 4.52, 5.72), ('grip',)), panel=3.48, eye=(3.98, .885), kg=390, fuel=220, cost=300, wall='grey', tags='ju 87 ju87 stuka junkers jumo dive bomber german luftwaffe two seat gunner cockpit canopy pilot command',
        text="The long glasshouse of the Ju 87 B Stuka, with the pilot in front and the gunner looking back over the tail. The pilot sits high to see over the engine and down at the target; the gunner's machine gun is only for show here, so bolt a real one behind the hood if you need it. Attach a Jumo 211: both ends are the Stuka's own fuselage and meet without a step.")
    # ---- He 51, open
    b = BODIES['he51']; w, t = S(b), T(b); low = ((2.88, .115, above(b, 2.88, .115)+.004), (2.88, .06, above(b, 2.88, .06)+.004), (2.88, 0, .825)); top = ((3.05, .088, .945), (3.05, .045, .958), (3.05, 0, .962)); on = lambda f: tuple(p+(q-p)*f for p, q in zip(low[0], top[0])); t_ = lambda x, s: (x, s, above(b, x, s)+.004)
    o['he51'] = entry(Cockpit, 'he51', title='Heinkel He 51 Cockpit', era='interwar', country='de', sill=((2.88, .115, None), (2.94, .155, None), (3.02, .195, None), (3.10, .225, None), (3.14, .238, .748), (3.22, .250, .722), (3.34, .256, .708), (3.48, .250, .702), (3.60, .222, .708), (3.69, .175, .722), (3.74, .125, None)),
        foot=low[0], hood=((3.74, ()),), panes=[(low, top, (.018, .016, .016, 0), True, 'across'), ((low[0], tuple(v+.0001 for v in low[0])), (t_(2.95, .160), on(.38)), (t_(3.03, .200), on(.78)), (t_(3.10, .225), top[0]), (.004, .016, .020, .012), True, 'both')],
        lines=(([(2.19, .30), (4.30, .245)], 1), ([(2.19, -.05), (4.30, -.02)], 1), ([(2.76, .80), (2.76, -.50)], 2), ([(3.74, .74), (3.74, -.51)], 1), ([(2.76, .56), (3.74, .50)], 0))+tuple(([(3.76, a), (4.30, c)], 0) for a, c in ((.56, .50), (.40, .37), (.13, .11), (-.16, -.13), (-.29, -.25), (-.40, -.34))),
        rivets=[[(2.45, .70), (2.45, .33)], [(2.45, .26), (2.45, -.46)], [(3.10, .50), (3.10, .30)], [(3.42, .48), (3.42, -.40)], [(3.10, .24), (3.10, -.42)]], studs=tuple((x, u) for x in (2.24, 2.48, 2.72) for u in (.325, -.08)), caps=((2.52, .62),),
        bits=(('step', [(3.86, .39, -.16), (3.86, .47, -.22), (3.98, .47, -.22), (3.98, .385, -.16)]),), panel=2.96, eye=(3.47, .925), kg=250, fuel=150, cost=215, wall='grey', tags='he 51 he51 heinkel bmw biplane fighter german luftwaffe spain open cockpit windscreen pilot command',
        pit=dict(roll=.017, start=3.13, sight=(.10, -.075), rest=((3.74, .100, .885), (3.86, .104, .868), (3.98, .098, .842), (4.10, .080, .805), (4.21, .050, .765), (4.29, .015, .733))),
        text="The open cockpit of the He 51, the Luftwaffe's first fighter: a small windscreen, a padded rim, a headrest and plenty of fresh air. The fuselage is steel tube, metal panels in front and fabric behind. The fuel tank sits between the engine and the instrument panel. Attach a BMW VI: both ends are the He 51's own fuselage and meet without a step.")
    # ---- Fury, open
    b = BODIES['fury']; w, t = S(b), T(b); t_ = lambda x, s: (x, s, above(b, x, s)+.004); low = (t_(3.26, .095), t_(3.26, .05), (3.26, 0, .620)); top = ((3.40, .075, .735), (3.40, .04, .745), (3.40, 0, .748)); on = lambda f: tuple(p+(q-p)*f for p, q in zip(low[0], top[0]))
    o['fury'] = entry(Cockpit, 'fury', title='Hawker Fury Cockpit', era='interwar', country='uk', sill=((3.26, .095, None), (3.32, .140, None), (3.38, .175, None), (3.43, .195, None), (3.46, .208, .556), (3.55, .226, .540), (3.68, .236, .533), (3.82, .230, .533), (3.92, .200, .540), (3.98, .155, .552), (4.01, .115, None)),
        foot=low[0], hood=((4.01, ()),), panes=[(low, top, (.016, .014, .014, 0), True, 'across'), ((low[0], tuple(v+.0001 for v in low[0])), (t_(3.33, .146), on(.45)), (t_(3.43, .195), top[0]), (.004, .014, .018, .010), True, 'both')],
        lines=(([(2.13, .235), (3.08, .245), (4.27, .235)], 1), ([(2.13, -.43), (2.50, -.43)], 1), ([(3.03, .60), (3.03, .245)], 1), ([(3.44, .55), (3.44, .245)], 1), ([(3.02, .20), (3.02, -.50)], 0), ([(3.93, .53), (3.86, .245)], 0), ([(3.13, .50), (3.25, .49), (3.24, .42), (3.13, .42), (3.13, .50)], 0), ([(3.03, .015), (4.27, .012)], 0))+tuple(([(3.03, a), (4.27, c)], 0) for a, c in ((.13, .125), (-.11, -.11), (-.23, -.23), (-.35, -.34), (-.46, -.45))),
        rivets=[[(2.46, .50), (2.46, .28)], [(2.90, .53), (2.90, .28)], [(2.35, .19), (2.35, -.40)], [(2.75, .19), (2.75, -.50)], [(2.95, .19), (2.95, -.50)], [(3.46, .28), (3.86, .28)]], studs=((2.18, .205), (2.18, .115), (2.62, .20), (2.86, .20), (2.18, -.40), (2.18, -.46), (2.44, -.40)), caps=((2.62, .48),),
        bits=(('scoop', (2.36, .200, -.865), (2.365, .212, -.885), (2.43, .218, -.900), (2.62, .220, -.905), (2.85, .218, -.900), (3.02, .210, -.880), (3.13, .200, -.850)),), panel=3.33, eye=(3.80, .780), kg=230, fuel=145, cost=215, wall='green', tags='fury hawker kestrel biplane fighter british raf open cockpit windscreen pilot command',
        pit=dict(roll=.016, start=3.45, sight=(.10, -.075), rest=((4.01, .100, .668), (4.08, .102, .658), (4.15, .100, .641), (4.21, .092, .617), (4.265, .070, .588))),
        text="The open cockpit of the Hawker Fury, the RAF's first fighter to pass 200 miles an hour in level flight. Polished panels in front, fabric over stringers behind, a small windscreen and a view straight down a very pointed nose. The radiator hangs under the fuselage between the wheels, and the main tank is in front of the instrument panel. Attach a Kestrel: both ends are the Fury's own fuselage and meet without a step.")
    return o
