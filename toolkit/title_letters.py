# title_letters.py OUT.png [2]: the letters of the window titles (Racing Sans One, 18 pixels; with 2, twice as large, for title2.png), and prints the widths for plugin/ui/WindowStyle.cs. Needs Pillow.
import os,sys
from PIL import Image,ImageDraw,ImageFont
k=int(sys.argv[2]) if len(sys.argv)>2 else 1; f=ImageFont.truetype(os.path.join(os.path.dirname(os.path.abspath(__file__)),'RacingSansOne-Regular.ttf'),18*k)
sheet=Image.new('L',(256*k,256*k)); d=ImageDraw.Draw(sheet); wide=''
for i in range(94):
    c=chr(33+i); d.text(((i%10*25+4)*k,(i//10*25+2)*k),c,font=f,fill=255); wide+=chr(65+round(f.getlength(c)))
out=Image.new('RGBA',sheet.size,(255,255,255,0)); out.putalpha(sheet); out.save(sys.argv[1]); print(wide)
