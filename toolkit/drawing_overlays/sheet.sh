# sheet.sh id : renders side front rear top seat into one 1800x1280 picture
P=/tmp/B/KE/Parts; cd /home/user/kerbach-engineering/toolkit
(python3.13 cockpit_view.py $P $1 /tmp/W/$1_a $2 side front >/tmp/W/$1_a.log 2>&1)& (python3.13 cockpit_view.py $P $1 /tmp/W/$1_b $2 rear top seat:0,-15 >/tmp/W/$1_b.log 2>&1)& wait
grep -h "Error\|assert" /tmp/W/$1_?.log
python3.13 - $1 <<'P'
import sys
from PIL import Image
n=sys.argv[1]; F=[f'/tmp/W/{n}_a0.jpg',f'/tmp/W/{n}_a1.jpg',f'/tmp/W/{n}_b0.jpg',f'/tmp/W/{n}_b2.jpg']
im=Image.new('RGB',(1800,1280))
for i,f in enumerate(F): im.paste(Image.open(f),((i%2)*900,i//2*640))
im.save(f'/tmp/W/{n}_sheet.jpg',quality=85)
P
