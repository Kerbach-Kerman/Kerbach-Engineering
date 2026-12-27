"""Sounds of the Clerget 9B rotary, cut from real recordings with real_sounds.py. Usage: python3 clerget_sounds.py RECDIR OUTDIR [CFG]
DEMO=folder also writes a listening clip. With CFG it also writes the sounds into the part's .cfg.
RECDIR holds high quality previews from freesound.org, all CC0 and by craigsmith (packs/24881, Vintage Biplanes):
437739 a Nieuport with a rotary engine flying past (firing at 88 to 95 Hz = about 1,200 rpm, the Clerget's own speed),
437744 a sputtering biplane engine of unnamed type for the start, and 437834 (packs/24884), a C-47's engine stopping.
Idle is the Nieuport's pilot cutting the ignition in and out: that is how rotaries were slowed down."""
import os, sys
import real_sounds as R, jumo_sounds as J
CLERGET = dict(clips=dict(startup=("437744", 2.35, 11), whine_loop=("437739", 7.9, 17.1), roar_loop=("437739", 20.1, 29.6), shutdown=("437834", 53.2, 64.5)),
    # the pitch slides as the aircraft passes: the firing tone in Hz at these seconds of each clip
    steady=dict(whine_loop=([0, 1.6, 2.6, 3.6, 4.6, 5.6, 7.6, 9], [117, 123, 125, 129, 137, 143, 147, 148]),
                roar_loop=([0, 1.4, 2.4, 3.4, 4.4, 5.4, 6.4, 7.4, 8.4, 9.5], [94.6, 95.0, 93.9, 93.1, 92.0, 91.4, 90.4, 89.8, 89.2, 88.9])),
    lift=([0, .6, 2.5, 5], [1.2, 2, 1.5, 1]),
    idle_vol=([0, .05, .15, .4, .7, 1], [0, 1.5, 1.3, .5, .15, 0]), idle_pitch=([0, .05, .15, .4, 1], [.5, .55, .60, .66, .7]),
    power_vol=([0, .05, .15, .4, .7, 1], [0, .15, .6, 1.4, 1.8, 2.1]), power_pitch=([0, .05, .15, .4, .7, 1], [.72, .74, .79, .88, .95, 1.0]))
if __name__ == "__main__":
    R.ENGINES["clerget9b"] = CLERGET; c = R.make(sys.argv[1], CLERGET)
    for part, x in c.items(): J.save(f"{sys.argv[2]}/clerget9b_{part}.wav", x)
    if os.environ.get("DEMO"): J.save(f"{os.environ['DEMO']}/clerget9b.wav", R.demo(c, CLERGET))
    for path in sys.argv[3:]: R.write_cfg(path)
