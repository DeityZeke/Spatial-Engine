[CmdletBinding()]
param(
    [string] $Output = 'artifacts/r1.7h4-baseline',
    [switch] $KeepFlatRecords
)

$ErrorActionPreference = 'Stop'
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
[IO.Directory]::CreateDirectory($out) | Out-Null
$dll = 'benchmarks/Spatial.Benchmarks/bin/Release/net11.0/Spatial.Benchmarks.dll'
$prior = @{ Tier=$env:DOTNET_TieredCompilation; Pgo=$env:DOTNET_TieredPGO; Disasm=$env:COMPlus_JitDisasm
    Assemblies=$env:COMPlus_JitDisasmAssemblies; StdOut=$env:COMPlus_JitStdOutFile }
try {
    $env:DOTNET_TieredCompilation = '0'
    $env:DOTNET_TieredPGO = '0'
    if (!$KeepFlatRecords) {
        foreach ($population in 1,64,256,1024,4096,10000,16384,65536) {
            $json = & dotnet $dll r1.7h4-baseline $population
            if ($LASTEXITCODE) { throw "Flat attribution failed at $population roots." }
            $data = $json | ConvertFrom-Json
            if ($data.Roots -ne $population -or $data.EntriesCopied -ne $population -or $data.DirectoryRootsInspected -ne $population * $data.Operations) {
                throw "Flat attribution work trace failed at $population roots."
            }
            [IO.File]::WriteAllText((Join-Path $out "flat-$population.json"),$json + [char]10)
        }
    }
    $env:COMPlus_JitDisasm = '*UniformSnapshot:GetCell *UniformSnapshot:Root *UniformSnapshot:QueryRoots *UniformRootDirectory:TryGet *UniformRootDirectory+Edit:Complete *BatchedUniformBrickGrid:Publish'
    $env:COMPlus_JitDisasmAssemblies = 'Spatial.Core'
    foreach ($mode in 'flat','hash256') {
        $env:COMPlus_JitStdOutFile = Join-Path $out "native-$mode.asm"
        & dotnet $dll r1.7h-worker native-directory $mode 64 read | Out-Null
        if ($LASTEXITCODE -or !(Test-Path $env:COMPlus_JitStdOutFile)) { throw "Native directory JIT capture failed at $mode." }
    }
    $env:COMPlus_JitDisasm = '*<MeasureNativeDirectory>*'
    $env:COMPlus_JitDisasmAssemblies = 'Spatial.Benchmarks'
    $env:COMPlus_JitStdOutFile = Join-Path $out 'native-probes.asm'
    & dotnet $dll r1.7h-worker native-directory hash256 64 read | Out-Null
    if ($LASTEXITCODE -or !(Test-Path $env:COMPlus_JitStdOutFile)) { throw 'Missing native point-probe JIT capture.' }
} finally {
    $env:DOTNET_TieredCompilation = $prior.Tier
    $env:DOTNET_TieredPGO = $prior.Pgo
    $env:COMPlus_JitDisasm = $prior.Disasm
    $env:COMPlus_JitDisasmAssemblies = $prior.Assemblies
    $env:COMPlus_JitStdOutFile = $prior.StdOut
}
