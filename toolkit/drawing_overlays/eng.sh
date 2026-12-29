# eng.sh engine cockpit : build, bend
P=/tmp/B/KE/Parts; cd /home/user/kerbach-engineering/toolkit; python3.13 ${3:-$1}.py $P 2>&1 | grep -i "error\|finished\|assert"; cp $1.cfg $P/; python3.13 fit_preview.py $P $1 $2 /tmp/stub $P/$1fit.mu 2>&1 | tail -1
