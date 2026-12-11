[CmdletBinding()]
param([string] $Frozen = 'artifacts/frozen-r17g2a', [switch] $NoBuild)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$runner = Join-Path $PSScriptRoot 'Run-R16.ps1'
Push-Location -LiteralPath $root
try {
    $frozenRoot = (Resolve-Path -LiteralPath $Frozen).Path
    if ((git -C $frozenRoot rev-parse HEAD) -ne 'a15759da6936505b426f66563256eda4ece7f44f' -or (git -C $frozenRoot status --porcelain)) {
        throw 'Use a clean worktree of the accepted R1.7G2A commit.'
    }
    if (!$NoBuild) {
        foreach ($checkout in $root, $frozenRoot) {
            dotnet build (Join-Path $checkout 'benchmarks/Spatial.Benchmarks/Spatial.Benchmarks.csproj') -c Release --nologo
            if ($LASTEXITCODE) { throw "Benchmark build failed at $checkout." }
        }
    }
    $backings = 'Sibling','Compressed','TwoLevels','ParentPackedPoints','ParentCompressed','ParentCompressedSingle','UpperCompressedPages'
    $primary = @($backings | ForEach-Object { "Wide64+$_+Flat+Dda+Scalar" })
    & $runner -R17G2B -NoBuild -Groups AO,AF,AP,AQ,AE,AI -Variants $primary -Runs 2 -TotalSeconds 1800 -ReportPath artifacts/r1.7g2b-primary.json
    $pageVariants = 'Wide64+TwoLevels+Flat+Dda+Scalar','Wide64+UpperCompressedPages+Flat+Dda+Scalar'
    & $runner -R17G2B -NoBuild -Groups AR -Variants $pageVariants -Runs 3 -ReportPath artifacts/r1.7g2b-scan.json
    & $runner -R17G2B -NoBuild -Groups C -Variants $pageVariants -Runs 2 -ReportPath artifacts/r1.7g2b-density.json

    $routing = @(foreach ($backing in 'TwoLevels','UpperCompressedPages') {
        foreach ($directory in 'Flat','Hash256') {
            foreach ($route in 'Dda','Midpoint') { "Wide64+$backing+$directory+$route+Scalar" }
        }
    })
    & $runner -R17G2B -NoBuild -Groups N,P -Variants $routing -Runs 2 -ReportPath artifacts/r1.7g2b-routing.json
    $bits = @(foreach ($backing in 'TwoLevels','UpperCompressedPages') {
        foreach ($option in 'Scalar','Rows','Combined') { "Wide64+$backing+Flat+Dda+$option" }
    })
    & $runner -R17G2B -NoBuild -Groups V -Variants $bits -Runs 2 -ReportPath artifacts/r1.7g2b-traversal.json
    $dense = $pageVariants + @('Wide64+ParentPackedPoints+Flat+Dda+Scalar')
    & $runner -R17G2B -NoBuild -Groups I -Variants $dense -Runs 2 -TotalSeconds 1800 -ReportPath artifacts/r1.7g2b-dense.json

    foreach ($backing in 'Packed','Sibling','Compressed','TwoLevels','ParentPackedPoints','ParentCompressedSingle') {
        $dest = "artifacts/r1.7g2b-frozen-$($backing.ToLowerInvariant()).json"
        $groups = if ($backing -in 'Packed','Sibling','TwoLevels') { @('D','F') } else { @('A','D') }
        & ./scripts/Run-R17G0Interleaved.ps1 -Checkout @($frozenRoot,$root) -Label @('G2A','G2B') -CompositionWorker `
            -Variant "Wide64+$backing+Flat+Dda+Scalar" -Groups $groups -Runs 2 -NoBuild -Checkpoint R1.7G2B -ReportPath $dest
    }
    foreach ($backing in 'TwoLevels','ParentPackedPoints','ParentCompressedSingle') {
        $dest = "artifacts/r1.7g2b-frozen-points-$($backing.ToLowerInvariant()).json"
        & ./scripts/Run-R17G0Interleaved.ps1 -Checkout @($frozenRoot,$root) -Label @('G2A','G2B') -CompositionWorker `
            -Variant "Wide64+$backing+Flat+Dda+Scalar" -Groups AC -Runs 2 -NoBuild -Checkpoint R1.7G2B -ReportPath $dest
    }
    foreach ($checkout in $root, $frozenRoot) {
        $label = if ($checkout -eq $root) { 'current' } else { 'frozen' }
        Push-Location -LiteralPath $checkout
        try {
            & ./scripts/Run-R16.ps1 -R17E -Groups Q,R -Variants UniformSplit,UniformOverlay -NoBuild -Runs 2 -ReportPath "$root/artifacts/r1.7g2b-native-$label.json"
            & ./scripts/Run-R16.ps1 -R17B3 -Groups AD -NoBuild -ReportPath "$root/artifacts/r1.7g2b-consumer-$label.json"
        } finally { Pop-Location }
    }
} finally { Pop-Location }
