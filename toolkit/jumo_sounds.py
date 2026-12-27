"""Synthesise Jumo 004 sounds (mono 44.1 kHz WAV). Usage: python3 jumo_sounds.py OUTDIR
Loops are recorded at full power (pitch 1.0) and are periodic, so they repeat without a seam.
In KSP each loop has an effect of its own: turbine = running_turbine (heard from idle up),
roar = running_thrust (silent at idle). Each must sound like a jet when heard alone.
Deep noise that flutters in loudness sounds like wind hitting a microphone, so the low
rumble is made of steady shaft tones and noise pulsing with the shaft, not loose deep noise."""
import sys, wave
import numpy as np

SR = 44100
SHAFT = 145.0          # 8700 rpm at full power
BLADES, TURBINE = 27, 61
LOOP = 8.0             # seconds; SHAFT * LOOP is a whole number of turns
STARTER = 105.0        # average firing rate of the two-stroke starter at speed, Hz
rng = np.random.default_rng(4)

# throttle -> value: the volume/pitch keys in the part's .cfg. KSP multiplies volume by the
# player's Ship volume setting, so values above 1 count (the stock basic jet uses 1.5).
CURVES = {
    "turbine_vol": ([0, .05, 1], [0, 1.55, 1.45]), "turbine_pitch": ([0, .05, 1], [.35, .50, .80]),
    "roar_vol": ([0, .05, 1], [0, .30, 2.1]), "roar_pitch": ([0, 1], [.75, 1.0]),
}

ONESHOT = 1.80         # volume of startup and shutdown in the .cfg

def noise(n, shape):
    """Periodic noise with amplitude spectrum shape(f), unit RMS."""
    f = np.fft.rfftfreq(n, 1 / SR)
    x = np.fft.irfft(shape(np.maximum(f, 1e-3)) * np.exp(2j * np.pi * rng.random(f.size)) * (f > 0), n)
    return x / np.sqrt(np.mean(x ** 2))

def slow(n, hz):
    return noise(n, lambda f: (f < hz) * 1.0)

def bump(f, c, w):
    """Peak at c Hz, w octaves wide."""
    return np.exp(-(np.log2(f / c) / w) ** 2)

def norm(x, peak):
    return x * peak / np.abs(x).max()

def rush(n, bands, cut):
    """Steady broadband noise: bands of (centre Hz, octaves, level), nothing below cut Hz."""
    x = sum(a * noise(n, lambda f: bump(f, c, w) / np.sqrt(f) / (1 + (cut / f) ** 8)) for c, w, a in bands)
    f = np.fft.rfftfreq(n, 1 / SR)
    level = np.fft.irfft(np.fft.rfft(x ** 2) * np.exp(-(f / 12) ** 2), n)      # slow loudness
    x = x / np.sqrt(level)                                                     # level it out
    return x / np.sqrt(np.mean(x ** 2))

def level(x, db):
    """Set RMS in dBFS. Peaks are held under 0.95 by brief, smooth dips in gain, which keeps the tone."""
    for _ in range(6):                          # limiting lowers the RMS a little, so repeat
        x = x * 10 ** (db / 20) / np.sqrt(np.mean(x ** 2))
        need = np.minimum(1, .95 / np.maximum(np.abs(x), 1e-9))
        k = 132                                 # 3 ms either side
        w = np.lib.stride_tricks.sliding_window_view(np.r_[need[-k:], need, need[:k]], 2 * k + 1).min(axis=1)
        h = np.hanning(2 * k + 1); h /= h.sum()
        x = x * np.convolve(np.r_[w[-k:], w, w[:k]], h, "valid")
    return x

def roar_loop():
    n = int(SR * LOOP)
    return level(rush(n, [(180, .9, 1.1), (520, 1.1, 1), (1700, 1.1, .45)], 85), -8.5)

def spool_tones():
    n = int(SR * LOOP); t = np.arange(n) / SR
    x = np.zeros(n)
    # (multiple of shaft speed, level, wander in radians)
    for m, a, w in [(2, .06, .3), (3, .08, .4), (5, .10, .6), (9, .17, .9), (13, .10, 1.0),
                    (BLADES, .13, 1.6), (BLADES + 1, .08, 1.4), (2 * BLADES, .04, 1.5), (TURBINE, .03, 1.5)]:
        x += a * (1 + .10 * slow(n, 3)) * np.sin(2 * np.pi * SHAFT * m * t + w * slow(n, 3))
    return x + .06 * noise(n, lambda f: bump(f, SHAFT * BLADES, .35) / np.sqrt(f))

def rumble():
    """Compressor growl: uneven shaft harmonics, plus noise pulsing once and twice per turn."""
    n = int(SR * LOOP); t = np.arange(n) / SR
    turn = 2 * np.pi * SHAFT * t + .25 * slow(n, 3)
    x = sum(a * np.sin(m * turn + p) for m, a, p in [(1, .55, 0), (1.5, .30, 2.1), (2, .75, .7), (2.5, .28, 4.0),
                                                     (3, .50, 1.9), (4, .30, 5.1), (5, .18, 3.0), (6, .12, .4)])
    grit = rush(n, [(430, .8, 1)], 230) * (1 + .6 * np.sin(turn) + .35 * np.sin(2 * turn + 1))
    return x + .45 * grit

def turbine_loop(tones):
    return level(tones + .40 * rush(tones.size, [(520, .9, 1), (1400, 1.0, .7)], 230) + .45 * rumble(), -8.5)

def play(loop, rate):
    """Play a loop at a varying speed, as the game does with pitch."""
    p = np.cumsum(rate) % loop.size
    i = p.astype(int); f = p - i
    return loop[i] * (1 - f) + loop[(i + 1) % loop.size] * f

def starter(n):
    """Small two-stroke: every firing is its own noisy pop, with uneven timing, strength and misfires."""
    x = np.zeros(n + SR); rattle = np.zeros(n + SR)
    at, k = .04, 0
    while at < 5.2:
        rate = STARTER * np.interp(at, [0, .5, .9, 1.6, 3, 4.2, 5.2], [.16, .25, .22, .7, 1, 1.05, .5])
        i, m = int(at * SR), int(SR * .03)
        s = np.arange(m) / SR
        miss = rng.random() < np.interp(at, [0, 1.5, 3], [.4, .15, .06])
        level = (.15 if miss else rng.lognormal(0, .35)) * (1 if k % 2 else .7)     # weaker second cylinder
        pop = np.exp(-s / rng.uniform(.002, .005)) * (np.sin(2 * np.pi * rng.uniform(120, 210) * s) + .8 * rng.standard_normal(m))
        x[i:i + m] += level * pop
        rattle[i:i + m] += rng.uniform(0, .5) * np.exp(-s / .0015) * rng.standard_normal(m)
        at += (1 + rng.normal(0, .13)) / rate; k += 1
    # exhaust pipe and casing: broad resonances, no pure tones
    f = np.fft.rfftfreq(x.size, 1 / SR) + 1e-3
    body = .25 + bump(f, 190, .7) + .7 * bump(f, 520, .5) + .35 * bump(f, 1300, .6)
    X = np.fft.rfft(x) * body / (1 + (f / 2500) ** 2) + .5 * np.fft.rfft(rattle) * bump(f, 2300, .6)
    return norm(np.tanh(norm(np.fft.irfft(X, x.size)[:n], 2.0)), .8)

def startup():
    n = int(SR * 7); t = np.arange(n) / SR
    buzz = starter(n) * np.interp(t, [0, .05, 2.5, 4, 5.2], [0, .8, .9, .6, 0])
    air = noise(n, lambda f: bump(f, 700, 1) / np.sqrt(f)) * np.interp(t, [0, 3, 6, 7], [0, .10, .07, 0])
    s = np.maximum(t - 3.0, 0)                                              # fuel lights at 3 s
    boom = noise(n, lambda f: bump(f, 75, .9) / np.sqrt(f)) * (1 - np.exp(-s / .05)) * np.exp(-s / .7) * .55
    burn = noise(n, lambda f: bump(f, 300, 1.2) / np.sqrt(f)) * (1 - np.exp(-s / .15)) * np.exp(-s / 1.3) * .22
    burn *= 1 + .5 * slow(n, 14)
    x = np.tanh(1.1 * (buzz + air + boom + burn)) * np.interp(t, [6, 7], [1, 0])
    return norm(x, .8)

def shutdown(tones):
    n = int(SR * 9); t = np.arange(n) / SR
    spin = np.exp(-t / 3.2)
    w = play(tones, .50 * spin + .02) * np.interp(t, [0, .8, 2, 9], [0, .45, .60, 0])
    thump = noise(n, lambda f: bump(f, 60, .8) / np.sqrt(f)) * np.exp(-t / .22) * (1 - np.exp(-t / .01)) * .5
    air = noise(n, lambda f: bump(f, 500, 1.1) / np.sqrt(f)) * np.exp(-t / 1.8) * (1 - np.exp(-t / .05)) * .12
    return norm((w + thump + air) * np.interp(t, [8, 9], [1, 0]), .7)

def demo(roar, turbine, start, stop):
    end, off = 50, 39
    n = SR * end; t = np.arange(n) / SR
    thr = np.interp(t, [0, 9, 18, 24, 27, 30, 33], [0, 0, 1, 1, .4, .4, 0])
    spool = np.interp(t, [0, 1, 5], [0, 0, .05]) + .95 * thr                    # the game idles this at 0.05
    spool = np.where(t > off, .05 * np.exp(-.6 * np.maximum(t - off, 0)), spool)
    x = np.zeros(n)
    for loop, name, power in ((roar, "roar", thr), (turbine, "turbine", spool)):
        x += play(loop, np.interp(power, *CURVES[name + "_pitch"])) * np.interp(power, *CURVES[name + "_vol"])
    x[:start.size] += ONESHOT * start
    x[off * SR:off * SR + stop.size] += ONESHOT * stop
    return norm(x, .89)

def save(path, x):
    with wave.open(path, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((x * 32767).astype("<i2").tobytes())

if __name__ == "__main__":
    out = sys.argv[1]
    rng = np.random.default_rng(11)
    roar, tones = roar_loop(), spool_tones()
    turbine = turbine_loop(tones)
    rng = np.random.default_rng(4)
    rng.bit_generator.advance(25 * 176401)      # keeps the approved startup sound unchanged
    start, stop = startup(), shutdown(tones)
    for name, x in dict(jumo004_startup=start, jumo004_roar_loop=roar, jumo004_whine_loop=turbine,
                        jumo004_shutdown=stop, jumo004_demo=demo(roar, turbine, start, stop)).items():
        save(f"{out}/{name}.wav", x)
