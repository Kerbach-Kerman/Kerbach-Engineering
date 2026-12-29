P=/tmp/B/KE/Parts; cd /home/user/kerbach-engineering/toolkit; python3.13 cockpits.py $P $1 2>&1 | grep -i "error\|triangles\|assert\|line " | tail -5; python3.13 cockpit_sheet.py $P ${2:-7} 2>&1 | grep -i error
bash /tmp/w/sheet.sh $1
