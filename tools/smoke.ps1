# Publishes Quickdraw.exe exactly as a release does, then checks the .exe that would ship.
# CI runs it on every PR and the release workflow uploads the .exe it checked. Windows PowerShell 5.1.
# -NoPublish checks the artifacts/ already there, so a check can be shown failing on a doctored build.
param(
    [Parameter(Mandatory)] [string]$Version,
    [switch]$NoPublish,
    [int]$MaxBytes = 2MB,
    [int]$TimeoutSeconds = 60)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$artifacts = Join-Path $root 'artifacts'
$exe = Join-Path $artifacts 'Quickdraw.exe'

if (-not $NoPublish) {
    dotnet publish (Join-Path $root 'src\Quickdraw.App') -c Release -p:PublishProfile=SingleFile "-p:Version=$Version"
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish exited $LASTEXITCODE" }
}

$failures = @()
function Check([string]$Name, [bool]$Passed, [string]$Detail) {
    $mark = if ($Passed) { 'pass' } else { 'FAIL' }
    Write-Host "[$mark] $Name - $Detail"
    if (-not $Passed) { $script:failures += $Name }
}

# (a) Costura packs every .dll into the .exe, so anything else here would ship loose.
$files = @(Get-ChildItem $artifacts -File -Recurse | ForEach-Object { $_.FullName.Substring($artifacts.Length + 1) })
Check '(a) only Quickdraw.exe' (($files.Count -eq 1) -and ($files[0] -eq 'Quickdraw.exe')) ($files -join ', ')
if (-not (Test-Path $exe)) { throw 'No Quickdraw.exe to check.' }

# (b)
$productVersion = (Get-Item $exe).VersionInfo.ProductVersion
Check '(b) ProductVersion' ($productVersion -eq $Version) "$productVersion, expected $Version"

# (c) A Debug build marks the assembly DisableOptimizations. Loaded from bytes so the .exe isn't locked.
$assembly = [Reflection.Assembly]::ReflectionOnlyLoad([IO.File]::ReadAllBytes($exe))
$debuggable = [Reflection.CustomAttributeData]::GetCustomAttributes($assembly) |
    Where-Object { $_.AttributeType.FullName -eq 'System.Diagnostics.DebuggableAttribute' }
$modes = if ($debuggable) { [Diagnostics.DebuggableAttribute+DebuggingModes]$debuggable.ConstructorArguments[0].Value } else { 'none' }
$optimized = -not ($debuggable -and ($modes -band [Diagnostics.DebuggableAttribute+DebuggingModes]::DisableOptimizations))
Check '(c) Release build' $optimized "DebuggableAttribute: $modes"

# (d)
$bytes = (Get-Item $exe).Length
Check '(d) size' ($bytes -le $MaxBytes) ('{0:N0} bytes, ceiling {1:N0}' -f $bytes, $MaxBytes)

# (e) Starts for real (settings, Pins, hooks, tray, mutex) against a throwaway data folder, then exits.
$dataDir = Join-Path ([IO.Path]::GetTempPath()) ('quickdraw-smoke-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory $dataDir | Out-Null
try {
    $process = Start-Process $exe -ArgumentList '--self-test', '--data-dir', "`"$dataDir`"" -PassThru
    if ($process.WaitForExit($TimeoutSeconds * 1000)) {
        $detail = "exit code $($process.ExitCode)"
        $passed = $process.ExitCode -eq 0
    } else {
        $process.Kill()
        $detail = "still running after $TimeoutSeconds s"
        $passed = $false
    }
    $log = Join-Path $dataDir 'self-test.log'
    if (Test-Path $log) {
        $lines = @(Get-Content $log)
        $detail += '; ' + ($lines -join ' | ')
        # Allowed on a CI runner, which may not let a process hook the keyboard.
        if ($passed -and ($lines -contains 'key hook: missing')) { Write-Host '::warning::The keyboard hook could not be installed.' }
    }
    Check '(e) --self-test' $passed $detail
} finally {
    Remove-Item $dataDir -Recurse -Force
}

if ($failures.Count -gt 0) {
    Write-Host "Smoke test failed: $($failures -join ', ')"
    exit 1
}
Write-Host 'Smoke test passed.'
