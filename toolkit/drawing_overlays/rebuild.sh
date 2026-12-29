rm -rf /tmp/C; mkdir -p /tmp/C/KE/Parts; cd /home/user/kerbach-engineering/toolkit
ids=$(python3.13 -c "
import cockpits as c; print(' '.join(c.PARTS))" 2>/dev/null|tail -1); echo $ids
echo $ids | tr ' ' '\n' | xargs -P4 -I{} sh -c 'python3.13 cockpits.py /tmp/C/KE/Parts {} >/tmp/C/{}.log 2>&1 || echo FAIL {}'
cd /tmp/C/KE/Parts; for f in cockpit_*.mu cockpit_*.cfg; do cmp -s $f /home/user/kerbach-engineering/GameData/KerbachEngineering/Parts/$f || echo differs $f; done
