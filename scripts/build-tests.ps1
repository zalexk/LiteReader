# Build the LiteReader self tests (no .NET SDK required).
# Output: out\tests\EngineTests.exe and out\tests\UiSelTests.exe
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
$outDir = Join-Path $root 'out\tests'
if ($Clean -and (Test-Path $outDir)) { Remove-Item -Recurse -Force $outDir }
New-Item -ItemType Directory -Force -Path $outDir | Out-Null

$commonRefs = @(
    '/r:System.dll',
    '/r:System.Core.dll',
    '/r:System.Drawing.dll',
    '/r:System.Windows.Forms.dll'
)
$commonFlags = @(
    '/nologo',
    '/target:exe',
    '/platform:x64',
    '/optimize+',
    '/debug-',
    '/codepage:65001'
)

function Get-SourceList([string]$folder) {
    return @(Get-ChildItem -Path (Join-Path $root $folder) -Filter *.cs -Recurse |
        Sort-Object FullName | ForEach-Object { $_.FullName })
}

# ---- EngineTests: PdfEngine / Pdfium / layout, no WinForms UI -----------------
$engineSources = (Get-SourceList 'src\Pdf') + @(Join-Path $root 'src\App\ResourceDll.cs') +
                 @(Join-Path $root 'src\App\UiStrings.cs') +
                 @(Join-Path $root 'src\App\Diag.cs') +
                 @(Join-Path $root 'src\App\UpdateChecker.cs') +
                 @(Join-Path $root 'tests\EngineTests.cs')
$engineExe = Join-Path $outDir 'EngineTests.exe'
Invoke-Csc -Csc $csc -Label 'EngineTests.exe' -Arguments ($commonFlags + @(
    "/out:$engineExe",
    "/resource:$resource,pdfium.dll.deflate"
) + @('/r:System.dll', '/r:System.Core.dll', '/r:System.Drawing.dll') + $engineSources)

# ---- UiSelTests: needs MainForm, so compile every app source except Program.Main
$programMain = Join-Path $root 'src\Program.cs'
$appSources = @(Get-ChildItem -Path (Join-Path $root 'src') -Filter *.cs -Recurse |
    Where-Object { $_.FullName -ne $programMain } |
    Sort-Object FullName | ForEach-Object { $_.FullName })
$uiExe = Join-Path $outDir 'UiSelTests.exe'
Invoke-Csc -Csc $csc -Label 'UiSelTests.exe' -Arguments ($commonFlags + @(
    "/out:$uiExe",
    "/win32manifest:$(Join-Path $root 'assets\app.manifest')",
    "/resource:$resource,pdfium.dll.deflate"
) + $commonRefs + $appSources + @(Join-Path $root 'tests\UiSelTests.cs'))

Write-Host ''
Write-Host ("built       out\tests\EngineTests.exe")
Write-Host ("built       out\tests\UiSelTests.exe")
