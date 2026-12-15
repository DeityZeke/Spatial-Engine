param([string] $Directory = 'docs/evidence/sandbox.2')
$ErrorActionPreference = 'Stop'
$out = (Resolve-Path $Directory).Path
$all = [Collections.Generic.List[object]]::new()
$slow = [Collections.Generic.List[object]]::new()

function Get-Worker($file) {
    if ($file.EndsWith('.gz')) {
        $stream = [IO.File]::OpenRead($file)
        $reader = [IO.StreamReader]::new([IO.Compression.GZipStream]::new($stream, [IO.Compression.CompressionMode]::Decompress))
        try { $reader.ReadToEnd() | ConvertFrom-Json } finally { $reader.Dispose() }
    } else { Get-Content -LiteralPath $file -Raw -Encoding utf8 | ConvertFrom-Json }
}
function Save-Series($worker, $phase, [double[]]$us, $bytes = $null) {
    if (!$us.Count) { return }
    [Array]::Sort($us)
    $n = $us.Count
    $sum = 0.0
    foreach ($value in $us) { $sum += $value }
    $all.Add([pscustomobject]@{
        Worker=$worker; Phase=$phase; Count=$n; MeanUs=$sum/$n
        MedianUs=$us[[math]::Ceiling(.50*$n)-1]; P95Us=$us[[math]::Ceiling(.95*$n)-1]
        P99Us=$us[[math]::Ceiling(.99*$n)-1]; MaxUs=$us[-1]; Allocated=$bytes
    })
}
function Add-Slow($phase, $start, $duration, $threshold) {
    if ($duration -lt $threshold) { return }
    $overlap = 0.0
    foreach ($pause in $r.Pauses.Events) {
        $lo = [math]::Max([double]$start, $pause.StartMs)
        $hi = [math]::Min([double]($start+$duration), ($pause.StartMs+$pause.DurationMs))
        $overlap += [math]::Max(0.0, $hi-$lo)
    }
    $slow.Add([pscustomobject]@{Phase=$phase; StartMs=$start; DurationMs=$duration; GcOverlapMs=$overlap})
}
function Get-Median($data) {
    [double[]]$v = $data
    [Array]::Sort($v)
    $v[[math]::Ceiling(.50*$v.Count)-1]
}

$workers = Get-ChildItem "$out/workers" -File | Where-Object Name -Match '\.json(\.gz)?$'
$rows = foreach ($f in $workers | Where-Object Name -NotLike 'host-*') {
    $name = $f.Name.Split('.')[0]
    $r = Get-Worker $f.FullName
    $x = $r.result
    foreach ($phase in 'Advance','Publish','Changed','Unchanged','Mutation','Rebind','Sample','Integration','Historical','PostEdit','Other') {
        Save-Series $name $phase $x.$phase.Microseconds $x.$phase.Allocated
    }
    Save-Series $name 'Cycle' $x.MeasuredUs $x.runtime.allocated
    Save-Series $name 'WarmCycle' $x.WarmUs
    Save-Series $name 'Acquire4096' $x.Acquire4096Us (($x.Acquire4096Bytes | Measure-Object -Sum).Sum)
    $d = $x.diagnostics
    $cast = if ($d) { (Get-Median $d.CastReplayUs)/60 } else { 0 }
    $sample = Get-Median $x.Sample.Microseconds
    [pscustomobject]@{
        Worker=$name; Mode=$r.Mode; Trace=$r.Trace; Repeat=$r.Repeat; Positions=$x.Samples; PeakSources=$x._peakSources
        SetupUs=$r.setup.Us; SetupBytes=$r.setup.Bytes; FirstUs=$x.coldUs; FirstBytes=$x.coldBytes
        SampleUs=$sample; SampleBytes=$x.Sample.Allocated; AcquireNs=(Get-Median $x.Acquire4096Us)*1000/4096
        AdvanceBytes=$x.Advance.Allocated; PublishBytes=$x.Publish.Allocated; Changed=$x.Changed.Microseconds.Count; Unchanged=$x.Unchanged.Microseconds.Count
        TickUs=$x.runtime.elapsedUs/840; CpuMs=$x.runtime.cpuMs; Allocated=$x.runtime.allocated
        Gen0=$x.runtime.Gen0; Gen1=$x.runtime.Gen1; Gen2=$x.runtime.Gen2; PauseMs=$x.runtime.PauseMs
        FlowPayload=$x.DuringActivity.Flow.PayloadBytes; Queries=[int]$d.Calls; Distinct=$d.Unique; Cells=$d.Cells; Directions=$d.Directions
        Hits=$d.Hits; Misses=$d.Misses; Unresolved=[int]$d.Unresolved; UniqueBarriers=$d.UniqueBarriers
        Roots=$d.RootProbes; Nodes=$d.NodeVisits; Steps=$d.FineSteps; CastUs=$cast; CastToSample=$cast/$sample
    }
}
$rows | Export-Csv "$out/console.csv" -NoTypeInformation
$hosts = foreach ($f in $workers | Where-Object Name -Like 'host-*') {
    $r = Get-Worker $f.FullName
    $name = $f.Name.Split('.')[0]
    $s = $r.Summary.Start
    $e = $r.Summary.SteadyEnd
    $frames = $r.Frames.Where({$_.Stage -ne 'retirement'})
    $services = $r.Services.Where({$_.Stage -ne 'retirement'})
    $batch = $r.Batches
    $advance = $services.Where({$_.Update})
    $publish = $services.Where({!$_.Update})
    foreach ($phase in 'ConsumerMs','SampleMs','IntegrationMs','PresentationMs') {
        Save-Series $name $phase @($batch.$phase | ForEach-Object { $_*1000 })
    }
    foreach ($phase in 'FrameMs','ScriptMs') {
        Save-Series $name $phase @($frames.$phase | ForEach-Object { $_*1000 })
    }
    Save-Series $name 'Advance' @($advance.Milliseconds | ForEach-Object { $_*1000 })
    Save-Series $name 'Publish' @($publish.Milliseconds | ForEach-Object { $_*1000 })
    foreach ($phase in 'MutationMs','WindBindingMs','UntilPostDrawMs') {
        Save-Series $name $phase @($r.Edits.$phase | ForEach-Object { $_*1000 })
    }
    if ($r.Settings.PauseTrace) {
        foreach ($b in $batch) {
            Add-Slow 'Consumer' $b.StartMs $b.ConsumerMs 2
            if ($b.SampleMs -ge 2) { Write-Warning 'Amber exceeded threshold. Only the enclosing consumer has an absolute start.' }
        }
        foreach ($w in $services) {
            $phase = if ($w.Update) { 'Advance' } else { 'Publish' }
            Add-Slow $phase ($w.AtMs-$w.Milliseconds) $w.Milliseconds 2
        }
        foreach ($frame in $frames) { Add-Slow 'Frame' ($frame.ElapsedMs-$frame.FrameMs) $frame.FrameMs 20 }
    }
    $delta = $e.ElapsedMs/1000
    $n = $delta*60
    [pscustomobject]@{
        Worker=$name; Seconds=$delta; Frames=$frames.Count; FrameMiss=$r.Summary.DeadlineMisses; ScriptMiss=$r.Summary.ScriptOverruns
        Batches=$batch.Count; Updates=$advance.Count; Publishes=$publish.Count; Changed=$publish.Where({$_.Changed}).Count
        WindRays=$e.WindRays-$s.WindRays; FlowRays=$batch[-1].TotalTracerRays-$r.InitialTracerQueries; Unresolved=$batch[-1].Unresolved
        SampleTickUs=($batch.SampleMs | Measure-Object -Sum).Sum*1000/$n
        ConsumerTickUs=($batch.ConsumerMs | Measure-Object -Sum).Sum*1000/$n
        WriterTickUs=($services.Milliseconds | Measure-Object -Sum).Sum*1000/$n
        ScriptTickUs=($frames.ScriptMs | Measure-Object -Sum).Sum*1000/$n
        CpuMs=$e.ProcessCpuMs-$s.ProcessCpuMs; Allocated=$e.Allocated-$s.Allocated; BytesSec=($e.Allocated-$s.Allocated)/$delta
        Gen0=$e.Gen0-$s.Gen0; Gen1=$e.Gen1-$s.Gen1; Gen2=$e.Gen2-$s.Gen2; PauseMs=$e.TotalPauseMs-$s.TotalPauseMs
    }
}
if ($hosts) { $hosts | Export-Csv "$out/host.csv" -NoTypeInformation }
if ($slow.Count) { $slow | Export-Csv "$out/slow.csv" -NoTypeInformation }
else { 'Phase,StartMs,DurationMs,GcOverlapMs' | Set-Content "$out/slow.csv" -Encoding ascii }
$all | Export-Csv "$out/timing.csv" -NoTypeInformation
