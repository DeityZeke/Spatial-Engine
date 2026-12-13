[CmdletBinding()]
param([string] $GodotDirectory='D:/Program Files/Godot_v4.7.2-stable_mono_win64',
    [string] $Output='docs/evidence/r2.4', [switch] $SkipCaptures)
$ErrorActionPreference = 'Stop'
& "$PSScriptRoot/Check-R23Viewer.ps1" -GodotDirectory $GodotDirectory -SkipCaptures
if (!$SkipCaptures) {
    $godot = Join-Path $GodotDirectory 'Godot_v4.7.2-stable_mono_win64_console.exe'
    $out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
    [IO.Directory]::CreateDirectory($out) | Out-Null
    $captures = [ordered]@{ 'base-prepared'='--wind=5'; 'shelter-opening'='--wind-shelter=open';
        'directional-roof'='--wind-directional=vertical'; 'courtyard-single'='--wind-integrated=single';
        'courtyard-mixed'='--wind-integrated=mixed'; 'courtyard-held'='--wind-integrated=held' }
    foreach ($capture in $captures.Keys) {
        & $godot --path tools/Spatial.Viewer --audio-driver Dummy --resolution 1440x1000 -- $captures[$capture] "--capture=$out/$capture.png"
        if ($LASTEXITCODE) { throw "R2.4 viewer capture failed at $capture." }
    }
}
