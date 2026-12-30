"""Interiors (IVA) of the dome turrets, one template for all: the lining of the same dome that is seen from outside (picture kerbach_domes.png), the gun's breech, sight, grips, ammunition box and a seat.
Usage: python dome_iva.py OUTDIR [id]   writes OUTDIR/turret_iva_<name>.mu and OUTDIR/../Spaces/turret_iva_<name>.cfg; python dome_iva.py OUTDIR picture paints OUTDIR/kerbach_dome_iva.png.
Everything comes from the DOMES table in dome_turrets.py, so a new turret needs nothing here.
YawPivot (dome, tub) follows the part's yawTransform and TurretPivot (gun, gunner) its pitchTransform; the plugin's KerbachTurretView is used once for each. Below TurretPivot, Gunner (seat, eyes, sight) is built for a turret under the belly and turned over by the plugin on top of an aircraft."""
from dome_turrets import *
from cockpits import shader
import turret_crew
from turret_iva import material
from PIL import Image, ImageDraw

def interior(out, id):
    k = DOMES[id]; name = id.removesuffix('_turret'); P, L, R_ = k.P, 2*k.P, k.prof[-1][1]; root, guns = begin('turret_iva_'+name); paint = furniture(); skin = shader('kerbach_domes', 'KSP/Bumped Specular', 'kerbach_domes')
    rx, rz = M(((1, 0, 0), (0, 0, -1), (0, 1, 0))), M(((-1, 0, 0), (0, -1, 0), (0, 0, 1))); sw = M(((1, 0, 0), (0, 0, 1), (0, 1, 0))); rest = (sw@(rx@rz)@sw).inverted()      # see turret_iva.py
    turn = (rest@M.Rotation(math.pi, 3, 'Z')).to_euler(); hang = empty('YawPivot', (0, 0, 0), 0, root); hang.rotation_euler = turn; pivot = empty('TurretPivot', (0, 0, 0), 0, root); pivot.rotation_euler = turn; pivot.location = rest@V((0, 0, k.H))
    man = empty('Gunner', (0, 0, 0), 0, pivot); man.rotation_euler = (0, math.pi, 0)                       # as built: head towards the aircraft, right under its belly
    b, tub = C(0), I(0); shell(b, k, id, inside=True); m = 40; c = [(math.sin(2*math.pi*j/m), math.cos(2*math.pi*j/m)) for j in range(m+1)]; r = R_-glazing.DEEP-.003; low = -.62
    for j in range(m): (p0, q0), (p1, q1) = c[j], c[j+1]; u0, u1 = (j % 10)/10, (j % 10+1)/10; tub.face([V((r*p, h, r*q)) for h, p, q in ((.06, p0, q0), (low, p0, q0), (low, p1, q1), (.06, p1, q1))], [tub.at('tub', *q) for q in ((u0, 0), (u0, 1), (u1, 1), (u1, 0))], -V((p0+p1, 0, q0+q1)))      # below the dome
    tub.face([V((r*p, low, r*q)) for p, q in c[:-1]], [tub.at('dark', .5+.45*p, .5+.45*q) for p, q in c[:-1]], V((0, 1, 0)))
    (g, n), (w, t) = breeches(k), fittings(k)
    q = k.guns[0][0]; x = VIEW[k.gun][0]+.14; side = q if q else .30; box = (P-.30, P-.02, -.47, -.33)     # ammunition box low beside the gun, with the belt coming up out of it
    n.blk('green', *box, .12, side, own=True, skip='t'); n.face([n.p(a, side+e*.12, box[3]) for a, e in ((box[0], -1), (box[1], -1), (box[1], 1), (box[0], 1))], [n.at(LABEL[k.gun], *z) for z in ((1, 0), (1, 1), (0, 1), (0, 0))], V((0, 1, 0)))      # reads right for a gunner looking down
    if k.gun != 'type99':
        for q_ in sorted({z[0] for z in k.guns}): n.slab('belt', [(x-.045, -.05), (x+.045, -.05), (P-.12, box[3]), (P-.21, box[3])], .010, q_+(.06 if q_ >= 0 else -.06), own=True, skip='tb')
    ex, ey = k.eye
    w.slab('pad', [(P+.290, ey-.42), (P+.335, ey-.42), (P+.365, ey+.02), (P+.320, ey+.02)], .150, own=True)
    O = [b.make('Shell', skin, hang, AIM), tub.make('Tub', paint, hang, AIM), g.make('Breeches', guns, pivot, AIM), n.make('Mounting', paint, pivot, AIM), w.make('Fittings', paint, man, AIM), t.make('Reticle', material('kerbach_dome_reticle', 'KSP/Alpha/Unlit Transparent', 'kerbach_dome_iva'), man, AIM)]
    empty('Eyes', (0, ex, ey), 0, man); empty('Seat', (0, ex-.02, ey-.42), 0, man)
    l = bpy.data.lights.new('Lamp', 'POINT'); l.color = (1, .95, .86); l.energy = 450; l.use_custom_distance = True; l.cutoff_distance = 1.4
    for i in range(32): l.mulightprop.cullingMask[i] = i in (16, 20)                                       # kerbals and interiors only
    lamp = bpy.data.objects.new('Lamp', l); bpy.context.collection.objects.link(lamp); lamp.parent = man; lamp.location = (0, -.22, ey-.10)
    for o in bpy.data.objects: o.muproperties.layer = 20
    bpy.context.view_layer.update(); bpy.context.view_layer.objects.active = root; print(bpy.ops.export_object.ksp_mu(filepath=f'{out}/turret_iva_{name}.mu')); print(name, 'inside', sum(len(o.data.polygons) for o in O), 'triangles')
    os.makedirs(out+'/../Spaces', exist_ok=True); at = turret_crew.place(k); low = turret_crew.under(k); module = lambda **k: '\tMODULE\n\t{\n'+''.join(f'\t\t{a} = {b}\n' for a, b in k.items())+'\t}\n'
    open(f'{out}/../Spaces/turret_iva_{name}.cfg', 'w').write(f'// Interior of a turret. KerbachTurretView is in Plugins/KerbachEngineering.dll and turns the view with the guns. Written by dome_iva.py.\nINTERNAL\n{{\n\tname = kerbachTurret_{name}\n\tMODEL\n\t{{\n\t\tmodel = KerbachEngineering/Parts/turret_iva_{name}\n\t}}\n\tkerbachCrewAt = yawTransform, {at[0]:.3f}, {at[1]:.3f}, {at[2]:.3f}\n\tkerbachCrewBelow = {low[0]:.3f}, {low[1]:.3f}, {low[2]:.3f}, {low[3]}, {low[4]}\n'
        +module(name='InternalSeat', seatTransformName='Seat', allowCrewHelmet='true')+module(name='KerbachTurretView', pivotName='TurretPivot', outsideName='pitchTransform')+module(name='KerbachTurretView', pivotName='YawPivot', outsideName='yawTransform', gunnerName='None', eyesName='None')+'}\n')

def picture(out):
    """Everything round the sight's ring is cut out through the alpha channel. Painted at double size."""
    import numpy as np
    from PIL import ImageFont
    K = 2; Z = SIZE_V; im = Image.new('RGB', (Z[0]*K, Z[1]*K), (70, 78, 58)); al = Image.new('L', im.size, 255); d, a = ImageDraw.Draw(im), ImageDraw.Draw(al); s = lambda q: [(x*K, y*K) for x, y in q]
    GREEN, DARK, FRAME, PALE = (140, 152, 108), (58, 60, 62), (106, 116, 84), (172, 184, 142)
    def rec(b, c): d.rectangle([v*K for v in b], fill=c)
    def dot(x, y, r=2.6): d.ellipse([(x-r-1)*K, (y-r)*K, (x+r+1)*K, (y+r+2)*K], fill=(52, 58, 42)); d.ellipse([(x-r)*K, (y-r)*K, (x+r)*K, (y+r)*K], fill=(136, 144, 116))
    def row(p, q, step=26): n = max(1, round(math.dist(p, q)/step)); [dot(p[0]+(q[0]-p[0])*(i+.5)/n, p[1]+(q[1]-p[1])*(i+.5)/n) for i in range(n)]
    def pad(n, c): x, y, w, h = RECT_V[n]; rec((x-6, y-6, x+w+6, y+h+6), c); return x, y, w, h
    x0, y0, w, h = pad('tub', GREEN)
    for i in range(5): rec((x0+w*i/4-7, y0-6, x0+w*i/4+7, y0+h+6), FRAME); [dot(x0+w*i/4, y0+h*(j+.5)/7) for j in range(7)]
    rec((x0-6, y0+h*.46, x0+w+6, y0+h*.54), FRAME); row((x0, y0+h*.5), (x0+w, y0+h*.5))
    for n, c in (('green', GREEN), ('dark', DARK), ('frame', FRAME), ('pad', (92, 66, 44)), ('belt', (30, 30, 32)))+tuple((q, (84, 86, 56)) for q in set(LABEL.values())): x0, y0, w, h = pad(n, c); d.rectangle([(x0+3)*K, (y0+3)*K, (x0+w-3)*K, (y0+h-3)*K], outline=tuple(int(v*1.25) for v in c), width=2*K)
    for q in set(LABEL.values()): x0, y0, w, h = RECT_V[q]; d.text(((x0+w/2)*K, (y0+h/2)*K), q, font=ImageFont.truetype(os.path.dirname(os.path.abspath(__file__))+'/SairaStencilOne-Regular.ttf', 44*K), fill=(226, 222, 200), anchor='mm')
    x0, y0, w, h = RECT_V['pad']; [d.line(s([(x0+6, y0+h*i/4), (x0+w-6, y0+h*i/4)]), fill=(66, 46, 30), width=4*K) for i in (1, 2, 3)]
    x0, y0, w, h = RECT_V['belt']
    for i in range(12): y = y0+h*(i+.5)/12; rec((x0+w*.36, y-3, x0+w, y+3), (168, 142, 84)); d.polygon(s([(x0+w*.36, y-3), (x0+w*.36, y+3), (x0+w*.04, y)]), fill=(150, 96, 62)); rec((x0+w*.5, y-4, x0+w*.58, y+4), (104, 106, 108))
    x0, y0, w, h = pad('reticle', (255, 150, 40)); cx, cy = x0+w/2, y0+h/2; a.rectangle([(x0-6)*K, (y0-6)*K, (x0+w+6)*K, (y0+h+6)*K], fill=0)                                   # glowing ring and dot
    a.ellipse([(cx-88)*K, (cy-88)*K, (cx+88)*K, (cy+88)*K], outline=255, width=5*K); a.ellipse([(cx-5)*K, (cy-5)*K, (cx+5)*K, (cy+5)*K], fill=255)
    for c_, s_ in ((1, 0), (0, 1), (-1, 0), (0, -1)): a.line(s([(cx+c_*58, cy+s_*58), (cx+c_*112, cy+s_*112)]), fill=255, width=5*K)
    g = np.random.default_rng(3); no = np.asarray(Image.fromarray((g.random((45, 180))*255).astype('u1')).resize(Z, Image.BICUBIC), 'f4')/255-.5; no[y0-6:y0+h+7, x0-6:x0+w+7] = 0
    q = np.asarray(im.resize(Z, Image.BOX), 'f4')*(1+.16*no)[..., None]; Image.fromarray(np.dstack([np.clip(q, 0, 255).astype('u1'), np.asarray(al.resize(Z, Image.BOX))]), 'RGBA').save(out+'/kerbach_dome_iva.png')

if __name__ == '__main__':
    import subprocess
    if len(sys.argv) > 2: picture(sys.argv[1]) if sys.argv[2] == 'picture' else interior(*sys.argv[1:3])
    else: [subprocess.run([sys.executable, __file__, sys.argv[1], q], check=True) for q in ['picture', *PARTS]]
