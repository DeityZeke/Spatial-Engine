[CmdletBinding()]
param([string] $GodotDirectory = 'D:/Program Files/Godot_v4.7.2-stable_mono_win64',
    [string] $Output = 'docs/evidence/r2.0', [switch] $SkipCaptures)
$ErrorActionPreference = 'Stop'
& "$PSScriptRoot/Check-R18Viewer.ps1" -GodotDirectory $GodotDirectory -SkipCaptures
if (!$SkipCaptures) {
    $godot = Join-Path $GodotDirectory 'Godot_v4.7.2-stable_mono_win64_console.exe'
    $out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
    [IO.Directory]::CreateDirectory($out) | Out-Null
    foreach ($depth in 3,5,9) {
        & $godot --path tools/Spatial.Viewer --audio-driver Dummy --resolution 1440x1000 -- "--wind=$depth" "--capture=$out/wind-depth-$depth.png"
        if ($LASTEXITCODE) { throw "Wind viewer capture failed at depth $depth." }
    }
}
