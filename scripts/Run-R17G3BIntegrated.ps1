[CmdletBinding()]
param([string] $ReportPath = 'artifacts/r1.7g3b-integrated.json')

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$dll = Join-Path $root 'benchmarks/Spatial.Benchmarks/bin/Release/net11.0/Spatial.Benchmarks.dll'
$page = 'Wide64+TwoLevels+Flat+Dda+Scalar'
$packed = 'Wide64+ParentPackedPoints+Flat+Dda+Scalar'
$sibling = 'Wide64+Compressed+Flat+Dda+Scalar'
$upper = 'Wide64+UpperCompressedPages+Flat+Dda+Scalar+Handoff'
$column = 'Wide64+ParentCompressedSingle+Flat+Dda+Scalar+Handoff'
$routed = 'Wide64+UpperCompressedPages+Hash256+Midpoint+Scalar+Handoff'
$native = 'NativePacked+Scalar'
$cases = @(
    @{ Profile='Idle'; Readers=1; Batches=4096; Roots=128; Demand=0; Held=0; Hz=0; Variants=@($page,$native) },
    @{ Profile='Local'; Readers=1; Batches=4096; Roots=16; Demand=0; Held=2; Hz=0; Variants=@($page,$upper,$native) },
    @{ Profile='Local'; Readers=1; Batches=4096; Roots=16; Demand=8; Held=2; Hz=0; Variants=@($page,$upper,$native) },
    @{ Profile='Distributed'; Readers=2; Batches=4096; Roots=1024; Demand=16; Held=8; Hz=0; Variants=@($page,$routed,$column) },
    @{ Profile='Mixed'; Readers=4; Batches=65536; Roots=256; Demand=128; Held=8; Hz=0; Variants=@($page,$routed,$native) },
    @{ Profile='Mixed'; Readers=4; Batches=8192; Roots=256; Demand=64; Held=8; Hz=60; Variants=@($page,$routed) },
    @{ Profile='Observed'; Readers=4; Batches=8192; Roots=256; Demand=64; Held=8; Hz=0; Variants=@($native) }
)
foreach ($readers in 1,2,4,8) {
    $cases += @{ Profile='ReadHeavy'; Readers=$readers; Batches=4096; Roots=128; Demand=64; Held=2; Hz=0; Variants=@($page,$upper) }
}
$runtime = @{ Profile='Mixed'; Readers=2; Batches=32768; Roots=128; Demand=64; Held=8; Hz=0;
    Variants=@($page,$packed,$sibling,$upper,$column,$native) }

function Measure-Kernel($case, [string] $variant, [string] $mode, [int] $run) {
    $env:DOTNET_TieredCompilation = if ($mode -eq 'TieredPgo') { '1' } else { '0' }
    $env:DOTNET_TieredPGO = $env:DOTNET_TieredCompilation
    $json = & dotnet $dll r1.7g3b-integrated $variant $case.Profile $case.Readers $case.Batches $case.Roots $case.Demand $case.Held $case.Hz
    if ($LASTEXITCODE) { throw "Failed integrated worker $variant/$($case.Profile)/$mode." }
    $data = $json | ConvertFrom-Json
    if ($data.Operations -ne ($case.Readers * $case.Batches * $case.Demand) -or $data.RetiredSnapshotCollected -eq $false) {
        throw "Integrated validation failed for $variant/$($case.Profile)/$mode."
    }
    Write-Host "Integrated $run | $mode | $($case.Profile) | $($case.Readers) readers | $variant | $([math]::Round($data.Seconds,2)) s"
    [ordered]@{ Run=$run; RuntimeMode=$mode; Data=$data }
}

$tiering = $env:DOTNET_TieredCompilation
$pgo = $env:DOTNET_TieredPGO
try {
    $workers = @(for ($run = 0; $run -lt 2; $run++) {
        foreach ($case in $cases) {
            for ($i = 0; $i -lt $case.Variants.Count; $i++) {
                Measure-Kernel $case $case.Variants[($i + $run) % $case.Variants.Count] 'TieringOff' ($run + 1)
            }
        }
        $modes = if ($run -eq 0) { 'TieringOff','TieredPgo' } else { 'TieredPgo','TieringOff' }
        for ($i = 0; $i -lt $runtime.Variants.Count; $i++) {
            foreach ($mode in $modes) { Measure-Kernel $runtime $runtime.Variants[($i + $run) % $runtime.Variants.Count] $mode ($run + 1) }
        }
    })
} finally {
    $env:DOTNET_TieredCompilation = $tiering
    $env:DOTNET_TieredPGO = $pgo
}

$known = @{}
foreach ($worker in $workers) {
    $data = $worker.Data
    $key = $data.Settings | ConvertTo-Json -Compress
    $fingerprint = "$($data.Operations)/$($data.Publications)/$($data.OracleHash)"
    if ($known.ContainsKey($key) -and $known[$key] -ne $fingerprint) { throw "Unmatched integrated trace $key." }
    $known[$key] = $fingerprint
}
$source = Get-ChildItem -Path (Join-Path $root 'src/Spatial.Core'),(Join-Path $root 'fixtures'),(Join-Path $root 'benchmarks/Spatial.Benchmarks') -File -Recurse -Filter '*.cs' |
    Where-Object FullName -NotMatch '[\\/]obj[\\/]' | ForEach-Object {
        @{ Path=$_.FullName.Substring($root.Length + 1).Replace('\','/'); Sha256=(Get-FileHash -LiteralPath $_.FullName).Hash }
    }
$metadata = [ordered]@{ Checkpoint='R1.7G3B'; StartedAtCommit=(git -C $root rev-parse HEAD); SourceSha256=@($source);
    Configuration='Release'; Sdk=(dotnet --version); Cpu=(Get-CimInstance Win32_Processor | Select-Object -First 1).Name;
    OS=(Get-CimInstance Win32_OperatingSystem).Caption; EmittedUtc=[DateTime]::UtcNow.ToString('o') }
$output = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($ReportPath)
[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($output)) | Out-Null
$report = [ordered]@{ Metadata=$metadata; ValidatedConfigurations=$known.Count; Workers=$workers }
[IO.File]::WriteAllText($output, ($report | ConvertTo-Json -Depth 35 -Compress) + [char]10, [Text.UTF8Encoding]::new($false))
Write-Output $output
