param([Parameter(Mandatory)][string]$Dir)
$ErrorActionPreference='Stop'
$all=Import-Csv "$Dir/identity.csv"
if($all.Count -ne 2460){throw 'incomplete identity worker'}
$medians=foreach($g in ($all|Where-Object {[int]$_.rep -gt 0}|Group-Object id,lane)){
    $r=$g.Group[0]
    $cost=@(foreach($s in ($g.Group|Group-Object rep)){
        if($s.Count -ne 8){throw 'part count'}
        100*($s.Group | Measure-Object ticks -Sum).Sum/($s.Group | Measure-Object n -Sum).Sum
    })|Sort-Object
    [pscustomobject]@{id=$r.id;lane=$r.lane;median=$cost[1];spread=$cost[2]/$cost[0]}
}
$ratios=foreach($g in ($medians|Group-Object id)){
    $a,$b=$g.Group|Sort-Object lane
    [pscustomobject]@{id=$a.id;first=$a.median;second=$b.median;ratio=$b.median/$a.median
        spreadA=$a.spread;spreadB=$b.spread}
}
$ratios|Export-Csv "$Dir/identity-summary.csv" -NoTypeInformation
