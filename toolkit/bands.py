"""Layout of the shared texture sheet (pixel rows, top to bottom)."""
SIZE = 2048
BANDS = dict(paint=(0, 512), steel=(512, 896), heat=(896, 1280), cast=(1280, 1536), alu=(1536, 1728),
             blade=(1728, 1856), dark=(1856, 1920), swatch=(1920, 2048))
SWATCH = dict(copper=((150, 96, 62), .5), black=((40, 40, 42), .2), orange=((196, 104, 40), .25), red=((140, 46, 38), .25),
              brass=((168, 142, 84), .5), iron=((104, 106, 108), .4), white=((196, 197, 199), .2), blue=((74, 92, 112), .25))
