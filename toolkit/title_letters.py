# title_letters.py OUT.png: the letters of the window titles (Racing Sans One, 18 pixels), and prints the widths for plugin/ui/WindowStyle.cs. Needs Pillow.
import os,sys
from PIL import Image,ImageDraw,ImageFont
f=ImageFont.truetype(os.path.join(os.path.dirname(os.path.abspath(__file__)),'RacingSansOne-Regular.ttf'),18)
sheet=Image.new('L',(256,256)); d=ImageDraw.Draw(sheet); wide=''
for i in range(94):
    c=chr(33+i); d.text((i%10*25+4,i//10*25+2),c,font=f,fill=255); wide+=chr(65+round(f.getlength(c)))
out=Image.new('RGBA',sheet.size,(255,255,255,0)); out.putalpha(sheet); out.save(sys.argv[1]); print(wide)
