@echo off
rem Starts KSP for the second automatic test run. It closes itself at the end.
cd /d "%~dp0"
start "" "KSP_x64.exe" -kerbachqa=run2.cfg
