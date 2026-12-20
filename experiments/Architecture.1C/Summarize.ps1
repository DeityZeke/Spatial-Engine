param([string]$Output='artifacts/ar1c/primary')
$ErrorActionPreference='Stop'
$index=@{}
$answers=@{}
$groups=@{}
foreach($i in 1..4){
    $raw=Import-Csv "$Output/w$i.csv"
    foreach($row in $raw){
        if($answers.ContainsKey($row.scenario) -and $answers[$row.scenario] -ne $row.answer){throw 'Checksum disagreement'}
        $answers[$row.scenario]=$row.answer
        if($row.repeat -eq 0){continue}
        $key=$row.scenario+'/'+$row.lane
        if(!$groups.ContainsKey($key)){$groups[$key]=@{}}
        $groups[$key][$i]+=, $row
    }
}
$rows=foreach($key in ($groups.Keys|Sort-Object)){
    $group=$groups[$key]
    $name,$lane=$key.Split('/')
    $worst=0.0
    $ns=foreach($i in 1..4){
        if($group[$i].Count -ne 3){throw $key}
        $times=@($group[$i]|ForEach-Object {[double]$_.nsPerOp}|Sort-Object)
        $worst=[math]::Max($worst,$times[2]/$times[0])
        $times[1]
    }
    $sorted=@($ns[0..2]|Sort-Object)
    $spread=$sorted[2]/$sorted[0]
    $bytes=@(1..3|ForEach-Object {$group[$_]}|ForEach-Object {[double]$_.bytesPerOp}|Sort-Object)
    $record=[pscustomobject]@{scenario=$name;lane=$lane;us=$sorted[1]/1000;bytes=$bytes[4];
        w1=$ns[0];w2=$ns[1];w3=$ns[2];pinned=$ns[3];within=[math]::Round($worst,4);across=[math]::Round($spread,4);
        stable=($spread -le 1.15 -and $worst -le 1.25)}
    $index[$key]=$record
    $record
}
$rows|Export-Csv "$Output/summary.csv" -NoTypeInformation
$decisions=foreach($candidate in $rows){
    $name=$candidate.scenario
    foreach($baseline in 'A','C','D','E','G'){
        $a=$index["$name/$baseline"]
        if(!$a -or $candidate.lane -eq $baseline){continue}
        $b=$candidate
        $gain=@(foreach($w in 'w1','w2','w3','pinned'){1-$b.$w/$a.$w})
        $delta=@(foreach($w in 'w1','w2','w3','pinned'){($a.$w-$b.$w)/1000})
        $min=($gain|Measure-Object -Minimum).Minimum
        $max=($gain|Measure-Object -Maximum).Maximum
        $absolute=($delta|Measure-Object -Minimum).Minimum
        $verdict=if(!$a.stable -or !$b.stable){'noise'}
            elseif($max -le -.05){'regression'}
            elseif($min -ge .05 -and $absolute -ge 1){if($min -ge .2){'strong'}else{'conditional'}}
            elseif($max -lt .05 -and $min -gt -.05){'small'}
            elseif($min -ge .05){'under 1us'}else{'mixed'}
        [pscustomobject]@{scenario=$name;baseline=$baseline;lane=$b.lane;
            savedUs=[math]::Round($a.us-$b.us,4);percent=[math]::Round(100*(1-$b.us/$a.us),2);
            minPct=[math]::Round(100*$min,2);maxPct=[math]::Round(100*$max,2);
            minUs=$absolute;screen=$verdict}
    }
}
$decisions|Export-Csv "$Output/pairs.csv" -NoTypeInformation
Write-Output "$($rows.Count) cases, $($decisions.Count) comparisons"
