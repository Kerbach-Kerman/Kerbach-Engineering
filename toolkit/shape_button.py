"""Draws shape_button.png, the picture of the procedural parts' button on the editor's toolbar: a fuselage from the side with leaning cuts, white on
transparent. Usage: python shape_button.py GameData/KerbachEngineering/Shapes"""
import sys
from PIL import Image, ImageDraw
Z = 8                                   # drawn eight times too large, then made smaller for smooth edges
im = Image.new('RGBA', (64*Z, 64*Z), (255, 255, 255, 0))
d = ImageDraw.Draw(im)
def line(points, color, width): d.line([(x*Z, y*Z) for x, y in points], fill=color, width=width*Z, joint='curve')
line([(6, 26), (20, 18), (42, 18), (59, 24), (49, 44), (22, 46), (6, 34), (6, 26), (12, 22.5)], (255, 255, 255, 255), 4)
line([(25, 18), (20, 45)], (255, 255, 255, 255), 3)
line([(43, 12), (35, 51)], (255, 204, 51, 255), 3)
for x, y in ((43, 12), (35, 51)): d.rectangle([(x-4)*Z, (y-4)*Z, (x+4)*Z, (y+4)*Z], fill=(255, 204, 51, 255))
im.resize((64, 64), Image.LANCZOS).save(sys.argv[1].rstrip('/')+'/shape_button.png')
