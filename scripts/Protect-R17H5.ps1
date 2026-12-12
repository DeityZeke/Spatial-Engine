[CmdletBinding()]
param(
    [string] $FrozenCheckout = 'artifacts/frozen-r17h5',
    [string] $Output = 'artifacts/r1.7h5-controls',
    [switch] $NoBuild
)

$ErrorActionPreference = 'Stop'
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
[IO.Directory]::CreateDirectory($out) | Out-Null
if ((git -C $FrozenCheckout rev-parse HEAD) -ne '272c5bf97c7bc851ad9077c0ea73734c7d5fd53e') { throw 'Expected frozen H4.' }
if (!$NoBuild) {
    foreach ($checkout in @($FrozenCheckout,'.')) {
        dotnet build (Join-Path $checkout 'SpatialLab.slnx') -c Release --nologo
        if ($LASTEXITCODE) { throw "Release build failed at $checkout." }
    }
}
$pair = @{ Checkout=@($FrozenCheckout,'.'); Label=@('R17H4','R17H5'); Checkpoint='R1.7H5'; Runs=2; NoBuild=$true }
$run = Join-Path $PSScriptRoot 'Run-R17G0Interleaved.ps1'
& $run @pair -NativeWorker -Groups AK,AS,AN -Variant 'OverlayPackedDirectMaskSummary+Scalar+None+1024' -ReportPath "$out/frozen-native.json"
& $run @pair -NativeWorker -Groups AL -Variant 'OverlayPackedDirectMaskSummary+Scalar+Cached+1024' -ReportPath "$out/frozen-observed.json"
& $run @pair -GroupedWorker -Groups AA -Variant OverlayMaskSummary -ReportPath "$out/frozen-grouped.json"
& $run @pair -G3AWorker -Groups AO,AI -Variant 'Wide64+UpperCompressedPages+Hash256+Midpoint+Combined+Handoff' -ReportPath "$out/frozen-rays.json"
& $run @pair -G3AWorker -Groups D -Variant 'Octree+Packed+Flat+Dda+Scalar' -ReportPath "$out/frozen-packed.json"
& $run @pair -G3AWorker -Groups D -Variant 'Wide64+ParentCompressedSingle+Hash256+Dda+Scalar+Handoff' -ReportPath "$out/frozen-columns.json"
& $run @pair -PreparedWorker -Groups AD -Variant Consumer -ReportPath "$out/frozen-prepared.json"
& $run @pair -G3AWorker -Groups I -Variant 'Wide64+TwoLevels+Flat+Dda+Scalar' -ReportPath "$out/frozen-resident.json"
