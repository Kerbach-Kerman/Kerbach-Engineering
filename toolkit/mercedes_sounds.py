"""Proposed sounds of the Mercedes D.IIIa, cut from real recordings with real_sounds.py. Usage: python3 mercedes_sounds.py RECDIR OUTDIR [CFG]
DEMO=folder also writes a listening clip. With CFG it also writes the sounds into the part's .cfg.
RECDIR holds high quality previews from freesound.org, all CC0 and by craigsmith:
437721 a "Fokker biplane" flying by; its engine is not named, so it is not known to be a Mercedes. Its deepest strong tone sits at 70 Hz,
which is what six cylinders give at the Mercedes' own 1,400 rpm. 437722 the same series, idling fast, slowed down here.
437730 (packs/24881) a biplane of unnamed type being started, 437834 (packs/24884) a C-47's engine stopping."""
import os, sys
import real_sounds as R, jumo_sounds as J
MERCEDES = dict(clips=dict(startup=("437730", 5.0, 15.5), whine_loop=("437722", 80, 98), roar_loop=("437721", 2.2, 11), shutdown=("437834", 53.2, 64.5)),
    steady=dict(roar_loop=([0, 1.5, 4.5, 7, 8.8], [70, 70.2, 70.6, 71.8, 73.4])),
    lift=([0, 1], [1, 1]), hum=dict(startup=(60, 120), whine_loop=(60, 120)),
    idle_vol=([0, .05, .15, .4, .7, 1], [0, 1.5, 1.3, .5, .15, 0]), idle_pitch=([0, .05, .15, .4, 1], [.55, .58, .64, .74, .86]),
    power_vol=([0, .05, .15, .4, .7, 1], [0, .15, .6, 1.4, 1.8, 2.1]), power_pitch=([0, .05, .15, .4, .7, 1], [.64, .66, .72, .84, .93, 1.0]))
if __name__ == "__main__":
    R.ENGINES["mercedes_d3a"] = MERCEDES; c = R.make(sys.argv[1], MERCEDES)
    for part, x in c.items(): J.save(f"{sys.argv[2]}/mercedes_d3a_{part}.wav", x)
    if os.environ.get("DEMO"): J.save(f"{os.environ['DEMO']}/mercedes_d3a.wav", R.demo(c, MERCEDES))
    for path in sys.argv[3:]: R.write_cfg(path)
