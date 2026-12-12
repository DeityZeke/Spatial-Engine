[CmdletBinding()]
param([string] $Output = 'artifacts/r2.0-integration')
$ErrorActionPreference = 'Stop'
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
$wind = (Resolve-Path 'src/Spatial.Wind/bin/Release/net11.0').Path
$project = 'examples/Spatial.Wind.Sample/Spatial.Wind.Sample.csproj'
$normal = @(& dotnet run --project $project -c Release --no-build)
if ($LASTEXITCODE) { throw 'Wind project-reference replay failed.' }
$standalone = Join-Path $out 'binary-consumer'
[IO.Directory]::CreateDirectory($standalone) | Out-Null
Copy-Item -LiteralPath $project -Destination $standalone -Force
Copy-Item -LiteralPath (Join-Path (Split-Path $project) 'Program.cs') -Destination $standalone -Force
dotnet build (Join-Path $standalone 'Spatial.Wind.Sample.csproj') -c Release --nologo "-p:SpatialWindBinaryDirectory=$wind" -p:TargetFramework=net11.0 -p:ImplicitUsings=enable -p:Nullable=enable
if ($LASTEXITCODE) { throw 'Wind binary-only consumer build failed.' }
$bin = Join-Path $standalone 'bin/Release/net11.0'
$binary = @(& dotnet (Join-Path $bin 'Spatial.Wind.Sample.dll'))
if ($LASTEXITCODE -or (Compare-Object $normal $binary)) { throw 'Wind consumer results differ.' }
$deps = Get-Content (Join-Path $bin 'Spatial.Wind.Sample.deps.json') -Raw | ConvertFrom-Json
$libraries = @($deps.libraries.PSObject.Properties.Name | Sort-Object)
if ($libraries.Count -ne 3 -or @($libraries | Where-Object { $_ -match '^Spatial\.(Core|Wind|Wind\.Sample)/' }).Count -ne 3) {
    throw "Unexpected wind integration dependencies: $($libraries -join ', ')."
}

$guide = Get-Content -LiteralPath 'docs/Wind-QuickStart.md' -Raw -Encoding UTF8
$snippet = [regex]::Match($guide,'(?s)```csharp\r?\n(.*?)\r?\n```').Groups[1].Value
if (!$snippet) { throw 'The guide is missing its C# example.' }
$guideDir = Join-Path $out 'guide-consumer'
[IO.Directory]::CreateDirectory($guideDir) | Out-Null
$guideProject = Join-Path $guideDir 'WindGuide.csproj'
Copy-Item -LiteralPath $project -Destination $guideProject -Force
[IO.File]::WriteAllText((Join-Path $guideDir 'Program.cs'), $snippet)
dotnet build $guideProject -c Release --nologo "-p:SpatialWindBinaryDirectory=$wind" -p:TargetFramework=net11.0
if ($LASTEXITCODE) { throw 'The wind guide build failed.' }
$guideResults = @(& dotnet (Join-Path $guideDir 'bin/Release/net11.0/WindGuide.dll'))
if ($LASTEXITCODE -or $guideResults.Count -ne 5 -or $guideResults[3] -ne 'True') {
    throw 'The wind guide did not demonstrate the retained source.'
}

$record = [ordered]@{ ProjectReference=$normal; BinaryReference=$binary; CompiledQuickStart=$guideResults; Dependencies=$libraries
    WindSha256=(Get-FileHash -LiteralPath (Join-Path $wind 'Spatial.Wind.dll')).Hash
    CoreSha256=(Get-FileHash -LiteralPath (Join-Path $wind 'Spatial.Core.dll')).Hash }
[IO.File]::WriteAllText((Join-Path $out 'independent-wind.json'), (($record | ConvertTo-Json -Depth 7) + [char]10))
$normal
