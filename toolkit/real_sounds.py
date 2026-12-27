"""Engine sounds cut from real recordings. Usage: python3 real_sounds.py RECDIR OUTDIR [CFG ...]
Writes the WAVs, and the audio into each part .cfg named. ONLY=name makes a single engine. DEMO=folder also writes a listening clip of each. Keep with jumo_sounds.py and engine_sounds.py.
RECDIR holds the high quality previews (437833.mp3 ...) of these recordings on freesound.org, CC0 and by craigsmith unless noted:
r1830: packs/24884, a C-47 on the ground, whose engines are R-1830 Twin Wasps like the Wildcat's.
sakae12: LOVEBURD's B-25 start 329617 (CC0), the C-47 above, and Fight2FlyPhoto's A6M3 Zero takeoff 161110 (CC BY-NC 3.0, not CC0: needs its credit).
db605: Fight2FlyPhoto's Bf 109 recordings 161101 and 242179 (CC BY-NC 3.0) and 142898 (CC BY 3.0), which need their credit, and 103187, a DB 605 being shut down (CC0).
nk12: no recording of a Tu-95 that may be shared was found. High power: a U.S. Navy E-2D (two turboprops with eight blades each) running up for launch,
162446 by qubodup (CC0), slowed to the NK-12's 98 blades a second; idle: a Dash 8 Q400, 476932 by mycompasstv (CC0), with the E-2D underneath.
The start and the stop are the idle winding up and down. Two slightly different copies give the slow beat of a contra-rotating pair.
r1820: craigsmith's B-17 in flight 437862 (packs/24885), the B-25 start and the C-47 above, all CC0.
bmw801: Fight2FlyPhoto's Fw 190 start 161104 and takeoff 161102 (CC BY-NC 3.0, need their credit); the C-47's stop.
r2800: trouxel's F4U Corsair, 251314 taxi and 251315 take off (CC BY-NC 3.0, need credit); Fight2FlyPhoto's P-47 start 142900 (CC BY 3.0, needs credit); the C-47's stop.
merlin: squashy555's Merlin 276597 (CC0) and mattew's Spitfire fly past 42968 (CC BY 4.0, not CC0: needs its credit).
falcon: the Merlin recording 276597 (CC0), slowed; not a Falcon.
sabre: the Merlin recording 276597 (CC0), doubled and faster; not a Sabre. Waits for approval.
vk105: the v1710's recordings (142899 and 161119 need their credit) and 276597; not a VK-105. Waits for approval.
v1710: Fight2FlyPhoto's P-40C, 142899 trying to start (CC BY 3.0) and 161119 taking off (CC BY-NC 3.0), which need their credit; idle and stop: the Merlin 276597 (CC0).
j33: packs/24886 and sounds/479490, early jets of unnamed type, not known to be a J33.
User's taste: real recordings ("sounds great"; a synthesized propeller engine was "very bad"), lightly treated, with natural fades.
whine_loop = idle (running_turbine), roar_loop = high power (running_thrust), joining in as the throttle opens."""
import os, re, sys, subprocess
import numpy as np
import jumo_sounds as J
from jumo_sounds import SR, level, norm, play
from engine_sounds import audio

# clips: recording, start, end (seconds). lift: gain over time for the quiet beginning of the start. Curves: throttle -> volume or pitch.
ENGINES = {
    "r1830": dict(clips=dict(startup=("437833", 19.8, 28.5), whine_loop=("437833", 66, 88), roar_loop=("437836", 88.3, 100.3), shutdown=("437834", 53.2, 64.5)),
                  lift=([0, .1, 1.4, 4.2], [0, 3.2, 3.2, 1]),
                  idle_vol=([0, .05, .15, .4, .7, 1], [0, 1.5, 1.3, .5, .15, 0]), idle_pitch=([0, .05, .15, .4, 1], [.9, 1, 1.12, 1.35, 1.6]),
                  power_vol=([0, .05, .15, .4, .7, 1], [0, .2, .7, 1.4, 1.8, 2.1]), power_pitch=([0, .05, .15, .4, .7, 1], [.58, .6, .68, .82, .92, 1.0])),
    # start and idle: a B-25's engine; high power: a Zero taking off, with the pitch drop of its passing taken out; stop: the C-47 again
    "sakae12": dict(clips=dict(startup=("329617", 26.4, 38.5), whine_loop=("329617", 50, 76), roar_loop=("161110", 10.3, 20.3), shutdown=("437834", 53.2, 64.5)),
                  steady=dict(roar_loop=([0, 5, 10], [110.5, 104.0, 93.0])),
                  lift=([0, 5, 10], [1, 1, 2.2]),
                  idle_vol=([0, .05, .15, .4, .7, 1], [0, 1.5, 1.3, .5, .15, 0]), idle_pitch=([0, .05, .15, .4, 1], [.8, .85, .95, 1.15, 1.4]),
                  power_vol=([0, .05, .15, .4, .7, 1], [0, .2, .7, 1.4, 1.8, 2.1]), power_pitch=([0, .05, .15, .4, .7, 1], [.58, .6, .68, .82, .92, 1.0])),
    # start and idle: Bf 109 E-3 and Bf 109 recordings; high power: the E-3's run-up (DB 601, the DB 605's older sister); stop: a real DB 605
    "db605": dict(clips=dict(startup=("161101", 8.3, 18.3), whine_loop=("242179", 62, 88), roar_loop=("142898", 61.5, 69.4), shutdown=("103187", 3.6, 7.9)),
                  lift=([0, .3, 1.5, 2.6], [0, 1, 1, 1]), even_start=-17,
                  idle_vol=([0, .05, .15, .4, .7, 1], [0, 1.5, 1.3, .5, .15, 0]), idle_pitch=([0, .05, .15, .4, 1], [.95, 1, 1.1, 1.35, 1.6]),
                  power_vol=([0, .05, .15, .4, .7, 1], [0, .2, .7, 1.4, 1.8, 2.1]), power_pitch=([0, .05, .15, .4, .7, 1], [.6, .64, .74, .92, 1.05, 1.15])),
    # speed: how much slower than recorded. pair: a second copy, this much faster, for the two propellers. under: recording mixed below the idle, its speed and gain.
    # wind: speed of the idle over time (seconds) for a start and a stop made from it
    "nk12": dict(clips=dict(whine_loop=("476932", 80, 106), roar_loop=("162446", .3, 14.6)), speed=dict(roar_loop=.67, whine_loop=.85), pair=dict(roar_loop=1.013, whine_loop=1.009),
                 under=("162446", .3, 14.6, .5, .5),
                 wind=dict(startup=([0, 1, 5, 10, 13], [.12, .2, .55, .95, 1]), shutdown=([0, 1, 5, 10, 13], [1, .9, .55, .22, .1])),
                 idle_vol=([0, .05, .15, .4, .7, 1], [0, 1.4, 1.35, .8, .4, .2]), idle_pitch=([0, .05, .15, .4, 1], [.8, .9, 1.0, 1.15, 1.25]),
                 power_vol=([0, .05, .15, .4, .7, 1], [0, .3, .8, 1.45, 1.85, 2.1]), power_pitch=([0, .05, .15, .4, .7, 1], [.72, .75, .84, .94, .98, 1.0])),
    # high power: a B-17 in flight; start and idle: a B-25's engine, also a Wright Cyclone but with 14 cylinders, slowed down for the bigger, fewer cylinders; stop: the C-47
    "r1820": dict(clips=dict(startup=("329617", 26.4, 38.5), whine_loop=("329617", 50, 76), roar_loop=("437862", 7, 34.3), shutdown=("437834", 53.2, 64.5)),
                  speed=dict(startup=.82, whine_loop=.82, shutdown=.9),
                  lift=([0, 6, 12], [1, 1, 2.2]),
                  idle_vol=([0, .05, .15, .4, .7, 1], [0, 1.5, 1.3, .5, .15, 0]), idle_pitch=([0, .05, .15, .4, 1], [.8, .85, .95, 1.15, 1.4]),
                  power_vol=([0, .05, .15, .4, .7, 1], [0, .2, .7, 1.4, 1.8, 2.1]), power_pitch=([0, .05, .15, .4, .7, 1], [.58, .6, .68, .82, .92, 1.0])),
    # a real Corsair taxiing (idle) and taking off (high power, its changing pitch evened out); start: a P-47's R-2800, mains hum taken out; stop: the C-47 again
    "r2800": dict(clips=dict(startup=("142900", 15.2, 28.5), whine_loop=("251314", 70, 89), roar_loop=("251315", 25.4, 33.2), shutdown=("437834", 53.2, 64.5)),
                  steady=dict(roar_loop=([0, 1, 2, 3, 4, 5, 6, 7.8], [132.4, 138.4, 144.2, 148.8, 150.4, 150.0, 148.8, 147.2])), hum=dict(startup=(60, 120, 180, 240, 360, 480)),
                  tone=dict(roar_loop=([0, 280, 400, 700, 1000, 20000], [0, 0, 6, 4, -10, -12])),
                  lift=([0, .3, 5, 11], [0, 1.8, 1.3, 1]),
                  idle_vol=([0, .05, .15, .4, .7, 1], [0, 1.5, 1.3, .5, .15, 0]), idle_pitch=([0, .05, .15, .4, 1], [.9, 1, 1.12, 1.35, 1.6]),
                  power_vol=([0, .05, .15, .4, .7, 1], [0, .2, .7, 1.4, 1.8, 2.1]), power_pitch=([0, .05, .15, .4, .7, 1], [.55, .57, .65, .79, .88, .95])),
    # start, idle and stop: a Spitfire's Merlin run on a stand without a propeller; high power: a Spitfire flying past
    "merlin": dict(clips=dict(startup=("276597", .3, 12.5), whine_loop=("276597", 45, 70), roar_loop=("42968", 7.5, 19), shutdown=("276597", 265.2, 272)),
                  lift=([0, 1], [1, 1]),
                  idle_vol=([0, .05, .15, .4, .7, 1], [0, 1.5, 1.3, .5, .15, 0]), idle_pitch=([0, .05, .15, .4, 1], [.75, .8, .9, 1.1, 1.35]),
                  power_vol=([0, .05, .15, .4, .7, 1], [0, .2, .7, 1.4, 1.8, 2.1]), power_pitch=([0, .05, .15, .4, .7, 1], [.66, .68, .78, .95, 1.08, 1.18])),
    # no recording of a Falcon that may be shared was found: its descendant, the Merlin on the stand (276597, CC0), slowed to the Falcon's 2,200 turns a minute and slow idle
    "falcon": dict(clips=dict(startup=("276597", .3, 12.5), whine_loop=("276597", 45, 70), roar_loop=("276597", 189.6, 197.4), shutdown=("276597", 265.2, 272)),
                  speed=dict(startup=.75, whine_loop=.62, roar_loop=.88, shutdown=.75),
                  idle_vol=([0, .05, .15, .4, .7, 1], [0, 1.5, 1.3, .5, .15, 0]), idle_pitch=([0, .05, .15, .4, 1], [.95, 1, 1.1, 1.35, 1.6]),
                  power_vol=([0, .05, .15, .4, .7, 1], [0, .2, .7, 1.4, 1.8, 2.1]), power_pitch=([0, .05, .15, .4, .7, 1], [.55, .57, .65, .8, .92, 1.0])),
    # start and high power: a real P-40's Allison, the falling pitch of its passing taken out (72 = three blades at 1,440 turns a minute); idle and stop: a Merlin, a V12 of nearly the same size
    "v1710": dict(clips=dict(startup=("142899", 37.0, 46.6), whine_loop=("276597", 45, 70), roar_loop=("161119", 12.0, 23.2), shutdown=("276597", 265.2, 272)),
                  steady=dict(roar_loop=([0, 1, 1.75, 2.5, 3.25, 4, 4.75, 5.5, 6.25, 7.75, 8.5, 9.25, 10, 11.2], [71.9, 72.8, 72.9, 72.4, 71.6, 70.2, 68.0, 66.7, 65.2, 63.6, 62.3, 61.4, 60.8, 60.3])), lift=([0, 4.5, 6, 7], [2.5, 2.5, 1, 1]),
                  idle_vol=([0, .05, .15, .4, .7, 1], [0, 1.5, 1.3, .5, .15, 0]), idle_pitch=([0, .05, .15, .4, 1], [.72, .77, .87, 1.07, 1.3]),
                  power_vol=([0, .05, .15, .4, .7, 1], [0, .2, .7, 1.4, 1.8, 2.1]), power_pitch=([0, .05, .15, .4, .7, 1], [.62, .64, .74, .9, 1.0, 1.08])),
    # no recording of a Sabre that may be shared was found: the Merlin on the stand, a second copy half a firing beat behind it for 24 cylinders, played faster for the Sabre's 3,700 turns a minute
    "sabre": dict(clips=dict(startup=("276597", .3, 12.5), whine_loop=("276597", 45, 70), roar_loop=("276597", 189.6, 197.4), shutdown=("276597", 265.2, 272)),
                  speed=dict(startup=1.12, shutdown=1.12), twin=dict(whine_loop=.0051, roar_loop=.004), lift=([0, 1], [1, 1]),
                  idle_vol=([0, .05, .15, .4, .7, 1], [0, 1.5, 1.3, .5, .15, 0]), idle_pitch=([0, .05, .15, .4, 1], [.95, 1, 1.12, 1.4, 1.75]),
                  power_vol=([0, .05, .15, .4, .7, 1], [0, .2, .7, 1.4, 1.8, 2.1]), power_pitch=([0, .05, .15, .4, .7, 1], [.8, .83, .95, 1.18, 1.35, 1.48])),
    # no recording of a VK-105 that may be shared was found: a P-40's Allison starting and taking off, as for the v1710; idle and stop: the Merlin 276597, slowed to the VK-105's 2,700 turns a minute
    "vk105": dict(clips=dict(startup=("142899", 37.0, 46.6), whine_loop=("276597", 45, 70), roar_loop=("161119", 12.0, 23.2), shutdown=("276597", 265.2, 272)),
                  speed=dict(whine_loop=.9, shutdown=.9), lift=([0, 4.5, 6, 7], [2.5, 2.5, 1, 1]),
                  steady=dict(roar_loop=([0, 1, 1.75, 2.5, 3.25, 4, 4.75, 5.5, 6.25, 7.75, 8.5, 9.25, 10, 11.2], [71.9, 72.8, 72.9, 72.4, 71.6, 70.2, 68.0, 66.7, 65.2, 63.6, 62.3, 61.4, 60.8, 60.3])),
                  idle_vol=([0, .05, .15, .4, .7, 1], [0, 1.5, 1.3, .5, .15, 0]), idle_pitch=([0, .05, .15, .4, 1], [.76, .81, .92, 1.13, 1.38]),
                  power_vol=([0, .05, .15, .4, .7, 1], [0, .2, .7, 1.4, 1.8, 2.1]), power_pitch=([0, .05, .15, .4, .7, 1], [.66, .68, .79, .96, 1.07, 1.16])),
    # a real Fw 190 starting, warming up (idle) and taking off (high power); stop: the C-47 again
    "bmw801": dict(clips=dict(startup=("161104", 5.5, 19), whine_loop=("161104", 63, 82), roar_loop=("161102", 18.6, 26.2), shutdown=("437834", 53.2, 64.5)),
                  steady=dict(roar_loop=([0, .9, 1.65, 2.4, 3.15, 3.9, 4.65, 5.4, 6.15, 6.9, 7.6], [276, 265.5, 255.7, 248, 243, 239.5, 237.8, 236.5, 232.5, 229.5, 229])),
                  lift=([0, 1], [1, 1]),
                  idle_vol=([0, .05, .15, .4, .7, 1], [0, 1.5, 1.3, .5, .15, 0]), idle_pitch=([0, .05, .15, .4, 1], [.85, .9, 1, 1.2, 1.45]),
                  power_vol=([0, .05, .15, .4, .7, 1], [0, .2, .7, 1.4, 1.8, 2.1]), power_pitch=([0, .05, .15, .4, .7, 1], [.58, .6, .68, .82, .92, 1.0])),
    "j33": dict(clips=dict(startup=("479490", 7.5, 19.7), whine_loop=("437916", 96, 109.5), roar_loop=("437917", 12, 34), shutdown=("437916", 110.3, 124)),
                lift=([0, .5, 2, 7], [0, 2.2, 2.0, 1]),
                idle_vol=([0, .05, .15, .4, .7, 1], [0, 1.4, 1.35, 1.1, .9, .75]), idle_pitch=([0, .05, .4, 1], [.75, .85, 1.05, 1.3]),
                power_vol=([0, .05, .15, .4, .7, 1], [0, .3, .5, 1.0, 1.55, 2.1]), power_pitch=([0, .05, 1], [.7, .72, 1.0]))}

def load(rec, name, a, b):
    raw = subprocess.run(["ffmpeg", "-v", "error", "-ss", str(a), "-t", str(b-a), "-i", f"{rec}/{name}.mp3", "-ac", "1", "-ar", str(SR), "-f", "s16le", "-"], capture_output=True, check=True).stdout
    x = np.frombuffer(raw, "<i2")/32768; f = np.fft.rfftfreq(x.size, 1/SR)
    return np.fft.irfft(np.fft.rfft(x)/(1+(45/np.maximum(f, 1e-3))**8), x.size)        # no rumble below the engine

def loop(x, fade=1.2, shortest=6):
    """Join the end to the start where the two match best, over a cross-fade, so that it repeats without a bump."""
    n = int(fade*SR); step = x[::4]; m = n//4; head = step[:m]; best = (-9, 0)
    for i in range(int(shortest*SR/4), step.size-m):
        if i % 2: continue
        y = step[i:i+m:3]; c = float(y@head[::3])/(np.linalg.norm(y)*np.linalg.norm(head[::3])+1e-9); best = max(best, (c, i))
    c, i = best; i *= 4; t = np.linspace(0, 1, n); a, b = 1-t, t                         # gains that keep the loudness for this match c
    g = 1/np.sqrt(a*a+b*b+2*a*b*max(0, c)); out = x[:i].copy(); out[:n] = (x[i:i+n]*a+x[:n]*b)*g
    print(f"   loop {i/SR:.2f} s, match {c:.2f}"); return out

def even(x, w=2.0):
    """Take out slow loudness drift of a loop, keep everything quicker."""
    f = np.fft.rfftfreq(x.size, 1/SR); e = np.sqrt(np.maximum(1e-9, np.fft.irfft(np.fft.rfft(x*x)*np.exp(-(f*w)**2), x.size))); return x/e

def steady(x, at, hz):
    """Undo the falling pitch of an aircraft passing by: hz = the pitch of one tone at the times at (seconds)."""
    r = np.interp(np.arange(x.size)/SR, at, hz); pos = np.concatenate(([0], np.cumsum(r)[:-1]/r.mean()))      # how far the engine has turned
    return np.interp(np.interp(np.arange(int(pos[-1])), pos, np.arange(x.size)), np.arange(x.size), x)

def unhum(x, tones):
    """Cut narrow notches at the recorder's mains hum."""
    f = np.fft.rfftfreq(x.size, 1/SR); g = np.ones(f.size)
    for t in tones: g *= 1-np.exp(-((f-t)/1.2)**2)
    return np.fft.irfft(np.fft.rfft(x)*g, x.size)

def tone(x, hz, db):
    """Equalizer: gain in dB at the given frequencies."""
    f = np.fft.rfftfreq(x.size, 1/SR); return np.fft.irfft(np.fft.rfft(x)*10**(np.interp(f, hz, db)/20), x.size)

def slower(x, k): return np.interp(np.arange(0, x.size-1, k), np.arange(x.size), x)

def make(rec, e):
    c = {k: load(rec, *v) for k, v in e["clips"].items()}
    for k, tones in e.get("hum", {}).items(): c[k] = unhum(c[k], tones)
    for k, curve in e.get("tone", {}).items(): c[k] = tone(c[k], *curve)
    for k, v in e.get("speed", {}).items(): c[k] = np.interp(np.arange(0, c[k].size-1, v), np.arange(c[k].size), c[k])      # slower and deeper
    if "under" in e:
        *cut, v, gain = e["under"]; u = slower(load(rec, *cut), v); x = c["whine_loop"]; n = min(u.size, x.size); c["whine_loop"] = x[:n]/x[:n].std()+gain*u[:n]/u.std()
    for k, v in e.get("pair", {}).items(): b = slower(c[k], v); c[k] = c[k][:b.size]+.75*b
    for k, late in e.get("twin", {}).items(): d = int(late*SR); c[k] = c[k][d:]+.7*c[k][:-d]      # a second bank of cylinders, firing this many seconds later
    for k, (at, hz) in e.get("steady", {}).items(): c[k] = steady(c[k], at, hz)
    for k in ("whine_loop", "roar_loop"): c[k] = level(even(loop(c[k])), -10.5)
    for k, (at, v) in e.get("wind", {}).items():
        t = np.arange(int(at[-1]*SR))/SR; v = np.interp(t, at, v); c[k] = play(c["whine_loop"], v)*v**1.3
    s = c["startup"]; t = np.arange(s.size)/SR                                       # the starter is far quieter than the running engine
    if "even_start" in e: s = level(s, e["even_start"])                             # tame the bangs of the first cylinders, which hide the rest
    s = s*np.interp(t, *e.get("lift", ([0], [1])))*np.interp(t, [t[-1]-3.5, t[-1]], [1, 0]); c["startup"] = norm(s, .85)
    s = c["shutdown"]; t = np.arange(s.size)/SR
    c["shutdown"] = norm(s*np.interp(t, [0, .12], [0, 1])*np.interp(t, [t[-1]-4, t[-1]], [1, 0]), .8); return c

def demo(c, e, end=58, off=46):
    n = SR*end; t = np.arange(n)/SR; up = 1; thr = np.interp(t, [0, 14, 20, 28, 31, 38, 42], [0, 0, 1, 1, .4, .4, 0])
    spool = np.interp(t, [0, up, up+4], [0, 0, .05])+.95*thr; spool = np.where(t > off, .05*np.exp(-6*np.maximum(t-off, 0)), spool); x = np.zeros(n)
    for clip, k, p in (("whine_loop", "idle", spool), ("roar_loop", "power", thr)): x += play(c[clip], np.interp(p, *e[k+"_pitch"]))*np.interp(p, *e[k+"_vol"])
    x[:c["startup"].size] += J.ONESHOT*c["startup"]; s = c["shutdown"][:n-off*SR]; x[off*SR:off*SR+s.size] += J.ONESHOT*s; return norm(x, .89)

def write_cfg(path):
    name = os.path.basename(path)[:-4].removesuffix("_four"); e = ENGINES[name]; s = open(path, newline="").read()
    new = dict(running_thrust=audio(name+"_roar_loop", e["power_vol"], e["power_pitch"], True), running_turbine=audio(name+"_whine_loop", e["idle_vol"], e["idle_pitch"], True),
               engage=audio(name+"_startup", J.ONESHOT, 1, False), disengage=audio(name+"_shutdown", J.ONESHOT, 1, False))
    for effect, block in new.items():
        s, k = re.subn(r"(?<=\t)("+effect+r"\n\t\t\{\n)(?:\t\t\tAUDIO\n\t\t\t\{\n[^}]*\}\n)?", lambda m: m[1]+block, s); assert k == 1, (path, effect)
    open(path, "w", newline="").write(s)

if __name__ == "__main__":
    for name, e in ENGINES.items():
        if os.environ.get("ONLY", name) != name: continue
        c = make(sys.argv[1], e)
        for part, x in c.items(): J.save(f"{sys.argv[2]}/{name}_{part}.wav", x)
        if os.environ.get("DEMO"): J.save(f"{os.environ['DEMO']}/{name}.wav", demo(c, e))
    for path in sys.argv[3:]: write_cfg(path)
