[CmdletBinding()]
param(
    [string] $GodotDirectory = 'D:/Program Files/Godot_v4.7.2-stable_mono_win64',
    [string] $Output = 'docs/evidence/r1.7h4',
    [switch] $SkipCaptures
)

$ErrorActionPreference = 'Stop'
& "$PSScriptRoot/Check-R17H3Viewer.ps1" -GodotDirectory $GodotDirectory -SkipCaptures
if (!$SkipCaptures) {
    $out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
    [IO.Directory]::CreateDirectory($out) | Out-Null
    $godot = Join-Path $GodotDirectory 'Godot_v4.7.2-stable_mono_win64_console.exe'
    foreach ($mode in 'local','one-partition','distributed','streaming','history','regional') {
        & $godot --path tools/Spatial.Viewer --audio-driver Dummy --resolution 1440x1000 -- "--native-directory-$mode" "--capture=$out/native-$mode.png"
        if ($LASTEXITCODE) { throw "Native directory capture failed for $mode." }
    }
}
