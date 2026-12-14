param([string]$Directory = "artifacts/sandbox.1b", [switch]$HeadlessOnly)
$ErrorActionPreference = "Stop"
$out = (Resolve-Path $Directory).Path
$workers = "$out/workers"
function Read-Worker($path) {
    if ($path.EndsWith(".gz")) {
        $file = [IO.File]::OpenRead($path)
        try {
            $stream = [IO.Compression.GZipStream]::new($file,[IO.Compression.CompressionMode]::Decompress)
            $reader = [IO.StreamReader]::new($stream)
            try { $reader.ReadToEnd() | ConvertFrom-Json } finally { $reader.Dispose() }
        } finally { $file.Dispose() }
    } else { Get-Content $path -Raw -Encoding UTF8 | ConvertFrom-Json }
}
function Get-Middle($values) {
    $sort = @($values | Sort-Object)
    $sort[[int][math]::Floor($sort.Count/2)]
}
$all = @(Get-ChildItem $workers | Where-Object Name -Match '^[ABC]-.*\.json(\.gz)?$' |
    ForEach-Object { Read-Worker $_.FullName })
if ($all.Count -ne 84) { throw "Expected 84 workers" }
$results = foreach ($cell in ($all | Group-Object Job,Level,Backend)) {
    $group = @($cell.Group | Sort-Object Repeat)
    $r = $group[0]
    if ($group.Count -ne 3) { throw "Incomplete worker cell" }
    foreach ($op in $r.Results) {
        $samples = @($group.Results | Where-Object Name -eq $op.Name)
        $us = @($samples | ForEach-Object { $_.Us/$_.Count })
        $med = Get-Middle $us
        [pscustomobject]@{ Job=$r.Job; Level=$r.Level; Profile=$r.Backend; Operation=$op.Name; Count=$op.Count
            Us=$med; Lo=($us | Measure-Object -Minimum).Minimum; Hi=($us | Measure-Object -Maximum).Maximum
            Worker1=$us[0]; Worker2=$us[1]; Worker3=$us[2]; Throughput=1e6/$med
            AllocatedBytes=(Get-Middle $samples.Bytes)/$op.Count }
    }
}
$results | Export-Csv "$out/operations.csv" -NoTypeInformation
$memory = foreach ($r in $all) {
    $d = $r.Details
    $n = $r.Population/4
    [pscustomobject]@{ Job=$r.Job; Level=$r.Level; Profile=$r.Backend; Repeat=$r.Repeat
        Occupied=$r.Occupied; Roots=$r.Roots16; Full=$r.Full; Mixed=$r.Mixed; BuildMs=$r.BuildMs; BuildBytes=$r.BuildBytes
        LiveDelta=$r.LiveDelta; Initial=$r.Storage.RawBytes; Directory=$r.Storage.DirectoryBytes
        Current=$d.current.Backing.RawBytes; Eight=$d.eight.Backing.RawBytes; Released=$d.released.Backing.RawBytes
        CurrentLive=$d.current.Live; HeldLive=$d.eight.Live; ReleasedLive=$d.released.Live
        PublishedUs=if ($n) {(Get-Middle $d.current.PublishUs)/$n};
        HeldPublishUs=if ($r.History) {(Get-Middle $d.eight.PublishUs)/$n} }
}
$memory | Export-Csv "$out/backing.csv" -NoTypeInformation
$comparisons = foreach ($r in $results) {
    $compare = @()
    if ($r.Profile -ne 'compact') { $compare += 'compact' }
    if ($r.Profile -like '*-t0') { $compare += $r.Profile.Replace('t0','t2') }
    if ($r.Job -eq 'A' -and $r.Level -eq 1000) { $compare += 'extent' }
    if ($r.Job -eq 'C' -and $r.Level -eq 8192 -and $r.Profile -notlike 'w*') { $compare += 'population' }
    foreach ($base in $compare) {
        $level = switch($base) { extent {1} population {64} default {$r.Level} }
        $profile = if ($base -in 'extent','population') { $r.Profile } else { $base }
        $b = $results.Where({$_.Profile -eq $profile -and $_.Level -eq $level -and $_.Operation -eq $r.Operation -and $_.Job -eq $r.Job})[0]
        if (!$b) { continue }
        $delta = $r.Us-$b.Us
        $range = [math]::Max(($r.Hi-$r.Lo),($b.Hi-$b.Lo))
        $sign = [math]::Sign($delta)
        $paired = @(1..3 | Where-Object { $key = "Worker$_"; [math]::Sign($r.$key-$b.$key) -eq $sign }).Count
        $clear = [math]::Abs($delta) -gt $range -and [math]::Abs($delta)*[math]::Min($r.Count,$b.Count) -gt 1 -and
            [math]::Abs($delta) -gt .1*$b.Us -and $paired -eq 3
        [pscustomobject]@{ Job=$r.Job; Level=$r.Level; Profile=$r.Profile; Operation=$r.Operation; Against=$base
            Us=$r.Us; BaseUs=$b.Us; DeltaUs=$delta; Ratio=$r.Us/$b.Us; Percent=100*$delta/$b.Us; Range=$range; SameSign=$paired; Clear=$clear }
    }
}
$comparisons | Export-Csv "$out/comparisons.csv" -NoTypeInformation
if ($HeadlessOnly) { return }
$names = @('original','terrain-compact','terrain-mutable','terrain-published','integrated','timer1','diagnostic')
& "$PSScriptRoot/Report-Sandbox1A.ps1" -Directory $workers -Names $names
$rows = foreach ($name in $names) {
    $file = "$workers/$name.json"
    if (Test-Path "$file.gz") { $file += '.gz' }
    $r = Read-Worker $file
    $ticks = $r.TickFrequency/1000
    $first = [pscustomobject]@{ Stage='initial'; AtMs=0; Work=$r.InitialMesh }
    foreach ($step in @($first)+$r.Refreshes) {
        $w = $step.Work
        [pscustomobject]@{ Name=$name; Stage=$step.Stage; AtMs=$step.AtMs; Faces=$w.ExtractedFaces; Prepared=$w.Prepared
            Total=($w.Finished-$w.Started)/$ticks; Discovery=$w.DiscoveryTicks/$ticks; Reconcile=$w.ReconcileTicks/$ticks
            Read=$w.OccupancyTicks/$ticks; Face=$w.SurfaceTicks/$ticks; Build=$w.BuildTicks/$ticks
            Submit=$w.SubmitTicks/$ticks; Retire=$w.RetirementTicks/$ticks
            Classify=if ($null -ne $w.ClassificationTicks) { $w.ClassificationTicks/$ticks };
            ExtractAndHalo=if ($null -ne $w.ClassificationTicks) { ($w.OccupancyTicks-$w.ClassificationTicks)/$ticks } }
    }
}
$rows | Export-Csv "$out/refresh.csv" -NoTypeInformation
& "$PSScriptRoot/Plot-Sandbox1B.ps1" -Directory $out
