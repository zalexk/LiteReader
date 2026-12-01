#requires -Version 5
<#
Capture a window to PNG using PrintWindow (PW_RENDERFULLCONTENT).
Usage: powershell -File tools/capture.ps1 -Hwnd 123456 -Out out\shot.png
ASCII-only on purpose.
#>
param(
    [Parameter(Mandatory = $true)][long]$Hwnd,
    [Parameter(Mandatory = $true)][string]$Out
)

$ErrorActionPreference = "Stop"

Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class WinShot
{
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")]
    public static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

    [DllImport("user32.dll")]
    public static extern bool PrintWindow(IntPtr hWnd, IntPtr hdc, uint flags);

    [DllImport("user32.dll")]
    public static extern bool IsWindow(IntPtr hWnd);

    public static string Capture(IntPtr hwnd, string path, uint flags)
    {
        if (!IsWindow(hwnd)) { return "not a window"; }
        RECT rect;
        if (!GetWindowRect(hwnd, out rect)) { return "GetWindowRect failed"; }
        int width = rect.Right - rect.Left;
        int height = rect.Bottom - rect.Top;
        if (width <= 0 || height <= 0) { return "empty rect"; }
        using (Bitmap bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb))
        {
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                IntPtr hdc = graphics.GetHdc();
                try
                {
                    if (!PrintWindow(hwnd, hdc, flags)) { return "PrintWindow returned false"; }
                }
                finally { graphics.ReleaseHdc(hdc); }
            }
            bitmap.Save(path, ImageFormat.Png);
        }
        return "ok " + width + "x" + height;
    }
}
"@

$path = Join-Path (Get-Location) $Out
New-Item -ItemType Directory -Force -Path (Split-Path -Parent $path) | Out-Null
Write-Host ("capture  hwnd={0} flags=2" -f $Hwnd)
$result = [WinShot]::Capture([IntPtr]$Hwnd, $path, 2)
Write-Host ("result   {0}" -f $result)
if (Test-Path $path) { Write-Host ("saved    {0} ({1} bytes)" -f $path, (Get-Item $path).Length) }
