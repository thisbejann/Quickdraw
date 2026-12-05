# Measures the Wheel on the real desktop: open-to-visible time and frame gaps of the open animation and each wedge sweep.
# Starts the given Quickdraw.exe with QUICKDRAW_PERF=1, opens the Wheel -Opens times with Alt+Tab, steps Tab -Steps times
# in each, closes it with Escape (no window switch), then summarizes %LOCALAPPDATA%\Quickdraw\perf.log.
# It sends real key presses, so do not type while it runs.
param(
    [Parameter(Mandatory)] [string]$Exe,
    [int]$Opens = 4,
    [int]$Steps = 6,
    [int]$StepMs = 200)

Add-Type @'
using System; using System.Runtime.InteropServices;
public static class WheelKeys {
    [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
    public static void Down(byte vk) { keybd_event(vk, 0, 0, UIntPtr.Zero); }
    public static void Up(byte vk) { keybd_event(vk, 0, 2, UIntPtr.Zero); }
    public static void Press(byte vk) { Down(vk); Up(vk); }
}
'@
$Alt, $Tab, $Escape = 0x12, 0x09, 0x1B

Get-Process Quickdraw -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 500
$log = Join-Path $env:LOCALAPPDATA 'Quickdraw\perf.log'
if (Test-Path $log) { Remove-Item $log }
$env:QUICKDRAW_PERF = '1'
$app = Start-Process $Exe -PassThru
Start-Sleep -Seconds 3

foreach ($open in 1..$Opens) {
    [WheelKeys]::Down($Alt); Start-Sleep -Milliseconds 50
    [WheelKeys]::Press($Tab); Start-Sleep -Milliseconds $StepMs
    foreach ($step in 2..$Steps) { [WheelKeys]::Press($Tab); Start-Sleep -Milliseconds $StepMs }
    [WheelKeys]::Press($Escape); Start-Sleep -Milliseconds 50
    [WheelKeys]::Up($Alt); Start-Sleep -Milliseconds 500
}
Stop-Process $app -Force

$lines = Get-Content $log
$lines
$openTimes = $lines | Select-String 'open-to-visible ([\d.]+) ms' | ForEach-Object { [double]$_.Matches[0].Groups[1].Value }
$sweepGaps = $lines | Select-String 'sweep: .*max gap ([\d.]+) ms' | ForEach-Object { [double]$_.Matches[0].Groups[1].Value }
$allGaps = @($lines | Select-String 'gaps \[(.*)\]' | ForEach-Object { $_.Matches[0].Groups[1].Value -split ' ' } | ForEach-Object { [double]$_ } | Sort-Object)
$frame = $allGaps[[int]($allGaps.Count / 2)]
''
"open-to-visible: max $(($openTimes | Measure-Object -Maximum).Maximum) ms over $($openTimes.Count) opens"
"wedge sweeps: $($sweepGaps.Count), with a gap over 1.5 frames (frame $frame ms): $(@($sweepGaps | Where-Object { $_ -gt $frame * 1.5 }).Count)"
