[CmdletBinding()]
param (
    [switch]$CheckXaml,
    [switch]$JsonOutput
)

$ErrorActionPreference = "Stop"
$locDir = "src/Lexora.Presentation/Services/Localization"
$locFiles = @()
if (Test-Path $locDir) {
    $locFiles = @(Get-ChildItem -Path $locDir -Filter "LocalizationService*.cs" -File)
}
if ($locFiles.Count -eq 0) {
    $legacyFile = "src/Lexora.Presentation/Services/LocalizationService.cs"
    if (Test-Path $legacyFile) {
        $locFiles = @(Get-Item $legacyFile)
    }
}

if ($locFiles.Count -eq 0) {
    Write-Error "No LocalizationService files found in '$locDir'."
    exit 1
}

$viKeys = [System.Collections.Generic.HashSet[string]]::new()
$enKeys = [System.Collections.Generic.HashSet[string]]::new()

foreach ($file in $locFiles) {
    $lines = Get-Content $file.FullName
    $currentLang = ""
    foreach ($line in $lines) {
        if ($line -match '^\s*vi\["([a-zA-Z0-9_]+)"\]\s*=') {
            [void]$viKeys.Add($matches[1])
            continue
        }
        if ($line -match '^\s*en\["([a-zA-Z0-9_]+)"\]\s*=') {
            [void]$enKeys.Add($matches[1])
            continue
        }

        if ($line -match '^\s*\["vi-VN"\]\s*=') {
            $currentLang = "vi"
            continue
        }
        if ($line -match '^\s*\["en-US"\]\s*=') {
            $currentLang = "en"
            continue
        }
        if ($line -match '^\s*\},') {
            $currentLang = ""
            continue
        }

        if ($line -match '^\s*\["([a-zA-Z0-9_]+)"\]\s*=') {
            $key = $matches[1]
            if ($currentLang -eq "vi") {
                [void]$viKeys.Add($key)
            } elseif ($currentLang -eq "en") {
                [void]$enKeys.Add($key)
            }
        }
    }
}

# Also parse Strings/vi-VN/Resources.resw and Strings/en-US/Resources.resw
$reswFiles = @(
    @{ Lang = "vi"; Path = "src/Lexora.Presentation/Strings/vi-VN/Resources.resw"; Target = $viKeys },
    @{ Lang = "en"; Path = "src/Lexora.Presentation/Strings/en-US/Resources.resw"; Target = $enKeys }
)

foreach ($entry in $reswFiles) {
    if (Test-Path $entry.Path) {
        [xml]$reswXml = Get-Content $entry.Path -Encoding UTF8
        foreach ($dataNode in $reswXml.root.data) {
            if ($dataNode.name) {
                [void]$entry.Target.Add($dataNode.name)
            }
        }
    }
}

# Verify all ErrorCodes constants from AppError.cs are localized in both vi-VN and en-US
$appErrorPath = "src/Lexora.Domain/Common/AppError.cs"
$missingErrorCodes = @()
if (Test-Path $appErrorPath) {
    $errLines = Get-Content $appErrorPath
    foreach ($errLine in $errLines) {
        if ($errLine -match 'public\s+const\s+string\s+\w+\s*=\s*"([A-Z0-9_]+)"') {
            $code = $matches[1]
            if (-not $viKeys.Contains($code) -or -not $enKeys.Contains($code)) {
                $missingErrorCodes += $code
            }
        }
    }
}

$missingInEn = @($viKeys | Where-Object { -not $enKeys.Contains($_) })
$missingInVi = @($enKeys | Where-Object { -not $viKeys.Contains($_) })

# Verify all GetString(...) and Loc['...'] key usages across XAML and C# exist in both vi-VN and en-US
$missingInService = @()
$presentationPath = "src/Lexora.Presentation"
if (Test-Path $presentationPath) {
    $sourceFiles = Get-ChildItem -Path $presentationPath -Include "*.xaml","*.cs" -Recurse -File |
        Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' }

    foreach ($file in $sourceFiles) {
        $xLines = Get-Content $file.FullName
        for ($i = 0; $i -lt $xLines.Count; $i++) {
            $xLine = $xLines[$i]
            $matchesAll = [regex]::Matches($xLine, '(?:GetString\(["'']|Loc\[["''])([a-zA-Z0-9_]+)["'']')
            foreach ($m in $matchesAll) {
                $usedKey = $m.Groups[1].Value
                if (-not $viKeys.Contains($usedKey) -or -not $enKeys.Contains($usedKey)) {
                    $missingInService += [PSCustomObject]@{
                        Key     = $usedKey
                        File    = $file.FullName.Replace((Get-Location).Path + "\", "")
                        Line    = $i + 1
                        Snippet = $xLine.Trim()
                    }
                }
            }
        }
    }
}

$totalKeys = [Math]::Max($viKeys.Count, $enKeys.Count)
$isParityOk = ($missingInEn.Count -eq 0) -and ($missingInVi.Count -eq 0) -and ($missingInService.Count -eq 0) -and ($missingErrorCodes.Count -eq 0)

$report = [PSCustomObject]@{
    Timestamp          = (Get-Date).ToString("o")
    TotalViKeys        = $viKeys.Count
    TotalEnKeys        = $enKeys.Count
    MissingInEnglish   = $missingInEn
    MissingInVietnamese= $missingInVi
    MissingInService   = $missingInService
    Status             = if ($isParityOk) { "PASSED" } else { "FAILED" }
}

if ($JsonOutput) {
    $report | ConvertTo-Json -Depth 4
} else {
    Write-Host "=== Lexora i18n Localization Parity Report ===" -ForegroundColor Cyan
    Write-Host "Total Keys in vi-VN: $($viKeys.Count)"
    Write-Host "Total Keys in en-US: $($enKeys.Count)"

    if ($missingInEn.Count -gt 0) {
        Write-Host "`nKeys present in vi-VN but MISSING in en-US ($($missingInEn.Count)):" -ForegroundColor Red
        foreach ($k in $missingInEn) {
            Write-Host "  - $k" -ForegroundColor Yellow
        }
    }

    if ($missingInVi.Count -gt 0) {
        Write-Host "`nKeys present in en-US but MISSING in vi-VN ($($missingInVi.Count)):" -ForegroundColor Red
        foreach ($k in $missingInVi) {
            Write-Host "  - $k" -ForegroundColor Yellow
        }
    }

    if ($missingInService.Count -gt 0) {
        Write-Host "`nKeys referenced in XAML but MISSING in LocalizationService ($($missingInService.Count)):" -ForegroundColor Red
        foreach ($m in $missingInService) {
            Write-Host "  [$($m.Key)] at $($m.File):$($m.Line)" -ForegroundColor Yellow
        }
    }

    if ($missingErrorCodes.Count -gt 0) {
        Write-Host "`nErrorCodes missing from vi-VN/en-US localization ($($missingErrorCodes.Count)):" -ForegroundColor Red
        foreach ($c in $missingErrorCodes) {
            Write-Host "  - $c" -ForegroundColor Yellow
        }
    }

    if ($isParityOk) {
        Write-Host "`nResult: PERFECT LOCALIZATION PARITY (100% synchronized)!" -ForegroundColor Green
        exit 0
    } else {
        Write-Host "`nResult: LOCALIZATION PARITY FAILED. Please synchronize keys." -ForegroundColor Red
        exit 1
    }
}
