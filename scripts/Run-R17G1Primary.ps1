[CmdletBinding()]
param([switch] $NoBuild)

$ErrorActionPreference = 'Stop'
$runner = Join-Path $PSScriptRoot 'Run-R16.ps1'
$root = Split-Path -Parent $PSScriptRoot
Push-Location -LiteralPath $root
try {
    if (!$NoBuild) {
        dotnet build benchmarks/Spatial.Benchmarks/Spatial.Benchmarks.csproj -c Release --nologo
        if ($LASTEXITCODE -ne 0) { throw 'Benchmark build failed.' }
    }

    $backing = @('Sibling', 'TwoLevels', 'ParentPackedPoints')
    $directories = @('Flat', 'Hash256')
    $publication = @(foreach ($layout in $backing) {
        foreach ($directory in $directories) { "Wide64+$layout+$directory+Dda+Scalar" }
    })
    & $runner -R17G1 -NoBuild -Variants $publication -Groups AF,J,K,E -Runs 3 -ReportPath artifacts/r1.7g1-directory.json
    & $runner -R17G1 -NoBuild -Variants @(
        'Wide64+OneLevel+Flat+Dda+Scalar', 'Wide64+TwoLevels+Hash64+Dda+Scalar',
        'Wide64+TwoLevels+Spatial256+Dda+Scalar', 'Wide64+TwoLevels+Hash256+Dda+Scalar'
    ) -Groups J,K -Runs 2 -ReportPath artifacts/r1.7g1-directory-controls.json

    $routing = @(foreach ($layout in 'Sibling', 'Compressed') {
        foreach ($route in 'Dda', 'Midpoint') { "Wide64+$layout+Flat+$route+Scalar" }
    })
    & $runner -R17G1 -NoBuild -Variants $routing -Groups N,O,P,L,M -Runs 3 -ReportPath artifacts/r1.7g1-routing.json

    $bits = @(foreach ($layout in 'Sibling', 'TwoLevels', 'Compressed', 'ParentPacked', 'ParentPackedPoints') {
        foreach ($mode in 'Scalar', 'Rows', 'Tables', 'Combined') { "Wide64+$layout+Flat+Dda+$mode" }
    })
    $bits += @('Wide64+Sibling+Flat+Dda+Signs', 'Wide64+Sibling+Flat+Dda+Bits', 'Wide64+Sibling+Flat+Dda+Octants',
        'Wide64+ParentPackedFields+Flat+Dda+Scalar', 'Wide64+ParentPackedFields+Flat+Dda+Rows',
        'Wide64+ParentPackedFields+Flat+Dda+Tables', 'Wide64+ParentPackedFields+Flat+Dda+Combined')
    & $runner -R17G1 -NoBuild -Variants $bits -Groups U,V -Runs 2 -ReportPath artifacts/r1.7g1-traversal.json

    $sparse = @(foreach ($layout in 'Sibling','ParentPackedPoints','ParentHybrid','ParentHybridFields','ParentHybridSingle') {
        foreach ($directory in $directories) { "Wide64+$layout+$directory+Dda+Scalar" }
    })
    & $runner -R17G1 -NoBuild -Variants $sparse -Groups AF,AE,L -Runs 2 -ReportPath artifacts/r1.7g1-sparse.json
    & $runner -R17G1 -NoBuild -Variants @('Octree+Sibling+Flat+Dda+Scalar', 'Octree+ParentPackedPoints+Flat+Dda+Scalar',
        'Octree+ParentHybridSingle+Flat+Dda+Scalar') -Groups AG -Runs 3 -ReportPath artifacts/r1.7g1-aggregate.json
} finally { Pop-Location }
