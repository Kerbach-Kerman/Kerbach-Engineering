#!/bin/sh
# ships.sh: shots at designed ships without KSP (needs Mono). OUT=FILE.json SHIP="kind:dd Fletcher" writes one ship's marks.
set -e; H=$(cd "$(dirname "$0")" && pwd); P=$H/../..; T=$(mktemp -d); trap 'rm -r "$T"' EXIT; sh "$P/designer/tests/stand_in.sh" "$T"
set --; for f in "$P"/destroyerdesign/*.cs "$P"/subdesign/*.cs; do [ ! -e "$f" ] || set -- "$@" "$f"; done
mcs -codepage:utf8 -optimize+ -nowarn:0660,0661,0659,0414,0169,0649,0219 -r:"$T/UnityEngine.CoreModule.dll" -out:"$T/k.exe" "$@" "$H/ShipMarkTests.cs" "$H/../SkinCut.cs" "$H/../MarkStyle.cs" "$P"/shipdesign/*.cs "$P/shippart/Flooding.cs" "$P/shippart/Fire.cs" "$P/water/ShipFigures.cs" "$P/designer/DesignFamily.cs" "$P/designer/Sketch.cs" "$P/designer/MeshKit.cs"
if [ -n "$OUT" ]; then set -- "$OUT" "$SHIP"; else set --; fi; mono "$T/k.exe" "$@" < /dev/null
