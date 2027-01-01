#!/bin/sh
# build.sh MANAGED OUTDIR: compiles KerbachBaseTrial.dll against KSP's own libraries (never put those in the repository). Needs Mono (mcs).
set -e
M=$1; OUT=$2; HERE=$(dirname "$0")
set --; for l in mscorlib System System.Core Assembly-CSharp UnityEngine UnityEngine.CoreModule UnityEngine.PhysicsModule; do set -- "$@" "-r:$M/$l.dll"; done
mcs -target:library -nostdlib -noconfig -optimize+ -out:"$OUT/KerbachBaseTrial.dll" "$@" "$HERE"/*.cs
