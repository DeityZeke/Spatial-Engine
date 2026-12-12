[CmdletBinding()]
param(
    [string] $GodotDirectory = 'D:/Program Files/Godot_v4.7.2-stable_mono_win64',
    [string] $Output = 'docs/evidence/r1.7h3',
    [switch] $SkipCaptures
)

$ErrorActionPreference = 'Stop'
$godot = Join-Path $GodotDirectory 'Godot_v4.7.2-stable_mono_win64_console.exe'
$sources = Join-Path $GodotDirectory 'GodotSharp/Tools/nupkgs'
$previous = $env:RestoreSources
try {
    $env:RestoreSources = $sources
    dotnet build tools/Spatial.Viewer/Spatial.Viewer.csproj "-p:RestoreSources=$sources" -p:NuGetAudit=false --nologo
    if ($LASTEXITCODE) { throw 'Viewer build failed.' }
    & $godot --headless --path tools/Spatial.Viewer --build-solutions --quit
    if ($LASTEXITCODE) { throw 'Godot editor build failed.' }
    & $godot --headless --path tools/Spatial.Viewer --quit-after 60 -- --verify
    if ($LASTEXITCODE) { throw 'Godot viewer verification failed.' }
    if (!$SkipCaptures) {
        $out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
        [IO.Directory]::CreateDirectory($out) | Out-Null
        foreach ($mode in 'same','cross','promote','demote','group','history') {
            & $godot --path tools/Spatial.Viewer --audio-driver Dummy --resolution 1440x1000 -- "--object-publication-$mode" "--capture=$out/object-$mode.png"
            if ($LASTEXITCODE) { throw "Godot capture failed for $mode." }
        }
    }
} finally {
    $env:RestoreSources = $previous
}
