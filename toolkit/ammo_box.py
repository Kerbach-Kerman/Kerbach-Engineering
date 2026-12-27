"""Ammunition box, made to be cheap to draw: two plain boxes, one mesh, one material. The detail is painted (ammo_sheet.py).
Usage: python ammo_box.py OUTDIR. Origin at the middle of the base, which sits on the aircraft. Box: 0.42 x 0.18 x 0.235 m."""
from gunkit import *
from ammo_data import BOXES
from ammo_sheet import slot, SW, SH, AREA, S
def build(i, name, out):
    root, _ = start(name); mat = bpy.data.materials.new('kerbach_ammo'); p = mat.mumatprop; p.shaderName = 'KSP/Diffuse'
    for g in (p.texture, p.color, p.float2, p.float3, p.vector): g.properties.clear()
    t = p.texture.properties.add(); t.name, t.tex, t.type = '_MainTex', 'kerbach_ammo', 0; t = p.color.properties.add(); t.name, t.value = '_Color', (1, 1, 1, 1)
    m = Mesh(0)
    def face(c, u, v, area):                            # c = middle, u and v = half edges to the right and up, seen from outside
        x, y, w, h = area; c, u, v = V(c), V(u), V(v)
        m.quad([c-u-v, c+u-v, c+u+v, c-u+v], [(a/S, 1-b/S) for a, b in ((x, y+h), (x+w, y+h), (x+w, y), (x, y))])
    side = slot(i)+(SW, SH); W, L, H = .084, .205, .205; w, l, h = .090, .210, .015; z = H+h         # Blender axes: -Y is the front end
    for s in (1, -1):
        face((s*W, 0, H/2), (0, s*L, 0), (0, 0, H/2), side); face((s*w, 0, z), (0, s*l, 0), (0, 0, h), AREA['lidside'])
        face((0, s*L, H/2), (-s*W, 0, 0), (0, 0, H/2), AREA['back' if s > 0 else 'front']); face((0, s*l, z), (-s*w, 0, 0), (0, 0, h), AREA['lidend'])
    face((0, 0, H+2*h), (0, l, 0), (-w, 0, 0), AREA['top']); face((0, 0, 0), (W, 0, 0), (0, -L, 0), AREA['plain']); face((0, 0, H), (w, 0, 0), (0, -l, 0), AREA['plain'])      # top, base, underside of the lid
    o = m.obj('Can', mat, root); print(name, len(o.data.polygons), 'triangles', [round(d, 3) for d in o.dimensions])
    hull(o, 'BoxHull', [V((a, b, c)) for a in (w, -w) for b in (l, -l) for c in (0, H+2*h)], 0)
    bpy.context.view_layer.update(); bpy.context.view_layer.objects.active = root; print(bpy.ops.export_object.ksp_mu(filepath=f'{out}/{name}.mu'))

if __name__ == '__main__':                              # the .mu add-on can only be started once, so every box gets its own run
    import subprocess
    if len(sys.argv) > 2: build(int(sys.argv[2]), 'ammo_'+BOXES[int(sys.argv[2])].id, sys.argv[1])
    else: [subprocess.run([sys.executable, __file__, sys.argv[1], str(i)], check=True) for i in range(len(BOXES))]
