# Run outside timing. Reuse the established full snapshot source selection.
param([string]$Revision='HEAD',[string]$Output='artifacts/b2')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$root=$pwd.Path
$out=(New-Item -ItemType Directory -Force $Output).FullName
$rev=git rev-parse --verify "$Revision^{commit}"
if($LASTEXITCODE){throw 'revision'}
$ed='experiments/Environmental.Dynamics'
Add-Type -AssemblyName System.IO.Compression.FileSystem
git archive -o "$out/before.zip" 7908e72 -- global.json Directory.Build.props $ed
if($LASTEXITCODE){throw 'baseline'}
[IO.Compression.ZipFile]::ExtractToDirectory("$out/before.zip","$out/before")
dotnet build "$out/before/$ed" -c Release > "$out/baseline.log"
if($LASTEXITCODE){throw 'baseline build'}
& ./scripts/Architecture1D3B1/Snapshot.ps1 -Revision $rev -Output "$out/after" -Full
Push-Location "$out/after/tree"
try{
    foreach($solution in 'eng/SpatialLab.Foundation.slnx','eng/SpatialLab.Supported.slnx','SpatialLab.slnx','games/Spatial.PlayableWorld'){
        $config=if($solution -match '^games'){'Debug'}else{'Release'}
        dotnet build $solution -c $config >> "$out/build.log"
        if($LASTEXITCODE){throw $solution}
    }
    dotnet run -c Release --project tests/Windward.Replay -- games/Spatial.PlayableWorld/.godot/mono/temp/bin/Debug > "$out/game.log"
    if($LASTEXITCODE){throw 'game replay'}
    foreach($app in 'scripts/Architecture1D3B2/Wind','tests/Architecture.Review','experiments/Architecture.1B/Check','examples/Spatial.Voxel.Sample','examples/Spatial.Panels.Sample'){
        dotnet run -c Release --project $app >> "$out/apps.log"
        if($LASTEXITCODE){throw $app}
    }
    & ./eng/Verify-Dynamics.ps1 > "$out/Verify-Dynamics.log"
    & ./eng/Verify.ps1 > "$out/Verify.log"
    & ./eng/Verify.ps1 -Full > "$out/Full.log"
}finally{Pop-Location}

# Preserve the original white-box probe under its already granted test identity.
$dir=(New-Item -ItemType Directory "$out/precision").FullName
Copy-Item scripts/Architecture1D3A/Precision.cs,"$out/after/tree/$ed/bin/Release/net11.0/Dynamics.dll",global.json,Directory.Build.props $dir
'<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType></PropertyGroup><ItemGroup><Reference Include="Dynamics" HintPath="Dynamics.dll" /></ItemGroup></Project>'|Set-Content "$dir/Comparison.csproj"
dotnet run --project $dir -c Release > "$out/precision.log"
if($LASTEXITCODE -or (Select-String '8528486.4 .*rejected mass balance acceptedTime=0' "$out/precision.log").Count -ne 2){throw 'precision witness changed'}
& "$PSScriptRoot/Distribution.ps1" -Revision $rev -Output "$out/distribution" > "$out/deploy.log"
# Archive recovery uses the current checkout, so ensure numerical owner and clients match.
git diff --quiet $rev -- experiments/Environmental.Dynamics* examples/Environmental.Dynamics.Sample archive/Environmental.3A
if($LASTEXITCODE){throw 'historical verification inputs differ'}
& "./$ed/Verify.ps1" -Output "$out/clean" -CleanExport > "$out/clean.log"
& "./$ed/Verify.ps1" -Output "$out/history" -History > "$out/history.log"
