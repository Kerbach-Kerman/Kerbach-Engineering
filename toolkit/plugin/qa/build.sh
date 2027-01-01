#!/bin/sh
# build.sh MANAGED OUTDIR: compiles KerbachQA.dll against KSP's own libraries (KSP_x64_Data/Managed). Needs Mono (mcs).
# Never put KSP's libraries in the repository, and never put KerbachQA in a release of the mod.
set -e
M=$1; OUT=$2; HERE=$(dirname "$0")
set --; for l in mscorlib System System.Core Assembly-CSharp UnityEngine UnityEngine.CoreModule UnityEngine.ImageConversionModule UnityEngine.PhysicsModule UnityEngine.VehiclesModule UnityEngine.UI; do set -- "$@" "-r:$M/$l.dll"; done
mcs -target:library -nostdlib -noconfig -optimize+ -out:"$OUT/KerbachQA.dll" "$@" "$HERE"/*.cs
