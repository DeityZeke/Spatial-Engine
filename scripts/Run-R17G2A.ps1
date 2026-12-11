[CmdletBinding()]
param([string] $Frozen = 'artifacts/frozen-r17g2', [switch] $NoBuild)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$runner = Join-Path $PSScriptRoot 'Run-R16.ps1'
Push-Location -LiteralPath $root
try {
    $frozenRoot = (Resolve-Path -LiteralPath $Frozen).Path
    if ((git -C $frozenRoot rev-parse HEAD) -ne '3f0d14d2b344fc7467a9d566712c0bfc0a57c64c' -or (git -C $frozenRoot status --porcelain)) {
        throw 'Use a clean worktree of the accepted R1.7G2 commit.'
    }
    if (!$NoBuild) {
        foreach ($checkout in $root, $frozenRoot) {
            dotnet build (Join-Path $checkout 'benchmarks/Spatial.Benchmarks/Spatial.Benchmarks.csproj') -c Release --nologo
            if ($LASTEXITCODE) { throw "Benchmark build failed at $checkout." }
        }
    }

    $backings = 'Sibling','Compressed','ParentPacked','ParentPackedPoints','ParentHybridFields','ParentHybridSingle',
        'ParentCompressed','ParentCompressedSingle','TwoLevels'
    $primary = @($backings | ForEach-Object { "Wide64+$_+Flat+Dda+Scalar" })
    & $runner -R17G2A -NoBuild -Groups AO,AF,M,AC,AE,AI -Variants $primary -Runs 2 -TotalSeconds 1800 -ReportPath artifacts/r1.7g2a-primary.json
    $fanout = @($primary | Where-Object { $_ -match '\+(Compressed|ParentPackedPoints|ParentCompressed|ParentCompressedSingle)\+' })
    & $runner -R17G2A -NoBuild -Groups AP -Variants $fanout -Runs 3 -ReportPath artifacts/r1.7g2a-fanout.json

    $routing = @(foreach ($backing in 'Compressed','ParentCompressedSingle') {
        foreach ($directory in 'Flat','Hash256') {
            foreach ($route in 'Dda','Midpoint') { "Wide64+$backing+$directory+$route+Scalar" }
        }
    })
    & $runner -R17G2A -NoBuild -Groups N,P -Variants $routing -Runs 2 -ReportPath artifacts/r1.7g2a-routing.json
    $traversal = @(foreach ($backing in 'Compressed','ParentPackedPoints','ParentCompressed','ParentCompressedSingle') {
        foreach ($plan in 'Scalar','Rows','Combined') { "Wide64+$backing+Flat+Dda+$plan" }
    })
    & $runner -R17G2A -NoBuild -Groups V -Variants $traversal -Runs 2 -ReportPath artifacts/r1.7g2a-traversal.json

    $dense = @($primary | Where-Object { $_ -match '\+(Sibling|Compressed|ParentPackedPoints|ParentCompressed|ParentCompressedSingle|TwoLevels)\+' })
    & $runner -R17G2A -NoBuild -Groups I -Variants $dense -Runs 2 -TotalSeconds 1800 -ReportPath artifacts/r1.7g2a-dense.json
    foreach ($backing in 'Packed','Sibling','Compressed','ParentPackedPoints') {
        $dest = "artifacts/r1.7g2a-frozen-$($backing.ToLowerInvariant()).json"
        & ./scripts/Run-R17G0Interleaved.ps1 -Checkout @($frozenRoot,$root) -Label @('G2','G2A') `
            -Variant "Wide64+$backing" -Groups A,D,F -Runs 2 -NoBuild -Checkpoint R1.7G2A -ReportPath $dest
    }
    foreach ($checkout in $root, $frozenRoot) {
        $label = if ($checkout -eq $root) { 'current' } else { 'frozen' }
        Push-Location -LiteralPath $checkout
        try {
            & ./scripts/Run-R16.ps1 -R17E -Groups Q,R -Variants UniformSplit,UniformOverlay -NoBuild -Runs 2 -ReportPath "$root/artifacts/r1.7g2a-native-$label.json"
            & ./scripts/Run-R16.ps1 -R17B3 -Groups AD -NoBuild -ReportPath "$root/artifacts/r1.7g2a-consumer-$label.json"
        } finally { Pop-Location }
    }
} finally { Pop-Location }
