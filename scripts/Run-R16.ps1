[CmdletBinding()]
param(
    [ValidateSet('A', 'B', 'C', 'D', 'E', 'F', 'G', 'H', 'I', 'J', 'K', 'L', 'M', 'N', 'O', 'P', 'Q', 'R', 'S', 'U', 'V', 'X', 'Y', 'Z', 'AA', 'AB', 'AC', 'AD', 'AE', 'AF', 'AG', 'AH', 'AI', 'AJ', 'AK', 'AL', 'AM', 'AN', 'AO', 'AP', 'AQ', 'AR', 'AS','AT','AU')]
    [string[]] $Groups = @('A', 'B', 'C', 'D', 'E', 'F'),
    [ValidateRange(1, 12)] [int] $Runs = 3,
    [ValidateRange(64, 16384)] [int] $MemoryMiB = 1280,
    [ValidateRange(1024, 4194304)] [int] $MaxResidentBricks = 4194304,
    [ValidateRange(1, 3600)] [int] $WorkerSeconds = 180,
    [ValidateRange(1, 86400)] [int] $TotalSeconds = 720,
    [string] $ReportPath = 'artifacts/r1.6-campaign.json',
    [switch] $R17A,
    [switch] $R17B,
    [switch] $R17B2,
    [switch] $R17C,
    [switch] $R17D,
    [switch] $R17E,
    [switch] $R17F,
    [string[]] $Variants,
    [switch] $NoBuild,
    [switch] $R17F2,
    [switch] $R17E2,
    [switch] $R17B3,
    [switch] $R17G0,
    [switch] $R17G1,
    [switch] $R17G2,
    [switch] $R17G2A,
    [switch] $R17G2B,
    [switch] $R17G2C,
    [switch] $R17G3,
    [switch] $R17G3Native,
    [switch] $R17G3A,
    [switch] $R17G3B
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$checkpoint = 'R1.6'
$workerCommand = 'r1.6-worker'
$backends = @('BrickGrid', 'Octree', 'Wide64')
if ($R17A -or $R17B -or $R17B2 -or $R17C -or $R17D) {
    $checkpoint = 'R1.7A'
    $workerCommand = 'r1.7a-worker'
    $backends += @('OctreeIncremental', 'Wide64Incremental')
    if (!$PSBoundParameters.ContainsKey('Groups')) { $Groups += 'G' }
    if (!$PSBoundParameters.ContainsKey('MaxResidentBricks')) { $MaxResidentBricks = 131072 }
    if (!$PSBoundParameters.ContainsKey('ReportPath')) { $ReportPath = 'artifacts/r1.7a-campaign.json' }
    if ($R17B -or $R17B2 -or $R17C -or $R17D) {
        $checkpoint = 'R1.7B'
        $workerCommand = 'r1.7b-worker'
        $backends += @('Wide64Page1', 'Wide64Page2', 'Wide64Page2Entries')
        if (!$PSBoundParameters.ContainsKey('ReportPath')) { $ReportPath = 'artifacts/r1.7b-campaign.json' }
    }
} elseif ('G' -in $Groups) {
    throw 'Root-count and dirty-root sweeps require -R17A.'
}
if ($R17B2) {
    $checkpoint = 'R1.7B2'
    $workerCommand = 'r1.7b2-worker'
    $backends += @('Wide64Hash256', 'Wide64IncrementalHash256', 'Wide64Page2Hash64', 'Wide64Page2Hash256', 'Wide64Page2Spatial256')
    if (!$Variants) { $backends = @('BrickGrid', 'Wide64', 'Wide64Incremental', 'Wide64Page2', 'Wide64Page2Hash64', 'Wide64Page2Hash256', 'Wide64Page2Spatial256') }
    if (!$PSBoundParameters.ContainsKey('Groups')) { $Groups = @('A', 'B', 'C', 'D', 'F', 'G', 'J', 'K') }
    if (!$PSBoundParameters.ContainsKey('ReportPath')) { $ReportPath = 'artifacts/r1.7b2-campaign.json' }
}
if ($R17C) {
    $checkpoint = 'R1.7C'
    $workerCommand = 'r1.7c-worker'
    $backends += @('OctreeCompressed', 'Wide64Compressed', 'Wide64IncrementalHash256', 'Wide64CompressedHash256')
    if (!$Variants) { $backends = @('BrickGrid','Wide64','OctreeIncremental','OctreeCompressed','Wide64Incremental','Wide64Compressed') }
    if (!$PSBoundParameters.ContainsKey('Groups')) { $Groups = @('A','B','C','D','E','F','K','L','M') }
    if (!$PSBoundParameters.ContainsKey('ReportPath')) { $ReportPath = 'artifacts/r1.7c-campaign.json' }
}
if ($R17D) {
    $checkpoint = 'R1.7D'
    $workerCommand = 'r1.7d-worker'
    $matched = @('Wide64Incremental','Wide64IncrementalBvh','Wide64IncrementalUpper')
    $backends = $matched + @('Wide64IncrementalHash256','Wide64IncrementalHash256Bvh','Wide64IncrementalHash256Upper',
        'Wide64Compressed','Wide64CompressedBvh','Wide64CompressedUpper')
    if (!$Variants) { $backends = $matched }
    if (!$PSBoundParameters.ContainsKey('Groups')) { $Groups = @('A','D','N','O','P') }
    if (!$PSBoundParameters.ContainsKey('ReportPath')) { $ReportPath = 'artifacts/r1.7d-campaign.json' }
}
if ($R17E) {
    $checkpoint = 'R1.7E'
    $workerCommand = 'r1.7e-worker'
    $backends = @('OctreeIncremental','UniformSplit','UniformOverlay')
    if (!$PSBoundParameters.ContainsKey('Groups')) { $Groups = @('Q','R') }
    if (!$Variants -and 'S' -in $Groups) { $backends = @('UniformSplit','UniformOverlay') }
    if (!$PSBoundParameters.ContainsKey('ReportPath')) { $ReportPath = 'artifacts/r1.7e-campaign.json' }
}
if ($R17F) {
    $checkpoint = 'R1.7F'
    $workerCommand = 'r1.7f-worker'
    $modes = @('Scalar','Signs','Bits','Rows','Octants','Tables','Combined')
    $leaders = @($modes | ForEach-Object { "Wide64Incremental+$_" })
    $backends = @('Wide64Incremental','OctreeIncremental','BrickGrid','Wide64CompressedUpper','Wide64PageHash256','UniformOverlay')
    $backends = @(foreach ($layout in $backends) { foreach ($mode in $modes) { "$layout+$mode" } })
    if (!$Variants) { $backends = $leaders }
    if (!$PSBoundParameters.ContainsKey('Groups')) { $Groups = @('U','V','F') }
    if (!$PSBoundParameters.ContainsKey('ReportPath')) { $ReportPath = 'artifacts/r1.7f-campaign.json' }
}
if ($R17F2) {
    $checkpoint = 'R1.7F2'
    $workerCommand = 'r1.7f2-worker'
    $backends = @(foreach ($layout in @('OctreeIncremental','UniformOverlay')) {
        foreach ($mode in @('Disabled','Eager','Batched','OnDemand','CachedSnapshot','Cached','Hybrid')) { "$layout+$mode" }
    })
    if (!$PSBoundParameters.ContainsKey('Groups')) { $Groups = @('Y','Z') }
    if (!$PSBoundParameters.ContainsKey('ReportPath')) { $ReportPath = 'artifacts/r1.7f2-campaign.json' }
}
if ($R17E2) {
    $checkpoint = 'R1.7E2'
    $workerCommand = 'r1.7e2-worker'
    if (!$PSBoundParameters.ContainsKey('Groups')) { $Groups = @('AA') }
    if ($Groups -contains 'AB' -and $Groups.Count -ne 1) { throw 'Run the aggregate interaction matrix separately with -Groups AB.' }
    if ($Groups -contains 'AB') {
        $backends = @(foreach ($layout in 'OverlayEager', 'OverlayGrouped') {
            foreach ($policy in 'None', 'OnDemand', 'Batched', 'Cached', 'Eager') {
                if ($layout -eq 'OverlayEager' -or $policy -ne 'Eager') { "$layout+$policy" }
            }
        })
    } else {
        $backends = @('OctreeIncremental','SplitEager','OverlayEager','SplitRuns','OverlayRuns','SplitGrouped','OverlayGrouped','OverlayTransient','OverlayMaskSummary')
    }
    if (!$PSBoundParameters.ContainsKey('ReportPath')) {
        $ReportPath = if ('AB' -in $Groups) { 'artifacts/r1.7e2-aggregate.json' } else { 'artifacts/r1.7e2-campaign.json' }
    }
}
if ($R17B3) {
    $checkpoint = 'R1.7B3'
    $workerCommand = 'r1.7b3-worker'
    if (!$PSBoundParameters.ContainsKey('Groups')) { $Groups = @('AC','AE') }
    $backends = if ($Groups -contains 'AD') {
        if ($Groups.Count -ne 1) { throw 'Run the prepared consumer fixture separately with -Groups AD.' }
        @('Consumer')
    } else {
        @(foreach ($layout in 'Octree','Wide64') {
            foreach ($storage in 'Packed','Sibling','OneLevel','TwoLevels','ParentSeparate','ParentPacked','ParentTiled','ParentHybrid','Compressed') {
                "$layout+$storage"
            }
        })
    }
    if (!$Variants -and $Groups -notcontains 'AD') { $backends = @($backends | Where-Object { $_ -notlike '*+Compressed' }) }
    if (!$PSBoundParameters.ContainsKey('ReportPath')) {
        $ReportPath = if ($Groups -contains 'AD') { 'artifacts/r1.7b3-consumer.json' } else { 'artifacts/r1.7b3-campaign.json' }
    }
}
if ($R17G0) {
    $checkpoint = 'R1.7G0'
    $workerCommand = 'r1.7b3-worker'
    if (!$PSBoundParameters.ContainsKey('Groups')) { $Groups = @('AC','AE') }
    $backends = if ($Groups -contains 'AD') {
        if ($Groups.Count -ne 1) { throw 'Run prepared consumer checks separately with -Groups AD.' }
        @('Consumer')
    } else {
        @('Octree+Sibling','Octree+ParentPacked','Octree+ParentPackedFields',
            'Wide64+Sibling','Wide64+TwoLevels','Wide64+ParentSeparate','Wide64+ParentPacked','Wide64+ParentPackedFields','Wide64+ParentPackedPoints',
            'Wide64+ParentTiled','Wide64+ParentTiledFields','Wide64+ParentHybrid','Wide64+ParentHybridFields','Wide64+ParentHybridSingle')
    }
    if (!$PSBoundParameters.ContainsKey('ReportPath')) {
        $ReportPath = if ('AD' -in $Groups) { 'artifacts/r1.7g0-consumer.json' } else { 'artifacts/r1.7g0-campaign.json' }
    }
}
if ($R17G1) {
    $checkpoint = 'R1.7G1'
    $workerCommand = 'r1.7g1-worker'
    if (!$PSBoundParameters.ContainsKey('Groups')) { $Groups = @('AF') }
    $backends = @('Wide64+Sibling+Flat+Dda+Scalar', 'Wide64+Sibling+Hash256+Dda+Scalar',
        'Wide64+TwoLevels+Flat+Dda+Scalar', 'Wide64+TwoLevels+Hash256+Dda+Scalar',
        'Wide64+ParentPackedPoints+Flat+Dda+Scalar', 'Wide64+ParentPackedPoints+Hash256+Dda+Scalar')
    if (!$PSBoundParameters.ContainsKey('ReportPath')) { $ReportPath = 'artifacts/r1.7g1-campaign.json' }
}
if ($R17G2 -or $R17G2C -or $R17G3Native) {
    $R17G2 = $true
    $checkpoint = if ($R17G3Native) { 'R1.7G3-Native' } elseif ($R17G2C) { 'R1.7G2C' } else { 'R1.7G2' }
    $workerCommand = 'r1.7g2-worker'
    if (!$PSBoundParameters.ContainsKey('Groups')) { $Groups = @('AJ') }
    $backends = @('SplitEager+Scalar+None+1024','SplitGrouped+Scalar+None+1024','OverlayEager+Scalar+None+1024','OverlayGrouped+Scalar+None+1024')
    if (!$PSBoundParameters.ContainsKey('ReportPath')) { $ReportPath = "artifacts/$($checkpoint.ToLowerInvariant())-campaign.json" }
}
if ($R17G2A -or $R17G2B -or $R17G3 -or $R17G3A -or $R17G3B) {
    $checkpoint = if ($R17G3B) { 'R1.7G3B' } elseif ($R17G3A) { 'R1.7G3A' } elseif ($R17G3) { 'R1.7G3' } elseif ($R17G2B) { 'R1.7G2B' } else { 'R1.7G2A' }
    $workerCommand = 'r1.7g1-worker'
    if (!$PSBoundParameters.ContainsKey('Groups')) { $Groups = @('AO') }
    $backends = @('Wide64+Sibling+Flat+Dda+Scalar','Wide64+Compressed+Flat+Dda+Scalar',
        'Wide64+ParentPackedPoints+Flat+Dda+Scalar','Wide64+ParentCompressed+Flat+Dda+Scalar','Wide64+ParentCompressedSingle+Flat+Dda+Scalar')
    if ($R17G2B -or $R17G3 -or $R17G3A -or $R17G3B) { $backends += 'Wide64+TwoLevels+Flat+Dda+Scalar','Wide64+UpperCompressedPages+Flat+Dda+Scalar' }
    if (!$PSBoundParameters.ContainsKey('ReportPath')) { $ReportPath = "artifacts/$($checkpoint.ToLowerInvariant())-campaign.json" }
}
$matchedExplicit = $R17G1 -or $R17G2A -or $R17G2B -or $R17G3 -or $R17G3A -or $R17G3B
if ($Variants) {
    foreach ($variant in $Variants) {
        if ($R17G2) {
            if ($variant -cnotmatch '^[A-Za-z0-9]+\+[A-Za-z]+\+[A-Za-z]+\+[0-9]+$') { throw "Invalid $checkpoint variant $variant" }
        } elseif ($matchedExplicit) {
            $pattern = if ($R17G3A -or $R17G3B) { '^(Wide64|Octree)(\+[A-Za-z0-9]+){4}(\+(DirectRoots|Track|Handoff))?$' }
                elseif ($R17G3) { '^(Wide64|Octree)(\+[A-Za-z0-9]+){4}(\+DirectRoots)?$' } else { '^(Wide64|Octree)(\+[A-Za-z0-9]+){4}$' }
            if ($variant -cnotmatch $pattern) { throw "Invalid $checkpoint variant $variant" }
        } elseif ($variant -cnotin $backends) { throw "Unknown $checkpoint variant $variant" }
    }
    $backends = $Variants
}
$backends = @($backends)
$records = [Collections.Generic.List[object]]::new()
$report = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($ReportPath)
[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($report)) | Out-Null
Push-Location -LiteralPath $root
try {
    if (!$NoBuild) {
        & dotnet build benchmarks/Spatial.Benchmarks/Spatial.Benchmarks.csproj -c Release --nologo
        if ($LASTEXITCODE -ne 0) { throw 'Benchmark build failed.' }
    }
    $dll = (Resolve-Path 'benchmarks/Spatial.Benchmarks/bin/Release/net11.0/Spatial.Benchmarks.dll').Path
    $files = @(Get-ChildItem -Path src/Spatial.Core, fixtures, benchmarks/Spatial.Benchmarks -File -Recurse -Filter '*.cs' |
        Where-Object FullName -NotMatch '[\\/]obj[\\/]' | Sort-Object FullName)
    $cpu = Get-CimInstance Win32_Processor | Select-Object -First 1
    $hardware = Get-CimInstance Win32_ComputerSystem
    $os = Get-CimInstance Win32_OperatingSystem
    $source = foreach ($file in $files) {
        [ordered]@{ Path = $file.FullName.Substring($root.Length + 1).Replace('\', '/')
            Sha256 = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash }
    }
    $metadata = [ordered]@{
        Schema = 2; Checkpoint = $checkpoint; StartedUtc = [DateTime]::UtcNow.ToString('o')
        CommitAtRun = (& git rev-parse HEAD); SourceSha256 = @($source)
        Configuration = 'Release'; TieredCompilation = $false; Sdk = (& dotnet --version)
        Cpu = $cpu.Name; L2KiB = $cpu.L2CacheSize; L3KiB = $cpu.L3CacheSize
        PhysicalMemoryBytes = $hardware.TotalPhysicalMemory; OS = $os.Caption; OSBuild = $os.BuildNumber
        RepeatCount = $Runs; Groups = $Groups
        Bounds = @{ MemoryMiB = $MemoryMiB; MaxResidentBricks = $MaxResidentBricks
            WorkerSeconds = $WorkerSeconds; TotalSeconds = $TotalSeconds }
    }
    $campaign = [Diagnostics.Stopwatch]::StartNew()
    $seen = @{}
    $caseCounts = @{}
    $hasFailure = $false
    for ($run = 1; $run -le $Runs; $run++) {
        foreach ($group in $Groups) {
            # Rotate ordering between runs to avoid consistently putting one backend first.
            for ($offset = 0; $offset -lt $backends.Count; $offset++) {
                $backend = $backends[($run - 1 + $offset) % $backends.Count]
                if ($campaign.Elapsed.TotalSeconds -ge $TotalSeconds) {
                    $records.Add([ordered]@{ Run = $run; Group = $group; Backend = $backend; Status = 'SkippedTotalTimeLimit' })
                    continue
                }
                $start = [Diagnostics.ProcessStartInfo]::new()
                $start.FileName = (Get-Command dotnet -CommandType Application).Source
                $start.Arguments = ('"{0}" {1} {2} {3} {4} {5}' -f $dll, $workerCommand, $group, $backend, $MemoryMiB, $MaxResidentBricks)
                $start.WorkingDirectory = $root
                $start.UseShellExecute = $false
                $start.CreateNoWindow = $true
                $start.RedirectStandardOutput = $true
                $start.RedirectStandardError = $true
                $start.EnvironmentVariables['DOTNET_TieredCompilation'] = '0'
                $worker = [Diagnostics.Process]::Start($start)
                $watch = [Diagnostics.Stopwatch]::StartNew()
                $stop = $null
                try {
                    $stdout = $worker.StandardOutput.ReadToEndAsync()
                    $stderr = $worker.StandardError.ReadToEndAsync()
                    while (!$worker.WaitForExit(100)) {
                        try {
                            $worker.Refresh()
                            if ($worker.WorkingSet64 -gt $MemoryMiB * 1MB) { $stop = 'CappedWorkingSet' }
                        } catch [InvalidOperationException] {
                            if (!$worker.HasExited) { throw }
                        }
                        if ($watch.Elapsed.TotalSeconds -ge $WorkerSeconds) { $stop = 'CappedWorkerTime' }
                        if ($campaign.Elapsed.TotalSeconds -ge $TotalSeconds) { $stop = 'CappedTotalTime' }
                        if ($stop) {
                            try { $worker.Kill() } catch [InvalidOperationException] { if (!$worker.HasExited) { throw } }
                            break
                        }
                    }
                    $worker.WaitForExit()
                    $record = [ordered]@{ Run = $run; Group = $group; Backend = $backend; Status = 'Passed'
                        Seconds = [Math]::Round($watch.Elapsed.TotalSeconds, 3) }
                    if ($stop) {
                        $record.Status = $stop
                    } elseif ($worker.ExitCode -ne 0) {
                        $record.Status = 'Failed'
                        $record.Error = $stderr.Result
                        $hasFailure = $true
                    } else {
                        $record.Data = $stdout.Result | ConvertFrom-Json
                        if ($record.Data.ProcessPeakWorkingSetBytes -gt $MemoryMiB * 1MB) {
                            $record.Status = 'ExceededPeakWorkingSet'
                        } else {
                            if ($matchedExplicit) {
                                $caseCount = @($record.Data.Cases).Count
                                if ($caseCount -eq 0 -or ($caseCounts.ContainsKey($group) -and $caseCounts[$group] -ne $caseCount)) {
                                    throw "Unmatched fixture count for $group/$backend."
                                }
                                $caseCounts[$group] = $caseCount
                            }
                            foreach ($case in $record.Data.Cases) {
                                # Capped queries may legitimately produce different proofs. Keep their checksum per backend.
                                $sourceBackend = if ($R17E -and $case.Case -match '-capped-') { if ($backend -like 'Uniform*') { 'native' } else { 'explicit' } }
                                    elseif ($R17G2 -and $group -eq 'AK' -and $case.Case -match '-(capped|budget)$') {
                                        if ($backend -like 'Split*') {'split'} elseif ($backend -like 'Overlay*') {'overlay'} else {($backend -split '\+')[0]}
                                    }
                                    elseif (($R17G3 -or $R17G3A) -and $group -eq 'D' -and $case.Case -match '^(classification|ray)-(cap|budget)') {
                                        ($backend -split '\+')[0]
                                    }
                                    elseif ($matchedExplicit -or $R17G2) { 'shared' }
                                    elseif ($R17F -or $R17F2 -or (($R17B3 -or $R17G0) -and $group -in @('AC','AE','D','V'))) { ($backend -split '\+')[0] }
                                    elseif ($R17D) { $backend -replace '(Bvh|Upper)$' -replace '(Hash64|Hash256|Spatial256)$' }
                                    elseif ($group -in @('D', 'L')) { $backend -replace '(Hash64|Hash256|Spatial256)$' -replace '(Incremental|Compressed|Page1|Page2|Page2Entries)$' }
                                    else { 'shared' }
                                $key = "$group/$sourceBackend/$($case.Case)/$($case.Axis)"
                                $fingerprint = if ($matchedExplicit -or $R17G2) { "$($case.Checksum)/$($case.Operations)" } else { $case.Checksum }
                                if ($seen.ContainsKey($key) -and $seen[$key] -ne $fingerprint) {
                                    $record.Status = 'Failed'
                                    $record.Error = "Checksum mismatch at $key"
                                    $hasFailure = $true
                                    break
                                }
                                $seen[$key] = $fingerprint
                            }
                        }
                    }
                    $records.Add($record)
                    Write-Host "Run $run | $group | $backend | $($record.Status) | $($record.Seconds) s"
                    if ($record.Error) { Write-Host $record.Error }
                } finally {
                    if (!$worker.HasExited) { $worker.Kill() }
                    $worker.Dispose()
                }
            }
        }
    }

    $output = [ordered]@{ Metadata = $metadata; Seconds = [Math]::Round($campaign.Elapsed.TotalSeconds, 3); Workers = $records }
    [IO.File]::WriteAllText($report, ($output | ConvertTo-Json -Depth 40 -Compress) + [char]10, [Text.UTF8Encoding]::new($false))
    Write-Output $report
    if ($hasFailure) { throw 'Campaign correctness or execution failure. See worker records in the report.' }
} finally {
    Pop-Location
}
