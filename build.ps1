# Build Waygate and deploy into your r2modman profile.
# Usage:  .\build.ps1                (auto-detect profile)
#         .\build.ps1 -ProfileName QoL
param(
    [string]$ProfileName,
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw "dotnet not found. Install the .NET SDK (and the .NET Framework 4.8 targeting pack, e.g. via Visual Studio / Build Tools)."
}

# --- locate r2modman profile containing Jotunn ---
$profilesDir = Join-Path $env:APPDATA "r2modmanPlus-local\Valheim\profiles"
if (-not (Test-Path $profilesDir)) {
    throw "No r2modman Valheim profiles at $profilesDir. Launch r2modman, pick Valheim, create a profile, install BepInExPack + Jotunn."
}

$candidates = @()
if ($ProfileName) {
    $candidates = @(Join-Path $profilesDir $ProfileName)
} else {
    # Default first, then the rest
    $dirs = Get-ChildItem $profilesDir -Directory | Sort-Object @{ Expression = { $_.Name -ne "Default" } }, Name
    $candidates = $dirs.FullName
}

$profile = $null
foreach ($candidate in $candidates) {
    $jotunn = Join-Path $candidate "BepInEx\plugins\ValheimModding-Jotunn\Jotunn.dll"
    if (Test-Path $jotunn) { $profile = $candidate; break }
}
if (-not $profile) {
    $names = (Get-ChildItem $profilesDir -Directory).Name -join ", "
    throw "No profile with Jotunn installed (looked in: $($candidates -join '; ')). Profiles found: $names. Install Jotunn in r2modman first."
}
Write-Host "r2modman profile: $profile"

# --- game install ---
if (-not $env:VALHEIM_INSTALL) {
    $env:VALHEIM_INSTALL = "C:\Program Files (x86)\Steam\steamapps\common\Valheim"
}
if (-not (Test-Path (Join-Path $env:VALHEIM_INSTALL "valheim_Data\Managed\assembly_valheim.dll"))) {
    throw "Valheim not found at '$env:VALHEIM_INSTALL'. Set `$env:VALHEIM_INSTALL to your Valheim folder (Steam: right-click Valheim > Manage > Browse local files)."
}
Write-Host "Valheim install:  $env:VALHEIM_INSTALL"

$env:R2_PROFILE = $profile
dotnet build (Join-Path $root "src\Waygate\Waygate.csproj") -c $Configuration
if ($LASTEXITCODE -ne 0) { throw "Build failed (exit $LASTEXITCODE)." }

Write-Host ""
Write-Host "Deployed to: $profile\BepInEx\plugins\Waygate\Waygate.dll"
Write-Host "Launch Valheim from r2modman (modded). Log: $profile\BepInEx\LogOutput.log"
Write-Host "Look for: 'Waygate loaded.' and 'Waygate piece registered: piece_waygate'"
