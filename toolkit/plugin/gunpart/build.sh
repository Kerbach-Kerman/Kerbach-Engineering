#!/bin/sh
# build.sh MANAGED BDARMORY_DLL OUTDIR: compiles KerbachGunDesigner.dll (needs Mono). Never put KSP's or BDArmory's libraries in the repository.
set -e
M=$1; B=$2; OUT=$3; H=$(dirname "$0"); P=$H/..
set --; for l in mscorlib System System.Core Assembly-CSharp UnityEngine UnityEngine.CoreModule UnityEngine.UI UnityEngine.UIModule UnityEngine.IMGUIModule UnityEngine.TextRenderingModule UnityEngine.AnimationModule UnityEngine.InputLegacyModule UnityEngine.PhysicsModule UnityEngine.AudioModule UnityEngine.ParticleSystemModule; do set -- "$@" "-r:$M/$l.dll"; done
mcs -codepage:utf8 -target:library -nostdlib -noconfig -optimize+ -out:"$OUT/KerbachGunDesigner.dll" "$@" "-r:$B" "$H"/*.cs "$P"/gundesign/*.cs "$P"/designer/CraftEdit.cs "$P"/designer/DesignFamily.cs "$P"/designer/DesignerWindow.cs "$P"/designer/MeshKit.cs "$P"/designer/Research.cs "$P"/designer/Sketch.cs "$P"/catalog/Catalog.cs "$P"/catalog/Choices.cs "$P"/ui/*.cs "$P"/undo/UndoStep.cs
