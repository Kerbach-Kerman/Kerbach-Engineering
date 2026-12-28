"""Two small bombs of the First World War: the British 20 lb Cooper and the German P.u.W. 12.5 kg. Usage: python ww1_bombs.py OUTDIR (OUTDIR = GameData/KerbachEngineering/Bombs)
Everything is built and painted by bombs.py (see there for what the entries mean); this file only holds the two bombs and their own small picture, kerbach_bombs_ww1.png, because the first sheet is full. Room for two."""
import subprocess, sys
import bombs as B
B.S, B.SHEET = 1024, 'kerbach_bombs_ww1'
CREAM, SKY = (196, 184, 150), (134, 164, 178)
B.BOMBS = dict(
    cooper=dict(blast='KerbachEngineering/Explosions/blast_small', title='Cooper 20 lb Bomb', short='Cooper 20 lb', kg=10.9, tnt=1.8, cd=.3, seg=12, colour=CREAM, body=11, lug=(.6, .6), lugs=(0,), end='tip',
        case=[(0, 1.5), (1.4, 1.75), (1.9, 2.4), (2.9, 2.56), (6.3, 2.3), (11, 1.35), (14.8, .95), (22.4, .3)], fin=[(14.9, .9), (14.9, 3.1), (15.5, 3.68), (22.2, 3.68), (22.2, .3)], brace=None,
        bands=((4.2, .4, B.RED), (8.2, .4, (52, 104, 60))), seams=(11,), text=(4.7, '20 LB', 'KERBACH ENGINEERING', B.BLACK), nose='vane',
        source='Air Ministry leaflet H.63 no. 10, 1918 (bulletpicker.com): 24.4 in long, 5.12 in wide, fins in a square of 5.2 in; 24 lb with 4 lb of Amatol 80/20, counted as TNT. Its colour is a guess, the red and green rings are from the drawing.', tags='cooper 20 lb pound british britain raf rfc sopwith camel se5a dh4',
        text_='The little bomb of the Royal Flying Corps. A Camel carried four of them under its belly for attacks on trenches and airfields.'),
    puw12=dict(title='P.u.W. 12.5 kg Bomb', short='P.u.W. 12.5 kg', kg=12.5, tnt=1.2, cd=.2, seg=12, colour=SKY, body=17, lug=(.6, .6), lugs=(0,), end='tip',
        case=[(0, .12), (1.2, .62), (3.0, 1.2), (5.2, 1.65), (7.2, 1.77), (10, 1.72), (14, 1.42), (18, 1.05), (29.5, .2)], fin=[(20.5, .85), (22.6, 1.95), (29.0, 1.95), (29.0, .25)], brace=None,
        seams=(7,), text=(8.8, 'P.u.W.', '12,5 KG', B.BLACK), nose=None, twist=35, bands=((.6, 1.2, (176, 140, 62)),),
        source='emmasplanes.com/polish-bombs: 75 cm long, 9 cm wide, 1.2 kg of explosive, light blue with a brass fuze; shape from its drawings.', tags='puw 12.5 kg german germany gotha halberstadt hannover cl',
        text_='One of the first bombs shaped to slip through the air. Its slanted fins made it spin as it fell, and the spinning armed the fuze.'))
B.CELL = {n: (8, i*396+8) for i, n in enumerate(B.BOMBS)}
B.SWATCH_ = {n: (10+60*i, 900, 40, 40) for i, n in enumerate(B.SWATCH_)}
if __name__ == '__main__':                              # the .mu add-on can only be started once per run
    out = sys.argv[1]
    if len(sys.argv) > 2: n = sys.argv[2]; top, m = B.model(n, out); B.config(n, top, m, out); p = f'{out}/bomb_{n}.cfg'; t = open(p).read().replace('toolkit/bombs.py', 'toolkit/ww1_bombs.py').replace(' ww2 kerbach', ' ww1 wwi kerbach'); assert 'ww1 wwi' in t; open(p, 'w').write(t)
    else: B.paint(out); [subprocess.run([sys.executable, __file__, out, n], check=True) for n in B.BOMBS]
