[CmdletBinding()]
param(
    [string] $Application = 'artifacts/r1.7h5-app-workers.json',
    [string] $Evaluation = 'artifacts/r1.7h5-evaluation-workers.json',
    [string] $Diagnostics = 'artifacts/r1.7h5-diagnostics',
    [string] $Protected = 'artifacts/r1.7h5-controls',
    [string] $Output = 'docs/evidence/r1.7h5'
)
$ErrorActionPreference = 'Stop'
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
[IO.Directory]::CreateDirectory($out) | Out-Null
$extras = Join-Path $out 'evaluation'
$frozen = @(Get-ChildItem -LiteralPath $Protected -Filter 'frozen-*.json' | ForEach-Object FullName)
if ($frozen.Count -ne 8) { throw 'Expected eight protected comparison reports.' }
$appRaw = Get-Content -LiteralPath $Application -Raw | ConvertFrom-Json
$evalRaw = Get-Content -LiteralPath $Evaluation -Raw | ConvertFrom-Json
$invalid = @(@($appRaw.Workers) + @($evalRaw.Workers) | Where-Object Status -ne Passed)
if ($invalid.Count) { throw "H5 has $($invalid.Count) incomplete workers." }
& "$PSScriptRoot/Report-R17H.ps1" -Workers $Application -OutputDirectory $out -Frozen $frozen -FrozenLabel R17H4 -CurrentLabel R17H5
& "$PSScriptRoot/Report-R17H.ps1" -Workers $Evaluation -OutputDirectory $extras

function Table($rows,$name) {
    $data = @($rows)
    if (!$data.Count) { throw "No rows for $name." }
    $csv = $data | ConvertTo-Csv -NoTypeInformation
    [IO.File]::WriteAllText((Join-Path $out "$name.csv"), (($csv -join [char]10) + [char]10))
}

function Archive($path) {
    $path = (Resolve-Path -LiteralPath $path).Path
    $destination = Join-Path $out ([IO.Path]::GetFileName($path) + '.gz')
    $input = [IO.File]::OpenRead($path)
    $file = [IO.File]::Create($destination)
    $stream = [IO.Compression.GZipStream]::new($file,[IO.Compression.CompressionLevel]::Optimal)
    try { $input.CopyTo($stream) } finally { $stream.Dispose(); $input.Dispose() }
    $stream = [IO.Compression.GZipStream]::new([IO.File]::OpenRead($destination),[IO.Compression.CompressionMode]::Decompress)
    try { if ((Get-FileHash -InputStream $stream).Hash -ne (Get-FileHash -LiteralPath $path).Hash) { throw "Archive mismatch for $path." } }
    finally { $stream.Dispose() }
}

function Median($samples) {
    $data = [double[]]@($samples | Sort-Object)
    if (!$data.Length) { return }
    $mid = [int][Math]::Floor($data.Length / 2)
    if ($data.Length % 2) { $data[$mid] } else { ($data[$mid - 1] + $data[$mid]) / 2 }
}

function Timing($row) { [double]$row.Ns }
function Key($row) { "$($row.Track)/$($row.Scene)/$($row.Size)/$($row.Job)/$($row.Case)" }
$app = @(Import-Csv (Join-Path $out 'summary.csv') | Where-Object Suite -eq Application)
$evaluationRows = @(Import-Csv (Join-Path $extras 'summary.csv') | Where-Object Suite -eq Application)
$current = @($app | Where-Object Profile -notlike '*:*')
$fixed = [ordered]@{
    P1='brick-grid'; P2='hashed-pages-regions'; P3='upper-hash-regions'; P4='packed-columns-regions'; P5='native-hash256-regions'
    P6='native-regions'; P7='assoc-coord'; P8='assoc-terminal'; P9='assoc-hash64'; P10='cow32'
    Mutable='mutable'; Pruned='pruned'; Loose='loose'
}
function Ownership($profile) {
    if ($profile -match '^(mutable|pruned|loose|assoc-hash|assoc-hash64)$') { return 'Immediate single owner' }
    if ($profile -like 'cow*') { return 'Coherent objects' }
    if ($profile -match '^assoc-|^item-bins|^distance-|^region-') { return 'Hybrid presence and mutable payload' }
    return 'Immutable occupancy'
}

$appGroups = $current | Group-Object { Key $_ }
$fixedInput = @($current) + @($evaluationRows | Where-Object { $_.Scene -eq 'retained' -and $_.Profile -eq 'cow32' })
$fixedLong = @(foreach ($row in $fixedInput) {
    if ($row.Profile -notin $fixed.Values) { continue }
    $label = @($fixed.Keys | Where-Object { $fixed[$_] -eq $row.Profile })[0]
    [pscustomobject]@{ Key=(Key $row); Track=$row.Track; Scene=$row.Scene; Size=$row.Size; Job=$row.Job; Case=$row.Case
        Fixed=$label; Profile=$row.Profile; Ownership=Ownership $row.Profile; Ns=$row.Ns; P99Ns=$row.P99Ns
        MinimumWorkerNs=$row.MinWorkerNs; MaximumWorkerNs=$row.MaxWorkerNs; AllocatedBytes=$row.AllocatedBytes
        IndexOrOccupancyBytes=$row.StructuralBytes; AdapterIndexBytes=$row.AdapterIndexBytes; PayloadBytes=$row.ExactPayloadBytes
        HistoricalBytes=$row.ExtraHistoryBytes; ExactResult='Matched'; Checksum=$row.Checksum }
})
Table $fixedLong 'matrix-a-detail'
Table @(foreach ($group in ($fixedLong | Group-Object Key)) {
    $a = $group.Group[0]
    $fields = [ordered]@{ Track=$a.Track; Scene=$a.Scene; Size=$a.Size; Job=$a.Job; Case=$a.Case }
    foreach ($label in $fixed.Keys) {
        $row = $group.Group | Where-Object Fixed -eq $label | Select-Object -First 1
        if ($row) { $fields[$label] = $row.Ns; continue }
        $applicable = if ($a.Track -eq 'voxels') { $label -in 'P1','P2','P3','P4','P5','P6','Mutable','Pruned' }
            elseif ($a.Track -eq 'associations') { $label -eq 'P10' }
            else { $label -in 'P7','P8','P9','Loose' }
        $fields[$label] = if ($applicable) { 'Unsampled' } else { 'Unsupported in this fixture' }
    }
    [pscustomobject]$fields
}) 'matrix-a-fixed-ns'

$references = 'mutable','pruned','loose','assoc-hash','assoc-hash64'
$best = @(foreach ($group in $appGroups) {
    # The object adapter only enters H18, so avoid treating its duplicate runs as occupancy variants.
    $eligible = @($group.Group | Where-Object { $_.Job -eq 'H18' -or $_.Profile -notmatch '-(assoc|coord)$' -or $_.Track -ne 'voxels' })
    $tree = $eligible | Where-Object Profile -notin $references | Sort-Object { Timing $_ } | Select-Object -First 1
    $control = $group.Group | Where-Object Profile -in $references | Sort-Object { Timing $_ } | Select-Object -First 1
    if (!$tree -or !$control) { continue }
    if ($tree.Checksum -ne $control.Checksum -or $tree.Operations -ne $control.Operations) { throw "Capability proof mismatch for $($group.Name)." }
    $overlap = [double]$tree.MinWorkerNs -le [double]$control.MaxWorkerNs -and [double]$control.MinWorkerNs -le [double]$tree.MaxWorkerNs
    $outcome = if ($overlap) { 'Comparable worker range' } elseif ((Timing $tree) -lt (Timing $control)) { 'Favorable' } else { 'Unfavorable' }
    [pscustomobject]@{ Track=$tree.Track; Scene=$tree.Scene; Size=$tree.Size; Job=$tree.Job; Case=$tree.Case
        Candidate=$tree.Profile; Reference=$control.Profile; CandidateOwnership=Ownership $tree.Profile; ReferenceOwnership=Ownership $control.Profile
        Outcome=$outcome; Ns=$tree.Ns; ReferenceNs=$control.Ns; Ratio=(Timing $tree)/(Timing $control); P99Ns=$tree.P99Ns
        Allocation=$tree.AllocatedBytes; ReferenceAllocation=$control.AllocatedBytes; IndexBytes=$tree.StructuralBytes
        ReferenceBytes=$control.StructuralBytes; Checksum=$tree.Checksum }
})
Table $best 'matrix-b-best-per-case'
$anchors = [ordered]@{
    H01=@('building-point',10000); H02=@('box-32',10000,'objects'); H03=@('radius-32',10000,'objects')
    H04=@('nearest-8',10000,'objects'); H05=@('building-Closest',10000); H06=@('line-of-sight-48',10000)
    H07=@('collision-pairs',10000); H08=@('retire-move-restore',10000); H09=@('camera-frustum',10000)
    H10=@('camera-tile-selected-coverage',10000); H11=@('sparse-construct',10000); H12=@('carve-tunnel-restore-regions',10000)
    H13=@('binary-clear-endpoint-unavailable',10000); H14=@('voxel-representatives',100000,'surface')
    H15=@('regional-count-bounds-moments',10000); H16=@('stream-in-retire-two-roots',10000)
    H17=@('local-six-neighbor-free-space',10000); H18=@('active-edit-stream-objects-and-queries',10000)
}
$representative = @(foreach ($job in $anchors.Keys) {
    $target = $anchors[$job]
    $r = @($best | Where-Object { $_.Job -eq $job -and $_.Case -eq $target[0] -and $_.Size -eq $target[1] -and
        ($target.Count -lt 3 -or $_.Scene -eq $target[2]) })
    if ($r.Count -ne 1) { throw "Missing or ambiguous representative case for $job." }
    $r[0]
})
Table $representative 'matrix-b-h01-h18'

$owns = @(foreach ($g in ($evaluationRows | Where-Object { $_.Scene -in 'occupancy-ownership','regional-ownership','retained','matrix' } |
    Group-Object { Key $_ })) {
    foreach ($row in $g.Group) {
        $control = if ($row.Scene -eq 'retained') { 'cow-full' } elseif ($row.Scene -eq 'matrix') {
            if ((Ownership $row.Profile) -eq 'Immediate single owner') { 'loose' } else { 'distance-mask' }
        } elseif ($row.Profile -eq 'pruned') { 'pruned' } elseif ($row.Scene -eq 'regional-ownership') { 'hashed-pages' } else { 'pruned-cow' }
        $reference = $g.Group | Where-Object Profile -eq $control | Select-Object -First 1
        if (!$reference) { continue }
        if ($reference.Checksum -ne $row.Checksum) { throw "Ownership proof mismatch $($g.Name)." }
        [pscustomobject]@{ Scene=$row.Scene; Size=$row.Size; Case=$row.Case; Profile=$row.Profile; Reference=$reference.Profile
            Contract=Ownership $row.Profile; ReferenceContract=Ownership $reference.Profile; Ns=$row.Ns; ReferenceNs=$reference.Ns
            Ratio=(Timing $row)/(Timing $reference); AllocatedBytes=$row.AllocatedBytes; ReferenceAllocatedBytes=$reference.AllocatedBytes
            StructuralBytes=$row.StructuralBytes; ReferenceBytes=$reference.StructuralBytes; Checksum=$row.Checksum }
    }
})
Table $owns 'matrix-c-ownership'

$historical = @(foreach ($row in $app | Where-Object Profile -like '*:*') {
    $era, $name = $row.Profile.Split(':',2)
    [pscustomobject]@{ Evidence='New frozen worker'; Checkpoint=$era; Source=$appRaw.Manifest.Lineage.$era
        Track=$row.Track; Scene=$row.Scene; Size=$row.Size; Job=$row.Job; Case=$row.Case; Profile=$name; Ns=$row.Ns
        AllocatedBytes=$row.AllocatedBytes; Checksum=$row.Checksum }
    $archive = "docs/evidence/r1.7$era/summary.csv"
    if (Test-Path -LiteralPath $archive) {
        $match = Import-Csv $archive | Where-Object { $_.Suite -eq 'Application' -and $_.Profile -eq $name -and (Key $_) -eq (Key $row) } |
            Select-Object -First 1
        if ($match) {
            [pscustomobject]@{ Evidence='Archived historical median'; Checkpoint=$era; Source=$appRaw.Manifest.Lineage.$era
                Track=$match.Track; Scene=$match.Scene; Size=$match.Size; Job=$match.Job; Case=$match.Case; Profile=$name; Ns=$match.Ns
                AllocatedBytes=$match.AllocatedBytes; Checksum=$match.Checksum }
        }
    }
})
Table @($historical + @(foreach ($row in $representative) {
    [pscustomobject]@{ Evidence='H5 contemporary capability'; Checkpoint='h5'; Source=$appRaw.Metadata.Commit
        Track=$row.Track; Scene=$row.Scene; Size=$row.Size; Job=$row.Job; Case=$row.Case; Profile=$row.Candidate; Ns=$row.Ns
        AllocatedBytes=$row.Allocation; Checksum=$row.Checksum }
})) 'historical-progression'

$rawRows = @(foreach ($worker in $evalRaw.Workers | Where-Object Suite -eq Application) {
    foreach ($c in $worker.Data.Cases) {
        [pscustomobject]@{ Track=$worker.Track; Scene=$worker.Scene; Profile=$worker.Profile; Size=$worker.Size; Run=$worker.Run; Case=$c.Case
            Ns=Median $c.NsPerOp; Allocated=Median $c.AllocatedBytesPerOp; Peak=$worker.Data.PeakWorkingSet; Work=$c.Work; Memory=$c.Memory }
    }
})
Table @(foreach ($row in $rawRows | Where-Object { $_.Scene -in 'payload-capacity','occupancy-ownership','regional-ownership','native-sparse','native-full','scale' -or $_.Case -like 'publish-mixed-history-*' }) {
    $m = $row.Memory
    $w = $row.Work
    [pscustomobject]@{ Scene=$row.Scene; Profile=$row.Profile; Size=$row.Size; Case=$row.Case; Run=$row.Run; Ns=$row.Ns
        Allocation=$row.Allocated; Current=if($m.StructuralBytes){$m.StructuralBytes}else{$m.Current}
        History=if($m.AdditionalHistoryBytes){$m.AdditionalHistoryBytes}else{$m.AdditionalHistory}; Held=if($m.Held){$m.Held}else{$m.Depth}
        Directory=$m.DirectoryBytes; Branches=$m.Branches; Terminals=$m.Terminals; SummaryBytes=$m.BranchSummaryBytes
        NativeBacking=$m.BackingBytes; AssociationHistory=$m.HistoryAssociation; PayloadHistory=$m.HistoryPayload
        DirectoryCapacity=$m.DictionaryCapacity; TableReferenceBytes=$w.TableReferenceBytes; ChangedPageBytes=$w.ChangedPageBytes
        PayloadCopiedBytes=$w.PayloadCopiedBytes; PresenceWrites=$w.PresenceWrites; PeakWorkingSet=$row.Peak; RootDescriptors=$m.RootDescriptors }
}) 'memory-allocation-history'
Table @(foreach ($row in $rawRows | Where-Object { $_.Work.WallNs -and $_.Scene -ne 'mixed' }) {
    $w = $row.Work
    $collections = if ($null -ne $w.GcCollections) { $w.GcCollections } else { $w.Collections }
    [pscustomobject]@{ Track=$row.Track; Scene=$row.Scene; Profile=$row.Profile; Size=$row.Size; Run=$row.Run
        Readers=$w.Readers; Publications=$w.Publications; CurrentReads=$w.CurrentReads; HistoricalReads=$w.HistoricalReads; PaceHz=$w.PaceHz
        WallNs=$w.WallNs; CpuMs=$w.CpuMs; ReaderRequestsPerSecond=$w.ReaderRequestsPerSecond; PublicationsPerSecond=$w.PublicationsPerSecond
        ReadP95Ns=$w.ReadP95Ns; ReadP99Ns=$w.ReadP99Ns; WriteP95Ns=$w.WriteP95Ns; WriteP99Ns=$w.WriteP99Ns; WaveP95Ns=$w.WaveP95Ns
        ObservedRevisions=$w.ObservedRevisions; VisibleP99Ns=if ($w.VisibleP99Ns) { $w.VisibleP99Ns } else { $w.FirstObservedP99Ns }
        WriterAllocated=$w.WriteAllocatedBytes; ReaderAllocated=$w.ReadAllocatedBytes
        WriterMiBPerSecond=[double]$w.WriteAllocatedBytes * 1e9 / [double]$w.WallNs / 1MB
        ReaderMiBPerSecond=[double]$w.ReadAllocatedBytes * 1e9 / [double]$w.WallNs / 1MB
        Collections=$collections -join '/'; GcPauseMs=$w.GcPauseMs; Reclaimed=$w.Reclaimed
        Current=$row.Memory.StructuralBytes; History=$row.Memory.AdditionalHistoryBytes; PeakWorkingSet=$row.Peak }
}) 'integrated-resources'
Table @(foreach ($row in $rawRows | Where-Object { $_.Scene -in 'matrix','selectivity','prepared','native-sparse','native-full','mixed','roots' }) {
    [pscustomobject]@{ Track=$row.Track; Scene=$row.Scene; Profile=$row.Profile; Size=$row.Size; Run=$row.Run; Case=$row.Case
        Ns=$row.Ns; AllocatedBytes=$row.Allocated; Work=($row.Work | ConvertTo-Json -Depth 9 -Compress); Memory=($row.Memory | ConvertTo-Json -Depth 9 -Compress) }
}) 'work-attribution'

$nearestFiles = @(Get-ChildItem -LiteralPath $Diagnostics -Filter 'nearest-*.json')
if ($nearestFiles.Count -ne 12) { throw 'Expected twelve object nearest diagnostics.' }
$nearest = @(foreach ($file in $nearestFiles) {
    Archive $file.FullName
    $d = Get-Content -LiteralPath $file.FullName -Raw | ConvertFrom-Json
    foreach ($row in $d.Rows) {
        [pscustomobject]@{ Profile=$d.Profile; Scene=$d.Scene; Size=$d.Size; K=$row.K; Center=$row.Center; Checksum=$row.Checksum
            Roots=$row.Roots; Branches=$row.Branches; Terminals=$row.Terminals; ChildBounds=$row.ChildBounds; AxisGroups=$row.AxisGroups
            Pushes=$row.Pushes; Pops=$row.Pops; PeakFrontier=$row.PeakFrontier; Associations=$row.Associations; Payloads=$row.Payloads
            Repeated=$row.Repeated; HitInserts=$row.Inserts; HitReplaces=$row.Replacements; HeldFrontier=$row.HeldFrontier; HeldResults=$row.HeldResults
            DiscoveryNs=$row.DiscoveryNs; SidecarNs=$row.SidecarNs; RankNs=$row.RankNs; OutputNs=$row.OutputNs
            ColdNs=$d.FirstNearestNs; ColdAllocation=$d.FirstNearestAllocatedBytes
            FrontierEntryBytes=$d.FrontierEntryBytes; ResultEntryBytes=$d.ResultEntryBytes; MetricBytes=$d.MetricBytes }
    }
})
foreach ($g in ($nearest | Group-Object Scene,K,Center)) {
    if (@($g.Group | Group-Object Checksum).Count -ne 1) { throw "Nearest proof mismatch $($g.Name)." }
}
Table $nearest 'nearest-work'
Archive (Join-Path $Diagnostics 'association-phases.json')
