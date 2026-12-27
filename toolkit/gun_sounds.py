"""Firing sounds for the guns, built from a real rifle recording: one seamless loop at the gun's real rate of fire, and the short
fade that plays when the trigger is released. Usage: python gun_sounds.py RECORDING.wav SOUNDSDIR   (needs numpy and ffmpeg)
RECORDING = 1917/B_24P.wav (Springfield 1917, .30-06, near) of The Free Firearm Sound Library, CC0: https://opengameart.org/content/the-free-firearm-sound-library

Why loops: with a single-shot sound BDArmory cuts off each shot when the next one starts, and it can only start one on a
physics step (every 0.02 s), so fast guns stutter and long cannon sounds run together into one roar.
User's taste: one rifle for every shot with its own natural fade. Not synthesized, no added echo, but not cut dry either."""
import os, sys, subprocess, wave
import numpy as np
SR, SHOTS = 44100, 12
SOUNDS = {'browning303': (1150, 1.0, .06, 1.5), 'anm2': (800, .86, .12, 1.6), 'mg151': (720, .77, .16, 1.8), 'vya23': (600, .70, .20, 1.9), 'mk108': (600, .60, .28, 2.0)}      # rounds per minute, speed (lower = bigger gun), extra bass, drive

def load(path): return np.frombuffer(subprocess.run(['ffmpeg', '-v', 'error', '-i', path, '-ac', '1', '-ar', str(SR), '-f', 's16le', '-'], capture_output=True, check=True).stdout, '<i2')/32768
def shots(x, long):
    """The separate shots of a recording, each from just before its crack."""
    w = 220; e = np.abs(x[:len(x)//w*w]).reshape(-1, w).max(1); out, last = [], -10**9
    for i in np.flatnonzero(e > .45*e.max()):
        if i*w-last > .6*SR:
            last = i*w; a = max(0, last+int(np.argmax(np.abs(x[last:last+w]) > .25*e.max()))-40); s = x[a:a+int(long*SR)].copy()
            if len(s) == int(long*SR): s[:30] *= np.linspace(0, 1, 30); s[-2000:] *= np.linspace(1, 0, 2000); out.append(s/np.abs(s).max())
    return out
def speed(x, k): return np.interp(np.arange(0, len(x)-1, k), np.arange(len(x)), x)
def low(x, f): q = np.fft.rfftfreq(len(x), 1/SR); return np.fft.irfft(np.fft.rfft(x)/(1+(q/f)**4), len(x))
def fade(x, t): n = int(t*SR); return x[:n]*np.linspace(1, 0, n)**1.5
def save(path, x):
    with wave.open(path, 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((np.clip(x, -1, 1)*32767).astype('<i2').tobytes())

def gun(name, takes, out):
    rpm, k, bass, drive = SOUNDS[name]; rng = np.random.default_rng(5); n = round(SHOTS*60/rpm*SR); x = np.zeros(n)
    for i in range(SHOTS):                              # a little unevenness, as in a real burst
        s = takes[i % len(takes)]; at = round(i*n/SHOTS)+(int(rng.integers(-50, 51)) if i else 0); b = low(speed(s, .5), 170)
        for part, g in ((speed(s, k*rng.uniform(.99, 1.01)), rng.uniform(.92, 1)), (fade(b/np.abs(b).max(), .16), bass)): np.add.at(x, (at+np.arange(len(part))) % n, part*g)
    x = np.tanh(drive*x/np.abs(x).max()); save(f'{out}/gun_{name}_loop.wav', .95*x/np.abs(x).max())
    t = fade(speed(takes[0], k)[int(.015*SR):], .35); t = t/np.abs(t).max()*np.minimum(1, np.arange(len(t))/150); save(f'{out}/gun_{name}_end.wav', .35*t)

if __name__ == '__main__':
    os.makedirs(sys.argv[2], exist_ok=True); t = shots(load(sys.argv[1]), .45); [gun(n, t, sys.argv[2]) for n in SOUNDS]
