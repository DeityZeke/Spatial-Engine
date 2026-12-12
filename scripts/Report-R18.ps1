[CmdletBinding()]
param(
    [string] $Workers = 'artifacts/r1.8-workers.json',
    [string] $Protection = 'artifacts/r1.8-controls',
    [string] $Integration = 'artifacts/r1.8-integration',
    [string] $Output = 'docs/evidence/r1.8'
)
$ErrorActionPreference = 'Stop'
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
[IO.Directory]::CreateDirectory($out) | Out-Null
$protectedOut = Join-Path $out 'protected-applications'
$frozen = @(Get-ChildItem -LiteralPath $Protection -Filter 'frozen-*.json' | ForEach-Object FullName)
if ($frozen.Count -ne 8) { throw 'Expected eight frozen kernel reports.' }
$raw = Get-Content -LiteralPath $Workers -Raw | ConvertFrom-Json
$protectedPath = Join-Path $Protection 'protected-applications.json'
$applications = Get-Content -LiteralPath $protectedPath -Raw | ConvertFrom-Json
if (@(@($raw.Workers) + @($applications.Workers) | Where-Object Status -ne Passed).Count) {
    throw 'A worker was incomplete.'
}
& "$PSScriptRoot/Report-R17H.ps1" -Workers $Workers -OutputDirectory $out -Frozen $frozen -FrozenLabel R17H5 -CurrentLabel R18
& "$PSScriptRoot/Report-R17H.ps1" -Workers $protectedPath -OutputDirectory $protectedOut

function Write-Table($rows,$directory,$name) {
    $records = @($rows)
    if (!$records.Count) { throw "No rows for $name." }
    $csv = $records | ConvertTo-Csv -NoTypeInformation
    [IO.File]::WriteAllText((Join-Path $directory "$name.csv"), (($csv -join [char]10) + [char]10))
}
function Write-Json($value,$name) {
    [IO.File]::WriteAllText((Join-Path $out "$name.json"), (($value | ConvertTo-Json -Depth 15) + [char]10))
}
$summary = Import-Csv (Join-Path $out 'summary.csv')
$matched = @(foreach ($r in ($summary | Where-Object { $_.Scene -ne 'integrated' -and $_.Profile -like '*-public' })) {
    $base = @($summary | Where-Object { $_.Scene -eq $r.Scene -and $_.Case -eq $r.Case -and $_.Suite -eq $r.Suite -and
        $_.Mode -eq $r.Mode -and $_.Size -eq $r.Size -and $_.Profile -eq ($r.Profile -replace '-public$','-direct') })
    if ($base.Count -ne 1 -or $base[0].Checksum -ne $r.Checksum) { throw "Missing direct pair for $($r.Profile)/$($r.Case)." }
    $b = $base[0]
    if ($r.Case -match '^(point|snapshot|any|closest|native-full|regional)' -and ($r.AllocatedBytes -ne '0' -or $b.AllocatedBytes -ne '0')) {
        throw "Unexpected warmed query allocation at $($r.Profile)/$($r.Case)."
    }
    [pscustomobject]@{
        Scene=$r.Scene; Case=$r.Case; Profile=($r.Profile -replace '-public$'); Suite=$r.Suite; Mode=$r.Mode; RunCount=$r.Samples
        PublicNs=$r.Ns; DirectNs=$b.Ns; DeltaNs=([double]$r.Ns - [double]$b.Ns); Ratio=([double]$r.Ns / [double]$b.Ns)
        PublicMinNs=$r.MinWorkerNs; PublicMaxNs=$r.MaxWorkerNs; DirectMinNs=$b.MinWorkerNs; DirectMaxNs=$b.MaxWorkerNs
        PublicP95=$r.P95Ns; DirectP95=$b.P95Ns; PublicP99=$r.P99Ns; DirectP99=$b.P99Ns
        PublicBytes=$r.AllocatedBytes; DirectBytes=$b.AllocatedBytes; Checksum=$r.Checksum
    }
})
Write-Table $matched $out 'boundary-matched'
Write-Table @($matched | Select-Object Case,Profile,Suite,Mode,PublicBytes,DirectBytes) $out 'allocation'

$integrated = @(foreach ($worker in $raw.Workers | Where-Object Scene -eq integrated) {
    $case = $worker.Data.Cases[0]
    if (!$case.Work.Reclaimed -or $case.Work.CurrentReads -ne $case.Operations -or $case.Work.HistoricalReads -ne 65504) {
        throw "Incomplete integrated evidence at $($worker.Profile)."
    }
    [pscustomobject][ordered]@{
        Profile=$worker.Profile; Run=$worker.Run; ReaderCount=$case.Work.Readers; Publications=$case.Work.Publications
        CurrentReads=$case.Work.CurrentReads; HistoricalReads=$case.Work.HistoricalReads; WallMs=([double]$case.Work.WallNs/1e6)
        CpuMs=$case.Work.CpuMs; ReadersPerSecond=$case.Work.ReaderRequestsPerSecond; PublicationsPerSecond=$case.Work.PublicationsPerSecond
        ReadP95Ns=$case.Work.ReadP95Ns; ReadP99Ns=$case.Work.ReadP99Ns
        PublicationP95Ns=$case.Work.PublicationP95Ns; PublicationP99Ns=$case.Work.PublicationP99Ns
        ReaderAllocated=$case.Work.ReaderAllocated; WriterAllocated=$case.Work.WriterAllocated
        WriterBytesPerPublication=$case.Work.WriterBytesPerPublication
        Collections=($case.Work.Collections -join '/'); GcPauseMs=$case.Work.GcPauseMs; Reclaimed=$case.Work.Reclaimed
        CurrentBacking=$case.Memory.StructuralBytes; AdditionalHistory=$case.Work.AdditionalHistoryBytes
        StackRequest=$case.Work.RequestedStackBytes; PeakWorkingSet=$worker.Data.PeakWorkingSet
    }
})
Write-Table $integrated $out 'integrated-resources'

$protectedSummary = Import-Csv (Join-Path $protectedOut 'summary.csv')
$pairs = @(foreach ($r in $protectedSummary | Where-Object Profile -notlike 'frozen-*') {
    $base = @($protectedSummary | Where-Object { $_.Scene -eq $r.Scene -and $_.Case -eq $r.Case -and $_.Track -eq $r.Track -and
        $_.Size -eq $r.Size -and $_.Profile -eq ('frozen-' + $r.Profile) })
    if ($base.Count -ne 1 -or $base[0].Checksum -ne $r.Checksum) { throw "Unmatched protected application $($r.Profile)/$($r.Case)." }
    $b = $base[0]
    [pscustomobject]@{
        Track=$r.Track; Scene=$r.Scene; Size=$r.Size; Case=$r.Case; Profile=$r.Profile; H5Ns=$b.Ns; R18Ns=$r.Ns
        H5MinNs=$b.MinWorkerNs; H5MaxNs=$b.MaxWorkerNs; R18MinNs=$r.MinWorkerNs; R18MaxNs=$r.MaxWorkerNs
        H5Allocation=$b.AllocatedBytes; R18Allocation=$r.AllocatedBytes; Checksum=$r.Checksum
    }
})
Write-Table $pairs $protectedOut 'frozen-application-matched'
Copy-Item -LiteralPath (Join-Path $Integration 'independent-integration.json') -Destination $out -Force
$details = Get-Content -LiteralPath (Join-Path $out 'validation.json') -Raw | ConvertFrom-Json
Write-Json ([ordered]@{
    BoundaryAndIntegratedWorkers=$raw.Workers.Count; MatchedBoundaryCanonical=@($matched | Where-Object Suite -eq Application).Count
    MatchedBoundaryRuntime=@($matched | Where-Object Suite -eq Runtime).Count
    IntegratedWorkers=$integrated.Count; FrozenKernelWorkers=$details.ProtectedWorkers; FrozenKernelProofs=$details.ProtectedRows
    FrozenApplicationWorkers=$applications.Workers.Count; FrozenApplicationPairs=$pairs.Count
}) 'totals'
