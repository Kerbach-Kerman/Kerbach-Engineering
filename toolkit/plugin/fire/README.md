# An open fire, for anything that burns

Flames and smoke as moving pictures. Nothing here calls Unity or KSP: another part needs only the few lines that draw the triangles.

| File | What it is |
| --- | --- |
| OpenFire.cs | One seat of fire: how high the flames stand, how they lean in the wind, where each cloud of smoke is, which picture it shows. Hand in time, place, speed, wind, width and how strongly it burns (0 to 1) |
| FireSheet.cs | Turns that into corners of triangles for one mesh with one material, sorted from far to near |
| ../../fire_frames.py | Makes the pictures `Explosions/kerbach_fire.png` from a small simulation of hot gas: 32 of a flame in a loop, 32 of a cloud from young to old |
| tests/run.sh | Checks without a game (a few seconds); with arguments it writes one moment for a picture |

Drawn in KSP by `../shippart/ShipEffects.cs` (`Blazes`), a good example for other parts. It works from the planet's middle, so a jump of the world's origin does nothing to the smoke. KSP has no wind: smoke stays behind a ship under way and rises straight over one at rest.

Height of the flames: Heskestad's rule. Everything else by eye: GUESSES, marked in the code.

**Not run in KSP yet.** To look at there: brightness by day and by night, smoke against clouds and water, the edge where a flame meets the deck.
