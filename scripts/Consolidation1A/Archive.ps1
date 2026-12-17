param([string]$Output='artifacts/audit1a/replay')
$ErrorActionPreference='Stop'
$dest=(New-Item -ItemType Directory -Force -Path $Output).FullName
$root='docs/evidence'
function Read-ArchivedData([string]$File) {
    (Get-Content "$root/$File.json" -Raw -Encoding UTF8|ConvertFrom-Json).data
}
function Get-Percentage([double]$Part,[double]$Total) {
    [math]::Round(100*$Part/$Total,3)
}
$owners=Import-Csv "$root/sandbox.1b-m/memory.csv"|Where-Object {$_.Fixture -eq 'r819200' -and $_.Round -eq 1}
$held=Import-Csv "$root/sandbox.1b-m/history.csv"|Where-Object {$_.Fixture -eq 'r819200' -and $_.Profile -eq 'compact' -and $_.Round -eq 1}
$natural=(Read-ArchivedData 'sandbox.6a-c/owner1').natural
$links=foreach($group in $natural){foreach($state in $group){if($state.lane -eq 3 -and $state.t -eq 1024){$state}}}
$edit=(Read-ArchivedData 'sandbox.6b/ventChecks').edits|Where-Object {$_.lane -eq 3 -and $_.law -eq 1 -and $_.point.X -eq -14}
$cost=Import-Csv "$root/sandbox.6d/costs.csv"
$hosts=Import-Csv "$root/sandbox.6d/hosts.csv"|Where-Object stage -eq scaling
$work=foreach($i in 1..3){
    $all=$cost|Where-Object {$_.worker -eq $i -and $_.key -eq 'SHW'}
    $slow=$cost|Where-Object {$_.worker -eq $i -and $_.key -eq 'slow'}
    $dupe=$cost|Where-Object {$_.worker -eq $i -and $_.key -eq 'duplicate'}
    $scale=$hosts|Where-Object worker -eq $i
    $one=[double]($scale|Where-Object key -eq absent).elapsed
    $idle=[double]($scale|Where-Object key -eq idle).elapsed
    $price=Read-ArchivedData "sandbox.6d/price$i"
    $trace=($price.trace|Where-Object key -eq SHW).detail
    [ordered]@{worker=$i;heat=$trace.thermal;endSmoke=$trace.Records;steps=$trace.Steps;airCalls=$trace.Samples;temperatureCalls=$trace.TemperatureReads
        interiorTicks=$trace.Ticks[3];exteriorTicks=$trace.ExteriorTicks;contactTicks=$trace.Ticks[0]
        singleRoomMs=$one;additionalIdleTotalMs=$idle;idleIncreasePct=Get-Percentage ($idle-$one) $one
        publishedBytes=[double]$all.bytes;reducedBytes=[double]$slow.bytes;trafficSavingPct=Get-Percentage ($all.bytes-$slow.bytes) $all.bytes
        timeSavingPct=Get-Percentage ($all.ms-$slow.ms) $all.ms;vsDuplicatePct=Get-Percentage ($dupe.ms-$slow.ms) $dupe.ms}
}
if($links.Links -ne 21636 -or $edit.contacts -ne 21816 -or $held.Extra -ne 11152824 -or $owners.Count -ne 3){throw 'Review historical selection'}
[ordered]@{
    sparse819200=$owners|Select-Object Profile,Tracked,Reader,Current,ConstructionBytes
    compactHistory=$held
    directoryPct=Get-Percentage $held.DirectoryExtra $held.Extra
    c3Continuous=$links
    sameShapePct=Get-Percentage $links.regular $links.Links
    opening=$edit
    combined=$work
} | ConvertTo-Json -Depth 8 | Set-Content "$dest/denominators.json" -Encoding UTF8
