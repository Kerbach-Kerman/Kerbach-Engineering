"""Interiors (IVA) of the enclosed turrets, one template for all: painted shell with see-through windows, the breeches of the guns, gunsight, grips, ammunition box and a seat.
Usage: python turret_iva.py OUTDIR [name]   writes OUTDIR/turret_iva_<name>.mu (beside the parts, because it shares kerbach_guns.png), OUTDIR/kerbach_turret_iva.png and OUTDIR/../Spaces/turret_iva_<name>.cfg.
New ball turret = one INTERIORS line with its half width, windows and guns; its part's .cfg then asks for INTERNAL { name = kerbachTurret_<name> }.
Everything hangs under TurretPivot, which sits and points like the part's pitchTransform. The plugin (plugin/TurretView.cs) moves it with the guns; without it the interior stays put.
Below TurretPivot: Shell turns with the guns; Gunner (seat, eyes, sight, breeches) is also turned over by the plugin when the turret sits on top of an aircraft."""
from ball_turrets import *
from PIL import Image, ImageDraw
W_, H_ = 2048, 1024
RECT_I = dict(shell=(8, 8, 2032, 536), side=(8, 560, 448, 448), green=(480, 560, 64, 64), dark=(560, 560, 64, 64), frame=(640, 560, 64, 64), pad=(720, 560, 128, 128), box=(864, 560, 256, 128), belt=(1136, 560, 180, 100), reticle=(480, 720, 256, 256))
class I(S):
    """S on the interiors' picture, seen from inside."""
    rects = RECT_I
    @staticmethod
    def at(name, u, v): x, y, w, h = RECT_I[name]; return (x+u*w)/W_, 1-(y+v*h)/H_

# r = radius, half = half its width, panes and front = as painted outside, muzzle = pivot to muzzles, guns = (gun, sideways, height)
Interior = namedtuple('Interior', 'r half panes front muzzle guns')
INTERIORS = dict(sperry=Interior(R, HALF, PANES, .192, 1.130, (('anm2', .305, 0), ('anm2', -.305, 0))))
EYE, SIGHT = (-.10, .04), (.40, -.10)                   # (ahead of the ball's middle, up) of the kerbal's eyes and of the gunsight's housing

def material(name, shader, tex, bump=None, cut=None):
    mat = bpy.data.materials.new(name); p = mat.mumatprop; p.shaderName = shader
    for g in (p.texture, p.color, p.float2, p.float3, p.vector): g.properties.clear()
    for n, t, k in (('_MainTex', tex, 0),)+((('_BumpMap', bump, 1),) if bump else ()): i = p.texture.properties.add(); i.name, i.tex, i.type = n, t, k
    i = p.color.properties.add(); i.name, i.value = '_Color', (1, 1, 1, 1)
    if bump: i = p.color.properties.add(); i.name, i.value = '_SpecColor', (.5, .5, .5, 1); i = p.float3.properties.add(); i.name, i.value = '_Shininess', .35
    if cut: i = p.float3.properties.add(); i.name, i.value = '_Cutoff', cut
    return mat

def interior(out, name):
    k = INTERIORS[name]; P, L = k.muzzle, 2*k.muzzle; lat = math.asin(k.half/k.r); r = k.r*.975; root, guns = begin('turret_iva_'+name); shell = material('kerbach_turret_iva', 'KSP/Alpha/Cutoff', 'kerbach_turret_iva', cut=.5)
    # KSP hangs an interior in its part turned by Unity's Euler(90, 0, 180); undo that, then stand where pitchTransform stands
    rx, rz = M(((1, 0, 0), (0, 0, -1), (0, 1, 0))), M(((-1, 0, 0), (0, -1, 0), (0, 0, 1))); sw = M(((1, 0, 0), (0, 0, 1), (0, 1, 0))); rest = (sw@(rx@rz)@sw).inverted()
    pivot = empty('TurretPivot', (0, 0, 0), 0, root); pivot.rotation_euler = (rest@M.Rotation(math.pi, 3, 'Z')).to_euler(); pivot.location = rest@V((0, 0, .120))
    man = empty('Gunner', (0, 0, 0), 0, pivot); man.rotation_euler = (0, math.pi, 0)                       # head towards the aircraft
    # shell: the outside's faces, turned inwards
    b = I(L); m = 20; T = [2*math.pi*j/m-math.pi for j in range(m+1)]; A = [lat*q for q in (-1, -.64, -.22, .22, .64, 1)]; c = b.p(P, 0, 0)
    pt = lambda t, a: b.p(P-r*math.cos(a)*math.cos(t), r*math.sin(a), r*math.cos(a)*math.sin(t))
    for a0, a1 in zip(A, A[1:]):
        for t0, t1 in zip(T, T[1:]): q = [(t0, a0), (t1, a0), (t1, a1), (t0, a1)]; f = [pt(*z) for z in q]; b.face(f, [b.at('shell', (t+math.pi)/(2*math.pi), .5+a/lat/2) for t, a in q], c-sum(f, V((0, 0, 0)))/4)
    r_ = r*math.cos(lat)
    for q in (1, -1): b.face([b.p(P-r_*math.cos(t), q*r*math.sin(lat), r_*math.sin(t)) for t in T[:-1]], [b.at('side', .5-.5*math.cos(t), .5-.5*math.sin(t)) for t in T[:-1]], V((-q, 0, 0)))
    # what surrounds the gunner; here "up" is towards the kerbal's head
    g, n = S(L), I(L)
    for gun, side, h in k.guns:
        n0 = len(g.v); g.gun = gun; DRAW[gun].body(g); g.gun = None
        for i in range(n0, len(g.v)): g.v[i] = g.v[i]+V((side, h, 0))
        q = 1 if side > 0 else -1; d = VIEW[gun]; x = d[0]+.13; n.blk('frame', x-.06, x+.40, h-.100, h-.066, .030, side, own=True); n.slab('belt', [(x-.045, .100), (x+.045, .100), (x+.045, .345), (x-.045, .345)], .010, side-q*.015, own=True, skip='tb')      # cradle, belt going up to the box
    n.blk('green', P-.12, P+.16, .335, .440, .325, own=True, skip='b'); n.face([n.p(x, q, .335) for x, q in ((P-.12, -.325), (P+.16, -.325), (P+.16, .325), (P-.12, .325))], [n.at('box', *q) for q in ((1, 1), (1, 0), (0, 0), (0, 1))], V((0, -1, 0)))      # reads right for a gunner looking up
    sx, sy = P-SIGHT[0], SIGHT[1]; ey = EYE[1]
    n.blk('dark', sx-.02, sx+.06, sy-.085, sy, .055, own=True); n.bar('frame', sx+.02, 0, sy-.045, .012, .262, 6, '')                                                                            # sight on a bar from gun to gun
    for q in (1, -1): n.blk('dark', sx-.004, sx+.004, sy, ey+.060, .004, q*.056, own=True, skip='b')
    n.blk('dark', sx-.004, sx+.004, ey+.060, ey+.068, .060, own=True); z = I(L); z.face([z.p(sx, a, ey+u) for a, u in ((-.052, -.052), (.052, -.052), (.052, .052), (-.052, .052))], [z.at('reticle', *q) for q in ((0, 1), (1, 1), (1, 0), (0, 0))], V((0, 0, -1)))
    for q in (1, -1): n.blk('dark', sx+.006, sx+.034, sy-.170, sy-.040, .014, q*.125, own=True)                                                                                           # control handles, hanging from the same bar
    n.slab('pad', [(P+.300, -.330), (P+.345, -.330), (P+.390, .200), (P+.345, .200)], .150, own=True)                                                                                           # backrest
    O = [b.make('Shell', shell, pivot, AIM), g.make('Breeches', guns, man, AIM), n.make('Fittings', shell, man, AIM), z.make('Reticle', material('kerbach_turret_reticle', 'KSP/Alpha/Unlit Transparent', 'kerbach_turret_iva'), man, AIM)]      # the ring glows by itself
    eyes = empty('Eyes', (0, EYE[0], EYE[1]), 0, man); seat = empty('Seat', (0, EYE[0]-.02, EYE[1]-.42), 0, man)
    l = bpy.data.lights.new('Lamp', 'POINT'); l.color = (1, .93, .80); l.energy = 600; l.use_custom_distance = True; l.cutoff_distance = 1.2
    for i in range(32): l.mulightprop.cullingMask[i] = i in (16, 20)                                                                                                                   # kerbals and interiors only
    lamp = bpy.data.objects.new('Lamp', l); bpy.context.collection.objects.link(lamp); lamp.parent = man; lamp.location = (0, .05, .24)
    for o in bpy.data.objects: o.muproperties.layer = 20
    bpy.context.view_layer.update(); bpy.context.view_layer.objects.active = root; print(bpy.ops.export_object.ksp_mu(filepath=f'{out}/turret_iva_{name}.mu')); print('total', sum(len(o.data.polygons) for o in O), 'triangles')
    os.makedirs(out+'/../Spaces', exist_ok=True)
    open(f'{out}/../Spaces/turret_iva_{name}.cfg', 'w').write(f"""// Interior of a turret. KerbachTurretView is in Plugins/KerbachEngineering.dll and turns the view with the guns. Written by turret_iva.py.
INTERNAL
{{
	name = kerbachTurret_{name}
	MODEL
	{{
		model = KerbachEngineering/Parts/turret_iva_{name}
	}}
	MODULE
	{{
		name = InternalSeat
		seatTransformName = Seat
		allowCrewHelmet = true
	}}
	MODULE
	{{
		name = KerbachTurretView
		pivotName = TurretPivot
		outsideName = pitchTransform
	}}
}}
""")

def picture(out):
    """Painted at double size. Windows and everything round the sight's ring are cut out through the alpha channel."""
    import random; K = 2; rnd = random.Random(4); k = INTERIORS['sperry']; lat = math.degrees(math.asin(k.half/k.r)); im = Image.new('RGB', (W_*K, H_*K), (70, 78, 58)); al = Image.new('L', im.size, 255); d, a = ImageDraw.Draw(im), ImageDraw.Draw(al)
    GREEN, DARK, FRAME, PALE = (140, 152, 108), (58, 60, 62), (106, 116, 84), (172, 184, 142)
    s = lambda q: [(x*K, y*K) for x, y in q]
    def rec(b, c, **w): d.rectangle([v*K for v in b], fill=c, **w)
    def dot(x, y, r=3): d.ellipse([(x-r-1)*K, (y-r)*K, (x+r+1)*K, (y+r+2)*K], fill=(52, 58, 42)); d.ellipse([(x-r)*K, (y-r)*K, (x+r)*K, (y+r)*K], fill=(136, 144, 116))
    def row(p, q, step=26):
        n = max(1, round(math.dist(p, q)/step)); [dot(p[0]+(q[0]-p[0])*(i+.5)/n, p[1]+(q[1]-p[1])*(i+.5)/n) for i in range(n)]
    x0, y0, w, h = RECT_I['shell']; X = lambda t: x0+w*(t+180)/360; Y = lambda v: y0+h*(.5+v/lat/2); rec((0, 0, W_, y0+h+8), GREEN)
    for t in range(-180, 181, 30): rec((X(t)-7, 0, X(t)+7, y0+h+8), FRAME); d.line(s([(X(t)-7, 0), (X(t)-7, y0+h+8)]), fill=PALE, width=2*K); [dot(X(t), Y(v), 2.6) for v in range(-44, 45, 8)]      # ribs
    for v in (-33, 33): rec((0, Y(v)-9, W_, Y(v)+9), FRAME); d.line(s([(0, Y(v)-9), (W_, Y(v)-9)]), fill=PALE, width=2*K); row((x0, Y(v)), (x0+w, Y(v)))
    def window(q, cut, e=15):
        cx, cy = (sum(p[i] for p in q)/len(q) for i in (0, 1)); big = lambda e: [(x+(x-cx)/max(1e-6, math.hypot(x-cx, y-cy))*e*1.3, y+(y-cy)/max(1e-6, math.hypot(x-cx, y-cy))*e*1.3) for x, y in q]
        d.polygon(s(big(e+3)), fill=(50, 56, 40)); d.polygon(s(big(e)), fill=FRAME); d.line(s(big(e)+big(e)[:2]), fill=PALE, width=2*K); o = big(e*.5); step = 24
        for p, z in zip(o, o[1:]+o[:1]): (row(p, z, step) if math.dist(p, z) > step*.8 else None)
        a.polygon(s(q), fill=0)
    for t0, t1, v0, v1, slope in k.panes:
        for q in (1, -1): window([(X(t0), Y(q*v0)), (X(t1), Y(q*v0)), (X(t1), Y(q*v1)), (X(t0), Y(q*(v1-slope)))], True)
    ang = math.asin(k.front/k.r); ring = []                                                                # round front window: circle on the ball, in degrees round it and across it
    for i in range(72): u = 2*math.pi*i/72; f, q, z = math.cos(ang), math.sin(ang)*math.cos(u), math.sin(ang)*math.sin(u); ring.append((X(math.degrees(math.atan2(z, f))), Y(math.degrees(math.asin(q)))))
    window(ring, True, 20); [dot(*ring[i][:2], 0) for i in ()]
    cx, cy = X(0), Y(0); [dot(cx+(x-cx)*1.14, cy+(y-cy)*1.14, 3.4) for x, y in ring[::4]]
    d.rounded_rectangle([X(148)*K, Y(-28)*K, (W_)*K, Y(28)*K], 14*K, outline=(48, 54, 38), width=4*K); rec((X(158)-7, Y(-9), X(158)+7, Y(9)), DARK)                                               # door behind the seat
    x0, y0, w, h = RECT_I['side']; rec((x0-8, y0-8, x0+w+8, y0+h+8), GREEN); cx, cy = x0+w/2, y0+h/2                                                                                              # flat side: spokes, hub, small window
    for i in range(8): u = math.pi*i/4; d.line(s([(cx, cy), (cx+w*.5*math.cos(u), cy+w*.5*math.sin(u))]), fill=FRAME, width=16*K); [dot(cx+w*q*math.cos(u), cy+w*q*math.sin(u), 2.6) for q in (.2, .27, .34, .41)]
    d.ellipse([(cx-w*.5)*K, (cy-w*.5)*K, (cx+w*.5)*K, (cy+w*.5)*K], outline=FRAME, width=20*K); d.ellipse([(cx-70)*K, (cy-70)*K, (cx+70)*K, (cy+70)*K], fill=FRAME, outline=PALE, width=3*K); [dot(cx+52*math.cos(i*math.pi/5), cy+52*math.sin(i*math.pi/5), 4) for i in range(10)]
    rr = w/2; q = [(cx+rr*.50, cy-rr*.42), (cx+rr*.68, cy-rr*.36), (cx+rr*.68, cy-rr*.06), (cx+rr*.50, cy-rr*.06)]; window(q, True, 11)
    for n, c in (('green', GREEN), ('dark', DARK), ('frame', FRAME), ('pad', (92, 66, 44)), ('box', (84, 86, 56)), ('belt', (30, 30, 32))): x0, y0, w, h = RECT_I[n]; rec((x0-7, y0-7, x0+w+7, y0+h+7), c); d.rectangle([(x0+3)*K, (y0+3)*K, (x0+w-3)*K, (y0+h-3)*K], outline=tuple(int(v*1.25) for v in c), width=2*K)
    x0, y0, w, h = RECT_I['pad']; [d.line(s([(x0+6, y0+h*i/4), (x0+w-6, y0+h*i/4)]), fill=(66, 46, 30), width=4*K) for i in (1, 2, 3)]
    x0, y0, w, h = RECT_I['belt']
    for i in range(12): y = y0+h*(i+.5)/12; rec((x0+w*.36, y-3, x0+w, y+3), (168, 142, 84)); d.polygon(s([(x0+w*.36, y-3), (x0+w*.36, y+3), (x0+w*.04, y)]), fill=(150, 96, 62)); rec((x0+w*.5, y-4, x0+w*.58, y+4), (104, 106, 108))
    from PIL import ImageFont
    x0, y0, w, h = RECT_I['box']; d.text(((x0+w/2)*K, (y0+h/2)*K), 'KAL .50', font=ImageFont.truetype(os.path.dirname(os.path.abspath(__file__))+'/SairaStencilOne-Regular.ttf', 46*K), fill=(226, 222, 200), anchor='mm')
    x0, y0, w, h = RECT_I['reticle']; cx, cy = x0+w/2, y0+h/2; rec((x0-7, y0-7, x0+w+7, y0+h+7), (255, 150, 40)); a.rectangle([(x0-7)*K, (y0-7)*K, (x0+w+7)*K, (y0+h+7)*K], fill=0)                 # glowing ring and dot: only these stay
    a.ellipse([(cx-88)*K, (cy-88)*K, (cx+88)*K, (cy+88)*K], outline=255, width=5*K); a.ellipse([(cx-5)*K, (cy-5)*K, (cx+5)*K, (cy+5)*K], fill=255)
    for u in range(4): c_, s_ = ((1, 0), (0, 1), (-1, 0), (0, -1))[u]; a.line(s([(cx+c_*58, cy+s_*58), (cx+c_*112, cy+s_*112)]), fill=255, width=5*K)
    import numpy as np
    from PIL import ImageFilter
    g = np.random.default_rng(3); no = np.asarray(Image.fromarray((g.random((90, 180))*255).astype('u1')).resize((W_, H_), Image.BICUBIC), 'f4')/255-.5; q = np.asarray(im.resize((W_, H_), Image.BOX), 'f4')*(1+.16*no)[..., None]
    x0, y0, w, h = RECT_I['reticle']; q[y0-7:y0+h+7, x0-7:x0+w+7] = (255, 150, 40)
    Image.fromarray(np.dstack([np.clip(q, 0, 255).astype('u1'), np.asarray(al.resize((W_, H_), Image.BOX))]), 'RGBA').save(out+'/kerbach_turret_iva.png')

if __name__ == '__main__': picture(sys.argv[1]); interior(sys.argv[1], sys.argv[2] if len(sys.argv) > 2 else 'sperry')
