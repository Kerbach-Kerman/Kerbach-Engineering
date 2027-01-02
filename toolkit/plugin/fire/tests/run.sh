#!/bin/sh
# run.sh: the fire without any game (needs Mono, a few seconds). With arguments it writes one moment as the corners of its pictures, see Write in FireTests.cs.
set -e; H=$(cd "$(dirname "$0")" && pwd); T=$(mktemp -d); trap 'rm -r "$T"' EXIT; mcs -codepage:utf8 -optimize+ -out:"$T/f.exe" "$H"/*.cs "$H"/../*.cs; mono "$T/f.exe" "$@"
