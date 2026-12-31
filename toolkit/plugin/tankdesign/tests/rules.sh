#!/bin/sh
# rules.sh: compares TankDesign.cs with the mock-up (needs Mono and node).
set -e
H=$(cd "$(dirname "$0")" && pwd); T=$(mktemp -d)
node "$H/reference.js" > "$T/ref.txt"; mcs -optimize+ -out:"$T/r.exe" "$H/../TankDesign.cs" "$H/RuleTests.cs"; mono "$T/r.exe" "$T/ref.txt" < /dev/null; rm -r "$T"
