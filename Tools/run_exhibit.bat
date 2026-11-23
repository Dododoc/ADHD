@echo off
rem Exhibit launcher: start TouchDesigner (mapping) first, then the Unity build.
rem Edit paths for the exhibition PC.
start "" "%~dp0..\TouchDesigner\mapping.toe"
timeout /t 8 /nobreak >nul
start "" "%~dp0..\Builds\Exhibit\Exhibit.exe"
