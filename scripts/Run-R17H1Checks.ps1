[CmdletBinding()]
param(
    [string] $FrozenCheckout = 'artifacts/frozen-r17h1',
    [string] $Directory = 'artifacts/r1.7h1-checks',
    [switch] $NoBuild
)

$ErrorActionPreference = 'Stop'
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Directory)
[IO.Directory]::CreateDirectory($out) | Out-Null
if (!$NoBuild) {
    dotnet build SpatialLab.slnx -c Release --nologo
    if ($LASTEXITCODE) { throw 'H1 build failed' }
    dotnet build (Join-Path $FrozenCheckout 'SpatialLab.slnx') -c Release --nologo
    if ($LASTEXITCODE) { throw 'Frozen H build failed' }
}
$baseline = git -C $FrozenCheckout rev-parse HEAD
if ($baseline -ne '36722978c9c8d3437d32ffed5cfb5e102ba3129a') { throw 'Unexpected frozen H revision' }
& "$PSScriptRoot/Run-R17H.ps1" -NoBuild -Manifest benchmarks/r1.7h1-regions.json -Suite Application -Runs 3 -ReportPath "$out/region-workers.json"

$dll = 'benchmarks/Spatial.Benchmarks/bin/Release/net11.0/Spatial.Benchmarks.dll'
$priorTier = $env:DOTNET_TieredCompilation
$priorPgo = $env:DOTNET_TieredPGO
try {
    $env:DOTNET_TieredCompilation = '0'
    $env:DOTNET_TieredPGO = '0'
    foreach ($profile in 'item-bins','hashed-bins','region-present','region-mask','region-columns','region-pages','region-hashed','region-shape') {
        $result = & dotnet $dll r1.7h1-diagnostics $profile 10000
        if ($LASTEXITCODE) { throw "Diagnostic worker failed at $profile" }
        $data = $result | ConvertFrom-Json
        if ($data.Reports.Count -ne 6) { throw "Incomplete diagnostic worker at $profile" }
        [IO.File]::WriteAllText((Join-Path $out "diagnostic-$profile.json"), ($result + [char]10))
    }
    $jitFile = Join-Path $out 'region-reader.asm'
    $priorJit = $env:COMPlus_JitDisasm
    $priorFile = $env:COMPlus_JitStdOutFile
    $priorAssemblies = $env:COMPlus_JitDisasmAssemblies
    try {
        $env:COMPlus_JitDisasm = '*TreeSnapshot:Visit*'
        $env:COMPlus_JitDisasmAssemblies = 'Spatial.Core'
        $env:COMPlus_JitStdOutFile = $jitFile
        & dotnet $dll r1.7h-worker objects region-columns 1000 objects | Out-Null
        if ($LASTEXITCODE -or !(Test-Path $jitFile)) { throw 'Missing region JIT trace' }
    } finally {
        $env:COMPlus_JitDisasm = $priorJit
        $env:COMPlus_JitStdOutFile = $priorFile
        $env:COMPlus_JitDisasmAssemblies = $priorAssemblies
    }
} finally {
    $env:DOTNET_TieredCompilation = $priorTier
    $env:DOTNET_TieredPGO = $priorPgo
}

$p = @{ Checkout=@($FrozenCheckout,'.'); Label=@('R17H','R17H1'); Checkpoint='R1.7H1'; Runs=2; NoBuild=$true }
$runner = Join-Path $PSScriptRoot 'Run-R17G0Interleaved.ps1'
& $runner @p -G3AWorker -Groups AO,AI -Variant 'Wide64+UpperCompressedPages+Flat+Dda+Scalar+Handoff' -ReportPath "$out/frozen-rays.json"
& $runner @p -G3AWorker -Groups D -Variant 'Octree+Packed+Flat+Dda+Scalar' -ReportPath "$out/frozen-packed.json"
& $runner @p -GroupedWorker -Groups AA -Variant 'OverlayMaskSummary' -ReportPath "$out/frozen-grouped.json"
& $runner @p -PreparedWorker -Groups AD -Variant 'Consumer' -ReportPath "$out/frozen-prepared.json"
& $runner @p -NativeWorker -Groups AL -Variant 'OverlayGrouped+Scalar+Cached+1024' -ReportPath "$out/frozen-observed.json"
& $runner @p -NativeWorker -Groups AL -Variant 'OverlayGrouped+Scalar+None+1024' -ReportPath "$out/frozen-native.json"
& $runner @p -G3AWorker -Groups I -Variant 'Wide64+TwoLevels+Flat+Dda+Scalar' -ReportPath "$out/frozen-resident.json"
