param([string]$Root='artifacts/ef3a/replay')
$ErrorActionPreference='Stop'
[Threading.Thread]::CurrentThread.CurrentCulture=[cultureinfo]::InvariantCulture

# Compare medians within worker, then give each ordinary process one vote.
function Compare-Series($unit,$case,$control,$candidate){
    $x=@($values["$case/$control"])
    $y=@($values["$case/$candidate"])
    if($x.Count -ne 4 -or $y.Count -ne 4){throw "Missing $case/$candidate"}
    $sx=$x[0..2]|Sort-Object
    $sy=$y[0..2]|Sort-Object
    $a=$sx[2]/$sx[0]-1
    $b=$sy[2]/$sy[0]-1
    $gain=foreach($i in 0..3){100*(1-$y[$i]/$x[$i])}
    [pscustomobject]@{
        scene=$case;unit=$unit;control=$control;candidate=$candidate
        baseline=$sx[1];result=$sy[1]
        savedPct=[math]::Round(100*(1-$sy[1]/$sx[1]),2)
        worker0Pct=[math]::Round($gain[0],2);worker1Pct=[math]::Round($gain[1],2)
        worker2Pct=[math]::Round($gain[2],2);pinnedPct=[math]::Round($gain[3],2)
        controlSpreadPct=[math]::Round(100*$a,2);candidateSpreadPct=[math]::Round(100*$b,2)
        stableGain=($a -le .15 -and $b -le .15 -and ($gain|Measure-Object -Minimum).Minimum -ge 5)
    }
}
$values=@{}
foreach($worker in 'default0','default1','default2','pinned'){
    foreach($file in 'graph','runtime'){
        $graph=$file -eq 'graph'
        $field=if($graph){'nsEdit'}else{'replayMs'}
        $rows=Import-Csv "$Root/$worker/$file.csv" | Where-Object {[int]$_.repeat -ge 0}
        $groups=$rows | Group-Object {if($graph){"$($_.kind)$($_.n)/$($_.local)"}else{"$($_.scene)/$($_.strategy)"}}
        foreach($g in $groups){
            if($g.Count -ne 3){throw "Bad batch count $worker $($g.Name)"}
            $m=$g.Group|ForEach-Object {[double]$_.$field}|Sort-Object
            $values[$g.Name]+= @($m[1])
        }
    }
}
$summary=@(
    foreach($name in 'original','building','toggle','independent','diamond','narrow16','wide16','islands8','islands32','wake'){
        if($name -eq 'original'){Compare-Series ms $name Historical Common; Compare-Series ms $name Historical Sleep}
        Compare-Series ms $name Common Aligned
        Compare-Series ms $name Aligned Independent
        Compare-Series ms $name Independent Sleep
        Compare-Series ms $name Sleep Incremental
        Compare-Series ms $name Common Sleep
    }
    foreach($n in 16,256,4096){
        foreach($kind in 'pairs','chain','ring','mesh'){Compare-Series ns/edit "$kind$n" False True}
    }
)
$summary|Export-Csv "$Root/summary.csv" -NoTypeInformation
$trace=Import-Csv "$Root/trace.csv"|ConvertTo-Json -Compress
$costs=Import-Csv "$Root/summary.csv"|Where-Object {$_.control -eq 'Common' -and $_.candidate -eq 'Sleep'}|ConvertTo-Json -Compress
$html=Get-Content -Raw -Encoding UTF8 "$PSScriptRoot/Compare.html"
[IO.File]::WriteAllText((Join-Path (Resolve-Path $Root) 'visual.html'),$html.Replace('/*TRACE*/',$trace).Replace('/*TIMES*/',$costs))
