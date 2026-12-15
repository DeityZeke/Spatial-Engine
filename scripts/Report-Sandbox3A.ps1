param([string]$Directory='docs/evidence/sandbox.3a')
$ErrorActionPreference='Stop'
$out=(Resolve-Path $Directory).Path
function Get-Middle([double[]] $values) {
    [Array]::Sort($values)
    return $values[[math]::Floor($values.Count/2)]
}
function Get-Sum($values) { [double]($values | Measure-Object -Sum).Sum }
$details=[Collections.Generic.List[object]]::new()
$operations=[Collections.Generic.List[object]]::new()
$rows=foreach ($file in Get-ChildItem "$out/workers/*.json") {
    $r=Get-Content $file.FullName -Raw -Encoding utf8|ConvertFrom-Json
    $p=$r.pipeline
    $d=$r.diagnostic
    $scale=1e6/$r.Frequency
    $name=$file.BaseName
    $index=0
    $costs=foreach ($w in $p.windows) {
        $wall=[double]$w.TotalUs
        $advance=$w.AdvanceTicks*$scale
        $publish=$w.PublishTicks*$scale
        $observation=$w.ReadTicks*$scale
        $current=[pscustomobject]@{
            Worker=$name; Window=++$index; ElapsedUs=$wall; PerSecondUs=$wall/($w.Advances*2)
            TickUs=$wall/($w.Advances*6); AdvanceUs=$advance/$w.Advances; StepUs=$advance/$w.Substeps
            PublishUs=$publish/$w.Publications; ObserveUs=$observation/$w.Advances
            AdvanceFraction=$advance/$wall; PublishFraction=$publish/$wall; ObserveFraction=$observation/$wall
        }
        $details.Add($current)
        $current
    }
    foreach ($op in 'Acquire','Point','Batch','Average','Slice','Registration','RegisterRemove','Move','UniformConstruction','InitializedConstruction') {
        $m=$d.$op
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
        ColdUs=$r.setup.Us; ColdBytes=$r.setup.Bytes; Seconds=$p.SimulationSeconds; Substeps=$p.Substeps
        MedianUsSec=Get-Middle $costs.PerSecondUs; MedianTickUs=Get-Middle $costs.TickUs
        AdvanceUs=Get-Middle $costs.AdvanceUs; StepUs=Get-Middle $costs.StepUs
        PublishUs=Get-Middle $costs.PublishUs; ObserveUs=Get-Middle $costs.ObserveUs
        AdvanceFraction=Get-Middle $costs.AdvanceFraction; PublishFraction=Get-Middle $costs.PublishFraction
        ExchangeUs=$d.ExchangeTicks*$scale/$d.Substeps; SourceUs=$d.SourceTicks*$scale/$d.Substeps
        Changed=$d.changed; Cells=$r.grid.Count; ChangedPercent=$d.changed*100.0/$r.grid.Count
        BufferBytes=$r.ownership.BufferBytes; LiveBytes=$r.ownership.CurrentDelta; HeldExtra=$r.ownership.TwoExtraDelta
        AdvanceBytes=Get-Sum $p.windows.AdvanceBytes; PublishBytes=Get-Sum $p.windows.PublishBytes
        ObserveBytes=Get-Sum $p.windows.ReadBytes; TotalBytes=Get-Sum $p.windows.Allocated
        Publications=$p.Publications; CpuMs=$p.runtime.cpuMs; ElapsedMs=$p.runtime.elapsedMs
        MeanUsSec=1000.0*$p.runtime.elapsedMs/$p.SimulationSeconds
        Gen0=$p.runtime.Gen0; Gen1=$p.runtime.Gen1; Gen2=$p.runtime.Gen2; PauseMs=$p.runtime.PauseMs
        AbsErrorJ=$p.balance.AbsoluteErrorJ; ResidualJ=$p.balance.ResidualJ
    }
}
if ($rows.Count -ne 30) { throw 'Missing workers' }
$rows | Export-Csv "$out/summary.csv" -NoTypeInformation
$details | Export-Csv "$out/windows.csv" -NoTypeInformation
$operations | Export-Csv "$out/operations.csv" -NoTypeInformation
