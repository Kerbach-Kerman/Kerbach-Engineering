"""Side views of all tank guns for the window that chooses one, and that window's toolbar button: tank_menu.py PARTS writes PARTS/kerbach_tankmenu.png and gun_button.png.
Run it after tank_guns.py whenever a gun, a shield or the order of GUNS4 changes. Two guns across, in the order of GUNS4; plugin/guns/GunWindow.cs cuts them out."""
import sys, os, re, subprocess, tempfile
HERE = os.path.dirname(os.path.abspath(__file__)); W, H, ROWS = 512, 128, 8

def render(parts, gid, out):
    src = open(f'{HERE}/preview.py').read(); sys.argv = ['preview.py', f'{parts}/{gid}.mu', parts, out, 'gun']; space = {'__file__': f'{HERE}/preview.py', '__name__': 'preview'}
    exec(src[:src.index('SPIN = ')], space); g = space; V = g['V']; g['pose'](0, 0); S, cam, bpy = g['S'], g['cam'], g['bpy']
    vs = [ob.matrix_world@v.co for ob in g['objs'].values() for v in ob.data.vertices]; D = V((-1, 0, 0)); r = (-D).cross(V((0, 1, 0))).normalized(); u = r.cross(-D)
    a, b = [v.dot(r) for v in vs], [v.dot(u) for v in vs]; w, h = max(a)-min(a), max(b)-min(b); ppm = 2*min((W-16)/w, (H-8)/h)
    c = r*((max(a)+min(a))/2)+u*((max(b)+min(b))/2)+D*30; cam.data.type = 'ORTHO'; cam.data.clip_end = 100; cam.matrix_world = g['Matrix'].Translation(c)@g['Matrix']((r, u, D)).transposed().to_4x4()
    S.render.resolution_x, S.render.resolution_y = 2*W, 2*H; cam.data.ortho_scale = 2*W/ppm; S.render.film_transparent = True; S.cycles.samples = 24
    S.render.image_settings.file_format = 'PNG'; S.render.image_settings.color_mode = 'RGBA'; S.render.filepath = out; bpy.ops.render.render(write_still=True)

if __name__ == '__main__':
    if len(sys.argv) == 4: render(*sys.argv[1:]); sys.exit()
    from PIL import Image
    ids = re.findall(r"^ Tank\('(\w+)'", open(f'{HERE}/tank_guns.py').read(), re.M); assert len(ids) <= 2*ROWS
    parts, t = sys.argv[1], tempfile.mkdtemp(); sheet = Image.new('RGBA', (2*W, ROWS*H), (172, 180, 188, 255))                    # light, or the dark guns vanish in the window
    for i in range(0, len(ids), 4):
        for p in [subprocess.Popen([sys.executable, __file__, parts, gid, f'{t}/{gid}.png'], stdout=subprocess.DEVNULL) for gid in ids[i:i+4]]: assert p.wait() == 0
    for i, gid in enumerate(ids): sheet.alpha_composite(Image.open(f'{t}/{gid}.png').resize((W, H), Image.LANCZOS), (i % 2*W, i//2*H))
    sheet.save(f'{parts}/kerbach_tankmenu.png')
    gun = Image.open(f'{t}/pak36.png'); gun = gun.crop(gun.getbbox()); k = 36/gun.width; gun = gun.resize((36, max(1, round(gun.height*k))), Image.LANCZOS)
    button = Image.new('RGBA', (38, 38)); button.paste(gun, (1, (38-gun.height)//2)); button.save(f'{parts}/gun_button.png')
