"""Paints the skins of the procedural parts (SKINS: riveted panels, smooth metal, fabric, wood; GRID for tests; LARGE: the 4 m ones that skin_paint.py paints): for each NAME.png (alpha = shine),
NAME_NRM.png, and for Textures Unlimited NAME_MASK.png, NAME_MET.png; and ../KerbachEngineering_Recolor_Shapes.cfg, which offers each skin
as it is and recolorable (the test grid only as it is). One picture is 1 m square
and repeats in both directions; the plugin stretches it so that whole panels fit round and along a part.
Usage: python shape_sheet.py GameData/KerbachEngineering/Shapes"""
import sys, numpy as np, skin_paint, paint_shader
from PIL import Image, ImageDraw, ImageFilter, ImageFont
S = 512
rng = np.random.default_rng(7)
fy, fx = np.meshgrid(np.fft.fftfreq(S)*S, np.fft.rfftfreq(S)*S, indexing='ij')
def noise(cx, cy):                      # repeating noise, 0..1
    f = np.fft.rfft2(rng.standard_normal((S, S)).astype('f4'))
    n = np.fft.irfft2(f*np.exp(-((fx/cx)**2+(fy/cy)**2)), s=(S, S)).astype('f4')
    return np.clip(.5+n/n.std()*.2, 0, 1)
blot, mid, fine, streak = noise(3, 3), noise(14, 14), noise(120, 120), noise(30, 3)
y = np.arange(S); edge = np.minimum(y, S-1-y)
out = sys.argv[1]+'/'; save = lambda a, m, n: Image.fromarray((np.clip(a, 0, 1)*255).astype('u1'), m).save(out+n)
mid3 = lambda im: np.asarray(im, 'f4')[S:2*S, S:2*S]/255-.5
B = 3*S


def lines(draw):                        # a height picture, drawn on 3 x 3 pictures with the middle one kept, so nothing ends at an edge
    hi = Image.new('L', (B, B), 128); draw(ImageDraw.Draw(hi))
    return mid3(hi.filter(ImageFilter.GaussianBlur(.9))), mid3(hi.filter(ImageFilter.GaussianBlur(7)))


def panels(D):                          # seams round a 1 m panel, a row of rivets either side
    for k in range(4):
        e = k*S
        D.line((e, 0, e, B), fill=70, width=3); D.line((0, e, B, e), fill=70, width=3)
        for i in range(3*23):
            t = (i+.5)*S/23
            for d in (-11, 11):
                D.ellipse((e+d-2.5, t-2.5, e+d+2.5, t+2.5), fill=165); D.ellipse((t-2.5, e+d-2.5, t+2.5, e+d+2.5), fill=165)


def stringers(D):                       # fabric: a ridge over each stringer, 25 cm apart, running along the part, with a row of stitches
    for k in range(12):
        x = (k+.5)*S/4
        D.line((x, 0, x, B), fill=150, width=7)
        for i in range(3*32): D.line((x-3, (i+.5)*S/32, x+3, (i+.5)*S/32), fill=175, width=2)


def planks(D):                          # wood: planks 12.5 cm wide along the part, butt joints staggered
    for k in range(24):
        x = k*S/8
        D.line((x, 0, x, B), fill=75, width=2)
        for j in range(3):
            t = j*S+(k*197 % S)
            D.line((x, t, x+S/8, t), fill=80, width=2)


def grid():                             # test grid: 4 x 4 fields, numbered, with finer lines and an arrow along the part, to show stretching, turning and mirroring
    im = Image.new('RGB', (S, S)); D = ImageDraw.Draw(im); q = S//4; font = ImageFont.load_default(34)
    for i in range(4):
        for j in range(4):
            a, b = i*q, j*q
            D.rectangle((a, b, a+q, b+q), fill=(226, 228, 230) if (i+j) % 2 else (120, 134, 150))
            for k in range(1, 5): D.line((a+k*q/5, b, a+k*q/5, b+q), fill=(170, 178, 187)); D.line((a, b+k*q/5, a+q, b+k*q/5), fill=(170, 178, 187))
            D.text((a+q/2, b+q*.68), 'ABCD'[i]+str(j+1), fill=(25, 30, 40), font=font, anchor='mm')
            D.polygon([(a+q/2, b+q*.1), (a+q*.68, b+q*.36), (a+q*.32, b+q*.36)], fill=(214, 84, 30))
    D.rectangle((0, 0, S-1, S-1), outline=(190, 30, 30), width=3)
    return np.asarray(im, 'f4')[:, ::-1]/255                                    # the parts show their picture mirrored, so that the numbers read right


def paint(name, kind):
    """Writes one skin: color with shine in alpha, normal map, and the mask and metal maps for recoloring. Returns its mean values for TU."""
    if kind == 'panels':
        h, soft = lines(panels)
        e = np.exp(-np.minimum(edge[:, None], edge[None, :])/7.)
        wear = np.clip((e*.75+mid*.5+fine*.35-1.0)*7, 0, 1)                     # chipped paint along the seams
        k = 1+.05*(blot-.5)*2+.05*(streak-.5)+.05*(fine-.5)
        rgb = np.array((222, 223, 225), 'f4')/255*k[..., None]; shine = .2*(.8+.4*mid)
        rgb *= (1+np.clip(h*2.2, -.62, .3)+np.clip(soft*1.6, -.25, 0))[..., None]
        rgb += (np.clip(np.roll(h, 3, 0)*-1, 0, 1)*.16)[..., None]*(h > -.03)[..., None]
        w = wear[..., None]; rgb = np.clip(rgb*(1-w)+.47*(.85+.3*fine[..., None])*w, 0, 1); shine = np.clip(np.maximum(shine, wear*.6), 0, 1)
        H = h*3-wear*.12+(mid-.5)*.12; metal = wear*.75
    elif kind == 'plain':               # smooth painted metal without seams
        wear = np.zeros((S, S), 'f4'); k = 1+.04*(blot-.5)*2+.03*(streak-.5)+.03*(fine-.5)
        rgb = np.array((222, 223, 225), 'f4')/255*k[..., None]; shine = .25*(.85+.3*mid)
        H = (mid-.5)*.1; metal = wear
    elif kind == 'fabric':              # doped fabric over stringers: matt, a fine weave
        h, soft = lines(stringers)
        yy, xx = np.mgrid[0:S, 0:S]; weave = (np.sin(xx*np.pi*2/4)*np.sin(yy*np.pi*2/4)).astype('f4')
        wear = np.zeros((S, S), 'f4'); k = 1+.05*(blot-.5)*2+.04*(fine-.5)+.025*weave
        rgb = np.array((214, 208, 190), 'f4')/255*k[..., None]*(1+np.clip(soft*1.2, -.1, .12))[..., None]; shine = .06*(.8+.4*mid)
        H = h*2+soft*4+weave*.05; metal = wear
    elif kind == 'grid':
        wear = np.zeros((S, S), 'f4'); rgb = grid(); shine = np.full((S, S), .1, 'f4'); H = wear; metal = wear
    else:                               # varnished wood
        h, soft = lines(planks)
        grain = noise(90, 2.5); board = np.repeat(rng.uniform(.85, 1.1, 8).astype('f4'), S//8)[None, :]
        wear = np.zeros((S, S), 'f4'); k = board*(1+.3*(grain-.5)+.08*(blot-.5))
        rgb = np.array((168, 118, 66), 'f4')/255*k[..., None]*(1+np.clip(h*2.2, -.6, .1))[..., None]; shine = .3*(.8+.4*mid)
        H = h*3+(grain-.5)*.15; metal = wear
    rgb = np.clip(rgb, 0, 1)
    save(np.dstack([rgb, shine]), 'RGBA', name+'.png')
    dx = np.roll(H, -1, 1)-np.roll(H, 1, 1); dy = np.roll(H, -1, 0)-np.roll(H, 1, 0)
    n = np.dstack([-dx, dy, np.ones_like(H)]); n /= np.linalg.norm(n, axis=2, keepdims=True)
    save(n*.5+.5, 'RGB', name+'_NRM.png')
    if kind == 'grid': return '', '', ''             # not recolorable
    mask = np.dstack([1-wear, np.zeros_like(wear), np.zeros_like(wear)])
    save(mask, 'RGB', name+'_MASK.png'); save(np.dstack([metal, np.ones_like(metal), np.zeros_like(metal), shine]), 'RGBA', name+'_MET.png')
    mean = lambda a: float((a*mask[..., 0]).sum()/mask[..., 0].sum()); v = lambda a: ','.join([f'{mean(a):.3f}']*3)
    return v(rgb@np.array((.299, .587, .114), 'f4')), v(metal), v(shine)


# file name, texture set name, title in the game, kind
SKINS = [('kerbach_skin', 'Kerbach_Skin', 'Riveted panels', 'panels'), ('kerbach_skin_plain', 'Kerbach_Skin_Plain', 'Smooth metal', 'plain'),
         ('kerbach_skin_fabric', 'Kerbach_Skin_Fabric', 'Fabric', 'fabric'), ('kerbach_skin_wood', 'Kerbach_Skin_Wood', 'Wood', 'wood')]
GRID = ('kerbach_skin_grid', 'Kerbach_Skin_Grid', 'Test grid', 'grid')
# the large skins from skin_paint.py: one picture is 4 m. kind, title, title of the recolorable one, whose picture and metal map that one uses, whose
# normal map both use, its three colors. A set's name is never changed: craft store it
LARGE = [('bare', 'Bare aluminum', 'Bare aluminum, recolorable', 'bare', 'bare', ('aluminum', 'steel', 'casting')),
         ('olive', 'Olive drab', 'Worn paint, recolorable', 'worn', 'bare', ('olive', 'steel', 'casting')),
         ('disruptive', 'Dark earth and green', 'Two-color camouflage, recolorable', 'worn', 'bare', ('dark_earth', 'dark_green', 'casting')),
         ('mottle', 'Mottled grey', 'Mottled camouflage, recolorable', 'worn', 'bare', ('rlm76', 'rlm74', 'rlm75')),
         ('corrugated', 'Corrugated metal', 'Corrugated metal, recolorable', 'corrugated', 'corrugated', ('aluminum', 'steel', 'casting')),
         ('lozenge', 'Lozenge fabric', 'Lozenge fabric, recolorable', 'linen', 'lozenge', ('lozenge_ochre', 'lozenge_green', 'lozenge_blue'))]
# color presets, by eye from photographs, not measured: name, title, color, shine, metal (all 0 to 255)
PRESETS = [('aluminum', 'Kerbach Aluminum', (170, 172, 174), 168, 235), ('olive', 'Olive drab', (92, 88, 66), 40, 0),
           ('dark_earth', 'Dark earth', (126, 106, 80), 40, 0), ('dark_green', 'Dark green', (76, 84, 66), 40, 0),
           ('rlm76', 'Light blue-grey', (150, 161, 163), 40, 0), ('rlm74', 'Dark grey-green', (88, 95, 90), 40, 0), ('rlm75', 'Grey-violet', (112, 114, 114), 40, 0),
           ('lozenge_ochre', 'Lozenge ochre', (134, 118, 88), 25, 0), ('lozenge_green', 'Lozenge green', (84, 94, 80), 25, 0), ('lozenge_blue', 'Lozenge blue', (82, 90, 98), 25, 0)]


N = ':NEEDS[TexturesUnlimited]'; sets = ''; names = []
for file, set_, title, kind in SKINS:
    lum, metal, shine = paint(file, kind); T = 'KerbachEngineering/Shapes/'+file
    names += [set_+'_Default', set_+'_Paint']
    sets += f"""KSP_TEXTURE_SET{N}
{{
	name = {set_}_Default
	title = {title}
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
	name = {set_}_Paint
	title = {title}, recolorable
	recolorable = true
	MATERIAL
	{{
		mode = create
		shader = TU/Metallic
		keyword = TU_RECOLOR
		mesh = Skin
		mesh = Ends
		vector = _DiffuseNorm,{lum}
		vector = _MetalNorm,{metal}
		vector = _SmoothnessNorm,{shine}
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


def large(name, title, shader, picture, bumps, lines, colors=None):
    """A texture set of a large skin; lines go into its MATERIAL."""
    both = ''.join(f"""
		PROPERTY
		{{
			name = {n}
			scale = 0.25,0.25
		}}""" for n in ['_BumpMap']+['_MetallicGlossMap', '_MaskTex']*(shader == 'TU/Metallic'))
    paints = '' if colors is None else f"""
	COLORS
	{{
		mainColor = kerbach_{colors[0]}
		secondColor = kerbach_{colors[1]}
		detailColor = kerbach_{colors[2]}
	}}"""
    return f"""KSP_TEXTURE_SET{N}
{{
	name = {name}
	title = {title}
	recolorable = {'false' if colors is None else 'true'}
	MATERIAL
	{{
		mode = create
		shader = {shader}
		mesh = Skin
		mesh = Ends
		textureScale = 0.25,0.25
		texture = _MainTex,KerbachEngineering/Shapes/{picture}
		texture = _BumpMap,KerbachEngineering/Shapes/{bumps}_NRM{lines}{both}
	}}{paints}
}}
"""


STOCK = """
		PROPERTY
		{
			name = _Shininess
			float = 0.35
		}
		PROPERTY
		{
			name = _SpecColor
			color = 0.5,0.5,0.5,1.0
		}"""
means = skin_paint.paint_all(sys.argv[1])
for kind, title, title2, base, bumps, colors in LARGE:
    set_ = 'Kerbach_Skin_'+kind.capitalize(); n = 'kerbach_skin_'; names += [set_+'_Default', set_+'_Paint']; lum, metal, shine = means[kind]
    met = f"\n\t\ttexture = _MetallicGlossMap,KerbachEngineering/Shapes/{n+base}_MET"
    # bare metal shows its surroundings, which only TU's shader can do
    sets += large(set_+'_Default', title, *(('TU/Metallic', n+kind, n+bumps, met) if kind in ('bare', 'corrugated') else ('KSP/Bumped Specular', n+kind, n+bumps, STOCK)))
    worn = large(set_+'_Paint', title2, 'TU/Metallic', n+base, n+bumps, f"""
		keyword = TU_RECOLOR
		vector = _DiffuseNorm,{lum}
		vector = _MetalNorm,{metal}
		vector = _SmoothnessNorm,{shine}{met}
		texture = _MaskTex,KerbachEngineering/Shapes/{n+kind}_MASK""", colors)
    sets += worn if kind in ('bare', 'corrugated') else paint_shader.recolored(worn)
file, set_, title, kind = GRID; paint(file, kind); names.append(set_+'_Default')
sets += large(set_+'_Default', title, 'KSP/Bumped Specular', file, file, STOCK).replace('scale = 0.25,0.25', 'scale = 1,1').replace('textureScale = 0.25,0.25', 'textureScale = 1,1')
presets = ''.join(f"""KSP_COLOR_PRESET{N}
{{
	name = kerbach_{n}
	title = {t}
	color = {c[0]},{c[1]},{c[2]}
	specular = {shine}
	metallic = {metal}
}}
""" for n, t, c, shine, metal in PRESETS)
open(out+'../KerbachEngineering_Recolor_Shapes.cfg', 'w').write(f"""// Recolor support for the procedural parts. Needs Textures Unlimited and Module Manager; ignored without them.
// Main = the paint. Written by shape_sheet.py. The color presets are in KerbachEngineering_Recolor.cfg.
@PART[kerbachShape_*]:FOR[KerbachEngineering]{N}
{{
	MODULE
	{{
		name = KSPTextureSwitch
		sectionName = Appearance
		currentTextureSet = Kerbach_Skin_Default
{chr(10).join(chr(9)*2+'textureSet = '+n for n in names)}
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
{sets}{presets}""")
