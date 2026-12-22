param([string]$Revision='HEAD',[string]$Output='artifacts/b2/distribution')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$repo=$pwd.Path
$rev=git rev-parse --verify "$Revision^{commit}"
if($LASTEXITCODE){throw 'revision'}
$dest=(New-Item -ItemType Directory $Output).FullName
$temp=(New-Item -ItemType Directory (Join-Path ([IO.Path]::GetTempPath()) ("Dynamics-"+[guid]::NewGuid()))).FullName
$bin='bin/Release/net11.0'
$inspect="$repo/eng/Dynamics/Inspect/$bin/Inspect.dll"
dotnet build "$repo/eng/Dynamics/Inspect" -c Release > "$dest/inspect.log"
if($LASTEXITCODE){throw 'inspect'}
Add-Type -AssemblyName System.IO.Compression.FileSystem
function Test-Build($root,$path){
    Push-Location $root
    try{
        $options=@('-p:ImportDirectoryBuildTargets=false','-p:ImportDirectoryPackagesProps=false','-p:Configuration=Release')
        if((dotnet --version) -ne '11.0.101'){throw 'SDK'}
        dotnet build $path @options >> "$dest/build.log"
        if($LASTEXITCODE){throw $path}
        foreach($project in Get-ChildItem -Recurse -Filter *.csproj){
            $json=dotnet msbuild $project.FullName @options -getItem:Compile,Reference,ProjectReference,PackageReference -getProperty:DirectoryBuildPropsPath
            if($LASTEXITCODE){throw 'evaluation'}
            $data=($json -join [Environment]::NewLine)|ConvertFrom-Json
            if($data.Properties.DirectoryBuildPropsPath -ne "$root\Directory.Build.props" -or $data.Items.PackageReference.Count){throw 'foreign inputs'}
            foreach($f in @($data.Items.Compile)+@($data.Items.ProjectReference)){
                if(!$f.FullPath.StartsWith("$root\") -or !(Test-Path -LiteralPath $f.FullPath)){throw $f.FullPath}
            }
            foreach($r in $data.Items.Reference){
                if($r.HintPath -ne "$($r.Identity).dll" -or !(Test-Path $r.HintPath)){throw 'binary input'}
            }
            if($root -like '*-dll' -and ($data.Items.ProjectReference.Count -or $data.Items.Compile.Count -ne 1)){throw 'source leak'}
        }
    }finally{Pop-Location}
}
"Revision $rev"
foreach($selection in 'Dynamics','Supported'){
    $root="$temp\$selection\tree"
    & "$repo/eng/Export-Spatial.ps1" -Selection $selection -Revision $rev -Output "$temp\$selection"|Out-Null
    $ed='experiments/Environmental.Dynamics'
    $project=if($selection -eq 'Dynamics'){"$ed/Dynamics.csproj"}else{'eng/SpatialLab.Supported.slnx'}
    $files=Get-ChildItem $root -File -Recurse
    $cs=$files|Where-Object Extension -eq '.cs'
    $lines=($cs|ForEach-Object {[IO.File]::ReadAllLines($_.FullName).Length}|Measure-Object -Sum).Sum
    "$selection files=$($files.Count) bytes=$(($files|Measure-Object Length -Sum).Sum) cs=$($cs.Count) lines=$lines"
    Test-Build $root $project
    $libs=Get-ChildItem $root -Recurse -File -Filter *.csproj|ForEach-Object {Get-Item "$($_.DirectoryName)/$bin/$($_.BaseName).dll"}
    foreach($lib in $libs){"$($lib.Name) $($lib.Length)"}
    dotnet $inspect "$root/$ed/$bin/Dynamics.dll" "$repo/eng/Dynamics/Public.txt"
    if($LASTEXITCODE){throw 'manifest'}
    $apps=if($selection -eq 'Dynamics'){'tests/Dynamics.Public.Tests','examples/Dynamics.Public.Sample'}else{'examples/Dynamics.Observation.Sample'}
    foreach($path in $apps){
        $app=Split-Path $path -Leaf
        git archive -o "$dest/$app.zip" $rev -- $path
        if($LASTEXITCODE){throw 'client'}
        [IO.Compression.ZipFile]::ExtractToDirectory("$dest/$app.zip",$root)
        Test-Build $root "$path/$app.csproj"
        $client=(New-Item -ItemType Directory "$temp/$app-dll").FullName
        Copy-Item "$root/global.json","$root/Directory.Build.props","$root/$path/Program.cs" $client
        $refs=foreach($lib in $libs){
            Copy-Item $lib.FullName $client
            "<Reference Include='$($lib.BaseName)' HintPath='$($lib.Name)' />"
        }
        "<Project Sdk='Microsoft.NET.Sdk'><PropertyGroup><OutputType>Exe</OutputType></PropertyGroup><ItemGroup>$refs</ItemGroup></Project>"|Set-Content "$client/$app.csproj"
        Test-Build $client "$app.csproj"
        foreach($kind in 'project','dll'){
            $dir=if($kind -eq 'project'){"$root/$path"}else{$client}
            Push-Location $dir
            try{
                dotnet "$bin/$app.dll" > "$dest/$app-$kind.txt"
                if($LASTEXITCODE){throw $app}
                dotnet $inspect "$bin/$app.dll"|Where-Object {$_ -match '^needs (?!System)'}|ForEach-Object {"$app $kind $_"}
                if($LASTEXITCODE){throw 'PE'}
            }finally{Pop-Location}
        }
        if((Get-FileHash "$dest/$app-project.txt").Hash -ne (Get-FileHash "$dest/$app-dll.txt").Hash){throw 'mismatch'}
        "PASS $app project and binary agree"
    }
    if($selection -eq 'Dynamics'){
        $cut=(New-Item -ItemType Directory "$temp/cut").FullName
        Copy-Item "$root/global.json","$root/Directory.Build.props","$root/$ed/Dynamics.csproj","$root/$ed/HeatPair.cs","$root/$ed/Velocity.cs","$root/$ed/PrescribedVelocity.cs" $cut
        Test-Build $cut Dynamics.csproj
        "Diagnostic 3 source subset bytes=$((Get-Item "$cut/$bin/Dynamics.dll").Length)"
    }
}
