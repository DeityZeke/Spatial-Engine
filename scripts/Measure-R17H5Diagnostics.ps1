[CmdletBinding()]
param([string] $Output = 'artifacts/r1.7h5-diagnostics')

$ErrorActionPreference = 'Stop'
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
[IO.Directory]::CreateDirectory($out) | Out-Null
$dll = 'benchmarks/Spatial.Benchmarks/bin/Release/net11.0/Spatial.Benchmarks.dll'
$tier = $env:DOTNET_TieredCompilation
$pgo = $env:DOTNET_TieredPGO
try {
    $env:DOTNET_TieredCompilation = '0'
    $env:DOTNET_TieredPGO = '0'
    foreach ($fixture in @(@{Size=10000; Scene='objects'}, @{Size=2048; Scene='coincident'})) {
        foreach ($profile in 'loose','distance-sorted','distance-best','distance-mask','assoc-coord','assoc-terminal-best') {
            $raw = & dotnet $dll r1.7h2-diagnostics $profile $fixture.Size $fixture.Scene
            if ($LASTEXITCODE) { throw "Diagnostic failed at $profile / $($fixture.Scene)." }
            $parsed = $raw | ConvertFrom-Json
            $expected = if ($fixture.Scene -eq 'coincident') { 48 } else { 32 }
            if ($parsed.Rows.Count -ne $expected) { throw "Incomplete nearest attribution at $profile." }
            [IO.File]::WriteAllText((Join-Path $out "nearest-$($fixture.Scene)-$profile.json"), ($raw + [char]10))
        }
    }
    $raw = & dotnet $dll r1.7h3-baseline 10000 objects
    if ($LASTEXITCODE) { throw 'Baseline movement diagnostic failed.' }
    [IO.File]::WriteAllText((Join-Path $out 'association-phases.json'), ($raw + [char]10))
} finally {
    $env:DOTNET_TieredCompilation = $tier
    $env:DOTNET_TieredPGO = $pgo
}
