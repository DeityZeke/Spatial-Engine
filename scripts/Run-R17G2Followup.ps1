[CmdletBinding()]
param([string] $Frozen = 'artifacts/frozen-r17g1', [switch] $NoBuild)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$runner = Join-Path $PSScriptRoot 'Run-R16.ps1'
Push-Location -LiteralPath $root
try {
    $frozenRoot = (Resolve-Path -LiteralPath $Frozen).Path
    if ((git -C $frozenRoot rev-parse HEAD) -ne 'a766412b7c28320f9ec78596912f9e16e9f16bd1' -or (git -C $frozenRoot status --porcelain)) {
        throw 'Use a clean worktree of the accepted R1.7G1 commit.'
    }
    if (!$NoBuild) {
        foreach ($checkout in $root, $frozenRoot) {
            dotnet build (Join-Path $checkout 'benchmarks/Spatial.Benchmarks/Spatial.Benchmarks.csproj') -c Release --nologo
            if ($LASTEXITCODE) { throw "Benchmark build failed at $checkout." }
        }
    }

    $combined = @(foreach ($writer in 'OverlayGrouped','OverlayMaskSummary') {
        foreach ($ray in 'Scalar','Rows','Combined') {
            foreach ($policy in 'None','OnDemand','Snapshot','Cached') { "$writer+$ray+$policy+1024" }
        }
    })
    $combined += @('OverlayEager+Scalar+None+1024','OverlayRuns+Scalar+None+1024','SplitMaskSummary+Scalar+None+1024',
        'SplitMaskSummary+Combined+None+1024','SplitMaskSummary+Combined+Cached+1024',
        'OctreeIncremental+Scalar+None+1024','WideSibling+Scalar+None+1024','WideSoa+Scalar+None+1024',
        'WidePagesHash256+Combined+None+1024')
    & $runner -R17G2 -Groups AN -Variants $combined -Runs 2 -NoBuild -ReportPath artifacts/r1.7g2-complete.json

    foreach ($checkout in $root, $frozenRoot) {
        $label = if ($checkout -eq $root) { 'current' } else { 'frozen' }
        Push-Location -LiteralPath $checkout
        try {
            & ./scripts/Run-R16.ps1 -R17E -Groups Q,R -Variants UniformSplit,UniformOverlay -Runs 2 -NoBuild -ReportPath "$root/artifacts/r1.7g2-native-$label.json"
            & ./scripts/Run-R16.ps1 -R17E2 -Groups AA -Variants OverlayEager,OverlayRuns,OverlayMaskSummary,SplitGrouped -Runs 2 -NoBuild -ReportPath "$root/artifacts/r1.7g2-batch-$label.json"
            & ./scripts/Run-R16.ps1 -R17B3 -Groups AD -NoBuild -ReportPath "$root/artifacts/r1.7g2-consumer-$label.json"
        } finally { Pop-Location }
    }
    foreach ($backing in 'Packed','Sibling') {
        $dest = "artifacts/r1.7g2-frozen-$($backing.ToLowerInvariant()).json"
        & ./scripts/Run-R17G0Interleaved.ps1 -Checkout @($frozenRoot,$root) -Label @('G1','G2') -Variant "Wide64+$backing" -Groups A,D,F -Runs 2 -NoBuild -Checkpoint R1.7G2 -ReportPath $dest
    }
    & $runner -R17F -Groups V -Variants 'UniformOverlay+Scalar','UniformOverlay+Octants' -Runs 2 -NoBuild -ReportPath artifacts/r1.7g2-octants.json
    & $runner -R17F2 -Groups Z -Variants 'UniformOverlay+OnDemand','UniformOverlay+CachedSnapshot','UniformOverlay+Cached' -Runs 2 -NoBuild -ReportPath artifacts/r1.7g2-isolated.json
} finally { Pop-Location }
