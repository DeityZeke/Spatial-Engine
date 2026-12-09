[CmdletBinding()]
param(
    [ValidateSet('R1.1', 'R1.2', 'R1.3', 'R1.4', 'R1.5')]
    [string] $Checkpoint = 'R1.1',
    [string] $ReportPath = ''
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$oldCpu = $env:SPATIALLAB_CPU
$oldSdk = $env:SPATIALLAB_SDK
$oldTiering = $env:DOTNET_TieredCompilation
Push-Location -LiteralPath $root
try {
    $env:SPATIALLAB_CPU = (Get-CimInstance Win32_Processor | Select-Object -First 1 -ExpandProperty Name)
    $env:SPATIALLAB_SDK = & dotnet --version
    if ($LASTEXITCODE -ne 0) { throw 'Unable to identify the .NET SDK.' }

    & dotnet build 'benchmarks/Spatial.Benchmarks/Spatial.Benchmarks.csproj' -c Release --nologo
    if ($LASTEXITCODE -ne 0) { throw 'Benchmark build failed.' }

    if (-not $ReportPath) { $ReportPath = "artifacts/$($Checkpoint.ToLowerInvariant())-benchmark.json" }
    $benchmarkArguments = if ($Checkpoint -ne 'R1.1') { @('--', $Checkpoint.ToLowerInvariant()) }
    if ($Checkpoint -ne 'R1.1') { $env:DOTNET_TieredCompilation = '0' }
    $json = & dotnet run --project 'benchmarks/Spatial.Benchmarks/Spatial.Benchmarks.csproj' -c Release --no-build @benchmarkArguments
    if ($LASTEXITCODE -ne 0) { throw 'Benchmark failed.' }

    $report = $json -join [Environment]::NewLine
    $null = $report | ConvertFrom-Json
    $path = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($ReportPath)
    [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($path)) | Out-Null
    [IO.File]::WriteAllText($path, $report + [Environment]::NewLine, [Text.UTF8Encoding]::new($false))
    Write-Output $path
} finally {
    $env:SPATIALLAB_CPU = $oldCpu
    $env:SPATIALLAB_SDK = $oldSdk
    $env:DOTNET_TieredCompilation = $oldTiering
    Pop-Location
}
