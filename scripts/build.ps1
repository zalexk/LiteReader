# LiteReader build script (no .NET SDK required; uses the .NET Framework 4.8 compiler shipped with Windows).
# Output: dist\LiteReader.exe -- single portable exe.
# NOTE: this file is intentionally ASCII-only: Windows PowerShell 5.1 reads .ps1 as ANSI without a BOM.
param(
    [switch]$Clean,
    [string]$OutDir
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root
. (Join-Path $PSScriptRoot '_common.ps1')

$dist = Join-Path $root 'dist'
$buildDir = Join-Path $root 'build'
$manifest = Join-Path $root 'assets\app.manifest'
$icon = Join-Path $root 'assets\app.ico'
if ([string]::IsNullOrEmpty($OutDir)) { $OutDir = $dist }
$OutDir = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutDir)
if (-not (Test-Path $OutDir)) { New-Item -ItemType Directory -Path $OutDir | Out-Null }
$outExe = Join-Path $OutDir 'LiteReader.exe'

if ($Clean) {
    if (Test-Path $dist) { Remove-Item -Recurse -Force $dist }
    if (Test-Path $buildDir) { Remove-Item -Recurse -Force $buildDir }
}
New-Item -ItemType Directory -Force -Path $dist | Out-Null
New-Item -ItemType Directory -Force -Path $buildDir | Out-Null

$csc = Get-CscPath

# 1. embed pdfium.dll as a deflate-compressed resource
$resource = New-PdfiumResource -Root $root

# 2. collect sources
$sources = @(Get-ChildItem -Path (Join-Path $root 'src') -Filter *.cs -Recurse |
    Sort-Object FullName | ForEach-Object { $_.FullName })
if ($sources.Count -eq 0) { throw 'no .cs files under src\' }
Write-Host ("sources     {0} files" -f $sources.Count)

# 3. compile (C# 5; sources are UTF-8 without BOM, so /codepage:65001 is required)
$cscArgs = @(
    '/nologo',
    '/target:winexe',
    '/platform:x64',
    '/optimize+',
    '/debug-',
    '/codepage:65001',
    '/warn:4',
    "/win32manifest:$manifest",
    "/win32icon:$icon",
    "/resource:$resource,pdfium.dll.deflate",
    "/out:$outExe",
    '/r:System.dll',
    '/r:System.Core.dll',
    '/r:System.Drawing.dll',
    '/r:System.Windows.Forms.dll'
) + $sources

Invoke-Csc -Csc $csc -Arguments $cscArgs -Label 'LiteReader.exe'

$size = (Get-Item $outExe).Length
$relExe = Get-RelativePath -Root $root -FullPath $outExe
Write-Host ("built       {0}  {1:N0} bytes ({2:N2} MB)" -f $relExe, $size, ($size / 1MB))
if ($size -gt 6MB) { Write-Warning 'exe larger than 6MB' }

# 4. record build info
@(
    'LiteReader build',
    ('built: ' + (Get-Date -Format 'yyyy-MM-dd HH:mm:ss')),
    ('pdfium sha256: ' + (Get-FileHash -Algorithm SHA256 -Path (Join-Path $root 'vendor\pdfium.dll')).Hash),
    ('exe bytes: ' + $size)
) | Set-Content -Encoding UTF8 (Join-Path $OutDir 'BUILD-INFO.txt')

# 5. ship notices next to the exe (portable distribution folder)
$notices = Join-Path $root 'THIRD-PARTY-NOTICES.md'
if (Test-Path $notices) { Copy-Item -Force $notices (Join-Path $OutDir 'THIRD-PARTY-NOTICES.md') }
