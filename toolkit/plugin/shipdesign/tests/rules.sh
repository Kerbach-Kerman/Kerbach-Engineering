#!/bin/sh
# rules.sh: compares ShipDesign.cs and ShipDamage.cs with the mock-up (needs Mono and node).
set -e
H=$(cd "$(dirname "$0")" && pwd); T=$(mktemp -d); trap 'rm -r "$T"' EXIT
node "$H/reference.js" > "$T/ref.txt"; mcs -codepage:utf8 -optimize+ -out:"$T/r.exe" "$H/../ShipDesign.cs" "$H/../ShipDamage.cs" "$H/RuleTests.cs"; mono "$T/r.exe" "$T/ref.txt" < /dev/null
