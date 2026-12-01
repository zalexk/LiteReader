# Shared helpers for the LiteReader build scripts.
# ASCII-only on purpose: Windows PowerShell 5.1 reads .ps1 as ANSI when there is no BOM.

function Get-LiteReaderRoot {
    return (Split-Path -Parent $PSScriptRoot)
}

function Get-CscPath {
    $candidates = @(
        (Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'),
        (Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe')
    )
    foreach ($candidate in $candidates) {
        if (Test-Path $candidate) { return $candidate }
    }
    throw 'csc.exe not found (need .NET Framework 4.x, shipped with Windows 10/11).'
}

function New-PdfiumResource {
    param([Parameter(Mandatory = $true)][string]$Root)

    $vendor = Join-Path $Root 'vendor\pdfium.dll'
    if (-not (Test-Path $vendor)) {
        throw 'vendor\pdfium.dll is missing. See THIRD-PARTY-NOTICES.md for how to obtain it.'
    }

    $buildDir = Join-Path $Root 'build'
    New-Item -ItemType Directory -Force -Path $buildDir | Out-Null
    $resource = Join-Path $buildDir 'pdfium.dll.deflate'

    $pdfiumBytes = [System.IO.File]::ReadAllBytes($vendor)
    $sha = (Get-FileHash -Algorithm SHA256 -Path $vendor).Hash
    Write-Host ("pdfium.dll  {0:N0} bytes  sha256={1}" -f $pdfiumBytes.Length, $sha)

    $mem = New-Object System.IO.MemoryStream
    $deflate = New-Object System.IO.Compression.DeflateStream($mem, [System.IO.Compression.CompressionMode]::Compress)
    $deflate.Write($pdfiumBytes, 0, $pdfiumBytes.Length)
    $deflate.Close()
    $compressed = $mem.ToArray()
    $mem.Dispose()
    [System.IO.File]::WriteAllBytes($resource, $compressed)
    Write-Host ("compressed {0:N0} bytes ({1:P1})" -f $compressed.Length, ($compressed.Length / $pdfiumBytes.Length))
    return $resource
}

function Invoke-Csc {
    param(
        [Parameter(Mandatory = $true)][string]$Csc,
        [Parameter(Mandatory = $true)][string[]]$Arguments,
        [Parameter(Mandatory = $true)][string]$Label
    )

    & $Csc $Arguments
    if ($LASTEXITCODE -ne 0) {
        throw ("csc failed for " + $Label + " (exit " + $LASTEXITCODE + ")")
    }
}

function Get-RelativePath {
    param(
        [Parameter(Mandatory = $true)][string]$Root,
        [Parameter(Mandatory = $true)][string]$FullPath
    )

    if ($FullPath.StartsWith($Root, [System.StringComparison]::OrdinalIgnoreCase)) {
        return $FullPath.Substring($Root.Length).TrimStart('\', '/')
    }
    return $FullPath
}
