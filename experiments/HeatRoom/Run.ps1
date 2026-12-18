[CmdletBinding()]
param(
    [ValidateSet('Run','Replay','Measure','Verify')]
    [string]$Mode = 'Run',
    [string]$Output,
    [string]$Godot = 'D:\Program Files\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe'
)
$ErrorActionPreference = 'Stop'
if (!$Output) {
    if ($Mode -eq 'Replay') {
        $Output = Join-Path $PSScriptRoot 'Results'
    } else {
        $Output = Join-Path $PSScriptRoot ("..\..\artifacts\HeatRoom\" + (Get-Date -Format 'yyyyMMdd-HHmmss'))
    }
}
$Output = [IO.Path]::GetFullPath($Output)
$project = Join-Path $PSScriptRoot 'Player'
$recording = Join-Path $Output 'replay.json.gz'
if ($Mode -ne 'Replay') {
    $sim = Join-Path $PSScriptRoot 'Simulation\HeatRoom.csproj'
    dotnet run --project $sim -c Release -- $Output
    if ($LASTEXITCODE) { throw "HeatRoom simulation failed with exit code $LASTEXITCODE" }
}
if ($Mode -eq 'Measure') { return }
if (!(Test-Path -LiteralPath $recording)) { throw "Missing recording $recording" }
$playerArgs = '--path "{0}" -- --replay="{1}"' -f $project,$recording
if ($Mode -ne 'Verify') {
    Start-Process -FilePath $Godot -ArgumentList $playerArgs
    return
}

$playerArgs = '--quit-after 275 ' + $playerArgs + (' --verify="{0}"' -f $Output)
$started = Get-Date
$player = Start-Process -FilePath $Godot -ArgumentList $playerArgs -WindowStyle Hidden -PassThru
$peak = 0
$cpu = 0
while (!$player.WaitForExit(50)) {
    $player.Refresh()
    if (!$player.HasExited) {
        $peak = [Math]::Max([long]$peak, $player.PeakWorkingSet64)
        $cpu = $player.TotalProcessorTime.TotalSeconds
    }
}
if ($player.ExitCode) { throw "Godot failed with exit code $($player.ExitCode)" }
foreach ($name in 'Player.txt','frame-30.png','frame-158.png','frame-261.png') {
    $file = Get-Item -LiteralPath (Join-Path $Output $name)
    if ($file.LastWriteTime -lt $started -or !$file.Length) { throw "No fresh $name from Godot" }
}
$metrics = Get-Content -LiteralPath (Join-Path $Output 'Player.txt') -Encoding UTF8
$cost = "The player process used approximately {0:F2} CPU seconds and peaked at {1:F2} MiB resident, sampled every 50 ms." -f $cpu,($peak/1MB)
$metrics
$cost
$report = Join-Path $Output 'Report.md'
@"

## Godot playback

$($metrics[0]). $($metrics[1]) GPU $($metrics[2]).

$cost This 60 FPS capped verification pass samples the entire timeline in 261 frames and includes three PNG captures. Static allocation is Godot's internal counter. The benchmark excludes simulation work.

| Plume and ceiling spread | Two-second hold | Cooled room |
|---|---|---|
| ![Spread](frame-30.png) | ![Hold](frame-158.png) | ![End](frame-261.png) |
"@ | Add-Content -LiteralPath $report -Encoding UTF8
Write-Output $report
