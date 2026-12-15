param([string]$Directory='docs/evidence/sandbox.4b-r')
$ErrorActionPreference='Stop'
$out=(Resolve-Path $Directory).Path
[Threading.Thread]::CurrentThread.CurrentCulture=[Globalization.CultureInfo]::InvariantCulture
function Read-Data($name){ Get-Content "$out/$name.json" -Raw -Encoding utf8 |ConvertFrom-Json }
function Save-Data($name,$table){ $table|Export-Csv "$out/$name.csv" -NoTypeInformation -Encoding utf8 }
function Get-Median($values){
    [double[]]$a=$values
    [array]::Sort($a)
    $n=$a.Count
    ($a[[math]::Floor(($n-1)/2)]+$a[[math]::Floor($n/2)])/2
}
function Get-Total($values){($values |Measure-Object -Sum).Sum}
function Get-Ratio($a,$b){ if($b){$a/$b} }
function Format-Area($units,$inlet){
    ([double]$units*256/$inlet).ToString('G17',[Globalization.CultureInfo]::InvariantCulture)
}
$cases=Read-Data cases
$summary=foreach($r in $cases){
    $c=$r.c
    $expected=if($r.expected -ge 0){1+($r.f*$r.f-1)*$r.expected}
    if($expected -and $expected -ne $c.Leaves){throw "Incorrect $($r.key)"}
    [pscustomobject]@{name=$r.key;factor=$r.f;axis=$r.Axis;length=$r.Blocks;bits=$r.Bits;finestM=$r.finest
        uniformAnalytical=$r.uniform;expectedLeaves=$expected;observedLeaves=$c.Leaves;incoming=$c.Incoming
        active=$c.Active;peak=$c.Peak;records=$c.Generated;retiredParents=$c.Splits;terminal=$c.Terminals
        depth=$c.Depth;visits=$c.Visits;classifications=$c.Classifications;fine=$c.Reads;passes=$c.Passes
        mixed=$c.Mixed;openUnits=$c.Open;blockedUnits=$c.Blocked;unknownUnits=$c.Unknown
        openM2=Format-Area $c.Open $r.uniform;blockedM2=Format-Area $c.Blocked $r.uniform
        unresolvedM2=Format-Area $c.Unknown $r.uniform;nodeBytes=$c.PeakBytes;arenaBytes=$r.capacity}
}
Save-Data structural $summary
foreach($r in Import-Csv "$out/structural.csv"){
    if(([long]$r.openUnits+[long]$r.blockedUnits+[long]$r.unknownUnits) -ne [long]$r.uniformAnalytical -or
        ([double]$r.openM2+[double]$r.blockedM2+[double]$r.unresolvedM2) -ne 256){
        throw "Area export mismatch $($r.name)"
    }
}
$series=foreach($r in $cases |Where-Object {$_.key -match '^single-\d+$' -and $_.f -gt 1}){
    $steps=Read-Data "$($r.key)-$($r.f)"
    $splits=@($steps|Where-Object Kind -eq 'split')
    foreach($s in $splits){
        $last=$s.FirstChild+$s.Children
        $direct=@($steps|Where-Object {$_.Id -ge $s.FirstChild -and $_.Id -lt $last})
        $mixed=@($direct|Where-Object Kind -eq 'split').Count
        $terminal=@($direct|Where-Object Kind -eq 'block').Count
        [pscustomobject]@{bits=$r.Bits;factor=$r.f;depth=$s.Level+1;parent=$s.Id;first=$s.FirstChild;last=$last-1
            sideM=$s.Side*16/$r.N/$r.f;parentM2=Format-Area $s.Area $r.uniform;children=$s.Children;retired=1
            homogeneous=$s.Children-$mixed-$terminal;mixed=$mixed;terminal=$terminal
            expected=1+($s.Level+1)*($s.Children-1);observed=$s.Active;afterDirectTerminal=$s.Active-$terminal
            queriesAtSplit=$s.Queries;visitsAtSplit=$s.Visits;bytesAtSplit=$s.Bytes;records=$s.Records}
    }
}
Save-Data levels $series
$distances=[Collections.Generic.List[object]]::new()
$timings=foreach($round in 1..3){
    $trial=Read-Data "round$round"
    if($trial.rows.Count -ne 18){throw 'Incomplete timing'}
    foreach($d in $trial.distances){
        $distances.Add([pscustomobject]@{round=$round;blocks=$d.blocks;factor=$d.f;ns=$d.ns;cpuNs=$d.cpuNs
            visits=$d.counts.Visits;active=$d.counts.Active;skipMetres=$d.counts.Skipped;nsPerBlock=$d.ns/$d.blocks})
    }
    foreach($t in $trial.rows){
        $c=$t.counts
        $ns=$t.ns
        $w=$t.sustained
        $name="$($t.key)-$($t.bits)"
        if($w.Count -ne 8 -or [math]::Abs((Get-Median $w.Ns)-$ns) -gt .001){throw 'Median mismatch'}
        [pscustomobject]@{name=$name;round=$round;factor=$t.f;repeat=$t.repeat;batch=$t.batch;coldNs=$t.cold
            warmSeconds=Get-Total $t.warm.Seconds;stable=$t.stable;driftPct=100*$t.drift;ns=$ns;cpuNs=Get-Median $w.CpuNs
            iterations=Get-Total $w.Iterations;allocated=Get-Total $w.Bytes;pauseMs=Get-Total $w.PauseMs
            queries=$c.Queries;reads=$c.Reads;peakBytes=$c.PeakBytes;arenaBytes=$t.CapacityBytes
            perVisit=$ns/$c.Visits;perSplit=Get-Ratio $ns $c.Splits;perLeaf=$ns/$c.Leaves
            perStopped=Get-Ratio $ns $c.Terminals;perLevel=Get-Ratio $ns $c.Depth;bytesPerPeak=$c.PeakBytes/$c.Peak}
    }
}
Save-Data timing $timings
Save-Data distance $distances
$verdicts=foreach($g in $timings|Group-Object name){
    $pairs=foreach($i in 1..3){
        $a=$g.Group|Where-Object round -eq $i
        $b=($a|Where-Object {$_.factor -eq 2 -and !$_.repeat}).ns
        $r=($a|Where-Object repeat).ns
        $w=($a|Where-Object factor -eq 4).ns
        [pscustomobject]@{noise=[math]::Abs($r/$b-1);B=1-[math]::Max($b,$r)/$w;W=1-$w/[math]::Min($b,$r)}
    }
    $noise=($pairs.noise|Measure-Object -Maximum).Maximum
    $gate=[math]::Max(.10,2*$noise)
    $flags=@($g.Group|Where-Object {$_.factor -ne 1 -and (!$_.stable -or [math]::Abs($_.driftPct) -gt 10)}).Count
    $winner=if($flags){'unstable'}elseif(($pairs.B|Measure-Object -Minimum).Minimum -ge $gate){'binary'}
        elseif(($pairs.W|Measure-Object -Minimum).Minimum -ge $gate){'wide'}else{'inconclusive'}
    [pscustomobject]@{name=$g.Name;noise=100*$noise;gate=100*$gate;binary1=100*$pairs[0].B
        binary2=100*$pairs[1].B;binary3=100*$pairs[2].B;wide1=100*$pairs[0].W;wide2=100*$pairs[1].W
        wide3=100*$pairs[2].W;flags=$flags;winner=$winner}
}
Save-Data verdicts $verdicts
$verdicts|Format-Table name,noise,gate,flags,winner

function Save-Chart($name,$title,$subtitle,$table,$max){
    $height=152+52*$table.Count
    $svg=@("<svg xmlns='http://www.w3.org/2000/svg' width='1000' height='$height' font-family='Segoe UI, sans-serif' font-size='16' fill='#1b394a'>",
        "<rect width='100%' height='100%' fill='#f3f8fa'/><text x='30' y='40' font-size='24' font-weight='bold'>$title</text>",
        "<text x='30' y='72'>$subtitle</text>",
        "<text x='30' y='106' fill='#1465a7'>Binary</text><text x='125' y='106' fill='#ab4f14'>Wide</text>")
    $y=125
    foreach($item in $table){
        $svg+="<text x='30' y='$($y+23)'>$($item.label)</text>"
        foreach($f in 2,4){
            $color=if($f -eq 2){'#1465a7'}else{'#ab4f14'}
            $v=if($f -eq 2){$item.b}else{$item.w}
            $length=[math]::Round(645*$v/$max,2)
            $svg+="<rect x='210' y='$y' height='15' width='$length' fill='$color'/><text x='$($length+219)' y='$($y+14)'>$v</text>"
            $y+=19
        }
        $y+=14
    }
    ($svg+'</svg>')|Set-Content -Encoding utf8 "$out/$name.svg"
}
$depth=foreach($d in 0,1,2,3,4,5,6,7,8,10,12){
    $a=$summary|Where-Object name -eq $(if($d){"single-$d"}else{"empty-1-3"})
    [pscustomobject]@{label="$($d*2) binary bits";b=($a|Where-Object factor -eq 2).peak;w=($a|Where-Object factor -eq 4).peak}
}
Save-Chart depth 'One continuing branch' 'Observed peak active leaves before the terminal cell. The zero row is a clear inlet.' $depth 181
$branch=foreach($name in 'single-3','second','staged','cluster','scatter','siblings','broad'){
    $a=$summary|Where-Object name -eq $name
    [pscustomobject]@{label=$name;b=($a|Where-Object factor -eq 2).retiredParents;w=($a|Where-Object factor -eq 4).retiredParents}
}
Save-Chart branches 'Refinement operations by arrangement' 'Complete splits at 64 cells per side except second (256). See structural.csv for area and work.' $branch 86
$cost=foreach($g in $timings|Group-Object name){
    $a=$g.Group|Where-Object {!$_.repeat}
    [pscustomobject]@{label=$g.Name;b=[math]::Round((Get-Median ($a|Where-Object factor -eq 2).ns)/1000,3)
        w=[math]::Round((Get-Median ($a|Where-Object factor -eq 4).ns)/1000,3)}
}
Save-Chart time 'Elapsed microseconds per traversal' 'Median of three round medians. Labels give binary depth in bits. See verdicts.csv for noise gates.' $cost ([math]::Max(($cost.b|Measure-Object -Maximum).Maximum,($cost.w|Measure-Object -Maximum).Maximum))
