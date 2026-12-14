[CmdletBinding()]
param(
    [ValidateSet('Cross','Sustained')] [string] $Mode,
    [string] $Manifest='benchmarks/ahff.3a-e.json',
    [string] $Output='artifacts/ahff.3a-e',
    [string] $Case,
    [ValidateRange(0,3)] [int] $Runs=0,
    [ValidateRange(0,120)] [int] $Seconds=0,
    [switch] $NoBuild
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
$manifestPath = (Resolve-Path -LiteralPath $Manifest).Path
$settings = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
if (!$Runs) { $Runs = $settings.Trials }
if ($Mode -eq 'Cross' -and $Seconds) { throw 'Seconds applies only to the sustained screen.' }
$suffix = $Mode.ToLowerInvariant()
$copy = Join-Path $out "$suffix-bin"
[IO.Directory]::CreateDirectory($copy) | Out-Null
$entries = [Collections.Generic.List[object]]::new()
$known = @{}

Push-Location -LiteralPath $root
try {
    if (!$NoBuild) {
        dotnet build SpatialLab.slnx -c Release --nologo
        if ($LASTEXITCODE) { throw 'Release build failed.' }
    }
    $compiled = 'benchmarks/Spatial.Benchmarks/bin/Release/net11.0'
    Get-ChildItem -LiteralPath $compiled -File | Where-Object Extension -in '.dll','.json' | ForEach-Object {
        Copy-Item -LiteralPath $_.FullName -Destination $copy -Force
    }
    $copiedManifest = Join-Path $copy 'protocol.json'
    Copy-Item -LiteralPath $manifestPath -Destination $copiedManifest -Force
    $binary = Join-Path $copy 'Spatial.Benchmarks.dll'
    $source = @(Get-ChildItem -Path src,fixtures,benchmarks/Spatial.Benchmarks -Recurse -File -Filter '*.cs' |
        Where-Object FullName -NotMatch '[\\/]obj[\\/]' | ForEach-Object {
            @{ Path=$_.FullName.Substring($root.Length+1).Replace('\','/'); SHA256=(Get-FileHash -LiteralPath $_.FullName).Hash }
    })
    $meta = [ordered]@{ Commit=(git rev-parse HEAD); Mode=$Mode; Runs=$Runs; SecondsOverride=$Seconds
        CaseFilter=$Case; Manifest=$settings; ManifestSHA256=(Get-FileHash -LiteralPath $copiedManifest).Hash
        Sdk=(dotnet --version); Cpu=(Get-CimInstance Win32_Processor | Select-Object -First 1 -ExpandProperty Name)
        OS=(Get-CimInstance Win32_OperatingSystem).Caption; StartedUtc=[DateTime]::UtcNow.ToString('o')
        BinarySha256=(Get-FileHash -LiteralPath $binary).Hash; SourceSha256=$source }
    $rows = @($settings.$Mode | Where-Object { !$Case -or $_.Id -eq $Case })
    if (!$rows.Count) { throw "Unknown $Mode case '$Case'." }

    function Worker($row, $run, $profile) {
        $start = [Diagnostics.ProcessStartInfo]::new()
        $start.FileName = (Get-Command dotnet -CommandType Application).Source
        $arguments = if ($Mode -eq 'Cross') { "$($row.Id) $profile" } else { "$($row.Id) $Seconds" }
        $start.Arguments = '"' + $binary + '" ahff.3a-e-' + $suffix + ' "' + $copiedManifest + '" ' + $arguments
        $start.WorkingDirectory = $root
        $start.UseShellExecute = $false
        $start.CreateNoWindow = $true
        $start.RedirectStandardOutput = $true
        $start.RedirectStandardError = $true
        foreach ($setting in $settings.Runtime.PSObject.Properties) {
            $start.EnvironmentVariables[$setting.Name] = $setting.Value
            $start.EnvironmentVariables.Remove($setting.Name.Replace('DOTNET_','COMPlus_'))
        }
        $worker = [Diagnostics.Process]::Start($start)
        $clock = [Diagnostics.Stopwatch]::StartNew()
        try {
            $stdout = $worker.StandardOutput.ReadToEndAsync()
            $stderr = $worker.StandardError.ReadToEndAsync()
            $budget = if ($Mode -eq 'Sustained') { [Math]::Max($row.Seconds,$Seconds) + 35 } else { 90 }
            while (!$worker.WaitForExit(200)) {
                $worker.Refresh()
                if ($clock.Elapsed.TotalSeconds -gt $budget -or $worker.WorkingSet64 -gt 1250MB) {
                    $worker.Kill()
                    throw "$($row.Id) exceeded the worker time or working-set bound."
                }
            }
            if ($worker.ExitCode) { throw "$($row.Id) $profile failed ($($worker.ExitCode)): $($stderr.Result)" }
            $data = $stdout.Result | ConvertFrom-Json
            if (!$data) { throw "No result from $($row.Id)." }
            if ($Mode -eq 'Cross') {
                if ($known.ContainsKey($row.Id) -and $known[$row.Id] -ne $data.Proof) { throw "Proof mismatch at $($row.Id) $profile." }
                $known[$row.Id] = $data.Proof
            }
            $entries.Add([pscustomobject][ordered]@{ Case=$row.Id; Run=$run; Profile=$profile
                WallSeconds=$clock.Elapsed.TotalSeconds; PeakBytes=$worker.PeakWorkingSet64; Data=$data })
            Write-Host "$run/$Runs | $Mode | $($row.Id) | $profile | $([Math]::Round($clock.Elapsed.TotalSeconds,2)) s"
        } finally { $worker.Dispose() }
    }

    try {
        for ($run=1; $run -le $Runs; $run++) {
            foreach ($row in $rows) {
                if ($Mode -eq 'Sustained') { Worker $row $run 'compressed'; continue }
                for ($i=0; $i -lt $row.Profiles.Count; $i++) {
                    Worker $row $run $row.Profiles[($i + $run - 1) % $row.Profiles.Count]
                }
            }
        }
    } finally {
        $report = [ordered]@{ Metadata=$meta; DistinctProofs=$known.Count; Workers=$entries }
        $path = Join-Path $out "$suffix.json"
        [IO.File]::WriteAllText($path, ($report | ConvertTo-Json -Depth 20), [Text.UTF8Encoding]::new($false))
        Write-Host $path
    }
} finally { Pop-Location }
