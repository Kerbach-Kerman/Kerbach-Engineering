"""Proposed sounds for the ASh-82FN, waiting for approval by ear; the part uses the R-1830's until then.
Usage: python ash82_sounds.py RECDIR OUTDIR. Keep with real_sounds.py. No free recording of an ASh-82 was found, so these are from B-25s,
whose Wright R-2600 is the nearest relative: also 14 cylinders in two rows, 42.7 litres (the ASh-82 has 41.2).
Start and idle: 329617 by LOVEBURD (CC0). High power: 143559, B-25s taking off, by Fight2FlyPhoto (CC BY 3.0, needs its credit). Stop: 437834, a C-47, by craigsmith (CC0)."""
import sys
import jumo_sounds as J, real_sounds as R
E = dict(clips=dict(startup=("329617", 26.4, 38.5), whine_loop=("329617", 50, 76), roar_loop=("143559", 3.6, 12.8), shutdown=("437834", 53.2, 64.5)),
         lift=([0, 5, 10], [1, 1, 2.2]),
         idle_vol=([0, .05, .15, .4, .7, 1], [0, 1.5, 1.3, .5, .15, 0]), idle_pitch=([0, .05, .15, .4, 1], [.72, .77, .87, 1.05, 1.3]),
         power_vol=([0, .05, .15, .4, .7, 1], [0, .2, .7, 1.4, 1.8, 2.1]), power_pitch=([0, .05, .15, .4, .7, 1], [.58, .6, .68, .82, .92, 1.0]))
c = R.make(sys.argv[1], E)
for part, x in c.items(): J.save(f"{sys.argv[2]}/ash82_{part}.wav", x)
J.save(f"{sys.argv[2]}/ash82_demo.wav", R.demo(c, E))
