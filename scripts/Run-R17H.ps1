[CmdletBinding()]
param(
    [string] $Manifest = 'benchmarks/r1.7h-jobs.json',
    [ValidateSet('Screen','Application','Runtime','Sustained','Collision')] [string[]] $Suite = @('Application','Runtime','Sustained'),
    [ValidateRange(1,12)] [int] $Runs = 3,
    [string] $ReportPath = 'artifacts/r1.7h-workers.json',
    [string] $FrozenCheckout,
    [hashtable] $FrozenLineage = @{},
    [switch] $NoBuild
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$output = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($ReportPath)
$jobs = Get-Content -LiteralPath $Manifest -Raw | ConvertFrom-Json
Push-Location -LiteralPath $root
try {
    if (!$NoBuild) {
        dotnet build SpatialLab.slnx -c Release --nologo
        if($LASTEXITCODE) { throw 'Release build failed.' }
    }
    $compiled = (Resolve-Path 'benchmarks/Spatial.Benchmarks/bin/Release/net11.0').Path
    $binaryDirectory = Join-Path ([IO.Path]::GetDirectoryName($output)) ([IO.Path]::GetFileNameWithoutExtension($output) + '-bin')
    [IO.Directory]::CreateDirectory($binaryDirectory) | Out-Null
    Get-ChildItem -LiteralPath $compiled -File | Where-Object Extension -in '.dll','.json' | ForEach-Object {
        Copy-Item -LiteralPath $_.FullName -Destination $binaryDirectory -Force
    }
    $dll = Join-Path $binaryDirectory 'Spatial.Benchmarks.dll'
    $frozenDll = $null
    if ($FrozenCheckout) {
        $frozenCommit = git -C $FrozenCheckout rev-parse HEAD
        if ($LASTEXITCODE -ne 0 -or $frozenCommit -ne $jobs.Baseline) { throw 'Frozen checkout does not match the manifest.' }
        $frozenDll = (Resolve-Path (Join-Path $FrozenCheckout 'benchmarks/Spatial.Benchmarks/bin/Release/net11.0/Spatial.Benchmarks.dll')).Path
    }
    $lineage = @{}
    foreach ($name in $FrozenLineage.Keys) {
        $path = $FrozenLineage[$name]
        $revision = git -C $path rev-parse HEAD
        if ($LASTEXITCODE -or !$jobs.Lineage.$name -or $revision -ne $jobs.Lineage.$name) {
            throw "Frozen $name checkout does not match the manifest."
        }
        $lineage[$name] = @{
            Commit = $revision
            Dll = (Resolve-Path (Join-Path $path 'benchmarks/Spatial.Benchmarks/bin/Release/net11.0/Spatial.Benchmarks.dll')).Path
        }
    }
    $entries = [Collections.Generic.List[object]]::new()
    $known = @{}
    $clock = [Diagnostics.Stopwatch]::StartNew()
    $sourceRoots = @('src/Spatial.Core','fixtures','benchmarks/Spatial.Benchmarks')
    if (Test-Path -LiteralPath 'src/Spatial.Wind') { $sourceRoots += 'src/Spatial.Wind' }
    if (Test-Path -LiteralPath 'src/Spatial.Flow') { $sourceRoots += 'src/Spatial.Flow' }
    $source = @(Get-ChildItem -Path $sourceRoots -Recurse -File -Filter '*.cs' |
        Where-Object FullName -NotMatch '[\\/]obj[\\/]' | ForEach-Object {
        @{ Path=$_.FullName.Substring($root.Length+1).Replace('\','/'); SHA256=(Get-FileHash -LiteralPath $_.FullName).Hash }
    })

    function Worker($track,$scene,$size,$profile,$mode,$run,$arguments) {
        $start = [Diagnostics.ProcessStartInfo]::new()
        $start.FileName = (Get-Command dotnet -CommandType Application).Source
        $binary = $dll
        $build = 'Current'
        if ($profile.Contains(':')) {
            $name, $selected = $profile.Split(':',2)
            if (!$lineage.ContainsKey($name)) { throw "Supply frozen lineage for $profile." }
            $binary = $lineage[$name].Dll
            $build = $lineage[$name].Commit
            $arguments[2] = $selected
        } elseif ($profile.StartsWith('frozen-')) {
            if (!$frozenDll) { throw "Supply -FrozenCheckout for $profile." }
            $binary = $frozenDll
            $arguments[2] = $profile.Substring(7)
            $build = $frozenCommit
        }
        $start.Arguments = '"' + $binary + '" ' + ($arguments -join ' ')
        $start.WorkingDirectory = $root
        $start.UseShellExecute = $false
        $start.CreateNoWindow = $true
        $start.RedirectStandardOutput = $true
        $start.RedirectStandardError = $true
        $tiering = if($mode -eq 'TieredPgo') { '1' } else { '0' }
        $start.EnvironmentVariables['DOTNET_TieredCompilation'] = $tiering
        $start.EnvironmentVariables['DOTNET_TieredPGO'] = $tiering
        $record = [ordered]@{ Track=$track; Scene=$scene; Size=$size; Profile=$profile; Build=$build; Suite=$activeSuite; RuntimeMode=$mode; Run=$run; Status='Passed' }
        if ($clock.Elapsed.TotalSeconds -ge $jobs.Limits.TotalSeconds) {
            $record.Status = 'CappedTotalTime'
            $entries.Add($record)
            return
        }
        $process = [Diagnostics.Process]::Start($start)
        $timer = [Diagnostics.Stopwatch]::StartNew()
        try {
            $stdout = $process.StandardOutput.ReadToEndAsync()
            $stderr = $process.StandardError.ReadToEndAsync()
            while (!$process.WaitForExit(100)) {
                $process.Refresh()
                if ($process.WorkingSet64 -gt $jobs.Limits.WorkingSetMiB * 1MB) { $record.Status = 'CappedWorkingSet' }
                if ($timer.Elapsed.TotalSeconds -ge $jobs.Limits.WorkerSeconds) { $record.Status = 'CappedWorkerTime' }
                if ($record.Status -ne 'Passed') {
                    if (!$process.HasExited) { $process.Kill() }
                    break
                }
            }
            $process.WaitForExit()
            $record.Seconds = [Math]::Round($timer.Elapsed.TotalSeconds, 3)
            if ($record.Status -eq 'Passed') {
                if ($process.ExitCode -ne 0) {
                    $record.Status = 'Failed'
                    $record.Error = $stderr.Result
                } else {
                    $record.Data = $stdout.Result | ConvertFrom-Json
                    if ($track -eq 'sustained') {
                        $fingerprint = "$($record.Data.OracleHash)/$($record.Data.Operations)/$($record.Data.Publications)"
                        if (($known.ContainsKey('sustained') -and $known.sustained -ne $fingerprint) -or !$record.Data.RetiredSnapshotCollected) {
                            throw 'Sustained proof or reclamation mismatch.'
                        }
                        $known.sustained = $fingerprint
                    } else {
                        foreach ($case in $record.Data.Cases) {
                            $key = "$track/$scene/$size/$($case.Job)/$($case.Case)"
                            $fingerprint = "$($case.Checksum)/$($case.Operations)"
                            if ($known.ContainsKey($key) -and $known[$key] -ne $fingerprint) { throw "Unmatched result $key." }
                            $known[$key] = $fingerprint
                        }
                    }
                }
            }
        } finally {
            if (!$process.HasExited) {$process.Kill()}
            $process.Dispose()
        }
        $entries.Add($record)
        Write-Host "$run | $mode | $track $scene $size | $profile | $($record.Status) | $($record.Seconds) s"
        if ($record.Error) { Write-Host $record.Error }
    }

    for ($run=0; $run -lt $Runs; $run++) {
        if ($Suite -contains 'Application' -or $Suite -contains 'Screen') {
            $activeSuite = 'Application'
            foreach ($entry in $jobs.Campaign) {
                $sizes = if($Suite -contains 'Application') { $entry.Sizes } else { $entry.Sizes | Select-Object -First 1 }
                foreach ($size in $sizes) {
                    for ($i=0; $i -lt $entry.Profiles.Count; $i++) {
                        $profile = $entry.Profiles[($run+$i) % $entry.Profiles.Count]
                        Worker $entry.Track $entry.Scene $size $profile 'TieringOff' ($run+1) @('r1.7h-worker',$entry.Track,$profile,$size,$entry.Scene)
                    }
                }
            }
        }
        if ($Suite -contains 'Runtime') {
            $activeSuite = 'Runtime'
            $modes = if ($run % 2 -eq 0) { 'TieringOff','TieredPgo' } else { 'TieredPgo','TieringOff' }
            foreach ($entry in $jobs.Runtime) {
                for ($i=0; $i -lt $entry.Profiles.Count; $i++) {
                    $profile = $entry.Profiles[($run+$i) % $entry.Profiles.Count]
                    foreach ($mode in $modes) {
                        Worker $entry.Track $entry.Scene $entry.Size $profile $mode ($run+1) @('r1.7h-worker',$entry.Track,$profile,$entry.Size,$entry.Scene)
                    }
                }
            }
        }
        if ($Suite -contains 'Sustained') {
            $activeSuite = 'Sustained'
            $s = $jobs.Sustained
            for ($i=0; $i -lt $s.Profiles.Count; $i++) {
                $profile = $s.Profiles[($run+$i) % $s.Profiles.Count]
                Worker 'sustained' $s.Profile $s.Roots $profile 'TieringOff' ($run+1) @('r1.7g3b-integrated',$profile,$s.Profile,$s.Readers,$s.Batches,$s.Roots,$s.Demand,$s.Held,$s.Hz)
            }
        }
        if ($Suite -contains 'Collision') {
            $activeSuite = 'Collision'
            $c = $jobs.Collision
            for ($i=0; $i -lt $c.Profiles.Count; $i++) {
                $profile = $c.Profiles[($run+$i) % $c.Profiles.Count]
                Worker 'collision' 'objects' $c.Size $profile 'TieringOff' ($run+1) @('r1.7h-worker','collision',$profile,$c.Size,'objects')
            }
        }
    }

    $metadata = [ordered]@{ Checkpoint=$jobs.Checkpoint; Baseline=$jobs.Baseline; Commit=(git rev-parse HEAD); SourceSha256=$source;
        Configuration='Release'; Sdk=(dotnet --version); Cpu=(Get-CimInstance Win32_Processor|Select-Object -First 1).Name;
        OS=(Get-CimInstance Win32_OperatingSystem).Caption; Limits=$jobs.Limits; Suite=$Suite; Runs=$Runs }
    [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($output)) | Out-Null
    $report = [ordered]@{ Metadata=$metadata; Manifest=$jobs; DistinctProofs=$known.Count; Workers=$entries }
    [IO.File]::WriteAllText($output, ($report | ConvertTo-Json -Depth 35 -Compress) + [char]10, [Text.UTF8Encoding]::new($false))
    Write-Output $output
    if (@($entries | Where-Object Status -eq 'Failed').Count) { throw 'Application workers failed.' }
} finally { Pop-Location }
