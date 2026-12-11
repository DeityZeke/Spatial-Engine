[CmdletBinding()]
param(
    [ValidateSet('Refinements','Compositions','Protection','Resident','Frozen','Integrated')]
    [string[]] $Suite = @('Refinements','Compositions','Protection','Resident','Frozen','Integrated'),
    [string] $FrozenG3A = 'artifacts/frozen-r17g3a',
    [switch] $NoBuild
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$runner = Join-Path $PSScriptRoot 'Run-R16.ps1'
Push-Location -LiteralPath $root
try {
    if ($Suite -contains 'Frozen') {
        $FrozenG3A = (Resolve-Path -LiteralPath $FrozenG3A).Path
        if ((git -C $FrozenG3A rev-parse HEAD) -ne '7c37d157ef814c4301abf2e6f909f49add3fd26b' -or (git -C $FrozenG3A status --porcelain)) {
            throw 'Use a clean, accepted R1.7G3A worktree.'
        }
    }
    if (!$NoBuild) {
        $checkouts = @($root)
        if ($Suite -contains 'Frozen') { $checkouts += $FrozenG3A }
        foreach ($checkout in $checkouts) {
            dotnet build (Join-Path $checkout 'benchmarks/Spatial.Benchmarks/Spatial.Benchmarks.csproj') -c Release --nologo
            if ($LASTEXITCODE) { throw "Benchmark build failed at $checkout." }
        }
    }
    $page = 'Wide64+TwoLevels+Flat+Dda'
    $upper = 'Wide64+UpperCompressedPages+Flat+Dda'
    $columns = 'Wide64+ParentCompressedSingle+Flat+Dda'
    $direct = 'Wide64+ParentPackedPoints+Flat+Dda'
    $compressed = 'Wide64+Compressed+Flat+Dda'

    if ($Suite -contains 'Refinements') {
        $variants = @("$page+Scalar","$page+Signs","$page+AxisHierarchy","$page+Analytical","$page+Geometry",
            "$upper+Scalar+Handoff","$upper+Analytical+Handoff","$upper+Geometry+Handoff","$direct+Scalar","$direct+Analytical",
            "$compressed+Scalar","$compressed+Analytical","$columns+Scalar+Handoff","$columns+Analytical+Handoff")
        & $runner -R17G3B -NoBuild -Groups AU -Runs 3 -Variants $variants -ReportPath artifacts/r1.7g3b-refinements.json
    }
    if ($Suite -contains 'Compositions') {
        $variants = @("$page+Scalar","$upper+Scalar","$upper+Scalar+Handoff","$upper+Combined","$upper+Combined+Handoff",
            'Wide64+UpperCompressedPages+Hash256+Dda+Scalar','Wide64+UpperCompressedPages+Hash256+Dda+Scalar+Handoff',
            'Wide64+UpperCompressedPages+Flat+Midpoint+Scalar','Wide64+UpperCompressedPages+Flat+Midpoint+Scalar+Handoff',
            'Wide64+UpperCompressedPages+Hash256+Midpoint+Combined','Wide64+UpperCompressedPages+Hash256+Midpoint+Combined+Handoff',
            "$columns+Scalar+DirectRoots","$columns+Scalar+Handoff",'Wide64+ParentCompressedSingle+Hash256+Dda+Scalar+DirectRoots',
            'Wide64+ParentCompressedSingle+Hash256+Dda+Scalar+Handoff','Wide64+ParentCompressedSingle+Hash256+Midpoint+Combined+DirectRoots',
            'Wide64+ParentCompressedSingle+Hash256+Midpoint+Combined+Handoff')
        & $runner -R17G3B -NoBuild -Groups AI,AF -Runs 2 -Variants $variants -TotalSeconds 1200 -ReportPath artifacts/r1.7g3b-compositions.json
        & $runner -R17G3B -NoBuild -Groups AT -Runs 2 -Variants $variants -ReportPath artifacts/r1.7g3b-composed-points.json
    }
    if ($Suite -contains 'Protection') {
        $controls = @("$page+Scalar","$upper+Scalar","$upper+Scalar+Handoff","$compressed+Scalar","$direct+Scalar",
            "$columns+Scalar+DirectRoots","$columns+Scalar+Handoff","$upper+Analytical+Handoff")
        & $runner -R17G3B -NoBuild -Groups AO,AQ -Runs 2 -Variants $controls -ReportPath artifacts/r1.7g3b-protection.json
        & $runner -R17G3B -NoBuild -Groups AC -Runs 2 -Variants "$direct+Scalar","$columns+Scalar+Handoff" -ReportPath artifacts/r1.7g3b-column-scan.json
        & $runner -R17G3B -NoBuild -Groups AR -Runs 2 -Variants "$page+Scalar","$upper+Scalar+Handoff" -ReportPath artifacts/r1.7g3b-page-scan.json
    }
    if ($Suite -contains 'Resident') {
        & $runner -R17G3B -NoBuild -Groups I -Runs 2 -Variants "$page+Scalar","$upper+Scalar+Handoff","$direct+Scalar",`
            "$columns+Scalar+Handoff","$upper+Analytical+Handoff" -ReportPath artifacts/r1.7g3b-resident.json
    }
    if ($Suite -contains 'Frozen') {
        $freeze = @{ Checkout=@($FrozenG3A,$root); Label=@('G3A','G3B'); NoBuild=$true; Checkpoint='R1.7G3B'; Runs=2 }
        $interleaved = Join-Path $PSScriptRoot 'Run-R17G0Interleaved.ps1'
        foreach ($entry in @(
            @{ Group='D'; Variant='Wide64+Packed+Flat+Dda+Scalar'; Name='packed' },
            @{ Group='D'; Variant='Wide64+Sibling+Flat+Dda+Scalar'; Name='sibling' },
            @{ Group='AO'; Variant="$compressed+Scalar"; Name='compressed' },
            @{ Group='AI'; Variant="$page+Scalar"; Name='page' },
            @{ Group='AI'; Variant="$upper+Scalar"; Name='upper' },
            @{ Group='AI'; Variant="$upper+Scalar+Handoff"; Name='handoff' },
            @{ Group='AI'; Variant="$upper+Combined+Handoff"; Name='combined' },
            @{ Group='AC'; Variant="$direct+Scalar"; Name='fields' },
            @{ Group='AT'; Variant="$columns+Scalar+DirectRoots"; Name='directroots' },
            @{ Group='AT'; Variant="$columns+Scalar+Handoff"; Name='column' })) {
            & $interleaved @freeze -G3AWorker -Groups $entry.Group -Variant $entry.Variant -ReportPath "artifacts/r1.7g3b-frozen-$($entry.Name).json"
        }
        & $interleaved @freeze -GroupedWorker -Groups AA -Variant OverlayMaskSummary -ReportPath artifacts/r1.7g3b-frozen-grouped.json
        $native = $freeze.Clone()
        $native.Runs = 4
        & $interleaved @native -NativeWorker -Groups AK,AS -Variant OverlayPackedDirectMaskSummary+Scalar+None+1024 -ReportPath artifacts/r1.7g3b-frozen-native.json
        & $interleaved @freeze -NativeWorker -Groups AL -Variant OverlayPackedDirectMaskSummary+Scalar+Cached+1024 -ReportPath artifacts/r1.7g3b-frozen-observed.json
        & $interleaved @freeze -PreparedWorker -Groups AD -Variant Consumer -ReportPath artifacts/r1.7g3b-frozen-prepared.json
    }
    if ($Suite -contains 'Integrated') {
        & (Join-Path $PSScriptRoot 'Run-R17G3BIntegrated.ps1')
    }
} finally { Pop-Location }
