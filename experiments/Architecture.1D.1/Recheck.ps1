param([string]$Run='docs/evidence/architecture.1d.1/primary',
    [string]$Control='../ar1d1-control/artifacts/ar1c/proof.log',
    [string]$Before='artifacts/ard/before-proof/check.jsonl')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$old='docs/evidence/architecture.1c'
$med=@{}
foreach($i in 1..4){
    $rows=Import-Csv "$old/w$i.csv"|Where-Object {$_.scenario -eq 'shop0' -and $_.repeat -gt 0}
    foreach($lane in 'A','B','C','E'){
        $times=@($rows|Where-Object lane -eq $lane|ForEach-Object {[double]$_.nsPerOp/1000}|Sort-Object)
        if($times.Count -ne 3){throw $lane}
        $med[$lane]+=, $times[1]
    }
    $gain=100*(1-$med.C[-1]/$med.B[-1])
    "1C w$i workshop us A $($med.A[-1]) B $($med.B[-1]) C $($med.C[-1]) E $($med.E[-1]) C over B $gain%"
}
foreach($lane in 'A','B','C','E'){
    $med[$lane]=@($med[$lane][0..2]|Sort-Object)[1]
    "1C $lane ordinary us $($med[$lane]) over A $(100*(1-$med[$lane]/$med.A))%"
}
"1C C over B $(100*(1-$med.C/$med.B))% E over C $(100*(1-$med.E/$med.C))%"
$reference=@{}
foreach($file in "$old/check.jsonl",$Control,$Before,"$Run/check.jsonl"){
    $count=0
    foreach($line in [IO.File]::ReadLines((Resolve-Path $file).Path)){
        if($line -notmatch '"lane":"A"' -and $line -notmatch '"caseId":"one","lane":"H"'){continue}
        $case=ConvertFrom-Json $line
        $key=$case.caseId+'/'+$case.lane
        # Compare emitted records verbatim except clocks and legitimately changed point reads.
        $data=$line -replace '"ticks":\[[^\]]+\]','' -replace '"reads":\d+',''
        if($key -eq 'flow/A'){
            "Bindings $($case.rows | ForEach-Object {$_.counters[11]})"
            # f77ab07 added a fresh binding to stage 3 after the archived run.
            if($file -eq "$old/check.jsonl"){
                $data=$data.Replace('3,390,2,2,0],"active":23','3,390,3,2,0],"active":23')
            }
        }
        if($file -eq "$old/check.jsonl"){$reference[$key]=$data}
        elseif($reference[$key] -cne $data){throw $key}
        $count+=$case.rows.Count
        if($key -eq 'shop/A'){
            $edits=@($case.rows|Where-Object {$_.stage -gt 0 -and $_.requested})
            "$file $key stages $($edits.stage) requested $(($edits|Measure-Object requested -Sum).Sum) changed $($edits.changed)"
            $cancel=$case.rows[9]
            "cancel rebuild delta $($cancel.counters[9]-$case.rows[8].counters[9]) contacts $($cancel.counters[10])"
        }
        if($key -eq 'one/H'){
            $edit=$case.rows[1]
            "one H requested $($edit.requested) fetched $($edit.fetched) changed $($edit.changed) contacts $($edit.counters[10])"
        }
        if($key -in 'shop/A','historical/A'){
            "$key classes $($case.rows[-1].classes) points $($case.rows[-1].reads) payload $($case.rows[-1].payload)"
        }
    }
    if($file -eq "$old/check.jsonl"){$expected=$count}
    if(!$count -or $count -ne $expected){throw 'Incomplete record set'}
    "$count installed plus one/H records"
}
