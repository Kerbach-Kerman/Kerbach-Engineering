"""Sounds of the Oberursel UR.II rotary, cut from the same real recordings as the Clerget's (clerget_sounds.py, all CC0 by craigsmith).
Usage: python3 oberursel_sounds.py RECDIR OUTDIR [CFG]. DEMO=folder also writes a listening clip.
The Nieuport in them has a rotary engine too. It is played 6 % faster here: the UR.II turned at about 1,200 to 1,300 rpm."""
import os, sys, copy
import real_sounds as R, jumo_sounds as J
from clerget_sounds import CLERGET
UP = 1.06; OBERURSEL = copy.deepcopy(CLERGET); OBERURSEL["speed"] = dict(whine_loop=UP, roar_loop=UP)
OBERURSEL["steady"] = {k: ([t/UP for t in at], hz) for k, (at, hz) in CLERGET["steady"].items()}      # the clips are shorter now
if __name__ == "__main__":
    R.ENGINES["oberursel"] = OBERURSEL; c = R.make(sys.argv[1], OBERURSEL)
    for part, x in c.items(): J.save(f"{sys.argv[2]}/oberursel_{part}.wav", x)
    if os.environ.get("DEMO"): J.save(f"{os.environ['DEMO']}/oberursel.wav", R.demo(c, OBERURSEL))
    for path in sys.argv[3:]: R.write_cfg(path)
