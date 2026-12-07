$ErrorActionPreference = "Stop"
$RootDir = Split-Path -Parent $PSScriptRoot
$OutDir = Join-Path $RootDir "store-assets\screenshots"
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$ExePath = Join-Path $RootDir "dist\PDFPack.exe"
if (-not (Test-Path $ExePath)) { throw "Missing $ExePath" }

Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.Windows.Forms
Add-Type @"
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

public class PdfCapHelper {
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left, Top, Right, Bottom; }
    public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int X, int Y);
    [DllImport("user32.dll")] public static extern void mouse_event(uint dwFlags, int dx, int dy, uint dwData, UIntPtr dwExtraInfo);

    public static List<IntPtr> FindPidWindows(uint pid, string titleContains) {
        var list = new List<IntPtr>();
        EnumWindows((h, l) => {
            if (!IsWindowVisible(h)) return true;
            uint p;
            GetWindowThreadProcessId(h, out p);
            if (p != pid) return true;
            RECT r; GetWindowRect(h, out r);
            if ((r.Right - r.Left) < 20 || (r.Bottom - r.Top) < 15) return true;
            var sb = new StringBuilder(256);
            GetWindowText(h, sb, 256);
            if (string.IsNullOrEmpty(titleContains) || sb.ToString().IndexOf(titleContains, StringComparison.OrdinalIgnoreCase) >= 0) list.Add(h);
            return true;
        }, IntPtr.Zero);
        return list;
    }
    public static void LeftClick(int x, int y) {
        SetCursorPos(x, y); System.Threading.Thread.Sleep(80);
        mouse_event(0x0002, 0, 0, 0, UIntPtr.Zero); mouse_event(0x0004, 0, 0, 0, UIntPtr.Zero);
    }
}
"@
[PdfCapHelper]::SetProcessDPIAware() | Out-Null

function Save-FullScreen([string]$fileName) {
    $bounds = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
    $bmp = New-Object System.Drawing.Bitmap $bounds.Width, $bounds.Height
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.CopyFromScreen($bounds.Location, [System.Drawing.Point]::Empty, $bounds.Size)
    $outPath = Join-Path $OutDir $fileName
    $bmp.Save($outPath, [System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose(); $bmp.Dispose()
    Write-Host "Saved $outPath ($($bounds.Width)x$($bounds.Height))" -ForegroundColor Green
}

$SampleDir = Join-Path $env:TEMP "PDFPack_Showcase"
if (Test-Path $SampleDir) { Remove-Item -Recurse -Force $SampleDir }
New-Item -ItemType Directory -Force -Path $SampleDir | Out-Null

Start-Sleep -Seconds 2
$shell = New-Object -ComObject Shell.Application
$shell.MinimizeAll()
Start-Sleep -Milliseconds 800

Get-Process PDFPack -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
$proc = Start-Process -FilePath $ExePath -ArgumentList "--showcase", "`"$SampleDir`"" -PassThru
Start-Sleep -Seconds 3

$wins = [PdfCapHelper]::FindPidWindows([uint32]$proc.Id, "PDFPack by GrafiGrow")
if ($wins.Count -gt 0) {
    $mHwnd = $wins[0]
    $mr = New-Object PdfCapHelper+RECT
    [PdfCapHelper]::GetWindowRect($mHwnd, [ref]$mr) | Out-Null
    $bounds = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
    $wa = [System.Windows.Forms.Screen]::PrimaryScreen.WorkingArea
    $winW = $mr.Right - $mr.Left
    $winH = $mr.Bottom - $mr.Top
    $sc = $winW / 940.0
    $mx = [int](($bounds.Width - $winW) / 2)
    $my = [int](($wa.Bottom - $winH) / 2)
    [PdfCapHelper]::SetWindowPos($mHwnd, [IntPtr](-1), $mx, $my, 0, 0, 0x0001) | Out-Null
    Start-Sleep -Milliseconds 300
    Save-FullScreen "01-merge-studio.png"

    [PdfCapHelper]::LeftClick($mx + [int](277 * $sc), $my + [int](123 * $sc))
    Start-Sleep -Milliseconds 500
    Save-FullScreen "02-split-extract.png"

    [PdfCapHelper]::LeftClick($mx + [int](451 * $sc), $my + [int](123 * $sc))
    Start-Sleep -Milliseconds 500
    Save-FullScreen "03-images-to-pdf.png"

    [PdfCapHelper]::LeftClick($mx + [int](625 * $sc), $my + [int](123 * $sc))
    Start-Sleep -Milliseconds 500
    Save-FullScreen "04-pdf-to-images.png"
}

Stop-Process -Id $proc.Id -Force -ErrorAction SilentlyContinue
if (Test-Path $SampleDir) { Remove-Item -Recurse -Force $SampleDir }
Start-Sleep -Milliseconds 300
$shell.UndoMinimizeAll()
Write-Host "ALL PDFPACK SCREENSHOTS CAPTURED in $OutDir" -ForegroundColor Cyan
