# Engine sounds (gun sounds are in guns.md)
jumo_sounds.py OUT -> engine sounds (numpy only). Mod files: KerbachEngineering/Sounds/, named in the EFFECTS block of the .cfg. One AUDIO loop per effect: whine_loop (whine plus steady rush) in running_turbine is all you hear at idle, roar_loop in running_thrust joins with throttle. engineSpoolTime sets only how fast the sound follows the throttle. Loose deep noise that flutters in loudness sounds like wind on a microphone in the game; make low rumble from steady shaft tones (see rumble()).
engine_sounds.py OUT [CFG ...] -> sounds for all engines but the Jumo (built from jumo_sounds.py, keep both together), and writes the audio into the EFFECTS of each .cfg named. New jet: add an entry to JETS.
yj93_sounds.py OUT [yj93.cfg] -> the six WAVs, and the audio in the .cfg. Start and stop sounds are short on purpose: KSP plays them each time the afterburner is lit or cut.
real_sounds.py RECDIR OUT [CFG ...] -> engine sounds cut from real recordings (R-1830 and J33; the CC0 sources are listed at its top). Run it after engine_sounds.py, which still writes a synthesized J33. New engine = one ENGINES entry; pick steady stretches off a spectrogram. Credits go in Sounds/CREDITS.txt.
sakae12's sounds come from real_sounds.py too; its high power loop is CC BY-NC 3.0 and needs the credit in Sounds/CREDITS.txt.
real_sounds.py: steady() takes the falling pitch out of a recording of a passing aircraft.
real_sounds.py: ONLY=name makes one engine, speed= slows a clip down. The r1820 entry is approved and in the mod.
real_sounds.py has an r2800 entry (a real F4U Corsair, plus a P-47's start), approved and in the mod for both r2800.cfg and r2800_four.cfg. It can also take mains hum out of a clip (hum=) and shape its tone (tone=).
clerget_sounds.py RECDIR OUT [CFG]: sounds from a real Nieuport's rotary engine (CC0). Approved and in the mod.
real_sounds.py: speed slows a recording to the engine's own blade rate, pair adds the second propeller, wind makes a start and stop out of the idle. The NK-12's are approved and in the mod.
real_sounds.py, db605: approved and in the mod. even_start tames the bangs of the first cylinders in a start.
real_sounds.py, v1710: approved and in the mod. A line left twice by a merge, which applied lift and the fade of every start twice, was taken out.
real_sounds.py, bmw801: a real Fw 190, approved and in the mod; CC BY-NC 3.0, so its credit in Sounds/CREDITS.txt must stay.
liberty_sounds.py RECDIR OUT [CFG]: sounds from a real Merlin V12 (CC0) at the Liberty's speed. Approved and in the mod.
mercedes_sounds.py RECDIR OUT [CFG]: sounds from a real "Fokker biplane" (CC0, engine not named). Approved and in the mod.
real_sounds.py, sabre and vk105: stand-ins, approved and in the mod. twin= lays a second copy a fraction of a firing beat behind the first, which raises the note as more cylinders do.
