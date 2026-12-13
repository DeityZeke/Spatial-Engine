[CmdletBinding()]
param([string] $GodotDirectory='D:/Program Files/Godot_v4.7.2-stable_mono_win64',
    [string] $Output='docs/evidence/ahff.3a', [switch] $SkipCaptures)
$ErrorActionPreference = 'Stop'
& "$PSScriptRoot/Check-AHFF2AViewer.ps1" -GodotDirectory $GodotDirectory -SkipCaptures
$godot = Join-Path $GodotDirectory 'Godot_v4.7.2-stable_mono_win64_console.exe'
& $godot --headless --path tools/Spatial.Viewer -- --verify-ahff-active
if ($LASTEXITCODE) { throw 'AHFF active viewer verification failed.' }
if (!$SkipCaptures) {
    $out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
    [IO.Directory]::CreateDirectory($out) | Out-Null
    foreach ($preset in 'moving','held') {
        & $godot --path tools/Spatial.Viewer --audio-driver Dummy --resolution 1440x1000 -- "--ahff-active=$preset" "--capture=$out/viewer-$preset.png"
        if ($LASTEXITCODE) { throw "AHFF.3A viewer capture failed at $preset." }
    }
}
