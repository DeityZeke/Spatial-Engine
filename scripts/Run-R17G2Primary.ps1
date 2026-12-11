[CmdletBinding()]
param([switch] $NoBuild)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$runner = Join-Path $PSScriptRoot 'Run-R16.ps1'
Push-Location -LiteralPath $root
try {
    if (!$NoBuild) {
        dotnet build benchmarks/Spatial.Benchmarks/Spatial.Benchmarks.csproj -c Release --nologo
        if ($LASTEXITCODE) { throw 'Benchmark build failed.' }
    }
    $explicit = 'OctreeIncremental','WideSibling','WidePagesHash256','WideSoa'
    $mutation = @(foreach ($layout in 'Split','Overlay') {
        foreach ($writer in 'Eager','Runs','Grouped','MaskSummary','Transient') { "$layout$writer+Scalar+None+1024" }
    }) + @($explicit | ForEach-Object { "$_+Scalar+None+1024" })
    & $runner -R17G2 -Groups AJ -Variants $mutation -Runs 3 -NoBuild -ReportPath artifacts/r1.7g2-mutation.json
    $rays = @(foreach ($writer in 'SplitEager','SplitMaskSummary','OverlayEager','OverlayMaskSummary') {
        foreach ($mode in 'Scalar','Rows','Octants','Combined') { "$writer+$mode+None+1024" }
    }) + @('OctreeIncremental+Scalar+None+1024','WideSibling+Scalar+None+1024',
        'WideSoa+Scalar+None+1024','WidePagesHash256+Combined+None+1024')
    & $runner -R17G2 -Groups AK -Variants $rays -Runs 2 -NoBuild -ReportPath artifacts/r1.7g2-traversal.json
    $observation = @(foreach ($writer in 'OverlayEager','OverlayGrouped','OverlayMaskSummary','SplitEager','SplitMaskSummary') {
        foreach ($policy in 'None','OnDemand','Snapshot','Cached','Batched','Hybrid','Eager') {
            if ($policy -ne 'Eager' -or $writer.EndsWith('Eager')) { "$writer+Scalar+$policy+1024" }
        }
    })
    & $runner -R17G2 -Groups AL -Variants $observation -Runs 2 -NoBuild -ReportPath artifacts/r1.7g2-observation.json
    $capacity = @('OverlayMaskSummary+Scalar+OnDemand+1024') + @(foreach ($slots in 8,128,1024,4096) {
        foreach ($policy in 'Snapshot','Cached') { "OverlayMaskSummary+Scalar+$policy+$slots" }
    })
    & $runner -R17G2 -Groups AL -Variants $capacity -Runs 2 -NoBuild -ReportPath artifacts/r1.7g2-capacity.json
    $concurrency = @(foreach ($writer in 'OverlayEager','OverlayGrouped','OverlayMaskSummary') {
        foreach ($policy in 'OnDemand','Snapshot','Cached') { "$writer+Scalar+$policy+1024" }
    })
    & $runner -R17G2 -Groups AM -Variants $concurrency -Runs 2 -NoBuild -ReportPath artifacts/r1.7g2-concurrency.json
} finally { Pop-Location }
