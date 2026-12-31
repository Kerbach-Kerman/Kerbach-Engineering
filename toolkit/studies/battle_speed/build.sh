#!/bin/sh
# build.sh MANAGED BDARMORY OUTDIR: tests the spreading, then compiles KerbachBattle.dll against KSP's own libraries (KSP_x64_Data/Managed) and BDArmory.dll.
# Needs Mono (mcs, mono). Never put KSP's libraries or BDArmory's in the repository.
set -e
M=$1; B=$2; OUT=$3; HERE=$(dirname "$0"); T=$(mktemp -d)
mcs -out:"$T/tempo.exe" "$HERE/Tempo.cs" "$HERE/tests/TempoTests.cs"
mono "$T/tempo.exe" < /dev/null
set --; for l in mscorlib System System.Core Assembly-CSharp UnityEngine UnityEngine.CoreModule; do set -- "$@" "-r:$M/$l.dll"; done
mcs -target:library -nostdlib -noconfig -optimize+ -out:"$OUT/KerbachBattle.dll" "$@" "-r:$B" "$HERE"/*.cs
rm -r "$T"
