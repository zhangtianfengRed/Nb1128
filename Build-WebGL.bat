@echo off
setlocal
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0production\scripts\build-webgl.ps1" %*
set "build_exit=%ERRORLEVEL%"
pause
exit /b %build_exit%
