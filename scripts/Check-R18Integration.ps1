[CmdletBinding()]
param([string] $Output = 'artifacts/r1.8-integration')
$ErrorActionPreference = 'Stop'
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
[IO.Directory]::CreateDirectory($out) | Out-Null
$sample = 'examples/Spatial.Occupancy.Sample/Spatial.Occupancy.Sample.csproj'
$kernel = (Resolve-Path 'src/Spatial.Core/bin/Release/net11.0/Spatial.Core.dll').Path
$normal = @(& dotnet run --project $sample -c Release --no-build)
if ($LASTEXITCODE) { throw 'The project-reference integration failed.' }

# Build the consumer against only the compiled kernel. The second project is outside the solution graph.
$standalone = Join-Path $out 'binary-consumer'
[IO.Directory]::CreateDirectory($standalone) | Out-Null
foreach ($file in 'Spatial.Occupancy.Sample.csproj','Program.cs','QuickStart.cs') {
    Copy-Item -LiteralPath (Join-Path (Split-Path $sample) $file) -Destination $standalone -Force
}
$project = Join-Path $standalone 'Spatial.Occupancy.Sample.csproj'
dotnet build $project -c Release --nologo "-p:SpatialCoreAssembly=$kernel" -p:TargetFramework=net11.0 -p:ImplicitUsings=enable -p:Nullable=enable
if ($LASTEXITCODE) { throw 'The binary-only consumer build failed.' }
$bin = Join-Path $standalone 'bin/Release/net11.0'
$dll = Join-Path $bin 'Spatial.Occupancy.Sample.dll'
$binary = @(& dotnet $dll)
if ($LASTEXITCODE -or (Compare-Object $normal $binary)) { throw 'Project and binary consumer results differ.' }
$quickStart = @(& dotnet $dll --quick-start)
if ($LASTEXITCODE) { throw 'The usage guide replay failed.' }
$deps = Get-Content (Join-Path $bin 'Spatial.Occupancy.Sample.deps.json') -Raw | ConvertFrom-Json
$libraries = @($deps.libraries.PSObject.Properties.Name | Sort-Object)
if ($libraries.Count -ne 2 -or @($libraries | Where-Object { $_ -match '^Spatial\.(Core|Occupancy\.Sample)/' }).Count -ne 2) {
    throw "Unexpected runtime dependencies: $($libraries -join ', ')."
}
$record = [ordered]@{
    ProjectReference=$normal; BinaryReference=$binary; QuickStart=$quickStart
    Dependencies=$libraries; KernelSha256=(Get-FileHash -LiteralPath $kernel).Hash
    SampleSource=@(Get-ChildItem -LiteralPath (Split-Path $sample) -File | ForEach-Object {
        @{ Name=$_.Name; Sha256=(Get-FileHash -LiteralPath $_.FullName).Hash }
    })
}
[IO.File]::WriteAllText((Join-Path $out 'independent-integration.json'), (($record | ConvertTo-Json -Depth 8) + [char]10))
$normal
$quickStart
