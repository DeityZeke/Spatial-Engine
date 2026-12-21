param([string]$Timing='artifacts/ed13b1-run/timing')
$ErrorActionPreference='Stop'
$stored="$PSScriptRoot/../ed.1b.3b/timing"
function Get-EDMedian($items){
    if($items.Count -ne 3){throw 'Expected three ordinary observations'}
    return ($items|Sort-Object {[double]$_})[1]
}
function Get-EDResults($dir,$lane){
    $rows=Import-Csv "$dir/medians.csv"|Where-Object lane -eq $lane
    foreach($worker in 1..4){
        $run=@($rows|Where-Object worker -eq $worker)
        $ordinary=@($run|Where-Object job -NotMatch '^(Op|Trace)')
        if($ordinary.Count -ne 20){throw 'Missing atmospheric jobs'}
        $total=($ordinary|Measure-Object TotalMs -Sum).Sum
        $samples=Import-Csv "$dir/attribution$worker.csv"|Where-Object {[int]$_.rep -gt 0}
        $slot=if($lane -eq 'Direct'){1}else{0}
        $held=$samples|Where-Object lane -eq $slot
        $data=@{'20 jobs TotalMs'=$total}
        foreach($metric in 'readNs','publishUs','readB','publishB'){$data["Held $metric"]=Get-EDMedian $held.$metric}
        foreach($row in $run){
            if($row.job -like 'Op*' -and $row.job -ne 'OpRestart'){continue}
            foreach($metric in 'TotalMs','AdvanceMs','ReadMs','PublishMs','AdvanceAllocB','PublishAllocB','RetainedB'){
                $data["$($row.job) $metric"]=[double]$row.$metric
            }
        }
        $data
    }
}
$past=Get-EDResults $stored Direct
$control=Get-EDResults $Timing Frozen
$live=Get-EDResults $Timing Direct
function Get-EDChange($x,$y){if($x -ne 0){100*($y/$x-1)}}
foreach($key in ($past[0].Keys|Sort-Object)){
    $p,$c,$n=foreach($series in 'past','control','live'){
        $rows=Get-Variable -Name $series -ValueOnly
        Get-EDMedian @($rows[0][$key],$rows[1][$key],$rows[2][$key])
    }
    [pscustomobject]@{metric=$key;stored3B=$p;rerun3B=$c;current=$n;vsStoredPct=(Get-EDChange $p $n)
        vsRerunPct=(Get-EDChange $c $n);pinnedStored=$past[3][$key];pinnedRerun=$control[3][$key];pinnedCurrent=$live[3][$key]}
}
