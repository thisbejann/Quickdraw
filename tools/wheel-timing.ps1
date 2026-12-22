# Measures the Wheel on the real desktop: open-to-visible time and frame gaps of the open animation and each Selection fade.
# Starts the given Quickdraw.exe with QUICKDRAW_PERF=1 and its own data folder, opens the Wheel -Opens times with Alt+Tab, steps Tab -Steps times
# in each, closes it with Escape (no window switch), then summarizes %LOCALAPPDATA%\Quickdraw\perf.log.
# -Load N keeps N threads busy at normal priority while it measures, the same way every run, and stops them when the
# script ends or fails. -Load 0 measures a quiet machine; -Load ([Environment]::ProcessorCount) keeps every core busy.
# It sends real key presses, so do not type while it runs.
param(
    [Parameter(Mandatory)] [string]$Exe,
    [int]$Opens = 50,
    [int]$Steps = 6,
    [int]$StepMs = 200,
    [int]$Load = 0)

Add-Type @'
using System; using System.Runtime.InteropServices; using System.Threading;
public static class WheelKeys {
    [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
    public static void Down(byte vk) { keybd_event(vk, 0, 0, UIntPtr.Zero); }
    public static void Up(byte vk) { keybd_event(vk, 0, 2, UIntPtr.Zero); }
    public static void Press(byte vk) { Down(vk); Up(vk); }
}
public static class CpuLoad {
    static volatile bool _running;
    public static void Start(int threads) {
        _running = true;
        for (var i = 0; i < threads; i++) {
            // Background threads also end with this process, if the script is killed before Stop runs.
            new Thread(() => { var x = 0.0; while (_running) x = Math.Sqrt(x + 1); }) { IsBackground = true }.Start();
        }
    }
    public static void Stop() { _running = false; }
}
'@
$Alt, $Tab, $Escape = 0x12, 0x09, 0x1B

function Get-Percentile([double[]]$Values, [double]$P) {
    $sorted = @($Values | Sort-Object)
    if ($sorted.Count -eq 0) { return 0 }
    $sorted[[Math]::Min($sorted.Count - 1, [int][Math]::Ceiling($P / 100 * $sorted.Count) - 1)]
}

Get-Process Quickdraw -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 500
$log = Join-Path $env:LOCALAPPDATA 'Quickdraw\perf.log'
if (Test-Path $log) { Remove-Item $log }
$env:QUICKDRAW_PERF = '1'
# Its own settings, enabled and muted, so the user's settings neither stop the run nor change.
$data = Join-Path ([IO.Path]::GetTempPath()) 'quickdraw-wheel-timing'
New-Item -ItemType Directory -Force $data | Out-Null
Set-Content (Join-Path $data 'settings.json') '{"Muted":true,"Enabled":true}' -Encoding ascii
$app = Start-Process $Exe -ArgumentList '--data-dir', "`"$data`"" -PassThru
try {
    Start-Sleep -Seconds 3
    [CpuLoad]::Start($Load)
    Start-Sleep -Seconds 1
    foreach ($open in 1..$Opens) {
        [WheelKeys]::Down($Alt); Start-Sleep -Milliseconds 50
        [WheelKeys]::Press($Tab); Start-Sleep -Milliseconds $StepMs
        foreach ($step in 2..$Steps) { [WheelKeys]::Press($Tab); Start-Sleep -Milliseconds $StepMs }
        [WheelKeys]::Press($Escape); Start-Sleep -Milliseconds 50
        [WheelKeys]::Up($Alt); Start-Sleep -Milliseconds 500
    }
}
finally {
    [CpuLoad]::Stop()
    [WheelKeys]::Up($Alt)
    Stop-Process $app -Force -ErrorAction SilentlyContinue
}

$lines = @(Get-Content $log -ErrorAction SilentlyContinue)
if (-not ($lines -match 'open-to-visible')) { throw "The Wheel never opened, so $log has no timings. Is another Quickdraw holding Alt+Tab?" }
$lines
$openTimes = @($lines | Select-String 'open-to-visible ([\d.]+) ms' | ForEach-Object { [double]$_.Matches[0].Groups[1].Value })
$fadeGaps = @($lines | Select-String 'fade: .*max gap ([\d.]+) ms' | ForEach-Object { [double]$_.Matches[0].Groups[1].Value })
$allGaps = @($lines | Select-String 'gaps \[(.*)\]' | ForEach-Object { $_.Matches[0].Groups[1].Value -split ' ' } | ForEach-Object { [double]$_ } | Sort-Object)
$frame = $allGaps[[int]($allGaps.Count / 2)]
$fast = @($openTimes | Where-Object { $_ -le 60 }).Count
$dropped = @($fadeGaps | Where-Object { $_ -gt $frame * 1.5 }).Count
''
"load: $Load busy threads on $([Environment]::ProcessorCount) logical cores"
"open-to-visible over $($openTimes.Count) opens: p50 $(Get-Percentile $openTimes 50), p95 $(Get-Percentile $openTimes 95), max $(Get-Percentile $openTimes 100) ms; within 60 ms: $fast ($([Math]::Round(100 * $fast / [Math]::Max(1, $openTimes.Count)))%)"
foreach ($name in 'snapshot', 'tick', 'build', 'capture', 'render', 'first frame') {
    $pattern = if ($name -eq 'snapshot') { '^\S+ snapshot ([\d.]+) ms' } else { "[:,] $name ([\d.]+)" }
    $times = @($lines | Select-String $pattern | ForEach-Object { [double]$_.Matches[0].Groups[1].Value })
    "  ${name}: p50 $(Get-Percentile $times 50), p95 $(Get-Percentile $times 95), max $(Get-Percentile $times 100) ms"
}
"Selection fades: $($fadeGaps.Count), with a gap over 1.5 frames (frame $frame ms): $dropped ($([Math]::Round(100 * $dropped / [Math]::Max(1, $fadeGaps.Count)))%)"
$openGaps = @($lines | Select-String ' open: .*max gap ([\d.]+) ms' | ForEach-Object { [double]$_.Matches[0].Groups[1].Value })
$openDropped = @($openGaps | Where-Object { $_ -gt $frame * 1.5 }).Count
"open animations: $($openGaps.Count), with a gap over 1.5 frames: $openDropped ($([Math]::Round(100 * $openDropped / [Math]::Max(1, $openGaps.Count)))%)"
