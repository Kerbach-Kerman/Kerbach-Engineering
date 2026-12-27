"""Sounds for piston engines with a propeller. Usage: python3 piston_sounds.py OUTDIR [CFG ...]
Writes the WAVs, and the audio into each part .cfg named. Built from jumo_sounds.py and engine_sounds.py: keep all three together.
Loops are recorded at full power (pitch 1). whine_loop = the engine's exhaust, heard from idle up (running_turbine);
roar_loop = propeller and hard exhaust (running_thrust). Both use the same pitch curve, so they stay in tune."""
import os, re, sys, zlib
import numpy as np
import jumo_sounds as J
from jumo_sounds import SR, LOOP, bump, noise, slow, rush, level, norm, play
from engine_sounds import audio

# rpm at full power, cylinders, propeller blades, gear = propeller turns per engine turn
ENGINES = {"r1830": dict(rpm=2700, cylinders=14, blades=3, gear=2/3)}
PITCH = ([0, .05, .15, .4, .7, 1], [.27, .30, .48, .75, .90, 1.0])
CURVES = {"eng_vol": ([0, .05, 1], [0, 1.5, 1.3]), "prop_vol": ([0, .05, 1], [0, .25, 2.1])}

def pulses(at, size, n, wrap):
    """Exhaust pops at the given times (seconds), each with its own strength, through a short pipe."""
    x = np.zeros(n); i = (np.asarray(at)*SR).astype(int); ok = np.ones(i.size, bool) if wrap else i < n
    np.add.at(x, i[ok] % n, np.asarray(size)[ok])
    f = np.maximum(np.fft.rfftfreq(n, 1/SR), 1e-3)
    pipe = (.55*bump(f, 95, .8)+1.0*bump(f, 210, .7)+.75*bump(f, 520, .7)+.4*bump(f, 1300, .8))
    return np.fft.irfft(np.fft.rfft(x)*pipe*np.exp(-2j*np.pi*f*.002), n)

def firing(e, seconds, speed, rng, rough=.16):
    """Times and strengths of every firing. speed(t) = fraction of full rpm. Each cylinder has its own strength and slight offset."""
    N = e["cylinders"]; own = rng.normal(1, .16, N); off = rng.normal(0, .07, N); t, k, T, A = 0., 0, [], []
    while t < seconds:
        step = 120/e["rpm"]/N/max(.02, speed(t)); T.append(max(0, t+off[k % N]*step)); A.append(own[k % N]*max(.1, rng.normal(1, rough))); t += step; k += 1
    return np.array(T), np.array(A)

def loops(e, rng):
    n = int(SR*LOOP); t = np.arange(n)/SR; J.rng = rng
    T, A = firing(e, LOOP-1e-6, lambda _: 1, rng); assert abs(LOOP*e["rpm"]/120 % 1) < 1e-9
    ex = pulses(T, A, n, True); ex /= ex.std(); crank = e["rpm"]/60
    gears = sum(a*np.sin(2*np.pi*crank*m*t+w*slow(n, 3)) for m, a, w in [(1, .10, .2), (2, .14, .3), (9, .05, .8), (16, .04, 1.2)])
    clatter = rush(n, [(1500, .9, 1), (3400, .8, .5)], 500)*(1+.35*np.sin(2*np.pi*crank/2*7*t+.6*slow(n, 5)))
    eng = level(ex+.5*gears+.13*clatter, -8.5)
    bp = crank*e["gear"]*e["blades"]; assert bp*LOOP % 1 < 1e-9
    prop = sum(a*(1+.10*slow(n, 4))*np.sin(2*np.pi*bp*m*t+p+.35*m**.5*slow(n, 3)) for m, a, p in [(1, .55, 0), (2, .75, .8), (3, .55, 1.9), (4, .38, 3.1), (5, .26, 4.0), (6, .17, .5), (7, .11, 2.2)])
    chop = rush(n, [(420, 1.0, 1), (1250, 1.0, .6)], 160)*(1+.45*np.sin(2*np.pi*bp*t+1))
    return eng, level(.95*prop+.55*ex+.42*chop, -8.5)

def startup(e, rng):
    """Starter winds up and engages, a few cylinders cough, then it catches and settles to idle."""
    s = 6.5; n = int(SR*s); t = np.arange(n)/SR; J.rng = rng
    wind = np.interp(t, [0, 1.5, 1.7, 2.6, 3.2], [.15, 1, .55, .6, .6]); turn = 2*np.pi*np.cumsum(230*wind)/SR+.4*slow(n, 20)
    whir = (sum(a*np.sin(m*turn+w*slow(n, 25)) for m, a, w in [(1, .4, .2), (2, .5, .4), (3, .3, .6), (7, .12, 1)])+.6*rush(n, [(900, 1, 1), (2300, .9, .5)], 250))*np.interp(t, [0, .1, 1.5, 1.7, 2.6, 3.0], [0, .10, .20, .16, .12, 0])
    T, A = firing(e, s, lambda q: np.interp(q, [0, 1.6, 2.4, 3.0, 3.8, 5], [.03, .045, .06, .14, .34, .27]), rng, .3)
    hit = np.interp(T, [1.7, 1.75, 2.4, 3.0, 3.4], [0, .16, .4, .8, 1]); A = A*(rng.random(T.size) < hit)*np.interp(T, [1.7, 3, 3.6, 5], [1.5, 1.3, 1.1, .8])
    x = pulses(T, A, n, False); x /= np.abs(x).max(); puff = rush(n, [(300, 1.1, 1), (900, 1, .4)], 110)*np.interp(t, [0, 1.75, 1.8, 3.2, 4.5], [0, 0, .10, .13, 0])
    return norm(np.tanh(1.5*(whir+x+puff))*np.interp(t, [5.3, 6.5], [1, 0]), .8)

def shutdown(e, rng):
    """Ignition off: the last firings die, the propeller turns over on compression and stops with a clunk."""
    s = 4.5; n = int(SR*s); t = np.arange(n)/SR; J.rng = rng
    T, A = firing(e, 3.4, lambda q: np.interp(q, [0, 1.2, 2.6, 3.4], [.28, .17, .07, .025]), rng, .3)
    x = pulses(T, A*np.interp(T, [0, .25, .7, 3.4], [1, .8, .28, .16]), n, False); x /= np.abs(x).max()
    tick = rush(n, [(1400, .8, 1), (3000, .8, .4)], 500)*np.interp(t, [0, .5, 3, 3.5], [.06, .05, .02, 0]); q = np.maximum(t-3.45, 0)
    clunk = noise(n, lambda f: bump(f, 240, .9)/np.sqrt(f))*(t > 3.45)*(1-np.exp(-q/.003))*np.exp(-q/.05)*.14
    return norm((x+tick+clunk)*np.interp(t, [0, .04, 4, 4.5], [0, 1, 1, 0]), .65)

def make(name):
    e = ENGINES[name]; g = lambda k: np.random.default_rng(zlib.crc32((name+k).encode())); eng, prop = loops(e, g("loop"))
    return dict(startup=startup(e, g("start")), whine_loop=eng, roar_loop=prop, shutdown=shutdown(e, g("stop")))

def demo(c, end=46, off=38):
    n = SR*end; t = np.arange(n)/SR; thr = np.interp(t, [0, 9, 15, 22, 25, 30, 34], [0, 0, 1, 1, .4, .4, 0])
    spool = np.interp(t, [0, 2.8, 4.5], [0, 0, .05])+.95*thr; spool = np.where(t > off, .05*np.exp(-6*np.maximum(t-off, 0)), spool); x = np.zeros(n)
    for clip, vol, p in (("whine_loop", "eng_vol", spool), ("roar_loop", "prop_vol", thr)): x += play(c[clip], np.interp(p, *PITCH))*np.interp(p, *CURVES[vol])
    x[:c["startup"].size] += J.ONESHOT*c["startup"]; x[off*SR:off*SR+c["shutdown"].size] += J.ONESHOT*c["shutdown"]; return norm(x, .89)

def write_cfg(path):
    name = os.path.basename(path)[:-4]; s = open(path, newline="").read()
    new = dict(running_thrust=audio(name+"_roar_loop", CURVES["prop_vol"], PITCH, True), running_turbine=audio(name+"_whine_loop", CURVES["eng_vol"], PITCH, True),
               engage=audio(name+"_startup", J.ONESHOT, 1, False), disengage=audio(name+"_shutdown", J.ONESHOT, 1, False))
    for effect, block in new.items():
        s, k = re.subn(r"(?<=\t)("+effect+r"\n\t\t\{\n)(?:\t\t\tAUDIO\n\t\t\t\{\n[^}]*\}\n)?", lambda m: m[1]+block, s); assert k == 1, (path, effect)
    open(path, "w", newline="").write(s)

if __name__ == "__main__":
    for name in ENGINES:
        c = make(name)
        for part, x in c.items(): J.save(f"{sys.argv[1]}/{name}_{part}.wav", x)
        if os.environ.get("DEMO"): J.save(os.environ["DEMO"], demo(c))
    for path in sys.argv[2:]: write_cfg(path)
