#!/bin/sh
# build.sh MANAGED BDARMORY_DLL HARMONY_DLL OUTDIR: compiles KerbachShips.dll (needs Mono). Build ../water first: OUTDIR must hold its KerbachWater.dll. Never put KSP's, BDArmory's or Harmony's libraries in the repository.
set -e
M=$1; B=$2; A=$3; OUT=$4; H=$(dirname "$0"); P=$H/..
set --; for l in mscorlib System System.Core Assembly-CSharp UnityEngine UnityEngine.CoreModule UnityEngine.UI UnityEngine.UIModule UnityEngine.IMGUIModule UnityEngine.TextRenderingModule UnityEngine.AnimationModule UnityEngine.InputLegacyModule UnityEngine.PhysicsModule UnityEngine.AudioModule UnityEngine.ParticleSystemModule; do set -- "$@" "-r:$M/$l.dll"; done
for f in "$P"/destroyerdesign/*.cs "$P"/destroyerpart/*.cs "$P"/subdesign/*.cs "$P"/subpart/*.cs; do [ ! -e "$f" ] || set -- "$@" "$f"; done      # the other kinds of ship
mcs -codepage:utf8 -target:library -nostdlib -noconfig -optimize+ -out:"$OUT/KerbachShips.dll" "$@" "-r:$B" "-r:$A" "-r:$OUT/KerbachWater.dll" "$H"/*.cs "$P"/fire/*.cs "$P"/shipdesign/*.cs "$P"/designer/DesignFamily.cs "$P"/designer/DesignerWindow.cs "$P"/designer/MeshKit.cs "$P"/designer/Research.cs "$P"/designer/Sketch.cs "$P"/catalog/Catalog.cs "$P"/catalog/Choices.cs "$P"/ui/*.cs "$P"/undo/UndoStep.cs
