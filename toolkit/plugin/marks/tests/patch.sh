#!/bin/sh
# patch.sh MANAGED BDARMORY_DLL HARMONY_DLL KERBACHMARKS_DLL: PatchTests.cs without KSP (needs Mono and every library that BDArmory names).
set -e; H=$(dirname "$0"); T=$(mktemp -d); cp "$1"/*.dll "$T"; cp "$2" "$3" "$4" "$T"; rm -f "$T/mscorlib.dll" "$T"/System*.dll
mcs -out:"$T/t.exe" -r:"$T/0Harmony.dll" -r:"$T/KerbachMarks.dll" -r:"$T/UnityEngine.CoreModule.dll" "$H/PatchTests.cs"; (mono "$T/t.exe" < /dev/null 2>/dev/null || true) | grep "^ok\|^WRONG"; rm -r "$T"
