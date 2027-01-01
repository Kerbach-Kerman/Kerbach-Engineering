#!/bin/sh
# build.sh MANAGED OUTDIR: tests the shape builder, then compiles KerbachWater.dll and KerbachShapes.dll against KSP's own libraries (KSP_x64_Data/Managed).
# Needs Mono (mcs, mono). Never put KSP's libraries in the repository.
set -e
sh "$(dirname "$0")/../water/build.sh" "$1" "$2"     # KerbachWater.dll, which the floats need
M=$1; OUT=$2; HERE=$(dirname "$0"); T=$(mktemp -d)
cp "$M/UnityEngine.CoreModule.dll" "$M/UnityEngine.SharedInternalsModule.dll" "$T"
mcs -optimize+ -out:"$T/tests.exe" -r:"$T/UnityEngine.CoreModule.dll" "$HERE/ShapeBuilder.cs" "$HERE/Fittings.cs" "$HERE/BayBuilder.cs" "$HERE/EndDoorBuilder.cs" "$HERE/CowlFit.cs" "$HERE/tests/ShapeTests.cs"
mcs -optimize+ -out:"$T/wing.exe" -r:"$T/UnityEngine.CoreModule.dll" "$HERE/ShapeBuilder.cs" "$HERE/Fittings.cs" "$HERE/BayBuilder.cs" "$HERE/EndDoorBuilder.cs" "$HERE/Airfoil.cs" "$HERE/WingBuilder.cs" "$HERE/RootFit.cs" "$HERE/ControlBuilder.cs" "$HERE/tests/WingTests.cs"
mcs -optimize+ -out:"$T/gear.exe" -r:"$T/UnityEngine.CoreModule.dll" "$HERE/ShapeBuilder.cs" "$HERE/Fittings.cs" "$HERE/BayBuilder.cs" "$HERE/EndDoorBuilder.cs" "$HERE/GearShape.cs" "$HERE/GearPresets.cs" "$HERE/tests/GearTests.cs"
mcs -codepage:utf8 -optimize+ -out:"$T/float.exe" -r:"$T/UnityEngine.CoreModule.dll" "$HERE/ShapeBuilder.cs" "$HERE/Fittings.cs" "$HERE/BayBuilder.cs" "$HERE/EndDoorBuilder.cs" "$HERE"/../water/WaterFigures.cs "$HERE"/../water/ShipFigures.cs "$HERE"/../water/WaterHull.cs "$HERE/FloatShape.cs" "$HERE/tests/FloatTests.cs"
mcs -codepage:utf8 -optimize+ -out:"$T/bay.exe" -r:"$T/UnityEngine.CoreModule.dll" "$HERE/ShapeBuilder.cs" "$HERE/Fittings.cs" "$HERE/BayBuilder.cs" "$HERE/EndDoorBuilder.cs" "$HERE/tests/BayTests.cs"
mcs -optimize+ -out:"$T/fit.exe" -r:"$T/UnityEngine.CoreModule.dll" "$HERE/ShapeBuilder.cs" "$HERE/Fittings.cs" "$HERE/BayBuilder.cs" "$HERE/EndDoorBuilder.cs" "$HERE/tests/FittingTests.cs"
mcs -optimize+ -out:"$T/ring.exe" -r:"$T/UnityEngine.CoreModule.dll" "$HERE/ShapeBuilder.cs" "$HERE/Fittings.cs" "$HERE/BayBuilder.cs" "$HERE/EndDoorBuilder.cs" "$HERE/Airfoil.cs" "$HERE/WingBuilder.cs" "$HERE/RootFit.cs" "$HERE/RingFit.cs" "$HERE/tests/RingTests.cs"
mcs -codepage:utf8 -optimize+ -out:"$T/ready.exe" -r:"$T/UnityEngine.CoreModule.dll" "$HERE/ShapeBuilder.cs" "$HERE/Fittings.cs" "$HERE/BayBuilder.cs" "$HERE/EndDoorBuilder.cs" "$HERE/Airfoil.cs" "$HERE/WingBuilder.cs" "$HERE/RootFit.cs" "$HERE/ReadyShapes.cs" "$HERE/../catalog/Catalog.cs" "$HERE/tests/ReadyTests.cs"
mcs -optimize+ -out:"$T/camo.exe" -r:"$T/UnityEngine.CoreModule.dll" "$HERE/ShapeBuilder.cs" "$HERE/Fittings.cs" "$HERE/BayBuilder.cs" "$HERE/EndDoorBuilder.cs" "$HERE/Airfoil.cs" "$HERE/WingBuilder.cs" "$HERE/RootFit.cs" "$HERE/Camouflage.cs" "$HERE/CamouflagePicture.cs" "$HERE/tests/CamouflageTests.cs"
(mono "$T/camo.exe" > "$T/log8" 2>&1 < /dev/null || touch "$T/failed") &
(mono "$T/ready.exe" "$HERE/../../../GameData/KerbachEngineering/Shapes/ready_shapes.cfg" > "$T/log7" 2>&1 < /dev/null || touch "$T/failed") &
(mono "$T/ring.exe" > "$T/log9" 2>&1 < /dev/null || touch "$T/failed") &
mkdir -p "$T/floats"; (mono "$T/float.exe" "$T/floats" > "$T/log7" 2>&1 < /dev/null || touch "$T/failed") &
(mono "$T/gear.exe" "$OUT" > "$T/log6" 2>&1 < /dev/null || touch "$T/failed") &
(mono "$T/wing.exe" "$T/wing.json" "$T/control.json" > "$T/log5" 2>&1 < /dev/null || touch "$T/failed") &
# four runs side by side, a quarter of the random shapes each
for p in 1 2 3 4; do (SHAPE_PART=$p mono "$T/tests.exe" "$T/default$p.json" > "$T/log$p" 2>&1 < /dev/null || touch "$T/failed") & done; wait
# after the others, so that no more run at once than most computers have cores
for p in 1 2 3 4; do (SHAPE_PART=$p mono "$T/bay.exe" $([ $p != 1 ] || echo "$T") > "$T/log1$p" 2>&1 < /dev/null || touch "$T/failed") & done; wait
for p in 1 2 3 4; do (SHAPE_PART=$p mono "$T/fit.exe" > "$T/log2$p" 2>&1 < /dev/null || touch "$T/failed") & done; wait
sort -u "$T"/log*; [ ! -e "$T/failed" ]; mv "$T/default1.json" "$T/default.json"
mcs -out:"$T/undo.exe" "$HERE/../undo/UndoStep.cs" "$HERE/../undo/tests/UndoTests.cs"; mono "$T/undo.exe" < /dev/null; [ -z "$HARMONY" ] || mono "$T/undo.exe" "$HARMONY" < /dev/null     # HARMONY = the game's GameData/000_Harmony/0Harmony.dll
set --; for l in mscorlib System System.Core Assembly-CSharp UnityEngine UnityEngine.CoreModule UnityEngine.PhysicsModule UnityEngine.UI UnityEngine.UIModule UnityEngine.IMGUIModule UnityEngine.TextRenderingModule UnityEngine.AnimationModule UnityEngine.InputLegacyModule UnityEngine.ImageConversionModule; do set -- "$@" "-r:$M/$l.dll"; done
mcs -codepage:utf8 -target:library -nostdlib -noconfig -optimize+ -out:"$OUT/KerbachShapes.dll" "$@" "-r:$OUT/KerbachWater.dll" "$HERE"/*.cs "$HERE"/../catalog/Catalog.cs "$HERE"/../catalog/Choices.cs "$HERE"/../ui/*.cs "$HERE"/../undo/UndoStep.cs
cp "$T/cargo_bay.json" "$T/bomb_bay.json" "$T/rear_door.json" "$T/default.json" "$T/wing.json" "$T/control.json" "$OUT"; cp "$T/floats/00.json" "$OUT/float.json"; rm -r "$T"
