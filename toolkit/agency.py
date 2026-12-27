"""Writes the manufacturer entry (AGENT) and its two logos: python agency.py GameData/KerbachEngineering"""
import math, os, sys
from PIL import Image, ImageDraw, ImageFont

NAME = "Kerbach Engineering"
NAVY, WHITE, ORANGE = (24, 38, 58, 255), (236, 238, 241, 255), (240, 128, 36, 255)
FONT = "/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf"
S = 8  # drawn oversized, then scaled down for smooth edges

CFG = f"""// The manufacturer entry and logo shown under Filter by Manufacturer in the part catalog.
// name and title must match "manufacturer" in every part's .cfg. Written by agency.py.
AGENT
{{
	name = {NAME}
	title = {NAME}
	description = Builders of historic aircraft engines and guns, at real size, weight and thrust.
	logoURL = KerbachEngineering/Agencies/kerbach
	logoScaledURL = KerbachEngineering/Agencies/kerbach_scaled
}}
"""


def fan(d, x, y, r):
    """Jet engine seen from the front: orange ring, white blades, dark hub."""
    d.ellipse((x - r, y - r, x + r, y + r), fill=ORANGE)
    q = r * 0.86
    d.ellipse((x - q, y - q, x + q, y + q), fill=NAVY)
    q = r * 0.78
    for i in range(10):
        a = math.tau * i / 10
        d.polygon([(x + q * k * math.cos(a + t), y + q * k * math.sin(a + t))
                   for k, t in ((0.25, -0.1), (1, 0.22), (1, 0.58), (0.25, 0.7))], fill=WHITE)
    q = r * 0.27
    d.ellipse((x - q, y - q, x + q, y + q), fill=ORANGE)


def text(d, x, y, s, width, color=WHITE):
    """Text centred on x, y and sized to the given width."""
    f = ImageFont.truetype(FONT, 200)
    f = ImageFont.truetype(FONT, 200 * width / f.getlength(s))
    d.text((x, y), s, font=f, fill=color, anchor="mm")


def logo(w, h, draw):
    im = Image.new("RGBA", (w * S, h * S), NAVY[:3] + (0,))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle((0, 0, w * S - 1, h * S - 1), h * S * 0.14, fill=NAVY)
    draw(d, w * S, h * S)
    return im.resize((w, h), Image.LANCZOS)


def large(d, w, h):
    fan(d, w * 0.5, h * 0.37, h * 0.29)
    text(d, w * 0.5, h * 0.775, "KERBACH", w * 0.62)
    text(d, w * 0.5, h * 0.91, "ENGINEERING", w * 0.46, ORANGE)


def small(d, w, h):
    """Letters only: the catalog shows this at button size, where the fan is unreadable."""
    text(d, w * 0.5, h * 0.42, "KE", w * 0.66)
    d.rectangle((w * 0.17, h * 0.79, w * 0.83, h * 0.88), fill=ORANGE)


out = os.path.join(sys.argv[1], "Agencies")
os.makedirs(out, exist_ok=True)
logo(256, 160, large).save(os.path.join(out, "kerbach.png"))
logo(64, 40, small).save(os.path.join(out, "kerbach_scaled.png"))
with open(os.path.join(out, "Agents.cfg"), "w", newline="\n") as f:
    f.write(CFG)
