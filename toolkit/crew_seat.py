"""The seat under a kerbal, one shape for every cockpit: cockpits.py and big_cockpits.py call seat(). No bpy in here.
A kerbal's eyes are only .405 m above what he sits on, a pilot's are about .75 m, so on a seat built for a pilot he floats. Each seat is therefore built up to the kerbal who is shown in it:
the pan lies under the soles of his boots (he sits with his legs drawn up), a thick cushion behind them carries him, and the back stands behind his back.
Where his eyes are says kerbachCrewPlace (crew_fit.py). It needs the finished glass, so a cockpit is built, fitted, and built again if a place has moved: again()."""
import os, re, sys
# KSP's own seated kerbal (kerbalMale and kerbalFemale in sharedassets0.assets), measured from the point between his eyes, in metres
SIT, SOLE, HEEL, BACK, CHIN = .405, .525, .085, .200, .225        # below the eyes: seat of his trousers, soles; behind the eyes: his boots' heels, his back; below the eyes: chin
def places(out, id):
    """(up, ahead) of every kerbal from the pilot's eyes, as far as they are known."""
    f = f'{out}/../Spaces/cockpit_iva_{id}.cfg'; return [tuple(map(float, q.split(','))) for q in re.findall(r'kerbachCrewPlace = (.*)', open(f).read())] if os.path.exists(f) else []
def again(out, id, before, turns=3):
    """At the end of a run: builds once more if the seats were built for other places than crew_fit.py has found now."""
    now = places(out, id); n = int(os.environ.get('KERBACH_SEATS', 0))
    if len(now) == len(before) and all(abs(a-b) < .004 for p, q in zip(now, before) for a, b in zip(p, q)): return
    assert n < turns, f'{id}: the seats do not settle: {before} {now}'
    print(id, 'seats: built again for', now, flush=True); sys.stdout.flush(); os.execve(sys.executable, [sys.executable, *sys.argv], dict(os.environ, KERBACH_SEATS=str(n+1)))
def seat(b, S, eyes, place, mat='green', aft=False, w=.215, top=None, floor=None, behind=None):
    """b = the mesh, S = its swatches, eyes = the pilot's (x, side, up), place = the kerbal's (up, ahead) from there, top = height of the back's upper edge, floor = where the legs end (None: no legs), behind = x of a wall the back must stay clear of."""
    e = -1 if aft else 1; x, y, up = eyes; x -= e*place[1]; up += place[0]; z = up-SOLE-.05                # z = the pan's metal, .05 of leather on it
    q = x+e*(BACK+.035); tall = min(max((top or 9)-z, .28), up-CHIN+.01-z); lean = .045
    if behind is not None and e*(behind-q) < .025+lean: q = behind-e*(.025+lean)
    def bx(sw, x0, x1, y0, y1, z0, z1, lean=0, skip=''): b.block(sw, min(x0, x1), max(x0, x1), y+y0, y+y1, z0, z1, lean=e*lean, skip=skip.replace('b', 'k' if e > 0 else 'f'))
    front = x-e*.20                                                                                      # a hand's breadth ahead of his toes
    bx(S(mat), front, q, -w, w, z-.06, z); bx(S('leather'), front+e*.02, q-e*.02, -w+.02, w-.02, z, z+.05)
    bx(S('leather'), x+e*HEEL, q-e*.005, -w+.045, w-.045, z+.05, up-SIT)                                 # the cushion he sits on
    bx(S(mat), q, q+e*.022, -w, w, z-.05, z+tall, lean); bx(S('leather'), q-e*.030, q, -w+.03, w-.03, z+.05, z+tall-.03, lean*.93, 'b')
    for m in (1, -1):
        bx(S(mat), front+e*.08, q+e*.03, m*w-.008, m*w+.008, z-.02, z+.18); bx(S('belt'), q-e*.036, q-e*.030, m*.09-.022, m*.09+.022, z+.17, z+tall-.02, lean*.9, 'b')
        if floor is not None: b.tube(S('steel'), [(front+e*.05, y+m*(w-.03), z-.05), (front+e*.05, y+m*(w-.03), floor)], .014, 6); b.tube(S('steel'), [(q, y+m*(w-.03), z-.05), (q, y+m*(w-.03), floor)], .014, 6)
