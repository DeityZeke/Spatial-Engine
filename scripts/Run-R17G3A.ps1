[CmdletBinding()]
param(
    [ValidateSet('Screen','Distribution','Controls','Resident','Frozen')] [string[]] $Suite = @('Screen','Distribution','Controls','Resident','Frozen'),
    [string] $FrozenG3 = 'artifacts/frozen-r17g3',
    [switch] $NoBuild
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$runner = Join-Path $PSScriptRoot 'Run-R16.ps1'
Push-Location -LiteralPath $root
try {
    if ($Suite -contains 'Frozen') {
        $FrozenG3 = (Resolve-Path -LiteralPath $FrozenG3).Path
        if ((git -C $FrozenG3 rev-parse HEAD) -ne '36cd69ea3b1cbf87a7ab699423aae2f2c023181d' -or (git -C $FrozenG3 status --porcelain)) {
            throw 'Use the clean, accepted R1.7G3 worktree.'
        }
    }
    if (!$NoBuild) {
        $checkouts = @($root)
        if ($Suite -contains 'Frozen') { $checkouts += $FrozenG3 }
        foreach ($checkout in $checkouts) {
            dotnet build (Join-Path $checkout 'benchmarks/Spatial.Benchmarks/Spatial.Benchmarks.csproj') -c Release --nologo
            if ($LASTEXITCODE) { throw "Benchmark build failed at $checkout." }
        }
    }

    $page, $upper, $direct, $column, $single, $sibling = @('TwoLevels','UpperCompressedPages','ParentPackedPoints',
        'ParentCompressed','ParentCompressedSingle','Compressed' | ForEach-Object { "Wide64+$_+Flat+Dda+Scalar" })
    $screen = @($page, $upper, "$upper+Track", "$upper+Handoff", $sibling, $direct, $column, $single,
        "$single+DirectRoots", "$single+Track", "$single+Handoff")
    if ($Suite -contains 'Screen') {
        & $runner -R17G3A -NoBuild -Groups AI -Variants $screen -Runs 3 -ReportPath artifacts/r1.7g3a-final-screen.json
    }
    if ($Suite -contains 'Distribution') {
        & $runner -R17G3A -NoBuild -Groups AT -Variants $screen -Runs 3 -ReportPath artifacts/r1.7g3a-distribution.json
    }
    if ($Suite -contains 'Controls') {
        $controls = @($page, $upper, "$upper+Handoff", $sibling, $direct, $column, "$single+DirectRoots", "$single+Handoff")
        & $runner -R17G3A -NoBuild -Groups AO,AQ -Variants $controls -Runs 2 -ReportPath artifacts/r1.7g3a-controls.json
        & $runner -R17G3A -NoBuild -Groups AR -Variants $page,$upper,"$upper+Handoff" -Runs 2 -ReportPath artifacts/r1.7g3a-page-scans.json
        $columns = @('ParentSeparate','ParentTiled','ParentHybridFields' | ForEach-Object { "Wide64+$_+Flat+Dda+Scalar" })
        $columnControls = @($direct, $column, "$single+DirectRoots", "$single+Handoff") + $columns
        & $runner -R17G3A -NoBuild -Groups AC -Variants $columnControls -Runs 2 -ReportPath artifacts/r1.7g3a-column-scans.json
    }
    if ($Suite -contains 'Resident') {
        & $runner -R17G3A -NoBuild -Groups I -Variants $page,$upper,"$upper+Handoff",$direct,"$single+DirectRoots","$single+Handoff" `
            -Runs 2 -ReportPath artifacts/r1.7g3a-resident.json
    }
    if ($Suite -contains 'Frozen') {
        $freeze = @{ Checkout = @($FrozenG3, $root); Label = @('G3','G3A'); NoBuild = $true; Checkpoint = 'R1.7G3A' }
        $interleave = Join-Path $PSScriptRoot 'Run-R17G0Interleaved.ps1'
        foreach ($entry in @(
            @{ Group='AI'; Variant=$upper; File='upper'; Runs=4 },
            @{ Group='AI'; Variant=$page; File='page'; Runs=2 },
            @{ Group='D'; Variant='Wide64+Packed+Flat+Dda+Scalar'; File='packed'; Runs=4 },
            @{ Group='AO'; Variant=$sibling; File='sibling'; Runs=2 },
            @{ Group='AC'; Variant=$direct; File='column'; Runs=2 },
            @{ Group='AC'; Variant='Wide64+ParentSeparate+Flat+Dda+Scalar'; File='separate'; Runs=2 },
            @{ Group='AC'; Variant='Wide64+ParentTiled+Flat+Dda+Scalar'; File='tiled'; Runs=2 },
            @{ Group='AC'; Variant='Wide64+ParentHybridFields+Flat+Dda+Scalar'; File='hybrid'; Runs=2 })) {
            & $interleave @freeze -CompositionWorker -Groups $entry.Group -Variant $entry.Variant -Runs $entry.Runs `
                -ReportPath "artifacts/r1.7g3a-frozen-$($entry.File).json"
        }
        & $interleave @freeze -PreparedWorker -Groups AD -Variant Consumer -Runs 4 -ReportPath artifacts/r1.7g3a-frozen-prepared.json
        & $interleave @freeze -GroupedWorker -Groups AA -Variant OverlayMaskSummary -Runs 4 -ReportPath artifacts/r1.7g3a-frozen-grouped.json
    }
} finally { Pop-Location }
