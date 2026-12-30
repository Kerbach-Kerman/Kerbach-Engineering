"""KoI guided weapons. Usage: python guided.py OUTDIR [name] (OUTDIR = GameData/KerbachEngineering/Guided)
Writes <name>.mu and .cfg for every entry of GUIDED, and kerbach_guided.png, the picture they share. Shapes and helpers come from bombs.py.
Measurements are inches behind the tip of the nose; r = distance from the axis; a = degrees from the top, over the left side.
Steering, tried in a rough 2D copy of BDArmory's own formulas: "pronav" with laser targeting. The point under BDArmory's targeting camera stands in for the
aimer's sight, so the weapon goes where the player looks. The beam-following modes lose a falling bomb, because it hangs far below the line of sight."""
import subprocess
from bombs import *
SHEET = 'kerbach_guided'
RLM76 = (150, 168, 174)

GUIDED = dict(
    fritzx=dict(title='Fritz X Guided Bomb', short='Fritz X', kg=1570, tnt=320, seg=20, colour=RLM76, cg=49, lug=(3, 7.2), end='flat',
        case=[(0, .4), (3, 2.0), (8, 4.3), (15, 6.9), (24, 9.2), (34, 10.6), (43, 11.06), (52, 10.9), (62, 9.9), (72, 8.5), (85, 7.4), (100, 7.2), (113, 6.9), (124, 6.7)],
        fin=[(43, 10.6), (47.5, 32), (65.7, 32), (74.6, 8)], fins=(60, 120, 240, 300),
        source='warbirdsresourcegroup.org: 130 in long, fins 31 5/8 in at the root and 18 1/4 in at the tip, tail 48 by 33 3/4 in. Span 1.40 m, 1,570 kg, 320 kg of Amatol (Wikipedia; others say 1,362 to 1,650 kg). Body width 562 mm; outline and tail measured from museum photos.'))

RECT = dict(fritzx=dict(case=(8, 8, 1000, 372), fin=(1024, 8, 300, 232), plate=(1344, 8, 150, 150), sheet=(1344, 178, 90, 90), cap=(1454, 178, 90, 90)))

class Guided(Bomb):
    def __init__(s, name): Mesh.__init__(s, 0); s.name, s.b = name, GUIDED[name]; s.end = s.b['case'][-1][0]; s.cg = s.b['cg']
    def rect(s, n): return SWATCH_[n] if n in SWATCH_ else RECT[s.name][n]
    def both(s, n, pts, out, uv=None):
        k = (pts[1]-pts[0]).cross(pts[2]-pts[0]).normalized(); k = k if k.dot(out) > 0 else -k         # a real thickness: two faces on the same corners would lose one side
        for o in (1, -1): s.face([p+k*o*.15*IN for p in pts], [s.t(n, *c) for c in (uv or ((0, 0), (1, 0), (1, 1), (0, 1)))], out*o)
    def at(s, x, side, up): return V((-side, s.cg-x, up))*IN
    def rod(s, n, p, q, rad, seg=5):
        """Straight round bar between two points."""
        d = (q-p).normalized(); u = d.orthogonal().normalized(); w = d.cross(u); T = [(u*math.cos(2*math.pi*k/seg)+w*math.sin(2*math.pi*k/seg)) for k in range(seg+1)]
        for a, b in zip(T, T[1:]): s.flat(n, [p+a*rad*IN, q+a*rad*IN, q+b*rad*IN, p+b*rad*IN], a+b)

def fritz_tail(m):
    """Oval ring of flat plates, open at its four corners: a strap in front and a tube behind. Eight short plates hold it on the body."""
    W, H, w, h, x0, x1 = 24, 16.9, 9, 6, 114, 130                       # half width and height of the ring, half length of its flat sides
    for sx in (1, -1):
        m.both('plate', [m.at(x0, sx*W, h), m.at(x1, sx*W, h), m.at(x1, sx*W, -h), m.at(x0, sx*W, -h)], V((-sx, 0, 0)))
        m.both('plate', [m.at(x0, w, sx*H), m.at(x1, w, sx*H), m.at(x1, -w, sx*H), m.at(x0, -w, sx*H)], V((0, 0, sx)))
        for sy in (1, -1):
            o = V((-sx, 0, sy)); m.both('sheet', [m.at(x0, sx*W, sy*h), m.at(x0+5, sx*W, sy*h), m.at(x0+5, sx*w, sy*H), m.at(x0, sx*w, sy*H)], o)
            m.rod('sheet', m.at(x1-1.2, sx*W, sy*h), m.at(x1-1.2, sx*w, sy*H), 1.2)
            m.both('sheet', [m.at(x0+1, sx*5, sy*3.6), m.at(x1-2, sx*5, sy*3.6), m.at(x1-2, sx*W, sy*3.6), m.at(x0+1, sx*W, sy*3.6)], V((0, 0, sy)))
            m.both('sheet', [m.at(x0+1, sx*4.2, sy*5), m.at(x1-2, sx*4.2, sy*5), m.at(x1-2, sx*4.2, sy*H), m.at(x0+1, sx*4.2, sy*H)], V((-sx, 0, 0)))

def model(name, out):
    root, _ = start(name); mat = bpy.data.materials.new(SHEET); p = mat.mumatprop; p.shaderName = 'KSP/Diffuse'
    for g in (p.texture, p.color, p.float2, p.float3, p.vector): g.properties.clear()
    t = p.texture.properties.add(); t.name, t.tex, t.type = '_MainTex', SHEET, 0; t = p.color.properties.add(); t.name, t.value = '_Color', (1, 1, 1, 1)
    m = Guided(name); b = m.b; m.round('case', b['case'], b['seg']); m.disc('steel', 0, b['case'][0][1], 8, True); m.disc('cap', m.end, b['case'][-1][1], b['seg'], False)
    for a in b['fins']: m.slab(b['fin'], a, .5)
    fritz_tail(m); top = m.lug(m.cg, 0, *b['lug'])*IN
    o = m.obj('Bomb', mat, root); n = len(o.data.polygons); assert n <= 1100, n
    hull(o, 'CaseHull', [m.P(x, r, 36*j) for x, r in b['case'][::3]+b['case'][-1:] for j in range(10)], 0)
    hull(o, 'TailHull', [m.at(x, i*24, j*6) for x in (114, 130) for i in (1, -1) for j in (1, -1)]+[m.at(x, i*9, j*16.9) for x in (114, 130) for i in (1, -1) for j in (1, -1)], 0)
    for i in (1, -1): hull(o, f'FinHull{i}', [m.P(x, r, i*a, z) for x, r in b['fin'] for a in (60, 120) for z in (-.5, .5)], 0)
    bpy.context.view_layer.update(); bpy.context.view_layer.objects.active = root; bpy.ops.export_object.ksp_mu(filepath=f'{out}/{name}.mu')
    print(name, n, 'triangles, size', [round(d, 3) for d in o.dimensions]); return top, m

def config(name, top, m, out):
    b = m.b; node = f'0.0, {top:.4f}, 0.0, 0.0, 1.0, 0.0, 2'
    open(f'{out}/{name}.cfg', 'w').write(tagged(f"""// Written by toolkit/guided.py: change it there. Needs BDArmory Plus and Module Manager; skipped without them.
// {b['source']}
PART:NEEDS[BDArmory]
{{
	name = kerbachMissile_{name}
	module = Part
	author = Kerbach Engineering
	MODEL
	{{
		model = KerbachEngineering/Guided/{name}
	}}
	rescaleFactor = 1
	node_attach = {node}
	node_stack_top = {node}
	attachRules = 1,1,0,0,1
	TechRequired = precisionEngineering
	entryCost = 3000
	cost = 900
	category = none
	bdacategory = Bombs
	subcategory = 0
	bulkheadProfiles = srf
	title = {b['title']}
	manufacturer = Kerbach Engineering
	description = An armor-piercing bomb with stub wings and a radio in its tail, the first of its kind to sink a battleship. Its aimer steered it by eye from the bomber, watching a flare on the tail. In the game it follows a bomb sight: put the Lotfe 7 or any BDArmory targeting camera on the aircraft, lock it on the target, drop from 3 km or higher and keep the crosshair where the bomb should land. Without a sight it falls like any other bomb. The fuze arms a set time after release.
	tags = fritz x fritzx pc1400x sd1400 pc 1400 x guided steered radio bomb german germany luftwaffe do217 anti ship armor piercing ww2 kerbach
	mass = {b['kg']/1000}
	dragModelType = default
	maximum_drag = 0.02
	minimum_drag = 0.02
	angularDrag = 1
	crashTolerance = 5
	breakingForce = 2000
	breakingTorque = 2000
	maxTemp = 3600
	// Arms the warhead: Plugins/KerbachFuze.dll
	MODULE
	{{
		name = KerbachFuze
		armDelay = 3
	}}
	MODULE
	{{
		name = MissileLauncher
		shortName = {b['short']}
		missileType = bomb
		homingType = pronav
		pronavGain = 4
		targetingType = laser
		guidanceActive = true
		maxOffBoresight = 180
		thrust = 0
		cruiseThrust = 0
		dropTime = 1
		boostTime = 0
		cruiseTime = 80
		// flies on its fins; falls at up to about 340 m/s near the ground
		aero = true
		liftArea = 0.016
		dragArea = 0.0172
		steerMult = 4
		maxTorque = 120
		maxAoA = 15
		optimumAirspeed = 220
		maxTurnRateDPS = 20
		DetonationDistance = 0
		minStaticLaunchRange = 1500
		maxStaticLaunchRange = 8000
		explModelPath = BDArmory/Models/explosion/explosionLarge
		explSoundPath = BDArmory/Sounds/explode1
		engageAir = false
		engageMissile = false
		engageGround = true
		engageSLW = false
	}}
	MODULE
	{{
		name = BDExplosivePart
		tntMass = {b['tnt']}
	}}
}}
"""))

def paint(out):
    Q = 2; N = S*Q; rng = np.random.default_rng(1943); im = Image.new('RGB', (N, N), (110, 112, 108)); D = ImageDraw.Draw(im); shade = Image.new('L', (N, N), 0); H = ImageDraw.Draw(shade); q = lambda *a: [round(v*Q) for v in a]
    dim = lambda c, k: tuple(min(255, int(v*k)) for v in c); font = lambda z: ImageFont.truetype(os.path.dirname(os.path.abspath(__file__))+'/SairaStencilOne-Regular.ttf', round(z*Q))
    def rivet(x, y): D.ellipse(q(x-2.6, y-2.6, x+2.6, y+2.6), fill=dark); D.ellipse(q(x-2, y-2.4, x+1.6, y+1.2), fill=lit)
    m = Guided('fritzx'); C = RLM76; dark, lit = dim(C, .6), dim(C, 1.2); D.rectangle(q(0, 0, 1560, 388), fill=C)
    x, y, w, h = m.rect('case'); X = lambda i: x+i*w/m.end; A_ = lambda a: y+a/360*h
    for i in (3, 72, 78, 113): D.rectangle(q(X(i)-1.2, 0, X(i)+.6, 388), fill=dark); D.rectangle(q(X(i)+.6, 0, X(i)+1.8, 388), fill=lit)
    for i in (74, 76.5, 111, 115):
        for a in range(0, 360, 15): rivet(X(i), A_(a+4))
    for a in (90, 270): D.rounded_rectangle(q(X(85), A_(a)-46, X(102), A_(a)+46), 8*Q, fill=dim(C, .96), outline=dark, width=2*Q); [rivet(X(i), A_(a)+z) for i in (86, 90, 94, 98, 101) for z in (-40, 40)]      # doors of the radio
    for a in (60, 120, 240, 300): H.rectangle(q(X(42), A_(a)-7, X(75), A_(a)+7), fill=130)                                                            # where the fins meet the body
    H.rectangle(q(X(47), 0, X(51), y+16), fill=110); H.rectangle(q(X(47), y+h-16, X(51), 388), fill=110)
    for a, turn in ((90, 0), (270, 180)):                          # both sides, readable from each
        t = Image.new('RGBA', q(200, 60), (0, 0, 0, 0)); G = ImageDraw.Draw(t); G.text(q(100, 18), 'PC 1400 X', BLACK+(235,), font(34), anchor='mm'); G.text(q(100, 46), 'KERBACH ENGINEERING', BLACK+(235,), font(14), anchor='mm'); t = t.rotate(turn); im.paste(t, tuple(q(X(14), A_(a)-30)), t)
    x, y, w, h = m.rect('fin'); xs, rs = zip(*m.b['fin']); F = lambda i, r: (x+(i-min(xs))/(max(xs)-min(xs))*w, y+(max(rs)-r)/(max(rs)-min(rs))*h)
    D.line([v*Q for p in m.b['fin'][:3] for v in F(*p)], fill=lit, width=4*Q); D.line(q(*F(48.4, 28.5), *F(67, 28.5)), fill=dark, width=Q); D.line(q(*F(45, 15), *F(72, 15)), fill=dark, width=Q)
    for k in np.linspace(.06, .94, 10): rivet(*F(45+27*k, 13.8)); rivet(*F(49+16.5*k, 29.8))
    D.line(q(*F(64, 30), *F(71.5, 14)), fill=dark, width=Q); H.rectangle(q(x, y+h-16, x+w, y+h+4), fill=130)
    x, y, w, h = m.rect('plate')
    for i in range(7): [rivet(x+12+i*21, y+j) for j in (12, 30, h-30, h-12)]
    D.line(q(x, y+40, x+w, y+40), fill=dark, width=Q); D.line(q(x, y+h-40, x+w, y+h-40), fill=dark, width=Q); D.rounded_rectangle(q(x+45, y+66, x+105, y+84), 8*Q, outline=dark, width=Q)
    x, y, w, h = m.rect('cap'); H.ellipse(q(x, y, x+w, y+h), fill=70); D.ellipse(q(x+34, y+34, x+w-34, y+h-34), fill=(150, 60, 44), outline=dark, width=2*Q)      # the tracking flare
    for k in range(8): rivet(x+w/2+38*math.cos(k*math.pi/4), y+h/2+38*math.sin(k*math.pi/4))
    for n, c in dict(steel=(124, 126, 122), dark=(58, 60, 60), brass=(164, 138, 78), eye=(124, 126, 122), shiny=(116, 118, 112)).items(): x, y, w, h = SWATCH_[n]; D.rectangle(q(x-8, y-8, x+w+8, y+h+8), fill=c)
    x, y, w, h = SWATCH_['eye']; D.ellipse(q(x+13, y+8, x+27, y+28), fill=(22, 23, 20))
    noise = lambda n: (lambda a: ((a-a.mean())/a.std()*.2).astype('f4'))(np.asarray(Image.fromarray((rng.random((n, n))*255).astype('u1')).resize((S, S), Image.BICUBIC), 'f4'))
    blot, mid, fine = noise(28), noise(240), noise(1400); rgb = np.asarray(im.resize((S, S), Image.BOX), 'f4')*(1+.16*blot+.1*mid+.06*fine)[..., None]
    rgb *= (1-.42*np.asarray(shade.resize((S, S), Image.BOX).filter(ImageFilter.GaussianBlur(4)), 'f4')/255)[..., None]; chip = np.clip((mid*.8+fine*.7+blot*.4-.5)*7, 0, 1)[..., None]*.45; rgb = rgb*(1-chip)+np.array((112, 112, 106), 'f4')*chip
    Image.fromarray(np.clip(rgb, 0, 255).astype('u1')).save(f'{out}/{SHEET}.png')

if __name__ == '__main__':
    if len(sys.argv) > 2: config(sys.argv[2], *model(sys.argv[2], sys.argv[1]), sys.argv[1])
    else:
        paint(sys.argv[1])
        for n in GUIDED: subprocess.run([sys.executable, __file__, sys.argv[1], n], check=True)
