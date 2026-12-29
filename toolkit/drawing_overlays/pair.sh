# pair.sh cockpit engine Y Z HIDE L : side, 3/4 front, belly
P=/tmp/B/KE/Parts; cd /home/user/kerbach-engineering/toolkit; H=engine:$2:$3:$4:$5
(python3.13 cockpit_view.py $P $1 /tmp/W/$1_p $H photo:-.3,-14,.0,-.3,0,.0,80 photo:-5.6,-4.4,1.3,-.2,0,.0,45 >/tmp/W/$1_p.log 2>&1)& (python3.13 cockpit_view.py $P $1 /tmp/W/$1_q $H photo:-4.0,-4.2,-2.8,-.3,0,.0,45 photo:-3.6,0,5,-.0,0,.1,45 >/tmp/W/$1_q.log 2>&1)& wait; grep -h Error /tmp/W/$1_[pq].log
python3.13 - $1 <<'Q'
import sys
from PIL import Image
n=sys.argv[1]; F=[f'/tmp/W/{n}_{a}{i}.jpg' for a in 'pq' for i in (0,1)]
im=Image.new('RGB',(1800,1280))
for i,f in enumerate(F): im.paste(Image.open(f),((i%2)*900,i//2*640))
im.save(f'/tmp/W/{n}_pair.jpg',quality=85)
Q
