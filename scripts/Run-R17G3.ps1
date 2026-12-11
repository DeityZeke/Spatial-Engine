[CmdletBinding()]
param(
    [ValidateSet('Explicit','Native','Frozen')] [string[]] $Suite = @('Explicit','Native','Frozen'),
    [string] $FrozenC = 'artifacts/frozen-r17g2c',
    [string] $FrozenB = 'artifacts/frozen-r17g2b',
    [switch] $NoBuild
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$runner = Join-Path $PSScriptRoot 'Run-R16.ps1'
Push-Location -LiteralPath $root
try {
    if ($Suite -contains 'Frozen') {
        $FrozenC = (Resolve-Path -LiteralPath $FrozenC).Path
        $FrozenB = (Resolve-Path -LiteralPath $FrozenB).Path
        if ((git -C $FrozenC rev-parse HEAD) -ne '1c1acb39199421efb5d0ec5f789c8bce96f4327d' -or (git -C $FrozenC status --porcelain)) {
            throw 'Use a clean R1.7G2C worktree.'
        }
        if ((git -C $FrozenB rev-parse HEAD) -ne '987545c12766874cf4afe3171af49c2c72694dbd' -or (git -C $FrozenB status --porcelain)) {
            throw 'Use a clean R1.7G2B worktree.'
        }
    }
    if (!$NoBuild) {
        $checkouts = @($root)
        if ($Suite -contains 'Frozen') { $checkouts += $FrozenB,$FrozenC }
        foreach ($checkout in $checkouts) {
            dotnet build (Join-Path $checkout 'benchmarks/Spatial.Benchmarks/Spatial.Benchmarks.csproj') -c Release --nologo
            if ($LASTEXITCODE) { throw "Benchmark build failed at $checkout." }
        }
    }

    if ($Suite -contains 'Explicit') {
        # Matched current backings and one separate reader ablation.
        $wide = @('Sibling','Compressed','ParentPackedPoints','ParentCompressed','ParentCompressedSingle','TwoLevels','UpperCompressedPages' |
            ForEach-Object { "Wide64+$_+Flat+Dda+Scalar" })
        $wide += 'Wide64+ParentCompressedSingle+Flat+Dda+Scalar+DirectRoots'
        & $runner -R17G3 -NoBuild -Groups AO,AP,AQ,AI,AC,AE -Variants $wide -Runs 2 -TotalSeconds 1800 -ReportPath artifacts/r1.7g3-explicit.json

        $dense = @($wide | Where-Object { $_ -notmatch '\+Compressed\+|\+ParentCompressed\+' })
        & $runner -R17G3 -NoBuild -Groups I -Variants $dense -Runs 2 -MaxResidentBricks 4194304 -TotalSeconds 1800 -ReportPath artifacts/r1.7g3-dense.json

        # Split directory and traversal effects from the routed combination.
        $routing = @('Wide64+Sibling+Flat+Dda+Scalar','Wide64+Compressed+Flat+Dda+Scalar',
            'Wide64+Compressed+Flat+Midpoint+Scalar','Wide64+Compressed+Hash256+Dda+Scalar','Wide64+Compressed+Hash256+Midpoint+Scalar',
            'Wide64+TwoLevels+Flat+Dda+Scalar','Wide64+TwoLevels+Hash256+Dda+Scalar',
            'Wide64+TwoLevels+Flat+Dda+Combined','Wide64+TwoLevels+Hash256+Dda+Combined',
            'Wide64+UpperCompressedPages+Hash256+Midpoint+Scalar')
        & $runner -R17G3 -NoBuild -Groups N,P,AF -Variants $routing -Runs 2 -TotalSeconds 1200 -ReportPath artifacts/r1.7g3-routing.json
        & $runner -R17G3 -NoBuild -Groups AH -Variants $routing -Runs 2 -ReportPath artifacts/r1.7g3-first-use.json

        & $runner -NoBuild -Groups A,D,F -Variants BrickGrid,Octree,Wide64 -Runs 2 -ReportPath artifacts/r1.7g3-rebuild.json
        & $runner -R17G3 -NoBuild -Groups D,F -Variants Octree+Sibling+Flat+Dda+Scalar,Wide64+Sibling+Flat+Dda+Scalar -Runs 2 -ReportPath artifacts/r1.7g3-siblings.json
        & $runner -R17G3 -NoBuild -Groups AR -Variants Wide64+TwoLevels+Flat+Dda+Scalar,Wide64+UpperCompressedPages+Flat+Dda+Scalar -Runs 3 -ReportPath artifacts/r1.7g3-page-scan.json
    }

    if ($Suite -contains 'Native') {
        $overlay = 'OverlayMaskSummary','OverlayCompactMaskSummary','OverlayCompactDirectMaskSummary','OverlayPackedMaskSummary','OverlayPackedDirectMaskSummary'
        $split = 'SplitMaskSummary','SplitCompactMaskSummary','SplitPackedMaskSummary'
        $early = 'SplitEager','OverlayEager','SplitRuns','OverlayRuns','SplitGrouped','OverlayGrouped'
        $explicit = 'OctreeIncremental','WideSibling','WideSoa','WideCompressedSoa','WidePagesFlat'
        $plain = @($overlay + $split | ForEach-Object { "$_+Scalar+None+1024" })
        & $runner -R17G3Native -NoBuild -Groups AS -Variants $plain -Runs 3 -ReportPath artifacts/r1.7g3-native-density.json
        $mutation = @($overlay[0,1,3] + $split + $early + $explicit | ForEach-Object { "$_+Scalar+None+1024" })
        & $runner -R17G3Native -NoBuild -Groups AJ -Variants $mutation -Runs 2 -ReportPath artifacts/r1.7g3-native-mutation.json
        $rays = @($overlay[0,1,3] + $explicit | ForEach-Object { "$_+Scalar+None+1024" })
        $rays += @($overlay[0,1,3] | ForEach-Object { "$_+Combined+None+1024" })
        & $runner -R17G3Native -NoBuild -Groups AK -Variants $rays -Runs 2 -ReportPath artifacts/r1.7g3-native-rays.json

        $observation = @(foreach ($writer in $overlay[0,1,3,4]) {
            foreach ($policy in 'None','OnDemand','Snapshot','Cached') { "$writer+Scalar+$policy+1024" }
        })
        $observation += 'OverlayMaskSummary+Scalar+Cached+8','OverlayMaskSummary+Scalar+Cached+128'
        & $runner -R17G3Native -NoBuild -Groups AL -Variants $observation -Runs 2 -ReportPath artifacts/r1.7g3-observation.json
        $complete = $observation + @($split + $explicit + @('OverlayEager','OverlayRuns','OverlayGrouped') |
            ForEach-Object { "$_+Scalar+None+1024" })
        $complete += @($overlay | ForEach-Object { "$_+Combined+Cached+1024"; "$_+Combined+None+1024" })
        & $runner -R17G3Native -NoBuild -Groups AN -Variants $complete -Runs 2 -TotalSeconds 1200 -ReportPath artifacts/r1.7g3-complete.json
        & $runner -R17G3Native -NoBuild -Groups AM -Variants OverlayMaskSummary+Scalar+OnDemand+1024,OverlayMaskSummary+Scalar+Cached+1024,OverlayPackedDirectMaskSummary+Scalar+Cached+1024 -Runs 2 -ReportPath artifacts/r1.7g3-concurrency.json
    }

    if ($Suite -contains 'Frozen') {
        $interleave = Join-Path $PSScriptRoot 'Run-R17G0Interleaved.ps1'
        & $interleave -Checkout @($FrozenB,$FrozenC,$root) -Label G2B,G2C,G3 -GroupedWorker -Groups AA -Variant OverlayMaskSummary -Runs 6 -NoBuild -Checkpoint R1.7G3 -ReportPath artifacts/r1.7g3-frozen-slot.json
        & $interleave -Checkout @($FrozenC,$root) -Label G2C,G3 -CompositionWorker -Groups AI -Variant Wide64+UpperCompressedPages+Flat+Dda+Scalar -Runs 4 -NoBuild -Checkpoint R1.7G3 -ReportPath artifacts/r1.7g3-frozen-upper.json
        foreach ($entry in @(
            @{ Group='D'; Variant='Wide64+Packed+Flat+Dda+Scalar'; File='packed' },
            @{ Group='D'; Variant='Wide64+Sibling+Flat+Dda+Scalar'; File='sibling' },
            @{ Group='AO'; Variant='Wide64+Compressed+Flat+Dda+Scalar'; File='compressed' },
            @{ Group='AC'; Variant='Wide64+ParentPackedPoints+Flat+Dda+Scalar'; File='column' },
            @{ Group='AC'; Variant='Wide64+TwoLevels+Flat+Dda+Scalar'; File='page' })) {
            & $interleave -Checkout @($FrozenC,$root) -Label G2C,G3 -CompositionWorker -Groups $entry.Group -Variant $entry.Variant -Runs 2 -NoBuild -Checkpoint R1.7G3 -ReportPath "artifacts/r1.7g3-frozen-$($entry.File).json"
        }
        & $interleave -Checkout @($FrozenC,$root) -Label G2C,G3 -PreparedWorker -Groups AD -Variant Consumer -Runs 2 -NoBuild -Checkpoint R1.7G3 -ReportPath artifacts/r1.7g3-frozen-prepared.json
        & $interleave -Checkout @($FrozenC,$root) -Label G2C,G3 -UniformWorker -Groups Q,R -Variant UniformOverlay -Runs 2 -NoBuild -Checkpoint R1.7G3 -ReportPath artifacts/r1.7g3-frozen-native.json
        & $interleave -Checkout @($FrozenC,$root) -Label G2C,G3 -UniformWorker -Groups Q,R -Variant UniformSplit -Runs 2 -NoBuild -Checkpoint R1.7G3 -ReportPath artifacts/r1.7g3-frozen-native-split.json
    }
} finally { Pop-Location }
