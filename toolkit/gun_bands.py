"""Where everything sits on the guns' own picture, kerbach_guns.png (2048 px, 1000 px per metre on the receivers).
New gun: add its VIEW and its two pictures at the END of ISLANDS, so the guns already drawn keep their places."""
SIZE = 2048
# side view of each receiver: x from, x to, bottom, top, half width (metres behind the muzzle, up, sideways)
VIEW = dict(browning303=(.590, 1.045, -.081, .064, .034), anm2=(.772, 1.378, -.066, .099, .042), mg151=(.978, 1.738, -.102, .110, .094), mk108=(.568, 1.052, -.090, .124, .100), vya23=(.820, 2.142, -.074, .144, .052))
MATS = ('steel', 'iron', 'black', 'cast', 'dark', 'paint', 'brass', 'red', 'plate', 'castplate')
ISLANDS = [('skin', 900, 380), ('flange', 170, 170), ('foot', 256, 256), ('can50', 240, 200), ('can303', 210, 160), ('disc', 100, 100)]
for g in ('vya23', 'mg151', 'mk108', 'anm2', 'browning303'):
    a, b, lo, hi, w = VIEW[g]; ISLANDS += [(g+'_side', round((b-a)*1000), round((hi-lo)*1000)), (g+'_top', round((b-a)*1000), round(w*2000))]
ISLANDS += [('jacket50', 590, 150), ('jacket303', 505, 120), ('t_steel', 512, 100), ('t_dark', 512, 100), ('t_cast', 512, 100), ('t_iron', 256, 100), ('belt', 180, 100)]+[(m, 64, 64) for m in MATS]

SKIN = (0, .28, .36, .50, .58, .86, .92, .97, 1)        # painted port: right side, slope, top, slope, left side, slope, bottom, slope
RECT, x, y, row = {}, 8, 8, 0
for n, w, h in ISLANDS:                                 # shelves, left to right
    if x+w+8 > SIZE: x, y, row = 8, y+row+12, 0
    assert y+h+8 <= SIZE, 'the picture is full'
    RECT[n] = (x, y, w, h); x += w+12; row = max(row, h)
FREE = SIZE-(y+row+12)                                  # rows of pixels left for more guns
