param([string]$Root='artifacts/b4a',[switch]$Final)
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$out=(New-Item -ItemType Directory -Force $Root).FullName
$base=(New-Item -ItemType Directory "$out/input" -Force).FullName
$ref=git rev-parse fb6f075
if(!(Test-Path "$base/src")){
    git archive -o "$out/input.zip" $ref -- global.json Directory.Build.props src/Spatial.Core.Next src/Shared tests/Next.Tests examples/Spatial.Voxel.Sample
    if($LASTEXITCODE){throw 'archive'}
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [IO.Compression.ZipFile]::ExtractToDirectory("$out/input.zip",$base)
}
$src="$base/src/Spatial.Core.Next"
$inputs=@(Get-ChildItem "$src/*.cs")+@(Get-Item "$base/src/Shared/CellRayStepper.cs")
foreach($item in $inputs){
    $path=$item.FullName.Substring($base.Length+1).Replace('\','/')
    if((git rev-parse "${ref}:$path") -ne (git hash-object --no-filters $item.FullName)){throw $path}
    "$path $((Get-FileHash $item.FullName).Hash)"
}
$code=$PSScriptRoot
function Build-Host($name,$files){
    $work=(New-Item -ItemType Directory -Force "$out/$name").FullName
    Copy-Item "$base/global.json","$base/Directory.Build.props" $work
    foreach($file in $files){Copy-Item $file $work}
    '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><DefineConstants>SPATIAL_NEXT_STEPPER</DefineConstants></PropertyGroup></Project>'|Set-Content "$work/$name.csproj"
    dotnet build "$work/$name.csproj" -c Release --nologo
    if($LASTEXITCODE){throw $name}
}
if(!$Final){
    Build-Host Screen ($inputs.FullName+@("$code/Screen.cs","$code/Layouts.cs"))
    return
}
& "$code/Generate.ps1" $out
