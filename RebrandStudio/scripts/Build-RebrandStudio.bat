@echo off
setlocal

set "FW=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%FW%\csc.exe" set "FW=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319"
set "WPF=%FW%\WPF"

set "STUDIO_ICO=%~1"
if "%STUDIO_ICO%"=="" set "STUDIO_ICO=%~dp0..\icons\rebrandstudio.ico"
if not exist "%STUDIO_ICO%" set "STUDIO_ICO=%~dp0..\..\src\assets\appicon.ico"

echo [*] Building Rebrand Studio with icon: %STUDIO_ICO%
"%FW%\csc.exe" /nologo /target:winexe /platform:anycpu /optimize+ ^
  /out:"%~dp0..\RebrandStudio.exe" ^
  /win32icon:"%STUDIO_ICO%" ^
  /reference:"%WPF%\WindowsBase.dll" ^
  /reference:"%WPF%\PresentationCore.dll" ^
  /reference:"%WPF%\PresentationFramework.dll" ^
  /reference:"%FW%\System.Xaml.dll" ^
  /reference:System.Windows.Forms.dll ^
  /reference:System.Drawing.dll ^
  /reference:System.Web.Extensions.dll ^
  /reference:System.Core.dll ^
  "%~dp0..\src\RebrandStudio.cs" ^
  "%~dp0..\..\src\BrandConfig.cs" ^
  "%~dp0..\..\src\AppUrls.cs"

if errorlevel 1 (
    echo [ERROR] Rebrand Studio compilation failed.
    exit /b %errorlevel%
)

echo [OK] Built %~dp0..\RebrandStudio.exe
endlocal
