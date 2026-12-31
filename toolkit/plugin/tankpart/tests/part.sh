#!/bin/sh
# part.sh MANAGED BDARMORY_DLL HARMONY_DLL KERBACHTANKS_DLL: TankPartTests.cs without KSP (needs Mono).
# The last four lines (does Harmony accept BDArmory's methods?) need every library of KSP's Managed folder, Assembly-CSharp-firstpass.dll too; without it they say "Field not found".
set -e; H=$(dirname "$0"); T=$(mktemp -d); cp "$1"/*.dll "$T"; cp "$2" "$3" "$4" "$T"; rm "$T/mscorlib.dll" "$T"/System*.dll
mcs -codepage:utf8 -out:"$T/t.exe" -r:"$T/UnityEngine.CoreModule.dll" -r:"$T/KerbachTanks.dll" -r:"$T/0Harmony.dll" -r:"$T/Assembly-CSharp.dll" -r:"$T/BDArmory.dll" "$H/TankPartTests.cs"; mono "$T/t.exe" < /dev/null 2>&1 || true
for i in 0 1 2 3; do mono "$T/t.exe" $i < /dev/null 2> /dev/null || true; done | grep "^ok\|^WRONG"; rm -r "$T"
