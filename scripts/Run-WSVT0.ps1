[CmdletBinding()]
param(
    [ValidateSet('A','B','C','D','E')] [string] $Stage = 'A',
    [string] $Manifest = 'benchmarks/wsvt.0.json',
    [string] $Output = 'artifacts/wsvt.0',
    [string[]] $Only = @(),
    [switch] $Repeat,
    [switch] $NoBuild
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Push-Location -LiteralPath $root
try {
    $manifestPath = (Resolve-Path -LiteralPath $Manifest).Path
    $settings = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
    $folder = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
    [IO.Directory]::CreateDirectory($folder) | Out-Null
    if (!$NoBuild) {
        dotnet build benchmarks/Spatial.Benchmarks/Spatial.Benchmarks.csproj -c Release --nologo
        if ($LASTEXITCODE) { throw 'Build failed.' }
    }
    $dll = (Resolve-Path 'benchmarks/Spatial.Benchmarks/bin/Release/net11.0/Spatial.Benchmarks.dll').Path
    $shortProfiles = @('compact','w1','w2')
    $jobs = switch ($Stage) {
        A {
            foreach ($name in 'A1','A2-brick','A2-page','A2-pages','A3','A4','A4-churn','A5-16','A5-1024','A5-16384','A6-noop','A6-cancel','A6-coverage') {
                $primary = $name -eq 'A1' -or $name.StartsWith('A2')
                $profiles = if ($primary) { $shortProfiles + @('w1-base','w2-base') } elseif ($name.StartsWith('A4') -or $name.StartsWith('A6')) { $shortProfiles + @('uniform') } else { $shortProfiles }
                $history = if ($name.StartsWith('A6')) { @(0) } else { @(0,8) }
                foreach ($held in $history) { @{ Name=$name; Held=$held; Profiles=$profiles; Runs=$(if ($primary) { $settings.Workers } else { $settings.SupplementalWorkers }) } }
            }
        }
        B {
            foreach ($name in 'B1-coherent','B1-shuffled','B2-1024','B2-16384','B3-1','B3-8','B3-64','B3-128','B3-256','B3-384','B3-512','B3-coverage','B4-cluster','B4-surface','B4-isolated','B5-empty','B5-full','B5-coverage','B6-16','B6-1024','B6-16384','B-sandbox') {
                $primary = $name -in 'B1-coherent','B2-1024','B-sandbox'
                $profiles = if ($name.StartsWith('B5')) { $shortProfiles + @('uniform') } else { $shortProfiles + @('lean') }
                @{ Name=$name; Held=0; Profiles=$profiles; Runs=$(if ($primary) { $settings.Workers } else { $settings.SupplementalWorkers }) }
            }
        }
        C {
            foreach ($name in 'R1','R2','R3','R4-32','R4-1024','R4-16384','R5-coherent','R5-shuffled','R6','R7') {
                $primary = $name -in 'R1','R3','R7'
                @{ Name=$name; Held=0; Profiles=$shortProfiles + @('lean','w1-t0','w1-t1','w2-t0','w2-t1'); Runs=$(if ($primary) { $settings.Workers } else { $settings.SupplementalWorkers }) }
            }
        }
        D {
            foreach ($name in 'Q1','Q2','M1','M2','M3','M4') {
                $primary = $name -in 'Q1','M2','M3'
                $profiles = if ($name -eq 'M1') { $shortProfiles + @('uniform') } else { $shortProfiles }
                @{ Name=$name; Held=0; Profiles=$profiles; Runs=$(if ($primary) {$settings.Workers} else {$settings.SupplementalWorkers}) }
            }
            @{ Name='B-sandbox-history'; Held=8; Profiles=$shortProfiles; Runs=$settings.Workers }
        }
        E {
            foreach ($held in 0,8) { @{ Name='E-paced'; Held=$held; Profiles=@('compact','w2'); Runs=1 } }
            @{ Name='E-pressure'; Held=8; Profiles=@('compact','w2'); Runs=1 }
        }
    }
    $proofs = @{}
    $workers = [Collections.Generic.List[object]]::new()
    foreach ($job in $jobs) {
        if ($Only.Count -and $job.Name -notin $Only) { continue }
        $profiles = @($job.Profiles)
        $runs = if ($Repeat) { $settings.Workers } else { $job.Runs }
        if ($Repeat) { [array]::Reverse($profiles) }
        for ($run = 0; $run -lt $runs; $run++) {
            for ($offset = 0; $offset -lt $profiles.Count; $offset++) {
                $profile = $profiles[($run+$offset) % $profiles.Count]
                $payload = & dotnet $dll wsvt-worker $manifestPath $job.Name $profile $job.Held
                if ($LASTEXITCODE) { throw "$($job.Name) $profile worker failed." }
                $row = ($payload -join "`n") | ConvertFrom-Json
                $key = "$($job.Name)/$($job.Held)"
                if ($null -ne $row.Result.Proof) {
                    if ($proofs.ContainsKey($key) -and $proofs[$key] -ne $row.Result.Proof) { throw "$key mismatched proof for $profile." }
                    $proofs[$key] = $row.Result.Proof
                }
                $workers.Add($row)
                Write-Host "$($job.Name) / $($job.Held) / $profile / $($run + 1) passed"
            }
        }
    }
    $suffix = if ($Repeat) { '-repeat' } else { '' }
    $path = Join-Path $folder "$Stage$suffix.json"
    $metadata = [ordered]@{ Fixture = $settings; ManifestSha256 = (Get-FileHash -LiteralPath $manifestPath).Hash; AssemblySha256 = (Get-FileHash -LiteralPath $dll).Hash; DistinctProofs = $proofs.Count; Workers = $workers }
    [IO.File]::WriteAllText($path, ($metadata | ConvertTo-Json -Depth 20 -Compress))
    Write-Host $path
} finally { Pop-Location }
