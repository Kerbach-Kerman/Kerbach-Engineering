"""Synthesise Jumo 004 sounds (mono 44.1 kHz WAV). Usage: python3 jumo_sounds.py OUTDIR
Loops are recorded at full power (pitch 1.0) and are periodic, so they repeat without a seam.
The demo plays them through DEMO_CURVES the way KSP's EFFECTS block would."""
import sys, wave
import numpy as np

SR = 44100
SHAFT = 145.0          # 8700 rpm at full power
BLADES, TURBINE = 27, 61
LOOP = 8.0             # seconds; SHAFT * LOOP is a whole number of turns
STARTER = 105.0        # average firing rate of the two-stroke starter at speed, Hz
rng = np.random.default_rng(4)

# throttle -> value, usable as volume/pitch keys in the part's .cfg
DEMO_CURVES = {
    "whine_vol": ([0, .05, 1], [0, .34, .50]), "whine_pitch": ([0, .05, 1], [.18, .38, .80]),
    "roar_vol": ([0, .05, 1], [0, .28, 1.0]), "roar_pitch": ([0, .05, 1], [.45, .60, 1.0]),
}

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

def roar_loop():
    n = int(SR * LOOP); t = np.arange(n) / SR
    low = noise(n, lambda f: bump(f, 95, 1.1) / np.sqrt(f))
    mid = noise(n, lambda f: bump(f, 420, 1.3) / np.sqrt(f))
    hiss = noise(n, lambda f: bump(f, 2200, 1.2) / np.sqrt(f))
    flutter = 1 + .22 * slow(n, 9) + .12 * slow(n, 35)          # uneven burning
    turn = 1 + .25 * np.sin(2 * np.pi * SHAFT * t) + .12 * np.sin(2 * np.pi * SHAFT / 2 * t)
    x = (low + .55 * mid * turn) * flutter + .13 * hiss * (1 + .3 * slow(n, 20))
    return norm(np.tanh(.75 * x), .85)

def whine_loop():
    n = int(SR * LOOP); t = np.arange(n) / SR
    x = np.zeros(n)
    # (multiple of shaft speed, level, wander in radians)
    for m, a, w in [(1, .30, .2), (2, .22, .2), (3, .12, .3), (9, .20, .8), (13, .10, .8),
                    (BLADES, .20, 1.6), (BLADES + 1, .10, 1.2), (2 * BLADES, .07, 1.5), (TURBINE, .06, 1.5)]:
        x += a * (1 + .18 * slow(n, 4)) * np.sin(2 * np.pi * SHAFT * m * t + w * slow(n, 3))
    x += .12 * noise(n, lambda f: bump(f, SHAFT * BLADES, .35) / np.sqrt(f))
    return norm(np.tanh(.9 * x), .8)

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

def shutdown(whine):
    n = int(SR * 9); t = np.arange(n) / SR
    spin = np.exp(-t / 3.2)
    w = play(whine, .40 * spin + .02) * np.interp(t, [0, .8, 2, 9], [0, .45, .60, 0])
    thump = noise(n, lambda f: bump(f, 60, .8) / np.sqrt(f)) * np.exp(-t / .22) * (1 - np.exp(-t / .01)) * .5
    air = noise(n, lambda f: bump(f, 500, 1.1) / np.sqrt(f)) * np.exp(-t / 1.8) * (1 - np.exp(-t / .05)) * .12
    return norm((w + thump + air) * np.interp(t, [8, 9], [1, 0]), .7)

def demo(roar, whine, start, stop):
    end, off = 50, 39
    n = SR * end; t = np.arange(n) / SR
    thr = np.interp(t, [0, 2, 6.5, 9, 18, 24, 27, 30, 33, off, off + 4], [0, 0, .05, .05, 1, 1, .4, .4, .05, .05, 0])
    c = {k: np.interp(thr, *v) for k, v in DEMO_CURVES.items()}
    c["roar_vol"] = c["roar_vol"] * np.interp(t, [0, 3, 4.5, off, off + .8], [0, 0, 1, 1, 0])
    x = play(roar, c["roar_pitch"]) * c["roar_vol"] + play(whine, c["whine_pitch"]) * c["whine_vol"]
    x[:start.size] += .6 * start
    x[off * SR:off * SR + stop.size] += .6 * stop
    return norm(x, .89)

def save(path, x):
    with wave.open(path, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((x * 32767).astype("<i2").tobytes())

if __name__ == "__main__":
    out = sys.argv[1]
    roar, whine = roar_loop(), whine_loop()
    start, stop = startup(), shutdown(whine)
    for name, x in dict(jumo004_startup=start, jumo004_roar_loop=roar, jumo004_whine_loop=whine,
                        jumo004_shutdown=stop, jumo004_demo=demo(roar, whine, start, stop)).items():
        save(f"{out}/{name}.wav", x)
