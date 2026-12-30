#!/bin/sh
# build.sh MANAGED BDARMORY_DLL HARMONY_DLL OUTDIR: tests the track and the names in BDArmory, then compiles KerbachTankTest.dll (needs Mono).
# Never put KSP's, BDArmory's or Harmony's libraries in the repository.
set -e
M=$1; B=$2; H=$3; OUT=$4; HERE=$(dirname "$0"); T=$(mktemp -d)
cp "$M"/*.dll "$T"; cp "$B" "$H" "$T"; rm "$T/mscorlib.dll" "$T"/System*.dll                 # all of KSP's, so that Harmony can read BDArmory's methods
mcs -optimize+ -out:"$T/track.exe" -r:"$T/UnityEngine.CoreModule.dll" "$HERE/TrackDrive.cs" "$HERE/tests/TrackTests.cs"; mono "$T/track.exe" < /dev/null
set --; for l in mscorlib System System.Core Assembly-CSharp UnityEngine UnityEngine.CoreModule UnityEngine.PhysicsModule UnityEngine.UI; do set -- "$@" "-r:$M/$l.dll"; done
mcs -target:library -nostdlib -noconfig -optimize+ -out:"$OUT/KerbachTankTest.dll" "$@" "-r:$B" "-r:$H" "$HERE"/*.cs
cp "$OUT/KerbachTankTest.dll" "$T"
mcs -out:"$T/patch.exe" -r:"$T/UnityEngine.CoreModule.dll" -r:"$T/KerbachTankTest.dll" -r:"$T/0Harmony.dll" -r:"$T/Assembly-CSharp.dll" -r:"$T/BDArmory.dll" "$HERE/tests/PatchTests.cs"; mono "$T/patch.exe" < /dev/null 2> /dev/null
for i in 0 1 2 3; do mono "$T/patch.exe" $i < /dev/null 2> /dev/null || true; done | grep "^ok\|^WRONG" | tee "$T/wraps"; [ "$(grep -c "^ok" "$T/wraps")" = 4 ]; rm -r "$T"
