[CmdletBinding()]
param(
    [string] $GitPath = 'git',
    [string] $ReportPath = 'artifacts/r1.5-reconciliation.json'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$reportFile = if ([IO.Path]::IsPathRooted($ReportPath)) { $ReportPath } else { Join-Path $root $ReportPath }
$temporary = Join-Path ([IO.Path]::GetTempPath()) ('SpatialLab-reconcile-' + [guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($temporary) | Out-Null

foreach ($revision in @('9371430', 'dd780da')) {
    $checkout = Join-Path $temporary $revision
    & $GitPath clone --quiet --no-local -- $root $checkout
    if ($LASTEXITCODE -ne 0) { throw 'Unable to clone the baseline.' }
    & $GitPath -C $checkout checkout --quiet --detach $revision
    if ($LASTEXITCODE -ne 0) { throw "Unable to check out $revision." }
}

$cases = @(@('9371430', 'R1.3'), @('dd780da', 'R1.3'), @('dd780da', 'R1.4'))
$results = @()
foreach ($round in 1..3) {
    $order = if (($round % 2) -eq 1) { 0, 1, 2 } else { 2, 1, 0 }
    foreach ($index in $order) {
        $revision, $checkpoint = $cases[$index]
        Push-Location -LiteralPath (Join-Path $temporary $revision)
        try {
            $name = "artifacts/reconcile-$round-$checkpoint.json"
            $log = & powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Benchmark.ps1 -Checkpoint $checkpoint -ReportPath $name
            if ($LASTEXITCODE -ne 0) { throw ($log -join [Environment]::NewLine) }
            $report = Get-Content -LiteralPath $name -Raw | ConvertFrom-Json
            $sample = $report.cases | Where-Object name -Match '^(BrickGrid/)?spacing-64/closest-late$'
            $trace = $report.diagnostics | Where-Object {
                $_.name -eq 'spacing-64/late' -and (-not $_.backend -or $_.backend -eq 'BrickGrid')
            }
            if ($sample.checksum -ne 288230376259092480L -or $trace.Counters.DirectoryProbes -ne 193 -or $trace.Counters.LocalSteps -ne 16) {
                throw 'The original trace checksum or work counts did not reproduce.'
            }
            $results += [pscustomobject]@{
                revision = $revision; harness = $checkpoint; round = $round
                ns = $sample.medianAmortizedNanoseconds; medianMs = $sample.medianMilliseconds
                samplesMs = $sample.milliseconds; operations = $sample.operations; checksum = $sample.checksum
                probes = $trace.Counters.DirectoryProbes; fine = $trace.Counters.LocalSteps; allocatedBytes = $sample.allocatedBytes
            }
        } finally {
            Pop-Location
        }
    }
}

$evidence = [ordered]@{
    cpu = (Get-CimInstance Win32_Processor | Select-Object -First 1 -ExpandProperty Name).Trim()
    runtime = $report.runtime; sdk = $report.sdk; os = $report.os
    configuration = 'Release'; tieredCompilation = '0'; warmups = 3; samples = 7; results = $results
}
[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($reportFile)) | Out-Null
[IO.File]::WriteAllText($reportFile, ($evidence | ConvertTo-Json -Depth 8) + [char]10, [Text.UTF8Encoding]::new($false))
$results | Format-Table revision,harness,round,ns,checksum,probes,fine
Write-Output $reportFile
