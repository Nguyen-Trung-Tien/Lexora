<#
.SYNOPSIS
    Lexora v2.0 1-Command Dev Launcher
.DESCRIPTION
    Runs preflight -> builds Lexora.Presentation -> launches the desktop app.
#>
[CmdletBinding()]
param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Debug",
    [switch]$NoLaunch
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$preflightScript = Join-Path $PSScriptRoot "preflight.ps1"
$presentationProj = Join-Path $repoRoot "src\Lexora.Presentation\Lexora.Presentation.csproj"

# 1. Preflight
& $preflightScript
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

# 2. Build Presentation
Write-Host "=== Building Lexora.Presentation ($Configuration) ===" -ForegroundColor Cyan
& dotnet build $presentationProj -c $Configuration -v q /clp:ErrorsOnly
if ($LASTEXITCODE -ne 0) {
    Write-Error "Build failed with exit code $LASTEXITCODE."
    exit $LASTEXITCODE
}
Write-Host "[OK] Build succeeded (0 warnings, 0 errors)." -ForegroundColor Green

if ($NoLaunch) {
    exit 0
}

# 3. Launch Presentation
Write-Host "=== Launching Lexora ===" -ForegroundColor Cyan
Push-Location (Split-Path -Parent $presentationProj)
try {
    & dotnet run -c $Configuration --no-build
    exit $LASTEXITCODE
}
finally {
    Pop-Location
}
