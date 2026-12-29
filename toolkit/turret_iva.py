"""Interiors (IVA) of the enclosed turrets, one template for all: painted shell with see-through windows, the breeches of the guns, gunsight, grips, ammunition box and a seat.
Usage: python turret_iva.py OUTDIR [name]   writes OUTDIR/turret_iva_<name>.mu (beside the parts, because it shares kerbach_guns.png), OUTDIR/kerbach_turret_iva.png and OUTDIR/../Spaces/turret_iva_<name>.cfg.
New ball turret = one INTERIORS line with its half width, windows and guns; its part's .cfg then asks for INTERNAL { name = kerbachTurret_<name> }.
Everything hangs under TurretPivot, which sits and points like the part's pitchTransform. The plugin (plugin/TurretView.cs) moves it with the guns; without it the interior stays put.
Below TurretPivot: Shell turns with the guns; Gunner (seat, eyes, sight, breeches) is also turned over by the plugin when the turret sits on top of an aircraft."""
from ball_turrets import *
from PIL import Image, ImageDraw
W_, H_ = 1024, 512
RECT_I = dict(green=(16, 16, 64, 64), dark=(96, 16, 64, 64), frame=(176, 16, 64, 64), pad=(256, 16, 128, 128), box=(400, 16, 256, 128), belt=(672, 16, 180, 100), reticle=(16, 176, 256, 256))
class I(S):
    """S on the interiors' picture, seen from inside."""
    rects = RECT_I
    @staticmethod
    def at(name, u, v): x, y, w, h = RECT_I[name]; return (x+u*w)/W_, 1-(y+v*h)/H_

# r = radius, half = half its width, panes and front = as painted outside, muzzle = pivot to muzzles, guns = (gun, sideways, height)
Interior = namedtuple('Interior', 'r half panes front muzzle guns')
INTERIORS = dict(sperry=Interior(R, HALF, PANES, .192, 1.130, (('anm2', .305, 0), ('anm2', -.305, 0))))
GUNNER = (0, .05, -.02)                                 # the eyes of the kerbal seen from outside: side, up, ahead, from the ball's middle; up is towards the aircraft
SIT = GUNNER[1]-.405
ON_TOP = (.15, .11)                                     # on top of an aircraft his head points away from it, where there is room: he and his chair (mesh GunnerChair) sit this much further up and ahead, or his face would be behind the ball's solid front
EYE, SIGHT = (-.10, .04), (.40, -.10)                   # (ahead of the ball's middle, up) of the kerbal's eyes and of the gunsight's housing

def material(name, shader, tex, bump=None, cut=None):
    mat = bpy.data.materials.new(name); p = mat.mumatprop; p.shaderName = shader
    for g in (p.texture, p.color, p.float2, p.float3, p.vector): g.properties.clear()
    for n, t, k in (('_MainTex', tex, 0),)+((('_BumpMap', bump, 1),) if bump else ()): i = p.texture.properties.add(); i.name, i.tex, i.type = n, t, k
    i = p.color.properties.add(); i.name, i.value = '_Color', (1, 1, 1, 1)
    if bump: i = p.color.properties.add(); i.name, i.value = '_SpecColor', (.5, .5, .5, 1); i = p.float3.properties.add(); i.name, i.value = '_Shininess', .35
    if cut: i = p.float3.properties.add(); i.name, i.value = '_Cutoff', cut
    return mat

def paint(): return material('kerbach_turret_iva', 'KSP/Alpha/Cutoff', 'kerbach_turret_iva', cut=.5)
def furniture(k):
    """Breeches, fittings and the sight's glowing ring round the gunner, for outside and inside."""
    P, L = k.muzzle, 2*k.muzzle
    # what surrounds the gunner; here "up" is towards the kerbal's head
    g, n = S(L), I(L)
    for gun, side, h in k.guns:
        n0 = len(g.v); g.gun = gun; DRAW[gun].body(g); g.gun = None
        for i in range(n0, len(g.v)): g.v[i] = g.v[i]+V((side, h, 0))
        q = 1 if side > 0 else -1; d = VIEW[gun]; x = d[0]+.13; n.blk('frame', x-.06, x+.40, h-.100, h-.066, .030, side, own=True); n.slab('belt', [(x-.045, .100), (x+.045, .100), (x+.045, .345), (x-.045, .345)], .010, side-q*.015, own=True, skip='tb')      # cradle, belt going up to the box
    n.blk('green', P-.13, P+.13, .335, .425, .270, own=True, skip='b'); n.face([n.p(x, q, .335) for x, q in ((P-.13, -.27), (P+.13, -.27), (P+.13, .27), (P-.13, .27))], [n.at('box', *q) for q in ((1, 1), (1, 0), (0, 0), (0, 1))], V((0, -1, 0)))      # reads right for a gunner looking up
    sx, sy = P-SIGHT[0], SIGHT[1]; ey = EYE[1]
    n.blk('dark', sx-.02, sx+.06, sy-.085, sy, .055, own=True); n.bar('frame', sx+.02, 0, sy-.045, .012, .262, 6, '')                                                                            # sight on a bar from gun to gun
    for q in (1, -1): n.blk('dark', sx-.004, sx+.004, sy, ey+.060, .004, q*.056, own=True, skip='b')
    n.blk('dark', sx-.004, sx+.004, ey+.060, ey+.068, .060, own=True); z = I(L); z.face([z.p(sx, a, ey+u) for a, u in ((-.052, -.052), (.052, -.052), (.052, .052), (-.052, .052))], [z.at('reticle', *q) for q in ((0, 1), (1, 1), (1, 0), (0, 0))], V((0, 0, -1)))
    for q in (1, -1): n.blk('dark', sx+.006, sx+.034, sy-.170, sy-.040, .014, q*.125, own=True)                                                                                           # control handles, hanging from the same bar
    c = I(L)                                                                                                                                                                                    # the chair, a mesh of its own
    c.slab('pad', [(P+.300, -.330), (P+.345, -.330), (P+.390, .200), (P+.345, .200)], .150, own=True)                                                                                           # backrest
    c.blk('green', P+.08, P+.27, SIT-.03, SIT-.012, .150, own=True); c.blk('pad', P+.085, P+.265, SIT-.012, SIT, .140, own=True)      # what the kerbal seen from outside sits on
    return g, n, z, c

def interior(out, name):
    k = INTERIORS[name]; P, L = k.muzzle, 2*k.muzzle; root, guns = begin('turret_iva_'+name); shell = paint()
    # KSP hangs an interior in its part turned by Unity's Euler(90, 0, 180); undo that, then stand where pitchTransform stands
    rx, rz = M(((1, 0, 0), (0, 0, -1), (0, 1, 0))), M(((-1, 0, 0), (0, -1, 0), (0, 0, 1))); sw = M(((1, 0, 0), (0, 0, 1), (0, 1, 0))); rest = (sw@(rx@rz)@sw).inverted()
    pivot = empty('TurretPivot', (0, 0, 0), 0, root); pivot.rotation_euler = (rest@M.Rotation(math.pi, 3, 'Z')).to_euler(); pivot.location = rest@V((0, 0, .120))
    man = empty('Gunner', (0, 0, 0), 0, pivot); man.rotation_euler = (0, math.pi, 0)                       # head towards the aircraft
    b = B(L); globe(b, inside=True); g, n, z, c = furniture(k)
    from cockpits import shader; O = [b.make('Shell', shader('kerbach_turrets', 'KSP/Bumped Specular', 'kerbach_turrets'), pivot, AIM), g.make('Breeches', guns, man, AIM), n.make('Fittings', shell, man, AIM), c.make('Chair', shell, man, AIM), z.make('Reticle', material('kerbach_turret_reticle', 'KSP/Alpha/Unlit Transparent', 'kerbach_turret_iva'), man, AIM)]      # the ring glows by itself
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
	kerbachCrewAt = GunnerSeat, {GUNNER[0]:.3f}, {GUNNER[1]:.3f}, {GUNNER[2]:.3f}
	kerbachCrewTop = {ON_TOP[0]:.3f}, {ON_TOP[1]:.3f}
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
    """Painted at double size. Everything round the sight's ring is cut out through the alpha channel."""
    K = 2; im = Image.new('RGB', (W_*K, H_*K), (70, 78, 58)); al = Image.new('L', im.size, 255); d, a = ImageDraw.Draw(im), ImageDraw.Draw(al)
    GREEN, DARK, FRAME, PALE = (140, 152, 108), (58, 60, 62), (106, 116, 84), (172, 184, 142)
    s = lambda q: [(x*K, y*K) for x, y in q]
    def rec(b, c, **w): d.rectangle([v*K for v in b], fill=c, **w)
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
