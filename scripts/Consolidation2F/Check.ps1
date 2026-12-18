# Check a 2F checkout, without running benchmark workers.
$ErrorActionPreference='Stop'
$base='d7bc404f03fe2ab70ea648975b10c2de193648b5'
$e='docs/evidence/consolidation.2f'
$dir="artifacts/check2F-$([guid]::NewGuid().ToString('N'))"
& "$PSScriptRoot/Inventory.ps1" -Output $dir
foreach($name in 'services.csv','projects.csv','files.csv'){
    if((Compare-Object (Get-Content "$dir/$name" -Encoding UTF8) (Get-Content "$e/$name" -Encoding UTF8) -SyncWindow 0)){throw $name}
}
$before=Import-Csv "$e/base-api.csv"
foreach($lane in 'full','runtime'){
    $after=Import-Csv "$e/$lane-api.csv"
    $expected=if($lane -eq 'full'){$before}else{$before|Where-Object library -ne 'Spatial.Reference'}
    if(Compare-Object $expected $after -Property library,binary,contract,types,members,dependencies,friends){throw $lane}
}
git diff --exit-code --quiet $base -- src experiments tests fixtures examples benchmarks SpatialLab.slnx Directory.Build.props global.json docs/evidence ":(exclude)$e/**"
if($LASTEXITCODE){throw 'Baseline input or historical evidence changed'}
$docs=git diff --name-only $base -- '*.md'
if($LASTEXITCODE){throw 'Missing baseline'}
$count=0
foreach($doc in $docs){
    foreach($link in [regex]::Matches((Get-Content -LiteralPath $doc -Encoding UTF8 -Raw),'\]\(([^)]+)\)')){
        $path=$link.Groups[1].Value.Split('#')[0]
        if(!$path -or $path -match '^https?://'){continue}
        if(!(Test-Path -LiteralPath (Join-Path (Split-Path (Resolve-Path $doc)) $path))){throw "$doc -> $path"}
        $count++
    }
}
foreach($mode in 'headless','rendered'){
    $state="$e/labs/ordinary/$mode/$mode.json"
    if((Get-FileHash $state).Hash -ne (Get-FileHash "docs/evidence/consolidation.2e/ordinary/$mode.json").Hash){throw $state}
}
if((Get-FileHash SpatialLab-Design-Principles.pdf).Hash -ne '580C6EF621469062720CCF2094C8A1C397CF502C43BE9B26DA05BF5B1E766256'){throw 'PDF'}
"PASS indexes, library hashes, unchanged evidence, $count local file links, replay states and PDF"
