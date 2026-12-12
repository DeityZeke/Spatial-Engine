[CmdletBinding()]
param([string] $GodotDirectory='D:/Program Files/Godot_v4.7.2-stable_mono_win64',
    [string] $Output='docs/evidence/r2.2', [switch] $SkipCaptures)
$ErrorActionPreference = 'Stop'
& "$PSScriptRoot/Check-R21Viewer.ps1" -GodotDirectory $GodotDirectory -SkipCaptures
if (!$SkipCaptures) {
    $godot = Join-Path $GodotDirectory 'Godot_v4.7.2-stable_mono_win64_console.exe'
    $out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
    [IO.Directory]::CreateDirectory($out) | Out-Null
    foreach ($capture in 'closed','open','held','above','unavailable') {
        & $godot --path tools/Spatial.Viewer --audio-driver Dummy --resolution 1440x1000 -- "--wind-shelter=$capture" "--capture=$out/shelter-$capture.png"
        if ($LASTEXITCODE) { throw "R2.2 viewer capture failed at $capture." }
    }
}
