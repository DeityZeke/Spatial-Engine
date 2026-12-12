[CmdletBinding()]
param(
    [string] $Workers = 'artifacts/r1.7h2-workers.json',
    [string] $ChecksDirectory = 'artifacts/r1.7h2-checks',
    [string] $OutputDirectory = 'docs/evidence/r1.7h2'
)

$ErrorActionPreference = 'Stop'
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
$checks = (Resolve-Path -LiteralPath $ChecksDirectory).Path
[IO.Directory]::CreateDirectory($out) | Out-Null
$frozen = @(Get-ChildItem -LiteralPath $checks -Filter 'frozen-*.json' -File | ForEach-Object FullName)
if ($frozen.Count -ne 7) { throw 'Seven frozen comparison archives are required.' }
& "$PSScriptRoot/Report-R17H.ps1" -Workers $Workers -OutputDirectory $out -Frozen $frozen -FrozenLabel R17H1 -CurrentLabel R17H2

function Write-Table($rows,$name) {
    $lines = $rows | ConvertTo-Csv -NoTypeInformation
    [IO.File]::WriteAllText((Join-Path $out "$name.csv"), (($lines -join [char]10) + [char]10), [Text.UTF8Encoding]::new($false))
}

function Save-Raw($path) {
    $source = (Resolve-Path -LiteralPath $path).Path
    $dest = Join-Path $out ([IO.Path]::GetFileName($source) + '.gz')
    $file = [IO.File]::OpenRead($source)
    $gzip = [IO.Compression.GZipStream]::new([IO.File]::Create($dest),[IO.Compression.CompressionLevel]::Optimal)
    try { $file.CopyTo($gzip) } finally { $file.Dispose(); $gzip.Dispose() }
    $reader = [IO.Compression.GZipStream]::new([IO.File]::OpenRead($dest),[IO.Compression.CompressionMode]::Decompress)
    try {
        if ((Get-FileHash -InputStream $reader).Hash -ne (Get-FileHash -LiteralPath $source).Hash) { throw "Archive mismatch at $dest." }
    } finally { $reader.Dispose() }
}

$summary = Import-Csv (Join-Path $out 'summary.csv') | Where-Object Suite -eq Application
$pairs = @(foreach ($g in ($summary | Group-Object Track,Scene,Size,Job,Case)) {
    $base = @($g.Group | Where-Object { $_.Profile -match '^frozen-|^loose$' })
    $candidates = @($g.Group | Where-Object { $_.Profile -notmatch '^frozen-|^loose$' })
    foreach ($c in $candidates) {
        foreach ($b in $base) {
            if ($b.Checksum -ne $c.Checksum -or $b.Operations -ne $c.Operations) { throw "Proof mismatch at $($g.Name)." }
            [pscustomobject]@{
                Track=$c.Track; Scene=$c.Scene; Size=$c.Size; Job=$c.Job; Case=$c.Case; Candidate=$c.Profile; Baseline=$b.Profile
                CandidateNs=$c.Ns; BaselineNs=$b.Ns; TimeRatio=[double]$c.Ns/[double]$b.Ns
                CandidateP99Ns=$c.P99Ns; BaselineP99Ns=$b.P99Ns; CandidateAllocation=$c.AllocatedBytes; BaselineAllocation=$b.AllocatedBytes
                CandidateMinNs=$c.MinWorkerNs; CandidateMaxNs=$c.MaxWorkerNs; BaselineMinNs=$b.MinWorkerNs; BaselineMaxNs=$b.MaxWorkerNs
                CandidateIndexBytes=$c.StructuralBytes; BaselineIndexBytes=$b.StructuralBytes; Operations=$c.Operations; Checksum=$c.Checksum
            }
        }
    }
})
Write-Table $pairs 'comparisons'

$distanceWorkers = Join-Path $checks 'distance-workers.json'
& "$PSScriptRoot/Report-R17H.ps1" -Workers $distanceWorkers -OutputDirectory (Join-Path $out 'distances')
$raw = Get-Content -LiteralPath $distanceWorkers -Raw | ConvertFrom-Json
$rootWork = @(foreach ($w in $raw.Workers | Where-Object { $_.Scene -eq 'roots' -and $_.Status -eq 'Passed' }) {
    foreach ($c in $w.Data.Cases) {
        $d = $c.Work
        [pscustomobject]@{
            Profile=$w.Profile; Size=$w.Size; Run=$w.Run; Case=$c.Case; RootProbes=$d.RootProbes; ResidentRoots=$d.ResidentRoots
            RootIndexNodes=$d.RootIndexNodes; RootsEntered=$d.RootsEntered; Branches=$d.Branches; Paths=$d.Paths; TerminalLoads=$d.Terminals
            RootIndexBytes=$c.Memory.RootIndexBytes; SetupStageNs=$c.Memory.SetupStageNs; SetupPublishNs=$c.Memory.SetupPublishNs
            AdditionalHistoryBytes=$d.AdditionalHistoryBytes; Checksum=$c.Checksum
        }
    }
})
Write-Table $rootWork 'root-work'

$files = @(Get-ChildItem -LiteralPath $checks -File -Filter 'diagnostic-*.json')
if ($files.Count -ne 28) { throw 'Twenty-eight diagnostic archives are required.' }
$proofs = @{}
$warmed = [Collections.Generic.List[object]]::new()
$diagnostics = @(foreach ($file in $files) {
    $data = Get-Content -LiteralPath $file.FullName -Raw | ConvertFrom-Json
    foreach ($a in $data.Warmed) {
        $warmed.Add([pscustomobject]@{
            Profile=$data.Profile; Scene=$data.Scene; Size=$data.Size; K=$a.K; Ns=$a.Ns; AllocatedBytes=$a.AllocatedBytes
            FirstNearestEightNs=$data.FirstNearestNs; FirstNearestEightAllocatedBytes=$data.FirstNearestAllocatedBytes
        })
    }
    foreach ($row in $data.Rows) {
        $key = "$($data.Scene)/$($row.K)/$($row.Center)"
        if ($proofs.ContainsKey($key) -and $proofs[$key] -ne $row.Checksum) { throw "Ordered diagnostic proof mismatch at $key." }
        if ($data.Profile -match '^distance-' -and $row.Repeated -ne 0) { throw "Repeated candidate in retained traversal at $key." }
        $proofs[$key] = $row.Checksum
        [pscustomobject]@{
            Profile=$data.Profile; Scene=$data.Scene; Size=$data.Size; K=$row.K; Center=$row.Center; Ranges=$row.Ranges; Roots=$row.Roots
            RootProbes=$row.RootProbes; ResidentRoots=$row.ResidentRoots; RootsEntered=$row.RootsEntered; Branches=$row.Branches; Terminals=$row.Terminals
            Paths=$row.Paths; ChildBounds=$row.ChildBounds; TerminalBounds=$row.TerminalBounds; Rejected=$row.Rejected; AxisGroups=$row.AxisGroups
            Seeds=$row.Seeds; MaskedChildren=$row.MaskedChildren; BoundsBeforeCutoff=$row.BoundsBeforeCutoff; Pushes=$row.Pushes; Pops=$row.Pops
            PeakFrontier=$row.PeakFrontier; Associations=$row.Associations; Unique=$row.Unique; Repeated=$row.Repeated; Payloads=$row.Payloads
            Inserts=$row.Inserts; Replacements=$row.Replacements; HeldFrontier=$row.HeldFrontier; HeldResults=$row.HeldResults
            DiscoveryNs=$row.DiscoveryNs; SidecarNs=$row.SidecarNs; RankNs=$row.RankNs; OutputNs=$row.OutputNs; Checksum=$row.Checksum
            NodeBytes=$data.CursorBytes; FrontierEntryBytes=$data.FrontierEntryBytes; ResultEntryBytes=$data.ResultEntryBytes; MetricBytes=$data.MetricBytes
        }
    }
    Save-Raw $file.FullName
})
if ($warmed.Count -ne 112) { throw 'Warmed allocation measurements are incomplete.' }
Write-Table $diagnostics 'diagnostics'
Write-Table $warmed 'warmed-scratch'
Save-Raw (Join-Path $checks 'distance-reader.asm')

$status = [ordered]@{ ApplicationMatches=$pairs.Count; DistanceWorkers=$raw.Workers.Count; DistanceDistinctProofs=$raw.DistinctProofs
    DiagnosticWorkers=$files.Count; DiagnosticRows=$diagnostics.Count; DiagnosticDistinctProofs=$proofs.Count; WarmedRows=$warmed.Count }
[IO.File]::WriteAllText((Join-Path $out 'extended-validation.json'), (($status | ConvertTo-Json).Replace("`r`n","`n") + [char]10))
[pscustomobject]$status
