[CmdletBinding()]
param([string] $Output = 'artifacts/r1.7h3-baseline')

$ErrorActionPreference = 'Stop'
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
[IO.Directory]::CreateDirectory($out) | Out-Null
$dll = 'benchmarks/Spatial.Benchmarks/bin/Release/net11.0/Spatial.Benchmarks.dll'
$prior = @{ Tiering=$env:DOTNET_TieredCompilation; Pgo=$env:DOTNET_TieredPGO
    Jit=$env:COMPlus_JitDisasm; JitFile=$env:COMPlus_JitStdOutFile; Assemblies=$env:COMPlus_JitDisasmAssemblies }
try {
    $env:DOTNET_TieredCompilation = '0'
    $env:DOTNET_TieredPGO = '0'
    foreach ($fixture in @(
        @('100','objects'),@('1000','clustered'),@('10000','objects'),@('10000','uniform'),
        @('10000','sparse'),@('2048','coincident'),@('100000','surface'),@('1000000','surface')
    )) {
        $arguments = @('r1.7h3-baseline', $fixture[0], $fixture[1])
        $json = & dotnet $dll @arguments
        if ($LASTEXITCODE) { throw "Failed association baseline for $fixture." }
        $data = $json | ConvertFrom-Json
        if ($data.Population.Ids -ne [int]$fixture[0] -or $data.Moves -ne 64 -or !$data.Population.Histogram) {
            throw "Incomplete attribution for $fixture."
        }
        [IO.File]::WriteAllText((Join-Path $out "baseline-$($fixture[1])-$($fixture[0]).json"), $json + [char]10)
    }
    $env:COMPlus_JitDisasm = '*AssociationQueries*:Nearest *AssociationItemIndex*Source*:At *AssociationTerminal*:At'
    $env:COMPlus_JitDisasmAssemblies = 'Spatial.Benchmarks'
    $env:COMPlus_JitStdOutFile = Join-Path $out 'association-reader.asm'
    & dotnet $dll r1.7h-worker objects assoc-terminal 1000 objects | Out-Null
    if ($LASTEXITCODE -or !(Test-Path $env:COMPlus_JitStdOutFile)) { throw 'Missing generated code for the association reader.' }
} finally {
    $env:DOTNET_TieredCompilation = $prior.Tiering
    $env:DOTNET_TieredPGO = $prior.Pgo
    $env:COMPlus_JitDisasm = $prior.Jit
    $env:COMPlus_JitStdOutFile = $prior.JitFile
    $env:COMPlus_JitDisasmAssemblies = $prior.Assemblies
}
