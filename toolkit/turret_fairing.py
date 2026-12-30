"""The KerbachTurretFairing module in the .cfg of every enclosed turret (plugin/shapes/TurretFairing.cs): a fairing from the ring down to whatever part the turret sits on.
dome_turrets.py, ball_turrets.py and guns4.py call added(). `python turret_fairing.py PARTSDIR` puts it into turrets that lack it, without building them anew.
STRIPS: where a band of white panels lies on the turret's picture, (file size, x, y, width, height) in pixels; the fairing's quarters each show all of it."""
import sys, os
STRIPS = dict(dome=((4096, 2048), 12, 1908, 900, 120), ball=((2048, 2048), 12, 402, 450, 70))
def added(text, kind, strip=None):
    """kind: dome, ball or other; strip = (left, lower, right, upper) in shares of the picture for another one."""
    if 'name = KerbachTurretFairing' in text: return text
    if strip is None: (W, H), x, y, w, h = STRIPS[kind]; strip = x/W, 1-(y+h)/H, (x+w)/W, 1-y/H
    m = '\tMODULE\n\t{\n\t\tname = KerbachTurretFairing\n\t\tstrip = '+', '.join(f'{v:.5f}' for v in strip)+f"\n\t\tring = {dict(dome='TurretRing', ball='SperryRing').get(kind, 'Core')}\n"+('\t\tskirt = true\n' if kind == 'ball' else '')+'\t}\n'
    i = text.find('\tINTERNAL\n'); i = text.rindex('}') if i < 0 else i; return text[:i]+m+text[i:]
def b36():
    import guns4 as g; x, y, w, h = g.RECT4['paint']; s = g.SIZE_4; return (x+4)/s, 1-(y+h-4)/s, (x+w-4)/s, 1-(y+4)/s      # plain white
if __name__ == '__main__':
    for q in 'defiant hdl151 mv3 g4m delta bristol edl131 pe8 twin50 b36'.split():
        f = f'{sys.argv[1]}/{q}_turret.cfg'; t = open(f).read(); n = added(t, dict(twin50='ball', b36='other').get(q, 'dome'), b36() if q == 'b36' else None); n != t and open(f, 'w').write(n)
