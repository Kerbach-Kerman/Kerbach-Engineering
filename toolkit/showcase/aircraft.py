"""The fighter made of procedural parts, for the front page: flying, on the ground, and taken apart. Usage: python aircraft.py WORK OUTDIR [flying] [ground] [parts]
WORK: the folder render.sh fills (aircraft.json)."""
import sys, json
from kit import *
import kit
work, out = sys.argv[1:3]; want = sys.argv[3:] or ['flying', 'ground', 'parts']; data = json.load(open(work+'/aircraft.json'))


def build(skin, small, prop, apart=None, gear=True):
    """apart: how far each group is moved, by the start of its name."""
    where = lambda g: move(*next((v for k, v in (apart or {}).items() if g.startswith(k)), (0, 0, 0))); groups = {}
    groups['cockpit'] = part('Parts/cockpit_spitfire', where('cockpit')@COCKPIT, skin=skin)
    groups['engine'] = part('Parts/merlin', where('engine')@move(-2.81, 0, .12)@ENGINE, 'Standard', skin=skin, prop=prop, file=fitted(work, 'merlin', 'spitfire'))
    for d in data:
        if gear or 'gear' not in d['group']: groups.setdefault(d['group'], []).append(piece(d, small, where(d['group'])))
    return groups


def ground(objects):
    """Sets it down on its three wheels, the ground at 0."""
    bpy.context.view_layer.update(); low = lambda k: min(corners([o for o in objects if o.name.startswith(k)]).tolist(), key=lambda p: p[2]); tilt = 0
    for _ in range(4):
        a, b = low('gear'), low('tail wheel'); step = math.atan2(b[2]-a[2], b[0]-a[0]); shift(objects, Matrix.Rotation(step, 4, 'Y'))
    shift(objects, move(0, 0, -low('gear')[2]))


every = lambda groups: [o for g in groups.values() for o in g]
if 'flying' in want:                    # the banner
    W, H = 1800, 640; start(W, H, 96); g = every(build('Disruptive', 'disruptive', 'blur', gear=False)); sun((-.55, -.75, 1.1), 3.6); sun((.7, -.5, -.6), .7, .8)
    shift(g, turn(14, 'X')@turn(7, 'Y')); camera(None, (-.72, -.9, .16), 85, margin=1.12, shift=(0, 0)); kit.S.camera.data.shift_x = -.17
    w, h = kit.S.render.resolution_x, kit.S.render.resolution_y; k = w/1800; sky = gradient(w, h, (24, 58, 104), (150, 178, 205), glow=26, at=(.7, .6)); im = shoot(None, sky); d = ImageDraw.Draw(im); cream = (244, 241, 234)
    d.text((84*k, 226*k), 'KERBACH', cream, lettering(int(112*k))); d.text((84*k, 326*k), 'ENGINEERING', cream, lettering(int(78*k)))
    d.text((88*k, 428*k), 'Real aircraft, built part by part,\nfor Kerbal Space Program', (214, 224, 236), lettering(int(21*k), 'Michroma-Regular'), spacing=10*k)
    save(im, out+'/banner.jpg')
if 'ground' in want:                    # the finished fighter
    start(1600, 800); g = every(build('Disruptive', 'disruptive', 'blades')); ground(g); sun((-.45, -.85, 1.3), 3); sun((.8, -.4, .2), .5, .6); floor(); camera(None, (-.8, -.75, .3), 70); shoot(out+'/fighter.jpg')
if 'parts' in want:                     # and what it is made of
    A = {'engine': (-1.5, 0, 0), 'tail wheel': (2.6, 0, -.8), 'tailplane left': (3.9, -1.1, .1), 'tailplane right': (3.9, 1.1, .1), 'elevator left': (4.6, -1.1, .1), 'elevator right': (4.6, 1.1, .1), 'tail': (1.5, 0, 0), 'fin': (3.0, 0, 1.0), 'rudder': (3.7, 0, 1.0),
         'wing left': (0, -1.5, -.35), 'wing right': (0, 1.5, -.35), 'flap left': (.75, -1.5, -.35), 'flap right': (.75, 1.5, -.35), 'aileron left': (.75, -1.5, -.35), 'aileron right': (.75, 1.5, -.35), 'gear left': (0, -1.5, -1.7), 'gear right': (0, 1.5, -1.7)}
    start(1600, 1000); g = build('Disruptive', 'bare', 'blades', A); sun((-.45, -.85, 1.3), 3); sun((.8, -.4, .2), .6, .6); floor(-4.2); cam = camera(None, (-.62, -.8, .55), 70, margin=1.14); im = shoot(None)
    from bpy_extras.object_utils import world_to_camera_view as see
    w, h = im.size; k = w/1600; d = ImageDraw.Draw(im); font = lettering(int(19*k), 'Michroma-Regular')
    for name, text, dx, dy, own in (('engine', 'Merlin 61 engine', -30, 190, 0), ('cockpit', 'Spitfire cockpit', -230, -190, 0), ('tail', 'Fuselage', 60, 130, 1), ('fin', 'Fin', -120, -40, 1), ('rudder', 'Rudder', 90, 70, 1), ('wing left', 'Wing', 40, 130, 1),
                                    ('aileron left', 'Aileron', 110, -60, 1), ('elevator left', 'Elevator', 60, 90, 1), ('gear left', 'Landing gear', -190, 40, 1)):
        P = corners(g[name]); p = see(kit.S, cam, V((P.min(0)+P.max(0))/2)); x, y = p.x*w, (1-p.y)*h; X, Y = x+dx*k, y+dy*k; b = d.textbbox((X, Y), text, font, anchor='mm'); c = (242, 185, 45) if own else (244, 241, 234)
        d.line((x, y, X, Y), c, max(1, int(2*k))); d.ellipse((x-4*k, y-4*k, x+4*k, y+4*k), c); d.rounded_rectangle((b[0]-12*k, b[1]-9*k, b[2]+12*k, b[3]+9*k), 6*k, (18, 40, 74)); d.text((X, Y), text, c, font, anchor='mm')
    save(im, out+'/fighter-parts.jpg')
