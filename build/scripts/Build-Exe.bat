@echo off
setlocal
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0..\..\RebrandStudio\scripts\Build-Brand.ps1" -BrandId "%~1" -Mode ExeOnly
if errorlevel 1 exit /b %errorlevel%
endlocal
