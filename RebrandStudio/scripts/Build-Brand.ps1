param(
    [string]$BrandId = "",
    [ValidateSet("All", "ExeOnly", "InstallerOnly")]
    [string]$Mode = "All"
)

$ErrorActionPreference = "Stop"

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$studioDir = Split-Path -Parent $scriptDir
$rootDir = Split-Path -Parent $studioDir
if (-not (Test-Path (Join-Path $rootDir "rebrands"))) {
    # Fallback if nested under rebrands\_studio
    $rebrandsDir = Split-Path -Parent $studioDir
    $rootDir = Split-Path -Parent $rebrandsDir
} else {
    $rebrandsDir = Join-Path $rootDir "rebrands"
}
$activeBrandFile = Join-Path $rebrandsDir "active_brand.txt"

$activeBrand = "fleetforge"
if (Test-Path $activeBrandFile) {
    $rawActive = (Get-Content -Path $activeBrandFile -Raw -Encoding UTF8).Trim()
    if (-not [string]::IsNullOrWhiteSpace($rawActive)) {
        $activeBrand = $rawActive
    }
}

if ([string]::IsNullOrWhiteSpace($BrandId)) {
    $BrandId = $activeBrand
}
$BrandId = $BrandId.Trim()

$isRootBaseBuild = $false
$brandDir = Join-Path $rebrandsDir $BrandId
if (-not (Test-Path $brandDir)) {
    if ([string]::Equals($BrandId, "fleetforge", [System.StringComparison]::OrdinalIgnoreCase)) {
        $isRootBaseBuild = $true
        $brandDir = $rootDir
    } else {
        Write-Error "Brand folder not found: $brandDir"
        exit 1
    }
}

$brandJsonPath = Join-Path $brandDir "brand.json"
if ($isRootBaseBuild) {
    if (-not (Test-Path $brandJsonPath)) { $brandJsonPath = $null }
    $brand = [PSCustomObject]@{
        brandId       = "fleetforge"
        appName       = "FleetForge"
        exeName       = "FleetForge"
        setupExeName  = "FleetForge-Setup"
        companyName   = "Love Malhotra"
        appTagline    = "Zero-Touch Machine Setup & Enterprise Software Deployment"
        copyrightText = "Copyright (c) 2026 Love Malhotra. All rights reserved."
        trademark     = "FleetForge"
        assets        = $null
    }
    if ($brandJsonPath) {
        $brand = Get-Content -Path $brandJsonPath -Raw -Encoding UTF8 | ConvertFrom-Json
    }
} else {
    if (-not (Test-Path $brandJsonPath)) {
        Write-Error "Missing brand.json at: $brandJsonPath"
        exit 1
    }
    $brand = Get-Content -Path $brandJsonPath -Raw -Encoding UTF8 | ConvertFrom-Json
}

function Pick-Str($val, $fallback) {
    if ($null -ne $val -and -not [string]::IsNullOrWhiteSpace([string]$val)) {
        return ([string]$val).Trim()
    }
    return $fallback
}

function Resolve-BrandFile([string[]]$relativeCandidates) {
    foreach ($rel in $relativeCandidates) {
        $p1 = Join-Path $brandDir $rel
        if (Test-Path $p1) { return $p1 }
    }
    foreach ($rel in $relativeCandidates) {
        $p2 = Join-Path $rootDir $rel
        if (Test-Path $p2) { return $p2 }
    }
    return $null
}

$appName       = Pick-Str $brand.appName "FleetForge"
$exeName       = Pick-Str $brand.exeName ($appName -replace '\s+', '')
$setupExeName  = Pick-Str $brand.setupExeName ($exeName + "-Setup")
$companyName   = Pick-Str $brand.companyName "Love Malhotra"
$appTagline    = Pick-Str $brand.appTagline "Automated Workstation Setup & Software Deployment"
$copyrightText = Pick-Str $brand.copyrightText ("Copyright (c) 2026 " + $companyName + ". All rights reserved.")
$trademark     = Pick-Str $brand.trademark ($appName + [char]0x2122)

# Resolve version from brand data\version.json or root data\version.json
$versionFile   = Resolve-BrandFile @("data\version.json", "version.json")
$appVersion    = "2.7.5"
if ($versionFile -and (Test-Path $versionFile)) {
    try {
        $verObj = Get-Content -Path $versionFile -Raw -Encoding UTF8 | ConvertFrom-Json
        if ($verObj.version) {
            $appVersion = ([string]$verObj.version).Trim()
        }
    } catch {}
}

$verParts = ($appVersion -replace '[^0-9.]', '').Split('.') | Where-Object { $_ -ne '' }
$vMaj = if ($verParts.Count -gt 0) { $verParts[0] } else { "1" }
$vMin = if ($verParts.Count -gt 1) { $verParts[1] } else { "0" }
$vPat = if ($verParts.Count -gt 2) { $verParts[2] } else { "0" }
$vBld = if ($verParts.Count -gt 3) { $verParts[3] } else { "0" }
$asmVersion = "$vMaj.$vMin.$vPat.$vBld"

# Locate C# compiler & .NET Framework WPF references
$fw64 = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$fw32 = "C:\Windows\Microsoft.NET\Framework\v4.0.30319"
$fwDir = if (Test-Path (Join-Path $fw64 "csc.exe")) { $fw64 } else { $fw32 }
$csc = Join-Path $fwDir "csc.exe"
$wpfDir = Join-Path $fwDir "WPF"

if (-not (Test-Path $csc)) {
    Write-Error "Microsoft .NET C# compiler (csc.exe) not found in $fwDir"
    exit 1
}

$buildTmp = Join-Path ([System.IO.Path]::GetTempPath()) ("FleetForgeBuild_" + ($BrandId -replace '[^A-Za-z0-9_-]', '_') + "_" + [Guid]::NewGuid().ToString("N").Substring(0, 8))
$distDir  = if ($isRootBaseBuild) { Join-Path $rootDir "build" } else { Join-Path $brandDir "build" }
$outLabel = if ($isRootBaseBuild) { "build\" } else { "rebrands\$BrandId\build\" }
New-Item -ItemType Directory -Force -Path $buildTmp | Out-Null
New-Item -ItemType Directory -Force -Path $distDir | Out-Null
New-Item -ItemType Directory -Force -Path (Join-Path $distDir "data") | Out-Null
New-Item -ItemType Directory -Force -Path (Join-Path $distDir "config") | Out-Null

try {

function Escape-CSharpStr([string]$s) {
    if ($null -eq $s) { return "" }
    return $s.Replace('\', '\\').Replace('"', '\"')
}

# Generate brand-specific AssemblyInfo files
$mainAsmContent = @"
using System.Reflection;

[assembly: AssemblyTitle("$(Escape-CSharpStr $appName)")]
[assembly: AssemblyDescription("$(Escape-CSharpStr ($appName + ' - ' + $appTagline))")]
[assembly: AssemblyConfiguration("")]
[assembly: AssemblyCompany("$(Escape-CSharpStr $companyName)")]
[assembly: AssemblyProduct("$(Escape-CSharpStr $appName)")]
[assembly: AssemblyCopyright("$(Escape-CSharpStr $copyrightText)")]
[assembly: AssemblyTrademark("$(Escape-CSharpStr $trademark)")]
[assembly: AssemblyCulture("")]
[assembly: AssemblyVersion("$asmVersion")]
[assembly: AssemblyFileVersion("$asmVersion")]
[assembly: AssemblyInformationalVersion("$appVersion")]
"@

$setupAsmContent = @"
using System.Reflection;

[assembly: AssemblyTitle("$(Escape-CSharpStr ($appName + ' Setup'))")]
[assembly: AssemblyDescription("$(Escape-CSharpStr ($appName + ' Windows Installer & Setup Wizard'))")]
[assembly: AssemblyCompany("$(Escape-CSharpStr $companyName)")]
[assembly: AssemblyProduct("$(Escape-CSharpStr ($appName + ' Installer'))")]
[assembly: AssemblyCopyright("$(Escape-CSharpStr $copyrightText)")]
[assembly: AssemblyVersion("$asmVersion")]
[assembly: AssemblyFileVersion("$asmVersion")]
[assembly: AssemblyInformationalVersion("$appVersion")]
"@

$uninstAsmContent = @"
using System.Reflection;

[assembly: AssemblyTitle("$(Escape-CSharpStr ($appName + ' Uninstaller'))")]
[assembly: AssemblyDescription("$(Escape-CSharpStr ('Removes ' + $appName + ' from your computer'))")]
[assembly: AssemblyCompany("$(Escape-CSharpStr $companyName)")]
[assembly: AssemblyProduct("$(Escape-CSharpStr ($appName + ' Uninstaller'))")]
[assembly: AssemblyCopyright("$(Escape-CSharpStr $copyrightText)")]
[assembly: AssemblyVersion("$asmVersion")]
[assembly: AssemblyFileVersion("$asmVersion")]
[assembly: AssemblyInformationalVersion("$appVersion")]
"@

$mainAsmFile   = Join-Path $buildTmp "MainAssemblyInfo.cs"
$setupAsmFile  = Join-Path $buildTmp "SetupAssemblyInfo.cs"
$uninstAsmFile = Join-Path $buildTmp "UninstallAssemblyInfo.cs"
[System.IO.File]::WriteAllText($mainAsmFile, $mainAsmContent, [System.Text.Encoding]::UTF8)
[System.IO.File]::WriteAllText($setupAsmFile, $setupAsmContent, [System.Text.Encoding]::UTF8)
[System.IO.File]::WriteAllText($uninstAsmFile, $uninstAsmContent, [System.Text.Encoding]::UTF8)

function Write-AppManifest([string]$path, [string]$manifestName) {
    $safeName = ($manifestName -replace '[^A-Za-z0-9._-]', '')
    if ([string]::IsNullOrWhiteSpace($safeName)) { $safeName = "FleetForge" }
    $xml = @"
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<assembly xmlns="urn:schemas-microsoft-com:asm.v1" manifestVersion="1.0">
  <assemblyIdentity version="$asmVersion" name="$safeName"/>
  <trustInfo xmlns="urn:schemas-microsoft-com:asm.v2">
    <security>
      <requestedPrivileges xmlns="urn:schemas-microsoft-com:asm.v3">
        <requestedExecutionLevel level="requireAdministrator" uiAccess="false"/>
      </requestedPrivileges>
    </security>
  </trustInfo>
  <compatibility xmlns="urn:schemas-microsoft-com:compatibility.v1">
    <application>
      <supportedOS Id="{8e0f7a12-bfb3-4fe8-b9a5-48fd50a15a9a}"/>
    </application>
  </compatibility>
  <application xmlns="urn:schemas-microsoft-com:asm.v3">
    <windowsSettings>
      <dpiAware xmlns="http://schemas.microsoft.com/SMI/2005/WindowsSettings">true/pm</dpiAware>
      <dpiAwareness xmlns="http://schemas.microsoft.com/SMI/2016/WindowsSettings">PerMonitorV2, PerMonitor</dpiAwareness>
    </windowsSettings>
  </application>
</assembly>
"@
    [System.IO.File]::WriteAllText($path, $xml, [System.Text.Encoding]::UTF8)
}

$appManifestPath   = Join-Path $buildTmp "app.manifest"
$setupManifestPath = Join-Path $buildTmp "setup.manifest"
$uninstManifestPath = Join-Path $buildTmp "uninstall.manifest"
Write-AppManifest $appManifestPath $exeName
Write-AppManifest $setupManifestPath $setupExeName
Write-AppManifest $uninstManifestPath ($exeName + ".Uninstaller")

# Resolve data & asset files (brand directory first, repo root fallback)
$appUrlsFile   = Resolve-BrandFile @("app_urls.json", "config\app_urls.json")
$recAppsFile   = Resolve-BrandFile @("data\recommended_apps.json", "recommended_apps.json")
$custAppsFile  = Resolve-BrandFile @("data\custom_apps.json", "custom_apps.json")
$settingsFile  = Resolve-BrandFile @("data\settings.json", "config\settings.json", "settings.json")
$appsJsonFile  = Resolve-BrandFile @("data\apps.json", "apps.json")
$sampleJsonFile = Resolve-BrandFile @("data\sample_apps.json", "sample_apps.json")

# Assets mapping
$assetProps = @("appIcon", "brandLogo", "heroMascot", "heroCatalog", "packRecommended", "packDev", "packOffice", "packDesign", "packMinimal")
$defaultAssets = @{
    "appIcon" = "appicon.ico"
    "brandLogo" = "brand_cube.png"
    "heroMascot" = "hero_mascot.png"
    "heroCatalog" = "hero_catalog.png"
    "packRecommended" = "recommended.png"
    "packDev" = "pack_dev.png"
    "packOffice" = "pack_office.png"
    "packDesign" = "pack_design.png"
    "packMinimal" = "pack_minimal.png"
}

$resolvedAssets = @{}
foreach ($prop in $assetProps) {
    $fileName = $defaultAssets[$prop]
    if ($brand.assets -and $brand.assets.$prop) {
        $fileName = ([string]$brand.assets.$prop).Trim()
    }
    $found = Resolve-BrandFile @("assets\$fileName", $fileName, "src\assets\$fileName", "assets\$($defaultAssets[$prop])", "src\assets\$($defaultAssets[$prop])")
    if ($found) {
        $resolvedAssets[$prop] = @{ "Name" = $fileName; "Path" = $found }
    }
}

$iconPath = $resolvedAssets["appIcon"].Path
$iconResName = $resolvedAssets["appIcon"].Name

Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host " Building Brand: $BrandId ($appName v$appVersion)" -ForegroundColor Cyan
Write-Host " Company       : $companyName" -ForegroundColor Cyan
Write-Host " Output Folder : $outLabel" -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan

# Deduplicated embedded resource collector
function Add-ResourceArg([System.Collections.Generic.List[string]]$argsList, [System.Collections.Generic.HashSet[string]]$seenRes, [string]$filePath, [string]$resName) {
    if ($filePath -and (Test-Path $filePath) -and -not $seenRes.Contains($resName)) {
        [void]$seenRes.Add($resName)
        $argsList.Add("/resource:`"$filePath`",`"$resName`"")
    }
}

$mainExeOut  = Join-Path $distDir ($exeName + ".exe")
$setupExeOut = Join-Path $distDir ($setupExeName + ".exe")
$uninstOut   = Join-Path $buildTmp "Uninstall.exe"

# Copy portable runtime files to output folder
if ($brandJsonPath -and (Test-Path $brandJsonPath)) { Copy-Item $brandJsonPath (Join-Path $distDir "brand.json") -Force }
if ($appUrlsFile)  { Copy-Item $appUrlsFile  (Join-Path $distDir "config\app_urls.json") -Force }
if ($settingsFile) { Copy-Item $settingsFile (Join-Path $distDir "config\settings.json") -Force }
if ($versionFile)  { Copy-Item $versionFile  (Join-Path $distDir "data\version.json") -Force }
if ($recAppsFile)  { Copy-Item $recAppsFile  (Join-Path $distDir "data\recommended_apps.json") -Force }
if ($custAppsFile) { Copy-Item $custAppsFile (Join-Path $distDir "data\custom_apps.json") -Force }
if ($appsJsonFile) { Copy-Item $appsJsonFile (Join-Path $distDir "data\apps.json") -Force }
if ($sampleJsonFile) { Copy-Item $sampleJsonFile (Join-Path $distDir "data\sample_apps.json") -Force }

function Invoke-Csc([string[]]$cscArgs, [string]$label) {
    $rspFile = Join-Path $buildTmp ($label + ".rsp")
    [System.IO.File]::WriteAllLines($rspFile, $cscArgs, [System.Text.Encoding]::UTF8)
    & $csc /nologo "@$rspFile"
    if ($LASTEXITCODE -ne 0) {
        Write-Error "$label compilation failed with exit code $LASTEXITCODE"
        exit $LASTEXITCODE
    }
}

# 1. Build Main EXE
if ($Mode -eq "All" -or $Mode -eq "ExeOnly") {
    Write-Host "[*] Compiling Main Executable: $exeName.exe..." -ForegroundColor Yellow
    $mainArgs = New-Object System.Collections.Generic.List[string]
    $seenMain = New-Object System.Collections.Generic.HashSet[string]([System.StringComparer]::OrdinalIgnoreCase)

    $mainArgs.Add("/target:winexe")
    $mainArgs.Add("/platform:anycpu")
    $mainArgs.Add("/optimize+")
    $mainArgs.Add("/out:`"$mainExeOut`"")
    $mainArgs.Add("/win32icon:`"$iconPath`"")
    $mainArgs.Add("/win32manifest:`"$appManifestPath`"")
    $mainArgs.Add("/reference:`"$(Join-Path $wpfDir 'WindowsBase.dll')`"")
    $mainArgs.Add("/reference:`"$(Join-Path $wpfDir 'PresentationCore.dll')`"")
    $mainArgs.Add("/reference:`"$(Join-Path $wpfDir 'PresentationFramework.dll')`"")
    $mainArgs.Add("/reference:`"$(Join-Path $fwDir 'System.Xaml.dll')`"")
    $mainArgs.Add("/reference:`"System.Windows.Forms.dll`"")
    $mainArgs.Add("/reference:`"System.Drawing.dll`"")
    $mainArgs.Add("/reference:`"System.Web.Extensions.dll`"")
    $mainArgs.Add("/reference:`"System.Management.dll`"")
    $mainArgs.Add("/reference:`"System.Core.dll`"")

    Add-ResourceArg $mainArgs $seenMain $brandJsonPath "brand.json"
    Add-ResourceArg $mainArgs $seenMain $appUrlsFile   "app_urls.json"
    Add-ResourceArg $mainArgs $seenMain $versionFile   "version.json"
    Add-ResourceArg $mainArgs $seenMain $recAppsFile   "recommended_apps.json"
    Add-ResourceArg $mainArgs $seenMain $custAppsFile  "custom_apps.json"
    Add-ResourceArg $mainArgs $seenMain $iconPath      $iconResName
    Add-ResourceArg $mainArgs $seenMain $iconPath      "appicon.ico"

    foreach ($prop in $assetProps) {
        if ($prop -ne "appIcon" -and $resolvedAssets.ContainsKey($prop)) {
            $info = $resolvedAssets[$prop]
            Add-ResourceArg $mainArgs $seenMain $info.Path $info.Name
        }
    }

    $mainArgs.Add("`"$(Join-Path $rootDir 'src\Program.cs')`"")
    $mainArgs.Add("`"$(Join-Path $rootDir 'src\BrandConfig.cs')`"")
    $mainArgs.Add("`"$(Join-Path $rootDir 'src\AppUrls.cs')`"")
    $mainArgs.Add("`"$mainAsmFile`"")

    Invoke-Csc $mainArgs "BuildMain"
    Write-Host "[OK] Built $mainExeOut" -ForegroundColor Green
}

# 2. Build Uninstaller & Setup Installer
if ($Mode -eq "All" -or $Mode -eq "InstallerOnly") {
    if (-not (Test-Path $mainExeOut)) {
        Write-Error "Cannot build installer: $mainExeOut does not exist. Run with -Mode All or ExeOnly first."
        exit 1
    }

    Write-Host "[*] Compiling Uninstaller: Uninstall.exe..." -ForegroundColor Yellow
    $unArgs = New-Object System.Collections.Generic.List[string]
    $seenUn = New-Object System.Collections.Generic.HashSet[string]([System.StringComparer]::OrdinalIgnoreCase)

    $unArgs.Add("/target:winexe")
    $unArgs.Add("/platform:anycpu")
    $unArgs.Add("/optimize+")
    $unArgs.Add("/out:`"$uninstOut`"")
    $unArgs.Add("/win32icon:`"$iconPath`"")
    $unArgs.Add("/win32manifest:`"$uninstManifestPath`"")
    $unArgs.Add("/reference:`"$(Join-Path $wpfDir 'WindowsBase.dll')`"")
    $unArgs.Add("/reference:`"$(Join-Path $wpfDir 'PresentationCore.dll')`"")
    $unArgs.Add("/reference:`"$(Join-Path $wpfDir 'PresentationFramework.dll')`"")
    $unArgs.Add("/reference:`"$(Join-Path $fwDir 'System.Xaml.dll')`"")
    $unArgs.Add("/reference:`"System.Web.Extensions.dll`"")
    $unArgs.Add("/reference:`"System.Core.dll`"")

    Add-ResourceArg $unArgs $seenUn $brandJsonPath "brand.json"
    Add-ResourceArg $unArgs $seenUn $iconPath $iconResName
    Add-ResourceArg $unArgs $seenUn $iconPath "appicon.ico"

    $unArgs.Add("`"$(Join-Path $rootDir 'installer\UninstallProgram.cs')`"")
    $unArgs.Add("`"$(Join-Path $rootDir 'src\BrandConfig.cs')`"")
    $unArgs.Add("`"$uninstAsmFile`"")

    Invoke-Csc $unArgs "BuildUninstall"
    Copy-Item $uninstOut (Join-Path $distDir "Uninstall.exe") -Force
    Write-Host "[OK] Built $uninstOut" -ForegroundColor Green

    Write-Host "[*] Compiling Setup Wizard Installer: $setupExeName.exe..." -ForegroundColor Yellow
    $setupArgs = New-Object System.Collections.Generic.List[string]
    $seenSetup = New-Object System.Collections.Generic.HashSet[string]([System.StringComparer]::OrdinalIgnoreCase)

    $setupArgs.Add("/target:winexe")
    $setupArgs.Add("/platform:anycpu")
    $setupArgs.Add("/optimize+")
    $setupArgs.Add("/out:`"$setupExeOut`"")
    $setupArgs.Add("/win32icon:`"$iconPath`"")
    $setupArgs.Add("/win32manifest:`"$setupManifestPath`"")
    $setupArgs.Add("/reference:`"$(Join-Path $wpfDir 'WindowsBase.dll')`"")
    $setupArgs.Add("/reference:`"$(Join-Path $wpfDir 'PresentationCore.dll')`"")
    $setupArgs.Add("/reference:`"$(Join-Path $wpfDir 'PresentationFramework.dll')`"")
    $setupArgs.Add("/reference:`"$(Join-Path $fwDir 'System.Xaml.dll')`"")
    $setupArgs.Add("/reference:`"System.Windows.Forms.dll`"")
    $setupArgs.Add("/reference:`"System.Drawing.dll`"")
    $setupArgs.Add("/reference:`"System.Web.Extensions.dll`"")
    $setupArgs.Add("/reference:`"System.Management.dll`"")
    $setupArgs.Add("/reference:`"System.Core.dll`"")

    Add-ResourceArg $setupArgs $seenSetup $mainExeOut     ($exeName + ".exe")
    Add-ResourceArg $setupArgs $seenSetup $uninstOut      "Uninstall.exe"
    Add-ResourceArg $setupArgs $seenSetup $brandJsonPath  "brand.json"
    Add-ResourceArg $setupArgs $seenSetup $appUrlsFile    "app_urls.json"
    Add-ResourceArg $setupArgs $seenSetup $appsJsonFile   "apps.json"
    Add-ResourceArg $setupArgs $seenSetup $sampleJsonFile "sample_apps.json"
    Add-ResourceArg $setupArgs $seenSetup $settingsFile   "settings.json"
    Add-ResourceArg $setupArgs $seenSetup $versionFile    "version.json"
    Add-ResourceArg $setupArgs $seenSetup $recAppsFile    "recommended_apps.json"
    Add-ResourceArg $setupArgs $seenSetup $custAppsFile   "custom_apps.json"
    Add-ResourceArg $setupArgs $seenSetup $iconPath       $iconResName
    Add-ResourceArg $setupArgs $seenSetup $iconPath       "appicon.ico"

    foreach ($prop in $assetProps) {
        if ($prop -ne "appIcon" -and $resolvedAssets.ContainsKey($prop)) {
            $info = $resolvedAssets[$prop]
            Add-ResourceArg $setupArgs $seenSetup $info.Path $info.Name
        }
    }

    $setupArgs.Add("`"$(Join-Path $rootDir 'installer\SetupProgram.cs')`"")
    $setupArgs.Add("`"$(Join-Path $rootDir 'src\BrandConfig.cs')`"")
    $setupArgs.Add("`"$(Join-Path $rootDir 'src\AppUrls.cs')`"")
    $setupArgs.Add("`"$setupAsmFile`"")

    Invoke-Csc $setupArgs "BuildSetup"
    Write-Host "[OK] Built $setupExeOut" -ForegroundColor Green
}
}
finally {
    if ($buildTmp -and (Test-Path $buildTmp)) {
        Remove-Item -Path $buildTmp -Recurse -Force -ErrorAction SilentlyContinue
    }
}

Write-Host ""
Write-Host "Build completed cleanly for brand '$BrandId' in $outLabel!" -ForegroundColor Cyan
