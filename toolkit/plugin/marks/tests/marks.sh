#!/bin/sh
# marks.sh MANAGED [DIR]: MarkTests.cs without KSP (needs Mono and UnityEngine.CoreModule.dll, UnityEngine.SharedInternalsModule.dll). DIR: writes the marks for mark_preview.py.
set -e; H=$(cd "$(dirname "$0")" && pwd); P=$H/../..; T=$(mktemp -d); cp "$1/UnityEngine.CoreModule.dll" "$1/UnityEngine.SharedInternalsModule.dll" "$T"
mcs -codepage:utf8 -optimize+ -out:"$T/t.exe" -r:"$T/UnityEngine.CoreModule.dll" "$H/MarkTests.cs" "$H/../SkinCut.cs" "$H/../MarkStyle.cs" "$P"/tankdesign/Tank[DB]*.cs "$P"/tankdesign/ArmorBody.cs "$P"/designer/MeshKit.cs "$P"/shapes/ShapeBuilder.cs "$P"/shapes/BayBuilder.cs "$P"/shapes/Fittings.cs "$P"/shapes/EndDoorBuilder.cs
R=0; mono "$T/t.exe" "$(sed -n 's/.*"Panther G"[^"]*"[^"]*"[^"]*"[^"]*", "\(era[^"]*\)" + He.*/\1/p' "$P/tankdesign/TankFamily.cs")" $2 < /dev/null || R=$?; rm -r "$T"; exit $R
