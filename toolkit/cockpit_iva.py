"""The view from inside the cockpits (IVA), one template for all: the canopy from inside with see-through panes, side walls, floor, instrument panel and seat back.
Usage: python cockpit_iva.py OUTDIR [id | picture]   writes OUTDIR/cockpit_iva_<id>.mu, OUTDIR/../Spaces/cockpit_iva_<id>.cfg and paints OUTDIR/kerbach_cockpit_iva.png (20 places).
Everything comes from the COCKPITS table in cockpits.py. The model stays in Parts, because KSP looks for a model's pictures in its own folder.
The instruments are painted; none of them moves yet."""
from cockpits import *
from turret_iva import material
SIZE_I = 2048
def rects_i(id):
    i = PARTS.index(id); assert i < 20, 'the picture is full'; x, y = 8+i % 5*408, 8+i//5*508
    return dict(can=(x, y, 150, 330), panel=(x+166, y, 224, 150), wall=(x+166, y+166, 64, 64), dark=(x+240, y+166, 64, 64), pad=(x+314, y+166, 64, 64))
def uvi(id, name, u, v): x, y, w, h = rects_i(id)[name]; return (x+u*w)/SIZE_I, 1-(y+v*h)/SIZE_I
def sill(k, x): return top(k, x, lerp(k.canopy, x)[0])-.015

def interior(out, id):
    k = COCKPITS[id]; L = k.L; root, _ = start('cockpit_iva_'+id); paint = material('kerbach_cockpit_iva', 'KSP/Alpha/Cutoff', 'kerbach_cockpit_iva', cut=.5)
    # KSP hangs an interior in its part turned half round the line between the part's Y and -Z; undo that, so that everything below is in the part's own measures
    pivot = empty('Pivot', (0, 0, 0), 0, root); pivot.rotation_euler = M(((-1, 0, 0), (0, 0, -1), (0, -1, 0))).to_euler()
    ex = k.eye[0]; ez = sill(k, ex)+k.eye[1]; floor = ez-.85; xp, xr = ex-.62, ex+.30; b = B(L); canopy(b, k, id, True, .97, uvi); sw = lambda n, q: [uvi(id, n, *z) for z in q]; SQ = ((.1, .1), (.9, .1), (.9, .9), (.1, .9))
    wide = max(s[1] for s in k.canopy)*.97; half = lambda x: wide;      # the tub is as wide as the canopy's widest place all along
    xs = [k.canopy[0][0]+(xr-k.canopy[0][0])*i/6 for i in range(7)]
    for x0, x1 in zip(xs, xs[1:]):
        for m in (1, -1): b.face([b.at(x0, m*half(x0), floor), b.at(x1, m*half(x1), floor), b.at(x1, m*half(x1), sill(k, x1)+.03), b.at(x0, m*half(x0), sill(k, x0)+.03)], sw('wall', SQ), V((-m, 0, 0)))      # side walls
        b.face([b.at(x0, -half(x0), floor), b.at(x1, -half(x1), floor), b.at(x1, half(x1), floor), b.at(x0, half(x0), floor)], sw('dark', SQ), V((0, -1, 0)))                                          # floor
        if x1 <= xp+1e-6: b.face([b.at(x0, -half(x0), sill(k, x0)), b.at(x1, -half(x1), sill(k, x1)), b.at(x1, half(x1), sill(k, x1)), b.at(x0, half(x0), sill(k, x0))], sw('dark', SQ), V((0, -1, 0)))  # shelf under the windscreen
    xs_ok = min(xs, key=lambda x: abs(x-xp)); xp = xs_ok; w = half(xp); s = sill(k, xp)
    b.face([b.at(xp, -w, s-.34), b.at(xp, w, s-.34), b.at(xp, w, s+.05), b.at(xp, -w, s+.05)], sw('panel', ((0, 1), (1, 1), (1, 0), (0, 0))), V((0, 0, -1)))                                           # instrument panel, facing the pilot
    b.face([b.at(xp, -w, floor), b.at(xp, w, floor), b.at(xp, w, s-.34), b.at(xp, -w, s-.34)], sw('dark', SQ), V((0, 0, -1)))
    w = half(xr); s = sill(k, xr); b.face([b.at(xr, -w, floor), b.at(xr, w, floor), b.at(xr, w, s+.03), b.at(xr, -w, s+.03)], sw('wall', SQ), V((0, 0, 1)))                                                # bulkhead behind the seat
    b.face([b.at(xr-.02, -.19, floor+.22), b.at(xr-.02, .19, floor+.22), b.at(xr-.02, .17, s+.26), b.at(xr-.02, -.17, s+.26)], sw('pad', SQ), V((0, 0, 1)))                                               # seat back and head armour
    o = b.obj('Shell', paint, pivot); print(id, 'inside', len(o.data.polygons), 'triangles')
    for n, p in (('Eyes', b.at(ex, 0, ez)), ('Seat', b.at(ex, 0, ez-.42))): e = empty(n, p, 90, pivot)                      # a kerbal sits with his head to local Unity Y and looks along local Z: roof and nose
    l = bpy.data.lights.new('Lamp', 'POINT'); l.color = (1, .95, .86); l.energy = 450; l.use_custom_distance = True; l.cutoff_distance = 1.6
    for i in range(32): l.mulightprop.cullingMask[i] = i in (16, 20)                                                        # kerbals and interiors only
    lamp = bpy.data.objects.new('Lamp', l); bpy.context.collection.objects.link(lamp); lamp.parent = pivot; lamp.location = b.at(ex-.25, 0, ez+.05)
    for q in bpy.data.objects: q.muproperties.layer = 20
    bpy.context.view_layer.update(); bpy.context.view_layer.objects.active = root; print(bpy.ops.export_object.ksp_mu(filepath=f'{out}/cockpit_iva_{id}.mu'))
    os.makedirs(out+'/../Spaces', exist_ok=True)
    open(f'{out}/../Spaces/cockpit_iva_{id}.cfg', 'w').write(f'// Interior of a cockpit. Written by toolkit/cockpit_iva.py.\nINTERNAL\n{{\n\tname = kerbachCockpit_{id}\n\tMODEL\n\t{{\n\t\tmodel = KerbachEngineering/Parts/cockpit_iva_{id}\n\t}}\n\tMODULE\n\t{{\n\t\tname = InternalSeat\n\t\tseatTransformName = Seat\n\t\tallowCrewHelmet = false\n\t}}\n}}\n')

def picture(out):
    """Painted at double size; the panes are cut out through the alpha channel."""
    import numpy as np
    from PIL import Image, ImageDraw
    K = 2; Z = SIZE_I; im = Image.new('RGB', (Z*K, Z*K), (60, 62, 64)); al = Image.new('L', im.size, 255); d, a = ImageDraw.Draw(im), ImageDraw.Draw(al)
    rec = lambda b, c: d.rectangle([v*K for v in b], fill=c); lit = lambda c, f: tuple(min(255, int(v*f)) for v in c)
    for id in PARTS:
        k = COCKPITS[id]; r = rects_i(id); x0, y0, w, h = r['can']; c0, c1 = k.canopy[0][0], k.canopy[-1][0]; rec((x0-6, y0-6, x0+w+6, y0+h+6), k.wall); X = lambda u: x0+w*u; Y = lambda x: y0+h*(x-c0)/(c1-c0); e = 4
        for p, q, edges, ridge in k.bays:
            for u0, u1 in zip(edges, edges[1:]):
                box = [X(u0)+e, Y(p)+e, X(u1)-(e if u1 < 1 or ridge else -8), Y(q)-e]; d.rectangle([(v-2)*K for v in box[:2]]+[(v+2)*K for v in box[2:]], fill=lit(k.wall, .7)); a.rectangle([v*K for v in box], fill=0)
        for n, c in (('wall', k.wall), ('dark', (46, 47, 49)), ('pad', (86, 62, 42))):
            x, y, w, h = r[n]; rec((x-6, y-6, x+w+6, y+h+6), c); d.rectangle([(x+4)*K, (y+4)*K, (x+w-4)*K, (y+h-4)*K], outline=lit(c, 1.2), width=2*K)
        x0, y0, w, h = r['panel']; rec((x0-6, y0-6, x0+w+6, y0+h+6), k.panel); d.rectangle([(x0+3)*K, (y0+3)*K, (x0+w-3)*K, (y0+h-3)*K], outline=lit(k.panel, 1.9), width=2*K)
        rec((x0+w*.27, y0+h*.07, x0+w*.73, y0+h*.93), lit(k.panel, 1.35))                                                 # the flying instruments' own panel in the middle
        def dial(cx, cy, rad, turn, face=(14, 14, 15)):
            d.ellipse([(cx-rad-2)*K, (cy-rad-2)*K, (cx+rad+2)*K, (cy+rad+2)*K], fill=(120, 122, 124)); d.ellipse([(cx-rad)*K, (cy-rad)*K, (cx+rad)*K, (cy+rad)*K], fill=face)
            for i in range(12): t = math.pi*i/6; d.line([((cx+rad*.72*math.cos(t))*K, (cy+rad*.72*math.sin(t))*K), ((cx+rad*.92*math.cos(t))*K, (cy+rad*.92*math.sin(t))*K)], fill=(226, 226, 216), width=K)
            d.line([(cx*K, cy*K), ((cx+rad*.8*math.cos(turn))*K, (cy+rad*.8*math.sin(turn))*K)], fill=(240, 240, 232), width=2*K)
        for i in range(3):
            for j in range(2): dial(x0+w*(.35+.15*i), y0+h*(.28+.44*j), 14, 1.3*i+2.1*j+.4)
        cx, cy = x0+w*.5, y0+h*.28; d.pieslice([(cx-13)*K, (cy-13)*K, (cx+13)*K, (cy+13)*K], 175, 355, fill=(70, 120, 170)); d.pieslice([(cx-13)*K, (cy-13)*K, (cx+13)*K, (cy+13)*K], -5, 175, fill=(96, 70, 44))      # artificial horizon
        for q in (0, 1):
            for i in range(2):
                for j in range(3): dial(x0+w*((.07 if q == 0 else .81)+.12*i), y0+h*(.2+.3*j), 9, .9*i+1.7*j+q)
    no = np.asarray(Image.fromarray((np.random.default_rng(5).random((200, 200))*255).astype('u1')).resize((Z, Z), Image.BICUBIC), 'f4')/255-.5
    q = np.asarray(im.resize((Z, Z), Image.BOX), 'f4')*(1+.12*no)[..., None]; Image.fromarray(np.dstack([np.clip(q, 0, 255).astype('u1'), np.asarray(al.resize((Z, Z), Image.BOX))]), 'RGBA').save(out+'/kerbach_cockpit_iva.png')

if __name__ == '__main__':
    import subprocess
    if len(sys.argv) > 2: picture(sys.argv[1]) if sys.argv[2] == 'picture' else interior(*sys.argv[1:3])
    else: [subprocess.run([sys.executable, __file__, sys.argv[1], q], check=True) for q in ['picture', *PARTS]]
