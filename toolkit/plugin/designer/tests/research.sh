#!/bin/sh
# research.sh MANAGED: which filters of the parts list lock an option. build.sh of the engines runs it.
set -e; H=$(cd "$(dirname "$0")" && pwd); T=$(mktemp -d); cp "$1"/Assembly-CSharp.dll "$1"/UnityEngine*.dll "$T"
mcs -codepage:utf8 -out:"$T/t.exe" -r:"$T/Assembly-CSharp.dll" -r:"$T/UnityEngine.CoreModule.dll" "$H/../Research.cs" "$H/ResearchTests.cs"
mono "$T/t.exe" < /dev/null; rm -r "$T"
