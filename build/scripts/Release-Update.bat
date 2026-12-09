@echo off
setlocal
cd /d "%~dp0..\.."
title FleetForge Release and CDN Pipeline

echo ==========================================================
echo        FleetForge Automated Release and CDN Pipeline
echo ==========================================================
echo.

set "NEW_VER=%~1"
set "NEW_NOTE=%~2"

if not "%NEW_VER%"=="" (
    echo [0/3] Bumping data\version.json to v%NEW_VER%...
    powershell -NoProfile -ExecutionPolicy Bypass -Command ^
        "$ver = '%NEW_VER%'.Trim().TrimStart('v','V');" ^
        "$parts = ($ver -replace '[^0-9.]','').Split('.', [System.StringSplitOptions]::RemoveEmptyEntries);" ^
        "$maj = if ($parts.Length -gt 0) { [int]$parts[0] } else { 0 };" ^
        "$min = if ($parts.Length -gt 1) { [int]$parts[1] } else { 0 };" ^
        "$pat = if ($parts.Length -gt 2) { [int]$parts[2] } else { 0 };" ^
        "$code = $maj * 100 + $min * 10 + $pat;" ^
        "$vPath = Join-Path (Get-Location) 'data\version.json';" ^
        "$obj = Get-Content $vPath -Raw -Encoding UTF8 | ConvertFrom-Json;" ^
        "$obj.version = $ver;" ^
        "$obj.versionCode = $code;" ^
        "$obj.buildDate = (Get-Date -Format 'yyyy-MM-dd');" ^
        "$obj.title = ('FleetForge v' + $ver + ' Enterprise IT Edition');" ^
        "$obj.downloadUrl = 'https://raw.githubusercontent.com/loveonce/FleetForge/main/build/FleetForge-Setup.exe';" ^
        "$note = '%NEW_NOTE%';" ^
        "if (-not [string]::IsNullOrWhiteSpace($note)) { $obj.changelog = @($note) + @($obj.changelog | Select-Object -First 8); }" ^
        "$jsonOut = $obj | ConvertTo-Json -Depth 5;" ^
        "[System.IO.File]::WriteAllText($vPath, $jsonOut + [Environment]::NewLine, (New-Object System.Text.UTF8Encoding($false)));" ^
        "Write-Host ('[OK] Updated data\\version.json -> v' + $ver + ' (Code: ' + $code + ')') -ForegroundColor Green;"
    if %errorlevel% neq 0 (
        echo [ERROR] Version bump failed!
        exit /b %errorlevel%
    )
    echo.
)

echo [1/3] Building master binaries (build\FleetForge.exe + build\FleetForge-Setup.exe)...
call "%~dp0Build-All.bat"
if %errorlevel% neq 0 (
    echo [ERROR] Master build failed!
    exit /b %errorlevel%
)

echo.
echo [2/3] Invalidating CDN edge caches globally...
call "%~dp0Purge-Cdn.bat"

echo.
echo [3/3] Verifying live endpoints...
powershell -NoProfile -Command ^
    "$t = (Get-Date).Ticks;" ^
    "try {" ^
    "  $raw = Invoke-RestMethod -Uri ('https://raw.githubusercontent.com/loveonce/FleetForge/main/data/version.json?_t=' + $t) -TimeoutSec 10;" ^
    "  $cdn = Invoke-RestMethod -Uri ('https://cdn.jsdelivr.net/gh/loveonce/FleetForge@main/data/version.json?_t=' + $t) -TimeoutSec 10;" ^
    "  Write-Host ('[RAW GitHub Origin] Version: ' + $raw.version + ' (Code: ' + $raw.versionCode + ')') -ForegroundColor Cyan;" ^
    "  Write-Host ('[jsDelivr Edge CDN] Version: ' + $cdn.version + ' (Code: ' + $cdn.versionCode + ')') -ForegroundColor Cyan;" ^
    "  Write-Host ('[Download URL]      ' + $raw.downloadUrl) -ForegroundColor Gray;" ^
    "  if ($raw.version -eq $cdn.version) { Write-Host '[SUCCESS] CDNs are fully synced with origin!' -ForegroundColor Green; } else { Write-Host '[NOTICE] CDN propagation in progress...' -ForegroundColor Yellow; }" ^
    "} catch { Write-Host ('[WARN] Remote endpoint check skipped/failed: ' + $_.Exception.Message) -ForegroundColor Yellow; }"

echo.
echo ==========================================================
echo        FleetForge Release Pipeline Succeeded!
echo ==========================================================
echo Usage for future releases:
echo   build\scripts\Release-Update.bat 2.7.3 "Your changelog highlight"
echo.
