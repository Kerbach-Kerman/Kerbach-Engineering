#!/bin/sh
# build.sh MANAGED OUTDIR: tests the water without KSP, then compiles KerbachWater.dll against KSP's own libraries (KSP_x64_Data/Managed). Needs Mono (mcs, mono).
# Build it before KerbachShapes.dll and everything else that swims: their build.sh take it from OUTDIR or from this repository's GameData. Never put KSP's libraries in the repository.
set -e
M=$1; OUT=$2; HERE=$(dirname "$0")
sh "$HERE/tests/run.sh" "$M"
set --; for l in mscorlib System System.Core Assembly-CSharp UnityEngine UnityEngine.CoreModule UnityEngine.PhysicsModule UnityEngine.UI; do set -- "$@" "-r:$M/$l.dll"; done
mcs -codepage:utf8 -target:library -nostdlib -noconfig -optimize+ -out:"$OUT/KerbachWater.dll" "$@" "$HERE"/*.cs
