[CmdletBinding()]
param([string] $Frozen = 'artifacts/frozen-r17g2b', [switch] $NoBuild)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$runner = Join-Path $PSScriptRoot 'Run-R16.ps1'
Push-Location -LiteralPath $root
try {
    $frozenRoot = (Resolve-Path -LiteralPath $Frozen).Path
    if ((git -C $frozenRoot rev-parse HEAD) -ne '987545c12766874cf4afe3171af49c2c72694dbd' -or (git -C $frozenRoot status --porcelain)) {
        throw 'Use a clean worktree of the accepted R1.7G2B commit.'
    }
    if (!$NoBuild) {
        foreach ($checkout in $root, $frozenRoot) {
            dotnet build (Join-Path $checkout 'benchmarks/Spatial.Benchmarks/Spatial.Benchmarks.csproj') -c Release --nologo
            if ($LASTEXITCODE) { throw "Benchmark build failed at $checkout." }
        }
    }
    $overlay = 'OverlayMaskSummary','OverlayCompactMaskSummary','OverlayPackedMaskSummary'
    $split = 'SplitMaskSummary','SplitCompactMaskSummary','SplitPackedMaskSummary'
    $explicit = 'OctreeIncremental','WideSibling','WideSoa','WideCompressedSoa','WidePagesFlat'
    $plain = 'SplitEager','SplitRuns','SplitGrouped','OverlayEager','OverlayRuns','OverlayGrouped','OverlayCompact','OverlayPacked'
    $scalar = @($overlay + $split + $explicit + $plain | ForEach-Object { "$_+Scalar+None+1024" })
    & $runner -R17G2C -NoBuild -Groups AJ -Variants $scalar -Runs 2 -TotalSeconds 1200 -ReportPath artifacts/r1.7g2c-mutation.json

    $rays = @($overlay + $split + $explicit | ForEach-Object { "$_+Scalar+None+1024" })
    $rays += @(foreach ($writer in $overlay) {
        foreach ($mode in 'Rows','Combined') { "$writer+$mode+None+1024" }
    })
    & $runner -R17G2C -NoBuild -Groups AK -Variants $rays -Runs 2 -ReportPath artifacts/r1.7g2c-traversal.json
    $density = @($overlay + $split | ForEach-Object { "$_+Scalar+None+1024" })
    & $runner -R17G2C -NoBuild -Groups AS -Variants $density -Runs 3 -ReportPath artifacts/r1.7g2c-density.json

    $observation = @(foreach ($writer in $overlay) {
        foreach ($policy in 'None','OnDemand','Snapshot','Cached') { "$writer+Scalar+$policy+1024" }
    })
    & $runner -R17G2C -NoBuild -Groups AL -Variants $observation -Runs 2 -ReportPath artifacts/r1.7g2c-observation.json
    $complete = $observation + @($split + $explicit + @('OverlayEager','OverlayRuns','OverlayGrouped','OverlayCompact','OverlayPacked') |
        ForEach-Object { "$_+Scalar+None+1024" })
    $complete += @(foreach ($writer in $overlay) {
        "$writer+Rows+None+1024"
        "$writer+Combined+None+1024"
        "$writer+Combined+Cached+1024"
    })
    & $runner -R17G2C -NoBuild -Groups AN -Variants $complete -Runs 2 -TotalSeconds 1200 -ReportPath artifacts/r1.7g2c-complete.json

    foreach ($backing in 'Packed','Sibling','Compressed','TwoLevels','UpperCompressedPages','ParentPackedPoints','ParentCompressedSingle') {
        $dest = "artifacts/r1.7g2c-frozen-$($backing.ToLowerInvariant()).json"
        $group = if ($backing -in 'ParentPackedPoints','ParentCompressedSingle') { 'AC' } else { 'D' }
        & ./scripts/Run-R17G0Interleaved.ps1 -Checkout @($frozenRoot,$root) -Label @('G2B','G2C') -CompositionWorker -Variant "Wide64+$backing+Flat+Dda+Scalar" -Groups $group -Runs 2 -NoBuild -Checkpoint R1.7G2C -ReportPath $dest
    }
    foreach ($checkout in $root, $frozenRoot) {
        $label = if ($checkout -eq $root) { 'current' } else { 'frozen' }
        Push-Location -LiteralPath $checkout
        try {
            & ./scripts/Run-R16.ps1 -R17E -Groups Q,R -Variants UniformSplit,UniformOverlay -Runs 2 -NoBuild -ReportPath "$root/artifacts/r1.7g2c-native-$label.json"
            & ./scripts/Run-R16.ps1 -R17E2 -Groups AA -Variants OverlayEager,OverlayRuns,OverlayMaskSummary,SplitGrouped -Runs 2 -NoBuild -ReportPath "$root/artifacts/r1.7g2c-batch-$label.json"
            & ./scripts/Run-R16.ps1 -R17B3 -Groups AD -Runs 2 -NoBuild -ReportPath "$root/artifacts/r1.7g2c-consumer-$label.json"
        } finally { Pop-Location }
    }
} finally { Pop-Location }
