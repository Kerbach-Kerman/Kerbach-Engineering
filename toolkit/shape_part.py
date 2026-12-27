"""Writes the model of a procedural part: the shape it has before anyone moves a slider (also its picture in the part list), with the
objects the plugin fills in afterwards: Skin and Ends (meshes, one material) and Hull (collision shape).
Usage: python shape_part.py default.json OUT/fuselage.mu     (default.json comes from plugin/shapes/build.sh)"""
import sys, json, os
import yj93_mufile as mu
d = json.load(open(sys.argv[1])); name = os.path.splitext(os.path.basename(sys.argv[2]))[0]
mesh = lambda m: dict(verts=m['verts'], normals=m['normals'], tangents=m['tangents'], uv=m['uv'], tris=m['tris'])
root = dict(name=name, children=[
    dict(name='Skin', mesh=mesh(d['Skin']), materials=[0]),             # first, because BDArmory takes a part's size from its first mesh
    dict(name='Ends', mesh=mesh(d['Ends']), materials=[0]),
    dict(name='Hull', collider=dict(verts=d['Hull']['verts'], tris=d['Hull']['tris']))])
mat = dict(name='kerbach_skin', shader='KSP/Bumped Specular', props=[('_Color', 0, (1, 1, 1, 1)), ('_SpecColor', 0, (.5, .5, .5, 1)),
           ('_Shininess', 3, .35), ('_MainTex', 4, 0), ('_BumpMap', 4, 1)])
mu.write(sys.argv[2], name, root, [mat], [('kerbach_skin', 0), ('kerbach_skin_NRM', 1)])
r = mu.R(open(sys.argv[2], 'rb').read()); r.i(2); r.s(); F = dict(version=5, materials=[], textures=[]); back = mu.r_node(r, F)
assert [c['name'] for c in back['children']] == ['Skin', 'Ends', 'Hull'] and back['children'][2]['convex'] == 1 and len(F['textures']) == 2
print(name, 'written:', sum(len(c['mesh']['tris']) for c in back['children'][:2]), 'triangles')
