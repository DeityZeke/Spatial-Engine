[CmdletBinding()]
param([string] $Output = 'artifacts/r2.3-integration')
$ErrorActionPreference = 'Stop'
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
& "$PSScriptRoot/Check-R22Integration.ps1" -Output $out
$project = 'examples/Spatial.Wind.Sample/Spatial.Wind.Sample.csproj'
$wind = (Resolve-Path 'src/Spatial.Wind/bin/Release/net11.0').Path
$guide = Get-Content -LiteralPath 'docs/Wind-Directional-QuickStart.md' -Raw -Encoding UTF8
$snippet = [regex]::Match($guide,'(?s)```csharp\r?\n(.*?)\r?\n```').Groups[1].Value
if (!$snippet) { throw 'The directional guide is missing its C# example.' }
$guideDir = Join-Path $out 'directional-guide-consumer'
[IO.Directory]::CreateDirectory($guideDir) | Out-Null
$guideProject = Join-Path $guideDir 'DirectionalGuide.csproj'
Copy-Item -LiteralPath $project -Destination $guideProject -Force
[IO.File]::WriteAllText((Join-Path $guideDir 'Program.cs'), $snippet)
dotnet build $guideProject -c Release --nologo "-p:SpatialWindBinaryDirectory=$wind" -p:TargetFramework=net11.0
if ($LASTEXITCODE) { throw 'The directional guide build failed.' }
$checks = @(& dotnet (Join-Path $guideDir 'bin/Release/net11.0/DirectionalGuide.dll'))
if ($LASTEXITCODE -or $checks.Count -ne 6 -or @($checks | Where-Object { $_ -ne 'True' }).Count) { throw 'Directional guide checks failed.' }
$integration = Get-Content -LiteralPath (Join-Path $out 'independent-shelter.json') -Raw | ConvertFrom-Json
if (!@($integration.ProjectReference | Where-Object { $_ -like 'PASS local directional opening*' }).Count) { throw 'Directional consumer check missing.' }
$integration | Add-Member -NotePropertyName CompiledDirectionalQuickStart -NotePropertyValue $checks
[IO.File]::WriteAllText((Join-Path $out 'independent-directional.json'), (($integration | ConvertTo-Json -Depth 8) + [char]10))
