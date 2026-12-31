"""Writes the model of a procedural part: the shape it has before anyone moves a slider (also its picture in the part list), with the
objects the plugin fills in afterwards: Skin and Ends (meshes, one material) and Hull (collision shape); on the fuselage also Inside and Glass, for its windows; on the float also Rudder.
Usage: python shape_part.py default.json OUT/fuselage.mu     (default.json, wing.json, control.json, float.json, cargo_bay.json, bomb_bay.json and rear_door.json come from plugin/shapes/build.sh)"""
import sys, json, os
import yj93_mufile as mu
d = json.load(open(sys.argv[1])); name = os.path.splitext(os.path.basename(sys.argv[2]))[0]
mesh = lambda m: dict(verts=m['verts'], normals=m['normals'], tangents=m['tangents'], uv=m['uv'], tris=m['tris'])
hull = d['Hull'] if 'Hull' in d else d['hulls'][0]['Hull']
shapes = [
    dict(name='Skin', mesh=mesh(d['Skin']), materials=[0]),             # first, because BDArmory takes a part's size from its first mesh
    dict(name='Ends', mesh=mesh(d['Ends']), materials=[0]),
    dict(name='Hull', collider=dict(verts=hull['verts'], tris=hull['tris']))]
if 'doors' in d:                                                        # a bay: every collision shape of its walls, and its doors, closed
    shapes[2:] = [dict(name='Hull', collider=dict(verts=h['Hull']['verts'], tris=h['Hull']['tris'])) for h in d['hulls']]
    for door in d['doors']:
        near = lambda verts: [[v[i] - door['pivot'][i] for i in range(3)] for v in verts]
        skin = mesh(door['Door']); skin['verts'] = near(skin['verts'])
        shapes.append(dict(name='BayDoor', pos=door['pivot'], mesh=skin, materials=[0], children=[dict(name='DoorHull', collider=dict(verts=near(h['Hull']['verts']), tris=h['Hull']['tris'])) for h in door['hulls']]))
if 'Rudder' in d:                                                       # a float: its other collision shape, and the water rudder, which turns about z
    shapes += [dict(name='Hull', collider=dict(verts=h['Hull']['verts'], tris=h['Hull']['tris'])) for h in d['hulls'][1:]]
    shapes.append(dict(name='Rudder', pos=d['hinge'], mesh=mesh(d['Rudder']), materials=[0]))
if name == 'fuselage':                                                  # filled by the plugin once the part has windows: until then a speck, because an empty mesh can't be written
    speck = dict(verts=[[0, 0, 0], [.001, 0, 0], [0, .001, 0]], normals=[[0, 0, 1]]*3, tangents=[[1, 0, 0, 1]]*3, uv=[[0, 0], [1, 0], [0, 1]], tris=[[0, 1, 2]])
    shapes += [dict(name='Inside', mesh=speck, materials=[1]), dict(name='Glass', mesh=speck, materials=[2])]
# what a control surface moves is one object with this name, which KSP and Ferram Aerospace turn about its x axis
turns = name == 'control'
root = dict(name=name, children=[dict(name='obj_ctrlSrf', children=shapes)] if turns else shapes)
mat = dict(name='kerbach_skin', shader='KSP/Bumped Specular', props=[('_Color', 0, (1, 1, 1, 1)), ('_SpecColor', 0, (.5, .5, .5, 1)),
           ('_Shininess', 3, .35), ('_MainTex', 4, 0), ('_BumpMap', 4, 1)])
mats, pictures = [mat], [('kerbach_skin', 0), ('kerbach_skin_NRM', 1)]
if name == 'fuselage':
    mats += [dict(name='kerbach_inside', shader='KSP/Specular', props=[('_Color', 0, (1, 1, 1, 1)), ('_SpecColor', 0, (.2, .2, .2, 1)), ('_Shininess', 3, .2), ('_MainTex', 4, 2)]),
             dict(name='kerbach_glass', shader='KSP/Alpha/Translucent Specular', props=[('_Color', 0, (1, 1, 1, 1)), ('_SpecColor', 0, (.9, .9, .9, 1)), ('_Shininess', 3, .9), ('_Fresnel', 3, 0), ('_MainTex', 4, 3)])]
    pictures += [('kerbach_inside', 0), ('kerbach_glass', 0)]
mu.write(sys.argv[2], name, root, mats, pictures)
r = mu.R(open(sys.argv[2], 'rb').read()); r.i(2); r.s(); F = dict(version=5, materials=[], textures=[]); back = mu.r_node(r, F)
if turns: assert back['children'][0]['name'] == 'obj_ctrlSrf'; back = back['children'][0]
assert [c['name'] for c in back['children']] == [c['name'] for c in shapes] and [c['name'] for c in shapes][:3] == ['Skin', 'Ends', 'Hull'] and back['children'][2]['convex'] == 1 and len(F['textures']) == len(pictures)
print(name, 'written:', sum(len(c['mesh']['tris']) for c in back['children'][:2]), 'triangles')
