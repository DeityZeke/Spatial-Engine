[CmdletBinding()]
param(
    [string] $GodotDirectory = 'D:/Program Files/Godot_v4.7.2-stable_mono_win64',
    [string] $Output = 'docs/evidence/r1.7h5',
    [switch] $SkipCaptures
)
$ErrorActionPreference = 'Stop'
& "$PSScriptRoot/Check-R17H4Viewer.ps1" -GodotDirectory $GodotDirectory -SkipCaptures
if (!$SkipCaptures) {
    $godot = Join-Path $GodotDirectory 'Godot_v4.7.2-stable_mono_win64_console.exe'
    $out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
    [IO.Directory]::CreateDirectory($out) | Out-Null
    $views = [ordered]@{
        'regional'='--octree-comparison-radius'; 'nearest'='--octree-comparison-nearest'
        'associations'='--object-publication-group'; 'native'='--native-compact'
        'streaming'='--native-directory-streaming'; 'historical'='--object-publication-history'; 'mixed'='--application-mixed'
    }
    foreach ($name in $views.Keys) {
        & $godot --path tools/Spatial.Viewer --audio-driver Dummy --resolution 1440x1000 -- $views[$name] "--capture=$out/$name.png"
        if ($LASTEXITCODE) { throw "H5 viewer capture failed at $name." }
    }
}
