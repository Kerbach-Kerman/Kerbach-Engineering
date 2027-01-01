#!/bin/sh
# build.sh MANAGED BDARMORY_DLL HARMONY_DLL OUTDIR: compiles KerbachMarks.dll (needs Mono). Never put KSP's, BDArmory's or Harmony's libraries in the repository.
set -e
M=$1; B=$2; A=$3; OUT=$4; H=$(dirname "$0")
set --; for l in mscorlib System System.Core Assembly-CSharp UnityEngine UnityEngine.CoreModule UnityEngine.PhysicsModule UnityEngine.AnimationModule UnityEngine.ParticleSystemModule UnityEngine.UI; do set -- "$@" "-r:$M/$l.dll"; done
mcs -codepage:utf8 -target:library -nostdlib -noconfig -optimize+ -out:"$OUT/KerbachMarks.dll" "$@" "-r:$B" "-r:$A" "$H"/*.cs
