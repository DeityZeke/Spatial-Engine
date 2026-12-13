[CmdletBinding()]
param([string] $Output = 'artifacts/r2.4-integration')
$ErrorActionPreference = 'Stop'
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
& "$PSScriptRoot/Check-R23Integration.ps1" -Output $out
$project = 'examples/Spatial.Wind.Sample/Spatial.Wind.Sample.csproj'
$wind = (Resolve-Path 'src/Spatial.Wind/bin/Release/net11.0').Path
$assembly = Join-Path $out 'binary-consumer/bin/Release/net11.0/Spatial.Wind.Sample.dll'
$sourceOnly = @(& dotnet run --project $project --configuration Release --no-build -- --base-only)
if ($LASTEXITCODE) { throw 'Base-only project reference failed.' }
$binaryOnly = @(& dotnet $assembly --base-only)
if ($LASTEXITCODE -or (Compare-Object $sourceOnly $binaryOnly) -or $sourceOnly[-1] -notlike 'PASS independent wind*') {
    throw 'Base-only binary integration failed.'
}

$guide = Get-Content -LiteralPath 'docs/Wind-Integration.md' -Raw -Encoding UTF8
$snippet = [regex]::Match($guide,'(?s)```csharp\r?\n(.*?)\r?\n```').Groups[1].Value
if (!$snippet) { throw 'The integration guide is missing its C# example.' }
$guideDir = Join-Path $out 'integrated-guide-consumer'
[IO.Directory]::CreateDirectory($guideDir) | Out-Null
$guideProject = Join-Path $guideDir 'IntegratedGuide.csproj'
Copy-Item -LiteralPath $project -Destination $guideProject -Force
[IO.File]::WriteAllText((Join-Path $guideDir 'Program.cs'), $snippet)
dotnet build $guideProject -c Release --nologo "-p:SpatialWindBinaryDirectory=$wind" -p:TargetFramework=net11.0
if ($LASTEXITCODE) { throw 'The integrated guide build failed.' }
$checks = @(& dotnet (Join-Path $guideDir 'bin/Release/net11.0/IntegratedGuide.dll'))
if ($LASTEXITCODE -or $checks.Count -ne 8 -or @($checks | Where-Object { $_ -ne 'True' }).Count) { throw 'Integrated guide checks failed.' }
$record = Get-Content -LiteralPath (Join-Path $out 'independent-directional.json') -Raw | ConvertFrom-Json
if ($record.ProjectReference[-1] -notlike 'PASS integrated wind stages*') { throw 'Integrated consumer check missing.' }
$record | Add-Member -NotePropertyName BaseOnly -NotePropertyValue $sourceOnly
$record | Add-Member -NotePropertyName CompiledIntegrationGuide -NotePropertyValue $checks
[IO.File]::WriteAllText((Join-Path $out 'independent-integrated.json'), (($record | ConvertTo-Json -Depth 9) + [char]10))
