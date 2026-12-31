"""Paints the shared texture sheet: kerbach.png (alpha = shine) and kerbach_NRM.png, plus the
recolor files for Textures Unlimited: kerbach_MASK.png (red = paint, green = bare metal, blue = casings),
kerbach_MET.png (red = metal, green = no shadow, alpha = shine) and ../KerbachEngineering_Recolor.cfg.
Every band wraps around horizontally. Usage: python paint_sheet.py OUTDIR"""
import sys, numpy as np, designer_skins
from PIL import Image, ImageDraw, ImageFilter
from bands import SIZE as S, BANDS, SWATCH
rng = np.random.default_rng(4)
fy, fx = np.meshgrid(np.fft.fftfreq(S)*S, np.fft.rfftfreq(S)*S, indexing='ij')
def noise(cx, cy):                      # tileable noise, about cx * cy blobs across the sheet, 0..1
    f = np.fft.rfft2(rng.standard_normal((S, S)).astype('f4'))
    n = np.fft.irfft2(f*np.exp(-((fx/cx)**2+(fy/cy)**2)), s=(S, S)).astype('f4')
    return np.clip(.5+n/n.std()*.2, 0, 1)
blot, mid, fine = noise(7, 9), noise(40, 40), noise(400, 400)
streak, brush = noise(110, 9), noise(5, 420)
rgb = np.zeros((S, S, 3), 'f4'); shine = np.zeros((S, S), 'f4')
hi = Image.new('L', (S, S), 128); D = ImageDraw.Draw(hi)      # height: 128 flat, dark = groove, bright = raised
wear = np.zeros((S, S), 'f4')
def band(n): y0, y1 = BANDS[n]; return slice(y0, y1), y0, y1
def fill(n, col, gl, amp=.10, st=.12, br=0.):
    s, y0, y1 = band(n)
    k = 1+amp*(blot[s]-.5)*2+st*(streak[s]-.5)+.05*(fine[s]-.5)+br*(brush[s]-.5)
    rgb[s] = np.array(col, 'f4')/255*k[..., None]; shine[s] = gl*(.8+.4*mid[s])
def edge_wear(n, px, thr):
    s, y0, y1 = band(n); y = np.arange(y1-y0)
    e = np.exp(-np.minimum(y, y1-y0-1-y)/px)[:, None]
    wear[s] = np.maximum(wear[s], np.clip((e*.75+mid[s]*.5+fine[s]*.35-thr)*7, 0, 1))
def groove(xy, w=3): D.line(xy, fill=70, width=w)
def rivets(x0, y0, x1, y1, step=22):
    n = max(1, int(max(abs(x1-x0), abs(y1-y0))/step))
    for i in range(n):
        x, y = x0+(x1-x0)*(i+.5)/n, y0+(y1-y0)*(i+.5)/n
        D.ellipse((x-2.5, y-2.5, x+2.5, y+2.5), fill=165)
def panels(n, cols, inset=11):
    s, y0, y1 = band(n)
    for y in (y0+2, y1-3): groove((0, y, S, y), 5)
    for y in (y0+inset+4, y1-inset-4): rivets(0, y, S, y)
    for c in cols:
        x = int(c*S); groove((x, y0, x, y1)); rivets(x-10, y0+20, x-10, y1-20); rivets(x+10, y0+20, x+10, y1-20)
# paint and metals
fill('paint', (222, 223, 225), .2, .05, .05); panels('paint', (.004, .23, .5, .77)); edge_wear('paint', 7, 1.0)
y0, y1 = BANDS['paint']
for x, w, y, h in ((.07, .10, .3, .36), (.58, .12, .28, .42)):
    b = (x*S, y0+y*(y1-y0), (x+w)*S, y0+(y+h)*(y1-y0)); D.rounded_rectangle(b, 18, outline=70, width=3)
    rivets(b[0]+14, b[1]+10, b[2]-14, b[1]+10); rivets(b[0]+14, b[3]-10, b[2]-14, b[3]-10)
for i in range(6): D.rounded_rectangle((.32*S+i*26, y0+170, .32*S+i*26+13, y0+330), 6, fill=78)      # louvres
D.ellipse((.86*S, y0+200, .86*S+92, y0+292), outline=70, width=3)
fill('steel', (149, 150, 151), .42, .09, .16); panels('steel', (.004, .33, .66)); edge_wear('steel', 6, 1.05)
fill('cast', (104, 107, 110), .22, .16, .1); s, y0, y1 = band('cast'); rgb[s] *= (1+.18*(fine[s]-.5)*2)[..., None]
for y in (y0+2, y1-3): groove((0, y, S, y), 5)
edge_wear('cast', 6, .98)
fill('alu', (186, 188, 190), .6, .05, .04, .16)
fill('heat', (150, 140, 128), .38, .08, .22); s, y0, y1 = band('heat')      # clean at the top, burnt at the bottom
t = np.clip(np.linspace(0, 1, y1-y0)[:, None]+(streak[s]-.5)*.22+(blot[s]-.5)*.12, 0, 1)
stops = [0, .3, .5, .64, .78, 1]; cols = np.array([(148, 146, 140), (160, 138, 104), (142, 100, 74), (98, 80, 104), (82, 88, 108), (58, 52, 48)])/255
g = np.stack([np.interp(t, stops, cols[:, i]) for i in range(3)], -1)
rgb[s] = g*(1+.12*(fine[s]-.5)+.1*(mid[s]-.5))[..., None]; panels('heat', (.004, .5))
fill('dark', (34, 33, 33), .08); fill('blade', (128, 132, 136), .5, .06, .05, .2)
s, y0, y1 = band('blade'); rgb[s] *= np.linspace(.62, 1.1, y1-y0)[:, None, None]
s, y0, y1 = band('swatch')
for i, (n, (c, gl)) in enumerate(SWATCH.items()):
    w = S//len(SWATCH); q = (s, slice(i*w, (i+1)*w))
    rgb[q] = np.array(c, 'f4')/255*(1+.18*(mid[q]-.5)+.12*(fine[q]-.5))[..., None]; shine[q] = gl
# shared finish: grooves dark, lower lip lit, worn edges to bare metal
h = np.asarray(hi.filter(ImageFilter.GaussianBlur(.9)), 'f4')/255-.5
soft = np.asarray(hi.filter(ImageFilter.GaussianBlur(7)), 'f4')/255-.5      # grime around grooves
rgb *= (1+np.clip(h*2.2, -.62, .3)+np.clip(soft*1.6, -.25, 0))[..., None]
rgb += (np.clip(np.roll(h, 3, 0)*-1, 0, 1)*.16)[..., None]*(h > -.03)[..., None]
chip = np.full((S, S), .70, 'f4'); chip[band('paint')[0]] = .47       # darker chips show up on off-white
w = wear[..., None]; rgb = rgb*(1-w)+chip[..., None]*(.85+.3*fine[..., None])*w; shine = np.maximum(shine, wear*.6)
out = sys.argv[1]+'/'
Image.fromarray((np.clip(np.dstack([rgb, shine]), 0, 1)*255).astype('u1'), 'RGBA').save(out+'kerbach.png')
H = h*3-wear*.12+(mid-.5)*.12
dx = np.roll(H, -1, 1)-np.roll(H, 1, 1); dy = np.roll(H, -1, 0)-np.roll(H, 1, 0)
n = np.dstack([-dx, dy, np.ones_like(H)]); n /= np.linalg.norm(n, axis=2, keepdims=True)
Image.fromarray(((n*.5+.5)*255).astype('u1'), 'RGB').save(out+'kerbach_NRM.png')

# ---- recolor support (Textures Unlimited)
METAL = dict(paint=.0, steel=.75, heat=.6, cast=.35, alu=.85, blade=.75, dark=0, swatch=.2)
REGION = dict(paint=0, steel=1, alu=1, cast=2)
metal, mask = np.zeros((S, S), 'f4'), np.zeros((S, S, 3), 'f4')
for n in BANDS:
    s = band(n)[0]; metal[s] = METAL[n]
    if n in REGION: mask[s, :, REGION[n]] = 1-wear[s]
metal = np.maximum(metal, wear*.75); rgb = np.clip(rgb, 0, 1); shine = np.clip(shine, 0, 1)
half = lambda a, m: Image.fromarray((np.clip(a, 0, 1)*255).astype('u1'), m).resize((S//2, S//2), Image.BOX).save
half(mask, 'RGB')(out+'kerbach_MASK.png'); half(np.dstack([metal, np.ones_like(metal), np.zeros_like(metal), shine]), 'RGBA')(out+'kerbach_MET.png')
mean = lambda a, i: float((a*mask[..., i]).sum()/mask[..., i].sum())
lum = rgb@np.array((.299, .587, .114), 'f4'); v = lambda a: ','.join(f'{mean(a, i):.3f}' for i in range(3))
T = 'KerbachEngineering/Parts/kerbach'; meshes = '\n'.join(f'\t\tmesh = {m}' for m in ('Core', 'Bare', 'Cowl', 'Keel', 'AltCowl', 'StraightCowl', 'ExtraCowl', 'Hub', 'Hub2')); N = ':NEEDS[TexturesUnlimited]'
cfg = f"""// Recolor support for every Kerbach Engineering engine. Needs Textures Unlimited and Module Manager; ignored without them.
// Main = painted panels, Second = bare metal, Detail = dark castings. Written by paint_sheet.py.
@PART[kerbach_*|kerbachDesign_*]:HAS[!MODULE[ModuleWeapon]]:FOR[KerbachEngineering]{N}
{{
	MODULE
	{{
		name = KSPTextureSwitch
		sectionName = Appearance
		currentTextureSet = Kerbach_Default
		textureSet = Kerbach_Default
		textureSet = Kerbach_Paint
	}}
	%MODULE[SSTURecolorGUI]
	{{
		%name = SSTURecolorGUI
	}}
}}
KSP_TEXTURE_SET{N}
{{
	name = Kerbach_Default
	title = Original
	recolorable = false
	MATERIAL
	{{
		mode = create
		shader = KSP/Bumped Specular
{meshes}
		texture = _MainTex,{T}
		texture = _BumpMap,{T}_NRM
		PROPERTY
		{{
			name = _Shininess
			float = 0.35
		}}
		PROPERTY
		{{
			name = _SpecColor
			color = 0.5,0.5,0.5,1.0
		}}
	}}
}}
KSP_TEXTURE_SET{N}
{{
	name = Kerbach_Paint
	title = Recolorable
	recolorable = true
	MATERIAL
	{{
		mode = create
		shader = TU/Metallic
		keyword = TU_RECOLOR
{meshes}
		vector = _DiffuseNorm,{v(lum)}
		vector = _MetalNorm,{v(metal)}
		vector = _SmoothnessNorm,{v(shine)}
		texture = _MainTex,{T}
		texture = _BumpMap,{T}_NRM
		texture = _MetallicGlossMap,{T}_MET
		texture = _MaskTex,{T}_MASK
	}}
	COLORS
	{{
		mainColor = kerbach_offwhite
		secondColor = kerbach_steel
		detailColor = kerbach_casting
	}}
}}
"""
for i, (n, t) in enumerate((('offwhite', 'Kerbach White'), ('steel', 'Kerbach Steel'), ('casting', 'Kerbach Casting'))):
    c = ','.join(str(round(mean(rgb[..., k], i)*255)) for k in range(3))
    cfg += f"KSP_COLOR_PRESET{N}\n{{\n\tname = kerbach_{n}\n\ttitle = {t}\n\tcolor = {c}\n\tspecular = {mean(shine, i)*255:.0f}\n\tmetallic = {mean(metal, i)*255:.0f}\n}}\n"
open(out+'../KerbachEngineering_Recolor.cfg', 'w').write(cfg)
designer_skins.file(out+'..', 'KerbachEngineering_Recolor.cfg')
