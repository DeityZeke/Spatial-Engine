param([string]$Root='artifacts/b2')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$base=(Resolve-Path $Root).Path
$dir=(New-Item -ItemType Directory "$base/trace").FullName
$ed='experiments/Environmental.Dynamics/bin/Release/net11.0'
$game='games/Spatial.PlayableWorld'
git archive -o "$dir/game.zip" 7908e72 -- "$game/SourceReplay.cs" "$game/EnvironmentRun.cs"
if($LASTEXITCODE){throw 'game archive'}
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::ExtractToDirectory("$dir/game.zip","$dir/old")
foreach($id in 'old','public'){
    $path=New-Item -ItemType Directory -Force "$dir/$id"
    Copy-Item "$PSScriptRoot/Trace/Program.cs",global.json,Directory.Build.props $path
    if($id -eq 'old'){
        $name='Windward.Replay'
        $flag='BEFORE'
        Copy-Item "$base/before/$ed/Dynamics.dll" $path
    }else{
        $name='PublicTrace'
        $flag='PUBLIC'
        Copy-Item "$base/after/tree/$ed/Dynamics.dll" $path
    }
    "<Project Sdk='Microsoft.NET.Sdk'><PropertyGroup><OutputType>Exe</OutputType><DefineConstants>$flag</DefineConstants></PropertyGroup><ItemGroup><Reference Include='Dynamics' HintPath='Dynamics.dll' /></ItemGroup></Project>"|Set-Content "$path/$name.csproj"
    dotnet run -c Release --project $path.FullName -- "$dir/$id.bin"
    if($LASTEXITCODE){throw $name}
}
Copy-Item "$dir/public/Dynamics.dll" "$dir/old/bin/Release/net11.0/" -Force
dotnet "$dir/old/bin/Release/net11.0/Windward.Replay.dll" "$dir/swap.bin"
if($LASTEXITCODE){throw 'binary swap'}
foreach($id in 'old','public','swap'){
    $file=Get-Item "$dir/$id.bin"
    $hash=(Get-FileHash $file.FullName).Hash
    if($file.Length -ne 51848 -or $hash -ne (Get-FileHash "$dir/old.bin").Hash){throw $id}
    "PASS $id $($file.Length) bytes $hash"
}
