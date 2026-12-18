param([string]$Source='docs/evidence/consolidation.2a',[string]$Dest='artifacts/report2a')
$ErrorActionPreference='Stop'
[System.Threading.Thread]::CurrentThread.CurrentCulture=[Globalization.CultureInfo]::InvariantCulture
# Public verification tools emit text only. Add derived sidecars for the historical
# reader, preserving their raw logs. These records contain no timing observations.
foreach($log in Get-ChildItem $Source -Recurse -Filter '*.log'){
    if($log.BaseName -notmatch '^(proof|client|concurrent)(\d+)$'){continue}
    $family=$Matches[1];$number=[int]$Matches[2]
    $entry=Import-Csv (Join-Path $log.DirectoryName 'launches.csv')|Where-Object worker -eq $log.BaseName
    if($entry.state -ne 'ok'){continue}
    $checks=@(Get-Content $log.FullName|Where-Object {$_ -like 'PASS *'})
    if(!$checks.Count){throw "Missing verification $log"}
    $lines=@(
        [ordered]@{kind='host';family=$family;worker=$number;Frequency=[Diagnostics.Stopwatch]::Frequency;derived=$true}|ConvertTo-Json -Compress
        [ordered]@{kind='verification';checks=$checks}|ConvertTo-Json -Compress
        '{"kind":"end"}'
    )
    $side=[IO.Path]::ChangeExtension($log.FullName,'.jsonl')
    if(Test-Path $side){
        if((Get-Content $side -Raw).Trim().Replace("`r`n","`n") -cne ($lines -join "`n")){throw "Stale sidecar $side"}
    }else{[IO.File]::WriteAllLines($side,[string[]]$lines,[Text.UTF8Encoding]::new($false))}
}
dotnet run -c Release --project "$PSScriptRoot/../Consolidation1BReport" -- $Source $Dest "$PSScriptRoot/Dashboard.html"
if($LASTEXITCODE){throw 'Aggregation failed'}
# Keep the 1B files unchanged. Apply extra 2A screens to paired worker medians.
foreach($log in Get-ChildItem $Source -Recurse -Filter '*.jsonl'){
    if($log.BaseName -match '^(sustained|play)\d+$' -and (Get-Content $log.FullName -First 1 |ConvertFrom-Json).Frequency -ne 10000000){throw 'Adjust dashboard clock conversion'}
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
function Compare-ChunkLane($a,$b){
    $before=$rows[$a]
    $after=$rows[$b]
    $ref=$summary[$a]
    $other=$summary[$b]
    if(!$before -or !$after -or $before.Count -ne 3 -or $after.Count -ne 3 -or !$ref.noise){return}
    $change=@(foreach($i in '1','2','3'){100*($after[$i]/$before[$i]-1)})|Sort-Object
    $noise=[Math]::Max([double]$ref.noise,[double]$other.noise)
    $limit=if($ref.op -in 'load','game','doorsMesh','initialMesh','populate','heatReplay','smoke512','shelter64'){1000.0}else{1.0}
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
        Compare-ChunkLane ($prefix+$r.control) ($prefix+$r.candidate)
    }

)
$report|Export-Csv "$Dest/screens.csv" -NoTypeInformation -Encoding utf8
if(Test-Path "$Source/Visual/headless.json"){
    if((Get-FileHash "$Source/visual/headless.json").Hash -ne (Get-FileHash "$Source/visual/rendered.json").Hash){throw 'Visual replay mismatch'}
}
if(Test-Path "$Source/controls/controls.json"){
    $actual=(Get-Content -Raw "$Source/controls/controls.json"|ConvertFrom-Json).data |ConvertTo-Json -Depth 40 -Compress
    $original=(Get-Content -Raw 'docs/evidence/sandbox.6c/controls.json'|ConvertFrom-Json).data |ConvertTo-Json -Depth 40 -Compress
    if($actual -cne $original){throw '6C controls mismatch'}
}
Write-Output "2A comparisons $($report.Count)"
