#!/bin/sh
# run.sh MANAGED: tests the water physics without KSP (about 2 seconds)
set -e
H=$(dirname "$0"); T=$(mktemp -d); cp "$1/UnityEngine.CoreModule.dll" "$1/UnityEngine.SharedInternalsModule.dll" "$T"
mcs -optimize+ -out:"$T/water.exe" -r:"$T/UnityEngine.CoreModule.dll" "$H/../WaterFigures.cs" "$H/../WaterHull.cs" "$H/WaterHullTests.cs"
mono "$T/water.exe"; rm -r "$T"
