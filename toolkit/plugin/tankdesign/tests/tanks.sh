#!/bin/sh
# tanks.sh MANAGED OUT.json "DESIGN" ...: builds designed tanks without KSP for tank_preview.py.   tanks.sh MANAGED - test: some 300 changed designs
# MANAGED: a folder with KSP's UnityEngine.CoreModule.dll and UnityEngine.SharedInternalsModule.dll (never in the repository). Needs Mono, for the test node too.
set -e; H=$(cd "$(dirname "$0")" && pwd); T=$(mktemp -d); cp "$1/UnityEngine.CoreModule.dll" "$1/UnityEngine.SharedInternalsModule.dll" "$T"; shift
mcs -codepage:utf8 -out:"$T/t.exe" -r:"$T/UnityEngine.CoreModule.dll" "$H/TankDump.cs" "$H"/../Tank[DB]*.cs "$H/../ArmorBody.cs" "$H/../../designer/MeshKit.cs"
[ "$2" = test ] && { node "$H/reference.js" > "$T/ref.txt"; set -- - test "$T/ref.txt"; }
R=0; mono "$T/t.exe" "$@" < /dev/null || R=$?; rm -r "$T"; exit $R
