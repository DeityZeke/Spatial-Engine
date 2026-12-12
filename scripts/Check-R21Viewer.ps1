[CmdletBinding()]
param([string] $GodotDirectory='D:/Program Files/Godot_v4.7.2-stable_mono_win64',
    [string] $Output='docs/evidence/r2.1', [switch] $SkipCaptures)
$ErrorActionPreference = 'Stop'
& "$PSScriptRoot/Check-R20Viewer.ps1" -GodotDirectory $GodotDirectory -SkipCaptures
if (!$SkipCaptures) {
    $godot = Join-Path $GodotDirectory 'Godot_v4.7.2-stable_mono_win64_console.exe'
    $out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
    [IO.Directory]::CreateDirectory($out) | Out-Null
    foreach ($capture in @(
        @{ Name='dense-depth-3'; Arguments=@('--wind=3') },
        @{ Name='dense-depth-5'; Arguments=@('--wind=5') },
        @{ Name='sparse-depth-9'; Arguments=@('--wind=9','--wind-sparse') },
        @{ Name='held-depth-5'; Arguments=@('--wind=5','--wind-held') }
    )) {
        $arguments = $capture.Arguments
        & $godot --path tools/Spatial.Viewer --audio-driver Dummy --resolution 1440x1000 -- @arguments "--capture=$out/$($capture.Name).png"
        if ($LASTEXITCODE) { throw "R2.1 viewer capture failed at $($capture.Name)." }
    }
}
