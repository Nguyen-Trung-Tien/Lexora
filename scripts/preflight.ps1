<#
.SYNOPSIS
    Lexora v2.0 Preflight Check
.DESCRIPTION
    Verifies .NET 10 SDK, Windows App SDK runtime / packages, and write permissions
    to %LocalAppData%\Lexora before building or launching the application.
#>
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot

Write-Host "=== Lexora Preflight Check ===" -ForegroundColor Cyan

# 1. Check .NET 10 SDK
$dotnetCmd = Get-Command dotnet -ErrorAction SilentlyContinue
if (-not $dotnetCmd) {
    Write-Error "dotnet CLI not found in PATH. Install .NET 10 SDK first."
    exit 1
}

$sdks = & dotnet --list-sdks 2>&1
if ($LASTEXITCODE -ne 0) {
    Write-Error "Failed to query dotnet SDKs: $sdks"
    exit 1
}

$net10Sdks = @($sdks | Where-Object { $_ -match '^10\.' })
if ($net10Sdks.Count -eq 0) {
    Write-Error ".NET 10 SDK is required. Installed SDKs:`n$($sdks -join "`n")"
    exit 1
}
Write-Host "[OK] .NET 10 SDK found: $($net10Sdks[-1])" -ForegroundColor Green

# 2. Check Windows App SDK runtime / package availability
$winAppSdkChecked = $false
try {
    $appxPkgs = Get-AppxPackage -Name "*WindowsAppRuntime*" -ErrorAction SilentlyContinue
    if ($appxPkgs) {
        $latestPkg = $appxPkgs | Sort-Object Version -Descending | Select-Object -First 1
        Write-Host "[OK] Windows App Runtime installed: $($latestPkg.Name) ($($latestPkg.Version))" -ForegroundColor Green
        $winAppSdkChecked = $true
    }
}
catch {
    # Fallback to checking NuGet package cache / props if Get-AppxPackage is restricted
}

if (-not $winAppSdkChecked) {
    $propsPath = Join-Path $repoRoot "Directory.Packages.props"
    if ((Test-Path $propsPath) -and ((Get-Content $propsPath -Raw) -match 'Microsoft\.WindowsAppSDK')) {
        Write-Host "[WARN] Could not verify WindowsAppRuntime AppxPackage; self-contained / NuGet WindowsAppSDK configured." -ForegroundColor Yellow
    }
    else {
        Write-Error "Windows App SDK runtime or package reference not found."
        exit 1
    }
}

# 3. Check write permissions to %LocalAppData%\Lexora
$localAppData = [Environment]::GetFolderPath([Environment+SpecialFolder]::LocalApplicationData)
$lexoraRoot = Join-Path $localAppData "Lexora"
$requiredSubdirs = @("data", "logs", "backups")

foreach ($sub in $requiredSubdirs) {
    $dirPath = Join-Path $lexoraRoot $sub
    if (-not (Test-Path $dirPath)) {
        New-Item -ItemType Directory -Path $dirPath -Force | Out-Null
    }
}

$probeFile = Join-Path $lexoraRoot ".preflight-write-probe-$([Guid]::NewGuid().ToString('N')).tmp"
try {
    [System.IO.File]::WriteAllText($probeFile, "ok")
    Remove-Item -Path $probeFile -Force -ErrorAction SilentlyContinue
    Write-Host "[OK] Write permission verified: $lexoraRoot" -ForegroundColor Green
}
catch {
    Write-Error "No write permission to '$lexoraRoot': $_"
    exit 1
}

Write-Host "=== Preflight Passed ===" -ForegroundColor Cyan
exit 0
