"""Where everything sits on the guns' own picture, kerbach_guns.png (2048 px, 1000 px per metre on the receivers).
New gun: add its VIEW and its two pictures at the END of ISLANDS, so the guns already drawn keep their places."""
SIZE = 2048
# side view of each receiver: x from, x to, bottom, top, half width (metres behind the muzzle, up, sideways)
VIEW = dict(browning303=(.590, 1.045, -.081, .064, .034), anm2=(.772, 1.378, -.066, .099, .042), mg151=(.978, 1.738, -.102, .110, .094), mk108=(.568, 1.052, -.090, .124, .100), vya23=(.820, 2.142, -.074, .144, .052),
            hispano=(1.783, 2.417, -.062, .182, .074), shvak=(1.133, 1.587, -.042, .084, .044), type99=(.678, 1.302, -.077, .080, .048), ho103=(.653, 1.230, -.078, .080, .040), breda=(.638, 1.300, -.082, .074, .058), m4=(1.448, 2.252, -.107, .048, .054),
            mg131=(.655, 1.120, -.062, .060, .040), ubt=(.690, 1.355, -.062, .072, .052))      # flexible mounts only
FINE = dict.fromkeys(('hispano', 'shvak', 'type99', 'ho103', 'breda', 'm4'), .64)      # these are painted at 640 px per metre, or they would not fit
MATS = ('steel', 'iron', 'black', 'cast', 'dark', 'paint', 'brass', 'red', 'plate', 'castplate')
# 'flange' only keeps the first shelf's spacing: the gun ports lost their bolted plate
ISLANDS = [('skin', 900, 380), ('flange', 170, 170), ('foot', 256, 256), ('can50', 240, 200), ('can303', 210, 160), ('disc', 100, 100)]
for g in ('vya23', 'mg151', 'mk108', 'anm2', 'browning303'):
    a, b, lo, hi, w = VIEW[g]; ISLANDS += [(g+'_side', round((b-a)*1000), round((hi-lo)*1000)), (g+'_top', round((b-a)*1000), round(w*2000))]
ISLANDS += [('jacket50', 590, 150), ('jacket303', 505, 120), ('t_steel', 512, 100), ('t_dark', 512, 100), ('t_cast', 512, 100), ('t_iron', 256, 100), ('belt', 180, 100)]+[(m, 64, 64) for m in MATS]
ISLANDS += [('jacket103', 280, 84)]+[(g+'_side', *(round((q-p)*1000*FINE[g]) for p, q in (VIEW[g][:2], VIEW[g][2:4]))) for g in ('hispano', 'm4')]+[('drum', 150, 150), ('jacket99', 230, 149), ('cage', 143, 150), ('spring', 134, 60)]
ISLANDS += [(g+'_side', *(round((q-p)*1000*FINE[g]) for p, q in (VIEW[g][:2], VIEW[g][2:4]))) for g in ('breda', 'type99', 'ho103', 'shvak')]
ISLANDS += [(g+'_top', round((VIEW[g][1]-VIEW[g][0])*1000*FINE[g]), round(VIEW[g][4]*2000*FINE[g])) for g in ('hispano', 'breda')]+[('jacketbreda', 282, 100)]+[(g+'_top', round((VIEW[g][1]-VIEW[g][0])*1000*FINE[g]), round(VIEW[g][4]*2000*FINE[g])) for g in ('m4', 'type99', 'shvak', 'ho103')]

SKIN = (0, .28, .36, .50, .58, .86, .92, .97, 1)        # painted port: right side, slope, top, slope, left side, slope, bottom, slope
RECT, x, y, row = {}, 8, 8, 0
for n, w, h in ISLANDS:                                 # shelves, left to right
    if x+w+8 > SIZE: x, y, row = 8, y+row+12, 0
    assert y+h+8 <= SIZE, 'the picture is full'
    RECT[n] = (x, y, w, h); x += w+12; row = max(row, h)
# the wide gap at the right of the first shelves, where the unused flange was: two guns that only come on flexible mounts
RECT.update(mg131_side=(1374, 224, 465, 122), mg131_top=(1374, 358, 465, 80), ubt_side=(1374, 450, 665, 134), ubt_top=(1374, 596, 665, 104), jacket131=(1851, 224, 182, 110), jacket131b=(1851, 346, 83, 92), olive=(1956, 352, 64, 64)); del RECT['flange']
for a in RECT:
    for b in RECT: assert a == b or any(RECT[a][i]+RECT[a][i+2]+10 <= RECT[b][i] or RECT[b][i]+RECT[b][i+2]+10 <= RECT[a][i] for i in (0, 1)), (a, b)
FREE = SIZE-(y+row+12)                                  # rows of pixels left for more guns
