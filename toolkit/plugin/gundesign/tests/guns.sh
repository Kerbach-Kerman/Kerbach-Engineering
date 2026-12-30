#!/bin/sh
# guns.sh MANAGED OUT.json "cal:20 nx:2" ["DESIGN" ...]: builds designed guns without KSP, prints their figures, writes the models for gun_preview.py.   guns.sh MANAGED - test: 1,200 random designs
# MANAGED: a folder with KSP's UnityEngine.CoreModule.dll and UnityEngine.SharedInternalsModule.dll (never in the repository). Needs Mono.
set -e; H=$(cd "$(dirname "$0")" && pwd); T=$(mktemp -d); cp "$1/UnityEngine.CoreModule.dll" "$1/UnityEngine.SharedInternalsModule.dll" "$T"; shift
mcs -codepage:utf8 -out:"$T/g.exe" -r:"$T/UnityEngine.CoreModule.dll" "$H"/*.cs "$H"/../*.cs "$H/../../designer/MeshKit.cs" "$H/../../designer/DesignFamily.cs" "$H/../../designer/Sketch.cs"
R=0; mono "$T/g.exe" "$@" < /dev/null || R=$?; rm -r "$T"; exit $R
