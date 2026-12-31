"""The painted skin of designed engines (cowling, nacelle, tail, scoops, flaps, spinner: the objects Skin, SpinSkin and SpinSkin2) wears the pictures of the procedural parts, which lie on it
in metres, so that panels and rivets keep their size at every setting of the sliders (plugin/designer/MeshKit.cs, Paint). The engines' texture sets keep their names, because saved
craft store them; each gets a second MATERIAL for these objects here. Other engines on the same sets have no such objects.
paint_sheet.py and part_skins.py call add() on what they write. By itself: python designer_skins.py GameData/KerbachEngineering   puts the blocks into both files anew."""
import os, re, sys

MESHES = ('Skin', 'SpinSkin', 'SpinSkin2')
KINDS = dict(Paint='Olive', Bare='Bare', Olive='Olive', Disruptive='Disruptive', Mottle='Mottle', Lozenge='Lozenge')     # set of the engines: recolorable set of the procedural parts
MATERIAL = r'\n\tMATERIAL\s*\{(?:[^{}]|\{[^{}]*\})*\}'
# a light paint, not recolorable: the worn picture under KSP's own shader
PLAIN = """
	MATERIAL
	{
		mode = create
		shader = KSP/Bumped Specular
		mesh = Skin
		textureScale = 0.25,0.25
		texture = _MainTex,KerbachEngineering/Shapes/kerbach_skin_worn
		texture = _BumpMap,KerbachEngineering/Shapes/kerbach_skin_bare_NRM
		PROPERTY
		{
			name = _BumpMap
			scale = 0.25,0.25
		}
		PROPERTY
		{
			name = _Shininess
			float = 0.35
		}
		PROPERTY
		{
			name = _SpecColor
			color = 0.5,0.5,0.5,1.0
		}
	}"""


def strip(text):
    """Without the blocks for these objects."""
    return re.sub(MATERIAL, lambda m: '' if 'mesh = SpinSkin\n' in m[0] else m[0], text)


def add(text, shapes):
    """text: a file with the sets Kerbach_...; shapes: KerbachEngineering_Recolor_Shapes.cfg."""
    text = strip(text); names = ''.join(f'\t\tmesh = {m}\n' for m in MESHES)
    def put(m):
        kind = m[2]; block = PLAIN
        if kind != 'Default': block = re.search(MATERIAL, shapes[re.search(rf'name = Kerbach_Skin_{KINDS[kind]}_Paint\n', shapes).end():])[0]
        first = re.match(r'(?s).*?'+MATERIAL, m[0]); return first[0]+re.sub(r'(?:\t\tmesh = \w+\n)+', names, block)+m[0][first.end():]
    return re.sub(r'(?ms)^KSP_TEXTURE_SET[^\n]*\n\{\n\tname = (Kerbach_('+'|'.join(['Default', *KINDS])+r'))\n.*?^\}', put, text)


def file(root, name):
    path = f'{root}/{name}'; text = add(open(path).read(), open(f'{root}/KerbachEngineering_Recolor_Shapes.cfg').read()); open(path, 'w').write(text)


if __name__ == '__main__':
    for n in ('KerbachEngineering_Recolor.cfg', 'KerbachEngineering_Skins.cfg'): file(sys.argv[1], n)
