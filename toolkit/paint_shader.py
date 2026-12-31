"""Paint that takes the light like the procedural parts' camouflage. Those wear KSP's own shader (SkinPaint.cs); Textures Unlimited's TU/Metallic also mirrors the surroundings in dull paint
(in KSP's gamma colors 22 % of them, and takes 22 % off the paint), which made the same colors paler and greyer on a cockpit than on the fuselage behind it (User, 2026-12-30).
TU/Legacy (tried 2026-12-31) looks right in flight but washes out in the hangar: its lighting leaves out the light's falloff, so each hangar lamp shines on every
surface at full strength, through distance, cone and shadow. The sun has no falloff, so flight did not show it. TU/Specular recolors the same way and lights rightly; with almost no reflection it comes
within about 5 grey levels (of 255) of KSP's own shader. like_ksp() changes a TU/Metallic MATERIAL block to it. Not for bare metal, which must mirror."""
import re

SHINE, SHARP = '0.1,0.1,0.1,1.0', 1.0  # the shader reflects at least .2; .2 * .1 = 2 % (TU/Metallic: 22 %). Its sharpness is the paint's own shine


def like_ksp(material):
    """material: a recolorable MATERIAL block. The shine comes from the picture's alpha, which our pictures have the same as their _MET."""
    if 'shader = TU/Metallic' not in material or 'TU_RECOLOR' not in material: return material
    t = material.replace('shader = TU/Metallic', 'shader = TU/Specular').replace('keyword = TU_RECOLOR', 'keyword = TU_RECOLOR\n\t\tkeyword = TU_STOCK_SPEC')
    t = re.sub(r'\n\s*vector = _MetalNorm,\S+', '', t); t = re.sub(r'\n\s*PROPERTY\s*\{\s*name = _MetallicGlossMap[^}]*\}', '', t)
    # TU/Specular divides light and dark by the picture's mean, so dirt would come out a fifth stronger. It adds the shine's color to both first: a grey that makes the mean 1 cancels that.
    # The parts' _MET pictures can't serve as that color: their green is 1
    mean = [float(x) for x in re.search(r'_DiffuseNorm,(\S+)', t)[1].split(',')]; grey = int((1-max(mean))*255)
    t = re.sub(r'_DiffuseNorm,\S+', '_DiffuseNorm,'+','.join(f'{x+grey/255:.3f}' for x in mean), t)
    t = re.sub(r'texture = _MetallicGlossMap,\S+', f'textureColor = _SpecGlossMap,{grey},{grey},{grey},255', t)
    more = f'\n\t\tPROPERTY\n\t\t{{\n\t\t\tname = _GlossColor\n\t\t\tcolor = {SHINE}\n\t\t}}\n\t\tPROPERTY\n\t\t{{\n\t\t\tname = _Smoothness\n\t\t\tfloat = {SHARP}\n\t\t}}'
    i = t.rindex('}'); return t[:i].rstrip()+more+'\n\t'+t[i:]


def recolored(sets):
    """The same for every MATERIAL block of a text of texture sets."""
    return re.sub(r'\tMATERIAL\s*\{(?:[^{}]|\{[^{}]*\})*\}', lambda m: like_ksp(m[0]), sets)
