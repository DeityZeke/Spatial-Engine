[CmdletBinding()]
param([string] $GodotDirectory='D:/Program Files/Godot_v4.7.2-stable_mono_win64',
    [string] $Output='docs/evidence/ahff.2a', [switch] $SkipCaptures)
$ErrorActionPreference = 'Stop'
& "$PSScriptRoot/Check-AHFF1Viewer.ps1" -GodotDirectory $GodotDirectory -SkipCaptures
if (!$SkipCaptures) {
    $godot = Join-Path $GodotDirectory 'Godot_v4.7.2-stable_mono_win64_console.exe'
    $out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
    [IO.Directory]::CreateDirectory($out) | Out-Null
    foreach ($capture in 'deep-explicit','deep','deep-miss','split','recompressed','absolute') {
        & $godot --path tools/Spatial.Viewer --audio-driver Dummy --resolution 1440x1000 "--" "--ahff-local=$capture" "--capture=$out/viewer-$capture.png"
        if ($LASTEXITCODE) { throw "AHFF.2A viewer capture failed at $capture." }
    }
}
