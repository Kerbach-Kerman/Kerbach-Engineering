"""Firing sounds for the guns, built from real recordings: one seamless loop at the gun's real rate of fire, and the short
fade that plays when the trigger is released. Usage: python gun_sounds.py RIFLE SHOTGUN CANNON SOUNDSDIR   (needs numpy and ffmpeg)
RIFLE   = 1917/B_24P.wav (Springfield 1917, .30-06) and SHOTGUN = Mossberg/N_26P.wav of The Free Firearm Sound Library, CC0:
          https://opengameart.org/content/the-free-firearm-sound-library
CANNON  = 76 mm cannon by YleArkisto, CC BY 4.0, high quality preview (mp3) of https://freesound.org/people/YleArkisto/sounds/332935
          Credit is required: keep Sounds/CREDITS.txt in the mod.

Why loops: with a single-shot sound BDArmory cuts off each shot when the next one starts, and it can only start one on a
physics step (every 0.02 s), so fast guns stutter and long cannon sounds run together into one roar.
User's taste: machine guns are one rifle for every shot with its own natural fade; not synthesized, no added echo, but not cut
dry either. Bigger calibers must differ in kind, not only in pitch: the cannons are a crack plus the blast of a real cannon."""
import os, sys, subprocess, wave
import numpy as np
SR, SHOTS = 44100, 12
MACHINE_GUNS = {'browning303': (1150, 1.0, .06, 1.5), 'anm2': (800, .86, .12, 1.6), 'ho103': (900, .93, .08, 1.5), 'breda': (700, .90, .10, 1.6), 'ubt': (1000, .88, .11, 1.6),
    'vickers': (500, 1.0, .07, 1.5), 'lmg0815': (450, .95, .09, 1.5), 'lewis': (700, 1.04, .05, 1.5), 'parabellum': (700, .96, .08, 1.5), 'shkas': (1800, 1.10, .04, 1.4)}      # rounds per minute, speed (lower = bigger gun), extra bass, drive
CANNONS = {     # rounds per minute; crack: recording, speed, high pass, low pass, level; blast: speed, fade time (s), level; bolt: speed, delay (s), level; drive
    'mg151': (720, ('rifle', .95, 250, None, .9), (1.7, .045, .75), (.8, .040, .10), 1.8),
    'vya23': (600, ('rifle', .84, 200, None, .8), (1.25, .070, 1.15), (.65, .055, .14), 2.2),
    'mk108': (600, ('shotgun', .80, 120, 1800, .75), (1.45, .055, .85), (.55, .048, 0), 1.9),
    'hispano': (600, ('rifle', .91, 230, None, .9), (1.45, .058, .95), (.7, .050, .11), 2.0),
    'shvak': (780, ('rifle', 1.0, 280, None, .95), (1.85, .040, .70), (.85, .036, .10), 1.7),
    'aden': (1300, ('rifle', .82, 200, None, .85), (1.35, .036, .95), (.75, .025, .05), 2.0),       # revolver cannons: the shots run together, so short blasts and little bolt
    'm39': (1500, ('rifle', .88, 140, 3200, .70), (1.20, .040, 1.15), (.70, .020, 0), 1.5),       # User's pick of three: mostly thump, a soft crack; a brighter one was rejected
    'nr30': (900, ('rifle', .78, 170, None, .80), (1.10, .055, 1.10), (.6, .038, .08), 2.2),
    'type99': (480, ('shotgun', .95, 150, 2400, .80), (1.70, .050, .75), (.8, .060, 0), 1.7),        # weak cartridge: more thump than crack
    'm4': (150, ('rifle', .72, 150, None, .7), (1.05, .150, 1.3), (.55, .170, .12), 2.4)}      # slow shells: a thump with little crack

BIG = {     # single shots of the big cannons, one clip each. crack: high pass, level; blast: speed, fade time (s), level; body (the blast an octave lower): speed, low pass, fade time, level; length (s); drive
    'big57': ((500, .75), (.86, .20, 1.0), (.55, 160, .13, .45), 1.1, 2.2),        # 40 to 57 mm: sharp and hard
    'big75': ((350, .75), (.70, .30, 1.0), (.50, 140, .20, .45), 1.6, 2.6)}        # 75 to 102 mm: slower, a long heavy boom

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
def high(x, f): return x-low(x, f)
def norm(x): return x/np.abs(x).max()
def fade(x, t): n = int(t*SR); return x[:n]*np.linspace(1, 0, n)**1.5
def save(path, x):
    with wave.open(path, 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((np.clip(x, -1, 1)*32767).astype('<i2').tobytes())

def machine_gun(name, takes, out):
    rpm, k, bass, drive = MACHINE_GUNS[name]; rng = np.random.default_rng(5); n = round(SHOTS*60/rpm*SR); x = np.zeros(n)
    for i in range(SHOTS):                              # a little unevenness, as in a real burst
        s = takes[i % len(takes)]; at = round(i*n/SHOTS)+(int(rng.integers(-50, 51)) if i else 0); b = low(speed(s, .5), 170)
        for part, g in ((speed(s, k*rng.uniform(.99, 1.01)), rng.uniform(.92, 1)), (fade(b/np.abs(b).max(), .16), bass)): np.add.at(x, (at+np.arange(len(part))) % n, part*g)
    x = np.tanh(drive*x/np.abs(x).max()); save(f'{out}/gun_{name}_loop.wav', .95*x/np.abs(x).max())
    t = fade(speed(takes[0], k)[int(.015*SR):], .35); t = t/np.abs(t).max()*np.minimum(1, np.arange(len(t))/150); save(f'{out}/gun_{name}_end.wav', .35*t)

def ramp(x): x = x.copy(); x[:30] *= np.linspace(0, 1, 30); return x
def blasts(x, long=.75):
    """The two clean shots of the cannon recording, at 0.73 and 6.70 s."""
    out = []
    for at in (.73, 6.70): s = x[int((at-.03)*SR):int((at+long)*SR)]; a = int(np.argmax(np.abs(s) > .15*np.abs(s).max())); out.append(norm(high(ramp(s[max(0, a-40):]), 28)))
    return out
def bolt(x):
    """The clack of the shotgun's action, between its first two shots."""
    y = high(x[int(1.7*SR):int(4.4*SR)], 400); i = int(np.argmax(np.abs(y))); y = ramp(y[max(0, i-60):i+int(.05*SR)]); return norm(y*np.linspace(1, 0, len(y)))
def decay(x, t): return x*np.exp(-np.arange(len(x))/SR/t)

def cannon(name, takes, blast, clack, out):
    rpm, (source, k, hp, lp, crack), (bk, bt, bg), (ck, wait, cg), drive = CANNONS[name]; rng = np.random.default_rng(5)
    def shot(i):                                        # -> crack, blast, bolt as (sound, level, delay)
        q = rng.uniform(.99, 1.01); s = high(speed(takes[source][0], k*q), hp); s = low(s, lp) if lp else s
        if source == 'shotgun': s = decay(s, .045)      # its echo comes back after 0.3 s; slowed down it sounds like water
        b = norm(decay(speed(blast[i % 2], bk*q), bt)[:int((.4 if rpm > 300 else .7)*SR)]); b[-2000:] *= np.linspace(1, 0, 2000)
        return [(norm(s), crack*rng.uniform(.93, 1), 0), (b, bg, 0), (norm(speed(clack, ck)), cg*rng.uniform(.8, 1), int(wait*SR))]
    if rpm < 300:                                       # slow gun: one clip per shot, because releasing the trigger between shots would play the loop's fade as an extra boom
        x = np.zeros(int(.8*SR))
        for part, g, d in shot(0): part = part[:len(x)-d]; x[d:d+len(part)] += part*g
        x = np.tanh(drive*x/np.abs(x).max()); return save(f'{out}/gun_{name}_shot.wav', fade(.95*x/np.abs(x).max(), .8))
    n = round(SHOTS*60/rpm*SR); x = np.zeros(n)
    for i in range(SHOTS):
        at = round(i*n/SHOTS)+(int(rng.integers(-50, 51)) if i else 0)
        for part, g, d in shot(i): np.add.at(x, (at+d+np.arange(len(part))) % n, part*g)
    peak = np.abs(x).max(); x = np.tanh(drive*x/peak); top = np.abs(x).max(); save(f'{out}/gun_{name}_loop.wav', .95*x/top)
    t = np.zeros(int(.7*SR))
    for part, g, _ in shot(0)[:2]: part = part[:len(t)]; t[:len(part)] += part*g          # no bolt: it would stand alone after the last shot
    t = fade((np.tanh(drive*t/peak)/top*.95)[int(.02*SR):], .4); save(f'{out}/gun_{name}_end.wav', .8*t*np.minimum(1, np.arange(len(t))/150))

def big_cannon(name, takes, blast, out):
    """One shot of a big cannon: the recorded cannon slowed down, its own edge at full speed on top, and a lower copy as body."""
    (hp, crack), (k, t, g), (bk, lp, bt, bg), long, drive = BIG[name]; n = int(long*SR); x = np.zeros(n)
    for part, level in ((decay(high(blast[0], hp), .05), crack), (decay(speed(blast[0], k), t), g), (decay(low(speed(blast[1], bk), lp), bt), bg)): part = norm(part)[:n]; x[:len(part)] += part*level
    x = np.tanh(drive*norm(x)); save(f'{out}/gun_{name}_shot.wav', fade(.95*norm(x), long))

if __name__ == '__main__':
    rifle, shotgun, big = (load(p) for p in sys.argv[1:4]); out = sys.argv[4]; os.makedirs(out, exist_ok=True)
    takes = {'rifle': shots(rifle, .45), 'shotgun': shots(shotgun, .45)}
    for name in MACHINE_GUNS: machine_gun(name, takes['rifle'], out)
    for name in CANNONS: cannon(name, takes, blasts(big), bolt(shotgun), out)
    for name in BIG: big_cannon(name, takes, blasts(big, 1.1), out)
