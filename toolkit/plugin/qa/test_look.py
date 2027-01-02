"""python3 toolkit/plugin/qa/test_look.py: does look.py find what it should, and stay quiet otherwise?"""
import os, subprocess, sys, tempfile
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))


def sheet(path, tall=False, quality=80):
    im = Image.new("RGB", (1600, 500), (96, 120, 150))
    d = ImageDraw.Draw(im)
    for x in (0, 800):
        d.rectangle((x + 200, 200, x + 600, 300), fill=(220, 220, 220))
    if tall:
        d.rectangle((1180, 80, 1220, 420), fill=(60, 60, 60))
    im.save(path, quality=quality)


def look(*args):
    return subprocess.run([sys.executable, os.path.join(HERE, "look.py"), *args], capture_output=True, text=True, check=True).stdout


with tempfile.TemporaryDirectory() as t:
    run, good, out = (os.path.join(t, n) for n in ("run", "good", "out"))
    os.mkdir(run)
    for n in ("same.jpg", "turned.jpg"):
        sheet(os.path.join(run, n))
    assert "turned.jpg (new) | 3 view 1; 4 view 2" in look(run, "--good", good, "--out", out)
    look(run, "--good", good, "--keep")
    sheet(os.path.join(run, "same.jpg"), quality=70)         # other JPEG noise only
    sheet(os.path.join(run, "turned.jpg"), tall=True)
    window = Image.new("RGB", (1280, 720), (90, 90, 90))
    window.paste((0, 0, 0), (200, 200, 500, 400))
    window.save(os.path.join(run, "window.png"))
    text = look(run, "--good", good, "--out", out)
    assert "no need to look: same.jpg" in text, text
    assert "turned.jpg | 1 view 2: changed" in text, text
    assert "window.png (new) | 2: BLACK AREA" in text, text
    assert os.path.exists(os.path.join(out, "look_1.jpg"))
print("look.py: all right")
