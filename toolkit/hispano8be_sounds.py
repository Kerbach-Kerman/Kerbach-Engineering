"""Proposed sounds for the Hispano-Suiza 8Be, waiting for approval by ear; the part uses the R-1830's until then.
Usage: python hispano8be_sounds.py RECDIR OUTDIR [CFG]. Keep with real_sounds.py. DEMO=folder also writes a listening clip. With CFG it writes the sounds into the part's .cfg.
No recording of a Hispano-Suiza (or of a SPAD, S.E.5a or other V8 biplane) that may be shared was found. These are stand-ins from the 1930s and 40s,
all CC0 and by craigsmith on freesound.org: 437716 and 437722, "Fokker biplane" idling and revving (packs/24881, Vintage Biplanes; engine not named),
and 437834, a C-47's engine stopping (packs/24884). High power is slowed a little."""
import os, sys
import jumo_sounds as J, real_sounds as R
HISPANO = dict(clips=dict(startup=("437716", 2.9, 15.5), whine_loop=("437716", 17, 33.2), roar_loop=("437722", 155.0, 162.6), shutdown=("437834", 53.2, 64.5)),
    hum=dict(startup=(60, 120, 180), whine_loop=(60, 120, 180)), steady=dict(whine_loop=([0, 4, 5.5, 16.2], [113, 112, 106, 106])),
    lift=([0, 1.5, 6, 12], [1, 1.3, 1.3, 1]),
    idle_vol=([0, .05, .15, .4, .7, 1], [0, 1.5, 1.3, .5, .15, 0]), idle_pitch=([0, .05, .15, .4, 1], [.6, .65, .75, .95, 1.2]),
    power_vol=([0, .05, .15, .4, .7, 1], [0, .2, .7, 1.4, 1.8, 2.1]), power_pitch=([0, .05, .15, .4, .7, 1], [.52, .54, .62, .77, .86, .92]))
if __name__ == "__main__":
    R.ENGINES["hispano8be"] = HISPANO; c = R.make(sys.argv[1], HISPANO)
    for part, x in c.items(): J.save(f"{sys.argv[2]}/hispano8be_{part}.wav", x)
    if os.environ.get("DEMO"): J.save(f"{os.environ['DEMO']}/hispano8be.wav", R.demo(c, HISPANO))
    for path in sys.argv[3:]: R.write_cfg(path)
