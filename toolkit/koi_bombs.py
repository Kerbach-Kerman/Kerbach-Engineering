"""Six bombs for Kerbals of Iron: FAB-250, FAB-1000, AN-M30, 250 lb GP, 500 lb GP and AN-M56. Usage: python koi_bombs.py OUTDIR (OUTDIR = GameData/KerbachEngineering/Bombs)
Everything is built and painted by bombs.py (see there for what the entries mean); this file only holds the bombs and their own picture, kerbach_bombs_koi.png. Room for four more.
Shapes were measured from the drawings in OP 1664 volume 2 (figure 281 and the AN-M56 section) and OP 1665 (figures 10 and 11), both on bulletpicker.com. No drawing of the two Soviet bombs was found, see their notes."""
import subprocess, sys
import bombs as B
B.SHEET = 'kerbach_bombs_koi'
GPYELLOW, GPGREEN, DARKGREEN = (196, 160, 62), (92, 134, 72), (54, 68, 50)
B.BOMBS = dict(
    fab250=dict(title='FAB-250 Bomb', short='FAB-250', kg=250, tnt=99, cd=.3, seg=16, colour=B.SOVIET, body=50, lug=(1.6, 1.4), lugs=(0,), end='tip',
        case=[(0, 1.3), (1.2, 2.9), (4, 4.6), (8, 5.5), (10.5, 5.61), (43, 5.61), (45, 5.35), (60.5, 1.4)], fin=[(46, 5.0), (49.5, 7.5), (62.56, 7.5), (62.56, 1), (59.5, 1.5)], brace=('box', 7.3, 55, 62.56),
        text=(13, 'ФАБ-250', 'KERBACH ENGINEERING', B.BLACK), nose='vane',
        source='1,589 mm long, 285 mm wide, 250 kg with 99 kg of TNT (Wikipedia, Soviet and Russian aerial bombs). Fins and the shape of nose and tail are guesses after the FAB-100 and FAB-1000: no drawing found.', tags='fab250 fab-250 250 kg soviet russian ussr il2 il4 pe2 sb2 tu2 yak9 la5',
        text_='The middle size of the Soviet Air Force\'s high explosive bombs. A Pe-2 dive bomber took two or four, and an Il-2 could lift two at a pinch.'),
    fab1000=dict(title='FAB-1000 Bomb', short='FAB-1000', kg=1042, tnt=476, cd=.3, seg=16, colour=B.SOVIET, body=103.2, lug=(2.6, 2.0), lugs=(0,), end='tip',
        case=[(0, 1.6), (2, 3.4), (7, 6.2), (14, 8.3), (22, 9.5), (28, 9.84), (74, 9.84), (88, 8.6), (103.2, 6.2), (134, 1.8)], fin=[(106, 5.7), (114, 13.2), (140.63, 13.2), (140.63, 1.6), (133, 1.9)], brace=('box', 12.6, 124, 140.63),
        strap=(-6, 6), text=(29.5, 'ФАБ-1000', 'KERBACH ENGINEERING', B.BLACK), nose='vane',
        source='Air Defence Museum, Finland: 357.2 cm long of which 95 cm is tail, 50 cm wide, tail 67 cm; 1,042 kg with 476 kg of explosive, counted as TNT. The curve of the nose is a guess.', tags='fab1000 fab-1000 1000 kg soviet russian ussr il4 db3 pe8 tu2 heavy',
        text_='A long, slim bomb for the big targets. The Il-4 hung a single one under its belly for the long flight to Berlin or Helsinki, and the Pe-8 carried four.'),
    anm30=dict(title='AN-M30 100 lb Bomb', short='AN-M30', kg=52, tnt=25.9, cd=.3, seg=12, colour=B.OLIVE, body=29, lug=(1.0, 1.0), lugs=(-7, 7), under=True, end='base',
        case=[(0, 1.5), (1.2, 2.6), (3, 3.35), (6, 4.0), (8, 4.1), (20.5, 4.1), (26.5, 2.6), (29, 2.4)], fin=[(26.3, 2.55), (29.3, 5.5), (35.6, 5.5), (36, 5.1), (36, 3.2), (30.2, 3.2), (28.4, 2.4)], brace=('box', 3.3, 30, 36),
        bands=((.9, 1, B.YELLOW), (27.6, 1, B.YELLOW), ('cg', .25, B.YELLOW)), text=(6.6, 'G.P.', '100 LB', B.BLACK), text2=('AN-M30', 'KERBACH ENGINEERING'), nose='vane',
        source='OP 1664: 36.0 in long, 8.2 in wide, tail 11.0 in; 115 lb with 57 lb of TNT. Yellow bands as painted at the time.', tags='anm30 m30 an-m30 100 lb pound american usa b17 b24 b25 dauntless catalina p40 p47',
        text_='The smallest American general purpose bomb. A light bomber or a fighter could carry a handful of them for airfields, trucks and huts.'),
    gp250=dict(title='250 lb GP Bomb', short='250 lb GP', kg=112, tnt=30.8, cd=.3, seg=16, colour=GPYELLOW, body=28, lug=(1.0, 1.1), lugs=(0,), end='tip',
        case=[(0, 1.25), (2, 2.1), (5, 3.55), (8.3, 4.4), (12, 5.0), (15.5, 5.15), (19.5, 5.1), (23.6, 4.55), (28, 3.7), (44, .5)], fin=[(34.5, 2.4), (36, 5.0), (54.2, 5.0), (54.2, 3.4), (45.5, 3.1), (44, .5)], brace=('ring', 5.1, 44.6, 54.2),
        bands=((1.4, .6, B.RED), (6.5, 1, GPGREEN)), seams=(28,), text=(9.6, '250 LB', 'G.P.', B.BLACK), text2=('T.N.T.', 'KERBACH ENGINEERING'), nose='vane',
        source='OP 1665, Marks I to III: 54.2 in long, 10.3 in wide, tail 10.2 in; 247 lb with 68 lb of TNT; yellow with a red and a light green band. Outline from the drawing of the Mark V.', tags='gp250 250 lb pound general purpose british britain raf hart hind blenheim wellington battle hurricane',
        text_='The Royal Air Force\'s bomb between the wars, still painted peacetime yellow. The steel is thick and the filling small, so it goes in deep but does not do much when it gets there.'),
    gp500=dict(title='500 lb GP Bomb', short='500 lb GP', kg=213, tnt=65.5, cd=.3, seg=16, colour=DARKGREEN, body=37.2, lug=(1.4, 1.4), lugs=(0,), end='tip',
        case=[(0, 1.65), (2.7, 2.7), (6.7, 4.55), (11, 5.65), (16, 6.3), (20.8, 6.45), (26, 6.4), (31.5, 5.9), (37.2, 5.2), (56, .6)], fin=[(46.2, 3.0), (47.8, 6.35), (70.6, 6.35), (70.6, 4.3), (57.5, 3.9), (56, .6)], brace=('ring', 6.45, 57.7, 70.6),
        bands=((1.4, .5, B.RED), (8.5, 1, GPGREEN)), seams=(37.2,), text=(12, '500 LB', 'G.P. IV', B.WHITE), text2=('T.N.T.', 'KERBACH ENGINEERING'), nose='vane',
        source='OP 1665, Mark IV with tail No. 2: 70.6 in long, 12.9 in wide, tail 12.9 in; 470 lb with 144.5 lb of TNT; dark green with a red and a light green band.', tags='gp500 500 lb pound general purpose british britain raf wellington hampden whitley blenheim halifax stirling typhoon hurricane',
        text_='What the Wellingtons and Hampdens carried to Germany in the first years of the war. Less than a third of its weight is explosive.'),
    anm56=dict(title='AN-M56 4000 lb Bomb', short='AN-M56', kg=1907, tnt=1525, cd=.35, seg=20, colour=B.OLIVE, body=94.9, lug=(3.0, 2.2), lugs=(-15, 15), end='base',
        case=[(0, 1.6), (2.3, 2.2), (8.5, 7.7), (15.8, 13.3), (23, 16), (29.5, 17), (72.7, 17), (91.6, 6.7), (92.5, 6.4), (96.8, 6.4)], fin=[(91.4, 6.8), (99.4, 23.8), (116.3, 23.8), (117.3, 22.6), (117.3, 16.2), (102.2, 16.2), (96, 6.3)], brace=('box', 16.2, 102.2, 117.3),
        bands=((3.2, 1.2, B.YELLOW), (89.5, 1.2, B.YELLOW), ('cg', .5, B.YELLOW)), seams=(51,), text=(28, 'L.C. 4000 LB', 'AN-M56', B.BLACK), text2=('TNT', 'KERBACH ENGINEERING'), nose='vane',
        source='OP 1664: 117.3 in long, 34 in wide, tail 47.6 in; 4,205 lb with 3,362 lb of TNT.', tags='anm56 m56 an-m56 4000 lb pound light case lc blockbuster american usa b17 b24 b29 p47 high capacity',
        text_='America\'s answer to the British Cookie: a case less than half an inch thick, four fifths explosive. Unlike the Cookie it has a proper tail, so it falls more or less where you point it.'))
B.CELL = {n: ((i % 2)*1024+8, (i//2)*396+8) for i, n in enumerate(B.BOMBS)}
if __name__ == '__main__':                              # the .mu add-on can only be started once per run
    out = sys.argv[1]
    if len(sys.argv) > 2: n = sys.argv[2]; top, m = B.model(n, out); B.config(n, top, m, out); p = f'{out}/bomb_{n}.cfg'; t = open(p).read().replace('toolkit/bombs.py', 'toolkit/koi_bombs.py'); open(p, 'w').write(t)
    else: B.paint(out); [subprocess.run([sys.executable, __file__, out, n], check=True) for n in B.BOMBS]
