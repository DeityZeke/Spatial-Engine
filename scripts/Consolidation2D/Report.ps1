param([string]$Source='docs/evidence/consolidation.2d',[string]$Dest='artifacts/report2d')
$ErrorActionPreference='Stop'
[System.Threading.Thread]::CurrentThread.CurrentCulture=[Globalization.CultureInfo]::InvariantCulture
dotnet run -c Release --project "$PSScriptRoot/../Consolidation1BReport" -- $Source $Dest "$PSScriptRoot/Dashboard.html"
if($LASTEXITCODE){throw 'Aggregation failed'}
# Keep the 1B files unchanged. Apply extra 2D screens to paired worker medians.
foreach($log in Get-ChildItem $Source -Recurse -Filter '*.jsonl'){
    if($log.BaseName -match '^(paced)\d+$' -and (Get-Content $log.FullName -First 1 |ConvertFrom-Json).Frequency -ne 10000000){throw 'Adjust dashboard clock conversion'}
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
function Compare-ActivityLane($a,$b){
    $before=$rows[$a]
    $after=$rows[$b]
    $ref=$summary[$a]
    $other=$summary[$b]
    if(!$before -or !$after -or $before.Count -ne 3 -or $after.Count -ne 3 -or !$ref.noise){return}
    $change=@(foreach($i in '1','2','3'){100*($after[$i]/$before[$i]-1)})|Sort-Object
    $noise=[Math]::Max([double]$ref.noise,[double]$other.noise)
    $limit=if($ref.op -in 'replay','build','edit'){1000.0}else{1.0}
    $limit=[Math]::Max($limit,[Math]::Max([double]$ref.floor,[double]$other.floor))
    $delta=[double]$other.ns-[double]$ref.ns
    $stable=$ref.stable -eq 'True' -and $other.stable -eq 'True'
    $comparable=$stable -and $noise -le 5 -and $change[0] -ge -10 -and $change[2] -le 10
    $investigate=$stable -and $change[0] -gt 0 -and $change[1] -gt [Math]::Max(5.0,$noise) -and $delta -gt $limit
    $faster=$stable -and $change[2] -lt 0 -and -$change[1] -gt [Math]::Max(10.0,2*$noise) -and -$delta -gt $limit
    [pscustomobject]@{family=$ref.family;scene=$ref.scene;op=$ref.op;control=$ref.model;candidate=$other.model;
        path=$other.op;deltaNs=$delta;minPct=$change[0];pairedPct=$change[1];maxPct=$change[2];noise=$noise;
        within5=($stable -and $noise -le 5 -and $change[2] -le 5 -and $change[0] -ge -5);stable=$stable;withinBand=$comparable;investigate=$investigate;faster=$faster}
}
$report=@(
    foreach($r in (Import-Csv "$Dest/pairs.csv")){
        $prefix="$($r.family),$($r.scene),$($r.op),"
        Compare-ActivityLane ($prefix+$r.control) ($prefix+$r.candidate)
    }

)
$report|Export-Csv "$Dest/screens.csv" -NoTypeInformation -Encoding utf8
if(Test-Path "$Source/Visual/headless.json"){
    if((Get-FileHash "$Source/visual/headless.json").Hash -ne (Get-FileHash "$Source/visual/rendered.json").Hash){throw 'Visual replay mismatch'}
}
if(Test-Path "$Source/verifyHistorical/controls.json"){
    $actual=(Get-Content -Raw "$Source/verifyHistorical/controls.json"|ConvertFrom-Json).data |ConvertTo-Json -Depth 40 -Compress
    $original=(Get-Content -Raw 'docs/evidence/sandbox.6c/controls.json'|ConvertFrom-Json).data |ConvertTo-Json -Depth 40 -Compress
    if($actual -cne $original){throw '6C controls mismatch'}
}
# Tail evidence stays separate from the five-window eligibility screens.
# Read only paced facts. Other raw records intentionally have case-sensitive keys.
$raw=Get-ChildItem $Source -Recurse -Filter "paced?.jsonl"
function Write-Distribution($worker,$label,[double[]]$us,$cpu,$seconds) {
    [array]::Sort($us)
    $n=$us.Length
    $avg=($us|Measure-Object -Average).Average
    [pscustomobject]@{
        worker=$worker;phase=$label;count=$n;averageUs=$avg;medianUs=$us[[math]::Ceiling(.5*$n)-1]
        p95Us=$(if($n -ge 20){$us[[math]::Ceiling(.95*$n)-1]})
        p99Us=$(if($n -ge 100){$us[[math]::Ceiling(.99*$n)-1]})
        maxUs=$us[-1]
        cpuMsPerSimSecond=$(if($seconds){$cpu/$seconds})
        cpuUsPer30=$(if($seconds){1000*$cpu/($seconds*30)})
        cpuUsPer60=$(if($seconds){1000*$cpu/($seconds*60)})
    }
}
$tails=@(
    foreach($w in 1,2,3){
        $facts=@($raw|Where-Object BaseName -eq "paced$w"|ForEach-Object {Get-Content $_.FullName | ForEach-Object {$_|ConvertFrom-Json}})
        foreach($record in $facts|Where-Object kind -eq 'sustained'){
            Write-Distribution $w $record.key ($record.calls|ForEach-Object {$_/10}) $record.cpuMs 3.2
        }
        foreach($group in 'paced','observe'){
            $events=@($facts|Where-Object kind -eq $group)
            if(!$events.Count){continue}
            foreach($phase in 'edit','step','pub','read','repeat','total'){
                if($null -eq $events[0].$phase){continue}
                Write-Distribution $w "$group-$phase" ($events|ForEach-Object {$_.$phase/10}) $null 0
            }
        }
    }
)
if($tails.Count){$tails|Export-Csv "$Dest/latency.csv" -NoTypeInformation -Encoding utf8}
Write-Output "2D comparisons $($report.Count)"
