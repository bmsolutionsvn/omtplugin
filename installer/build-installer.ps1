# Builds omtplugin and wraps it in the Windows installer (Inno Setup 6).
# Run from anywhere: powershell -ExecutionPolicy Bypass -File installer\build-installer.ps1

$ErrorActionPreference = 'Stop'

$here   = $PSScriptRoot
$plugin = Split-Path $here -Parent
$repo   = Split-Path $plugin -Parent

# Version comes from the csproj so the installer and the DLL cannot drift.
[xml] $proj = Get-Content (Join-Path $plugin 'omtplugin.csproj')
$version = ($proj.Project.PropertyGroup | ForEach-Object Version | Where-Object { $_ }) | Select-Object -First 1
if (-not $version) { throw 'No <Version> in omtplugin.csproj' }

# Native AOT needs link.exe. The VS developer environment is not registered on every
# machine, so point PATH/LIB/INCLUDE at the newest MSVC toolset and Windows SDK directly.
$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$vs = & $vswhere -latest -products * -property installationPath
if (-not $vs) { throw 'Visual Studio with C++ tools not found (vswhere)' }
$msvc = Get-ChildItem "$vs\VC\Tools\MSVC" -Directory | Sort-Object Name | Select-Object -Last 1
$sdkRoot = "${env:ProgramFiles(x86)}\Windows Kits\10"
$sdk = Get-ChildItem "$sdkRoot\Lib" -Directory | Sort-Object Name | Select-Object -Last 1

$env:PATH    = "$($msvc.FullName)\bin\Hostx64\x64;$env:PATH"
$env:LIB     = "$($msvc.FullName)\lib\x64;$sdkRoot\Lib\$($sdk.Name)\ucrt\x64;$sdkRoot\Lib\$($sdk.Name)\um\x64"
$env:INCLUDE = "$($msvc.FullName)\include;$sdkRoot\Include\$($sdk.Name)\ucrt;$sdkRoot\Include\$($sdk.Name)\um;$sdkRoot\Include\$($sdk.Name)\shared"

$publish = Join-Path $plugin 'publish'
dotnet publish (Join-Path $plugin 'omtplugin.csproj') -c Release -r win-x64 -o $publish -p:IlcUseEnvironmentalTools=true
if ($LASTEXITCODE) { throw "dotnet publish failed ($LASTEXITCODE)" }

# libomt/omthx/FFmpeg are built by OMT-HX; the plugin only links against libomtnet.
$native = Join-Path $repo 'OMT-HX\build\release'
$copied = Get-ChildItem $native -File |
    Where-Object { $_.Name -match '^(libomt|libvmx|omthx)\.dll$|^(av|sw).*\.dll$' } |
    Copy-Item -Destination $publish -Force -PassThru
if ($copied.Count -lt 7) { throw "Expected 7 native DLLs in $native, found $($copied.Count)" }

$iscc = (Get-Command iscc -ErrorAction SilentlyContinue).Source
if (-not $iscc) { $iscc = Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe' }
if (-not (Test-Path $iscc)) { $iscc = "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe" }
if (-not (Test-Path $iscc)) { throw 'Inno Setup 6 not found: winget install JRSoftware.InnoSetup' }

& $iscc "/DAppVersion=$version" "/DPayloadDir=$publish" (Join-Path $here 'omtplugin.iss')
if ($LASTEXITCODE) { throw "ISCC failed ($LASTEXITCODE)" }

$output = Join-Path $repo "releases\installer\omtplugin-$version-win-x64-Installer.exe"
Write-Host "Installer: $output"
