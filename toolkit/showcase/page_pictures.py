"""The front page's pictures that are NOT renders by render.sh: cut out of test run screenshots and of previews/.
Usage: python3 toolkit/showcase/page_pictures.py QA_FOLDER     QA_FOLDER holds the run-... folders of pictures from KSP (not in the repository: too large)"""
import os, sys
from PIL import Image
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))); OUT = ROOT+'/docs/showcase/'
QA = sys.argv[1].rstrip('/')+'/'; PRE = ROOT+'/previews/'


def cut(file, box, w=None, h=None):
    """A piece of a picture, and if w and h are given scaled to fill them."""
    im = Image.open(file).convert('RGB').crop(box)
    if not w: return im
    s = max(w/im.width, h/im.height); im = im.resize((round(im.width*s), round(im.height*s)), Image.LANCZOS)
    x, y = (im.width-w)//2, (im.height-h)//2; return im.crop((x, y, x+w, y+h))


def grid(cells, columns, gap=8):
    w, h = cells[0].size; rows = -(-len(cells)//columns); im = Image.new('RGB', (columns*(w+gap)-gap, rows*(h+gap)-gap), 'white')
    for i, c in enumerate(cells): im.paste(c, (i % columns*(w+gap), i//columns*(h+gap)))
    return im


def save(im, name, quality=82):
    im.save(OUT+name, quality=quality, optimize=True, progressive=True); print(name, im.size, os.path.getsize(OUT+name)//1024, 'KB')


# the windows, without KSP's hangar round them
save(cut(QA+'run-2026-12-29-evening/designer_locked.jpg', (397, 73, 982, 703)), 'designer-engine.jpg')
save(cut(QA+'run-2026-12-30-gun-designer/gun_window_real.jpg', (395, 73, 989, 711)), 'designer-gun.jpg')
save(cut(QA+'run-2026-12-31-recheck/tank_window.jpg', (395, 0, 986, 718)), 'designer-tank.jpg')
save(grid([cut(QA+f, box, 462, 268) for f, box in (
    ('spitfire_test_flight.jpg', (360, 100, 960, 426)), ('run-2026-12-29-dials/seat_a6m2_panel.jpg', (700, 300, 4420, 2160)), ('run-2026-12-31-floats/float_planing.jpg', (400, 180, 920, 482)),
    ('run-2026-12-31-recheck/tank_runway_Panther_G.jpg', (330, 130, 1000, 519)), ('run-2026-12-30-turrets/wing_turrets.jpg', (860, 20, 1580, 438)), ('run-2026-12-29-missiles/new-radars.jpg', (350, 1040, 1550, 1740)))], 3), 'in-game.jpg', 78)
save(grid([cut(PRE+'tank-surfaces.jpg', (0, 560*i, 1000, 560*i+560), 462, 259) for i in range(3)], 3), 'tanks.jpg')
save(cut(PRE+'hit-marks.jpg', (60, 1560, 1100, 2040), 780, 360), 'hit-marks.jpg')
save(cut(PRE+'camouflage_no_repeat_preview.jpg', (0, 345, 1500, 623), 1000, 185), 'camouflage.jpg')
