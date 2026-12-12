[CmdletBinding()]
param(
    [string] $FrozenCheckout = 'artifacts/frozen-r17h3',
    [string] $Output = 'artifacts/r1.7h3-controls',
    [switch] $NoBuild
)

$ErrorActionPreference = 'Stop'
$outputDirectory = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
[IO.Directory]::CreateDirectory($outputDirectory) | Out-Null
if ((git -C $FrozenCheckout rev-parse HEAD) -ne '53881235c98cab40deebd5ace6abde384794a957') {
    throw 'The protected runs require frozen H2.'
}
if (!$NoBuild) {
    foreach ($checkout in @($FrozenCheckout, '.')) {
        dotnet build (Join-Path $checkout 'SpatialLab.slnx') -c Release --nologo
        if ($LASTEXITCODE) { throw "Release build failed for $checkout." }
    }
}
$p = @{ Checkout=@($FrozenCheckout,'.'); Label=@('R17H2','R17H3'); Checkpoint='R1.7H3'; Runs=2; NoBuild=$true }
$runner = Join-Path $PSScriptRoot 'Run-R17G0Interleaved.ps1'
& $runner @p -G3AWorker -Groups AO,AI -Variant 'Wide64+UpperCompressedPages+Flat+Dda+Scalar+Handoff' -ReportPath "$outputDirectory/frozen-rays.json"
& $runner @p -G3AWorker -Groups D -Variant 'Octree+Packed+Flat+Dda+Scalar' -ReportPath "$outputDirectory/frozen-packed.json"
& $runner @p -GroupedWorker -Groups AA -Variant OverlayMaskSummary -ReportPath "$outputDirectory/frozen-grouped.json"
& $runner @p -PreparedWorker -Groups AD -Variant Consumer -ReportPath "$outputDirectory/frozen-prepared.json"
& $runner @p -NativeWorker -Groups AL -Variant 'OverlayGrouped+Scalar+Cached+1024' -ReportPath "$outputDirectory/frozen-observed.json"
& $runner @p -NativeWorker -Groups AL -Variant 'OverlayGrouped+Scalar+None+1024' -ReportPath "$outputDirectory/frozen-native.json"
& $runner @p -G3AWorker -Groups I -Variant 'Wide64+TwoLevels+Flat+Dda+Scalar' -ReportPath "$outputDirectory/frozen-resident.json"
