#!/bin/sh
# build.sh MANAGED OUTDIR: tests the exchange of engines, then compiles KerbachEngines.dll against KSP's own libraries (KSP_x64_Data/Managed; the ones ../shapes/build.sh names).
# Needs Mono (mcs, mono). Never put KSP's libraries in the repository.
set -e
M=$1; OUT=$2; HERE=$(dirname "$0"); T=$(mktemp -d)
cp "$M"/Assembly-CSharp.dll "$M"/UnityEngine*.dll "$T"
mcs -codepage:utf8 -out:"$T/edit.exe" -r:"$T/Assembly-CSharp.dll" -r:"$T/UnityEngine.CoreModule.dll" "$HERE/../designer/CraftEdit.cs" "$HERE/../designer/tests/EditTests.cs"
mono "$T/edit.exe" "$HERE/../../../GameData/KerbachEngineering/Parts" < /dev/null
sh "$HERE/../designer/tests/research.sh" "$M"
set --; for l in mscorlib System System.Core Assembly-CSharp UnityEngine UnityEngine.CoreModule UnityEngine.UI UnityEngine.UIModule UnityEngine.IMGUIModule UnityEngine.TextRenderingModule UnityEngine.AnimationModule UnityEngine.InputLegacyModule UnityEngine.PhysicsModule; do set -- "$@" "-r:$M/$l.dll"; done
mcs -codepage:utf8 -target:library -nostdlib -noconfig -optimize+ -out:"$OUT/KerbachEngines.dll" "$@" "$HERE"/*.cs "$HERE"/../designer/*.cs "$HERE"/../catalog/Catalog.cs "$HERE"/../catalog/Choices.cs "$HERE"/../ui/*.cs "$HERE"/../shapes/CowlFit.cs "$HERE"/../shapes/Neighbour.cs "$HERE"/../shapes/ShapeBuilder.cs "$HERE"/../shapes/Fittings.cs "$HERE"/../shapes/BayBuilder.cs "$HERE"/../shapes/EndDoorBuilder.cs "$HERE"/../undo/UndoStep.cs
rm -r "$T"
