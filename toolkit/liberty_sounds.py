"""Proposed sounds of the Liberty L-12, cut from a real V12 with real_sounds.py. Usage: python3 liberty_sounds.py RECDIR OUTDIR [CFG]
DEMO=folder also writes a listening clip. With CFG it also writes the sounds into the part's .cfg.
No recording of a Liberty that may be shared was found. RECDIR holds the high quality preview of freesound.org 276597 by squashy555 (CC0):
a Spitfire's Merlin on a stand, also twelve cylinders with open exhausts and 27 litres. Played at the Liberty's own speeds:
about 600 rpm idle and 1,470 rpm at full throttle standing still (the recording turns at roughly 950 and 1,210; estimated from its tones)."""
import os, sys
import real_sounds as R, jumo_sounds as J
LIBERTY = dict(clips=dict(startup=("276597", .3, 12.5), whine_loop=("276597", 45, 70), roar_loop=("276597", 189.6, 197.4), shutdown=("276597", 265.2, 272)),
    speed=dict(startup=.8, whine_loop=.8, shutdown=.8), lift=([0, 1], [1, 1]),
    idle_vol=([0, .05, .15, .4, .7, 1], [0, 1.5, 1.3, .5, .15, 0]), idle_pitch=([0, .05, .15, .4, 1], [.75, .8, .95, 1.25, 1.6]),
    power_vol=([0, .05, .15, .4, .7, 1], [0, .2, .7, 1.4, 1.8, 2.1]), power_pitch=([0, .05, .15, .4, .7, 1], [.56, .58, .70, .92, 1.08, 1.21]))
if __name__ == "__main__":
    R.ENGINES["liberty"] = LIBERTY; c = R.make(sys.argv[1], LIBERTY)
    for part, x in c.items(): J.save(f"{sys.argv[2]}/liberty_{part}.wav", x)
    if os.environ.get("DEMO"): J.save(f"{os.environ['DEMO']}/liberty_demo.wav", R.demo(c, LIBERTY))
    for path in sys.argv[3:]: R.write_cfg(path)
