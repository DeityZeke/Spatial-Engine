param([string]$Revision='a4f12b2',[string]$Output='artifacts/b1/dist',[string]$Baseline='artifacts/b1/before/dll')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$rev=git rev-parse --verify "$Revision^{commit}"
if($LASTEXITCODE){throw 'revision'}
$dest=(New-Item -ItemType Directory $Output).FullName
$temp=(New-Item -ItemType Directory (Join-Path ([IO.Path]::GetTempPath()) ("Lab-"+[guid]::NewGuid()))).FullName
"Scratch $temp"
$runtime='bin/Release/net11.0'
$surface=(Resolve-Path "$PSScriptRoot/Surface/$runtime/Surface.dll").Path
$old=(Resolve-Path $Baseline).Path
$export=(Resolve-Path eng/Export-Spatial.ps1).Path
Add-Type -AssemblyName System.IO.Compression.FileSystem
git archive -o "$dest/examples.zip" $rev -- examples/Spatial.Voxel.Sample examples/Spatial.Panels.Sample
if($LASTEXITCODE){throw 'samples'}
$env:DOTNET_CLI_USE_MSBUILD_SERVER='0'
function Build-Selection([string]$root,[string]$path,[string]$label){
    Push-Location $root
    try{
        if((dotnet --version) -ne '11.0.101'){throw 'SDK'}
        dotnet build $path -c Release --no-incremental -p:ImportDirectoryBuildTargets=false -p:ImportDirectoryPackagesProps=false > "$dest/$label.log"
        if($LASTEXITCODE){throw $label}
    }finally{Pop-Location}
}
function Read-Inputs([string]$folder,[string]$project){
    Push-Location $folder
    try{
        $json=dotnet msbuild $project -nologo -p:Configuration=Release -p:ImportDirectoryBuildTargets=false -p:ImportDirectoryPackagesProps=false -getItem:Compile,ProjectReference,PackageReference,Reference -getProperty:DirectoryBuildPropsPath,DefineConstants,TargetFramework
        if($LASTEXITCODE){throw $project}
        $result=($json -join "`n")|ConvertFrom-Json
        if($result.Properties.TargetFramework -ne 'net11.0' -or
           [IO.Path]::GetFullPath($result.Properties.DirectoryBuildPropsPath) -ne "$folder\Directory.Build.props" -or
           $result.Items.PackageReference.Count){throw "unexpected environment $project"}
        foreach($f in @($result.Items.Compile)+@($result.Items.ProjectReference)){
            if(!$f.FullPath.StartsWith("$folder\") -or !(Test-Path -LiteralPath $f.FullPath)){throw $f.FullPath}
        }
        return $result
    }finally{Pop-Location}
}
$spec=[ordered]@{Occupancy='Core.Next';Core='Core';Objects='Objects';Volumes='Objects Volumes';Observations='Objects Volumes Observations'
    Foundation='Core.Next Objects Volumes Observations';Compatibility='Core.Next Core Objects Volumes Observations Wind Flow Thermal Smoke Carrier'}
$summary=foreach($selection in $spec.Keys){
    $folder="$temp\$selection\tree"
    $names=$spec[$selection].Split(' ')|ForEach-Object {"Spatial.$_"}
    $names=@($names)
    & $export -Selection $selection -Output "$temp/$selection" -Revision $rev |Out-Host
    $files=Get-ChildItem $folder -File -Recurse
    $projects=@($files|Where-Object Extension -eq '.csproj')
    if(Compare-Object $names $projects.BaseName){throw 'selection'}
    $projects=$projects|Sort-Object BaseName
    $sources=@($files|Where-Object Extension -eq '.cs')
    $paths=@()
    $dll=(New-Item -ItemType Directory "$temp/$selection/dll").FullName
    foreach($project in $projects){
        $meta=Read-Inputs $folder $project.FullName
        if($meta.Items.Reference.Count){throw 'undeclared binary'}
        $paths+=$meta.Items.Compile.FullPath
        $row=[ordered]@{selection=$selection;project=$project.Name;defines=$meta.Properties.DefineConstants
            compile=@($meta.Items.Compile|ForEach-Object {$_.FullPath.Substring($folder.Length+1).Replace('\','/')})
            refs=@($meta.Items.ProjectReference|ForEach-Object {$_.Filename})}
        ($row|ConvertTo-Json -Compress -Depth 4)|Add-Content "$dest/inputs.jsonl" -Encoding ascii
    }
    if(Compare-Object $sources.FullName ($paths|Sort-Object -Unique)){throw "compile coverage $selection"}
    $target=switch($selection){Foundation{'eng/SpatialLab.Foundation.slnx'} Compatibility{'eng/SpatialLab.Runtime.slnx'} default{"src/$($names[-1])"}}
    Build-Selection $folder $target $selection
    foreach($name in $names){Copy-Item "$folder/src/$name/$runtime/$name.dll" $dll}
    $raw=dotnet $surface $dll
    if($LASTEXITCODE){throw 'PE'}
    foreach($line in $raw){
        if($line -match '^needs ([^,]+)' -and $Matches[1] -notmatch '^System\.' -and $Matches[1] -notin $names){throw $line}
        if($line -match '^(assembly |needs |friend )'){"$selection $line"|Add-Content "$dest/references.txt" -Encoding ascii}
    }
    $lines=0
    foreach($f in $sources){$lines+=[IO.File]::ReadAllLines($f.FullName).Length}
    [pscustomobject]@{name=$selection;projects=$names.Count;sources=$sources.Count;lines=$lines;files=$files.Count
        bytes=($files|Measure-Object Length -Sum).Sum;zip=(Get-Item "$temp/$selection/sources.zip").Length
        dllBytes=(Get-ChildItem "$dll/*.dll"|Measure-Object Length -Sum).Sum}
}
$summary|Export-Csv "$dest/selection.csv" -NoTypeInformation
foreach($sample in 'Voxel','Panels'){
    $app="Spatial.$sample.Sample"
    $selection=if($sample -eq 'Voxel'){'Occupancy'}else{'Foundation'}
    $lib="$temp/$selection/dll"
    foreach($kind in 'Project','Dll','Swap'){
        $key="$sample-$kind"
        $root=if($kind -eq 'Project'){"$temp\$selection\tree"}else{"$temp\$key"}
        [IO.Compression.ZipFile]::ExtractToDirectory("$dest/examples.zip",$root)
        $client="$root/examples/$app"
        $proj="$client/$app.csproj"
        if($kind -ne 'Project'){
            foreach($file in 'Directory.Build.props','global.json'){Copy-Item "$temp/$selection/tree/$file" $client}
            $root=(Resolve-Path $client).Path
            $items=foreach($name in $spec[$selection].Split(' ')){
                $from=if($kind -eq 'Swap'){$old}else{$lib}
                Copy-Item "$from/Spatial.$name.dll" $client
                "<Reference Include='Spatial.$name' HintPath='Spatial.$name.dll' />"
            }
            "<Project Sdk='Microsoft.NET.Sdk'><PropertyGroup><OutputType>Exe</OutputType></PropertyGroup><ItemGroup>$items</ItemGroup></Project>"|Set-Content $proj
        }
        $meta=Read-Inputs $root $proj
        if($kind -ne 'Project' -and ($meta.Items.ProjectReference.Count -or $meta.Items.Reference.Count -ne $spec[$selection].Split(' ').Count)){throw 'unexpected client inputs'}
        Build-Selection $root $proj $key
        $bin="$client/$runtime"
        if($kind -eq 'Swap'){
            dotnet "$bin/$app.dll" > "$dest/$sample-Old.txt"
            if($LASTEXITCODE){throw 'old'}
            Copy-Item "$lib/*.dll" $bin -Force
        }
        $pe=dotnet $surface $bin
        if($LASTEXITCODE){throw 'client metadata'}
        $expected=@($app)+@($spec[$selection].Split(' ')|ForEach-Object {"Spatial.$_"})
        if(Compare-Object $expected (Get-ChildItem "$bin/*.dll").BaseName){throw 'unexpected deployed files'}
        foreach($line in $pe){
            if($line -match '^needs ([^,]+)' -and $Matches[1] -notmatch '^System\.' -and $Matches[1] -notin $expected){throw $line}
            if($line -match '^(assembly |needs )'){"$key $line"|Add-Content "$dest/clients.txt" -Encoding ascii}
        }
        dotnet "$bin/$app.dll"|Set-Content "$dest/$key.txt" -Encoding ascii
        if($LASTEXITCODE){throw $key}
    }
    foreach($k in 'Old','Dll','Swap'){
        if(Compare-Object (Get-Content "$dest/$sample-Project.txt") (Get-Content "$dest/$sample-$k.txt") -SyncWindow 0){throw $k}
    }
    "PASS $sample project, external DLL, baseline and unrecompiled crossover"|Add-Content "$dest/result.txt" -Encoding ascii
}
Get-Content "$dest/result.txt"
