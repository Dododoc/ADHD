@echo off
rem 12/16 ADHD: find the UniGaze eye-tracking folder once on this PC and write unigaze_path.txt next to ADHD.exe
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0tools\find_unigaze.ps1" "%~dp0."
pause
