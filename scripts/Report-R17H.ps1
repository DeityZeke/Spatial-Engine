[CmdletBinding()]
param(
    [string] $Workers = 'artifacts/r1.7h-workers.json',
    [string] $OutputDirectory = 'docs/evidence/r1.7h',
    [string[]] $Frozen = @(),
    [string] $FrozenLabel = 'G3B',
    [string] $CurrentLabel = 'R17H',
    [string] $Resident,
    [string] $ResidentBaseline = 'docs/evidence/r1.7g3b-resident.json.gz',
    [string] $Collision
)

$ErrorActionPreference = 'Stop'
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
[IO.Directory]::CreateDirectory($out) | Out-Null

function Read-Record($path) {
    if (!$path.EndsWith('.gz')) { return Get-Content -LiteralPath $path -Raw | ConvertFrom-Json }
    $file = [IO.File]::OpenRead((Resolve-Path -LiteralPath $path).Path)
    $gzip = [IO.Compression.GZipStream]::new($file,[IO.Compression.CompressionMode]::Decompress)
    $reader = [IO.StreamReader]::new($gzip)
    try { $reader.ReadToEnd() | ConvertFrom-Json } finally { $reader.Dispose() }
}

function Archive($path) {
    if ($path.EndsWith('.gz')) { return }
    $source = (Resolve-Path -LiteralPath $path).Path
    $destination = Join-Path $out ([IO.Path]::GetFileName($source) + '.gz')
    $inputFile = [IO.File]::OpenRead($source)
    $file = [IO.File]::Create($destination)
    $gzip = [IO.Compression.GZipStream]::new($file,[IO.Compression.CompressionLevel]::Optimal)
    try { $inputFile.CopyTo($gzip) } finally { $gzip.Dispose(); $inputFile.Dispose() }
    $gzip = [IO.Compression.GZipStream]::new([IO.File]::OpenRead($destination),[IO.Compression.CompressionMode]::Decompress)
    try {
        $digest = (Get-FileHash -InputStream $gzip).Hash
        if ($digest -ne (Get-FileHash -LiteralPath $source).Hash) { throw "Archive hash mismatch at $destination" }
    } finally { $gzip.Dispose() }
}

function Median($samples) {
    $values = [double[]]@($samples | Where-Object { $null -ne $_ })
    if (!$values.Length) { return }
    [Array]::Sort($values)
    $mid = [int][Math]::Floor($values.Length / 2)
    if ($values.Length % 2) { return $values[$mid] }
    ($values[$mid - 1] + $values[$mid]) / 2
}

function Case-Key($row) { "$($row.Track)/$($row.Scene)/$($row.Size)/$($row.Job)/$($row.Case)" }
function First-Value($a,$b) { if ($null -ne $a) { $a } else { $b } }
function Write-Table($rows,$name) {
    if (@($rows).Count) {
        $lines = $rows | ConvertTo-Csv -NoTypeInformation
        [IO.File]::WriteAllText((Join-Path $out "$name.csv"), (($lines -join [char]10) + [char]10), [Text.UTF8Encoding]::new($false))
    }
}

$raw = Read-Record $Workers
$proofs = @{}
$canonical = @{}
$observations = @(foreach ($worker in $raw.Workers) {
    if ($worker.Status -ne 'Passed') { continue }
    if ($worker.Track -eq 'sustained') {
        $fingerprint = "$($worker.Data.OracleHash)/$($worker.Data.Operations)/$($worker.Data.Publications)"
        if (($proofs.ContainsKey('sustained') -and $proofs.sustained -ne $fingerprint) -or !$worker.Data.RetiredSnapshotCollected) {
            throw 'Mismatched sustained oracle or reclamation'
        }
        $proofs.sustained = $fingerprint
        continue
    }
    $key = "$($worker.Track)/$($worker.Scene)/$($worker.Size)/$($worker.Profile)/$($worker.Run)"
    $suite = $worker.Suite
    if (!$suite) {
        # Older combined runs recorded the application process before its paired runtime process.
        $runtimeOnly = 'Runtime' -in $raw.Metadata.Suite -and 'Application' -notin $raw.Metadata.Suite -and 'Screen' -notin $raw.Metadata.Suite
        $suite = if ($worker.RuntimeMode -eq 'TieredPgo' -or $canonical.ContainsKey($key) -or $runtimeOnly) { 'Runtime' } else { 'Application' }
    }
    if ($worker.RuntimeMode -eq 'TieringOff') { $canonical[$key] = $true }
    foreach ($c in $worker.Data.Cases) {
        $proof = "$($worker.Track)/$($worker.Scene)/$($worker.Size)/$($c.Job)/$($c.Case)"
        $value = "$($c.Checksum)/$($c.Operations)"
        if ($proofs.ContainsKey($proof) -and $proofs[$proof] -ne $value) { throw "Mismatched proof at $proof" }
        if ($c.Work.FalseNegatives -gt 0 -or !$c.Checksum -or $c.Operations -lt 1) { throw "Invalid proof at $proof" }
        $proofs[$proof] = $value
        $m = if($c.Memory.Memory) { $c.Memory.Memory } else { $c.Memory }
        $w = $c.Work
        $falsePositive = if ($null -ne $w.FalsePositives) { $w.FalsePositives } elseif ($null -ne $w.Candidates -and $c.Job -in 'H02','H03','H09') { $w.Candidates - $w.Results }
        [pscustomobject][ordered]@{
            Track=$worker.Track; Scene=$worker.Scene; Size=$worker.Size; Job=$c.Job; Case=$c.Case; Profile=$worker.Profile
            Suite=$suite; Mode=$worker.RuntimeMode; Run=$worker.Run; Checksum=$c.Checksum; Operations=$c.Operations; WorkItems=$c.WorkItems
            Ns=Median $c.NsPerOp; P95Ns=$c.SampledP95Ns; P99Ns=$c.SampledP99Ns; CpuMs=Median $c.CpuMs
            AllocatedBytes=Median $c.AllocatedBytesPerOp; StructuralBytes=$m.StructuralBytes; ManagedLiveBytes=$m.ManagedLiveBytes
            AdapterIndexBytes=$c.Memory.AdapterBytes; ExactPayloadBytes=First-Value $c.Memory.ExactPayloadBytes $c.Memory.ItemPayloadBytes
            PeakWorkerBytes=$worker.Data.PeakWorkingSet; Roots=$m.Roots; OccupiedVoxels=$m.OccupiedVoxels
            Regions=First-Value $w.Regions $w.Visited; CandidateTests=First-Value $w.CandidatePairs $w.Candidates; PayloadReads=$w.PayloadReads
            Results=First-Value $w.Results $w.Count; FalsePositives=$falsePositive; FalseNegatives=$w.FalseNegatives; PairSources=$w.PairSources
            RootTests=$w.RootTests; Branches=$w.Branches; ChildTests=$w.ChildTests; TerminalLoads=$w.TerminalLoads; Handoffs=$w.SubtreeHandoffs
            StageNs=$w.StageDiagnosticNs; PublishNs=$w.PublishDiagnosticNs; HeldViews=$w.HeldViews; ExtraHistoryBytes=$w.AdditionalHistoryBytes
        }
    }
})
if ($proofs.Count -ne $raw.DistinctProofs) { throw 'Runner and report proof counts differ' }
$metricNames = 'Ns','P95Ns','P99Ns','CpuMs','AllocatedBytes','StructuralBytes','ManagedLiveBytes','AdapterIndexBytes','ExactPayloadBytes','PeakWorkerBytes','StageNs','PublishNs','ExtraHistoryBytes'
$summary = @(foreach ($group in ($observations | Group-Object Track,Scene,Size,Job,Case,Profile,Suite,Mode)) {
    $first = $group.Group[0]
    $row = [ordered]@{}
    foreach ($property in $first.PSObject.Properties) {
        if ($property.Name -notin $metricNames -and $property.Name -ne 'Run') { $row[$property.Name] = $property.Value }
    }
    foreach ($metric in $metricNames) { $row[$metric] = Median ($group.Group | ForEach-Object { $_.$metric }) }
    $row.Samples = $group.Count
    $row.MinWorkerNs = ($group.Group.Ns | Measure-Object -Minimum).Minimum
    $row.MaxWorkerNs = ($group.Group.Ns | Measure-Object -Maximum).Maximum
    $row.ThroughputPerSecond = 1e9 / $row.Ns
    $row.ElapsedMsPerSample = $row.Ns * $row.Operations / 1e6
    $row.FalsePositiveRate = if ($row.CandidateTests -gt 0 -and $null -ne $row.FalsePositives) { $row.FalsePositives / $row.CandidateTests }
    [pscustomobject]$row
})
if (!@($summary | Where-Object Suite -eq Application).Count) {
    $app = @()
} else {
    $app = @($summary | Where-Object Suite -eq Application | Sort-Object Track,Scene,Size,Job,Case,Profile)
}
$matched = @(foreach ($group in ($app | Group-Object { Case-Key $_ })) {
    $base = @($group.Group | Where-Object Profile -in 'mutable','pruned','loose')
    $candidates = @($group.Group | Where-Object Profile -notin 'mutable','pruned','loose')
    foreach ($row in $candidates) {
        foreach ($b in $base) {
            [pscustomobject][ordered]@{
                Track=$row.Track; Scene=$row.Scene; Size=$row.Size; Job=$row.Job; Case=$row.Case; Profile=$row.Profile; Conventional=$b.Profile
                Ns=$row.Ns; ConventionalNs=$b.Ns; TimeRatio=$row.Ns/$b.Ns; P99Ns=$row.P99Ns; ConventionalP99Ns=$b.P99Ns
                ThroughputPerSecond=$row.ThroughputPerSecond; AllocatedBytes=$row.AllocatedBytes; ConventionalAllocatedBytes=$b.AllocatedBytes
                StructuralBytes=$row.StructuralBytes; ConventionalStructuralBytes=$b.StructuralBytes; ManagedLiveBytes=$row.ManagedLiveBytes
                ConventionalManagedLiveBytes=$b.ManagedLiveBytes; AdapterIndexBytes=$row.AdapterIndexBytes; ConventionalAdapterIndexBytes=$b.AdapterIndexBytes
                ExactPayloadBytes=$row.ExactPayloadBytes; Candidates=$row.CandidateTests; ConventionalCandidates=$b.CandidateTests
                Results=$row.Results; FalsePositiveRate=$row.FalsePositiveRate; ConventionalFalsePositiveRate=$b.FalsePositiveRate
                HeldViews=$row.HeldViews; ConventionalHeldViews=$b.HeldViews; Verification='Matched'; Operations=$row.Operations; Checksum=$row.Checksum
            }
        }
    }
})
$best = @(foreach ($group in ($matched | Group-Object { Case-Key $_ })) {
    $c = $group.Group | Sort-Object Ns,ConventionalNs,Profile,Conventional | Select-Object -First 1
    $c
})
$runtime = @(foreach ($group in ($summary | Where-Object Suite -eq Runtime | Group-Object { "$(Case-Key $_)/$($_.Profile)" })) {
    $off = $group.Group | Where-Object Mode -eq TieringOff
    $pgo = $group.Group | Where-Object Mode -eq TieredPgo
    if ($off -and $pgo) {
        [pscustomobject]@{ Track=$off.Track; Scene=$off.Scene; Size=$off.Size; Job=$off.Job; Case=$off.Case; Profile=$off.Profile
            TieringOffNs=$off.Ns; TieredPgoNs=$pgo.Ns; PgoTimeRatio=$pgo.Ns/$off.Ns; OffSamples=$off.Samples; PgoSamples=$pgo.Samples; Checksum=$off.Checksum }
    }
})
$sustained = @(foreach ($group in ($raw.Workers | Where-Object { $_.Track -eq 'sustained' -and $_.Status -eq 'Passed' } | Group-Object Profile)) {
    $d = @($group.Group | ForEach-Object Data)
    [pscustomobject][ordered]@{
        Variant=$group.Name; Queries=$d[0].Operations; Publications=$d[0].Publications; Readers=$d[0].Settings.Readers; Held=$d[0].Settings.Held
        WallSeconds=Median $d.Seconds; CpuMs=Median $d.CpuMs; QueriesPerSecond=Median $d.QueriesPerSecond; InitMs=Median $d.InitMs
        PublishMedianNs=Median $d.Publish.MedianNs; PublishP99Ns=Median $d.Publish.P99Ns; VisibleP99Ns=Median $d.EditToVisible.P99Ns
        BatchP99Ns=Median $d.Batch.P99Ns; AllocatedBytes=Median $d.AllocatedBytes; BackingBytes=Median $d.CurrentBackingBytes
        ExtraHistoryBytes=Median $d.AdditionalHistoryBytes; ManagedWithHistoryBytes=Median $d.ManagedWithHistoryBytes
        ManagedAfterReleaseBytes=Median $d.ManagedAfterReleaseBytes; PeakWorkingSetBytes=Median $d.PeakWorkingSetBytes
        PeakSampledManagedBytes=Median @($d | ForEach-Object { ($_.MemorySamples.ManagedBytes | Measure-Object -Maximum).Maximum })
        Gen0=Median @($d | ForEach-Object { $_.Collections[0] }); Gen1=Median @($d | ForEach-Object { $_.Collections[1] })
        Gen2=Median @($d | ForEach-Object { $_.Collections[2] }); GcPauseMs=Median $d.GcPauseMs; Reclaimed=$true; OracleHash=$d[0].OracleHash
    }
})
$frozenReports = @($Frozen | Where-Object { $_ } | ForEach-Object { [pscustomobject]@{ Path=$_; Data=(Read-Record $_) } })
$frozenWorkerCount = (@($frozenReports | ForEach-Object { $_.Data.Trials } | ForEach-Object { $_.Workers })).Count
$frozenRows = @(foreach ($record in $frozenReports) {
    $path = $record.Path
    $frozenReport = $record.Data
    $cases = @(foreach ($trial in $frozenReport.Trials) {
        foreach ($worker in $trial.Workers) {
            if ($worker.Status -ne 'Passed') { throw "Frozen worker status $($worker.Status)" }
            foreach ($case in $worker.Data.Cases) {
                [pscustomobject]@{ Build=$trial.Build; Group=$worker.Group; Case=$case.Case; Axis=$case.Axis
                    Operations=$case.Operations; Checksum=$case.Checksum; Ns=(Median $case.NsPerOp) }
            }
        }
    })
    $groups = $cases | Group-Object Group,Case,Axis
    if (@($groups).Count -ne $frozenReport.DistinctCases) { throw "Invalid frozen case count in $path" }
    foreach ($g in $groups) {
        $first = $g.Group[0]
        $base = @($g.Group | Where-Object Build -eq $FrozenLabel)
        $candidate = @($g.Group | Where-Object Build -eq $CurrentLabel)
        if ($base.Count -ne $frozenReport.TrialCount -or $candidate.Count -ne $frozenReport.TrialCount -or
            @($g.Group | Group-Object Checksum,Operations).Count -ne 1) { throw "Frozen mismatch at $path/$($g.Name)" }
        $a = Median $base.Ns
        $b = Median $candidate.Ns
        $row = [ordered]@{ Variant=$frozenReport.Variant; Group=$first.Group; Case=$first.Case; Axis=$first.Axis }
        $row["${FrozenLabel}Ns"] = $a
        $row["${CurrentLabel}Ns"] = $b
        $row.TimeRatio = if($a -gt 0) { $b/$a }
        $row.Checksum = $first.Checksum
        $row.Operations = $first.Operations
        [pscustomobject]$row
    }
    Archive $path
})
$residentWorkers = 0
$residentRows = @()
if ($Resident) {
    $residentReport = Read-Record $Resident
    $residentWorkers = $residentReport.Workers.Count
    $historical = Read-Record $ResidentBaseline
    $residentRows = @(foreach ($worker in $residentReport.Workers) {
        if ($worker.Status -ne 'Passed') { throw "Resident worker status $($worker.Status)" }
        $controls = $historical.Workers | Where-Object { $_.Backend -eq $worker.Backend -and $_.Status -eq 'Passed' }
        foreach ($case in $worker.Data.Cases) {
            $matches = @($controls | ForEach-Object { $_.Data.Cases } | Where-Object Case -eq $case.Case)
            if (!$matches.Count -or @($matches | Where-Object { $_.Checksum -ne $case.Checksum -or $_.Operations -ne $case.Operations }).Count) {
                throw "Resident proof mismatch for $($case.Case)"
            }
            [pscustomobject]@{ Variant=$worker.Backend; Case=$case.Case; G3BNs=Median @($matches | ForEach-Object { Median $_.NsPerOp })
                R17HNs=Median $case.NsPerOp; Operations=$case.Operations; Checksum=$case.Checksum
                ResidentBricks=$case.Memory.ResidentBricks; ManagedLiveBytes=$case.Memory.ManagedLiveDeltaBytes }
        }
    })
    Archive $Resident
}
$collisionRuns = 0
$collisionRows = @()
if ($Collision) {
    $collisionReport = Read-Record $Collision
    $collisionRuns = $collisionReport.Workers.Count
    $collisionRows = @(foreach ($g in ($collisionReport.Workers | Group-Object Profile)) {
        if (@($g.Group | Where-Object Status -ne Passed).Count) { throw "Collision probe failed at $($g.Name)" }
        $probes = @($g.Group | ForEach-Object { $_.Data.Cases })
        foreach ($c in $probes) {
            $base = $app | Where-Object { $_.Case -eq 'collision-pairs' -and $_.Size -eq $c.WorkItems -and $_.Profile -eq $g.Name }
            if (!$base -or $c.Checksum -ne $base.Checksum -or $c.Operations -ne $base.Operations -or $c.Work.CandidatePairs -ne $base.CandidateTests) {
                throw "Collision probe parity mismatch at $($g.Name)"
            }
        }
        [pscustomobject]@{ Profile=$g.Name; Items=$probes[0].WorkItems; Sources=$probes[0].Work.PairSources; Results=$probes[0].Work.Results
            Candidates=$probes[0].Work.CandidatePairs; CandidateGenerationNs=Median $probes.Work.CandidateGenerationNs
            ExactFilterAndSortNs=Median $probes.Work.ExactFilterNs; InstrumentedNs=Median @($probes | ForEach-Object { Median $_.NsPerOp })
            Checksum=$probes[0].Checksum; Runs=$g.Count }
    })
    Archive $Collision
}
Write-Table $summary 'summary'
Write-Table $matched 'matched'
Write-Table $best 'best'
Write-Table $runtime 'runtime'
Write-Table $sustained 'sustained'
Write-Table $frozenRows 'frozen'
Write-Table $residentRows 'resident'
Write-Table $collisionRows 'collision-phases'
$applicationJobs = @($app.Job | Sort-Object -Unique)
$missingJobs = @($raw.Manifest.Jobs.PSObject.Properties.Name | Where-Object { $_ -notin $applicationJobs })
if ('Application' -in $raw.Metadata.Suite -and $missingJobs.Count) {
    throw "Manifest jobs without a passing application observation: $($missingJobs -join ', ')"
}
$validation = [ordered]@{ Metadata=$raw.Metadata; Workers=$raw.Workers.Count; DistinctProofs=$proofs.Count
    WorkerStatus=@($raw.Workers | Group-Object Track,RuntimeMode,Status | Select-Object Count,Name)
    ApplicationJobs=$applicationJobs; Observations=$observations.Count; SummaryRows=$summary.Count; MatchRows=$matched.Count
    BestRows=$best.Count; RuntimePairs=$runtime.Count; SustainedRuns=@($raw.Workers | Where-Object Track -eq sustained).Count
    ProtectedWorkers=$frozenWorkerCount; ProtectedRows=$frozenRows.Count; ResidentWorkers=$residentWorkers
    ResidentProofs=$residentRows.Count; CollisionWorkers=$collisionRuns }
$json = ($validation | ConvertTo-Json -Depth 12).Replace("`r`n", "`n")
[IO.File]::WriteAllText((Join-Path $out 'validation.json'), ($json + [char]10), [Text.UTF8Encoding]::new($false))
Archive $Workers
[pscustomobject]$validation | Select-Object -Property * -ExcludeProperty Metadata
