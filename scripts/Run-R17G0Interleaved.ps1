[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string[]] $Checkout,
    [Parameter(Mandatory)] [string[]] $Label,
    [switch] $CompositionWorker,
    [switch] $G3AWorker,
    [switch] $NativeWorker,
    [switch] $GroupedWorker,
    [switch] $PreparedWorker,
    [switch] $UniformWorker,
    [ValidateRange(2, 12)] [int] $Runs = 4,
    [ValidateSet('A', 'D', 'F', 'I', 'Q', 'R', 'AA', 'AC', 'AD', 'AE', 'AF', 'AI', 'AK','AL','AN','AO', 'AP', 'AQ', 'AR','AS','AT')] [string[]] $Groups = @('D', 'F'),
    [string] $Variant = 'Wide64Incremental+Scalar',
    [ValidateSet('R1.7G0','R1.7G1','R1.7G2','R1.7G2A','R1.7G2B','R1.7G2C','R1.7G3','R1.7G3A','R1.7G3B','R1.7H','R1.7H1','R1.7H2','R1.7H3','R1.7H4','R1.7H5','R1.8','R2.0','R2.1','R2.2','R2.4')] [string] $Checkpoint = 'R1.7G0',
    [string] $ReportPath = 'artifacts/r1.7g0-interleaved.json',
    [switch] $NoBuild
)

$ErrorActionPreference = 'Stop'
if ($Checkout.Count -lt 2 -or $Checkout.Count -ne $Label.Count -or @($Label | Sort-Object -Unique).Count -ne $Label.Count) {
    throw 'Supply two or more worktrees with unique corresponding labels.'
}
$output = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($ReportPath)
$directory = [IO.Path]::GetDirectoryName($output)
$scratch = Join-Path $directory ([IO.Path]::GetFileNameWithoutExtension($output) + '-workers')
[IO.Directory]::CreateDirectory($scratch) | Out-Null
$paths = @($Checkout | ForEach-Object { (Resolve-Path -LiteralPath $_).Path })
if (!$NoBuild) {
    foreach ($path in $paths) {
        Push-Location -LiteralPath $path
        try {
            & dotnet build benchmarks/Spatial.Benchmarks/Spatial.Benchmarks.csproj -c Release --nologo
            if ($LASTEXITCODE -ne 0) { throw "Cannot build $path." }
        } finally { Pop-Location }
    }
}
$runsByBuild = @(for ($run = 0; $run -lt $Runs; $run++) {
    $start = [int][Math]::Floor($run / 2) % $paths.Count
    for ($offset = 0; $offset -lt $paths.Count; $offset++) {
        $index = if ($run % 2 -eq 0) { ($start + $offset) % $paths.Count }
            else { ($start + $paths.Count - 1 - $offset) % $paths.Count }
        $workerJson = Join-Path $scratch "run-$run-build-$index.json"
        Push-Location -LiteralPath $paths[$index]
        try {
            $study = if ($G3AWorker) { @{ R17G3A = $true } }
                elseif ($NativeWorker) { @{ R17G3Native = $true } }
                elseif ($CompositionWorker) { @{ R17G1 = $true } }
                elseif ($GroupedWorker) { @{ R17E2 = $true } }
                elseif ($PreparedWorker) { @{ R17B3 = $true } }
                elseif ($UniformWorker) { @{ R17E = $true } }
                elseif ($Variant.EndsWith('+Scalar')) { @{ R17F = $true } }
                elseif ($Variant.EndsWith('+ParentPackedPoints')) { @{ R17G0 = $true } } else { @{ R17B3 = $true } }
            & ./scripts/Run-R16.ps1 @study -Groups $Groups -Variants $Variant -Runs 1 -NoBuild -ReportPath $workerJson | Out-Null
        } finally { Pop-Location }
        $trial = Get-Content -LiteralPath $workerJson -Raw | ConvertFrom-Json
        if ($trial.Workers.Count -ne $Groups.Count -or @($trial.Workers | Where-Object Status -ne 'Passed').Count -ne 0) {
            throw "Incomplete trial $($run + 1) for $($Label[$index])."
        }
        [ordered]@{ Run = $run + 1; Position = $offset + 1; Build = $Label[$index]; Metadata = $trial.Metadata; Workers = $trial.Workers }
    }
})
$known = @{}
foreach ($trial in $runsByBuild) {
    foreach ($worker in $trial.Workers) {
        foreach ($case in $worker.Data.Cases) {
            $key = "$($worker.Group)/$($case.Case)/$($case.Axis)"
        $fingerprint = "$($case.Checksum)/$($case.Operations)"
        if ($known.ContainsKey($key) -and $known[$key] -ne $fingerprint) {
                throw "Checksum mismatch in $($trial.Build) at $key."
            }
        $known[$key] = $fingerprint
        }
    }
}
$report = [ordered]@{ Checkpoint = $Checkpoint; Groups = $Groups; TrialCount = $Runs; Variant = $Variant; Labels = $Label; DistinctCases = $known.Count; Trials = $runsByBuild }
[IO.File]::WriteAllText($output, ($report | ConvertTo-Json -Depth 40 -Compress) + [char]10, [Text.UTF8Encoding]::new($false))
Write-Output $output
