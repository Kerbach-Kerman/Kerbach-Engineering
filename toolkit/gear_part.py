"""Writes the models of the two landing gear parts: every piece the plugin moves and refills, flat under one root, in the shape of a new part; the
hulls; the empties that KSP's wheel modules work with; and a clock, the animation that KSP's folding module runs and the plugin reads.
Also writes the recolor file, from that of the other procedural parts.
Usage: python gear_part.py DIR_WITH_JSON GameData/KerbachEngineering      (gear_folding.json and gear_fixed.json come from plugin/shapes/tests/GearTests.cs)"""
import sys, json, os, re
import yj93_mufile as mu
src, mod = sys.argv[1:3]
empty = dict(verts=[[0, 0, 0], [0, .001, 0], [0, 0, .001]], normals=[[1, 0, 0]]*3, tangents=[[0, 0, 1, 1]]*3, uv=[[.5, .3]]*3, tris=[[0, 1, 2]])       # a piece this gear doesn't have, or shows only when folded

def quat(x, y, z):
    """Unity's rotation from where the three axes go."""
    m = [[x[i], y[i], z[i]] for i in range(3)]; t = m[0][0]+m[1][1]+m[2][2]
    q = [m[2][1]-m[1][2], m[0][2]-m[2][0], m[1][0]-m[0][1], 1+t]
    if t < -.5:                                                 # more than 120 degrees: start from the largest axis
        i = max(range(3), key=lambda k: m[k][k]); j, k = (i+1) % 3, (i+2) % 3
        q = [0]*4; q[i] = 1+m[i][i]-m[j][j]-m[k][k]; q[j] = m[j][i]+m[i][j]; q[k] = m[k][i]+m[i][k]; q[3] = m[k][j]-m[j][k]
    n = sum(a*a for a in q)**.5
    return [a/n for a in q]

def part(name, folds):
    d = json.load(open(f'{src}/{name}.json')); pose = d['poses'][0]
    at = lambda piece: dict(pos=pose[piece][0], rot=quat(*pose[piece][1:])) if piece in pose else {}
    # the leg first, because BDArmory takes a part's size from its first mesh
    names = ['Leg', 'LegSkin', 'Base', 'Lower', 'LowerSkin', 'Bogie', 'LinkA', 'LinkB', 'BraceA', 'BraceB', 'Tucked'] + [f'Wheel{i}' for i in range(6)]
    kids = [dict(name=n, mesh=d['pieces'][n] if d['pieces'].get(n, {}).get('verts') and n != 'Tucked' else empty, materials=[1 if n.endswith('Skin') else 0], **at(n)) for n in names]
    hull = lambda h: dict(verts=d[h]['verts'], tris=d[h]['tris'])
    kids += [dict(name='BaseHull', collider=hull('baseHull')), dict(name='LegHull', layer=26, collider=hull('legHull'), **at('Leg')),
             dict(name='WheelCollider', layer=27, **at('Ground')), dict(name='deployTgt', **at('Ground')),
             dict(name='WheelRig', children=[dict(name='SuspensionPivot', children=[dict(name='SteeringPivot', children=[dict(name='WheelPivot')])])], **at('Ground'))]
    if folds:                                                   # runs from 0, folded, to 1, folded out, in five seconds
        kids.append(dict(name='Clock', children=[dict(name='Hand')], anim=[dict(name='gear_fold', curves=[dict(path='Hand', prop='m_LocalPosition.x', type=0, keys=[(0, 0, .2, .2), (5, 1, .2, .2)])])]))
    gear = dict(name='kerbach_gear', shader='KSP/Specular', props=[('_Color', 0, (1, 1, 1, 1)), ('_SpecColor', 0, (.5, .5, .5, 1)), ('_Shininess', 3, .3), ('_MainTex', 4, 0)])
    skin = dict(name='kerbach_skin', shader='KSP/Bumped Specular', props=[('_Color', 0, (1, 1, 1, 1)), ('_SpecColor', 0, (.5, .5, .5, 1)), ('_Shininess', 3, .35), ('_MainTex', 4, 1), ('_BumpMap', 4, 2)])
    out = f'{mod}/Shapes/{name}.mu'
    mu.write(out, name, dict(name=name, children=kids), [gear, skin], [('kerbach_gear', 0), ('kerbach_skin', 0), ('kerbach_skin_NRM', 1)])
    back = mu.read(out)
    assert back['leftover'] == 0 and [c['name'] for c in back['root']['children']] == [k['name'] for k in kids] and len(back['materials']) == 2 and len(back['textures']) == 3
    print(name, 'written:', sum(len(k['mesh']['tris']) for k in kids if 'mesh' in k and k['mesh'] is not empty), 'triangles')

part('gear_folding', True); part('gear_fixed', False)

# the same paints as the other procedural parts, on the gear's doors, fairings and struts
t = open(f'{mod}/KerbachEngineering_Recolor_Shapes.cfg').read()
t = t.replace('kerbachShape_*', 'kerbachGear_*').replace('Kerbach_Skin_', 'Kerbach_Gear_').replace('Recolor support for the procedural parts', 'Recolor support for the procedural landing gear').replace('Written by shape_sheet.py', 'Written by gear_part.py')
t = t[:t.index('KSP_COLOR_PRESET')]             # the color presets are there already, once is enough
t = re.sub(r'(\t+)mesh = Skin\n\t+mesh = Ends\n', r'\1mesh = LegSkin\n\1mesh = LowerSkin\n', t)
assert 'mesh = Ends' not in t and t.count('mesh = LegSkin') == t.count('KSP_TEXTURE_SET') == t.count('\ttextureSet = ') and t.count('Kerbach_Gear_Wood_Paint') == 2
open(f'{mod}/KerbachEngineering_Recolor_Gear.cfg', 'w').write(t)
