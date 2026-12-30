#!/bin/sh
# build.sh MANAGED OUTDIR: tests the conversion, then compiles KerbachFlight.dll against KSP's own libraries (KSP_x64_Data/Managed).
# Needs Mono (mcs, mono). Never put KSP's libraries in the repository.
set -e
M=$1; OUT=$2; HERE=$(dirname "$0"); T=$(mktemp -d)
mcs -codepage:utf8 -out:"$T/units.exe" "$HERE/SpeedUnits.cs" "$HERE/AltitudeUnits.cs" "$HERE/tests/UnitTests.cs"
mono "$T/units.exe" < /dev/null
set --; for l in mscorlib System System.Core Assembly-CSharp Assembly-CSharp-firstpass UnityEngine UnityEngine.CoreModule UnityEngine.UI UnityEngine.UIModule UnityEngine.TextRenderingModule; do set -- "$@" "-r:$M/$l.dll"; done
mcs -codepage:utf8 -target:library -nostdlib -noconfig -optimize+ -out:"$OUT/KerbachFlight.dll" "$@" "$HERE"/*.cs
rm -r "$T"
