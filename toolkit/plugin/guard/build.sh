#!/bin/sh
# build.sh MANAGED OUTDIR: tests the number check, then compiles KerbachGuard.dll against KSP's own libraries (KSP_x64_Data/Managed). Needs Mono. Never put KSP's libraries in the repository.
set -e
M=$1; OUT=$2; HERE=$(dirname "$0"); T=$(mktemp -d)
mcs -codepage:utf8 -out:"$T/t.exe" "$HERE/Sound.cs" "$HERE/tests/SoundTests.cs"
mono "$T/t.exe" < /dev/null
set --; for l in mscorlib System System.Core Assembly-CSharp Assembly-CSharp-firstpass UnityEngine UnityEngine.CoreModule UnityEngine.InputLegacyModule UnityEngine.PhysicsModule UnityEngine.UI UnityEngine.UIModule; do set -- "$@" "-r:$M/$l.dll"; done
mcs -codepage:utf8 -target:library -nostdlib -noconfig -optimize+ -out:"$OUT/KerbachGuard.dll" "$@" "$HERE"/*.cs
rm -r "$T"
