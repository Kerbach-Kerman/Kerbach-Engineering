cd /tmp/trial
for a in "ours far" "today far" "ours close" "today close"; do set -- $a; (timeout 100 python3 render.py tail $1 out/$1_$2.png $([ $2 = close ] && echo c) >$1$2.log 2>&1 || tail -3 $1$2.log) & done; wait
python3 -c "
import sys; sys.path.insert(0,'/tmp/pk')
from PIL import Image
s=Image.new('RGB',(1600,1020))
for i,m in enumerate(('today','ours')):
  for j,f in enumerate(('far','close')): s.paste(Image.open(f'out/{m}_{f}.png').convert('RGB').resize((800,510)),(i*800,j*510))
s.save('out/all.jpg')"
