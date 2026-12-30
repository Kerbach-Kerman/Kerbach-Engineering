#!/bin/sh
# build.sh MANAGED OUTDIR [PANELS]: tests the needles with the mod's own dials.cfg, then compiles KerbachDials.dll against KSP's own libraries (KSP_x64_Data/Managed).
# PANELS = a folder for the panels as text, which toolkit/dials_view.py renders. Needs Mono (mcs, mono). Never put KSP's libraries in the repository.
set -e
M=$1; OUT=$2; P=$3; HERE=$(dirname "$0"); T=$(mktemp -d)
cp "$M/UnityEngine.CoreModule.dll" "$M/UnityEngine.SharedInternalsModule.dll" "$T"
mcs -codepage:utf8 -out:"$T/dials.exe" -r:"$T/UnityEngine.CoreModule.dll" "$HERE/Panel.cs" "$HERE/tests/PanelTests.cs"
mono "$T/dials.exe" "$HERE/../../../GameData/KerbachEngineering/Dials/dials.cfg" $P < /dev/null
set --; for l in mscorlib System System.Core Assembly-CSharp UnityEngine UnityEngine.CoreModule UnityEngine.PhysicsModule UnityEngine.AnimationModule UnityEngine.UI; do set -- "$@" "-r:$M/$l.dll"; done
mcs -codepage:utf8 -target:library -nostdlib -noconfig -optimize+ -out:"$OUT/KerbachDials.dll" "$@" "$HERE"/*.cs
rm -r "$T"
