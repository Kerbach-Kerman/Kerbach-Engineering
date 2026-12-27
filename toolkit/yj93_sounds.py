"""Sounds of the YJ93, built from the parts in jumo_sounds.py and engine_sounds.py (keep the three together).
Usage: python3 yj93_sounds.py OUTDIR [yj93.cfg]
Writes the WAVs to OUTDIR, and puts the EFFECTS audio into the part .cfg if it is named.
This engine has two modes, so it has a script of its own. KSP plays the old mode's stop sound and the new mode's start sound every time
the player lights or cuts the afterburner, so those are short: a long wind-up or run-down would play in the middle of a flight."""
import re, sys
import numpy as np
import jumo_sounds as J, engine_sounds as E
from jumo_sounds import SR, LOOP, bump, noise, rush, level, norm

# 6,825 rpm: 113.75 turns a second, times the 8 s loop is a whole number of turns
ENGINE = dict(shaft=113.75, whine=[(3, .06, .3), (5, .09, .5), (8, .13, .7), (12, .17, .9), (17, .12, 1.1), (29, .09, 1.6), (30, .05, 1.5)], hiss=29)

def loops():
    J.rng = np.random.default_rng(93); J.SHAFT = ENGINE["shaft"]; assert ENGINE["shaft"] * LOOP % 1 == 0
    n = int(SR * LOOP); t = np.arange(n) / SR
    roar = level(rush(n, [(115, .9, 1.25), (300, 1.1, 1), (1050, 1.1, .42)], 72), -8.5)
    whine = level(E.whine_tones(ENGINE) + .40 * rush(n, [(380, .9, 1), (1050, 1.0, .65)], 170) + .48 * J.rumble(), -8.5)
    base = rush(n, [(88, .9, 1.35), (260, 1.2, 1.1), (900, 1.3, .55), (2300, 1.0, .22)], 58)       # afterburner: deeper and rougher
    hits = np.zeros(n); k = int(300 * LOOP); np.add.at(hits, J.rng.integers(0, n, k), J.rng.lognormal(0, .7, k))      # light crackle, as the rocket has
    s = t[:int(.03 * SR)]; pop = np.zeros(n); pop[:s.size] = np.exp(-s / .0016) - .28 * np.exp(-s / .0057)
    pops = np.fft.irfft(np.fft.rfft(hits) * np.fft.rfft(pop), n); f = np.fft.rfftfreq(n, 1 / SR)
    pops = np.fft.irfft(np.fft.rfft(pops) / (1 + (95 / np.maximum(f, 1e-3)) ** 6), n)
    return dict(roar_loop=roar, whine_loop=whine, ab_loop=level(base + .20 * pops / pops.std(), -8.5))

def oneshots():
    J.rng = np.random.default_rng(1964)
    n = int(SR * 2.8); t = np.arange(n) / SR; end = lambda a, b: np.interp(t[:n], [a, b], [1, 0])
    air = rush(n, [(620, 1.0, 1), (1500, 1.0, .5)], 200) * np.interp(t, [0, .5, 1.3, 2.8], [0, .10, .13, 0])
    start = norm(np.tanh(1.1 * (air + .7 * E.ignition(n, .12, 1.2))) * end(2.0, 2.8), .45)                 # dry: a soft whoomp and air
    s = np.maximum(t - .06, 0)                                                                             # afterburner: fuel lights with a thump
    boom = noise(n, lambda f: bump(f, 62, .9) / np.sqrt(f)) * (1 - np.exp(-s / .018)) * np.exp(-s / .42) * .8
    crack = noise(n, lambda f: bump(f, 420, 1.4) / np.sqrt(f)) * (1 - np.exp(-s / .012)) * np.exp(-s / .28) * .40
    light = norm(np.tanh(1.2 * (boom + crack)) * end(1.9, 2.8), .85)
    m = int(SR * 1.6); u = t[:m]
    stop = norm(rush(m, [(260, 1.0, 1), (700, 1.0, .6)], 90) * (1 - np.exp(-u / .02)) * np.exp(-u / .35) * np.interp(u, [1.1, 1.6], [1, 0]), .40)      # either mode: the roar lets go
    return dict(startup=start, ab_light=light, shutdown=stop)

V = dict(J.CURVES, ab_vol=([0, .05, 1], [0, .60, 2.5]), ab_pitch=([0, 1], [.82, 1.0]))
def effects():
    one = lambda clip, vol: E.audio("yj93_" + clip, vol, 1, False); loop = lambda clip, v, p: E.audio("yj93_" + clip, V[v], V[p], True)
    return dict(running_thrust=loop("roar_loop", "roar_vol", "roar_pitch"), running_turbine=loop("whine_loop", "turbine_vol", "turbine_pitch"),
                ab_thrust=loop("ab_loop", "ab_vol", "ab_pitch"), ab_turbine=loop("whine_loop", "turbine_vol", "turbine_pitch"),
                engage=one("startup", 1.5), ab_engage=one("ab_light", 1.8), disengage=one("shutdown", 1.2))

def write_cfg(path):
    """Replace the first AUDIO of each effect. Everything else stays."""
    s = open(path, newline="").read()
    for effect, block in effects().items():
        s, k = re.subn(r"(?<=\t)(" + effect + r"\n\t\t\{\n)\t\t\tAUDIO\n\t\t\t\{\n[^}]*\}\n", lambda m: m[1] + block, s); assert k == 1, (path, effect)
    assert s.count("{") == s.count("}"); open(path, "w", newline="").write(s)

if __name__ == "__main__":
    for part, x in {**loops(), **oneshots()}.items(): J.save(f"{sys.argv[1]}/yj93_{part}.wav", x)
    for path in sys.argv[2:]: write_cfg(path)
