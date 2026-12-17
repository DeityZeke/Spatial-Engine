param([string]$Source='docs/evidence/consolidation.1c-l',[string]$Dest='artifacts/report1cl')
$ErrorActionPreference='Stop'
[System.Threading.Thread]::CurrentThread.CurrentCulture=[Globalization.CultureInfo]::InvariantCulture
dotnet run -c Release --project "$PSScriptRoot/../Consolidation1BReport" -- $Source $Dest "$PSScriptRoot/Dashboard.html"
if($LASTEXITCODE){throw 'Aggregation failed'}
# Keep the 1B files unchanged. Apply extra 1C screens to paired worker medians.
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
    $limit=if($ref.op -in 'complete','doorsMesh','surface','remap','materials256','materials-direct','materials-copy'){1000.0}else{1.0}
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
        if($r.op -eq 'unchanged'){continue} # shared mutable owner invalidated the original cache trial
        $prefix="$($r.family),$($r.scene),$($r.op),"
        Compare-ChunkLane ($prefix+$r.control) ($prefix+$r.candidate)
    }
    foreach($r in ($summary.Values|Where-Object {$_.family -eq 'masks' -and $_.op -eq 'direct' -and $_.model -notlike '*-dup'}|Sort-Object scene,model)){
        foreach($refOp in 'points64','classThen','copy'){
            Compare-ChunkLane "masks,$($r.scene),$refOp,$($r.model)" "masks,$($r.scene),direct,$($r.model)"
        }
    }
    foreach($m in 'L0','L1','L2','L3'){
        Compare-ChunkLane 'masks,checker,copy,L0' "masks,checker,direct,$m"
        foreach($fixture in 'ordinary','resident'){
            Compare-ChunkLane "consumers,$fixture,materials256,L0" "consumers,$fixture,materials-direct,$m"
        }
    }
)
$report|Export-Csv "$Dest/screens.csv" -NoTypeInformation -Encoding utf8
if(Test-Path "$Source/visual/headless.json"){
    if((Get-FileHash "$Source/visual/headless.json").Hash -ne (Get-FileHash "$Source/visual/rendered.json").Hash){throw 'Visual replay mismatch'}
}
if(Test-Path "$Source/history/controls.json"){
    $actual=(Get-Content -Raw "$Source/history/controls.json"|ConvertFrom-Json).data |ConvertTo-Json -Depth 40 -Compress
    $original=(Get-Content -Raw 'docs/evidence/sandbox.6c/controls.json'|ConvertFrom-Json).data |ConvertTo-Json -Depth 40 -Compress
    if($actual -cne $original){throw '6C controls mismatch'}
}
Write-Output "1C-L comparisons $($report.Count)"
