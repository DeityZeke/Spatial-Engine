param([string]$Evidence='artifacts/ef0/replay')
$ErrorActionPreference='Stop'
[Threading.Thread]::CurrentThread.CurrentCulture=[Globalization.CultureInfo]::InvariantCulture
$workers='default0','default1','default2','pinned0','pinned1','pinned2'
$rows=foreach ($tag in $workers) {
    $total=Import-Csv "$Evidence/raw/$tag-complete.csv" | Sort-Object mode
    $steps=Import-Csv "$Evidence/raw/$tag-trajectory.csv"
    foreach ($id in 0..3) {
        $slice=@($steps | Where-Object mode -eq $id)
        if($slice.Count -ne 1200){throw 'Incomplete trajectory'}
        $t=@($slice.us | ForEach-Object {[double]$_} | Sort-Object)
        $air=@($slice.movementUs | ForEach-Object {[double]$_} | Sort-Object)
        if ($total[$id].mode -ne $id -or [double]$total[$id].us -lt ($t | Measure-Object -Sum).Sum - 130) {
            throw 'Mode or timer mismatch'
        }
        [pscustomobject]@{
            Worker=$tag; Mode=('thermal','shared','duplicate','rise')[$id]
            FirstUs=$slice[0].us; MedianUs=($t[599]+$t[600])/2; P95Us=$t[1139]
            AirMedianUs=($air[599]+$air[600])/2; AirP95Us=$air[1139]
            CompleteMs=[double]$total[$id].us/1000; CpuMs=$total[$id].processCpuMs
            StepAllocatedB=$total[$id].allocatedB
        }
    }
}
$rows | Export-Csv -NoTypeInformation -Encoding ascii "$Evidence/steps.csv"
$names=@((Import-Csv "$Evidence/raw/default0-cost.csv").case)
$matrix=foreach ($name in $names) { [pscustomobject]@{ Case=$name } }
foreach ($tag in $workers) {
    $file=Import-Csv "$Evidence/raw/$tag-cost.csv"
    if ($file.Count -ne $matrix.Count) {throw 'Incomplete cost table'}
    $byName=@{}
    foreach ($row in $file) {$byName[$row.case]=$row}
    foreach ($entry in $matrix) {
        if (!$byName.ContainsKey($entry.Case)) {throw "Missing $($entry.Case)"}
        $entry | Add-Member -NotePropertyName $tag -NotePropertyValue $byName[$entry.Case].medianUs
    }
}
$matrix | Export-Csv -NoTypeInformation -Encoding ascii "$Evidence/medians-us.csv"
$room=Import-Csv "$Evidence/reference/room.csv"
$tracer=Import-Csv "$Evidence/reference/tracer.csv"
$errors=foreach ($field in 'up','right','down','left','vertical','peakSpeed','top2','topHalf','farUpper','farLower','meanX','meanY') {
    if ($field -in $room[0].PSObject.Properties.Name) {
        $slow=$room | Where-Object hz -eq 10
        $fine=$room | Where-Object hz -eq 20
    } else {
        $slow=$tracer | Where-Object mode -eq shared10
        $fine=$tracer | Where-Object mode -eq shared20
    }
    if ($slow.Count -ne 120 -or $fine.Count -ne 120) {throw 'Incomplete sensitivity rows'}
    $peak=$err=0.0
    foreach ($i in 0..119) {
        if ([int]$slow[$i].second -ne $i+1 -or [int]$fine[$i].second -ne $i+1) {throw 'Time mismatch'}
        $peak=[math]::Max($peak,[math]::Abs([double]$fine[$i].$field))
        $err=[math]::Max($err,[math]::Abs([double]$slow[$i].$field-[double]$fine[$i].$field))
    }
    [pscustomobject]@{Field=$field;Peak20=$peak;MaxDifference=$err;Relative=$err/$peak;WithinScreen=($err -le .1*$peak)}
}
$errors | Export-Csv -NoTypeInformation -Encoding ascii "$Evidence/sensitivity.csv"
$source=Get-Content -Raw -Encoding UTF8 "$PSScriptRoot/Visual.html"
foreach($name in 'tracer','section','windMap','loop'){
    $data=(Get-Content -Encoding UTF8 "$Evidence/reference/$name.csv") -join "`n"
    $source=$source.Replace("@$name@", $data)
}
[IO.File]::WriteAllText((Join-Path (Resolve-Path $Evidence) 'visual.html'),$source)
