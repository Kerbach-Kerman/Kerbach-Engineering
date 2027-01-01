#!/bin/sh
# rules.sh: the twelve real destroyers against the rules, and 3000 random designs (needs Mono).
set -e; H=$(cd "$(dirname "$0")" && pwd); T=$(mktemp -d); trap 'rm -r "$T"' EXIT
mcs -codepage:utf8 -optimize+ -out:"$T/r.exe" "$H/../DestroyerDesign.cs" "$H/../DestroyerPlan.cs" "$H/../Antisub.cs" "$H/../../water/ShipFigures.cs" "$H/RuleTests.cs"; mono "$T/r.exe" < /dev/null
