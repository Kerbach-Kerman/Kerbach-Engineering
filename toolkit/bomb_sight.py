"""The Lotfe 7 bomb sight, the aimer's end of the guided bombs. Usage: python bomb_sight.py OUTDIR (OUTDIR = GameData/KerbachEngineering/Sights)
Writes lotfe7.mu, lotfe7.cfg and kerbach_sight.png. BDArmory's ModuleTargetingCamera does the work, so every bomb with targetingType = laser follows this sight.
Metres; x = right, y = forward, z = up; z = 0 is the skin of the aircraft: the box is above it, inside, and only the ring and the tube hang out.
Objects: Eye (the tube, turned by BDArmory around the vertical), camMount (its forward is 45 degrees down, the middle of the field the camera can look at), camTransform (the lens;
it must stay below the tube and outside every collider, or the line of sight hits the sight itself and finds no ground). Sizes are estimates from photos: no drawing found."""
import os, sys
from guided import *
NAME, SHEET, S = 'lotfe7', 'kerbach_sight', 1024
COAT, CRACKLE, CREAM = RLM76, (46, 47, 47), (190, 184, 160)
TILE = dict(top=(12, 12, 360, 540), side=(388, 12, 540, 390), end=(388, 418, 360, 390), tube=(12, 568, 360, 440), glass=(764, 418, 248, 248), knurl=(764, 682, 116, 116), coat=(896, 682, 116, 116),
    steel=(764, 814, 60, 60), rubber=(840, 814, 60, 60), black=(916, 814, 60, 60), knob=(388, 824, 184, 184))

class Sight(Bomb):
    def __init__(s): Mesh.__init__(s, 0)
    def t(s, n, u, v): x, y, w, h = TILE[n]; return (x+u*w)/S, 1-(y+v*h)/S
    def box(s, lo, hi, faces):
        """faces: tile for each of -x +x -y +y -z +z, or None."""
        c = lambda i, j, k: V((hi[0] if i else lo[0], hi[1] if j else lo[1], hi[2] if k else lo[2])); full = ((0, 1), (1, 1), (1, 0), (0, 0))
        for n, out, q in zip(faces, ((-1, 0, 0), (1, 0, 0), (0, -1, 0), (0, 1, 0), (0, 0, -1), (0, 0, 1)), (((0, 0, 0), (0, 1, 0), (0, 1, 1), (0, 0, 1)), ((1, 0, 0), (1, 1, 0), (1, 1, 1), (1, 0, 1)), ((0, 0, 0), (1, 0, 0), (1, 0, 1), (0, 0, 1)),
                ((0, 1, 0), (1, 1, 0), (1, 1, 1), (0, 1, 1)), ((0, 0, 0), (1, 0, 0), (1, 1, 0), (0, 1, 0)), ((0, 0, 1), (1, 0, 1), (1, 1, 1), (0, 1, 1)))):
            if n: s.face([c(*p) for p in q], [s.t(n, 1-k[0] if out[0] < 0 else k[0], k[1]) for k in full], V(out))      # lettering reads the right way from outside
    def turn(s, at, axis, prof, side, cap, seg=14, wrap=1):
        """Turned body along axis from (distance, radius) points: side and cap name the tiles; wrap = times the side tile runs round."""
        at, d = V(at), V(axis).normalized(); u = V((0, 0, 1)) if abs(d.z) < .8 else V((0, 1, 0)); u = (u-d*u.dot(d)).normalized(); w = u.cross(d); R = lambda k: u*math.cos(2*math.pi*k/seg)+w*math.sin(2*math.pi*k/seg); L = prof[-1][0]-prof[0][0]
        for (a, r), (b, q) in zip(prof, prof[1:]):
            for k in range(seg):
                f = wrap*k/seg % 1; g = f+wrap/seg; V_ = lambda z: (z-prof[0][0])/L if L else .5
                s.face([at+d*a+R(k)*r, at+d*b+R(k)*q, at+d*b+R(k+1)*q, at+d*a+R(k+1)*r], [s.t(side, f, V_(a)), s.t(side, f, V_(b)), s.t(side, min(g, 1), V_(b)), s.t(side, min(g, 1), V_(a))], R(k+.5)*(b-a)+d*(r-q))
        if cap: z, r = prof[-1]; s.face([at+d*z+R(k)*r for k in range(seg)], [s.t(cap, .5+.5*math.sin(2*math.pi*k/seg), .5-.5*math.cos(2*math.pi*k/seg)) for k in range(seg)], d)

def material():
    mat = bpy.data.materials.new(SHEET); p = mat.mumatprop; p.shaderName = 'KSP/Diffuse'
    for g in (p.texture, p.color, p.float2, p.float3, p.vector): g.properties.clear()
    t = p.texture.properties.add(); t.name, t.tex, t.type = '_MainTex', SHEET, 0; t = p.color.properties.add(); t.name, t.value = '_Color', (1, 1, 1, 1); return mat

def model(out):
    root, _ = start(NAME); mat = material(); m = Sight()
    m.box((-.115, -.18, .025), (.115, .18, .285), ('side', 'side', 'end', 'end', 'black', 'top'))                          # case
    m.box((.115, -.14, .06), (.15, .10, .24), (None, 'end', 'black', 'black', 'black', 'black'))                          # cover of the drive, right side
    for y, z, r, l in ((.065, .10, .034, .05), (-.02, .13, .045, .035), (-.125, .10, .036, .07)):                         # setting knobs, left side
        m.turn((-.115, y, z), (-1, 0, 0), [(0, r*1.12), (l*.35, r*1.12)], 'black', None); m.turn((-.115, y, z), (-1, 0, 0), [(l*.35, r), (l, r)], 'knurl', 'knob', wrap=2)
    m.turn((.15, -.09, .11), (1, 0, 0), [(0, .03), (.04, .03)], 'knurl', 'knob', wrap=2)
    m.turn((-.055, -.15, .28), (0, -.45, .9), [(0, .026), (.03, .026), (.04, .033), (.065, .036)], 'rubber', 'glass')            # eyepiece
    T = [V((.0, .125)), V((-.115, -.085)), V((.115, -.085))]                                                               # cast bracket with three feet
    for p in T: m.turn((p.x, p.y, 0), (0, 0, 1), [(0, .028), (.03, .028)], 'black', 'steel', 10)
    q = [V((.03, .14, 0)), V((-.03, .14, 0)), V((-.13, -.06, 0)), V((-.10, -.11, 0)), V((.10, -.11, 0)), V((.13, -.06, 0))]; up = V((0, 0, .02)); m.flat('black', [p+up for p in q[:4]], up); m.flat('black', [p+up for p in (q[3], q[4], q[5], q[0])], up)
    for a, b in zip(q, q[1:]+q[:1]): m.flat('black', [a, b, b+up, a+up], (a+b)/2)
    m.turn((0, 0, .001), (0, 0, -1), [(0, .112), (.012, .112), (.016, .106)], 'coat', None, 24, 1); m.turn((0, 0, -.0149), (0, 0, -1), [(0, .106), (.0002, .106)], 'coat', 'coat', 24)
    m.turn((0, 0, -.015), (0, 0, -1), [(0, .078), (.035, .076)], 'black', 'black', 20, 1)
    body = m.obj('Sight', mat, root)
    # the tube with its slanted window, wrapped once
    e = Sight(); r, seg, z0, front, rear = .066, 20, -.048, -.19, -.355; R = lambda k, q=r: V((q*math.sin(2*math.pi*k/seg), q*math.cos(2*math.pi*k/seg), 0)); cut = lambda p: V((p.x, p.y, front+(r-p.y)/(2*r)*(rear-front)))
    for k in range(seg):
        a, b = R(k), R(k+1); v = lambda p: (z0-cut(p).z)/(z0-rear); z = V((0, 0, z0)); e.face([a+z, cut(a), cut(b), b+z], [e.t('tube', 1-i/seg, j) for i, j in ((k, 0), (k, v(a)), (k+1, v(b)), (k+1, 0))], a+b)
    n = V((0, -(rear-front), -2*r)).normalized(); W = lambda k, q, d=0: cut(R(k, q))+n*d; n = n if n.y > 0 else -n
    for k in range(seg):                                                                                                     # rim and a sunk window
        e.flat('black', [cut(R(k)), cut(R(k+1)), W(k+1, r*.88), W(k, r*.88)], n); e.flat('black', [W(k, r*.88), W(k+1, r*.88), W(k+1, r*.88, -.008), W(k, r*.88, -.008)], -(R(k)+R(k+1)))
    e.face([W(k, r*.88, -.008) for k in range(seg)], [e.t('glass', .5+.5*math.sin(2*math.pi*k/seg), .5-.5*math.cos(2*math.pi*k/seg)) for k in range(seg)], n)
    for i in (1, -1): e.turn((i*r*.97, -.01, -.235), (i, 0, 0), [(0, .012), (.01, .012)], 'black', 'steel', 8)                         # hinge screws of the window
    eye = e.obj('Eye', mat, empty('eyeHolderTransform', parent=root)); tris = len(body.data.polygons)+len(eye.data.polygons)
    hull(root, 'RingHull', [V((.112*math.sin(k*math.pi/6), .112*math.cos(k*math.pi/6), z)) for k in range(12) for z in (0, -.015)], 0)
    hull(root, 'TubeHull', [V((r*math.sin(k*math.pi/6), r*math.cos(k*math.pi/6), z)) for k in range(12) for z in (-.015, -.30)], 0)
    empty('camTransform', (0, 0, 0), 0, empty('camMount', (0, 0, -.40), -45, root))
    bpy.context.view_layer.update(); bpy.context.view_layer.objects.active = root; bpy.ops.export_object.ksp_mu(filepath=f'{out}/{NAME}.mu'); print(NAME, tris, 'triangles')

def config(out):
    open(f'{out}/{NAME}.cfg', 'w').write(tagged(f"""// Written by toolkit/bomb_sight.py: change it there. Needs BDArmory Plus and Module Manager; skipped without them.
// Carl Zeiss Lotfernrohr 7. Shape from museum photos; size, weight (30 kg) and cost are estimates. The zoom steps are ours: the real one enlarged little.
PART:NEEDS[BDArmory]
{{
	name = kerbachSight_lotfe7
	module = Part
	author = Kerbach Engineering
	MODEL
	{{
		model = KerbachEngineering/Sights/{NAME}
	}}
	rescaleFactor = 1
	node_attach = 0.0, 0.0, 0.0, 0.0, 1.0, 0.0, 1
	attachRules = 0,1,0,0,1
	TechRequired = precisionEngineering
	entryCost = 1500
	cost = 350
	category = none
	bdacategory = Targeting
	subcategory = 0
	bulkheadProfiles = srf
	title = Lotfe 7 Bomb Sight
	manufacturer = Kerbach Engineering
	description = The Luftwaffe's gyroscopic bomb sight. The box sits inside the aircraft and its mirror tube looks out through the floor. Fix it under the nose or belly with a clear view down. Right-click it in flight, press Enable, move the crosshair onto the target and press Lock Target: a Fritz X or any other laser-guided weapon you drop then steers to that point. It turns to look ahead, below and behind, so you can follow the target after passing over it.
	tags = lotfe 7 lotfernrohr bomb sight bombsight aimer camera targeting guided laser fritz x german germany luftwaffe zeiss he111 ju88 do217 ar234 ww2 kerbach
	mass = 0.03
	dragModelType = default
	maximum_drag = 0.2
	minimum_drag = 0.2
	angularDrag = 1
	crashTolerance = 8
	breakingForce = 200
	breakingTorque = 200
	maxTemp = 2000
	MODULE
	{{
		name = ModuleTargetingCamera
		cameraTransformName = camTransform
		eyeHolderTransformName = eyeHolderTransform
		maxRayDistance = 15500
		zoomFOVs = 40,20,10,5,2.5
		colorCamera = false
		gimbalLimit = 120
		rollCameraModel = false
		traverseRate = 120
	}}
}}
"""))

def paint(out):
    Q = 2; N = S*Q; rng = np.random.default_rng(1941); im = Image.new('RGB', (N, N), CRACKLE); D = ImageDraw.Draw(im); q = lambda *a: [round(v*Q) for v in a]; dim = lambda c, k: tuple(min(255, int(v*k)) for v in c)
    here = os.path.dirname(os.path.abspath(__file__)); font = lambda z: ImageFont.truetype(here+'/SairaStencilOne-Regular.ttf', round(z*Q)); INK = (206, 198, 168); text = lambda x, y, s, z, c=INK: D.text(q(x, y), s, c, font(z), anchor='mm')
    def screw(x, y, r=7, c=(112, 104, 90)): D.ellipse(q(x-r-1.5, y-r-1.5, x+r+1.5, y+r+1.5), fill=(20, 20, 20)); D.ellipse(q(x-r, y-r, x+r, y+r), fill=c); D.line(q(x-r*.7, y-r*.5, x+r*.7, y+r*.5), fill=(40, 38, 34), width=3*Q//2)
    def tile(n, c, g=5): x, y, w, h = TILE[n]; D.rectangle(q(x-g, y-g, x+w+g, y+h+g), fill=c); return x, y, w, h
    x, y, w, h = TILE['top']                                    # v = 0 is the front, u = 0 the left
    D.rectangle(q(x, y, x+w, y+10), fill=CREAM); D.rectangle(q(x+w-10, y, x+w, y+h), fill=CREAM)
    D.rounded_rectangle(q(x+30, y+44, x+186, y+108), 6*Q, fill=(166, 40, 40), outline=(206, 190, 180), width=2*Q); text(x+108, y+64, 'BOMBS LIVE', 19, (232, 224, 210)); text(x+108, y+89, 'MIND THE BOSS', 15, (232, 224, 210)); screw(x+18, y+32); screw(x+200, y+32)
    D.rounded_rectangle(q(x+214, y+48, x+338, y+104), 14*Q, fill=(24, 24, 24), outline=(96, 94, 88), width=2*Q); D.ellipse(q(x+264, y+64, x+288, y+88), fill=(170, 168, 158)); text(x+238, y+76, 'OFF', 13); text(x+316, y+76, 'ON', 13)
    D.rectangle(q(x+30, y+124, x+338, y+186), fill=(22, 22, 22)); [text(x+a, y+b, s, 15) for a, b, s in ((112, 138, 'UNDER 1500 M'), (112, 156, '1500 - 3000 M'), (112, 174, 'OVER 3000 M'), (290, 138, '4°'), (290, 156, '6°'), (290, 174, '8°'))]
    D.rounded_rectangle(q(x+30, y+202, x+338, y+372), 12*Q, fill=(30, 30, 30), outline=(84, 82, 76), width=2*Q)                  # ground speed
    cx, cy = x+184, y+380; D.arc(q(cx-150, cy-150, cx+150, cy+150), 208, 332, fill=(72, 66, 48), width=30*Q)
    for i in range(41): a = math.radians(210+i*3); r = 146 if i % 10 == 0 else 134; D.line(q(cx+122*math.cos(a), cy+122*math.sin(a), cx+r*math.cos(a), cy+r*math.sin(a)), fill=INK, width=2*Q)
    for i, s in enumerate(('200', '300', '400', '500', '600')): a = math.radians(210+i*30); text(cx+104*math.cos(a), cy+104*math.sin(a), s, 15)
    D.line(q(cx, cy-96, cx+46, cy-134), fill=(196, 60, 44), width=3*Q); text(cx, cy-50, 'KM/H', 24)
    D.rectangle(q(x+150, y+392, x+338, y+468), fill=(20, 20, 20), outline=(120, 114, 96), width=Q); text(x+244, y+410, 'LOTFE 7', 20); text(x+244, y+434, 'KERBACH ENGINEERING', 14); text(x+244, y+453, 'NR 007', 13)
    for a, b in ((18, 520), (340, 520), (340, 24), (18, 210), (18, 370), (170, 500), (280, 500)): screw(x+a, y+b)
    x, y, w, h = TILE['side']; D.rectangle(q(x, y, x+w, y+8), fill=CREAM); D.line(q(x, y+150, x+w, y+150), fill=(22, 22, 22), width=3*Q); D.line(q(x, y+153, x+w, y+153), fill=(80, 80, 76), width=Q); D.line(q(x+330, y+8, x+330, y+150), fill=(22, 22, 22), width=2*Q)
    for a in (20, 150, 310, 350, 430, 520): screw(x+a, y+26); screw(x+a, y+370)
    for a in (20, 520): screw(x+a, y+132); screw(x+a, y+172)
    D.rectangle(q(x+350, y+60, x+500, y+110), fill=(22, 22, 22), outline=(112, 106, 90), width=Q); text(x+425, y+76, 'LEVEL', 16); text(x+425, y+97, 'BEFORE USE', 14)
    x, y, w, h = TILE['end']; D.rectangle(q(x, y, x+w, y+8), fill=CREAM); D.rounded_rectangle(q(x+34, y+44, x+w-34, y+h-44), 10*Q, fill=(52, 53, 53), outline=(22, 22, 22), width=2*Q); [screw(x+a, y+b) for a in (18, w-18) for b in (28, h/2, h-18)]; [screw(x+a, y+b, 5) for a in (50, w-50) for b in (60, h-60)]
    x, y, w, h = tile('tube', COAT); lit, dark = dim(COAT, 1.2), dim(COAT, .55)
    for b, k in ((26, 2), (h*.44, 1)): D.rectangle(q(x-4, y+b, x+w+4, y+b+k), fill=dark); D.rectangle(q(x-4, y+b+k, x+w+4, y+b+k+1), fill=lit)
    for k in range(10): screw(x+18+k*36, y+13, 4, dim(COAT, .8))
    text(x+w/2, y+120, 'NO STEP', 26, (40, 40, 38)); D.text(q(x+w*.5, y+154), 'KERBACH ENGINEERING', (40, 40, 38), font(12), anchor='mm')
    x, y, w, h = tile('glass', (28, 32, 40)); g = np.linspace(0, 1, h*Q)[:, None]; k = np.linspace(0, 1, w*Q)[None]; f = np.clip(1.15-np.hypot(k-.36, g-.3)*1.5, 0, 1)[..., None]
    im.paste(Image.fromarray((np.array((22, 30, 44))*(1-f)+np.array((116, 152, 172))*f).astype('u1')), tuple(q(x, y))); D.line(q(x+w/2, y+30, x+w/2, y+h-30), fill=(24, 28, 34), width=Q); D.line(q(x+30, y+h/2, x+w-30, y+h/2), fill=(24, 28, 34), width=Q)
    x, y, w, h = tile('knurl', (30, 30, 30))
    for k in range(8): D.rectangle(q(x+k*w/8+2, y-4, x+k*w/8+9, y+h+4), fill=(68, 68, 66))
    tile('coat', COAT); tile('steel', (128, 126, 118)); tile('rubber', (24, 24, 25)); tile('black', (40, 41, 41))
    x, y, w, h = tile('knob', (30, 30, 30)); D.ellipse(q(x+26, y+26, x+w-26, y+h-26), fill=(42, 42, 42), outline=(70, 70, 68), width=2*Q); screw(x+w/2, y+h/2, 14); D.line(q(x+w/2, y+8, x+w/2, y+40), fill=INK, width=4*Q)
    noise = lambda n: (lambda a: ((a-a.mean())/a.std()*.2).astype('f4'))(np.asarray(Image.fromarray((rng.random((n, n))*255).astype('u1')).resize((S, S), Image.BICUBIC), 'f4'))
    blot, mid, fine = noise(14), noise(120), noise(700); rgb = np.asarray(im.resize((S, S), Image.BOX), 'f4')*(1+.14*blot+.1*mid+.09*fine)[..., None]
    x, y, w, h = TILE['glass']; a = np.asarray(im.resize((S, S), Image.BOX), 'f4'); chip = np.clip((mid*.8+fine*.7+blot*.4-.55)*7, 0, 1)[..., None]*.4; rgb = rgb*(1-chip)+np.array((104, 102, 94), 'f4')*chip; rgb[y-5:y+h+5, x-5:x+w+5] = a[y-5:y+h+5, x-5:x+w+5]
    Image.fromarray(np.clip(rgb, 0, 255).astype('u1')).save(f'{out}/{SHEET}.png')

if __name__ == '__main__': out = sys.argv[1]; os.makedirs(out, exist_ok=True); paint(out); model(out); config(out)
