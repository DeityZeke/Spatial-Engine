param([string]$Directory='artifacts/sandbox.1b-m')
$ErrorActionPreference='Stop'
$out=(Resolve-Path $Directory).Path
function Get-Median($values) {
    $sorted=@($values|Sort-Object)
    $sorted[[math]::Floor($sorted.Count/2)]
}
function Save-Table($name,$rows) {
    $rows|Export-Csv "$out/$name.csv" -NoTypeInformation -Encoding UTF8
}
$edits=@(Get-ChildItem "$out/workers/edit-*.json"|ForEach-Object {Get-Content $_.FullName -Raw|ConvertFrom-Json})
if($edits.Count -ne 27){throw 'Missing timing evidence'}
$workers=foreach($job in $edits){
    $s=$job.Settings
    $r=$job.Results
    foreach($name in 'interior','seam','group'){
        $passes=@($r.Passes|Where-Object {$_.Operation -eq $name -and $_.Index -ge 0})
        $us=(Get-Median $passes.BatchUs)/$r.Operations
        $drift=((Get-Median $passes[4..6].BatchUs)-(Get-Median $passes[0..2].BatchUs))/$r.Operations/$us
        $w=$r.Work.$name
        [pscustomobject]@{Profile=$s.Profile; Sites=[int]$s.Input; Round=$s.Round; Edit=$name; Us=$us
            Allocated=(Get-Median $passes.Allocated)/$r.Operations; DriftPct=100*$drift; Unstable=[math]::Abs($drift) -gt .15
            Entries=$w.Entries; DirectoryBytes=$w.DirectoryBytes; PayloadBytes=$w.PayloadBytes; Batch=$r.Operations}
    }
}
Save-Table 'edit-workers' $workers
$times=foreach($cell in ($workers|Group-Object Profile,Sites,Edit)){
    $rows=@($cell.Group|Sort-Object Round)
    $r=$rows[0]
    $med=Get-Median $rows.Us
    $min=($rows.Us|Measure-Object -Minimum).Minimum
    $max=($rows.Us|Measure-Object -Maximum).Maximum
    [pscustomobject]@{Profile=$r.Profile; Sites=$r.Sites; Edit=$r.Edit; Us=$med
        W1=$rows[0].Us; W2=$rows[1].Us; W3=$rows[2].Us; Min=$min; Max=$max; RangePct=100*($max-$min)/$med
        Allocated=Get-Median $rows.Allocated; Entries=$r.Entries; DirectoryBytes=$r.DirectoryBytes; PayloadBytes=$r.PayloadBytes
        Unstable=@($rows|Where-Object Unstable).Count; Batch=$r.Batch}
}
Save-Table 'edits' $times
$compare=foreach($row in $times){
    $bases=@()
    if($row.Profile -eq 'mixed'){$bases+='legacy';$bases+='compact'}
    if($row.Sites -eq 8192){$bases+='64'}
    foreach($against in $bases){
        $profile=if($against -eq '64'){$row.Profile}else{$against}
        $n=if($against -eq '64'){64}else{$row.Sites}
        $b=$times.Where({$_.Sites -eq $n -and $_.Profile -eq $profile -and $_.Edit -eq $row.Edit})[0]
        $delta=$row.Us-$b.Us
        $same=@(1..3|Where-Object {$key="W$_";[math]::Sign($row.$key-$b.$key) -eq [math]::Sign($delta)}).Count
        $range=[math]::Max(($row.Max-$row.Min),($b.Max-$b.Min))
        $clear=[math]::Abs($delta) -gt .1*$b.Us -and [math]::Abs($delta) -gt $range -and
            [math]::Abs($delta)*$row.Batch -gt 1 -and $same -eq 3
        [pscustomobject]@{Profile=$row.Profile; Sites=$row.Sites; Edit=$row.Edit; Against=$against; DeltaUs=$delta
            Percent=100*$delta/$b.Us; RangeUs=$range; SameSign=$same; DeltaBytes=$row.Allocated-$b.Allocated
            Material=$clear; DriftWorkers=$row.Unstable+$b.Unstable; Clear=$clear -and !$row.Unstable -and !$b.Unstable}
    }
}
Save-Table 'edit-comparisons' $compare
$hash=foreach($worker in $edits|Where-Object {$_.Settings.Round -eq 1}){
    $s=$worker.Settings
    $r=$worker.Results
    $d=$r.Before
    $w=$r.Work
    [pscustomobject]@{Profile=$s.Profile;Sites=[int]$s.Input;Entries=$d.Entries;Nonempty=$d.Nonempty;Mean=$d.Mean
        Median=$d.Median;Max=$d.Maximum;Before=$d.DirectoryBytes;After=$r.After.DirectoryBytes
        LocalCopied=$w.interior.Entries;RemoteBuckets=$w.distributed.Buckets;RemoteCopied=$w.distributed.Entries
        RemoteDirectoryBytes=$w.distributed.DirectoryBytes;RemotePayloadBytes=$w.distributed.PayloadBytes
        RemoteAlloc=$r.StageAndPublishBytes.distributed}
}
Save-Table 'partitions' $hash

$jobs=@(Get-ChildItem "$out/workers/memory-*.json"|ForEach-Object {Get-Content $_.FullName -Raw|ConvertFrom-Json})
if($jobs.Count -ne 54){throw 'Missing memory evidence'}
$memory=foreach($job in $jobs){
    $s=$job.Settings
    $r=$job.Results
    $f=$r.Shape
    $a=$r.Storage
    $base=$r.Baseline.GC.LiveBytes
    $live=$r.Frozen.GC.LiveBytes-$base
    $residual=$r.Dropped.GC.LiveBytes-$base
    $current=if($r.Current){$r.Current.GC.LiveBytes-$base}
    $n=$f.Locations
    [pscustomobject]@{Fixture=$s.Input; Profile=$s.Profile; Round=$s.Round; Sites=$n; Cells=$f.Cells
        Density=$f.Cells/$n/4096; Bricks=$f.RepresentedBricks; CellsPerBrick=$f.Cells/$f.RepresentedBricks
        Tracked=$a.Tracked; Reader=$live; Gap=$live-$a.Tracked; Current=$current
        Writer=if($r.Current){$current-$live};
        StagingSlots=$r.StagingSlots; StagingBytes=if($r.Current){$r.StagingSlots*44};
        ConstructionBytes=$r.ConstructionBytes; PeakWorkingSet=$r.PeakWorkingSet; PrivateAtPublish=$r.PrivateAtPublish
        StageEstimate=if($r.Current){$r.ManagedAtStage-$base};
        PublishEstimate=$r.ManagedAtPublish-$base; Residual=$residual
        Flag=[math]::Abs($residual) -gt [math]::Max(16384.0,.02*$live)
        Directory=$a.Directory; Payload=$a.Payload; UsedEntryBytes=$a.UsedEntryBytes; SparseBytes=$a.SparseBytes
        TrackedPerSite=$a.Tracked/$n; ReaderPerSite=$live/$n; TrackedPerCell=$a.Tracked/$f.Cells
        ReaderPerCell=$live/$f.Cells; PayloadPerSite=$a.Payload/$n; DirectoryPerSite=$a.Directory/$n
        TrackedPerBrick=$a.Tracked/$f.RepresentedBricks; ReaderPerBrick=$live/$f.RepresentedBricks}
}
Save-Table 'memory' $memory
$shapes=foreach($job in $jobs|Where-Object {$_.Settings.Profile -eq 'compact' -and $_.Settings.Round -eq 1}){
    $job.Results.Shape|Select-Object @{n='Fixture';e={$job.Settings.Input}},*
}
Save-Table 'fixtures' $shapes
$history=foreach($job in $jobs|Where-Object {$_.Results.Retention}){
    $h=$job.Results.Retention
    $base=$h.Baseline.GC.LiveBytes
    [pscustomobject]@{Fixture=$job.Settings.Input;Profile=$job.Settings.Profile;Round=$job.Settings.Round
        Current=$h.Latest.Tracked; Held=$h.All.Tracked; Extra=$h.All.Tracked-$h.Latest.Tracked
        DirectoryExtra=$h.All.Directory-$h.Latest.Directory; PayloadExtra=$h.All.Payload-$h.Latest.Payload
        Released=$h.AfterRelease.Tracked; HeldLive=$h.Held.GC.LiveBytes-$base; ReleasedLive=$h.Released.GC.LiveBytes-$base
        ExtraLive=$h.Held.GC.LiveBytes-$h.Released.GC.LiveBytes; Residual=$h.Dropped.GC.LiveBytes-$base
        Copied=($h.Changes.Entries|Measure-Object -Sum).Sum; Buckets=($h.Changes.Buckets|Measure-Object -Sum).Sum
        PayloadWritten=($h.Changes.PayloadBytes|Measure-Object -Sum).Sum; Checks=$h.Checks}
}
Save-Table 'history' $history

$repeats=foreach($row in $memory|Where-Object Round -eq 2){
    $a=$memory.Where({$_.Round -eq 1 -and $_.Profile -eq $row.Profile -and $_.Fixture -eq $row.Fixture})[0]
    [pscustomobject]@{Fixture=$row.Fixture;Profile=$row.Profile;DeltaTracked=$row.Tracked-$a.Tracked
        DeltaLive=$row.Reader-$a.Reader; Percent=100*($row.Reader-$a.Reader)/$a.Reader
        DeltaCurrent=if($row.Current){$row.Current-$a.Current}}
}
Save-Table 'repeatability' $repeats
$memoryComparisons=foreach($row in $memory|Where-Object {$_.Round -eq 1 -and $_.Profile -ne 'compact'}){
    $a=$memory.Where({$_.Round -eq 1 -and $_.Profile -eq 'compact' -and $_.Fixture -eq $row.Fixture})[0]
    $noise=@(16384,(.02*$a.Reader),(.02*$row.Reader))
    foreach($rep in $repeats.Where({$_.Fixture -eq $row.Fixture -and $_.Profile -in 'compact',$row.Profile})){
        $noise+=[math]::Abs($rep.DeltaLive)
    }
    $floor=($noise|Measure-Object -Maximum).Maximum
    [pscustomobject]@{Fixture=$row.Fixture;Profile=$row.Profile;TrackedDelta=$row.Tracked-$a.Tracked
        TrackedPct=100*($row.Tracked-$a.Tracked)/$a.Tracked; ReaderDelta=$row.Reader-$a.Reader
        ReaderPct=100*($row.Reader-$a.Reader)/$a.Reader; FloorBytes=$floor
        ReaderSeparated=[math]::Abs($row.Reader-$a.Reader) -gt $floor}
}
Save-Table 'memory-comparisons' $memoryComparisons
& "$PSScriptRoot/Plot-Sandbox1BM.ps1" -Directory $out
