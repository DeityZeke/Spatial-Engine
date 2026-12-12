[CmdletBinding()]
param(
    [string] $Workers = 'artifacts/r1.7h1-workers.json',
    [string] $ChecksDirectory = 'artifacts/r1.7h1-checks',
    [string] $OutputDirectory = 'docs/evidence/r1.7h1',
    [switch] $ApplicationOnly
)

$ErrorActionPreference = 'Stop'
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
[IO.Directory]::CreateDirectory($out) | Out-Null
$checks = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($ChecksDirectory)
$frozen = if (!$ApplicationOnly) { @(Get-ChildItem -LiteralPath $checks -Filter 'frozen-*.json' -File | ForEach-Object FullName) } else { @() }
if (!$ApplicationOnly -and @($frozen).Count -ne 7) { throw 'Seven frozen comparison archives are required.' }
& "$PSScriptRoot/Report-R17H.ps1" -Workers $Workers -OutputDirectory $out -Frozen $frozen -FrozenLabel R17H -CurrentLabel R17H1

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
    $test = [IO.Compression.GZipStream]::new([IO.File]::OpenRead($dest),[IO.Compression.CompressionMode]::Decompress)
    try {
        if ((Get-FileHash -InputStream $test).Hash -ne (Get-FileHash -LiteralPath $source).Hash) { throw "Archive mismatch at $dest" }
    } finally { $test.Dispose() }
}

$summary = Import-Csv (Join-Path $out 'summary.csv') | Where-Object Suite -eq Application
$pairs = @(foreach ($g in ($summary | Group-Object Track,Scene,Size,Job,Case)) {
    $bases = @($g.Group | Where-Object { $_.Profile -match '^(frozen-|loose$|pruned$)' })
    $next = @($g.Group | Where-Object { $_.Profile -match '^region-|\-regions$' })
    foreach ($c in $next) {
        foreach ($b in $bases) {
            if ($b.Checksum -ne $c.Checksum -or $b.Operations -ne $c.Operations) { throw "Mismatched proof at $($g.Name)" }
            [pscustomobject]@{
                Track=$c.Track; Scene=$c.Scene; Size=$c.Size; Job=$c.Job; Case=$c.Case; Candidate=$c.Profile; Baseline=$b.Profile
                CandidateNs=$c.Ns; BaselineNs=$b.Ns; TimeRatio=[double]$c.Ns/[double]$b.Ns
                CandidateP99Ns=$c.P99Ns; BaselineP99Ns=$b.P99Ns; CandidateAllocation=$c.AllocatedBytes; BaselineAllocation=$b.AllocatedBytes
                CandidateIndexBytes=$c.StructuralBytes; BaselineIndexBytes=$b.StructuralBytes; CandidateResults=$c.Results
                CandidateTests=$c.CandidateTests; BaselineTests=$b.CandidateTests; CandidateRangeNs="$($c.MinWorkerNs)/$($c.MaxWorkerNs)"
                BaselineRangeNs="$($b.MinWorkerNs)/$($b.MaxWorkerNs)"; Operations=$c.Operations; Checksum=$c.Checksum
            }
        }
    }
})
Write-Table $pairs 'comparisons'
if ($ApplicationOnly) { return }

$regionWorkers = Join-Path $checks 'region-workers.json'
& "$PSScriptRoot/Report-R17H.ps1" -Workers $regionWorkers -OutputDirectory (Join-Path $out 'regions')
$regionRaw = Get-Content -LiteralPath $regionWorkers -Raw | ConvertFrom-Json
$work = @(foreach ($w in $regionRaw.Workers | Where-Object Run -eq 1) {
    foreach ($c in $w.Data.Cases) {
        $d = $c.Work
        [pscustomobject]@{
            Scene=$w.Scene; Profile=$w.Profile; Population=$w.Size; Case=$c.Case; Results=$d.Results; OutputBytesWritten=$(if($c.Case.EndsWith('-cells')) { $d.OutputBytes } else { 0 })
            OutputBufferBytes=$c.Memory.OutputStorageBytes; NominalRoots=$d.NominalRoots; ResidentRoots=$d.ResidentRoots
            DirectoryProbes=$d.DirectoryProbes; RootsEntered=$d.RootsEntered; ScannedResidents=$d.ScannedResidents
            Branches=$d.Branches; Terminals=$d.Terminals; PresentChildren=$d.PresentChildren; SelectedChildren=$d.SelectedChildren
            RelationCalls=$d.GeometryTests; Contained=$d.Contained; SolidTiles=$d.SolidTiles; MaskedTerminals=$d.MaskedTerminals; Checksum=$c.Checksum
        }
    }
})
Write-Table $work 'region-work'

$diagnosticFiles = @(Get-ChildItem -LiteralPath $checks -Filter 'diagnostic-*.json' -File)
if ($diagnosticFiles.Count -ne 8) { throw 'Eight diagnostic workers are required.' }
$diagnostic = @(foreach ($file in $diagnosticFiles) {
    $d = Get-Content -LiteralPath $file.FullName -Raw | ConvertFrom-Json
    foreach ($r in $d.Reports) {
        if ($r.Job -eq 'H07' -and ($r.Eligible -ne 170 -or $r.Output -ne 24)) { throw 'H07 diagnostic parity failed.' }
        $physical = $r.Trace.Physical
        [pscustomobject]@{
            Profile=$d.Profile; Size=$d.Size; Job=$r.Job; RangeCalls=$r.Work; Output=$r.Output; Candidates=$r.Eligible
            RootProbes=$(if($physical) { $physical.RootProbes } else { $r.Regions.DirectoryProbes })
            Classify=$r.Trace.Classifications; IndependentPoint=$r.Trace.PointLookups
            LogicalGeometryTests=$r.Trace.GeometryTests; Outside=$r.Trace.Outside; EmptyClassifications=$r.Trace.EmptyClassifications
            PhysicalBranches=$(if($physical) { $physical.Branches } else { $r.Regions.Branches })
            TerminalLoads=$(if($physical) { $physical.Terminals } else { $r.Regions.Terminals })
            UniqueBackingVisits=$physical.Unique; RepeatedBackingVisits=$physical.Repeated; BinLookups=$r.Trace.SidecarLookups; IdsRetrieved=$r.Trace.Ids
            DiscoveryNs=$r.DiscoveryNs; OriginalKernelNs=$r.KernelNs; SidecarNs=$r.SidecarNs
            CandidateOutputNs=$r.CandidateOutputNs; ExactFilterNs=$r.FilterNs; SortNs=$r.SortNs
            ChildPresenceBits=$r.Regions.PresentChildren; SelectedChildren=$r.Regions.SelectedChildren; Contained=$r.Regions.Contained
            CursorColumnBytes=$d.Sizes.Column; CursorPageBytes=$d.Sizes.Page; CountVisitorBytes=$d.Sizes.Count
            CellVisitorBytes=$d.Sizes.Cells; CountStateBytes=$d.Sizes.State
        }
    }
    Save-Raw $file.FullName
})
Write-Table $diagnostic 'diagnostics'
Save-Raw (Join-Path $checks 'region-reader.asm')
$meta = [ordered]@{ MatchedApplicationRows=$pairs.Count; DiagnosticWorkers=$diagnosticFiles.Count; DiagnosticRows=$diagnostic.Count
    RegionWorkers=$regionRaw.Workers.Count; RegionProofs=$regionRaw.DistinctProofs; RegionWorkRows=$work.Count }
[IO.File]::WriteAllText((Join-Path $out 'extended-validation.json'), (($meta | ConvertTo-Json).Replace("`r`n","`n") + [char]10))
$meta
