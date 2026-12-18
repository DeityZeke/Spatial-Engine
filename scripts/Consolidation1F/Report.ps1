param([string]$Source='docs/evidence/consolidation.1f',[string]$Dest='artifacts/report1f')
$ErrorActionPreference='Stop'
[System.Threading.Thread]::CurrentThread.CurrentCulture=[Globalization.CultureInfo]::InvariantCulture
dotnet run -c Release --project "$PSScriptRoot/../Consolidation1BReport" -- $Source $Dest "$PSScriptRoot/Dashboard.html"
if($LASTEXITCODE){throw 'Aggregation failed'}
# Keep the 1B files unchanged. Apply extra 1F screens to paired worker medians.
foreach($log in Get-ChildItem $Source -Recurse -Filter '*.jsonl'){
    if($log.BaseName -match '^(steady|play)\d+
foreach($r in (Import-Csv "$Dest/workers.csv")){
    $k="$($r.family),$($r.scene),$($r.op),$($r.model)"
    if(!$rows.ContainsKey($k)){$rows[$k]=@{}}
    $rows[$k][$r.worker]=[double]$r.ns
}
$summary=@{}
foreach($r in (Import-Csv "$Dest/summary.csv")){
    $summary["$($r.family),$($r.scene),$($r.op),$($r.model)"]=$r
}
function Compare-ChunkLane($a,$b){
    $before=$rows[$a]
    $after=$rows[$b]
    $ref=$summary[$a]
    $other=$summary[$b]
    if(!$before -or !$after -or $before.Count -ne 3 -or $after.Count -ne 3 -or !$ref.noise){return}
    $change=@(foreach($i in '1','2','3'){100*($after[$i]/$before[$i]-1)})|Sort-Object
    $noise=[Math]::Max([double]$ref.noise,[double]$other.noise)
    $limit=if($ref.op -in 'complete','doorsMesh','surface','remap','materials256','materials-direct','materials-copy','game','heatReplay','build','initialMesh','populate','construct','lifetime'){1000.0}else{1.0}
    $limit=[Math]::Max($limit,[Math]::Max([double]$ref.floor,[double]$other.floor))
    $delta=[double]$other.ns-[double]$ref.ns
    $stable=$ref.stable -eq 'True' -and $other.stable -eq 'True'
    $comparable=$stable -and $noise -le 5 -and $change[0] -ge -10 -and $change[2] -le 10
    $investigate=$stable -and $change[0] -gt 0 -and $change[1] -gt [Math]::Max(5.0,$noise) -and $delta -gt $limit
    $faster=$stable -and $change[2] -lt 0 -and -$change[1] -gt [Math]::Max(10.0,2*$noise) -and -$delta -gt $limit
    [pscustomobject]@{family=$ref.family;scene=$ref.scene;op=$ref.op;control=$ref.model;candidate=$other.model;
        path=$other.op;deltaNs=$delta;minPct=$change[0];pairedPct=$change[1];maxPct=$change[2];noise=$noise;
        stable=$stable;withinBand=$comparable;investigate=$investigate;faster=$faster}
}
$report=@(
    foreach($r in (Import-Csv "$Dest/pairs.csv")){
        $prefix="$($r.family),$($r.scene),$($r.op),"
        Compare-ChunkLane ($prefix+$r.control) ($prefix+$r.candidate)
    }
    foreach($m in 'F1','F2','Dense','F3','C'){
        foreach($op in 'heatReplay','reconcile','acquisition','initialHeat','advance'){
            Compare-ChunkLane "thermal,room,$op,$m" "thermal,room,$op,${m}Word"
        }
        foreach($scene in 'ordinary','resident'){
            Compare-ChunkLane "terrain,$scene,materials256,$m" "terrain,$scene,materials-direct,$m"
        }
    }
)
$report|Export-Csv "$Dest/screens.csv" -NoTypeInformation -Encoding utf8
if(Test-Path "$Source/visual/headless.json"){
    if((Get-FileHash "$Source/visual/headless.json").Hash -ne (Get-FileHash "$Source/visual/rendered.json").Hash){throw 'Visual replay mismatch'}
}
if(Test-Path "$Source/controls/controls.json"){
    $actual=(Get-Content -Raw "$Source/controls/controls.json"|ConvertFrom-Json).data |ConvertTo-Json -Depth 40 -Compress
    $original=(Get-Content -Raw 'docs/evidence/sandbox.6c/controls.json'|ConvertFrom-Json).data |ConvertTo-Json -Depth 40 -Compress
    if($actual -cne $original){throw '6C controls mismatch'}
}
Write-Output "1F comparisons $($report.Count)" -and (Get-Content $log.FullName -First 1 |ConvertFrom-Json).Frequency -ne 10000000){throw 'Adjust dashboard clock conversion'}
}
$rows=@{}
foreach($r in (Import-Csv "$Dest/workers.csv")){
    $k="$($r.family),$($r.scene),$($r.op),$($r.model)"
    if(!$rows.ContainsKey($k)){$rows[$k]=@{}}
    $rows[$k][$r.worker]=[double]$r.ns
}
$summary=@{}
foreach($r in (Import-Csv "$Dest/summary.csv")){
    $summary["$($r.family),$($r.scene),$($r.op),$($r.model)"]=$r
}
function Compare-ChunkLane($a,$b){
    $before=$rows[$a]
    $after=$rows[$b]
    $ref=$summary[$a]
    $other=$summary[$b]
    if(!$before -or !$after -or $before.Count -ne 3 -or $after.Count -ne 3 -or !$ref.noise){return}
    $change=@(foreach($i in '1','2','3'){100*($after[$i]/$before[$i]-1)})|Sort-Object
    $noise=[Math]::Max([double]$ref.noise,[double]$other.noise)
    $limit=if($ref.op -in 'complete','doorsMesh','surface','remap','materials256','materials-direct','materials-copy','game','heatReplay','build'){1000.0}else{1.0}
    $limit=[Math]::Max($limit,[Math]::Max([double]$ref.floor,[double]$other.floor))
    $delta=[double]$other.ns-[double]$ref.ns
    $stable=$ref.stable -eq 'True' -and $other.stable -eq 'True'
    $comparable=$stable -and $noise -le 5 -and $change[0] -ge -10 -and $change[2] -le 10
    $investigate=$stable -and $change[0] -gt 0 -and $change[1] -gt [Math]::Max(5.0,$noise) -and $delta -gt $limit
    $faster=$stable -and $change[2] -lt 0 -and -$change[1] -gt [Math]::Max(10.0,2*$noise) -and -$delta -gt $limit
    [pscustomobject]@{family=$ref.family;scene=$ref.scene;op=$ref.op;control=$ref.model;candidate=$other.model;
        path=$other.op;deltaNs=$delta;minPct=$change[0];pairedPct=$change[1];maxPct=$change[2];noise=$noise;
        stable=$stable;withinBand=$comparable;investigate=$investigate;faster=$faster}
}
$report=@(
    foreach($r in (Import-Csv "$Dest/pairs.csv")){
        $prefix="$($r.family),$($r.scene),$($r.op),"
        Compare-ChunkLane ($prefix+$r.control) ($prefix+$r.candidate)
    }
    foreach($test in 'aligned','one','two','three','seam','negative','spread64','mixed'){
        Compare-ChunkLane "queries,$test,direct,L2" "queries,$test,assembled,L2"
        Compare-ChunkLane "queries,$test,assembled,L2" "queries,$test,direct,C"
    }
    foreach($scene in 'ordinary','resident'){
        foreach($m in 'L2','C','Fast','E1'){
            Compare-ChunkLane "consumers,$scene,materials256,$m" "consumers,$scene,materials-direct,$m"
        }
    }
)
$report|Export-Csv "$Dest/screens.csv" -NoTypeInformation -Encoding utf8
if(Test-Path "$Source/visual/headless.json"){
    if((Get-FileHash "$Source/visual/headless.json").Hash -ne (Get-FileHash "$Source/visual/rendered.json").Hash){throw 'Visual replay mismatch'}
}
if(Test-Path "$Source/controls/controls.json"){
    $actual=(Get-Content -Raw "$Source/controls/controls.json"|ConvertFrom-Json).data |ConvertTo-Json -Depth 40 -Compress
    $original=(Get-Content -Raw 'docs/evidence/sandbox.6c/controls.json'|ConvertFrom-Json).data |ConvertTo-Json -Depth 40 -Compress
    if($actual -cne $original){throw '6C controls mismatch'}
}
Write-Output "1F comparisons $($report.Count)"
