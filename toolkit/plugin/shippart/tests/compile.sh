#!/bin/sh
# compile.sh REPO UNITY HARMONY_DLL: compiles KerbachWater and KerbachShips without KSP. UNITY: lib/net45 of the NuGet package UnityEngine.Modules 2019.4 (the real Unity interface); HARMONY_DLL from the package Lib.Harmony.
# KSP and BDArmory are empty stand-ins in stubs/ and ../../shiptest/tests/stubs, written by hand, so the real build can still find more. Never use what comes out.
set -e
H=$(cd "$(dirname "$0")"; pwd); P=$1/toolkit/plugin; O=$(mktemp -d); trap 'rm -r "$O"' EXIT; N="-codepage:utf8 -target:library -nowarn:0660,0661,0659,0414,0649,0169,0067"
set -- "$2" "$3"; A=$2; U=; for l in "$1"/UnityEngine*.dll; do U="$U -r:$l"; done
mcs $N $U -out:"$O/Assembly-CSharp.dll" "$H/stubs/Ksp.cs"; mcs $N $U -r:"$O/Assembly-CSharp.dll" -out:"$O/BDArmory.dll" "$P/shiptest/tests/stubs/BDArmory.cs"
mcs $N $U -r:"$O/Assembly-CSharp.dll" -r:"$A" -out:"$O/KerbachWater.dll" "$P"/water/*.cs; echo "ok     KerbachWater.dll"
set --; for f in "$P"/destroyerdesign/*.cs "$P"/destroyerpart/*.cs "$P"/subdesign/*.cs "$P"/subpart/*.cs; do [ ! -e "$f" ] || set -- "$@" "$f"; done      # the other kinds of ship
mcs $N $U -r:"$O/Assembly-CSharp.dll" -r:"$O/BDArmory.dll" -r:"$A" -r:"$O/KerbachWater.dll" -out:"$O/KerbachShips.dll" "$@" "$P"/fire/*.cs "$P"/shippart/*.cs "$P"/shipdesign/*.cs "$P"/designer/DesignFamily.cs "$P"/designer/DesignerWindow.cs "$P"/designer/MeshKit.cs "$P"/designer/Research.cs "$P"/designer/Sketch.cs "$P"/catalog/Catalog.cs "$P"/catalog/Choices.cs "$P"/ui/*.cs "$P"/undo/UndoStep.cs; echo "ok     KerbachShips.dll"
mcs $N $U -r:"$O/Assembly-CSharp.dll" -out:"$O/Marks.dll" "$P"/marks/HitMarks.cs "$P"/marks/MarkStyle.cs "$P"/marks/SkinCut.cs; echo "ok     hit marks, without the hooks into BDArmory"
[ -z "$KEEP" ] || cp "$O"/*.dll "$KEEP"
