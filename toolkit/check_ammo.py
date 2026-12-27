"""Checks the ammo boxes: brackets, models, picture, ammo types and shells. Usage: python check_ammo.py OUTDIR [BDARMORY_GAMEDATA]
With BDArmory's folder it also looks for name clashes and for the ammo types we borrow."""
import sys, os, re, glob
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
from io_object_mu.mu import Mu
from ammo_data import BOXES
from ammo_sheet import slot, SW, SH, S
o = sys.argv[1]; parts, types = (open(f'{o}/{n}.cfg').read() for n in ('ammo_boxes', 'ammo_types'))
for t in (parts, types): assert t.count('{') == t.count('}') and t.isascii()
names = lambda kind, t: re.findall(rf'^\s*{kind}(?::\S+)?\s*(?://.*)?\n*\s*\{{[^{{}}]*?^\s*name\s*=\s*([^\s/]+)', t, re.M)
own, shells = names('RESOURCE_DEFINITION', types), names('BULLET', types); assert len(set(own)) == len(own) and len(set(shells)) == len(shells) == len(re.findall(r'(?m)^BULLET$', types)), 'BDArmory only finds nodes called exactly BULLET'
used = re.findall(r'RESOURCE\n\t\{\n\t\tname = (\S+)', parts); assert len(used) == len(BOXES) == len(set(names('PART', parts)) | set(re.findall(r'name = (kerbachAmmo_\S+)', parts)))
if len(sys.argv) > 2:
    bda = '\n'.join(open(f, encoding='utf-8-sig', errors='ignore').read() for d in ('Resources', 'BulletDefs') for f in glob.glob(f'{sys.argv[2]}/{d}/*.cfg'))
    r, b = names('RESOURCE_DEFINITION', bda), names('BULLET', bda); print('BDArmory:', len(r), 'ammo types,', len(b), 'shells'); assert len(r) > 30 and len(b) > 20
    assert not set(own) & set(r) and not set(shells) & set(b), 'name clash'; assert set(used)-set(own) <= set(r), set(used)-set(own)-set(r)
assert set(own) <= set(used)
for i, b in enumerate(BOXES):
    m = Mu().read(f'{o}/ammo_{b.id}.mu'); can = [c for c in m.obj.children if c.transform.name == 'Can'][0]; g = can.shared_mesh
    assert f'Ammo/ammo_{b.id}\n' in parts and len(g.submeshes[0]) == 22 and len(m.materials) == 1 and [t.name for t in m.textures] == ['kerbach_ammo'], b.id
    x, y = slot(i); side = [u[:2] for v, u in zip(g.verts, g.uvs) if abs(abs(v[0])-.084) < 1e-4 and -.001 < v[2] < .206]; hits = sum(abs(u-a/S) < 1e-4 and abs(1-v-c/S) < 1e-4 for u, v in side for a in (x, x+SW) for c in (y, y+SH)); assert hits >= 8, (b.id, hits)      # its own label
print('ok:', len(BOXES), 'boxes,', len(own), 'own ammo types,', len(shells), 'shells'); print(shells)
