Setup: pip install bpy numpy pillow (built with Blender 5.3.1, Python 3.13)
1. python paint_sheet.py OUT   -> shared texture sheet (once for all engines)
2. python jumo004.py OUT       -> jumo004.mu (new engine: copy this file, change the measurements)
3. python preview.py OUT/x.mu OUT x.jpg -> picture of the exported file, bare on top, cowled below
Variants: put always-visible parts in Core, uncowled parts in Bare, cowl in Cowl; the .cfg toggles them.
Surface attach is Unity +Z = Blender +Y = angle 90 (node_attach = 0,0,r, 0,0,-1, as in the stock pre-cooler).
io_object_mu is the .mu add-on by Bill Currie (taniwha), GPL.
Colours: painted panels use the 'paint' band (KSP off-white), so they follow the Main recolor. steel/alu = Second, cast = Detail.
paint_sheet.py also writes the recolor mask, metal map and KerbachEngineering_Recolor.cfg, which covers every part named kerbach_* with objects Core/Bare/Cowl.
Mod: Kerbach Engineering. OUT is GameData/KerbachEngineering/Parts; part names are kerbach_<engine>. All engines ship in one KerbachEngineering.zip.
ne20.py has arc() for curved tanks. preview.py frames any engine length.
hull(parent, name, profile or points, L): convex attachment/collision surfaces, children of Core/Bare/Cowl. List their names in the .cfg variants too. Mesh.loft() skins shapes that are not round.
White is sampled from KSP wiki pictures of the Mk1/Mk2/Mk3 fuselages: neutral with a hint of blue.
hwk509.py: first rocket (no intake; .cfg uses LiquidFuel+Oxidizer and stock rocket effects). Its K class adds sq() for square coordinates (sideways, up).
hwk509 has a third look: Keel is a separate object under root, switched off in the CowledNoKeel variant. Recolor covers Core/Bare/Cowl/Keel.
jumo_sounds.py OUT -> engine sounds (numpy only). Mod files: KerbachEngineering/Sounds/, named in the EFFECTS block of the .cfg. One AUDIO loop per effect: whine_loop (whine plus steady rush) in running_turbine is all you hear at idle, roar_loop in running_thrust joins with throttle. engineSpoolTime sets only how fast the sound follows the throttle. Loose deep noise that flutters in loudness sounds like wind on a microphone in the game; make low rumble from steady shaft tones (see rumble()).
engine_sounds.py OUT [CFG ...] -> sounds for all engines but the Jumo (built from jumo_sounds.py, keep both together), and writes the audio into the EFFECTS of each .cfg named. New jet: add an entry to JETS.
NOT IN THIS REPOSITORY: io_object_mu (third-party, GPL). Get it from https://github.com/taniwha/io_object_mu and put the io_object_mu folder next to these scripts.
derwent5.py: tilted() lays a lathe along a slanted line (combustion cans), trunk() sweeps a cast duct. Its nacelle is longer than the engine, so everything of the nacelle is in Cowl, and the .cfg moves the front node per look with NODES. preview.py frames each look by itself.
screen() in derwent5.py: wire mesh intake made of thin strips over a dark hollow, so the shared texture sheet needs no change.
j31.py: reverse-flow engine (cans parallel to the axis, burner domes at the back). wrap() is a sheet pulled tight round the cans; shape()/skin() make a cowl that goes from a squarish intake to a round tail.
NOSE in derwent5.py and j31.py: rounded cover over the accessories, part of Cowl, seen through the intake.
j33.py: straight-through cans like the Derwent, three looks. Cowl is the P-80's rear fuselage, measured off its cross-section drawing: hull_skin() with half width, height up and height down per station, closed front bulkhead, no intake. AltCowl (Alternative Cowling) is a made-up pod: nose() is the cone and inner duct wall, mouth() the box round it whose ends are the intakes, grille() the mesh (close to the lips, because mesh deep in a duct is too dark to see). preview.py adds a third row when there is an AltCowl.
Guns: gunkit.py (muzzle flash, BDArmory transforms, shared by all) and ww2_guns.py (every gun and flexible mount). check_guns.py OUT compares names and directions between .cfg and .mu of every gun in OUT, and ammo and shell names against ../Ammo/ammo_types.cfg; run it after every change. gunkit.textures(OUT) writes kerbach_flash.png and kerbach_smoke.png.
Guns point along Unity -Z with +Y up and attach from below (node_attach dir 0,-1,0), like BDArmory's own. The .cfg starts with PART:NEEDS[BDArmory]. Mesh names Core/Bare/Cowl keep the recolor file working.
preview.py FILE TEX OUT gun ... shows guns, and turrets at given yaw,pitch.
node agency.js GameData/KerbachEngineering [preview.png] (needs Playwright) -> Flags/kerbach.png (full logo), Flags/kerbach_k.png (winged K) and Agencies/: the manufacturer entry (AGENT) and logos for the part catalog. Every part needs manufacturer = Kerbach Engineering, spelled the same. Guns keep category = none plus bdacategory: BDArmory Plus gives such parts a category of its own at startup.
RacingSansOne-Regular.ttf and Michroma-Regular.ttf: lettering of the logo, SIL Open Font License (*-OFL.txt).
Ammunition boxes: ammo_data.py holds every caliber (cartridge weight, rounds, stencil, shells). python ammo_sheet.py OUT Flags/kerbach_k.png, then ammo_box.py OUT, ammo_cfg.py OUT and check_ammo.py OUT [GameData/BDArmory]; OUT is GameData/KerbachEngineering/Ammo. Boxes must stay very cheap to draw: 22 triangles, one material, one 1024 px picture shared by all, detail painted. Part names start with kerbachAmmo_ so the recolor file skips them. New caliber = one Box line (12 label slots, 5 free).
SairaStencilOne-Regular.ttf: lettering of the ammo boxes, SIL Open Font License (SairaStencilOne-OFL.txt).
ww2_guns.py OUT [id]: writes the .mu and .cfg; the .cfg is made from anm2.cfg / anm2_turret.cfg, so keep those working. New gun = one Gun line, a muzzle and a body function, and a DRAW entry. Budget: about 1,000 triangles bare, 700 as a port, 2,100 with a flexible mount; one mesh per look. BULLET nodes must not carry :NEEDS or any other Module Manager suffix: BDArmory reads them before Module Manager runs. Small faces need some texture area (dot()), or the normal map draws them black. Saved craft depend on the attach points and muzzles, so never move those of a finished gun.
derwent5.py and j31.py: cowl() builds the pod twice, round and square, as Cowl (the original shape) and AltCowl. Only displayName is kerbalized in the .cfg; internal variant names stay, so saved craft keep their look.
