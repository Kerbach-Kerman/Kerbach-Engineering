#!/bin/sh
# build.sh MANAGED OUTDIR: sorts the mod's real parts as a test, then compiles KerbachPartsTab.dll against KSP's own libraries (KSP_x64_Data/Managed).
# Needs Mono (mcs, mono). Never put KSP's libraries in the repository.
set -e
M=$1; OUT=$2; HERE=$(dirname "$0"); T=$(mktemp -d)
mcs -codepage:utf8 -out:"$T/catalog.exe" "$HERE/Catalog.cs" "$HERE/tests/CatalogTests.cs"
mono "$T/catalog.exe" "$HERE/../../../GameData/KerbachEngineering" < /dev/null
set --; for l in mscorlib System System.Core Assembly-CSharp UnityEngine UnityEngine.CoreModule UnityEngine.UI UnityEngine.UIModule UnityEngine.IMGUIModule UnityEngine.TextRenderingModule; do set -- "$@" "-r:$M/$l.dll"; done
mcs -codepage:utf8 -target:library -nostdlib -noconfig -optimize+ -out:"$OUT/KerbachPartsTab.dll" "$@" "$HERE"/*.cs "$HERE"/../ui/*.cs
rm -r "$T"
