#!/bin/sh
# build.sh MANAGED BDARMORY_DLL HARMONY_DLL OUTDIR: tests the ship without KSP, then compiles KerbachShipTest.dll (needs Mono). Lies in toolkit/plugin/shiptest.
# KerbachShapes.dll is taken from this repository's GameData. Never put KSP's, BDArmory's or Harmony's libraries in the repository.
set -e
M=$1; B=$2; H=$3; OUT=$4; HERE=$(cd "$(dirname "$0")"; pwd); REPO=$HERE/../../..; T=$(mktemp -d)
sh "$HERE/tests/run.sh" "$REPO" "$T"
python3 "$HERE/parts.py" "$REPO" "$T/shape.json" "$HERE/GameData/KerbachShipTest"
S="$REPO/GameData/KerbachEngineering/Plugins/KerbachShapes.dll"
set --; for l in mscorlib System System.Core Assembly-CSharp UnityEngine UnityEngine.CoreModule UnityEngine.PhysicsModule UnityEngine.UI; do set -- "$@" "-r:$M/$l.dll"; done
mcs -codepage:utf8 -target:library -nostdlib -noconfig -optimize+ -out:"$OUT/KerbachShipTest.dll" "$@" "-r:$B" "-r:$H" "-r:$S" "$HERE"/*.cs
mkdir "$T/p"; cp "$M"/*.dll "$T/p"; cp "$B" "$H" "$S" "$OUT/KerbachShipTest.dll" "$T/p"; rm "$T/p/mscorlib.dll" "$T/p"/System*.dll
mcs -out:"$T/p/patch.exe" -r:"$T/p/KerbachShipTest.dll" -r:"$T/p/0Harmony.dll" -r:"$T/p/UnityEngine.CoreModule.dll" "$HERE/tests/PatchTest.cs"; mono "$T/p/patch.exe" < /dev/null 2> /dev/null
rm -r "$T"
