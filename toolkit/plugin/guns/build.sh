#!/bin/sh
# build.sh MANAGED OUTDIR: tests the exchange of guns, then compiles KerbachGuns.dll against KSP's own libraries (KSP_x64_Data/Managed; the ones ../shapes/build.sh names).
# Needs Mono (mcs, mono). Never put KSP's libraries in the repository.
set -e
M=$1; OUT=$2; HERE=$(dirname "$0"); T=$(mktemp -d)
cp "$M"/Assembly-CSharp.dll "$M"/UnityEngine*.dll "$T"
mcs -codepage:utf8 -out:"$T/swap.exe" -r:"$T/Assembly-CSharp.dll" -r:"$T/UnityEngine.CoreModule.dll" "$HERE/GunSwap.cs" "$HERE/tests/SwapTests.cs"
mono "$T/swap.exe" < /dev/null
mcs -out:"$T/undo.exe" "$HERE/../undo/UndoStep.cs" "$HERE/../undo/tests/UndoTests.cs"; mono "$T/undo.exe" < /dev/null; [ -z "$HARMONY" ] || mono "$T/undo.exe" "$HARMONY" < /dev/null     # HARMONY = the game's GameData/000_Harmony/0Harmony.dll
set --; for l in mscorlib System System.Core Assembly-CSharp UnityEngine UnityEngine.CoreModule UnityEngine.UI UnityEngine.UIModule UnityEngine.IMGUIModule UnityEngine.TextRenderingModule UnityEngine.AnimationModule UnityEngine.InputLegacyModule; do set -- "$@" "-r:$M/$l.dll"; done
mcs -codepage:utf8 -target:library -nostdlib -noconfig -optimize+ -out:"$OUT/KerbachGuns.dll" "$@" "$HERE"/*.cs "$HERE"/../designer/Research.cs "$HERE"/../catalog/Catalog.cs "$HERE"/../catalog/Choices.cs "$HERE"/../ui/*.cs "$HERE"/../undo/UndoStep.cs
rm -r "$T"
