# LiteReader smoke test (ASCII-only on purpose).
# 1) builds nothing: run scripts\build.ps1 and scripts\build-tests.ps1 first
# 2) runs the engine self test and the text selection self test
# 3) launches the app through out\tools\uiprobe and captures a screenshot
# 4) prints startup / memory numbers collected by the probe
param(
    [string]$Pdf = 'samples\4x3-text.pdf',
    [int]$MaxWorkingSetMb = 160
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

$exe = Join-Path $root 'dist\LiteReader.exe'
if (-not (Test-Path $exe)) { throw 'dist\LiteReader.exe missing; run scripts\build.ps1 first.' }
if (-not (Test-Path $Pdf)) { throw ("sample missing: " + $Pdf) }

$failures = New-Object System.Collections.Generic.List[string]

function Invoke-Step([string]$name, [string]$exePath, [string[]]$arguments) {
    Write-Host ("== " + $name)
    if (-not (Test-Path $exePath)) {
        $failures.Add($name + ': executable missing: ' + $exePath)
        Write-Host '   SKIP (missing)'
        return
    }
    & $exePath @arguments
    if ($LASTEXITCODE -ne 0) {
        $failures.Add($name + ': exit code ' + $LASTEXITCODE)
        Write-Host ("   FAIL (exit " + $LASTEXITCODE + ")")
    } else {
        Write-Host '   ok'
    }
}

# ---- engine self test -------------------------------------------------------
Invoke-Step 'engine test (render / text / rotation)' (Join-Path $root 'out\tests\EngineTests.exe') @($Pdf)

# ---- text selection self test ----------------------------------------------
$rot = Join-Path $root 'samples\rotated.pdf'
if (Test-Path (Join-Path $root 'out\tests\UiSelTests.exe')) {
    Invoke-Step 'selection test (mouse hit / highlight / clipboard)' (Join-Path $root 'out\tests\UiSelTests.exe') @($Pdf, $rot)
}

# ---- UI probe ---------------------------------------------------------------
$probe = Join-Path $root 'out\tools\uiprobe.exe'
$shot = Join-Path $root 'out\smoke.png'
if (-not (Test-Path $probe)) {
    Write-Host '== ui probe: SKIP (out\tools\uiprobe.exe not built)'
} else {
    # Probe a copy of the exe so the smoke test never touches dist\settings.ini
    # (uiprobe deletes settings next to the exe to start from defaults).
    $smokeDir = Join-Path $root ('out\smoke-app-' + $PID)
    New-Item -ItemType Directory -Force -Path $smokeDir | Out-Null
    $smokeExe = Join-Path $smokeDir 'LiteReader.exe'
    Copy-Item -Force $exe $smokeExe
    $prevInstance = $env:LITEREADER_INSTANCE
    $prevNoUpdate = $env:LITEREADER_NO_UPDATE
    $env:LITEREADER_INSTANCE = 'LiteReader.Smoke.' + $PID
    $env:LITEREADER_NO_UPDATE = '1'
    Write-Host '== ui probe (launch / screenshot / memory)'
    $probeOut = @()
    try {
        $probeOut = & $probe $smokeExe $Pdf $shot 'wait:900' 2>&1
    } finally {
        if ($null -eq $prevInstance) {
            Remove-Item Env:\LITEREADER_INSTANCE -ErrorAction SilentlyContinue
        } else {
            $env:LITEREADER_INSTANCE = $prevInstance
        }
        if ($null -eq $prevNoUpdate) {
            Remove-Item Env:\LITEREADER_NO_UPDATE -ErrorAction SilentlyContinue
        } else {
            $env:LITEREADER_NO_UPDATE = $prevNoUpdate
        }
    }
    $probeOut | ForEach-Object { Write-Host ('   ' + $_) }
    if ($LASTEXITCODE -ne 0) { $failures.Add('ui probe failed') }

    $wsLine = $probeOut | Where-Object { $_ -match 'ws=\s*([\d.]+)MB' } | Select-Object -First 1
    if ($wsLine -and $wsLine -match 'ws=\s*([\d.]+)MB') {
        $ws = [double]$Matches[1]
        if ($ws -gt $MaxWorkingSetMb) {
            $failures.Add(('working set too high: ' + $ws + 'MB > ' + $MaxWorkingSetMb + 'MB'))
        } else {
            Write-Host ('   working set ' + $ws + ' MB (limit ' + $MaxWorkingSetMb + ' MB)')
        }
    } else {
        $failures.Add('could not read working set from probe output')
    }

    $pw2 = $shot + '.pw2.png'
    if (Test-Path $pw2) {
        Write-Host ('   screenshot: ' + $pw2)
    } else {
        $failures.Add('probe did not produce pw2 screenshot')
    }
}

Write-Host ''
if ($failures.Count -gt 0) {
    Write-Host 'SMOKE TEST FAILED'
    $failures | ForEach-Object { Write-Host (' - ' + $_) }
    exit 1
}
Write-Host 'SMOKE TEST PASSED'
exit 0
