#!/bin/sh
# build.sh MANAGED BDARMORY_DLL HARMONY_DLL OUTDIR: tests the ship without KSP, then compiles KerbachShipTest.dll (needs Mono). Lies in toolkit/plugin/shiptest.
# KerbachWater.dll is taken from OUTDIR, where ../shapes/build.sh or ../water/build.sh put it. Never put KSP's, BDArmory's or Harmony's libraries in the repository.
set -e
M=$1; B=$2; H=$3; OUT=$4; HERE=$(cd "$(dirname "$0")"; pwd); REPO=$HERE/../../..; T=$(mktemp -d)
sh "$HERE/tests/run.sh" "$REPO" "$T"
python3 "$HERE/parts.py" "$REPO" "$T/shape.json" "$HERE/GameData/KerbachShipTest"
python3 "$HERE/parts.py" "$REPO" "$T/shape330.json" "$HERE/GameData/KerbachShipTest" 330
for n in essex wide; do python3 "$HERE/parts.py" "$REPO" "$T/shape$n.json" "$HERE/GameData/KerbachShipTest" $n; done
set --; for l in mscorlib System System.Core Assembly-CSharp UnityEngine UnityEngine.CoreModule UnityEngine.PhysicsModule UnityEngine.UI; do set -- "$@" "-r:$M/$l.dll"; done
mcs -codepage:utf8 -target:library -nostdlib -noconfig -optimize+ -out:"$OUT/KerbachShipTest.dll" "$@" "-r:$B" "-r:$H" "-r:$OUT/KerbachWater.dll" "$HERE"/*.cs
rm -r "$T"
