@echo off
setlocal
cd /d "%~dp0"
set "BLENDER="
for %%P in ("%~dp0blender\blender.exe" "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" "D:\Blender\blender.exe") do (
  if not defined BLENDER if exist %%P set "BLENDER=%%~P"
)
if not defined BLENDER (
  echo [ERROR] blender.exe not found.
  echo Put Blender 5.3 in the "blender" folder next to this file, or install it to C:\Program Files\Blender Foundation\Blender 5.3
  pause
  exit /b 1
)
echo Using: %BLENDER%
"%BLENDER%" -b "%~dp0mart_previz_render.blend" --python "%~dp0render_cuts.py" -- --test
echo.
echo Finished. Check the last lines above: ALL_DONE = all cuts done, NOT_DONE = run again.
pause
