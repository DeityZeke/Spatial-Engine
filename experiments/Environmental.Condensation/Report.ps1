param([string]$Root='artifacts/ef2h/replay')
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
[System.Threading.Thread]::CurrentThread.CurrentCulture=[cultureinfo]::InvariantCulture
$stats=@{}
foreach($id in 'default0','default1','default2','pinned'){
    $data=Import-Csv "$Root/$id/runtime.csv" | Where-Object {[int]$_.repeat -ge 0}
    foreach($g in ($data | Group-Object caseName)){
        if($g.Count -ne 3){throw $g.Name}
        $v=@($g.Group|ForEach-Object {[double]$_.ns}|Sort-Object)
        $b=@($g.Group|ForEach-Object {[double]$_.allocatedB}|Sort-Object)
        $stats["$id.$($g.Name)"]=@($v[1],$b[1])
    }
}
$cases=$data.caseName|Sort-Object -Unique
$summary=foreach($name in $cases){
    $v=@('default0','default1','default2'|ForEach-Object {$stats["$_.$name"][0]})
    $b=@('default0','default1','default2'|ForEach-Object {$stats["$_.$name"][1]})
    $sorted=@($v|Sort-Object)
    [pscustomobject]@{
        caseName=$name
        ns0=$v[0]
        ns1=$v[1]
        ns2=$v[2]
        medianNs=$sorted[1]
        spreadPct=100*($sorted[2]/$sorted[0]-1)
        pinnedNs=$stats["pinned.$name"][0]
        allocatedB=($b|Sort-Object)[1]
    }
}
$summary|Export-Csv "$Root/timing.csv" -NoTypeInformation -Encoding ascii

# Ship a local file with only the chart series embedded. Keep all raw rows in CSV.
$template=Get-Content "$PSScriptRoot/Compare.html" -Raw -Encoding utf8
$pipe=Get-Content "$Root/outlets.csv" | Where-Object {$_ -match ',(Forward|Cycles|Return),'} |
    ForEach-Object {($_.Split(',')[0..5]) -join ','}
$room=Get-Content "$Root/trace.csv" | Select-Object -Skip 1 |
    ForEach-Object {($_.Split(',')[0,1,2,3,5,6,7,8,9,10]) -join ','}
$template=$template.Replace('@PIPE@',($pipe -join "`n")).Replace('@ROOM@',($room -join "`n"))
Set-Content "$Root/visual.html" $template.TrimEnd() -Encoding utf8
