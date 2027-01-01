#!/bin/sh
# check.sh WORKDIR: compares both builds in four shares at once
for i in 0 1 2 3; do timeout 100 node "$(dirname "$0")/compare.js" $1/web/bin/Release/netstandard2.0/h5 $1/net.txt $i 4 > $1/c$i.txt 2>&1 & done; wait; cat $1/c[0-3].txt | cut -c1-420
