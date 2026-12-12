[CmdletBinding()]
param(
    [string] $GodotDirectory = 'D:/Program Files/Godot_v4.7.2-stable_mono_win64',
    [string] $Output = 'docs/evidence/r1.8',
    [switch] $SkipCaptures
)
$ErrorActionPreference = 'Stop'
& "$PSScriptRoot/Check-R17H5Viewer.ps1" -GodotDirectory $GodotDirectory -SkipCaptures
if (!$SkipCaptures) {
    $godot = Join-Path $GodotDirectory 'Godot_v4.7.2-stable_mono_win64_console.exe'
    $out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
    [IO.Directory]::CreateDirectory($out) | Out-Null
    foreach ($capture in @(
        @{ Name='closed'; Arguments=@('--occupancy-api=compact') },
        @{ Name='historical'; Arguments=@('--occupancy-api=compact','--occupancy-open') },
        @{ Name='unavailable'; Arguments=@('--occupancy-api=uniform','--occupancy-open','--occupancy-gap') }
    )) {
        $arguments = $capture.Arguments
        & $godot --path tools/Spatial.Viewer --audio-driver Dummy --resolution 1440x1000 -- @arguments "--capture=$out/$($capture.Name).png"
        if ($LASTEXITCODE) { throw "R1.8 viewer capture failed at $($capture.Name)." }
    }
}
