[CmdletBinding()]
param([string] $GodotDirectory='D:/Program Files/Godot_v4.7.2-stable_mono_win64',
    [string] $Output='docs/evidence/ahff.0', [switch] $SkipCaptures)
$ErrorActionPreference = 'Stop'
& "$PSScriptRoot/Check-R24Viewer.ps1" -GodotDirectory $GodotDirectory -SkipCaptures
$godot = Join-Path $GodotDirectory 'Godot_v4.7.2-stable_mono_win64_console.exe'
& $godot --headless --path tools/Spatial.Viewer -- --verify-ahff
if ($LASTEXITCODE) { throw 'AHFF viewer verification failed.' }
if (!$SkipCaptures) {
    $out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
    [IO.Directory]::CreateDirectory($out) | Out-Null
    foreach ($capture in 'uniform','altitude','weighted','full','river-fit') {
        & $godot --path tools/Spatial.Viewer --audio-driver Dummy --resolution 1440x1000 -- "--ahff=$capture" "--capture=$out/viewer-$capture.png"
        if ($LASTEXITCODE) { throw "AHFF viewer capture failed at $capture." }
    }
}
