@echo off
setlocal
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Build-TapTap.ps1" %*
set "build_exit=%ERRORLEVEL%"
echo.
pause
exit /b %build_exit%
