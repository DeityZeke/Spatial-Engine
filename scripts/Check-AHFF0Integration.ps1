[CmdletBinding()]
param([string] $Output = 'artifacts/ahff.0-integration',
    [string] $Guide = 'docs/AHFF-QuickStart.md',
    [int] $GuideChecks = 6,
    [string] $RequiredOutput)
$ErrorActionPreference = 'Stop'
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
$project = 'examples/Spatial.Flow.Sample/Spatial.Flow.Sample.csproj'
$source = @(& dotnet run --project $project --configuration Release)
if ($LASTEXITCODE -or $source[-1] -notlike 'PASS independent prevailing flow*') { throw 'Flow project-reference check failed.' }
if ($RequiredOutput -and !($source -like $RequiredOutput)) { throw 'Missing independent consumer proof.' }
$binaries = (Resolve-Path 'src/Spatial.Flow/bin/Release/net11.0').Path

function Build-IndependentConsumer($name, $program) {
    $dir = Join-Path $out $name
    [IO.Directory]::CreateDirectory($dir) | Out-Null
    $copy = Join-Path $dir "$name.csproj"
    Copy-Item -LiteralPath $project -Destination $copy -Force
    [IO.File]::WriteAllText((Join-Path $dir 'Program.cs'), $program)
    & dotnet build $copy -c Release --nologo --verbosity quiet "-p:SpatialFlowBinaryDirectory=$binaries" -p:TargetFramework=net11.0 -p:ImplicitUsings=enable -p:Nullable=enable | Out-Host
    if ($LASTEXITCODE) { throw "Independent build failed at $name." }
    Join-Path $dir "bin/Release/net11.0/$name"
}

$binaryAssembly = Build-IndependentConsumer 'BinaryConsumer' (Get-Content -LiteralPath 'examples/Spatial.Flow.Sample/Program.cs' -Raw)
$binary = @(& dotnet "$binaryAssembly.dll")
if ($LASTEXITCODE -or (Compare-Object $source $binary -SyncWindow 0)) { throw 'Flow compiled-binary parity failed.' }
$dependencies = @((Get-Content -LiteralPath "$binaryAssembly.deps.json" -Raw | ConvertFrom-Json).libraries.PSObject.Properties.Name)
if ($dependencies.Count -ne 3 -or @($dependencies | Where-Object { $_ -notmatch '^(BinaryConsumer|Spatial.Core|Spatial.Flow)/' }).Count) {
    throw "Unexpected independent consumer dependencies $dependencies"
}
$guideText = Get-Content -LiteralPath $Guide -Raw -Encoding UTF8
$snippet = [regex]::Match($guideText,'(?s)```csharp\r?\n(.*?)\r?\n```').Groups[1].Value
if (!$snippet) { throw 'Missing AHFF quick-start listing.' }
$guideAssembly = Build-IndependentConsumer 'QuickStart' $snippet
$checks = @(& dotnet "$guideAssembly.dll")
if ($LASTEXITCODE -or $checks.Count -ne $GuideChecks -or @($checks | Where-Object { $_ -ne 'True' }).Count) { throw 'Quick start verification failed.' }
$report = [ordered]@{ Dependencies=$dependencies; ProjectReference=$source; BinaryReference=$binary; CompiledQuickStart=$checks }
$json = ($report | ConvertTo-Json -Depth 5).Replace("`r`n", "`n")
[IO.File]::WriteAllText((Join-Path $out 'independent-flow.json'), ($json + [char]10))
$source
