#!/bin/sh
# build.sh MANAGED OUTDIR: tests the shape builder, then compiles KerbachShapes.dll against KSP's own libraries (KSP_x64_Data/Managed).
# Needs Mono (mcs, mono). Never put KSP's libraries in the repository.
set -e
M=$1; OUT=$2; HERE=$(dirname "$0"); T=$(mktemp -d)
cp "$M/UnityEngine.CoreModule.dll" "$M/UnityEngine.SharedInternalsModule.dll" "$T"
mcs -optimize+ -out:"$T/tests.exe" -r:"$T/UnityEngine.CoreModule.dll" "$HERE/ShapeBuilder.cs" "$HERE/CowlFit.cs" "$HERE/tests/ShapeTests.cs"
# four runs side by side, a quarter of the random shapes each
for p in 1 2 3 4; do (SHAPE_PART=$p mono "$T/tests.exe" "$T/default$p.json" > "$T/log$p" 2>&1 < /dev/null || touch "$T/failed") & done; wait
sort -u "$T"/log?; [ ! -e "$T/failed" ]; mv "$T/default1.json" "$T/default.json"
set --; for l in mscorlib System System.Core Assembly-CSharp UnityEngine UnityEngine.CoreModule UnityEngine.PhysicsModule UnityEngine.UI UnityEngine.IMGUIModule UnityEngine.AnimationModule UnityEngine.InputLegacyModule; do set -- "$@" "-r:$M/$l.dll"; done
mcs -target:library -nostdlib -noconfig -optimize+ -out:"$OUT/KerbachShapes.dll" "$@" "$HERE/ShapeBuilder.cs" "$HERE/CowlFit.cs" "$HERE/FittedCowl.cs" "$HERE/ProceduralFuselage.cs" "$HERE/ProfileEditor.cs" "$HERE/SolidHandles.cs" "$HERE/ShapeHandles.cs" "$HERE/ShapeButton.cs"
cp "$T/default.json" "$OUT/default.json"; rm -r "$T"
