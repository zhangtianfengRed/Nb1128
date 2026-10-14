@echo on

del /s /Q ..\..\Client\Assets\Resources\Ref

start "xlsx2json64" /b xlsx2json64.exe

set "WAIT_SECONDS=0"
:wait_for_json
for /f %%A in ('dir /b tb_*_ref.json 2^>nul ^| find /c /v ""') do set "JSON_COUNT=%%A"
if "%JSON_COUNT%"=="23" goto move_json
if %WAIT_SECONDS% GEQ 30 goto export_failed
choice /c Y /n /d Y /t 1
set /a WAIT_SECONDS+=1
goto wait_for_json

:move_json
taskkill /im xlsx2json64.exe /f >nul 2>&1
choice /c Y /n /d Y /t 1
powershell -NoProfile -ExecutionPolicy Bypass -File sync_unit_visual_fields.ps1
move *.json ..\..\Client\Assets\Resources\Ref
goto done

:export_failed
echo Export failed: no complete JSON set was generated within 30 seconds.
taskkill /im xlsx2json64.exe /f >nul 2>&1
exit /b 1

:done
