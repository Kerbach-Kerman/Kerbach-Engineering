"""Every triangle corner of one mesh of a part, one `x y z` a line, in the part's axes, for Craft.Faces.   python3 faces.py PART MESH OUT.txt   (cockpits: Skin; kerbach_merlin: Cowl)"""
import sys
import look
part, mesh, out = sys.argv[1:]
v, t = look.model(part, None, mesh)
open(out, 'w').write('\n'.join('%.5f %.5f %.5f' % tuple(p) for p in v[t].reshape(-1, 3)))
