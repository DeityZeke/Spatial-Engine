param([string]$Revision='8b67212',[string]$Output='artifacts/b1/before',[switch]$Full)
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
Add-Type -AssemblyName System.IO.Compression.FileSystem
$out=(New-Item -ItemType Directory $Output).FullName
$rev=git rev-parse --verify "$Revision^{commit}"
if($LASTEXITCODE){throw 'revision'}
$rev|Set-Content "$out/rev.txt" -Encoding ascii
$paths=@('global.json','Directory.Build.props','src','eng','examples','tests','fixtures')
if($Full){$paths+=@('SpatialLab.slnx','experiments','benchmarks','tools','games','scripts','archive','docs/evidence/consolidation.2e','docs/evidence/sandbox.6b')}
else{
    git archive -o "$out/incomplete.zip" $rev -- global.json Directory.Build.props src/Spatial.Core.Next
    if($LASTEXITCODE){throw 'export'}
    [IO.Compression.ZipFile]::ExtractToDirectory("$out/incomplete.zip","$out/incomplete")
    dotnet build "$out/incomplete/src/Spatial.Core.Next" -c Release > "$out/incomplete.log"
    if(!$LASTEXITCODE -or !(Select-String "$out/incomplete.log" -Pattern 'CS2001.*CellRayStepper.cs')){throw 'expected missing shared source'}
}
git archive -o "$out/tree.zip" $rev -- $paths
if($LASTEXITCODE){throw 'export'}
[IO.Compression.ZipFile]::ExtractToDirectory("$out/tree.zip","$out/tree")
$root="$out/tree"
dotnet build "$root/eng/SpatialLab.Runtime.slnx" -c Release > "$out/build.log"
if($LASTEXITCODE){throw 'build'}
$bin="$out/dll"
New-Item -ItemType Directory $bin|Out-Null
foreach($path in ([xml](Get-Content "$root/eng/SpatialLab.Runtime.slnx" -Raw)).Solution.Project.Path){
    $name=[IO.Path]::GetFileNameWithoutExtension($path)
    Copy-Item "$root/src/$name/bin/Release/net11.0/$name.dll" $bin
}
dotnet run --project "$PSScriptRoot/Surface" -c Release -- $bin > "$out/surface.txt"
if($LASTEXITCODE){throw 'surface'}
"PASS supported Release snapshot $rev"
