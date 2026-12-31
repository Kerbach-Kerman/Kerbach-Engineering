#!/bin/sh
# build.sh MANAGED BDARMORY_DLL HARMONY_DLL OUTDIR: compiles KerbachTanks.dll (needs Mono). Never put KSP's, BDArmory's or Harmony's libraries in the repository.
set -e
M=$1; B=$2; A=$3; OUT=$4; H=$(dirname "$0"); P=$H/..
set --; for l in mscorlib System System.Core Assembly-CSharp UnityEngine UnityEngine.CoreModule UnityEngine.UI UnityEngine.UIModule UnityEngine.IMGUIModule UnityEngine.TextRenderingModule UnityEngine.AnimationModule UnityEngine.InputLegacyModule UnityEngine.PhysicsModule UnityEngine.AudioModule UnityEngine.ParticleSystemModule; do set -- "$@" "-r:$M/$l.dll"; done
mcs -codepage:utf8 -target:library -nostdlib -noconfig -optimize+ -out:"$OUT/KerbachTanks.dll" "$@" "-r:$B" "-r:$A" "$H"/*.cs "$P"/tankdesign/*.cs "$P"/gunpart/Blast.cs "$P"/designer/CraftEdit.cs "$P"/designer/DesignFamily.cs "$P"/designer/DesignerWindow.cs "$P"/designer/MeshKit.cs "$P"/designer/Research.cs "$P"/designer/Sketch.cs "$P"/catalog/Catalog.cs "$P"/catalog/Choices.cs "$P"/ui/*.cs "$P"/undo/UndoStep.cs
