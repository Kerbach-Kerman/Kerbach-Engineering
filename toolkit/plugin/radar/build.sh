#!/bin/sh
# build.sh MANAGED OUTDIR: tests the turning, then compiles KerbachRadar.dll against KSP's own libraries (KSP_x64_Data/Managed).
# Needs Mono (mcs, mono). Never put KSP's libraries in the repository.
set -e
M=$1; OUT=$2; HERE=$(dirname "$0"); T=$(mktemp -d)
mcs -codepage:utf8 -out:"$T/sweep.exe" "$HERE/Sweep.cs" "$HERE/tests/SweepTests.cs"
mono "$T/sweep.exe" < /dev/null
set --; for l in mscorlib System System.Core Assembly-CSharp UnityEngine UnityEngine.CoreModule UnityEngine.UI; do set -- "$@" "-r:$M/$l.dll"; done
mcs -codepage:utf8 -target:library -nostdlib -noconfig -optimize+ -out:"$OUT/KerbachRadar.dll" "$@" "$HERE"/*.cs
rm -r "$T"
