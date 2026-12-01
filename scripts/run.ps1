# LiteReader launcher (ASCII-only: Windows PowerShell 5.1 reads .ps1 as ANSI without a BOM)
param(
    [Parameter(ValueFromRemainingArguments = $true)]
    [string[]]$Files
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$exe = Join-Path $root 'dist\LiteReader.exe'
if (-not (Test-Path $exe)) {
    throw 'dist\LiteReader.exe not found. Run scripts\build.ps1 first.'
}

$target = $null
if ($Files -and $Files.Count -gt 0) {
    $candidate = $Files[0]
    if (Test-Path $candidate) {
        $target = (Resolve-Path -Path $candidate).Path
    }
}
if (-not $target) {
    $sample = Join-Path $root 'samples\4x3-text.pdf'
    if (Test-Path $sample) { $target = $sample }
}

if ($target) {
    Start-Process -FilePath $exe -ArgumentList ('"' + $target + '"') -WorkingDirectory $root | Out-Null
    Write-Host ("LiteReader started: " + $target)
} else {
    Start-Process -FilePath $exe -WorkingDirectory $root | Out-Null
    Write-Host 'LiteReader started.'
}
