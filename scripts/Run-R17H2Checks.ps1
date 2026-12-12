[CmdletBinding()]
param(
    [string] $FrozenCheckout = 'artifacts/frozen-r17h2',
    [string] $Directory = 'artifacts/r1.7h2-checks',
    [ValidateSet('Distance','Diagnostic','Frozen')] [string[]] $Suite = @('Distance','Diagnostic','Frozen'),
    [switch] $NoBuild
)

$ErrorActionPreference = 'Stop'
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Directory)
[IO.Directory]::CreateDirectory($out) | Out-Null
if (!$NoBuild) {
    dotnet build SpatialLab.slnx -c Release --nologo
    if ($LASTEXITCODE) { throw 'H2 build failed.' }
    dotnet build (Join-Path $FrozenCheckout 'SpatialLab.slnx') -c Release --nologo
    if ($LASTEXITCODE) { throw 'Frozen H1 build failed.' }
}
$baseline = git -C $FrozenCheckout rev-parse HEAD
if ($baseline -ne '4aaeee92e395f3ae964209374d21c0599bd958df') { throw 'Unexpected frozen H1 revision.' }
if ($Suite -contains 'Distance') {
    & "$PSScriptRoot/Run-R17H.ps1" -NoBuild -Manifest benchmarks/r1.7h2-distances.json -Suite Application -Runs 3 -ReportPath "$out/distance-workers.json"
}
if ($Suite -contains 'Diagnostic') {
    $dll = 'benchmarks/Spatial.Benchmarks/bin/Release/net11.0/Spatial.Benchmarks.dll'
    $tier = $env:DOTNET_TieredCompilation
    $pgo = $env:DOTNET_TieredPGO
    try {
        $env:DOTNET_TieredCompilation = '0'
        $env:DOTNET_TieredPGO = '0'
        foreach ($fixture in @(@{ Size=10000; Scene='objects' }, @{ Size=100000; Scene='surface' })) {
            foreach ($profile in 'loose','region-columns','distance-depth','distance-near','distance-sorted','distance-best','distance-local-best','distance-seed','distance-axes','distance-mask','distance-heap','distance-pages','distance-binary','distance-compressed') {
                $result = & dotnet $dll r1.7h2-diagnostics $profile $fixture.Size $fixture.Scene
                if ($LASTEXITCODE) { throw "Nearest diagnostic failed at $profile." }
                $data = $result | ConvertFrom-Json
                if ($data.Rows.Count -ne 32) { throw "Incomplete diagnostic at $profile." }
                $name = "diagnostic-$($fixture.Scene)-$profile.json"
                [IO.File]::WriteAllText((Join-Path $out $name), ($result + [char]10))
            }
        }
        $jitFile = Join-Path $out 'distance-reader.asm'
        $priorJit = $env:COMPlus_JitDisasm
        $priorFile = $env:COMPlus_JitStdOutFile
        $priorAssemblies = $env:COMPlus_JitDisasmAssemblies
        try {
            $env:COMPlus_JitDisasm = '*DistanceRun*:Sorted* *DistanceRun*:Visit*'
            $env:COMPlus_JitDisasmAssemblies = 'Spatial.Core'
            $env:COMPlus_JitStdOutFile = $jitFile
            & dotnet $dll r1.7h-worker objects distance-sorted 1000 objects | Out-Null
            if ($LASTEXITCODE -or !(Test-Path $jitFile)) { throw 'Missing distance JIT trace.' }
        } finally {
            $env:COMPlus_JitDisasm = $priorJit
            $env:COMPlus_JitStdOutFile = $priorFile
            $env:COMPlus_JitDisasmAssemblies = $priorAssemblies
        }
    } finally {
        $env:DOTNET_TieredCompilation = $tier
        $env:DOTNET_TieredPGO = $pgo
    }
}
if ($Suite -contains 'Frozen') {
    $p = @{ Checkout=@($FrozenCheckout,'.'); Label=@('R17H1','R17H2'); Checkpoint='R1.7H2'; Runs=2; NoBuild=$true }
    $runner = Join-Path $PSScriptRoot 'Run-R17G0Interleaved.ps1'
    & $runner @p -G3AWorker -Groups AO,AI -Variant 'Wide64+UpperCompressedPages+Flat+Dda+Scalar+Handoff' -ReportPath "$out/frozen-rays.json"
    & $runner @p -G3AWorker -Groups D -Variant 'Octree+Packed+Flat+Dda+Scalar' -ReportPath "$out/frozen-packed.json"
    & $runner @p -GroupedWorker -Groups AA -Variant OverlayMaskSummary -ReportPath "$out/frozen-grouped.json"
    & $runner @p -PreparedWorker -Groups AD -Variant Consumer -ReportPath "$out/frozen-prepared.json"
    & $runner @p -NativeWorker -Groups AL -Variant 'OverlayGrouped+Scalar+Cached+1024' -ReportPath "$out/frozen-observed.json"
    & $runner @p -NativeWorker -Groups AL -Variant 'OverlayGrouped+Scalar+None+1024' -ReportPath "$out/frozen-native.json"
    & $runner @p -G3AWorker -Groups I -Variant 'Wide64+TwoLevels+Flat+Dda+Scalar' -ReportPath "$out/frozen-resident.json"
}
