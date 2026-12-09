@echo off
setlocal
if not exist "%~dp0RebrandStudio.exe" (
    call "%~dp0scripts\Build-RebrandStudio.bat"
    if errorlevel 1 exit /b %errorlevel%
)
start "" "%~dp0RebrandStudio.exe"
endlocal
