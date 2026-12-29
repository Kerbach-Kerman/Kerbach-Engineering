#!/bin/sh
# build.sh MANAGED BDARMORY_DLL OUTDIR: compiles KerbachGunTest.dll (needs Mono). Never put KSP's or BDArmory's libraries in the repository.
set -e
M=$1; B=$2; OUT=$3; HERE=$(dirname "$0")
set --; for l in mscorlib System System.Core Assembly-CSharp UnityEngine UnityEngine.CoreModule UnityEngine.UI; do set -- "$@" "-r:$M/$l.dll"; done
mcs -target:library -nostdlib -noconfig -optimize+ -out:"$OUT/KerbachGunTest.dll" "$@" "-r:$B" "$HERE"/*.cs
