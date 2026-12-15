param([string]$Directory='docs/evidence/sandbox.3b')
$ErrorActionPreference='Stop'
$out=(Resolve-Path $Directory).Path
function Get-Middle([double[]] $values) {
    [Array]::Sort($values)
    return $values[[math]::Floor($values.Count/2)]
}
function Get-Sum($values) { [double]($values | Measure-Object -Sum).Sum }
$details=[Collections.Generic.List[object]]::new()
$operations=[Collections.Generic.List[object]]::new()
$meta=Get-Content "$out/environment.json" -Raw | ConvertFrom-Json
$matched=Get-Content "$out/probes/localized.json" -Raw | ConvertFrom-Json
$rows=foreach ($file in Get-ChildItem "$out/workers/*.json") {
    $r=Get-Content $file.FullName -Raw -Encoding utf8|ConvertFrom-Json
    $p=$r.pipeline
    $d=$r.diagnostic
    $scale=1e6/$r.Frequency
    if ($r.Revision -ne $meta.Revision -or $r.Plan -ne $meta.Plan -or $p.windows.Count -ne 7 -or
        $p.MinDt -ne $p.MaxDt -or $p.balance.AbsoluteErrorJ -gt (1e-5+1e-10*$p.balance.InjectedJ)) { throw $file }
    if ($r.Trace -eq 'static') {
        $reference=$matched | Where-Object h -eq $r.grid.CellMetres
        if ($d.FirstCycle.Mean -ne $reference.Mean -or $d.FirstCycle.Local -ne $reference.Local -or
            $p.MinDt -ne $reference.Dt) { throw "Unmatched physical reference $file" }
    }
    $name=$file.BaseName
    $index=0
    $costs=foreach ($w in $p.windows) {
        $wall=[double]$w.TotalUs
        $advance=$w.AdvanceTicks*$scale
        $publish=$w.PublishTicks*$scale
        $observation=$w.ReadTicks*$scale
        $current=[pscustomobject]@{
            Worker=$name; Window=++$index; BindUs=$w.BindTicks*$scale/[math]::Max(1,[int]$w.Edits)
            EditUs=$w.EditTicks*$scale/[math]::Max(1,[int]$w.Edits); BindFraction=$w.BindTicks*$scale/$wall; ElapsedUs=$wall; PerSecondUs=$wall/($w.Advances*2)
            TickUs=$wall/($w.Advances*6); AdvanceUs=$advance/$w.Advances; StepUs=$advance/$w.Substeps
            PublishUs=$publish/$w.Publications; ObserveUs=$observation/$w.Advances
            AdvanceFraction=$advance/$wall; PublishFraction=$publish/$wall; ObserveFraction=$observation/$wall
        }
        $details.Add($current)
        $current
    }
    foreach ($op in 'OccupancyAcquire','Acquire','Point','Average','HeldRead','same','creation') {
        $m=if ($op -in 'same','creation') {$d.map.$op} else {$d.$op}
        if (!$m) {continue}
        $operations.Add([pscustomobject]@{
            Worker=$name; Operation=$op; Count=$m.count; MedianNs=(Get-Middle $m.us)*1000/$m.count
            MinNs=([double]($m.us|Measure-Object -Minimum).Minimum)*1000/$m.count
            MaxNs=([double]($m.us|Measure-Object -Maximum).Maximum)*1000/$m.count
            MedianBytes=(Get-Middle $m.bytes)/$m.count
        })
    }
    [pscustomobject]@{
        Worker=$name; Width=$r.grid.CellMetres; Trace=$r.Trace; PublishEvery=$r.PublishEvery; Repeat=$r.Repeat
        WarmCycles=$p.WarmCycleUs.Count; WarmUs=Get-Sum $p.WarmCycleUs; LastWarmUs=$p.WarmCycleUs[-1]
        InitialAcquireUs=$r.setup.acquireTicks*$scale
        ColdUs=$r.setup.Us; ColdBytes=$r.setup.Bytes; Seconds=$p.SimulationSeconds; Substeps=$p.Substeps
        MedianUsSec=Get-Middle $costs.PerSecondUs; MedianTickUs=Get-Middle $costs.TickUs
        AdvanceUs=Get-Middle $costs.AdvanceUs; StepUs=Get-Middle $costs.StepUs
        PublishUs=Get-Middle $costs.PublishUs; ObserveUs=Get-Middle $costs.ObserveUs
        AdvanceFraction=Get-Middle $costs.AdvanceFraction; PublishFraction=Get-Middle $costs.PublishFraction
        ExchangeUs=$d.ExchangeTicks*$scale/$d.Substeps; SourceUs=$d.SourceTicks*$scale/$d.Substeps
        Cells=$r.grid.Count; Faces=$r.grid.Faces; Stable=$p.StableSeconds; Dt=$p.MinDt
        BindUs=Get-Middle $costs.BindUs; BindFraction=Get-Middle $costs.BindFraction; EditUs=Get-Middle $costs.EditUs
        BindBytes=Get-Sum $p.windows.BindBytes; AfterRelease=$r.ownership.AfterRelease
        MapUs=$d.map.initial.MappingTicks*$scale/6; CapacityUs=$d.map.initial.CapacityTicks*$scale/6
        ConductanceUs=$d.map.initial.ConductanceTicks*$scale/6; StabilityUs=$d.map.initial.StabilityTicks*$scale/6
        EditMapUs=$d.map.edits.MappingTicks*$scale/6; ChangedCells=$d.map.edits.ChangedCells/6; ChangedFaces=$d.map.edits.ChangedFaces/6
        Loh=$p.runtime.after.LohAfter; LohFree=$p.runtime.after.LohFree; MiBPerWallSecond=(Get-Sum $p.windows.Allocated)*1000/1MB/$p.runtime.elapsedMs
        BufferBytes=$r.ownership.BufferBytes; LiveBytes=$r.ownership.CurrentDelta; HeldExtra=$r.ownership.TwoExtraDelta
        AdvanceBytes=Get-Sum $p.windows.AdvanceBytes; PublishBytes=Get-Sum $p.windows.PublishBytes
        ObserveBytes=Get-Sum $p.windows.ReadBytes; TotalBytes=Get-Sum $p.windows.Allocated
        Publications=$p.Publications; CpuMs=$p.runtime.cpuMs; ElapsedMs=$p.runtime.elapsedMs
        MeanUsSec=1000.0*$p.runtime.elapsedMs/$p.SimulationSeconds
        Gen0=$p.runtime.Gen0; Gen1=$p.runtime.Gen1; Gen2=$p.runtime.Gen2; PauseMs=$p.runtime.PauseMs
        AbsErrorJ=$p.balance.AbsoluteErrorJ; ResidualJ=$p.balance.ResidualJ
    }
}
if ($rows.Count -ne 42) { throw 'Missing workers' }
$rows | Export-Csv "$out/summary.csv" -NoTypeInformation
$details | Export-Csv "$out/windows.csv" -NoTypeInformation
$operations | Export-Csv "$out/operations.csv" -NoTypeInformation
$replay=Get-Content "$out/thermal/paced.json" -Raw | ConvertFrom-Json
$f=$replay.Frames
if ($f.Count -ne 1200 -or $replay.Balance.AbsoluteErrorJ -gt 1e-5) { throw 'Incomplete paced replay' }
$intervals=$f.Ms|Sort-Object
$hostResults=[ordered]@{
    Revision=$meta.Revision; Plan=$meta.Plan; Frames=$f.Count; P99Ms=$intervals[1187]; MaxMs=$intervals[-1]
    WallMs=Get-Sum $f.Ms; PauseMs=Get-Sum $f.PauseMs; MaxPauseDeltaMs=($f.PauseMs|Measure-Object -Maximum).Maximum
    SlowFrames=@($f|Where-Object Ms -gt 25).Count
    SlowWithPause=@($f|Where-Object { $_.Ms -gt 25 -and $_.PauseMs -gt 0 }).Count
    LargePauseDeltas=@($f|Where-Object PauseMs -gt 2).Count
    PauseIntervals=@($f|Where-Object PauseMs -gt 0).Count
    Gen0=$f[-1].Gen0-$f[0].Gen0; Gen1=$f[-1].Gen1-$f[0].Gen1; Gen2=$f[-1].Gen2-$f[0].Gen2
    AllocatedDelta=$f[-1].TotalAllocated-$f[0].TotalAllocated; Publications=$f[-1].Publication-$f[0].Publication
}
[IO.File]::WriteAllText("$out/host.json",($hostResults | ConvertTo-Json))
