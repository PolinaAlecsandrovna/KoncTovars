param(
    [Parameter(Mandatory=$true)][int]$ProcessId,
    [Parameter(Mandatory=$true)][string]$TitlePart,
    [Parameter(Mandatory=$true)][string]$OutFile
)

Add-Type -AssemblyName System.Drawing

$sig = @'
using System;
using System.Runtime.InteropServices;
using System.Text;

public class Win32Cap2
{
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int count);
    [DllImport("user32.dll")] public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr hWnd, IntPtr hdcBlt, uint nFlags);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

    public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left; public int Top; public int Right; public int Bottom; }
}
'@

if (-not ('Win32Cap2' -as [type])) {
    Add-Type -TypeDefinition $sig
}

$script:foundWindow = [IntPtr]::Zero
$script:targetProcess = $ProcessId

$callback = [Win32Cap2+EnumWindowsProc]{
    param([IntPtr]$hWnd, [IntPtr]$lParam)

    $windowProcess = [uint32]0
    [Win32Cap2]::GetWindowThreadProcessId($hWnd, [ref]$windowProcess) | Out-Null

    if ([int]$windowProcess -ne $script:targetProcess) { return $true }
    if (-not [Win32Cap2]::IsWindowVisible($hWnd)) { return $true }

    $buffer = New-Object System.Text.StringBuilder 512
    [Win32Cap2]::GetWindowText($hWnd, $buffer, 512) | Out-Null
    $windowTitle = $buffer.ToString()

    if ($windowTitle -like "*$TitlePart*") {
        $script:foundWindow = $hWnd
        return $false
    }
    return $true
}

[Win32Cap2]::EnumWindows($callback, [IntPtr]::Zero) | Out-Null

if ($script:foundWindow -eq [IntPtr]::Zero) {
    Write-Output "NOT_FOUND"
    exit 1
}

$rect = New-Object Win32Cap2+RECT
[Win32Cap2]::GetWindowRect($script:foundWindow, [ref]$rect) | Out-Null

$width = $rect.Right - $rect.Left
$height = $rect.Bottom - $rect.Top

$bitmap = New-Object System.Drawing.Bitmap $width, $height
$graphics = [System.Drawing.Graphics]::FromImage($bitmap)
$hdc = $graphics.GetHdc()

# PW_RENDERFULLCONTENT = 2 — корректно снимает WPF-окно даже под другими окнами
[Win32Cap2]::PrintWindow($script:foundWindow, $hdc, 2) | Out-Null

$graphics.ReleaseHdc($hdc)
$bitmap.Save($OutFile, [System.Drawing.Imaging.ImageFormat]::Png)
$graphics.Dispose()
$bitmap.Dispose()

Write-Output "OK ${width}x${height}"