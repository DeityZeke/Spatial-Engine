param([string]$Evidence='artifacts/ef1/replay')
$ErrorActionPreference='Stop'
[Threading.Thread]::CurrentThread.CurrentCulture=[Globalization.CultureInfo]::InvariantCulture
$root=(Resolve-Path $Evidence).Path
$costs=foreach($tag in 'default0','default1','default2','pinned0','pinned1','pinned2'){
    $rows=Import-Csv "$root/$tag/cost.csv"
    $base=[double]($rows|Where-Object mode -eq whole).elapsedMs
    foreach($r in $rows){
        [pscustomobject]@{worker=$tag;mode=$r.mode;ms=$r.elapsedMs;ratio=[double]$r.elapsedMs/$base;cpuMs=$r.cpuMs;medianUs=$r.medianUs;p95Us=$r.p95Us;fourEditsUs=$r.editsUs;createB=$r.createB;allocatedB=$r.stepB}
    }
}
$costs|Export-Csv -NoTypeInformation -Encoding ascii "$root/summary.csv"
$history=Import-Csv "$root/history.csv" | Where-Object mirror -eq False
$checks=Import-Csv "$root/checks.csv" | Where-Object mirror -eq False
$control=$history | Where-Object {$_.mode -eq 'whole' -and $_.hz -eq 10 -and $_.second -eq 70}
$sim=foreach($test in $checks){
    $s=$history | Where-Object {$_.mode -eq $test.mode -and $_.hz -eq $test.hz -and $_.second -eq 70}
    $early=$history | Where-Object {$_.mode -eq $test.mode -and $_.hz -eq $test.hz -and $_.second -eq 55}
    $signs=([double]$s.high -gt 0 -and [double]$s.low -lt 0 -and [double]$early.high -gt 0 -and [double]$early.low -lt 0 -and [double]$early.contrastA -gt 0 -and [double]$s.contrastA -gt 0)
    $volume=[double]$s.totalAB/[double]$control.totalAB-1
    $energy=[double]$s.totalNetHeat/[double]$control.totalNetHeat-1
    $inventory=[double]$s.massB/[double]$control.massB-1
    $arrival=[double]$test.firstReceiver-[double]$checks[0].firstReceiver
    $lower=[double]$test.firstLowB-[double]$checks[0].firstLowB
    $pass=$signs -and [math]::Abs($volume) -le .2 -and [math]::Abs($energy) -le .2 -and [math]::Abs($inventory) -le .2 -and [math]::Abs($arrival) -le 3 -and [math]::Abs($lower) -le 3
    [pscustomobject]@{mode=$s.mode;hz=$s.hz;signs=$signs;volumeRelative=$volume;energyRelative=$energy;massRelative=$inventory;arrivalError=$arrival;lowerError=$lower;coarseBehaviourScreen=$pass}
}
$sim|Export-Csv -NoTypeInformation -Encoding ascii "$root/closure.csv"
$html=Get-Content -Raw -Encoding UTF8 "$PSScriptRoot/View.html"
$curves=$history | Where-Object {$_.hz -eq 10 -and $_.mode -ne 'split'} | ForEach-Object {
    @($_.mode,$_.second,$_.width,$_.massB,$_.lowB,$_.AB,$_.BA,$_.contrastA) -join ','
}
$html=$html.Replace('@curves@',($curves -join "`n")).Replace('@sections@',((Get-Content "$root/section.csv" | Select-Object -Skip 1) -join "`n"))
[IO.File]::WriteAllText("$root/visual.html",$html)
