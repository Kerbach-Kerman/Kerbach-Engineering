"""Paints the skin of the procedural parts: kerbach_skin.png (alpha = shine), kerbach_skin_NRM.png, and for Textures Unlimited
kerbach_skin_MASK.png, kerbach_skin_MET.png and ../KerbachEngineering_Recolor_Shapes.cfg. One picture is one riveted panel, 1 m square,
and repeats in both directions; the plugin stretches it so that whole panels fit round and along a part.
Usage: python shape_sheet.py GameData/KerbachEngineering/Shapes"""
import sys, numpy as np
from PIL import Image, ImageDraw, ImageFilter
S = 512
rng = np.random.default_rng(7)
fy, fx = np.meshgrid(np.fft.fftfreq(S)*S, np.fft.rfftfreq(S)*S, indexing='ij')
def noise(cx, cy):                      # repeating noise, 0..1
    f = np.fft.rfft2(rng.standard_normal((S, S)).astype('f4'))
    n = np.fft.irfft2(f*np.exp(-((fx/cx)**2+(fy/cy)**2)), s=(S, S)).astype('f4')
    return np.clip(.5+n/n.std()*.2, 0, 1)
blot, mid, fine, streak = noise(3, 3), noise(14, 14), noise(120, 120), noise(30, 3)
B = 3*S; hi = Image.new('L', (B, B), 128); D = ImageDraw.Draw(hi)      # drawn on 3 x 3 pictures, the middle one kept, so nothing ends at an edge
for k in range(4):
    e = k*S
    D.line((e, 0, e, B), fill=70, width=3); D.line((0, e, B, e), fill=70, width=3)
    for i in range(3*23):
        t = (i+.5)*S/23
        for d in (-11, 11):
            D.ellipse((e+d-2.5, t-2.5, e+d+2.5, t+2.5), fill=165); D.ellipse((t-2.5, e+d-2.5, t+2.5, e+d+2.5), fill=165)
mid3 = lambda im: np.asarray(im, 'f4')[S:2*S, S:2*S]/255-.5
h, soft = mid3(hi.filter(ImageFilter.GaussianBlur(.9))), mid3(hi.filter(ImageFilter.GaussianBlur(7)))
y = np.arange(S); edge = np.minimum(y, S-1-y); e = np.exp(-np.minimum(edge[:, None], edge[None, :])/7.)
wear = np.clip((e*.75+mid*.5+fine*.35-1.0)*7, 0, 1)                     # chipped paint along the seams
k = 1+.05*(blot-.5)*2+.05*(streak-.5)+.05*(fine-.5)
rgb = np.array((222, 223, 225), 'f4')/255*k[..., None]; shine = .2*(.8+.4*mid)
rgb *= (1+np.clip(h*2.2, -.62, .3)+np.clip(soft*1.6, -.25, 0))[..., None]
rgb += (np.clip(np.roll(h, 3, 0)*-1, 0, 1)*.16)[..., None]*(h > -.03)[..., None]
w = wear[..., None]; rgb = np.clip(rgb*(1-w)+.47*(.85+.3*fine[..., None])*w, 0, 1); shine = np.clip(np.maximum(shine, wear*.6), 0, 1)
out = sys.argv[1]+'/'; save = lambda a, m, n: Image.fromarray((np.clip(a, 0, 1)*255).astype('u1'), m).save(out+n)
save(np.dstack([rgb, shine]), 'RGBA', 'kerbach_skin.png')
H = h*3-wear*.12+(mid-.5)*.12
dx = np.roll(H, -1, 1)-np.roll(H, 1, 1); dy = np.roll(H, -1, 0)-np.roll(H, 1, 0)
n = np.dstack([-dx, dy, np.ones_like(H)]); n /= np.linalg.norm(n, axis=2, keepdims=True)
save(n*.5+.5, 'RGB', 'kerbach_skin_NRM.png')
mask = np.dstack([1-wear, np.zeros_like(wear), np.zeros_like(wear)]); metal = wear*.75
save(mask, 'RGB', 'kerbach_skin_MASK.png'); save(np.dstack([metal, np.ones_like(metal), np.zeros_like(metal), shine]), 'RGBA', 'kerbach_skin_MET.png')
mean = lambda a: float((a*mask[..., 0]).sum()/mask[..., 0].sum()); v = lambda a: ','.join([f'{mean(a):.3f}']*3)
lum = rgb@np.array((.299, .587, .114), 'f4'); T = 'KerbachEngineering/Shapes/kerbach_skin'; N = ':NEEDS[TexturesUnlimited]'
open(out+'../KerbachEngineering_Recolor_Shapes.cfg', 'w').write(f"""// Recolor support for the procedural parts. Needs Textures Unlimited and Module Manager; ignored without them.
// Main = the paint. Written by shape_sheet.py. The color presets are in KerbachEngineering_Recolor.cfg.
@PART[kerbachShape_*]:FOR[KerbachEngineering]{N}
{{
	MODULE
	{{
		name = KSPTextureSwitch
		sectionName = Appearance
		currentTextureSet = Kerbach_Skin_Default
		textureSet = Kerbach_Skin_Default
		textureSet = Kerbach_Skin_Paint
	}}
	%MODULE[SSTURecolorGUI]
	{{
		%name = SSTURecolorGUI
	}}
}}
// These parts are sized with their own sliders; a second way to resize them would fight the first.
@PART[kerbachShape_*]:BEFORE[TweakScale]:NEEDS[TweakScale]
{{
	%tweakscale_ignore = true
}}
KSP_TEXTURE_SET{N}
{{
	name = Kerbach_Skin_Default
	title = Original
	recolorable = false
	MATERIAL
	{{
		mode = create
		shader = KSP/Bumped Specular
		mesh = Skin
		mesh = Ends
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
	name = Kerbach_Skin_Paint
	title = Recolorable
	recolorable = true
	MATERIAL
	{{
		mode = create
		shader = TU/Metallic
		keyword = TU_RECOLOR
		mesh = Skin
		mesh = Ends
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
""")
