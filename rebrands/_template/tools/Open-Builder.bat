@echo off
setlocal
title _template Catalog & Affiliate Builder
powershell -NoProfile -ExecutionPolicy Bypass -Command "$t='%~dp0'; $b=Split-Path -Parent $t; $nl=[Environment]::NewLine; $o=''; if(Test-Path ($p1=Join-Path $b 'brand.json')){$o+='window.BRAND_BUILDER_BRAND='+(Get-Content $p1 -Raw -Encoding UTF8).Trim()+';'+$nl}; if(Test-Path ($p2=Join-Path $b 'data\recommended_apps.json')){$o+='window.BRAND_BUILDER_RECOMMENDED='+(Get-Content $p2 -Raw -Encoding UTF8).Trim()+';'+$nl}; if(Test-Path ($p3=Join-Path $b 'data\custom_apps.json')){$o+='window.BRAND_BUILDER_CUSTOM='+(Get-Content $p3 -Raw -Encoding UTF8).Trim()+';'+$nl}; [IO.File]::WriteAllText((Join-Path $t 'js\brand_context.js'), $o, [Text.Encoding]::UTF8)"
start "" "%~dp0html\RecommendedAppsBuilder.html"
exit /b 0
