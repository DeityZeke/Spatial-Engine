param([string]$Directory='docs/evidence/sandbox.3c')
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
$rows=foreach ($file in Get-ChildItem "$out/workers/*.json") {
    $r=Get-Content $file.FullName -Raw -Encoding utf8|ConvertFrom-Json
    $p=$r.pipeline
    $d=$r.diagnostic
    $scale=1e6/$r.Frequency
    $name=$file.BaseName
    if ($r.Revision -ne $meta.Revision -or $r.Plan -ne $meta.Plan -or $p.windows.Count -ne 7 -or
        $p.Seconds -ne 336 -or $p.published -ne 84 -or $p.balance.AbsoluteErrorJ -gt (1e-5+1e-10*$p.balance.ExpectedJ)) { throw $file }
    $index=0
    $costs=foreach ($w in $p.windows) {
        $us=$w.TotalTicks*$scale
        $current=[pscustomobject]@{
            Worker=$name; Window=++$index; ElapsedUs=$us; PerSecondUs=$us/48; TickUs=$us/144
            AdvanceUs=$w.AdvanceTicks*$scale/24; StepUs=$w.AdvanceTicks*$scale/$w.Substeps
            PublishUs=$w.PublishTicks*$scale/12; ObserveUs=$w.ReadTicks*$scale/24
            BindUs=$w.BindTicks*$scale/[math]::Max(1,[int]$w.Edits)
            EditUs=$w.EditTicks*$scale/[math]::Max(1,[int]$w.Edits)
            BindFraction=$w.BindTicks/$w.TotalTicks; AdvanceFraction=$w.AdvanceTicks/$w.TotalTicks
            Queries=$w.Queries; Regions=$w.Classifications; StabilityParents=$w.StabilityParents; Records=$w.Records
            Fallbacks=$w.Fallbacks; Slow=$w.Slow; SlowWithPause=$w.SlowWithPause; MaxMs=$w.MaxMs
        }
        $details.Add($current)
        $current
    }
    foreach ($op in 'Acquire','Point','Batch','Average','same','full','rebuild') {
        $m=if ($op -in 'same','full','rebuild') {$d.map.$op} else {$d.$op}
        if (!$m) {continue}
        $operations.Add([pscustomobject]@{
            Worker=$name; Operation=$op; Count=$m.count; MedianNs=(Get-Middle $m.us)*1000/$m.count
            MinNs=([double]($m.us|Measure-Object -Minimum).Minimum)*1000/$m.count
            MaxNs=([double]($m.us|Measure-Object -Maximum).Maximum)*1000/$m.count
            MedianBytes=(Get-Middle $m.bytes)/$m.count
        })
    }
    $local=$d.map.bindings | Select-Object -Skip 2
    $stats=if ($d.map) { $d.map.bindings[0].LastWork }
    $rt=$p.runtime
    [pscustomobject]@{
        Worker=$name; Case=$name.Substring(0,$name.Length-2); Trace=$r.Trace; Mode=$r.Mode; Repeat=$r.Repeat
        WarmCycles=$p.warm.Count; WarmUs=(Get-Sum $p.warm)*$scale; ColdUs=$r.setup.Ticks*$scale; ColdBytes=$r.setup.Allocated
        InitialMapUs=$r.setup.Initial.MappingTicks*$scale; InitialFaceUs=$r.setup.Initial.FaceTicks*$scale
        InitialLimitUs=$r.setup.Initial.StabilityTicks*$scale; InitialPoints=$r.setup.InitialFinePointReads
        Leaves=$p.leaves; Patches=$p.blocks; Faces=$p.faces; Seam=$p.SeamSubfaces; Dt=$p.Dt; Steps=$p.steps; Limit=$p.StableSeconds
        MedianUsSec=Get-Middle $costs.PerSecondUs; MedianTickUs=Get-Middle $costs.TickUs
        AdvanceUs=Get-Middle $costs.AdvanceUs; StepUs=Get-Middle $costs.StepUs
        PublishUs=Get-Middle $costs.PublishUs; ObserveUs=Get-Middle $costs.ObserveUs
        BindUs=Get-Middle $costs.BindUs; EditUs=Get-Middle $costs.EditUs; BindFraction=Get-Middle $costs.BindFraction
        AdvanceFraction=Get-Middle $costs.AdvanceFraction
        ExchangeUs=$d.ExchangeTicks*$scale/$d.steps; SourceUs=$d.SourceTicks*$scale/$d.steps
        LocalUs=$(if ($local) { (Get-Middle $local.Ticks)*$scale })
        LocalBytes=$(if ($local) { Get-Middle $local.Allocated })
        LocalRegions=$stats.Classifications; LocalPoints=$stats.Points; Records=$stats.FaceRecords
        LimitLeaves=$stats.StabilityLeaves; LimitParents=$stats.StabilityParents; FallbackRegions=$d.map.FullWork.Classifications
        Live=$r.ownership.Live; Extra=$r.ownership.Extra; Recovery=$r.ownership.Recovery; Payload=$p.SnapshotPayload
        PublicationBytes=(Get-Sum $p.windows.PublishBytes)/84; AdvanceBytes=Get-Sum $p.windows.AdvanceBytes
        BindBytes=Get-Sum $p.windows.BindBytes; ReadBytes=Get-Sum $p.windows.ReadBytes; TotalBytes=Get-Sum $p.windows.TotalBytes
        CpuMs=$rt.cpuMs; ElapsedMs=$rt.elapsedMs; Gen0=$rt.Gen0; Gen1=$rt.Gen1; Gen2=$rt.Gen2; PauseMs=$rt.PauseMs
        Loh=$rt.after.Loh; Slow=Get-Sum $p.windows.Slow; WithPause=Get-Sum $p.windows.SlowWithPause
        MaxMs=($p.windows.MaxMs|Measure-Object -Maximum).Maximum
        SplitUs=$r.Recovery.splitTicks*$scale/128; MergeUs=$r.Recovery.mergeTicks*$scale/128
        SplitBytes=$r.Recovery.splitBytes/128; MergeBytes=$r.Recovery.mergeBytes/128; CycleDelta=$r.Recovery.RecoveredDelta
        Residual=$p.balance.ResidualJ
    }
}
if ($rows.Count -ne 33 -or ($rows|Group-Object Case|Where-Object Count -ne 3)) {throw 'Missing workers'}
$rows | Export-Csv "$out/summary.csv" -NoTypeInformation
$details | Export-Csv "$out/windows.csv" -NoTypeInformation
$operations | Export-Csv "$out/operations.csv" -NoTypeInformation
$comparison=foreach ($trace in 'wall','source','physical') {
    $fine=$rows|Where-Object {$_.Trace -eq $trace -and $_.Mode -eq 'fine'}
    $patch=$rows|Where-Object {$_.Trace -eq $trace -and $_.Mode -eq 'patch'}
    $f=$fine.MedianUsSec|Measure-Object -Minimum -Maximum
    $p=$patch.MedianUsSec|Measure-Object -Minimum -Maximum
    $l=$fine.Live|Measure-Object -Minimum -Maximum
    $m=$patch.Live|Measure-Object -Minimum -Maximum
    [pscustomobject]@{ Trace=$trace; MinSpeed=$f.Minimum/$p.Maximum; MaxSpeed=$f.Maximum/$p.Minimum
        MinMemoryReduction=1-$m.Maximum/$l.Minimum; MaxMemoryReduction=1-$m.Minimum/$l.Maximum }
}
$comparison | Export-Csv "$out/comparison.csv" -NoTypeInformation
