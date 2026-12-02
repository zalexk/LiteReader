# Build the developer probes under tools\ (no .NET SDK required).
# Output: out\tools\*.exe
# NOTE: ASCII-only on purpose (Windows PowerShell 5.1 reads .ps1 as ANSI without a BOM).
param(
    [switch]$Clean
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root
. (Join-Path $PSScriptRoot '_common.ps1')

$csc = Get-CscPath
$resource = New-PdfiumResource -Root $root
$outDir = Join-Path $root 'out\tools'
if ($Clean -and (Test-Path $outDir)) { Remove-Item -Recurse -Force $outDir }
New-Item -ItemType Directory -Force -Path $outDir | Out-Null

$baseFlags = @('/nologo', '/platform:x64', '/optimize+', '/debug-', '/codepage:65001')
$winFormsRefs = @(
    '/r:System.dll',
    '/r:System.Core.dll',
    '/r:System.Drawing.dll',
    '/r:System.Windows.Forms.dll'
)
$consoleRefs = @('/r:System.dll', '/r:System.Core.dll', '/r:System.Drawing.dll')

function Build-Tool {
    param([string]$Name, [string]$Target, [string[]]$Flags, [string[]]$Refs, [string[]]$Sources)

    $exe = Join-Path $outDir ($Name + '.exe')
    $args = $baseFlags + @("/target:$Target", "/out:$exe") + $Flags + $Refs + $Sources
    Invoke-Csc -Csc $csc -Arguments $args -Label ($Name + '.exe')
    Write-Host ("built       out\tools\{0}.exe" -f $Name)
}

$pdfSources = @(Get-ChildItem -Path (Join-Path $root 'src\Pdf') -Filter *.cs -Recurse |
    Sort-Object FullName | ForEach-Object { $_.FullName })

# UI automation probe: launches the app and injects keys / mouse, captures screenshots.
Build-Tool -Name 'uiprobe' -Target 'exe' -Flags @() -Refs $winFormsRefs `
    -Sources @(Join-Path $root 'tools\uiprobe.cs')

# Clipboard / selection probe: drives the real PdfEngine.
Build-Tool -Name 'clipprobe' -Target 'exe' -Flags @("/resource:$resource,pdfium.dll.deflate") `
    -Refs $consoleRefs `
    -Sources ($pdfSources + @(
        (Join-Path $root 'src\App\ResourceDll.cs'),
        (Join-Path $root 'src\App\UiStrings.cs'),
        (Join-Path $root 'src\App\Diag.cs'),
        (Join-Path $root 'tools\clipprobe.cs')
    ))

# Icon / glyph probes.
Build-Tool -Name 'make_icon' -Target 'exe' -Flags @() -Refs $consoleRefs `
    -Sources @(Join-Path $root 'tools\make_icon.cs')
Build-Tool -Name 'glyphprobe' -Target 'exe' -Flags @() -Refs $winFormsRefs `
    -Sources @(Join-Path $root 'tools\glyphprobe.cs')

# About dialog probe.
Build-Tool -Name 'aboutprobe' -Target 'winexe' -Flags @() -Refs $winFormsRefs `
    -Sources @(
        (Join-Path $root 'tools\aboutprobe.cs'),
        (Join-Path $root 'src\Ui\AboutDialog.cs'),
        (Join-Path $root 'src\App\DpiUtil.cs'),
        (Join-Path $root 'src\App\UiStrings.cs'),
        (Join-Path $root 'src\App\UiFont.cs')
    )

Write-Host ''
Write-Host 'all probes built into out\tools\'
