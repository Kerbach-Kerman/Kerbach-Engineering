"""Sounds for every engine but the Jumo 004, built from the parts in jumo_sounds.py.
Usage: python3 engine_sounds.py OUTDIR [CFG ...]
Writes the WAVs to OUTDIR, and puts the EFFECTS audio into each part .cfg named (ne20.cfg, ...).
New jet: add an entry to JETS. Each loop must sound right alone: see the notes in jumo_sounds.py."""
import os, re, sys, zlib
import numpy as np
import jumo_sounds as J
from jumo_sounds import SR, LOOP, bump, noise, slow, rush, level, norm, play

ONESHOT = J.ONESHOT
ROCKET_CURVES = {"vol": ([0, .05, .12, 1], [0, .8, 1.0, 2.1]), "pitch": ([0, .12, 1], [.80, .85, 1.0])}

# shaft: turns per second at full power. SHAFT * LOOP must be whole.
# whine: (multiple of shaft speed, level, wander). Real blade tones are higher than these: lowered by taste.
# hiss: centre of the whine's airy band, as a multiple of shaft speed.
# roar / air: bands (centre Hz, octaves, level) and lowest frequency, for the two loops.
# mix: steady air and rumble in the idle loop. starter: electric motor's growl at speed, Hz.
JETS = {
    # 11,000 rpm axial, small and thin
    "ne20": dict(shaft=183, whine=[(3, .06, .4), (5, .09, .6), (8, .15, .9), (13, .13, 1.1), (21, .13, 1.6), (22, .07, 1.5)],
                 hiss=21, roar=([(290, .9, .8), (760, 1.1, 1), (2300, 1.1, .6)], 120),
                 air=([(700, .9, 1), (1900, 1.0, .8)], 300), mix=(.38, .30), starter=95),
    # 14,700 rpm double-sided centrifugal: siren-like
    "derwent5": dict(shaft=245, whine=[(2, .07, .3), (3, .10, .4), (5, .20, .7), (7, .20, .9), (9, .08, 1.0), (14, .08, 1.5)],
                     hiss=7, roar=([(165, .9, 1.1), (430, 1.1, 1), (1400, 1.1, .4)], 80),
                     air=([(460, .9, 1), (1200, 1.0, .6)], 200), mix=(.36, .36), starter=70),
    # 16,500 rpm centrifugal, small
    "j31": dict(shaft=275, whine=[(2, .07, .4), (3, .13, .5), (4, .18, .7), (6, .17, .9), (8, .10, 1.2), (11, .08, 1.5)],
                hiss=6, roar=([(240, .9, .9), (640, 1.1, 1), (1900, 1.1, .5)], 105),
                air=([(620, .9, 1), (1600, 1.0, .7)], 260), mix=(.42, .32), starter=85),
    # 11,750 rpm double-sided centrifugal, the most powerful
    "j33": dict(shaft=196, whine=[(2, .08, .3), (3, .10, .4), (4, .14, .5), (6, .19, .8), (8, .12, 1.0), (17, .07, 1.6)],
                hiss=8, roar=([(145, .9, 1.2), (360, 1.1, 1), (1250, 1.1, .4)], 80),
                air=([(400, .9, 1), (1100, 1.0, .6)], 170), mix=(.42, .46), starter=60),
}

def whine_tones(e):
    n = int(SR * LOOP); t = np.arange(n) / SR
    x = sum(a * (1 + .10 * slow(n, 3)) * np.sin(2 * np.pi * e["shaft"] * m * t + w * slow(n, 3)) for m, a, w in e["whine"])
    return x + .06 * noise(n, lambda f: bump(f, e["shaft"] * e["hiss"], .35) / np.sqrt(f))

def ignition(n, at, size):
    """Fuel lighting: a soft whoomp and a settling burn."""
    t = np.arange(n) / SR; s = np.maximum(t - at, 0)
    boom = noise(n, lambda f: bump(f, 85 / size, .9) / np.sqrt(f)) * (1 - np.exp(-s / .05)) * np.exp(-s / .7) * .5
    burn = noise(n, lambda f: bump(f, 320 / size, 1.2) / np.sqrt(f)) * (1 - np.exp(-s / .15)) * np.exp(-s / 1.3) * .24
    return boom + burn

def electric_start(e):
    """Electric starter: a rough motor and gear growl that winds up, not a clean tone. Fuel lights at 3 s."""
    n = int(SR * 7); t = np.arange(n) / SR
    speed = np.interp(t, [0, .3, 3, 4.5, 5.5], [.10, .25, 1, 1.12, .9]) * (1 + .015 * slow(n, 8))
    turn = 2 * np.pi * np.cumsum(speed * e["starter"]) / SR + .5 * slow(n, 25)
    gear = sum(a * np.sin(m * turn + 1.3 * m + w * slow(n, 30)) for m, a, w in [(1, .5, .2), (2, .45, .3), (3, .3, .5), (5, .2, .8), (9, .12, 1.2)])
    grit = rush(n, [(480, .9, 1), (1300, .9, .5)], 150) * (1 + .5 * np.sin(turn) + .3 * np.sin(2 * turn + 1))
    motor = (.30 * gear + .22 * grit) * np.interp(t, [0, .12, 3, 4.3, 5.5], [0, .8, 1, .6, 0])
    air = noise(n, lambda f: bump(f, 700, 1) / np.sqrt(f)) * np.interp(t, [0, 3, 6, 7], [0, .12, .08, 0])
    x = np.tanh(1.1 * (motor + air + ignition(n, 3.0, (e["starter"] / 85) ** -.5))) * np.interp(t, [6, 7], [1, 0])
    return norm(x, .6)

def jet(name):
    e = JETS[name]; n = int(SR * LOOP)
    assert (e["shaft"] * LOOP) % 1 == 0
    J.rng = np.random.default_rng(zlib.crc32(name.encode()))
    J.SHAFT = e["shaft"]                                    # used by J.rumble()
    tones = whine_tones(e); air, low = e["mix"]
    return dict(startup=electric_start(e), roar_loop=level(rush(n, *e["roar"]), -8.5),
                whine_loop=level(tones + air * rush(n, *e["air"]) + low * J.rumble(), -8.5), shutdown=J.shutdown(tones))

def rocket():
    """Walter 109-509A: harsh roar with a slight crackle over a trace of turbopump whine."""
    J.rng = rng = np.random.default_rng(509)
    n = int(SR * LOOP); t = np.arange(n) / SR
    base = rush(n, [(150, 1.0, 1.3), (480, 1.3, 1), (2000, 1.3, .65)], 65)
    hits = np.zeros(n); k = int(420 * LOOP)                 # slight crackle (keep it low): many small sharp-fronted pops
    np.add.at(hits, rng.integers(0, n, k), rng.lognormal(0, .6, k))
    s = t[:int(.02 * SR)]; pop = np.zeros(n)
    pop[:s.size] = np.exp(-s / .0012) - .30 * np.exp(-s / .004)
    pops = np.fft.irfft(np.fft.rfft(hits) * np.fft.rfft(pop), n)
    f = np.fft.rfftfreq(n, 1 / SR)
    pops = np.fft.irfft(np.fft.rfft(pops) / (1 + (120 / np.maximum(f, 1e-3)) ** 6), n)
    pump = sum(a * np.sin(2 * np.pi * 280 * m * t + w * slow(n, 4)) for m, a, w in [(3, .6, .8), (6, 1, 1.2), (7, .5, 1.4)])
    loop = level(base + .12 * pops / pops.std() + .07 * pump, -8.5)

    # start: steam bursts into the turbopump, then both propellants meet
    m = int(SR * 2.6); t = np.arange(m) / SR
    steam = rush(m, [(1500, 1.0, 1), (4200, .9, .6)], 500) * np.interp(t, [0, .04, .5, 1.6], [0, .30, .16, 0])
    s = np.maximum(t - .12, 0)
    bang = noise(m, lambda f: bump(f, 80, 1.0) / np.sqrt(f)) * (1 - np.exp(-s / .015)) * np.exp(-s / .38) * .75
    crack = noise(m, lambda f: bump(f, 600, 1.4) / np.sqrt(f)) * (1 - np.exp(-s / .01)) * np.exp(-s / .3) * .45
    start = norm(np.tanh(1.2 * (steam + bang + crack)) * np.interp(t, [2, 2.6], [1, 0]), .85)

    # stop: thrust cuts at once, steam vents and the pump runs down
    m = int(SR * 4.5); t = np.arange(m) / SR
    thump = noise(m, lambda f: bump(f, 70, .9) / np.sqrt(f)) * (1 - np.exp(-t / .008)) * np.exp(-t / .18) * .6
    vent = rush(m, [(900, 1.1, 1), (2600, 1.0, .6)], 300) * (1 - np.exp(-t / .03)) * np.exp(-t / .9) * .26
    turn = 2 * np.pi * np.cumsum(280 * np.exp(-t / 1.6)) / SR
    run = sum(a * np.sin(k * turn + w * slow(m, 6)) for k, a, w in [(3, .5, .8), (6, 1, 1.2)]) * np.exp(-t / 1.1) * .06
    stop = norm((thump + vent + run) * np.interp(t, [3.7, 4.5], [1, 0]), .75)
    return dict(startup=start, roar_loop=loop, shutdown=stop)

KEYS = [0, .05, .07, .15, .4, .7, 1]        # extra keys on straight lines stop KSP's smoothing from overshooting

def audio(clip, vol, pitch, loop):
    rows = ["channel = Ship", "clip = KerbachEngineering/Sounds/" + clip]
    for key, c in (("volume", vol), ("pitch", pitch)):
        rows += [f"{key} = {k} {round(float(np.interp(k, *c)), 3)}" for k in KEYS] if loop else [f"{key} = {c:.2f}"]
    rows.append("loop = " + ("true" if loop else "false"))
    return "\t\t\tAUDIO\n\t\t\t{\n" + "".join(f"\t\t\t\t{r}\n" for r in rows) + "\t\t\t}\n"

def write_cfg(path):
    """Replace the audio of the running, engage and disengage effects. Everything else stays."""
    name = os.path.basename(path)[:-4]
    s = open(path, newline="").read()
    c = J.CURVES
    new = {"engage": audio(name + "_startup", ONESHOT, 1, False), "disengage": audio(name + "_shutdown", ONESHOT, 1, False)}
    if name in JETS:
        new["running_thrust"] = audio(name + "_roar_loop", c["roar_vol"], c["roar_pitch"], True)
        new["running_turbine"] = audio(name + "_whine_loop", c["turbine_vol"], c["turbine_pitch"], True)
        s, k = re.subn(r"engineSpoolTime = [\d.]+", "engineSpoolTime = 0.6", s); assert k == 1, path
    else:
        new["running"] = audio(name + "_roar_loop", ROCKET_CURVES["vol"], ROCKET_CURVES["pitch"], True)
    for effect, block in new.items():
        s, k = re.subn(r"(?<=\t)(" + effect + r"\n\t\t\{\n)\t\t\tAUDIO\n\t\t\t\{\n[^}]*\}\n", lambda m: m[1] + block, s)
        assert k == 1, (path, effect)
    assert s.count("{") == s.count("}")
    open(path, "w", newline="").write(s)

if __name__ == "__main__":
    for name in [*JETS, "hwk509"]:
        for part, x in (rocket() if name == "hwk509" else jet(name)).items():
            J.save(f"{sys.argv[1]}/{name}_{part}.wav", x)
    for path in sys.argv[2:]:
        write_cfg(path)
