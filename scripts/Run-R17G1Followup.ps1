[CmdletBinding()]
param([string] $Frozen = 'artifacts/frozen-r17g0', [switch] $NoBuild)

$ErrorActionPreference = 'Stop'
$runner = Join-Path $PSScriptRoot 'Run-R16.ps1'
$recheck = Join-Path $PSScriptRoot 'Run-R17G0Interleaved.ps1'
$root = Split-Path -Parent $PSScriptRoot
Push-Location -LiteralPath $root
try {
    $frozenPath = (Resolve-Path -LiteralPath $Frozen).Path
    if ((git -C $frozenPath rev-parse HEAD) -ne 'fb62f72cac66750db9a68a9fb98dbdfd105a38a8' -or (git -C $frozenPath status --porcelain)) {
        throw 'Use a clean frozen worktree of the accepted R1.7G0 commit.'
    }
    if (!$NoBuild) {
        foreach ($checkout in $root, $frozenPath) {
            dotnet build (Join-Path $checkout 'benchmarks/Spatial.Benchmarks/Spatial.Benchmarks.csproj') -c Release --nologo
            if ($LASTEXITCODE -ne 0) { throw "Benchmark build failed at $checkout." }
        }
    }

    $storageBits = @(foreach ($layout in 'Sibling','TwoLevels','ParentPackedPoints') {
        foreach ($directory in 'Flat','Hash256') {
            foreach ($mode in 'Scalar','Combined') { "Wide64+$layout+$directory+Dda+$mode" }
        }
    })
    & $runner -R17G1 -NoBuild -Variants $storageBits -Groups AI,AE -Runs 2 -ReportPath artifacts/r1.7g1-storage-bits.json

    $routingDirectory = @(foreach ($layout in 'Sibling','Compressed') {
        foreach ($directory in 'Flat','Hash256') {
            foreach ($route in 'Dda','Midpoint') { "Wide64+$layout+$directory+$route+Scalar" }
        }
    })
    & $runner -R17G1 -NoBuild -Variants $routingDirectory -Groups N,P -Runs 2 -ReportPath artifacts/r1.7g1-routing-directory.json

    $cold = @($storageBits | Where-Object { $_.EndsWith('+Scalar') })
    & $runner -R17G1 -NoBuild -Variants $cold -Groups AH -Runs 4 -ReportPath artifacts/r1.7g1-first-use.json
    foreach ($backing in 'Packed','Sibling') {
        $path = "artifacts/r1.7g1-frozen-$($backing.ToLowerInvariant()).json"
        & $recheck -Checkout @($frozenPath,$root) -Label @('G0','G1') -Variant "Wide64+$backing" -Groups A,D,F -Runs 3 -NoBuild -Checkpoint R1.7G1 -ReportPath $path
    }
    & $runner -R17B3 -Groups AD -NoBuild -ReportPath artifacts/r1.7g1-consumer.json
    Push-Location -LiteralPath $frozenPath
    try { & ./scripts/Run-R16.ps1 -R17B3 -Groups AD -NoBuild -ReportPath "$root/artifacts/r1.7g1-consumer-frozen.json" }
    finally { Pop-Location }

    & $runner -R17G1 -NoBuild -Groups I -Runs 2 -Variants @('Wide64+Sibling+Flat+Dda+Scalar',
        'Wide64+TwoLevels+Hash256+Dda+Combined','Wide64+ParentPackedPoints+Flat+Dda+Scalar','Wide64+ParentPackedPoints+Hash256+Dda+Combined'
    ) -ReportPath artifacts/r1.7g1-resident.json
} finally { Pop-Location }
