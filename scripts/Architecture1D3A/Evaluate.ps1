param([string]$Root='artifacts/ar1d3a',[string]$Output='docs/evidence/architecture.1d.3a')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$out=(New-Item -ItemType Directory -Force $Output).FullName
$base=(Resolve-Path "$Root/base").Path
$history=(Resolve-Path "$Root/history/baseline/experiments").Path
$files=git ls-tree -r --name-only ddd5f93|Where-Object {$_ -like '*.csproj'}
function Get-LocalName([string]$path){$path.Replace("$base\",'').Replace("$history\",'@recovery/').Replace('\','/')}
Push-Location $base
try{
    $result=foreach($file in $files){
        $config=if($file -match '^(games|tools)/'){'Debug'}else{'Release'}
        $json=dotnet msbuild $file -nologo "-p:Configuration=$config" "-p:HistoryRoot=$history" -getProperty:AssemblyName,DefineConstants,TargetFramework,OutputType,TargetPath -getItem:Compile,ProjectReference,InternalsVisibleTo,PackageReference,Reference
        if($LASTEXITCODE){throw "$file $json"}
        $p=($json -join "`n")|ConvertFrom-Json
        [pscustomobject]@{
            id=$file;assembly=$p.Properties.AssemblyName;runtime=$p.Properties.TargetFramework;kind=$p.Properties.OutputType
            configuration=$config;defines=$p.Properties.DefineConstants;target=Get-LocalName $p.Properties.TargetPath
            refs=@($p.Items.ProjectReference|ForEach-Object {Get-LocalName $_.FullPath})
            friends=@($p.Items.InternalsVisibleTo|ForEach-Object {$_.Identity})
            packages=@($p.Items.PackageReference|ForEach-Object {"$($_.Identity) $($_.Version)"})
            assemblyRefs=@($p.Items.Reference|ForEach-Object { "$($_.Identity) "+(Get-LocalName ([string]$_.HintPath).Replace($history,'@recovery')) })
            sources=@($p.Items.Compile|ForEach-Object {Get-LocalName $_.FullPath})
        }
    }
    $result|ConvertTo-Json -Depth 5|Set-Content "$out/projects.json" -Encoding utf8
    "Evaluated $($result.Count) projects"
}finally{Pop-Location}
